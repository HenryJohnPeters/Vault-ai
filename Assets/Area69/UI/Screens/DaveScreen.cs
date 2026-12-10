using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// DAVE's console: his face on the big monitor, his mood, a button for making conversation, the minutes of what
    /// he has said, and the module rack. Module costs, requirements and installation are Game.Dave's
    /// (ModuleBlocker / BuyModule); the lines he speaks are his own (DaveAmbient / DaveLinePeek).
    /// </summary>
    public sealed partial class UiApp
    {
        string daveTab = "modules";         // modules | minutes
        string daveTalk;                    // the line on the big screen
        int daveTalkCount;
        readonly List<string> daveSaid = new List<string>();    // this sitting's conversation, newest first
        Game daveSaidFor;

        static string DaveMoodWord(int mood)
        {
            return mood < 20 ? "Sulking" : mood < 40 ? "Passive-aggressive" : mood < 60 ? "Professionally smug" : mood < 80 ? "Pleased with himself" : "Insufferable";
        }

        static string DaveMoodFace(int mood) { return mood < 20 ? "sad" : mood < 45 ? "calm" : mood < 80 ? "smug" : "proud"; }

        void TalkToDave()
        {
            if (G == null) return;
            if (daveSaidFor != G) { daveSaid.Clear(); daveSaidFor = G; }
            string line = null;
            if (G.TutorialDone && !G.S.runOver)
            {
                // he looks at the facility and picks the most useful grumble; the bubble would only repeat this screen
                G.DaveAmbient();
                line = TakeDaveSignal(null);
            }
            if (string.IsNullOrEmpty(line) || line == daveTalk)
            {
                for (int tries = 0; tries < 4; tries++)
                {
                    line = G.DaveLinePeek("idle", null, (uint)(G.S.dave.linesSaid * 31 + daveTalkCount * 7919 + tries));
                    if (line != daveTalk) break;
                }
            }
            daveTalkCount++;
            if (string.IsNullOrEmpty(line)) line = "…";
            daveTalk = line;
            daveSaid.Insert(0, line);
            if (daveSaid.Count > 12) daveSaid.RemoveAt(daveSaid.Count - 1);
            P.Voice("dave", line, Rng.Hash(line));
        }

        /// <summary>What a module does, in plain words, generated from the modifiers it actually installs.</summary>
        static string ModulePlain(DaveModuleDef def)
        {
            var parts = new List<string>();
            foreach (var kv in def.mods)
            {
                float v = kv.Value;
                switch (kv.Key)
                {
                    case "auto.collect": parts.Add("Finished production crates are collected without you tapping them."); break;
                    case "auto.forecast": parts.Add("Shows exactly who is coming in the next Extinction Event and what they are weak to."); break;
                    case "auto.assign": parts.Add("Idle staff are put into the best free post automatically."); break;
                    case "offline.hours": parts.Add("The facility keeps producing for " + Fmt.Num(v) + " more hours while the game is closed."); break;
                    case "auto.repeat": parts.Add("Returning expeditions get a one-tap Send Again, and finished training courses repeat while resources last."); break;
                    case "auto.repair": parts.Add("Damaged rooms begin their own repairs as soon as the materials are there."); break;
                    case "auto.floor": parts.Add("Production rooms with nobody in them still run at " + Fmt.Pct(v) + " speed."); break;
                    case "morale": parts.Add("Facility morale is " + Fmt.Num(v) + " higher, all the time."); break;
                    case "auto.research": parts.Add("When a research project finishes, the next affordable one in the same field starts by itself."); break;
                    case "defence.struct": parts.Add("Defence structures are " + Fmt.Pct(v) + " stronger."); break;
                    default: parts.Add(Fmt.Cap(kv.Key.Replace('.', ' ')) + " +" + Fmt.Num(v) + "."); break;
                }
            }
            return parts.Count == 0 ? "Purely decorative. DAVE insists otherwise." : string.Join(" ", parts.ToArray());
        }

        VNode DaveScreen()
        {
            var S = G.S;
            if (daveSaidFor != G) { daveSaid.Clear(); daveSaidFor = G; daveTalk = null; }
            int mood = Math.Max(0, Math.Min(100, S.dave.mood));
            string face = DaveMoodFace(mood);
            string line = daveTalk ?? (!string.IsNullOrEmpty(S.dave.lastLine) ? S.dave.lastLine : "Console ready. I have been ready for some time. Nobody asked.");
            bool blink = !Theme.ReducedMotion && ((int)(Time * 2) % 2 == 0);
            if (!Theme.ReducedMotion) Live();

            // ---- the glass
            var speech = V.Box(null);
            // scrollback: what was said earlier in this sitting, oldest first, dimmer
            for (int i = Math.Min(daveSaid.Count - 1, 4); i >= 1; i--)
                speech.Add(Kit.Term("> " + daveSaid[i], true, Theme.Cyan.A(0.45f)).Key("old" + (daveTalkCount - i)).St(new Style().Margin(0, 0, 0, 6)));
            var now = Kit.Term("> " + line + (blink ? " █" : "  "), false).Key("dave.line." + daveTalkCount);
            if (!Theme.ReducedMotion && daveTalk != null) now.enter = "fade";
            speech.Add(now);
            var glass = Kit.Crt(
                V.Row(null,
                    Kit.DaveScreen(190, face, true).St(new Style().Margin(0, 0, 14, 0)),
                    V.Box(null,
                        Kit.Term("D.A.V.E.", false, Theme.Cyan).St(new Style().Font(FontId.Terminal, Theme.Fs(44))),
                        Kit.Term("FACILITY ADMINISTRATION INTELLIGENCE", true, Theme.Cyan.A(0.75f)),
                        Kit.Gap(8),
                        Kit.Term("MOOD: " + DaveMoodWord(mood).ToUpperInvariant(), true),
                        Kit.Bar(mood / 100f, Theme.Cyan, null, 12).St(new Style().Margin(0, 3, 0, 6)),
                        Kit.Term("MODULES " + S.dave.modules.Count + "/" + MetaData.DaveModules.Count + "   REMARKS " + S.dave.linesSaid, true, Theme.Cyan.A(0.75f))).St(new Style().Grow(1).Shrink(1).Basis(0))).St(new Style().Al(Align.Center)),
                V.Box(null).St(new Style().H(2).Bg(Theme.Cyan.A(0.4f)).Margin(0, 10, 0, 8)),
                DaveStatus(),
                V.Box(null, V.Spacer(), V.Scroll(null, speech).Key("dave.speech").St(new Style().Shrink(1))).St(new Style().Grow(1).Shrink(1).Basis(0).J(Justify.End)),
                Kit.Btn("btn.dave.talk", "Talk To DAVE", TalkToDave, "secondary", "dave").Cls("btn-wide").St(new Style().Margin(0, 8, 0, 0).Border(2, Theme.Cyan)));
            glass.St(new Style().W(Math.Min(500, CanvasWidth * 0.4f)).Margin(0, 0, 16, 0));

            // ---- the rack and the minutes
            var tabs = Kit.TabsBadged("tab.dave", new[] { "modules", "minutes" }, new[] { "Module Rack", "Minutes" }, daveTab, v => { daveTab = v; },
                new[] { "craft", "report" }, new[] { ModulesAffordable(), 0 });
            var right = V.Box(null, tabs, Kit.Gap(10), daveTab == "minutes" ? DaveMinutes() : DaveModules()).St(new Style().Grow(1).Shrink(1).Basis(0));

            return Kit.Screen("DAVE", "Console  ·  he can hear you typing", V.Row(null, glass, right).St(new Style().Grow(1).Shrink(1).Basis(0)),
                ResStrip("data", "circuits", "vouchers"));
        }

        /// <summary>
        /// The facility at a glance, as DAVE's status readout on the glass: dot-leader lines in the terminal face,
        /// anything that wants attention in hazard yellow.
        /// </summary>
        VNode DaveStatus()
        {
            var S = G.S;
            int beds = G.PopCap(), cells = G.AlienCap(), loose = G.LooseAliens().Count, pending = G.PendingIncidentCount(), days = G.DaysToExtinction();
            float pf = G.PowerFactor();
            double net = Math.Round(G.PowerSupply() - G.PowerDemand());
            var box = V.Box(null).Key("dave.status").St(new Style().Margin(0, 0, 0, 8));
            box.Add(Kit.Term("SYSTEM STATUS  ·  DAY " + S.day.survivalDay, true, Theme.Cyan.A(0.75f)).Key("st.head").St(new Style().Margin(0, 0, 0, 2)));
            StatusLine(box, "STAFF", S.humans.Count + "/" + beds + (S.humans.Count >= beds ? "  NO BEDS" : ""), S.humans.Count >= beds);
            StatusLine(box, "SPECIMENS", S.aliens.Count + "/" + cells + (loose > 0 ? "  " + loose + " LOOSE" : "  CONTAINED"), loose > 0);
            StatusLine(box, "POWER", net.ToString("+0;-0;0") + (pf < 0.999f ? "  BROWN-OUT" : "  NOMINAL"), pf < 0.999f);
            StatusLine(box, "INCIDENTS", pending > 0 ? pending + " UNSIGNED" : "NONE. SUSPICIOUS.", pending > 0);
            StatusLine(box, "EXTINCTION", G.ExtinctionDue() || days <= 0 ? "DUE NOW" : Fmt.Plural(days, "DAY", "DAYS"), G.ExtinctionDue() || days <= 1);
            return box;
        }

        static void StatusLine(VNode box, string label, string value, bool warn)
        {
            box.Add(Kit.Term(label.PadRight(11, '.') + " " + value, true, warn ? Theme.Hazard : Theme.Cyan.A(0.9f)).Key("st." + label));
        }

        int ModulesAffordable()
        {
            int n = 0;
            for (int i = 0; i < MetaData.DaveModules.Count; i++)
                if (!G.HasModule(MetaData.DaveModules[i].id) && G.ModuleBlocker(MetaData.DaveModules[i]) == null) n++;
            return n;
        }

        VNode DaveModules()
        {
            var col = V.Box(null);
            // installable first, then locked, then installed
            var order = new List<DaveModuleDef>(MetaData.DaveModules);
            order.Sort((a, b) =>
            {
                int ra = G.HasModule(a.id) ? 2 : G.ModuleBlocker(a) == null ? 0 : 1, rb = G.HasModule(b.id) ? 2 : G.ModuleBlocker(b) == null ? 0 : 1;
                return ra != rb ? ra.CompareTo(rb) : MetaData.DaveModules.IndexOf(a).CompareTo(MetaData.DaveModules.IndexOf(b));
            });
            for (int i = 0; i < order.Count; i++)
            {
                var def = order[i];
                bool owned = G.HasModule(def.id);
                string why = owned ? null : G.ModuleBlocker(def);
                string mid = def.id;
                Col c = owned ? Theme.Good : why == null ? Theme.Cyan : Theme.Dim;

                VNode action = owned
                    ? (VNode)Kit.Tag("Installed", Theme.Good, "check").St(new Style().Self(Align.Center).Margin(12, 0, 0, 0))
                    : Kit.Btn("btn.dave.buy." + def.id, "Install", () => { G.BuyModule(mid); }, why == null ? "primary" : "secondary", "plus", why).St(new Style().Margin(12, 0, 0, 0).W(150));

                var text = V.Box(null,
                    V.Row("row",
                        V.Text(def.name, "t-bold t-wrap").St(new Style().Shrink(1).Font(FontId.Bold, Theme.Fs(20))),
                        V.Text("  CMD " + def.cmd, "t-cap").St(new Style().Margin(8, 0, 0, 0))),
                    V.Text(ModulePlain(def), "t-sm t-wrap"),
                    V.Text("“" + def.desc + "”", "t-sm c-dim t-wrap").St(new Style().Margin(0, 2, 0, 0)));
                if (!owned)
                    text.Add(V.Row(null,
                        Kit.CostRow(G, def.cost),
                        why == null ? null : V.Row("row", Kit.Icon("lock", 18, Theme.Hazard).St(new Style().Margin(6, 0, 6, 0)), V.Text(why, "t-sm c-hazard t-wrap").St(new Style().Grow(1).Shrink(1).Basis(0))).St(new Style().Grow(1).Shrink(1).Basis(180))).St(new Style().Wrap().Al(Align.Center).Margin(0, 5, 0, 0)));
                text.St(new Style().Grow(1).Shrink(1).Basis(0));

                col.Add(V.Row("panel-inset",
                    V.Box(null, Kit.Icon(owned ? "check" : why == null ? "circuits" : "lock", 26, c)).St(new Style().Size(48, 48).Radius(8).Center().Border(2, c).Margin(0, 0, 12, 0)),
                    text, action).Key("mod." + def.id).St(new Style().Margin(0, 0, 0, 8).Al(Align.Center).Pad(12, 8).Border(2, owned ? Theme.GoodDark : why == null ? Theme.Cyan.A(0.6f) : Theme.LineSoft)));
            }
            return V.Box("panel",
                V.Row("row", Kit.Label("MODULES  ·  EACH ONE IS A CHORE YOU STOP DOING", true), V.Text(G.S.dave.modules.Count + " of " + MetaData.DaveModules.Count + " installed", "t-sm c-dim")).St(new Style().Margin(0, 0, 0, 8)),
                Kit.ScrollY("dave.modules", col)).St(new Style().Grow(1).Shrink(1).Basis(0).Pad(16, 12, 8, 8));
        }

        VNode DaveMinutes()
        {
            var col = V.Box(null);
            int n = 0;
            if (daveSaid.Count > 0)
            {
                col.Add(Kit.Term("-- THIS CONVERSATION --", true, Theme.Cyan.A(0.6f)).St(new Style().Margin(0, 0, 0, 4)));
                for (int i = 0; i < daveSaid.Count; i++, n++)
                    col.Add(Kit.Term("> " + daveSaid[i], true).Key("said" + (daveTalkCount - i)).St(new Style().Margin(0, 3)));
            }
            int lastDay = -1;
            var log = G.S.log;
            for (int i = log.Count - 1; i >= 0; i--)
            {
                if (log[i].kind != "dave") continue;
                if (log[i].day != lastDay)
                {
                    lastDay = log[i].day;
                    col.Add(Kit.Term("-- ON THE RECORD, DAY " + lastDay + " --", true, Theme.Cyan.A(0.6f)).Key("d" + lastDay + "." + i).St(new Style().Margin(0, n == 0 ? 0 : 10, 0, 4)));
                }
                col.Add(Kit.Term("> " + log[i].text, true).Key("log" + i + "." + log[i].t).St(new Style().Margin(0, 3)));
                n++;
            }
            if (n == 0)
                return Kit.Crt(V.Spacer(),
                    Kit.Term("NO MINUTES ON FILE.", false).St(new Style().Self(Align.Center)),
                    Kit.Term("DAVE has said nothing of consequence yet. He would like it minuted that this is your fault for not asking.", true, Theme.Cyan.A(0.75f)).St(new Style().Self(Align.Center).Text(TextAlign.Center).Margin(0, 6, 0, 0)),
                    V.Spacer()).St(new Style().Grow(1).Shrink(1).Basis(0));
            return Kit.Crt(
                Kit.Term("MINUTES OF THINGS D.A.V.E. CONSIDERED IMPORTANT", true, Theme.Cyan.A(0.75f)),
                V.Box(null).St(new Style().H(2).Bg(Theme.Cyan.A(0.4f)).Margin(0, 6, 0, 8)),
                Kit.ScrollY("dave.minutes", col)).St(new Style().Grow(1).Shrink(1).Basis(0));
        }
    }
}
