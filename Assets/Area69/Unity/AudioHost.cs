using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Area69.Synth;
using UnityEngine;

namespace Area69.Unity
{
    /// <summary>
    /// Plays the procedural audio. All synthesis (SfxBank / MusicBank / VoiceSynth) happens on worker
    /// threads; only the finished float[] comes back to the main thread, where it becomes an
    /// AudioClip. Nothing here touches the Unity API off the main thread.
    ///
    ///   SFX    8 pooled sources; every clip is rendered once and cached; a boot task warms the UI
    ///          sounds first and then the rest of the bank; a sound requested before it is ready is
    ///          rendered on demand and played if it arrives within a quarter of a second.
    ///   Music  two sources cross-fading over 1.2 s; only the playing (and fading-out) loop is kept
    ///          in memory; rendered loops are cached on disk as 16-bit PCM so a track is synthesised
    ///          once per build. The three stingers stay in memory (about 1.5 MB each).
    ///   Voice  one source; the soundtrack ducks about 4 dB while it speaks.
    /// Sources always play at pitch 1: the bank's sounds are tuned to the music.
    /// </summary>
    public sealed class AudioHost
    {
        const int SfxVoices = 8;
        const float CrossFadeSeconds = 1.2f;
        const float VoiceDuck = 0.63f;          // about -4 dB
        const float StingerDuck = 0.35f;
        const float MusicTrim = 0.8f;           // headroom so full-volume music sits under the effects
        const float LateSfxWindow = 0.25f;
        const float SameIdGap = 0.045f;

        static readonly string[] WarmFirst =
        {
            "ui_tap", "ui_back", "ui_open", "ui_close", "ui_tab", "ui_toggle", "ui_confirm", "ui_error", "ui_stamp",
            "collect", "notify", "paper", "typewriter", "coin", "pop", "beep", "dave_on", "dave_off"
        };
        static readonly string[] Stingers = { "victory", "defeat", "discovery" };

        struct Rendered
        {
            public string key;       // "sfx:id#v" | "stinger:id" | "music:id" | "voice:token"
            public string id;
            public PcmClip pcm;
        }

        readonly GameObject go;
        readonly AudioSource[] sfx = new AudioSource[SfxVoices];
        readonly float[] sfxStarted = new float[SfxVoices];
        readonly AudioSource[] music = new AudioSource[2];
        readonly AudioSource voice, stinger;

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();     // sfx + stingers
        readonly HashSet<string> rendering = new HashSet<string>();
        readonly HashSet<string> promoted = new HashSet<string>();       // queued in the warm-up but wanted right now
        readonly Dictionary<string, float> playWhenReady = new Dictionary<string, float>();
        readonly Dictionary<string, int> nextVariant = new Dictionary<string, int>();
        readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        readonly HashSet<string> warned = new HashSet<string>();
        readonly Queue<Rendered> ready = new Queue<Rendered>();          // filled by workers (locked)
        readonly List<Rendered> batch = new List<Rendered>();

        readonly bool devLog;
        readonly string musicCacheDir;      // null = no disk cache
        readonly string musicCacheTag;

        float musicVol = 0.7f, sfxVol = 0.9f, voiceVol = 0.8f;
        float now;
        bool disposed, warmStarted;

        // music state
        string wantTrack = "";              // what the game asked for ("" = silence)
        string playingTrack = "";           // what the 'cur' source holds
        string renderingTrack;              // a loop being rendered right now
        string failedTrack; float failedAt;
        int cur;                            // index of the source fading in / playing
        float fade = 1f;                    // 0..1 progress of the current cross-fade
        float duck = 1f;
        int voiceToken;

