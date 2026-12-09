using System;
using System.Collections.Generic;
using Area69.Synth;

namespace Area69.Unity
{
    /// <summary>
    /// Translates the sound ids the simulation and the UI emit into what the synth can actually
    /// render. Engine-free so the table can be checked against SfxBank.Ids with plain dotnet.
    ///
    /// A target is one or more parts joined with '+'; a part is either an SfxBank id or
    /// "stinger:&lt;MusicBank id&gt;" (a short music cue layered over the ducked soundtrack).
    /// </summary>
    public static class SoundMap
    {
        public const string StingerPrefix = "stinger:";

        /// <summary>Every id the simulation is known to emit (kept here so the probe can prove each one resolves).</summary>
        public static readonly string[] SimulationIds =
        {
            "dig", "build_start", "build_done", "upgrade_done", "repair", "collect", "collect_big", "levelup", "skill",
            "equip", "ui_stamp", "recruit", "knock", "whistle", "bubble", "ready", "reveal", "reveal_rare", "munch",
            "alarm", "glitch", "robot_boot", "heal", "capture", "expedition_go", "expedition_back", "boom",
            "research_start", "research_done", "craft_start", "craft_done", "salvage", "incident", "incident_bad",
            "check_pass", "check_fail", "day", "trade", "achievement", "module", "victory_big", "tutorial_step"
        };

        static readonly Dictionary<string, string> Alias = new Dictionary<string, string>
        {
            // ---- simulation ids that have no bank entry of the same name
            { "skill", "reward" },                  // a skill point was spent
            { "equip", "clank" },
            { "recruit", "door" },                  // somebody new walks in through the blast door
            { "knock", "clank" },                   // a survivor knocking on the blast door
            { "whistle", "honk" },                  // training session starts
            { "ready", "notify" },                  // a lab job is ready to reveal
            { "reveal", "mutate_reveal" },
            { "reveal_rare", "rare_reveal" },
            { "munch", "gulp" },
            { "glitch", "zap" },
            { "robot_boot", "power_up" },
            { "capture", "capture_ok" },
            { "expedition_go", "expedition_send" },
            { "expedition_back", "expedition_return" },
            { "research_start", "machine" },
            { "craft_start", "machine" },
            { "salvage", "loot" },
            { "incident", "warning" },
            { "incident_bad", "alarm" },
            { "check_pass", "ui_confirm" },
            { "check_fail", "ui_error" },
            { "day", "daily" },
            { "trade", "coin" },
            { "module", "dave_on" },
            { "victory_big", "victory_hit+stinger:victory" },
            { "tutorial_step", "ui_confirm" },

            // ---- music cues requested as sounds
            { "victory", "stinger:victory" },
            { "defeat", "defeat_thud+stinger:defeat" },
            { "defeat_big", "defeat_thud+stinger:defeat" },
            { "discovery", "stinger:discovery" },
            { "stinger_victory", "stinger:victory" },
            { "stinger_defeat", "stinger:defeat" },
            { "stinger_discovery", "stinger:discovery" },

            // ---- spellings the UI layer may reasonably use
            { "tap", "ui_tap" }, { "click", "ui_tap" }, { "ui_click", "ui_tap" }, { "ui_press", "ui_tap" }, { "ui_button", "ui_tap" },
            { "back", "ui_back" }, { "ui_cancel", "ui_back" },
            { "ui_popup", "ui_open" }, { "ui_modal", "ui_open" }, { "ui_show", "ui_open" },
            { "ui_dismiss", "ui_close" }, { "ui_hide", "ui_close" },
            { "ui_tick", "turn" }, { "tick", "turn" }, { "ui_step", "turn" }, { "ui_slider", "turn" },     // slider segments: a soft wooden tick
            { "ui_select", "ui_tab" }, { "ui_nav", "ui_tab" }, { "ui_switch", "ui_toggle" }, { "ui_check", "ui_toggle" },
            { "error", "ui_error" }, { "ui_deny", "ui_error" }, { "ui_denied", "ui_error" }, { "ui_locked", "ui_error" }, { "ui_fail", "ui_error" },
            { "confirm", "ui_confirm" }, { "ui_ok", "ui_confirm" }, { "ui_success", "ui_confirm" },
            { "ui_buy", "purchase" }, { "buy", "purchase" }, { "ui_purchase", "purchase" },
            { "ui_page", "paper" }, { "ui_paper", "paper" }, { "page", "paper" },
            { "ui_type", "typewriter" }, { "type", "typewriter" }, { "ui_typewriter", "typewriter" },
            { "ui_swipe", "whoosh" }, { "ui_slide", "whoosh" }, { "swipe", "whoosh" },
            { "ui_notify", "notify" }, { "toast", "notify" }, { "ui_toast", "notify" },
            { "ui_reward", "reward" }, { "claim", "reward" }, { "ui_claim", "reward" },
            { "ui_coin", "coin" }, { "ui_collect", "collect" }, { "ui_levelup", "levelup" }, { "ui_daily", "daily" },
            { "ui_achievement", "achievement" }, { "ui_alarm", "alarm" }, { "ui_warning", "warning" },
            { "ui_dave", "dave_on" }, { "dave", "dave_on" }, { "ui_dave_on", "dave_on" }, { "ui_dave_off", "dave_off" },
            { "ui_pop", "pop" }, { "ui_beep", "beep" }, { "ui_whoosh", "whoosh" }
        };

