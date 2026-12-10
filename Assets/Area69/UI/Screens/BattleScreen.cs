using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// One screen for every fight: the tutorial capture, patrols, expedition captures, recaptures and the waves of an
    /// Extinction Event. Three phases: a briefing (BattlePrep.cs), the fight (this file) and the result.
    ///
    /// The engine (Battle) resolves each action at once and leaves a list of events; this screen replays that list one
    /// beat at a time. It asks the engine for everything - whose turn it is, which abilities exist, which targets are
    /// legal - and calls exactly Next / Act / AutoAct in the order Battle.Run would, so a fight driven from here ends
    /// the same way as one resolved by the Game for the same seed and the same choices.
    /// </summary>
    public sealed partial class UiApp
    {
        sealed class BtFloat { public int n, idx; public string text, tone; public double until; }
        sealed class BtLine { public int n; public string text, tone; }

        Battle btB;                         // the battle the playback state below belongs to
        int btEvt;                          // next engine event to show
        double btNextAt;                    // when the next beat is due
        bool btAuto, btWaiting;
        int btSpeed = 1;
        string btAbility;                   // ability chosen and waiting for a target or a confirmation
        int btActor = -1;                   // unit whose action is on screen
        int btRound = 1, btWave = 1;        // as shown (the engine may be a beat ahead)
        readonly Dictionary<int, float> btHp = new Dictionary<int, float>();
        readonly HashSet<int> btDown = new HashSet<int>(), btSeen = new HashSet<int>(), btGone = new HashSet<int>();
        readonly Dictionary<int, double> btShake = new Dictionary<int, double>();
        readonly List<BtFloat> btFloats = new List<BtFloat>();
        readonly List<BtLine> btLog = new List<BtLine>();
        int btSerial;
        string btBanner; double btBannerUntil; int btBannerN;
        Genome btWild;
        BattleOutcome btOutcome;            // result phase
        bool btRunOver; string btRunOverReason = "";
        bool btMusicMine;
        bool btHub;                         // the briefing on screen was opened from the War Room: Back returns there

        const float BtBottomH = 188f;

        // ------------------------------------------------------------------ entry

        VNode BattleScreen()
        {
            if (G.S.battle != null)
            {
                var b = BattleNow();
                if (b != null) { btOutcome = null; return BattleFight(b); }
            }
            if (btOutcome != null) return BattleResult(btOutcome);
            return BattlePrep(Arg);
        }

        /// <summary>The live battle (rebuilt from the save after a restart), with the playback state attached to it.</summary>
        Battle BattleNow()
        {
            if (G == null || G.S.battle == null) return null;
            var b = G.ActiveBattle ?? G.ResumeBattle();
            if (b != btB) BattleAttach(b);
            return b;
        }

        void BattleAttach(Battle b)
        {
            btB = b; btEvt = 0; btWaiting = false; btAbility = null; btActor = -1; btRound = 1; btWave = 1;
            btHp.Clear(); btDown.Clear(); btSeen.Clear(); btGone.Clear(); btShake.Clear(); btFloats.Clear(); btLog.Clear();
            btBanner = null;
            if (b == null) return;
            btAuto = G.BattleAuto;          // saved with the fight, so a resumed battle keeps its AUTO switch
            bool underWay = false;
            for (int i = 0; i < b.events.Count && !underWay; i++) { string t = b.events[i].type; underWay = t == "use" || t == "wave" || t == "end"; }
            if (underWay)
            {
                btEvt = b.events.Count;
                for (int i = 0; i < b.units.Count; i++) if (!b.units[i].Alive && b.units[i].side == 1) btGone.Add(i);
                BattleSay("The fight is already under way.", "note");
            }
            BattleSync(b);
            btWild = G.BattleWildLook();
            btNextAt = Time + 0.35;
        }

        /// <summary>The queue is empty: what is on screen becomes exactly what the engine holds.</summary>
        void BattleSync(Battle b)
        {
            for (int i = 0; i < b.units.Count; i++)
            {
                var f = b.units[i];
                btHp[i] = f.hp;
                btSeen.Add(i);
                if (f.Alive) btDown.Remove(i); else { btDown.Add(i); if (f.summoned) btGone.Add(i); }
            }
            btRound = Math.Max(1, b.round); btWave = b.wave;
        }

        float BattleHp(Fighter f) { float v; return btHp.TryGetValue(f.idx, out v) ? Math.Max(0, Math.Min(f.maxHp, v)) : f.hp; }

        // ------------------------------------------------------------------ the driver

        /// <summary>Called every frame from UiApp.Frame: advances the playback, expires effects, keeps the music honest.</summary>
        void TickMissions()
        {
            if (G == null) { btOutcome = null; btB = null; return; }
            if (btOutcome != null && CurrentScreen != "battle") { btOutcome = null; btRunOver = false; }
            if (btHub && CurrentScreen != "battle") btHub = false;

            bool briefing = CurrentScreen == "battle" && G.S.battle == null && btOutcome == null && Arg == "extinction";
            if (briefing && musicOverride == null) { musicOverride = "extinction"; btMusicMine = true; ApplyMusic(); }
            else if (!briefing && btMusicMine) { btMusicMine = false; if (musicOverride == "extinction") { musicOverride = null; ApplyMusic(); } }

            if (btFloats.Count > 0 || btShake.Count > 0 || btBanner != null)
            {
                bool changed = false;
                for (int i = btFloats.Count - 1; i >= 0; i--) if (Time >= btFloats[i].until) { btFloats.RemoveAt(i); changed = true; }
                if (btShake.Count > 0)
                {
                    var keys = new List<int>(btShake.Keys);
                    for (int i = 0; i < keys.Count; i++) if (Time >= btShake[keys[i]]) { btShake.Remove(keys[i]); changed = true; }
                }
                if (btBanner != null && Time >= btBannerUntil) { btBanner = null; changed = true; }
                if (changed) Version++;
            }

            if (paused || CurrentScreen != "battle" || btOutcome != null || G.S.battle == null || modals.Count > 0) return;
            var b = BattleNow();
            if (b == null) { Version++; return; }
            if (Theme.ReducedMotion)
            {
                // no step-timing: everything up to the next decision happens at once
                for (int guard = 0; guard < 8000 && btOutcome == null && G != null && G.S.battle != null && (!btWaiting || btAuto); guard++) BattleStep(b);
            }
            else if (Time >= btNextAt) BattleStep(b);
        }

        void BattleStep(Battle b)
        {
            if (btEvt < b.events.Count)
            {
                double wait = BattlePlay(b, b.events[btEvt++]);
                btNextAt = Time + wait / btSpeed;
                Version++;
                return;
            }
            BattleSync(b);
            if (b.over) { BattleShowOutcome(G.FinishBattle()); return; }
            var cur = b.Current;
            if (cur == null)
            {
                cur = b.Next();
                btActor = cur != null ? cur.idx : -1;
                Version++;
                if (cur == null || btEvt < b.events.Count) { btNextAt = Time; return; }     // show what the turn start caused first
            }
            bool mine = cur.side == 0 && !cur.structure && !cur.summoned;
            if (mine && !btAuto)
            {
                if (!btWaiting)
                {
                    btWaiting = true;
                    btActor = cur.idx;
                    btAbility = BattleDefaultAbility(b, cur);
                    P.Sfx("turn");
                    Version++;
                }
                btNextAt = Time + 0.1;
                return;
            }
            btWaiting = false; btAbility = null; btActor = cur.idx;
            int before = b.events.Count;
            b.AutoAct(cur);
            if (b.events.Count == before && b.Current == cur && !b.over) b.Next();      // never spin on a unit that could not act
            btNextAt = Time + 0.1 / btSpeed;
            Version++;
        }

        static string BattleDefaultAbility(Battle b, Fighter cur)
        {
            var opts = b.Options(cur);
            for (int i = 0; i < opts.Count; i++)
                if (opts[i].cooldown <= 0 && (!opts[i].needsTarget || b.Targets(cur, opts[i].def).Count > 0)) return opts[i].def.id;
            return null;
        }

        /// <summary>The player's order for the unit whose turn it is.</summary>
        void BattleOrder(AbilityDef def, Fighter target)
        {
            var b = btB;
            if (b == null || b.over || b.Current == null || !btWaiting || def == null) return;
            b.Act(b.Current, def, target);
            btWaiting = false; btAbility = null;
            btNextAt = Time;
        }

        void BattleSay(string text, string tone)
        {
            btLog.Add(new BtLine { n = btSerial++, text = text, tone = tone });
            if (btLog.Count > 90) btLog.RemoveAt(0);
        }

        void BattleFloat(Fighter f, string text, string tone)
        {
            if (f == null || Theme.ReducedMotion) return;
            int stacked = 0;
            for (int i = 0; i < btFloats.Count; i++) if (btFloats[i].idx == f.idx) stacked++;
            if (stacked >= 3) return;
            btFloats.Add(new BtFloat { n = btSerial++, idx = f.idx, text = text, tone = tone, until = Time + 1.15 / btSpeed + 0.2 });
        }

        void BattleShake(Fighter f)
        {
            if (f == null || Theme.ReducedMotion || !Prefs.shake) return;
            btShake[f.idx] = Time + 0.32;
        }

        void BattleBanner(string text, double seconds)
        {
            if (Theme.ReducedMotion) return;
            btBanner = text; btBannerUntil = Time + seconds / btSpeed; btBannerN = btSerial++;
        }

        static string Whole(float v) { return Math.Max(1, (int)Math.Round(v)).ToString(); }

        /// <summary>Shows one engine event and returns how long to hold it (seconds at normal speed).</summary>
        double BattlePlay(Battle b, BattleEvent ev)
        {
            Fighter src = ev.src >= 0 && ev.src < b.units.Count ? b.units[ev.src] : null;
            Fighter dst = ev.dst >= 0 && ev.dst < b.units.Count ? b.units[ev.dst] : null;
            string sn = src != null ? src.name : "Something", dn = dst != null ? dst.name : "something";
            switch (ev.type)
            {
                case "round":
                    btRound = Math.Max(1, (int)ev.amount);
                    BattleSay("Round " + btRound, "round");
                    if (btRound > 1) BattleBanner("ROUND " + btRound, 0.7);
                    return btRound > 1 ? 0.45 : 0.2;
                case "wave":
                    btWave = Math.Max(1, (int)ev.amount);
                    for (int i = 0; i < b.units.Count; i++)
                    {
                        if (btDown.Contains(i) && b.units[i].side == 1) btGone.Add(i);
                        if (btSeen.Add(i)) btHp[i] = b.units[i].maxHp;
                    }
                    BattleSay("Wave " + btWave + " of " + b.totalWaves + " comes over the top.", "bad");
                    BattleBanner("WAVE " + btWave + " OF " + b.totalWaves, 1.2);
                    P.Sfx("alarm");
                    return 1.0;
                case "use":
                {
                    btActor = ev.src;
                    var a = AbilityData.Get(ev.ability);
                    string an = a != null ? a.name : "something unwise";
                    BattleSay(sn + " uses " + an + (dst != null && dst != src ? " on " + dn : "") + ".", src != null && src.side == 0 ? "ours" : "theirs");
                    P.Sfx(a != null && !string.IsNullOrEmpty(a.sfx) ? a.sfx : "hit");
                    return 0.42;
                }
                case "hit":
                    if (dst == null) return 0.05;
                    if (ev.text == "absorbed" || ev.amount <= 0)
                    {
                        BattleFloat(dst, "ABSORBED", "info");
                        BattleSay(dn + "'s shield soaks it up.", "info");
                        return 0.28;
                    }
                    btHp[dst.idx] = BattleHp(dst) - ev.amount;
                    BattleFloat(dst, (ev.crit ? "CRIT " : "") + "-" + Whole(ev.amount), ev.crit ? "crit" : "bad");
                    BattleSay(dn + " takes " + Whole(ev.amount) + (ev.crit ? ", critically" : "") + (ev.matchup > 1.05f ? ". It really did not like that." : ev.matchup < 0.95f ? ". Barely a scratch." : "."), dst.side == 0 ? "hurt" : "info");
                    BattleShake(dst);
                    if (ev.crit) P.Sfx("crit");
                    if (dst.side == 0 && Prefs.haptics && !Theme.ReducedMotion) P.Haptic("light");
                    return 0.3;
                case "miss":
                    BattleFloat(dst, "MISS", "info");
                    BattleSay(dn + " is somewhere else when it lands.", "info");
                    P.Sfx("miss");
                    return 0.3;
                case "heal":
                    if (dst == null) return 0.05;
                    btHp[dst.idx] = Math.Min(dst.maxHp, BattleHp(dst) + ev.amount);
                    BattleFloat(dst, "+" + Whole(ev.amount), "good");
                    BattleSay(dn + " recovers " + Whole(ev.amount) + ".", "good");
                    return 0.3;
                case "shield":
                    BattleFloat(dst, "SHIELD", "good");
                    BattleSay(dn + " is shielded for " + Whole(ev.amount) + ".", "good");
                    return 0.3;
                case "status":
                {
                    var sd = AbilityData.Status(ev.status);
                    BattleFloat(dst, Kit.StatusCode(ev.status), sd != null && sd.bad ? "warn" : "good");
                    BattleSay(dn + " is now " + Kit.StatusName(ev.status).ToLowerInvariant() + ".", sd != null && sd.bad ? (dst != null && dst.side == 0 ? "hurt" : "info") : "good");
                    return 0.26;
                }
                case "resist":
                    BattleFloat(dst, "RESISTS", "info");
                    BattleSay(dn + " shrugs off being " + Kit.StatusName(ev.status).ToLowerInvariant() + ".", "info");
                    return 0.24;
                case "dot":
                    if (dst == null) return 0.05;
                    btHp[dst.idx] = BattleHp(dst) - ev.amount;
                    BattleFloat(dst, "-" + Whole(ev.amount), "bad");
                    BattleSay(dn + " loses " + Whole(ev.amount) + " to being " + Kit.StatusName(ev.status).ToLowerInvariant() + ".", dst.side == 0 ? "hurt" : "info");
                    return 0.26;
                case "skip":
                    BattleFloat(src, "LOSES TURN", "warn");
                    BattleSay(sn + " loses a turn (" + Kit.StatusName(ev.status).ToLowerInvariant() + ").", "info");
                    return 0.4;
                case "death":
                    if (dst == null) return 0.05;
                    btHp[dst.idx] = 0; btDown.Add(dst.idx);     // the card gets its own DOWN stamp: no floating word on top of it
                    BattleSay(dst.side == 0 ? dn + " is down." : dn + " is out of the fight.", dst.side == 0 ? "bad" : "good");
                    BattleShake(dst);
                    P.Sfx(dst.side == 1 ? "victory_hit" : "defeat_thud");
                    return 0.5;
                case "revive":
                    if (dst == null) return 0.05;
                    btDown.Remove(dst.idx); btGone.Remove(dst.idx); btHp[dst.idx] = Math.Max(1, ev.amount);
                    BattleFloat(dst, "BACK UP", "good");
                    BattleSay(dn + " gets back up. Nobody is more surprised than " + dn + ".", "good");
                    return 0.45;
                case "summon":
                    if (dst != null) { btSeen.Add(dst.idx); btHp[dst.idx] = dst.maxHp; }
                    BattleSay(sn + " calls in " + dn + ".", src != null && src.side == 0 ? "ours" : "theirs");
                    return 0.4;
                case "expire":
                    if (dst != null) { btDown.Add(dst.idx); btGone.Add(dst.idx); }
                    BattleSay(dn + " has had enough and leaves.", "info");
                    return 0.3;
                case "text":
                    BattleSay(ev.text, "note");
                    return 0.6;
                case "end":
                    BattleBanner(b.winner == 0 ? "THAT'S THE LOT" : b.withdrew ? "WITHDRAWING" : b.timedOut ? "STALEMATE" : "OVERRUN", 0.9);
                    return 0.8;
                default:
                    return 0.05;
            }
        }

        // ------------------------------------------------------------------ result hand-over

        void BattleShowOutcome(BattleOutcome o)
        {
            btWaiting = false; btAbility = null; btB = null;
            btFloats.Clear(); btShake.Clear(); btBanner = null;
            btRunOver = false; btRunOverReason = "";
            if (G == null) return;
            // A Hardcore defeat ends the run. Hold the announcement back so the aftermath report is read first.
            for (int i = G.Signals.Count - 1; i >= 0; i--)
                if (G.Signals[i].kind == "runover") { btRunOver = true; btRunOverReason = G.Signals[i].text ?? ""; G.Signals.RemoveAt(i); }
            if (G.S.runOver) btRunOver = true;
            btOutcome = o;
            if (o == null) { Version++; return; }
            if (o.won) { if (o.kind != "extinction") P.Sfx("victory_big"); }
            else if (!btRunOver) P.Sfx("defeat");
            if (Prefs.haptics) P.Haptic(o.won ? "medium" : "heavy");
            Track("battle", "kind", o.kind, "won", o.won ? "1" : "0");
            DrainSignals();
            Version++;
        }

        /// <summary>Leaves the result (or an abandoned briefing) for wherever the player came from.</summary>
        void BattleLeave()
        {
            bool over = btRunOver; string reason = btRunOverReason;
            btOutcome = null; btRunOver = false; btB = null;
            SquadForget();
            if (over || (G != null && G.S.runOver))
            {
                while (stack.Count > 1) stack.RemoveAt(stack.Count - 1);
                if (CurrentScreen != "facility") { stack.Clear(); stack.Add(new NavEntry { id = "facility" }); }
                modals.Clear();
                OnNavigated();
                ShowRunOver(reason);
                return;
            }
            if (btHub && CurrentScreen == "battle") { btHub = false; stack[stack.Count - 1].arg = null; OnNavigated(); }
            else if (stack.Count > 1) { stack.RemoveAt(stack.Count - 1); OnNavigated(); }
            else Reset("facility");
        }

        bool BattleBack()
        {
            if (G == null) return false;
            if (G.S.battle != null) { BattlePause(); return true; }
            if (btOutcome != null) { BattleLeave(); return true; }
            SquadForget();
            if (btHub && Arg != "") { btHub = false; stack[stack.Count - 1].arg = null; OnNavigated(); return true; }
            btHub = false;
            return false;
        }

        void BattlePause()
        {
            OpenDialog("btpause", () =>
            {
                if (G == null || G.S.battle == null) return null;
                return Kit.Dialog("Hold That Thought",
                    V.Box(null,
                        Kit.Para("The fight waits while this is open. Nobody on either side has noticed.", "t-body c-dim"),
                        Kit.Note("Stepping away leaves the fight exactly as it stands; the alert on the facility screen brings you back to it. Closing the app is safe as well: the fight is saved with every order given and picks up from the same turn.", "info").St(new Style().Margin(0, 10, 0, 0))),
                    Kit.Ghost("btn.pause.retreat", "Withdraw", () => { CloseModal("btpause"); BattleRetreatAsk(); }, "left"),
                    Kit.Secondary("btn.pause.leave", "Step Away", () =>
                    {
                        CloseModal("btpause");
                        if (stack.Count > 1) { stack.RemoveAt(stack.Count - 1); OnNavigated(); } else Reset("facility");
                    }, "home"),
                    Kit.Primary("btn.pause.resume", "Back To It", () => CloseModal("btpause"), "battle"));
            });
        }

        void BattleRetreatAsk()
        {
            if (G == null || G.S.battle == null) return;
            string kind = G.S.battle.kind;
            Confirm("Withdraw From The Fight?", G.RetreatNote(kind), "Withdraw", () =>
            {
                var b = BattleNow();
                if (b == null || b.over) return;
                b.Retreat();
                btWaiting = false; btAbility = null; btNextAt = Time;
            }, true, "Fight On");
        }

        // ------------------------------------------------------------------ the fight view

        VNode BattleFight(Battle b)
        {
            float W = CanvasWidth, H = CanvasHeight;
            string kind = b.kind, hazard = b.hazard ?? "";
            var root = V.Box("screen");
            root.Add(V.Art((p, w, h, t) => MissionArt.Backdrop(p, w, h, kind, hazard, t), "bd:" + kind + ":" + hazard + ":" + (int)W + ":" + MissionArt.BackdropIsReal, W, H).St(new Style().Abs(0, 0, null, null)));
            float topH = Theme.HudH + SafeTop + Kit.EdgeH, bottomH = BtBottomH + SafeBottom;
            float fieldH = H - topH - bottomH;
            root.Add(BattleTopBar(b));
            root.Add(BattleField(b, fieldH));
            root.Add(BattleBottom(b));
            if (btBanner != null)
            {
                var banner = V.Text(btBanner, "t-h1 t-center").Key("banner." + btBannerN).St(new Style().Color(Theme.Hazard).Bg(Theme.Bg0.A(0.82f)).Border(3, Theme.Hazard).Radius(10).Pad(28, 2));
                banner.enter = "pop";
                root.Add(V.Box(null, banner).Key("banner").St(new Style().Abs(0, topH + 18, 0, null).Al(Align.Center)));
            }
            return root;
        }

        VNode BattleTopBar(Battle b)
        {
            string sub = "Round " + btRound;
            if (b.totalWaves > 1) sub += "  ·  wave " + btWave + " of " + b.totalWaves;
            if (!string.IsNullOrEmpty(b.modifier)) sub += "  ·  " + Game.ModifierName(b.modifier);
            string hn;
            if (!string.IsNullOrEmpty(b.hazard) && WorldData.HazardNames.TryGetValue(b.hazard, out hn)) sub += "  ·  " + hn;

            var titles = V.Box(null, V.Text(b.title, "t-h3 t-cut"), V.Text(sub, "t-sm c-dim t-cut")).St(new Style().W(Math.Min(300, CanvasWidth * 0.2f)).Shrink(1).Margin(10, 0, 10, 0).J(Justify.Center));

            // who acts next
            var next = b.Upcoming(CanvasWidth >= 1500 ? 10 : 8);
            var strip = V.Row(null).St(new Style().Al(Align.Center).Grow(1).Shrink(1).Basis(0).Clip());
            strip.Add(V.Text("NEXT", "t-cap").St(new Style().Margin(0, 0, 8, 0).Font(FontId.Bold, Theme.Fs(12.5f))));
            for (int i = 0; i < next.Count; i++)
            {
                var f = next[i];
                if (!btSeen.Contains(f.idx)) continue;
                bool first = i == 0;
                float sz = first ? 52 : 42;
                Col c = f.side == 0 ? Theme.Good : Theme.Bad;
                // ours are round, theirs are square: the frame says whose turn it is without the colour
                strip.Add(V.Box(null,
                    V.Box(null, Kit.FighterPic(G, f, f.side == 1 ? btWild : null, sz - 8, sz - 8)).St(new Style().Fill().J(Justify.End).Al(Align.Center)))
                    .Key("t" + i + "." + f.idx).St(new Style().Size(sz, sz).Radius(f.side == 0 ? sz / 2 : 6).Bg(Theme.Bg1).Border(first ? 3 : 2, first ? Theme.Hazard : c).Clip().Margin(0, 0, 5, 0)));
                if (first) strip.Add(Kit.Icon("right", 16, Theme.Faint).St(new Style().Margin(0, 0, 5, 0)));
            }

            var speed = V.Button("btn btn-secondary", () => { btSpeed = btSpeed == 1 ? 2 : 1; },
                Kit.Icon("speed", 22, btSpeed == 2 ? Theme.Hazard : Theme.Text).St(new Style().Margin(0, 0, 6, 0)),
                V.Text(btSpeed + "×", "t-num")).Id("btn.battle.speed");
            speed.St(new Style().Pad(12, 4).Margin(0, 0, 8, 0).Border(2, btSpeed == 2 ? Theme.Hazard : Theme.Line));
            speed.sfx = "ui_toggle";

            var auto = V.Button("btn " + (btAuto ? "btn-primary" : "btn-secondary"), () => { btAuto = !btAuto; if (G != null) G.SetBattleAuto(btAuto); btAbility = null; if (btAuto) Toast("AUTO: the squad will use its own judgement. Such as it is.", "info"); btNextAt = Time; },
                Kit.Icon(btAuto ? "pause" : "play", 20, btAuto ? Theme.HazardInk : Theme.Text).St(new Style().Margin(0, 0, 6, 0)),
                V.Text(btAuto ? "AUTO ON" : "AUTO", null)).Id("btn.battle.auto");
            auto.St(new Style().Pad(12, 4).Margin(0, 0, 8, 0).Font(FontId.Bold, Theme.Fs(17)));
            auto.sfx = "ui_toggle";

            var retreat = Kit.Btn("btn.battle.retreat", "Withdraw", BattleRetreatAsk, "ghost", "left").St(new Style().Pad(12, 4).Font(FontId.Bold, Theme.Fs(17)).Bg(Theme.Bg2));

            var bar = V.Row(null, Kit.ConsoleBack(Theme.HudH + SafeTop),
                Kit.IconBtn("btn.back", "pause", () => OnBack()),
                titles, strip, speed, auto, retreat);
            bar.St(new Style().Al(Align.Center).H(Theme.HudH + SafeTop).Pad(8 + SafeLeft, 4 + SafeTop, 8 + SafeRight, 4).Bg(Theme.Bg0.A(0.6f)));
            return V.Box(null, bar, Kit.HazardEdge()).Key("bt.top");
        }

        List<Fighter> BattleUnits(Battle b, int side, int row)
        {
            var l = new List<Fighter>();
            for (int i = 0; i < b.units.Count; i++)
            {
                var f = b.units[i];
                if (f.side != side || f.row != row || !btSeen.Contains(i) || btGone.Contains(i)) continue;
                l.Add(f);
            }
            return l;
        }

        VNode BattleField(Battle b, float fieldH)
        {
            float w = CanvasWidth - SafeLeft - SafeRight - 24;
            float mid = 34;
            float sideW = (w - mid) / 2f;
            List<Fighter> legal = null;
            bool friendlyAim = false;
            if (btWaiting && btAbility != null && b.Current != null)
            {
                var def = AbilityData.Get(btAbility);
                if (def != null) { legal = b.Targets(b.Current, def); friendlyAim = legal.Count > 0 && legal[0].side == b.Current.side; }
            }
            var centre = V.Box(null,
                V.Text("VS", "t-h3 t-center").St(new Style().Color(Theme.Faint)))
                .St(new Style().W(mid).J(Justify.Center));
            return V.Row(null,
                BattleSide(b, 0, sideW, fieldH - 12, legal, friendlyAim),
                centre,
                BattleSide(b, 1, sideW, fieldH - 12, legal, friendlyAim))
                .Key("bt.field").St(new Style().H(fieldH).Pad(12 + SafeLeft, 6, 12 + SafeRight, 6));
        }

        VNode BattleSide(Battle b, int side, float sideW, float h, List<Fighter> legal, bool friendlyAim)
        {
            var front = BattleUnits(b, side, 0); var back = BattleUnits(b, side, 1);
            float usable = h - 26;
            int perCol = usable >= 4 * 98 + 18 ? 4 : 3;
            int cf = front.Count == 0 ? 0 : (int)Math.Ceiling(front.Count / (float)perCol);
            int cb = back.Count == 0 ? 0 : (int)Math.Ceiling(back.Count / (float)perCol);
            int total = Math.Max(1, cf + cb);
            float gapBetween = cf > 0 && cb > 0 ? 14 : 0;
            float cw = (float)Math.Floor(Math.Min(184, (sideW - gapBetween - total * 6) / total));
            int rf = cf == 0 ? 0 : (int)Math.Ceiling(front.Count / (float)cf), rb = cb == 0 ? 0 : (int)Math.Ceiling(back.Count / (float)cb);
            int rows = Math.Max(1, Math.Max(rf, rb));
            float ch = (float)Math.Floor(Math.Min(168, (usable - (rows - 1) * 6) / rows));

            var gFront = cf > 0 ? BattleGroup(b, front, cf, cw, ch, "FRONT ROW", legal, friendlyAim) : null;
            var gBack = cb > 0 ? BattleGroup(b, back, cb, cw, ch, "BACK ROW", legal, friendlyAim) : null;
            var row = V.Row(null).Key("side" + side).St(new Style().W(sideW).J(side == 0 ? Justify.End : Justify.Start));
            if (side == 0) { row.Add(gBack); if (gBack != null && gFront != null) row.Add(V.Gap(gapBetween, 1)); row.Add(gFront); }
            else { row.Add(gFront); if (gBack != null && gFront != null) row.Add(V.Gap(gapBetween, 1)); row.Add(gBack); }
            if (cf + cb == 0)
                row.Add(V.Box(null, Kit.Plate(side == 0 ? "Nobody left standing" : "Field clear", Theme.Dim, 14)).St(new Style().J(Justify.Center).Margin(20, 0)));
            return row;
        }

        VNode BattleGroup(Battle b, List<Fighter> units, int cols, float cw, float ch, string caption, List<Fighter> legal, bool friendlyAim)
        {
            var colsRow = V.Row(null).St(new Style().Grow(1).Shrink(1).Basis(0));
            for (int c = 0; c < cols; c++)
            {
                var col = V.Box(null).Key("c" + c).St(new Style().W(cw).Margin(3, 0).J(Justify.Center));
                for (int i = c; i < units.Count; i += cols) col.Add(BattleCard(b, units[i], cw, ch, legal, friendlyAim));
                colsRow.Add(col);
            }
            return V.Box(null,
                V.Box(null, Kit.Plate(caption, Theme.Dim, 11.5f)).St(new Style().H(22).Al(Align.Center)),
                colsRow).Key(caption);
        }

        VNode BattleCard(Battle b, Fighter f, float cw, float ch, List<Fighter> legal, bool friendlyAim)
        {
            bool down = btDown.Contains(f.idx);
            bool acting = btActor == f.idx && !down;
            bool target = legal != null && legal.Contains(f) && !down;
            bool aiming = legal != null;
            float hp = down ? 0 : BattleHp(f);
            float nameH = Theme.Fs(18), barH = 15;
            float artH = Math.Max(30, ch - 14 - nameH - barH - 4);
            float artW = cw - 14;

            var art = Kit.FighterPic(G, f, f.side == 1 ? btWild : null, Math.Min(artW, artH * 1.5f), artH, acting && !down);
            var pic = V.Box(null,
                V.Box(null, art).St(new Style().Fill().J(Justify.End).Al(Align.Center).Opacity(down ? 0.35f : 1f)),
                V.Text("L" + f.level, "badge" + (f.side == 0 ? " badge-hazard" : "")).St(new Style().Abs(2, 2, null, null).Min(24, 19).Font(FontId.Bold, Theme.Fs(12))),
                V.Box(null, Kit.ElementBadge(f.element, 22)).St(new Style().Abs(null, 2, 2, null)))
                .St(new Style().H(artH).Radius(6).Clip().Bg(Theme.Bg0.A(0.55f)));
            if (f.boss) pic.Add(V.Text("BOSS", null).St(new Style().Abs(30, 3, null, null).Bg(Theme.Bad).Color(Col.White).Font(FontId.Bold, Theme.Fs(11)).Pad(5, 0).Radius(4)));
            if (f.flying && !down) pic.Add(Kit.Icon("up", 14, Theme.Cyan).St(new Style().Abs(null, 26, 6, null)));
            if (down) pic.Add(V.Box(null, V.Text(f.fled ? "FLED" : "DOWN", "stamp").St(new Style().Font(FontId.Display, Theme.Fs(20)).Pad(8, 0).Self(Align.Center).Border(3, Theme.Bad))).St(new Style().Fill().Center()));
            else if (f.st.Count > 0)
            {
                var chips = V.Row(null).St(new Style().Abs(2, null, 2, 2).Clip());
                int shown = 0;
                int maxChips = cw >= 150 ? 3 : 2;
                for (int i = 0; i < f.st.Count && shown < maxChips; i++) { chips.Add(Kit.StatusChip(f.st[i]).Key("s." + f.st[i].id)); shown++; }
                if (f.st.Count > shown) chips.Add(V.Text("+" + (f.st.Count - shown), null).St(new Style().Font(FontId.Bold, Theme.Fs(11.5f)).Color(Theme.Text).Bg(Theme.Bg0.A(0.92f)).Radius(5).Pad(3, 1)));
                pic.Add(chips);
            }

            Col edge = acting ? Theme.Hazard : target ? (friendlyAim ? Theme.Good : Theme.Bad) : f.boss ? Theme.BadDark : Theme.LineSoft;
            int fi = f.idx;
            var card = V.Button(null, () => BattleUnitTap(fi),
                pic,
                V.Text(f.name, "t-cut t-center").St(new Style().Font(FontId.Bold, Theme.Fs(13.5f)).H(nameH).Color(down ? Theme.Faint : Theme.Text)),
                Kit.HpBar(hp, f.maxHp, barH)).Id("unit." + f.idx);
            card.St(new Style().W(cw).H(ch).Margin(0, 3).Pad(acting || target ? 4 : 5).Radius(10).Bg(Theme.Bg1.A(0.9f)).Border(acting || target ? 3 : 2, edge)
                .Opacity(down ? 0.6f : aiming && !target && !acting ? 0.55f : 1f));
            card.sfx = target ? "ui_tap" : "";
            if (btShake.ContainsKey(f.idx)) card.anim = "shake";

            if (target)
            {
                Col tc = friendlyAim ? Theme.Good : Theme.Bad;
                var ret = V.Art((p, w, h, t) => MissionArt.Reticle(p, w, h, tc), "ret:" + tc.Css() + ":" + (int)cw + "x" + (int)ch, cw - 8, ch - 8).St(new Style().Abs(1, 1, null, null));
                if (!Theme.ReducedMotion) ret.anim = "pulse";
                card.Add(ret.Key("ret"));
                card.Add(V.Text(friendlyAim ? "CHOOSE" : "TARGET", null).Key("tl").St(new Style().Abs(0, null, 0, barH + nameH + 12).Self(Align.Center).Text(TextAlign.Center).Font(FontId.Bold, Theme.Fs(12)).Color(friendlyAim ? Col.Hex(0x10240a) : Col.White).Bg(tc)));
            }
            else if (acting)
                card.Add(V.Text(f.side == 0 ? "ACTING" : "ATTACKING", null).Key("al").St(new Style().Abs(0, -9, 0, null).Text(TextAlign.Center).Font(FontId.Bold, Theme.Fs(11)).Color(Theme.HazardInk).Bg(Theme.Hazard).Radius(4).Margin(cw * 0.22f, 0)));

            int nth = 0;
            for (int i = 0; i < btFloats.Count; i++)
            {
                var fl = btFloats[i];
                if (fl.idx != f.idx) continue;
                Col fc = fl.tone == "good" ? Theme.Good : fl.tone == "bad" ? Col.Hex(0xff7a66) : fl.tone == "crit" ? Theme.Hazard : fl.tone == "warn" ? Theme.Hazard : Theme.Text;
                bool big = fl.tone == "bad" || fl.tone == "crit" || fl.tone == "good";
                var node = V.Text(fl.text, null).Key("fl." + fl.n).St(new Style().Font(big ? FontId.Display : FontId.Bold, Theme.Fs(fl.tone == "crit" ? 30 : big ? 26 : 14)).Color(fc)
                    .Bg(Theme.Bg0.A(0.88f)).Radius(6).Pad(8, 0).Border(2, fc).Self(Align.Center));
                node.enter = "slideup";
                card.Add(V.Box(null, node).Key("flh." + fl.n).St(new Style().Abs(0, 6 + nth * 30, 0, null).Al(Align.Center)));
                nth++;
            }
            return card;
        }

        void BattleUnitTap(int idx)
        {
            var b = btB;
            if (b == null || idx < 0 || idx >= b.units.Count) return;
            var f = b.units[idx];
            string why = null;
            if (btWaiting && btAbility != null && b.Current != null && !b.over)
            {
                var def = AbilityData.Get(btAbility);
                if (def != null)
                {
                    var legal = b.Targets(b.Current, def);
                    bool needs = def.target == "one" || def.target == "row" || def.target == "ally";
                    if (needs && legal.Contains(f)) { BattleOrder(def, f); return; }
                    if (needs) why = BattleWhyNot(b, def, f, legal);
                }
            }
            string note = why;
            OpenDialog("fighter", () => FighterDialog(idx, note));
        }

        static string BattleWhyNot(Battle b, AbilityDef def, Fighter f, List<Fighter> legal)
        {
            if (!f.Alive) return f.name + " is already out of it.";
            bool friendly = legal.Count > 0 && legal[0].side == b.Current.side;
            if (friendly != (f.side == b.Current.side)) return def.name + " is meant for " + (friendly ? "your own side." : "the other side.");
            for (int i = 0; i < legal.Count; i++) if (legal[i].Has("taunt")) return legal[i].name + " is taunting: single attacks have to go there first.";
            if (f.Has("cloak")) return f.name + " is hidden and cannot be singled out.";
            if (f.row == 1) return def.name + " cannot reach the back row while their front row stands.";
            return f.name + " is not a legal target for " + def.name + ".";
        }

        VNode FighterDialog(int idx, string note)
        {
            var b = G != null ? (G.ActiveBattle ?? btB) : null;
            if (b == null || idx < 0 || idx >= b.units.Count) return null;
            var f = b.units[idx];
            var body = V.Box(null);
            if (note != null) body.Add(Kit.Note(note, "warn").St(new Style().Margin(0, 0, 0, 10)));
            var tags = V.Row(null).St(new Style().Wrap());
            tags.Add(Kit.Tag("Level " + f.level, Theme.Hazard).St(new Style().Margin(0, 0, 6, 6)));
            tags.Add(Kit.ElementTag(f.element).St(new Style().Margin(0, 0, 6, 6)));
            tags.Add(Kit.Tag(Kit.RowName(f.row), Theme.Dim).St(new Style().Margin(0, 0, 6, 6)));
            if (f.boss) tags.Add(Kit.Tag("Boss", Theme.Bad, "skull").St(new Style().Margin(0, 0, 6, 6)));
            if (f.flying) tags.Add(Kit.Tag("Flying", Theme.Cyan, "up").St(new Style().Margin(0, 0, 6, 6)));
            if (f.structure) tags.Add(Kit.Tag("Defence structure", Theme.Dim, "shield").St(new Style().Margin(0, 0, 6, 6)));
            if (f.summoned) tags.Add(Kit.Tag("Temporary", Theme.Dim, "clock").St(new Style().Margin(0, 0, 6, 6)));
            body.Add(V.Row(null,
                Kit.Photo(Kit.FighterPic(G, f, f.side == 1 ? btWild : null, 120, 112), 140, 132, f.side == 0 ? Theme.Teal : Theme.BadDark).St(new Style().Margin(0, 0, 14, 0)),
                V.Box(null,
                    tags,
                    Kit.HpBar(f.hp, f.maxHp, 20).St(new Style().Margin(0, 2, 0, 8)),
                    V.Row(null,
                        Kit.Stat("Attack", Fmt.Num(f.atk)), Kit.Stat("Defence", Fmt.Num(f.def)), Kit.Stat("Speed", Fmt.Num(f.spd)))).St(new Style().Grow(1).Shrink(1).Basis(0))).St(new Style().Al(Align.Start)));
            if (f.st.Count > 0)
            {
                body.Add(Kit.Section("Conditions"));
                for (int i = 0; i < f.st.Count; i++)
                {
                    var sd = AbilityData.Status(f.st[i].id);
                    body.Add(V.Row(null,
                        Kit.StatusChip(f.st[i]).St(new Style().Margin(0, 2, 8, 0)),
                        V.Text((sd != null ? sd.name + ": " + sd.desc : f.st[i].id) + (f.st[i].turns > 0 ? "  (" + Fmt.Plural(f.st[i].turns, "turn") + ")" : ""), "t-sm t-wrap").St(new Style().Grow(1).Shrink(1).Basis(0)))
                        .Key("st." + f.st[i].id + i).St(new Style().Al(Align.Start).Margin(0, 2)));
                }
            }
            var opts = b.Options(f);
            if (opts.Count > 0)
            {
                body.Add(Kit.Section("What it can do"));
                for (int i = 0; i < opts.Count; i++)
                    body.Add(V.Row(null,
                        Kit.Icon(Kit.AbilityTypeIcon(opts[i].def), 20, Theme.Dim).St(new Style().Margin(0, 2, 8, 0)),
                        V.Text(Kit.Bold(opts[i].def.name) + "  " + (opts[i].def.desc ?? "") + (opts[i].cooldown > 0 ? "  (ready in " + Fmt.Plural(opts[i].cooldown, "turn") + ")" : ""), "t-sm t-wrap").St(new Style().Grow(1).Shrink(1).Basis(0)))
                        .Key("ab." + opts[i].def.id).St(new Style().Al(Align.Start).Margin(0, 2)));
            }
            var d = Kit.Dialog(f.name, V.Scroll(null, body).Key("fighter.scroll").St(new Style().Max(null, 470)),
                Kit.Primary("btn.fighter.ok", "Noted", () => CloseModal("fighter")));
            d.St(new Style().W(Math.Min(620, CanvasWidth - 80)));
            return d;
        }

        // ------------------------------------------------------------------ bottom: the log and the orders

        VNode BattleBottom(Battle b)
        {
            bool coach = CoachPad() > 0;
            // DAVE's bubble and the orientation coach both dock bottom-left: the log sits under them so the orders never do
            float logW = 552;
            // newest first: a scroller keeps its place, and the place that matters is the latest line
            var lines = V.Box(null);
            for (int i = btLog.Count - 1; i >= 0; i--)
            {
                var l = btLog[i];
                bool latest = i == btLog.Count - 1;
                if (l.tone == "round")
                {
                    lines.Add(V.Row("row",
                        V.Box(null).St(new Style().Grow(1).H(2).Bg(Theme.LineSoft)),
                        V.Text(l.text.ToUpperInvariant(), "t-cap").St(new Style().Margin(8, 0).Font(FontId.Bold, Theme.Fs(12))),
                        V.Box(null).St(new Style().Grow(1).H(2).Bg(Theme.LineSoft))).Key("l" + l.n).St(new Style().Margin(0, 3)));
                    continue;
                }
                Col c = l.tone == "good" ? Theme.Good : l.tone == "bad" ? Theme.Bad : l.tone == "hurt" ? Col.Hex(0xf2a08f) : l.tone == "note" ? Theme.Hazard : l.tone == "ours" ? Theme.Cyan : l.tone == "theirs" ? Col.Hex(0xf0c9a0) : Theme.Dim;
                string mark = l.tone == "ours" || l.tone == "theirs" ? ">" : l.tone == "note" ? "!" : " ";
                lines.Add(V.Row(null,
                    V.Text(mark, null).St(new Style().W(14).Font(FontId.Typewriter, Theme.Fs(14.5f)).Color(c)),
                    V.Text(l.text, "t-wrap").St(new Style().Font(FontId.Typewriter, Theme.Fs(14.5f)).Color(c).Grow(1).Shrink(1).Basis(0)))
                    .Key("l" + l.n).St(new Style().Al(Align.Start).Margin(0, 1).Opacity(latest ? 1f : 0.82f)));
            }
            if (btLog.Count == 0) lines.Add(V.Text("Both sides are looking at each other. Somebody coughs.", "t-wrap c-dim").St(new Style().Font(FontId.Typewriter, Theme.Fs(14.5f))));
            var log = V.Box(null,
                V.Text("COMBAT LOG  ·  NEWEST FIRST", "t-cap").St(new Style().Font(FontId.Bold, Theme.Fs(12)).Margin(0, 0, 0, 4)),
                V.Scroll(null, lines).Key("battle.log").St(new Style().Grow(1).Shrink(1).Basis(0)))
                .Key("bt.log").St(new Style().W(logW).Bg(Theme.Bg0.A(0.94f)).Border(2, Theme.LineSoft).Radius(12).Pad(12, 8, 10, coach ? 8 + CoachPad() : 8).Margin(0, 0, 10, 0));

            var cmd = BattleCommand(b);
            return V.Row(null, log, cmd).Key("bt.bottom").St(new Style().H(BtBottomH + SafeBottom).Pad(12 + SafeLeft, 0, 12 + SafeRight, 10 + SafeBottom));
        }

        VNode CaptureNote(Battle b)
        {
            if (b.kind != "capture" && b.kind != "tutorial" && b.kind != "breach") return null;
            string text; Col c = Theme.Good; string icon = "aliens";
            if (b.kind == "breach") text = "Win and it goes back in its cell.";
            else if (!G.HasAlienSpace()) { text = "Containment is full: even a win cannot hold it."; c = Theme.Bad; icon = "warn"; }
            else if (b.kind == "tutorial") text = "Win and it goes straight into containment.";
            else
            {
                float lost = Game.CaptureAfterLossChance(b.captureBonus);
                text = "Win = captured.  Nets landed: " + b.captureBonus + (lost > 0 ? "  ·  if the fight is lost: " + Fmt.Pct(lost) : "  ·  no net, no second chance");
            }
            return V.Row(null,
                Kit.Icon(icon, 16, c).St(new Style().Margin(0, 0, 6, 0)),
                V.Text(text, "t-cut").St(new Style().Font(FontId.Bold, Theme.Fs(13.5f)).Color(c).Shrink(1)))
                .Key("capnote").St(new Style().Al(Align.Center).Bg(Theme.Bg0).Border(2, c.A(0.7f)).Radius(8).Pad(8, 3).Shrink(1));
        }

        VNode BattleCommand(Battle b)
        {
            var panel = V.Box(null).Key("bt.cmd").St(new Style().Grow(1).Shrink(1).Basis(0).Bg(Theme.Bg1.A(0.95f)).Border(2, btWaiting ? Theme.Hazard : Theme.Line).Radius(12).Pad(10, 8));
            var cur = b.Current;
            var cap = CaptureNote(b);
            if (!btWaiting || cur == null || b.over)
            {
                Fighter actor = btActor >= 0 && btActor < b.units.Count ? b.units[btActor] : null;
                string head, sub;
                if (b.over) { head = "It is over."; sub = "Counting heads, limbs and loot."; }
                else if (btAuto) { head = "AUTO is giving the orders"; sub = "Tap AUTO again to take the squad back before they do anything else clever."; }
                else if (actor != null && actor.side == 1) { head = actor.name + " is making a move"; sub = "The other side does not wait to be asked."; }
                else if (actor != null && actor.structure) { head = actor.name + " fires on its own"; sub = "Defence structures do not take orders. They barely take maintenance."; }
                else { head = "Stand by"; sub = "Your next unit will ask for orders in a moment."; }
                panel.Add(V.Row(null,
                    actor != null ? V.Box(null, V.Box(null, Kit.FighterPic(G, actor, actor.side == 1 ? btWild : null, 56, 56)).St(new Style().Fill().J(Justify.End).Al(Align.Center))).St(new Style().Size(64, 64).Radius(10).Bg(Theme.Bg0).Border(2, actor.side == 0 ? Theme.Good : Theme.Bad).Clip().Margin(0, 0, 12, 0)) : null,
                    V.Box(null,
                        V.Text(head, "t-h3 t-cut"),
                        V.Text(sub, "t-sm c-dim t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0)),
                    Kit.Icon("clock", 26, Theme.Faint)).St(new Style().Al(Align.Center)));
                panel.Add(V.Spacer());
                if (cap != null) panel.Add(V.Row(null, cap));
                return panel;
            }

            var opts = b.Options(cur);
            AbilityOption chosen = null;
            for (int i = 0; i < opts.Count; i++) if (opts[i].def.id == btAbility) chosen = opts[i];
            string hint = chosen == null ? "Choose an action."
                : chosen.def.desc + "  " + (chosen.needsTarget ? "Now tap a highlighted " + (chosen.targetsAllies ? "ally." : "target.") : "");
            var head2 = V.Row(null,
                V.Box(null, V.Box(null, Kit.FighterPic(G, cur, null, 44, 44)).St(new Style().Fill().J(Justify.End).Al(Align.Center))).St(new Style().Size(50, 50).Radius(25).Bg(Theme.Bg0).Border(2, Theme.Hazard).Clip().Margin(0, 0, 10, 0)),
                V.Box(null,
                    V.Row("row", V.Text(cur.name + ": your orders?", "t-bold t-cut").St(new Style().Shrink(1)), cap != null ? cap.St(new Style().Margin(10, 0, 0, 0)) : null),
                    V.Text(hint, "t-cut c-dim").St(new Style().Font(FontId.Body, Theme.Fs(15)))).St(new Style().Grow(1).Shrink(1).Basis(0)))
                .St(new Style().Al(Align.Center).Margin(0, 0, 0, 6));
            if (chosen != null && !chosen.needsTarget)
            {
                var def = chosen.def;
                head2.Add(Kit.Btn("btn.abil.confirm", "Use " + def.name, () => BattleOrder(def, null), "primary", "check").St(new Style().Pad(14, 4).Margin(8, 0, 0, 0).Font(FontId.Bold, Theme.Fs(17)).Max(260, null)));
            }
            panel.Add(head2);

            var row = V.Row(null).St(new Style().Grow(1).Shrink(1).Basis(0));
            for (int i = 0; i < opts.Count; i++)
            {
                var o = opts[i];
                bool on = chosen == o;
                string off = null;
                if (o.cooldown > 0) off = o.def.name + " needs " + Fmt.Plural(o.cooldown, "more turn") + " to recharge.";
                else if (o.needsTarget && b.Targets(cur, o.def).Count == 0) off = "Nothing is in reach of " + o.def.name + " right now.";
                Col ink = on ? Theme.HazardInk : Theme.Text;
                var btn = V.Button(null, null,
                    V.Text(o.def.name, (o.def.name.IndexOf(' ') > 0 ? "t-wrap" : "t-cut") + " t-center").St(new Style().Font(FontId.Bold, Theme.Fs(16.5f)).Color(ink)),
                    V.Row(null,
                        Kit.Icon(Kit.AbilityTypeIcon(o.def), 15, on ? Theme.HazardInk : Theme.Dim).St(new Style().Margin(0, 0, 5, 0)),
                        V.Text(o.cooldown > 0 ? "Ready in " + o.cooldown : Kit.AbilityTargetWord(o.def), "t-cut").St(new Style().Font(FontId.Body, Theme.Fs(13)).Color(on ? Theme.HazardInk : Theme.Dim).Shrink(1)))
                        .St(new Style().J(Justify.Center).Al(Align.Center).Margin(0, 2, 0, 0)),
                    o.def.cd > 0 ? V.Text(o.cooldown > 0 ? "RECHARGING" : "COOLDOWN " + o.def.cd, "t-center").St(new Style().Font(FontId.Bold, Theme.Fs(10.5f)).Color(on ? Theme.HazardInk : Theme.Faint).Spacing(0.6f)) : null)
                    .Id("abil." + o.def.id);
                btn.St(new Style().Grow(1).Shrink(1).Basis(0).Min(Theme.Touch, Theme.Touch).Max(230, null).J(Justify.Center).Margin(i == 0 ? 0 : 6, 0, 0, 0).Radius(10).Pad(6, 4)
                    .Bg(on ? Theme.Hazard : Theme.Bg3).Border(2, on ? Theme.HazardDark : Theme.Line));
                string aid = o.def.id;
                Kit.Wire(btn, () => { btAbility = btAbility == aid ? null : aid; }, off);
                btn.sfx = "ui_tab";
                row.Add(btn);
            }
            if (opts.Count == 0) row.Add(Kit.Dim("This unit has nothing it can do. Switch on AUTO and it will work that out for itself."));
            panel.Add(row);
            return panel;
        }

        // ------------------------------------------------------------------ the result

        VNode BattleResult(BattleOutcome o)
        {
            float W = CanvasWidth, H = CanvasHeight;
            string kind = o.kind;
            var root = V.Box("screen");
            root.Add(V.Art((p, w, h, t) => MissionArt.Backdrop(p, w, h, kind, "", t), "bd:" + kind + "::" + (int)W + ":" + MissionArt.BackdropIsReal, W, H).St(new Style().Abs(0, 0, null, null)));
            root.Add(V.Box(null).St(new Style().Fill().Bg(Theme.Scrim)));

            string stamp = o.won ? "Victory" : o.retreated ? "Withdrew" : o.timedOut ? (kind == "extinction" ? "Held" : "Stalemate") : "Defeat";
            string tone = o.won ? "good" : o.retreated ? "ink" : o.timedOut ? "hazard" : "bad";

            var head = V.Row(null,
                V.Box(null,
                    V.Text((kind == "extinction" ? "AFTERMATH REPORT" : "AFTER-ACTION REPORT") + "  ·  " + (o.title ?? "").ToUpperInvariant(), "t-type-sm c-inkdim t-cut"),
                    V.Text(o.headline, "t-h1 c-ink t-wrap").St(new Style().Font(FontId.Display, Theme.Fs(40))),
                    V.Text(Fmt.Plural(Math.Max(1, o.rounds), "round") + (o.mvp != "" ? "  ·  most useful: " + o.mvp : ""), "t-type-sm c-inkdim t-cut")).St(new Style().Grow(1).Shrink(1).Basis(0).Margin(0, 0, 12, 0)),
                Kit.BigStamp(stamp, tone, -7, 44)).St(new Style().Al(Align.Start));

            var left = V.Box(null);
            left.Add(Kit.PaperHead("1. What happened"));
            for (int i = 0; i < o.lines.Count; i++)
                if (!string.IsNullOrEmpty(o.lines[i])) left.Add(V.Text(o.lines[i].Trim(), "t-type c-ink t-wrap").Key("ln" + i).St(new Style().Margin(0, 0, 0, 6)));
            if (o.lines.Count == 0) left.Add(V.Text(o.won ? "It went about as well as these things can." : "It did not go to plan. There was a plan.", "t-type c-ink t-wrap"));

            bool spoils = false;
            int cascade = 0;                                  // the proceeds land one after another, after the stamp
            var haul = V.Row(null).St(new Style().Wrap().Al(Align.Center));
            foreach (var kv in o.loot)
                if (kv.Value >= 0.5)
                {
                    spoils = true;
                    haul.Add(V.Row(null,
                        Kit.ResIcon(kv.Key, 22).St(new Style().Margin(0, 0, 5, 0)),
                        V.Text("+" + Fmt.Num(kv.Value), "t-bold c-ink"),
                        V.Text(RoomData.ResName(kv.Key), "t-type-sm c-inkdim").St(new Style().Margin(5, 0, 0, 0)))
                        .Key("r." + kv.Key).St(new Style().Al(Align.Center).Bg(Theme.PaperDark).Border(2, Theme.PaperLine).Radius(6).Pad(8, 3).Margin(0, 0, 6, 6))
                        .Enter(Theme.ReducedMotion ? null : "pop", 0.3f + 0.07f * cascade++));
                }
            foreach (var kv in o.stock)
                if (kv.Value > 0)
                {
                    spoils = true;
                    haul.Add(V.Row(null, Kit.Icon("gift", 20, Theme.Ink).St(new Style().Margin(0, 0, 5, 0)), V.Text("+" + kv.Value + " " + Game.StockName(kv.Key), "t-bold c-ink"))
                        .Key("s." + kv.Key).St(new Style().Al(Align.Center).Bg(Theme.PaperDark).Border(2, Theme.PaperLine).Radius(6).Pad(8, 3).Margin(0, 0, 6, 6))
                        .Enter(Theme.ReducedMotion ? null : "pop", 0.3f + 0.07f * cascade++));
                }
            if (spoils || o.itemName != "")
            {
                left.Add(Kit.PaperHead("2. Proceeds"));
                if (spoils) left.Add(haul);
                if (o.itemName != "") left.Add(V.Row("row", Kit.Icon("gift", 22, Theme.Ink).St(new Style().Margin(0, 0, 8, 0)), V.Text("Found: " + o.itemName, "t-bold c-ink t-wrap").St(new Style().Grow(1).Shrink(1).Basis(0))).St(new Style().Margin(0, 2)));
            }

            var caught = o.capturedAlienId >= 0 ? G.AlienRef("a" + o.capturedAlienId) : null;
            if (caught != null)
            {
                var sp = SpeciesData.Get(caught.species);
                var photo = Kit.Photo(Kit.AlienArt(G, caught, 150, 120, true), 176, 140, Theme.Rarity(G.AlienRarity(caught)));
                if (!Theme.ReducedMotion) photo.enter = "pop";
                left.Add(Kit.PaperHead("New arrival"));
                left.Add(V.Row(null,
                    photo.St(new Style().Margin(0, 0, 14, 0)),
                    V.Box(null,
                        V.Text(caught.name, "t-h3 c-ink t-wrap"),
                        V.Text(G.SpeciesName(caught) + "  ·  level " + caught.level, "t-type c-ink t-wrap"),
                        V.Row(null, Kit.RarityTag(G.AlienRarity(caught)).St(new Style().Bg(Theme.Bg1).Margin(0, 4, 6, 0)), Kit.ElementTag(G.AlienStats(caught).element).St(new Style().Bg(Theme.Bg1).Margin(0, 4, 0, 0))).St(new Style().Wrap()),
                        V.Text(sp != null && !string.IsNullOrEmpty(sp.tagline) ? sp.tagline : "It has been shown to its cell and is reviewing the facilities.", "t-type-sm c-inkdim t-wrap").St(new Style().Margin(0, 6, 0, 0)))
                        .St(new Style().Grow(1).Shrink(1).Basis(0))).St(new Style().Al(Align.Start)));
            }

            var right = V.Box(null);
            right.Add(Kit.PaperHead("The squad"));
            bool anyone = false;
            int squadRow = 0;
            foreach (var kv in o.xp)
            {
                string r = kv.Key;
                if (!G.UnitExists(r)) continue;
                anyone = true;
                bool hurt = o.injured.Contains(r), lvl = o.levelled.Contains(r);
                long inj = G.UnitInjuredUntil(r);
                if (inj > G.Now) Live();
                right.Add(V.Row("row",
                    V.Box(null, V.Box(null, Kit.Portrait(G, r, 44, 44)).St(new Style().Fill().J(Justify.End).Al(Align.Center))).St(new Style().Size(48, 48).Radius(6).Bg(Theme.PaperDark).Border(2, Theme.PaperLine).Clip().Margin(0, 0, 10, 0)),
                    V.Box(null,
                        V.Row("row",
                            V.Text(G.UnitName(r), "t-bold c-ink t-cut").St(new Style().Shrink(1)),
                            lvl ? V.Text("LEVEL " + G.UnitLevel(r) + "!", null).St(new Style().Font(FontId.Bold, Theme.Fs(12.5f)).Color(Theme.HazardInk).Bg(Theme.Hazard).Radius(5).Pad(6, 1).Margin(8, 0, 0, 0))
                                .Enter(Theme.ReducedMotion ? null : "stamp", 0.55f + 0.08f * squadRow) : null),
                        V.Text("+" + kv.Value + " XP" + (lvl ? "" : "  ·  level " + G.UnitLevel(r)), "t-type-sm c-inkdim t-cut")).St(new Style().Grow(1).Shrink(1).Basis(0)),
                    hurt
                        ? V.Row("row", Kit.Icon("medicine", 16, Theme.BadInk).St(new Style().Margin(0, 0, 4, 0)), V.Text(inj > G.Now ? "Infirmary " + Fmt.Time((inj - G.Now) / 1000.0) : "Knocked out", null).St(new Style().Font(FontId.Bold, Theme.Fs(14.5f)).Color(Theme.BadInk)))
                        : V.Row("row", Kit.Icon("check", 16, Theme.GoodDark).St(new Style().Margin(0, 0, 4, 0)), V.Text("On their feet", null).St(new Style().Font(FontId.Bold, Theme.Fs(14.5f)).Color(Theme.GoodDark))))
                    .Key("u." + r).St(new Style().Margin(0, 0, 0, 6))
                    .Enter(Theme.ReducedMotion ? null : "slideleft", 0.2f + 0.06f * squadRow++));
            }
            if (!anyone) right.Add(V.Text("Nobody on the payroll was involved. Convenient.", "t-type c-inkdim t-wrap"));
            if (kind == "extinction" && !btRunOver && !G.S.runOver)
                right.Add(Kit.PaperFact("Next one", G.ExtinctionDue() || G.DaysToExtinction() <= 0
                    ? "Day " + G.NextExtinctionDay() + ", which has already been. It is waiting outside and it has brought a book."
                    : "Day " + G.NextExtinctionDay() + ", in " + Fmt.Plural(G.DaysToExtinction(), "day") + ". They are nothing if not punctual.").St(new Style().Margin(0, 8, 0, 0)));
            if (btRunOver)
                right.Add(V.Box(null, V.Text("HARDCORE: this run ends here. The records office has been informed.", "t-type c-bad-ink t-wrap")).St(new Style().Border(2, Theme.Bad).Radius(4).Pad(8).Margin(0, 8, 0, 0)));

            float pw = Math.Min(1120, W - 64 - SafeLeft - SafeRight);
            var paper = Kit.Paper(kind == "extinction" ? "Form 69-X" : "Form 12c",
                head,
                Kit.PaperRule(),
                V.Row(null,
                    V.Scroll(null, left).Key("result.left").St(new Style().Grow(1.25f).Shrink(1).Basis(0).Margin(0, 0, 18, 0)),
                    V.Box(null).St(new Style().W(2).Bg(Theme.PaperLine).Margin(0, 0, 18, 0)),
                    V.Scroll(null, right).Key("result.right").St(new Style().Grow(1).Shrink(1).Basis(0)))
                    .St(new Style().Grow(1).Shrink(1).Basis(0)));
            paper.St(new Style().Grow(1).Shrink(1).Basis(0));

            var buttons = V.Row(null).St(new Style().Margin(0, 10, 0, 0).Al(Align.Center));
            buttons.Add(V.Spacer());
            if (kind == "tutorial" && !o.won && !btRunOver)
                buttons.Add(Kit.Secondary("btn.result.retry", "Try Again", () => { btOutcome = null; }, "battle").St(new Style().Margin(0, 0, 10, 0)));
            if (caught != null && !btRunOver)
                buttons.Add(Kit.Secondary("btn.result.specimen", "Meet " + caught.name, () =>
                {
                    int cid = caught.id;
                    BattleLeave();
                    if (G != null && ScreenLocked("specimens") == null) Go("specimens", cid.ToString());
                }, "aliens").St(new Style().Margin(0, 0, 10, 0).Max(320, null)));
            buttons.Add(Kit.Primary("btn.result.ok", btRunOver ? "Face The Music" : o.won ? "Carry On" : "Regroup", BattleLeave, "check"));

            var holder = V.Box(null, paper, buttons).Key("result").St(new Style().Abs((W - pw) / 2f, 20 + SafeTop, null, 16 + SafeBottom + CoachPad()).W(pw));
            if (!Theme.ReducedMotion) holder.enter = "pop";
            root.Add(holder);
            return root;
        }

        // ------------------------------------------------------------------ tutorial pointer

        string BattleTutorialTarget()
        {
            if (G.S.battle != null)
            {
                var b = btB;
                if (b == null || !btWaiting || b.Current == null) return null;
                var opts = b.Options(b.Current);
                AbilityOption chosen = null;
                for (int i = 0; i < opts.Count; i++) if (opts[i].def.id == btAbility) chosen = opts[i];
                if (chosen == null) { string d = BattleDefaultAbility(b, b.Current); return d != null ? "abil." + d : null; }
                if (!chosen.needsTarget) return "btn.abil.confirm";
                var legal = b.Targets(b.Current, chosen.def);
                return legal.Count > 0 ? "unit." + legal[0].idx : null;
            }
            if (btOutcome != null) return "btn.result.ok";
            return sqPick.Count == 0 ? "btn.squad.best" : "btn.battle.start";
        }
    }
}