        public AudioHost(GameObject owner, bool useMusicDiskCache)
        {
            go = owner;
            devLog = Application.isEditor || Debug.isDebugBuild;
            for (int i = 0; i < SfxVoices; i++) sfx[i] = NewSource(128);
            music[0] = NewSource(0); music[1] = NewSource(0);
            music[0].loop = true; music[1].loop = true;
            voice = NewSource(32);
            stinger = NewSource(16);

            // Unity API is main-thread only: capture the paths the workers will need now.
            try
            {
                if (useMusicDiskCache && !Application.isEditor)
                {
                    musicCacheDir = Path.Combine(Application.temporaryCachePath, "music");
                    musicCacheTag = Sanitise(Application.version + "-" + Application.buildGUID);
                }
            }
            catch (Exception) { musicCacheDir = null; }
        }

        AudioSource NewSource(int priority)
        {
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.priority = priority;
            s.loop = false;
            s.pitch = 1f;
            return s;
        }

        // ================================================================== settings / lifecycle

        public void SetVolumes(float musicVolume, float sfxVolume, float voiceVolume)
        {
            musicVol = Mathf.Clamp01(musicVolume);
            sfxVol = Mathf.Clamp01(sfxVolume);
            voiceVol = Mathf.Clamp01(voiceVolume);
            if (voice != null && voice.isPlaying) voice.volume = voiceVol;
            ApplyMusicVolumes();
        }

        public void SetPaused(bool paused)
        {
            try { AudioListener.pause = paused; } catch (Exception) { }
        }

        public void Dispose()
        {
            disposed = true;
            foreach (var kv in clips) if (kv.Value != null) UnityEngine.Object.Destroy(kv.Value);
            clips.Clear();
            for (int i = 0; i < 2; i++) ReleaseMusic(i);
            if (voice != null && voice.clip != null) { var c = voice.clip; voice.clip = null; UnityEngine.Object.Destroy(c); }
        }

        /// <summary>Starts the background warm-up (UI sounds, then the whole bank, then the stingers). Call once.</summary>
        public void Warm()
        {
            if (warmStarted) return;
            warmStarted = true;
            var jobs = new List<string>();
            var seen = new HashSet<string>();
            foreach (string id in WarmFirst) if (seen.Add(id)) jobs.Add(id);
            foreach (string id in SfxBank.Ids) if (seen.Add(id)) jobs.Add(id);
            foreach (string id in jobs)
                for (int v = 0; v < SfxBank.Variants(id); v++) rendering.Add(SfxKey(id, v));
            foreach (string s in Stingers) rendering.Add("stinger:" + s);

            StartWorker(() =>
            {
                foreach (string id in jobs)
                {
                    int n = SfxBank.Variants(id);
                    for (int v = 0; v < n; v++)
                    {
                        if (disposed) return;
                        string sfxId = id; int variant = v;
                        Deliver(SfxKey(id, v), id, Safe(() => SfxBank.Render(sfxId, variant)));
                    }
                }
                foreach (string s in Stingers)
                {
                    if (disposed) return;
                    string track = s;
                    Deliver("stinger:" + s, s, Safe(() => MusicBank.Render(track)));
                }
            });
        }

        // ================================================================== sound effects

        /// <summary>Plays a simulation / UI sound id (mapped through <see cref="SoundMap"/>).</summary>
        public void Sfx(string id)
        {
            bool known;
            string target = SoundMap.Resolve(id, out known);
            if (!known && devLog && warned.Add("sfx:" + id))
                Debug.LogWarning("[AREA69] Unknown sound id '" + id + "' (" + (target == null ? "silent" : "playing " + target) + "). Add it to SoundMap.");
            if (target == null) return;
            if (target.IndexOf('+') < 0) { PlayPart(target); return; }
            foreach (string part in SoundMap.Parts(target)) PlayPart(part);
        }