        static HashSet<string> bank;
        static readonly char[] plus = { '+' };

        public static bool InBank(string id)
        {
            if (bank == null) bank = new HashSet<string>(SfxBank.Ids);
            return id != null && bank.Contains(id);
        }

        public static bool IsStinger(string part) { return part != null && part.StartsWith(StingerPrefix, StringComparison.Ordinal); }
        public static string StingerTrack(string part) { return part.Substring(StingerPrefix.Length); }

        /// <summary>
        /// The playable target for an id, or null for silence. <paramref name="known"/> is false when the
        /// id was neither in the bank nor in the alias table (unknown "ui_*" ids still tap; anything
        /// else stays silent rather than play a misleading sound).
        /// </summary>
        public static string Resolve(string id, out bool known)
        {
            known = true;
            if (string.IsNullOrEmpty(id)) return null;
            string target;
            if (Alias.TryGetValue(id, out target)) return target;
            if (InBank(id)) return id;
            if (IsStinger(id)) return id;
            known = false;
            return id.StartsWith("ui_", StringComparison.Ordinal) ? "ui_tap" : null;
        }

        public static string[] Parts(string target)
        {
            if (string.IsNullOrEmpty(target)) return new string[0];
            return target.IndexOf('+') < 0 ? new[] { target } : target.Split(plus, StringSplitOptions.RemoveEmptyEntries);
        }

        /// <summary>Alias targets that are not real bank ids / music ids (must be empty; checked by the probe).</summary>
        public static List<string> BrokenAliases()
        {
            var bad = new List<string>();
            var music = new HashSet<string>(MusicBank.Ids);
            foreach (var kv in Alias)
                foreach (var part in Parts(kv.Value))
                {
                    bool ok = IsStinger(part) ? music.Contains(StingerTrack(part)) : InBank(part);
                    if (!ok) bad.Add(kv.Key + " -> " + part);
                }
            return bad;
        }

        // ------------------------------------------------------------------ music

        /// <summary>The three short cues; they play once over the soundtrack instead of replacing it.</summary>
        public static bool IsStingerTrack(string track) { return track == "victory" || track == "defeat" || track == "discovery"; }

        /// <summary>
        /// IPlatform.Music context -> MusicBank track id. "" = silence. null = unknown context
        /// (the host keeps whatever is playing). Track ids are accepted as contexts too.
        /// </summary>
        public static string TrackFor(string context)
        {
            if (string.IsNullOrEmpty(context)) return "";
            switch (context)
            {
                case "base": case "facility": return "facility";
                case "lab": case "genetics": return "genetics";
                case "research": return "research";
                case "wasteland": case "expedition": return "wasteland";
                case "battle": case "combat": return "combat";
                case "boss": case "extinction": return "extinction";
                case "menu": case "title": return "menu";
                case "victory": case "defeat": case "discovery": return context;
                case "silence": case "none": return "";
                default: return null;
            }
        }

        // ------------------------------------------------------------------ voice

        /// <summary>Rough syllable count of a line (vowel groups), clamped; drives alien/robot babble length.</summary>
        public static int Syllables(string text, int min, int max)
        {
            int n = 0; bool inVowel = false;
            if (text != null)
                for (int i = 0; i < text.Length; i++)
                {
                    char c = char.ToLowerInvariant(text[i]);
                    bool v = c == 'a' || c == 'e' || c == 'i' || c == 'o' || c == 'u' || c == 'y';
                    if (v && !inVowel) n++;
                    inVowel = v;
                }
            return n < min ? min : (n > max ? max : n);
        }
    }
}