        void PlayPart(string part)
        {
            if (SoundMap.IsStinger(part)) { Stinger(SoundMap.StingerTrack(part)); return; }
            if (sfxVol <= 0.001f) return;

            float last;
            if (lastPlayed.TryGetValue(part, out last) && now - last < SameIdGap) return;      // a burst of the same sound is one sound
            lastPlayed[part] = now;

            int variants = SfxBank.Variants(part), v;
            nextVariant.TryGetValue(part, out v);
            nextVariant[part] = (v + 1) % variants;

            AudioClip clip;
            string key = SfxKey(part, v);
            if (clips.TryGetValue(key, out clip) && clip != null) { PlaySfxClip(clip, part); return; }

            // not rendered yet: use another variant if one exists, else render now and play as soon as it lands
            for (int o = 0; o < variants; o++)
                if (clips.TryGetValue(SfxKey(part, o), out clip) && clip != null) { PlaySfxClip(clip, part); return; }
            playWhenReady[key] = now;
            if (rendering.Add(key) || promoted.Add(key))
            {
                string id = part; int variant = v;
                Task.Run(() => Deliver(key, id, Safe(() => SfxBank.Render(id, variant))));
            }
        }

        void PlaySfxClip(AudioClip clip, string bankId)
        {
            int pick = -1;
            float oldest = float.MaxValue;
            for (int i = 0; i < SfxVoices; i++)
            {
                if (!sfx[i].isPlaying) { pick = i; break; }
                if (sfxStarted[i] < oldest) { oldest = sfxStarted[i]; pick = i; }
            }
            if (pick < 0) pick = 0;
            AudioSource s = sfx[pick];
            s.Stop();
            s.clip = clip;
            s.volume = Mathf.Clamp01(SfxBank.Gain(bankId) * sfxVol);
            s.Play();
            sfxStarted[pick] = now;
        }

        static string SfxKey(string id, int variant) { return "sfx:" + id + "#" + variant; }

        // ================================================================== music

        /// <summary>base | battle | boss | menu | lab | research | wasteland | extinction | "" (silence). Cross-fades.</summary>
        public void Music(string context)
        {
            string track = SoundMap.TrackFor(context);
            if (track == null)
            {
                if (devLog && warned.Add("music:" + context)) Debug.LogWarning("[AREA69] Unknown music context '" + context + "' (keeping the current track).");
                return;
            }
            if (SoundMap.IsStingerTrack(track)) { Stinger(track); return; }
            wantTrack = track;
        }

        /// <summary>victory | defeat | discovery: plays once over the ducked soundtrack.</summary>
        public void Stinger(string track)
        {
            if (musicVol <= 0.001f || !SoundMap.IsStingerTrack(track)) return;
            string key = "stinger:" + track;
            AudioClip clip;
            if (clips.TryGetValue(key, out clip) && clip != null) { PlayStinger(clip); return; }
            playWhenReady[key] = now;
            if (rendering.Add(key))
            {
                string id = track;
                Task.Run(() => Deliver(key, id, Safe(() => MusicBank.Render(id))));
            }
        }

        void PlayStinger(AudioClip clip)
        {
            stinger.Stop();
            stinger.clip = clip;
            stinger.volume = musicVol;
            stinger.Play();
        }

        void UpdateMusic(float dt)
        {
            // 1. make what is wanted what is playing
            //    (muted music counts as silence: nothing is rendered or mixed until the volume comes back)
            string effective = musicVol <= 0.001f ? "" : wantTrack;
            if (effective != playingTrack)
            {
                if (effective.Length == 0)
                {
                    CrossFadeTo(null, "");
                }
                else if (renderingTrack == null && !(failedTrack == effective && now - failedAt < 30f))
                {
                    string id = effective;
                    string cacheFile = musicCacheDir == null ? null : Path.Combine(musicCacheDir, id + "-" + musicCacheTag + ".pcm");
                    string dir = musicCacheDir, tag = musicCacheTag;
                    renderingTrack = id;
                    StartWorker(() =>
                    {
                        PcmClip pcm = null;
                        try
                        {
                            if (cacheFile != null) pcm = PcmCache.Load(cacheFile, id);
                            if (pcm == null)
                            {
                                pcm = MusicBank.Render(id);
                                if (cacheFile != null)
                                {
                                    PruneCache(dir, tag);
                                    PcmCache.Save(cacheFile, pcm);
                                }
                            }
                        }
                        catch (Exception) { pcm = null; }
                        Deliver("music:" + id, id, pcm);
                    });
                }
            }

            // 2. advance the cross-fade
            if (fade < 1f)
            {
                fade += dt / CrossFadeSeconds;
                if (fade >= 1f) { fade = 1f; ReleaseMusic(1 - cur); }
            }

            // 3. ducking under voice and stingers
            float target = 1f;
            if (voice.isPlaying) target = VoiceDuck;
            if (stinger.isPlaying) target = Mathf.Min(target, StingerDuck);
            float rate = target < duck ? 1f / 0.12f : 1f / 0.6f;
            duck = Mathf.MoveTowards(duck, target, rate * dt);

            ApplyMusicVolumes();
        }

        void ApplyMusicVolumes()
        {
            float k = fade >= 1f ? 1f : Mathf.Sin(fade * Mathf.PI * 0.5f);
            float o = fade >= 1f ? 0f : Mathf.Cos(fade * Mathf.PI * 0.5f);
            float baseVol = musicVol * MusicTrim * duck;
            if (music[cur] != null) music[cur].volume = baseVol * k;
            if (music[1 - cur] != null) music[1 - cur].volume = baseVol * o;
            if (stinger != null && stinger.isPlaying) stinger.volume = musicVol;
        }

        /// <summary>Starts fading from the current source to a new clip (null = silence).</summary>
        void CrossFadeTo(AudioClip clip, string track)
        {
            int next = 1 - cur;
            ReleaseMusic(next);                 // a fade that was still running is cut: its source is needed now
            AudioSource s = music[next];
            if (clip != null)
            {
                s.clip = clip;
                s.loop = true;
                s.volume = 0f;
                s.Play();
            }
            cur = next;
            fade = 0f;
            playingTrack = track;
        }

        void ReleaseMusic(int index)
        {
            AudioSource s = music[index];
            if (s == null) return;
            s.Stop();
            AudioClip c = s.clip;
            s.clip = null;
            if (c != null) UnityEngine.Object.Destroy(c);        // frees the ~9 MB of samples
        }

        static void PruneCache(string dir, string keepTag)
        {
            try
            {
                if (dir == null || !Directory.Exists(dir)) return;
                foreach (string f in Directory.GetFiles(dir))
                    if (f.IndexOf("-" + keepTag + ".pcm", StringComparison.Ordinal) < 0) File.Delete(f);
            }
            catch (Exception) { }
        }

        // ================================================================== voice

        /// <summary>kind: dave | alien | robot. Rendered in the background; a newer line replaces an older one.</summary>
        public void Voice(string kind, string text, uint seed)
        {
            if (voiceVol <= 0.001f) return;
            int token = ++voiceToken;
            string k = kind ?? "dave", line = text ?? "";
            Task.Run(() =>
            {
                PcmClip pcm = null;
                try
                {
                    if (k == "alien") pcm = VoiceSynth.Alien(seed, SoundMap.Syllables(line, 2, 10), 0.7f + (seed % 91u) / 100f, "", 0f);
                    else if (k == "robot") pcm = VoiceSynth.Robot(seed, SoundMap.Syllables(line, 2, 12), 1f);
                    else pcm = VoiceSynth.Dave(line, 4f);
                }
                catch (Exception) { pcm = null; }
                Deliver("voice:" + token, k, pcm);
            });
        }

        public void StopVoice()
        {
            voiceToken++;
            if (voice != null) voice.Stop();
        }

        // ================================================================== frame update

        /// <summary>Call every frame from the main thread.</summary>
        public void Tick(float dt)
        {
            if (disposed) return;
            if (!(dt > 0f)) dt = 0f;
            if (dt > 0.25f) dt = 0.25f;
            now += dt;

            // take finished renders (a few per frame: creating a clip copies its samples)
            batch.Clear();
            lock (ready)
            {
                int budget = 4;
                while (ready.Count > 0 && budget-- > 0) batch.Add(ready.Dequeue());
            }
            for (int i = 0; i < batch.Count; i++)
            {
                try { Accept(batch[i]); }
                catch (Exception e) { Debug.LogException(e); }
            }
            batch.Clear();

            UpdateMusic(dt);
        }

        void Accept(Rendered r)
        {
            rendering.Remove(r.key);
            if (r.key.StartsWith("music:", StringComparison.Ordinal))
            {
                renderingTrack = null;
                if (r.pcm == null) { failedTrack = r.id; failedAt = now; return; }
                if (r.id != wantTrack || musicVol <= 0.001f) return;          // the game moved on while it rendered
                AudioClip clip = MakeClip("music_" + r.id, r.pcm);
                if (clip == null) { failedTrack = r.id; failedAt = now; return; }
                CrossFadeTo(clip, r.id);
                return;
            }
            if (r.key.StartsWith("voice:", StringComparison.Ordinal))
            {
                if (r.pcm == null || r.key != "voice:" + voiceToken) return;  // superseded
                AudioClip clip = MakeClip("voice", r.pcm);
                if (clip == null) return;
                voice.Stop();
                AudioClip old = voice.clip;
                voice.clip = clip;
                voice.volume = voiceVol;
                voice.Play();
                if (old != null) UnityEngine.Object.Destroy(old);
                return;
            }

            // sfx or stinger: cache, and play if somebody is still waiting for it
            if (r.pcm == null) return;
            AudioClip made;
            if (!clips.TryGetValue(r.key, out made) || made == null)      // a duplicate render keeps the clip that may be playing
            {
                made = MakeClip(r.key, r.pcm);
                if (made == null) return;
                clips[r.key] = made;
            }
            float asked;
            if (playWhenReady.TryGetValue(r.key, out asked))
            {
                playWhenReady.Remove(r.key);
                bool isStinger = r.key.StartsWith("stinger:", StringComparison.Ordinal);
                if (now - asked <= (isStinger ? 3f : LateSfxWindow))
                {
                    if (isStinger) PlayStinger(made); else PlaySfxClip(made, r.id);
                }
            }
        }

        static AudioClip MakeClip(string name, PcmClip pcm)
        {
            if (pcm == null || pcm.Samples == null) return null;
            int ch = pcm.Channels < 1 ? 1 : pcm.Channels;
            int frames = pcm.Samples.Length / ch;
            if (frames <= 0) return null;
            int rate = pcm.SampleRate > 0 ? pcm.SampleRate : 32000;
            AudioClip clip = AudioClip.Create(name, frames, ch, rate, false);
            if (clip == null) return null;
            float[] data = pcm.Samples;
            if (data.Length != frames * ch)
            {
                // SetData wraps anything past the end of the clip round to its start: hand over whole frames only
                data = new float[frames * ch];
                Array.Copy(pcm.Samples, data, data.Length);
            }
            if (!clip.SetData(data, 0)) { UnityEngine.Object.Destroy(clip); return null; }
            return clip;
        }

        // ================================================================== workers

        /// <summary>A failed render is delivered as null so the bookkeeping on the main thread never waits forever.</summary>
        static PcmClip Safe(Func<PcmClip> render)
        {
            try { return render(); } catch (Exception) { return null; }
        }

        void Deliver(string key, string id, PcmClip pcm)
        {
            lock (ready) ready.Enqueue(new Rendered { key = key, id = id, pcm = pcm });
        }

        /// <summary>A dedicated low-priority thread for the long jobs (whole tracks, the boot warm-up).</summary>
        static void StartWorker(Action job)
        {
            Task.Factory.StartNew(() =>
            {
                try { Thread.CurrentThread.Priority = System.Threading.ThreadPriority.BelowNormal; } catch (Exception) { }
                try { job(); } catch (Exception) { }
            }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        }

        static string Sanitise(string s)
        {
            var sb = new System.Text.StringBuilder(s.Length);
            foreach (char c in s) sb.Append(char.IsLetterOrDigit(c) || c == '.' || c == '-' ? c : '_');
            return sb.ToString();
        }
    }
}
