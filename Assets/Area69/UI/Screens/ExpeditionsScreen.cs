using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// Expedition Headquarters: the operations map, the teams in the field, the planner and the debrief.
    /// Every figure on these pages (durations, supplies, odds, blockers, decision consequences) is read from the
    /// Game; the only thing invented here is the radio chatter while a team is still out, which is labelled as such.
    /// </summary>
    public sealed partial class UiApp
    {
        string exLoc = "";
        bool exPlanning;
        int exTier, exMeds;
        string exObjective = "scavenge", exRisk = "balanced", exDoctrine = "balanced";

        float ExBodyW { get { return CanvasWidth - 2 * Theme.Pad - SafeLeft - SafeRight; } }
        float ExBodyH { get { return CanvasHeight - (Theme.HudH + SafeTop + 4) - 2 * Theme.Pad - SafeBottom; } }

        /// <summary>Room to leave clear at the bottom-left of a screen while the orientation coach is docked there.</summary>
        float CoachPad() { return G != null && !G.TutorialDone && !G.S.runOver ? Theme.Touch + 14 : 0; }

        bool ExpeditionsBack()
        {
            if (!exPlanning) return false;
            exPlanning = false;
            SquadForget();
            return true;
        }

        VNode ExpeditionsScreen()
        {
            var planLoc = exPlanning ? WorldData.Loc(exLoc) : null;
            if (planLoc != null) return ExpeditionPlanner(planLoc);
            exPlanning = false;

            float bodyW = ExBodyW, bodyH = ExBodyH;
            float panelW = Math.Max(360, Math.Min(440, bodyW * 0.31f));
            float mapW = bodyW - panelW - 16, mapH = bodyH;
            int slots = G.ExpeditionSlots(), active = G.ActiveExpeditions();
            int ready = 0;
            for (int i = 0; i < G.S.expeditions.Count; i++) if (G.S.expeditions[i].state == "back") ready++;
            string sub = active + " of " + slots + " teams out  ·  map ring " + G.MapTier() + " of 5 scouted" + (ready > 0 ? "  ·  " + Fmt.Plural(ready, "report") + " waiting" : "");

            return Kit.Screen("Expeditions", sub,
                V.Row(null,
                    ExpeditionMap(mapW, mapH).St(new Style().Margin(0, 0, 16, 0)),
                    ExpeditionTeams(panelW, bodyH)).St(new Style().Grow(1).Shrink(1).Basis(0)),
                Kit.InfoDot("btn.exp.help", "How Expeditions Work",
                    "Pick a place on the map, read its file, then assemble a squad. The squad eats on the way, so food and water are packed up front. "
                    + "A team in the field can be called home early from its log, bringing back only what it has found so far. When they return, read the report, make any decisions it asks for and claim the haul."));
        }

        // ------------------------------------------------------------------ the map

        Expedition ExpeditionAt(string locId)
        {
            for (int i = 0; i < G.S.expeditions.Count; i++) if (G.S.expeditions[i].loc == locId && G.S.expeditions[i].state == "out") return G.S.expeditions[i];
            return null;
        }

        VNode ExpeditionMap(float mapW, float mapH)
        {
            var map = V.Box(null).Key("exp.map").St(new Style().Size(mapW, mapH).Radius(12).Clip().Border(2, Theme.Line).Bg(Theme.Bg0));
            bool realMap = MissionArt.MapIsReal;
            map.Add(V.Art((p, w, h, t) => MissionArt.Map(p, w, h, t), "map:" + (int)mapW + "x" + (int)mapH + ":" + realMap, mapW - 4, mapH - 4).St(new Style().Abs(0, 0, null, null)));
            if (!realMap)
                map.Add(V.Box(null, Kit.Plate("AREA 69", Theme.Hazard, 13)).Key("home").St(new Style().Abs(MissionArt.HomeX * mapW - 60, MissionArt.HomeY * mapH + 22, null, null).W(120).Al(Align.Center)));

            var locs = WorldData.Locations;
            bool sheet = ModalOpen("loc");
            for (int i = 0; i < locs.Count; i++)
            {
                var loc = locs[i];
                bool open = G.LocUnlocked(loc);
                bool hot = open && G.IsHot(loc.id);
                bool team = ExpeditionAt(loc.id) != null;
                bool sel = sheet && exLoc == loc.id;
                string id = loc.id;
                var pin = V.Box(null,
                    V.Art((p, w, h, t) => MissionArt.Location(p, w, h, loc, open), "pin:" + loc.id + ":" + open + ":" + MissionArt.LocationIsReal, 52, 52).St(new Style().Opacity(open ? 1f : 0.8f)),
                    open ? V.Text(G.LocLevel(loc, 0, "balanced").ToString(), null).St(new Style().Abs(null, null, -4, -2).Min(22, 20).Pad(4, 0).Radius(10).Bg(Theme.Bg0).Border(2, Theme.Line).Color(Theme.Text).Font(FontId.Bold, Theme.Fs(12.5f)).Text(TextAlign.Center)) : null,
                    hot ? V.Box(null, Kit.Icon("star", 14, Theme.HazardInk)).St(new Style().Abs(null, -6, -6, null).Size(24, 24).Center().Radius(12).Bg(Theme.Hazard).Border(2, Theme.HazardInk)) : null,
                    team ? V.Box(null, Kit.Icon("people", 14, Col.Hex(0x04262b))).St(new Style().Abs(-6, -6, null, null).Size(24, 24).Center().Radius(12).Bg(Theme.Cyan).Border(2, Col.Hex(0x04262b))) : null,
                    sel ? V.Box(null).St(new Style().Abs(-5, -5, -5, -5).Radius(31).Border(3, Theme.Hazard)) : null)
                    .St(new Style().Size(52, 52).Self(Align.Center));
                var marker = V.Button(null, () => OpenLocation(id),
                    pin,
                    Kit.Plate(loc.name, open ? Theme.Text : Theme.Faint, 12.5f).St(new Style().Margin(0, 3, 0, 0).Self(Align.Center).Max(118, null)))
                    .Id("loc." + loc.id);
                marker.St(new Style().Abs(loc.x * mapW - 60, loc.y * mapH - 32, null, null).W(120).Min(null, Theme.Touch).Al(Align.Center));
                marker.sfx = "paper";
                map.Add(marker);
            }

            // the hint only fits beside the legend on a wide map; on a narrow one the legend would cover it
            bool roomForHint = mapW >= 960f * Theme.TextScale;
            map.Add(V.Row(null,
                Kit.Icon("map", 20, Theme.Hazard).St(new Style().Margin(0, 0, 8, 0)),
                V.Text("OPERATIONS MAP", "t-cap c-hazard"),
                roomForHint ? V.Text("TAP A LOCATION FOR ITS FILE", "t-cap").St(new Style().Margin(12, 0, 0, 0)) : null)
                .Key("map.title").St(new Style().Abs(12, 10, null, null).Al(Align.Center).Bg(Theme.Bg0.A(0.86f)).Radius(8).Pad(10, 5)));

            var legend = V.Row(null).Key("map.legend").St(new Style().Abs(null, 10, 12, null).Al(Align.Center).Bg(Theme.Bg0.A(0.86f)).Radius(8).Pad(10, 5));
            legend.Add(LegendItem("lock", Theme.Faint, "Unscouted"));
            legend.Add(LegendItem("star", Theme.Hazard, "Opportunity"));
            legend.Add(LegendItem("people", Theme.Cyan, "Team out"));
            legend.Add(V.Text("7", null).St(new Style().Min(20, 18).Pad(3, 0).Radius(9).Border(2, Theme.Line).Font(FontId.Bold, Theme.Fs(11.5f)).Text(TextAlign.Center).Margin(0, 0, 5, 0)));
            legend.Add(V.Text("Threat level", "c-dim").St(new Style().Font(FontId.Body, Theme.Fs(13.5f))));
            map.Add(legend);
            return map;
        }

        static VNode LegendItem(string icon, Col c, string label)
        {
            return V.Row("row", Kit.Icon(icon, 16, c).St(new Style().Margin(0, 0, 5, 0)), V.Text(label, "c-dim").St(new Style().Font(FontId.Body, Theme.Fs(13.5f)).Margin(0, 0, 12, 0)));
        }

        void OpenLocation(string locId)
        {
            exLoc = locId;
            OpenSheet("loc", LocationSheet);
        }

        // ------------------------------------------------------------------ location file

        VNode LocationSheet()
        {
            var loc = WorldData.Loc(exLoc);
            if (loc == null || G == null) return null;
            bool open = G.LocUnlocked(loc);
            var fd = WorldData.Faction(loc.faction);
            string gate = G.ExpeditionGate(loc.id);
            int level = G.LocLevel(loc, 0, "balanced");
            var body = V.Box(null);

            body.Add(V.Row(null,
                V.Art((p, w, h, t) => MissionArt.Location(p, w, h, loc, open), "pin:" + loc.id + ":" + open + ":" + MissionArt.LocationIsReal, 84, 84).St(new Style().Margin(0, 0, 14, 0)),
                V.Box(null,
                    V.Row(null, Kit.Tag("Ring " + loc.tier, Theme.Dim, "map").St(new Style().Margin(0, 0, 6, 4)),
                        open ? Kit.Tag("Threat " + level, level >= 12 ? Theme.Bad : level >= 5 ? Theme.Hazard : Theme.Good, "skull").St(new Style().Margin(0, 0, 6, 4)) : Kit.Tag("Unscouted", Theme.Faint, "lock").St(new Style().Margin(0, 0, 6, 4))).St(new Style().Wrap()),
                    V.Text(loc.desc ?? "", "t-type-sm c-dim t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0))).St(new Style().Al(Align.Start)));

            if (!open) body.Add(Kit.Note(G.LocLockReason(loc), "warn", "lock").St(new Style().Margin(0, 10, 0, 0)));
            if (open && G.IsHot(loc.id)) body.Add(Kit.Note("Opportunity: +50% loot here today. Somebody left a door open.", "good", "star").St(new Style().Margin(0, 10, 0, 0)));
            var there = ExpeditionAt(loc.id);
            if (there != null) body.Add(Kit.Note("A team is already out here. Back in " + Fmt.Time(G.Remaining(there)) + ".", "dave", "people").St(new Style().Margin(0, 10, 0, 0)));

            // who runs the place
            body.Add(Kit.Section("Controlled by"));
            body.Add(V.Row("row",
                Kit.FactionEmblem(loc.faction, 44).St(new Style().Margin(0, 0, 12, 0)),
                V.Box(null,
                    V.Text(fd != null ? fd.name : "Nobody. The wildlife.", "t-bold t-wrap"),
                    V.Text(fd != null ? "Standing: " + Game.RepName(G.Rep(loc.faction)) : "Standing: it would eat you either way", "t-sm c-dim t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0))));

            // conditions
            body.Add(Kit.Section("Conditions"));
            string hn = null;
            if (!string.IsNullOrEmpty(loc.hazard)) WorldData.HazardNames.TryGetValue(loc.hazard, out hn);
            body.Add(Kit.IconLine(hn != null ? "warn" : "check", hn != null ? "Hazard: " + hn + ". Unprotected squad members are flagged when you pick them." : "No environmental hazard on record.", hn != null ? MissionArt.HazardColour(loc.hazard) : Theme.Dim, "t-sm"));
            body.Add(Kit.IconLine("skull", "Opposition around level " + level + " on a short trip; longer trips go deeper and meet worse.", Theme.Dim, "t-sm"));
            int visits = G.LocVisits(loc.id);
            body.Add(Kit.IconLine("report", visits == 0 ? "No team has been here yet." : Fmt.Plural(visits, "expedition") + " have come back from here.", Theme.Dim, "t-sm"));

            // how long
            body.Add(Kit.Section("Time away"));
            var none = new List<string>();
            string[] tierNames = { "Short", "Standard", "Major" };
            var times = V.Row(null);
            for (int t = 0; t < 3; t++)
            {
                var plan = G.PlanExpedition(loc.id, none, t, "scavenge", "balanced");
                times.Add(V.Box("panel-inset",
                    V.Text(tierNames[t].ToUpperInvariant(), "t-cap t-center"),
                    V.Text(Fmt.Time(plan.seconds), "t-num t-center")).Key("t" + t).St(new Style().Grow(1).Basis(0).Pad(6, 6).Margin(t == 0 ? 0 : 6, 0, 0, 0)));
            }
            body.Add(times);

            // who lives there
            body.Add(Kit.Section("Known hostiles"));
            if (loc.enemies.Length == 0) body.Add(Kit.Dim("Nothing on file. That is rarely good news."));
            else
            {
                var foes = V.Row(null).St(new Style().Wrap());
                var seen = new List<string>();
                for (int i = 0; i < loc.enemies.Length; i++)
                {
                    if (seen.Contains(loc.enemies[i])) continue;
                    seen.Add(loc.enemies[i]);
                    var card = Kit.EnemyCard(WorldData.Enemy(loc.enemies[i]), 0, 94);
                    if (card != null) foes.Add(card.Key("e." + loc.enemies[i]));
                }
                body.Add(foes);
            }

            // what comes back
            body.Add(Kit.Section("Worth carrying home"));
            var loot = new List<KeyValuePair<string, float>>(loc.loot);
            loot.Sort((a, b) => b.Value.CompareTo(a.Value));
            var lootRow = V.Row(null).St(new Style().Wrap().Al(Align.Center));
            for (int i = 0; i < loot.Count; i++)
                lootRow.Add(V.Row("chip", Kit.ResIcon(loot[i].Key, 20).St(new Style().Margin(0, 0, 6, 0)), V.Text(RoomData.ResName(loot[i].Key), "t-sm")).Key(loot[i].Key).St(new Style().Margin(0, 2, 6, 2)));
            for (int i = 0; i < loc.stock.Length; i++)
                if (Array.IndexOf(loc.stock, loc.stock[i]) == i)      // a place can list the same find twice (it is likelier, not different)
                    lootRow.Add(V.Row("chip", Kit.Icon("gift", 18, Theme.Hazard).St(new Style().Margin(0, 0, 6, 0)), V.Text(Game.StockName(loc.stock[i]), "t-sm")).Key("s." + loc.stock[i]).St(new Style().Margin(0, 2, 6, 2)));
            if (lootRow.kids == null) body.Add(Kit.Dim("Nothing anybody would thank you for.")); else { body.Add(Kit.Dim("Most plentiful first.")); body.Add(lootRow); }

            body.Add(Kit.Section("Specimen sightings"));
            var spec = new List<KeyValuePair<string, float>>(loc.specimens);
            spec.Sort((a, b) => b.Value.CompareTo(a.Value));
            if (spec.Count == 0) body.Add(Kit.Dim("None reported. The squad will be relieved."));
            else
            {
                var row = V.Row(null).St(new Style().Wrap());
                for (int i = 0; i < spec.Count; i++)
                {
                    var sp = SpeciesData.Get(spec[i].Key);
                    if (sp == null) continue;
                    bool known = G.S.codex.species.ContainsKey(sp.id);
                    row.Add(V.Box(null,
                        V.Box(null, V.Box(null, known ? Kit.Creature(Kit.TypicalGenome(sp), sp.id, 78, 58) : Kit.Silhouette(sp.id, 78, 58)).St(new Style().Fill().J(Justify.End).Al(Align.Center)))
                            .St(new Style().H(64).Bg(Theme.Bg0).Radius(6).Clip().Border(2, known ? Theme.Rarity(sp.rarity) : Theme.LineSoft)),
                        V.Text(known ? sp.name : "Unidentified", "t-center t-wrap").St(new Style().Font(FontId.Bold, Theme.Fs(13.5f)).Color(known ? Theme.Text : Theme.Faint).Margin(0, 3, 0, 0)),
                        known ? V.Text(SpeciesData.RarityNames[Math.Max(0, Math.Min(4, sp.rarity))], "t-center").St(new Style().Font(FontId.Body, Theme.Fs(12.5f)).Color(Theme.Rarity(sp.rarity))) : null)
                        .Key("sp." + sp.id).St(new Style().W(94).Margin(0, 0, 8, 8)));
                }
                body.Add(row);
            }
            body.Add(Kit.Gap(CoachPad() > 0 ? 8 : 0));

            var footer = Kit.WideBtn("btn.exp.plan", open ? "Assemble Squad" : "Unscouted", () =>
            {
                CloseModal("loc");
                exPlanning = true;
                exTier = 0; exMeds = 0; exObjective = "scavenge"; exRisk = "balanced"; exDoctrine = "balanced";
                SquadOpen("exp:" + loc.id, G.SquadMax("expedition"), false);
            }, "primary", open ? "people" : "lock", gate);
            return Kit.Sheet(loc.name, (fd != null ? fd.name : "Wild country") + "  ·  ring " + loc.tier, body, footer);
        }

        // ------------------------------------------------------------------ teams panel

        VNode ExpeditionTeams(float panelW, float bodyH)
        {
            int slots = G.ExpeditionSlots(), active = G.ActiveExpeditions();
            var list = V.Box(null);
            var exps = G.S.expeditions;
            // reports first: they are the thing waiting on the player
            for (int pass = 0; pass < 3; pass++)
                for (int i = 0; i < exps.Count; i++)
                {
                    var e = exps[i];
                    int order = e.state == "back" ? 0 : e.state == "out" ? 1 : 2;
                    if (order == pass) list.Add(ExpeditionCard(e));
                }
            for (int i = active; i < slots; i++)
                list.Add(V.Row(null,
                    Kit.Icon("plus", 22, Theme.Faint).St(new Style().Margin(0, 0, 10, 0)),
                    V.Box(null,
                        V.Text("Team slot free", "t-bold c-dim"),
                        V.Text("Tap a place on the map to send somebody there.", "t-sm c-faint t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0)))
                    .Key("free." + i).St(new Style().Al(Align.Center).Border(2, Theme.LineSoft).Radius(12).Pad(12, 10).Margin(0, 0, 0, 8).Min(null, Theme.Touch)));
            if (exps.Count == 0 && slots == 0)
                list.Add(Kit.Empty("map", "Nobody Is Outside", "Which, statistically, is why everybody is still alive."));

            var panel = V.Box("panel",
                Kit.Heading("Field Teams", active + " / " + slots + " out", active >= slots ? Theme.Hazard : Theme.Dim),
                V.Scroll(null, list).Key("exp.teams").St(new Style().Grow(1).Shrink(1).Basis(0)),
                PerimeterBlock());
            panel.St(new Style().W(panelW).Pad(14));
            return panel;
        }

        static readonly string[][] exChatter =
        {
            new[] { "Left the car park. Morale: present.", "Setting off. Somebody has brought a flask.", "On the road. Complaints so far: three.", "Radio check. Hearing you loud and reluctantly." },
            new[] { "Arrived. It is worse than the brochure.", "On site. Nothing has attacked us yet, which is suspicious.", "We're here. It smells of damp and consequences.", "At the location. Proceeding with caution and sandwiches." },
            new[] { "Poking about. Found a door. Opening the door.", "Something moved. We are choosing to believe it was the wind.", "Collecting anything not nailed down. Also some nails.", "Busy. Will report when it stops chasing us." },
            new[] { "Heading home. Bags are heavy; consciences, light.", "On our way back. Put the kettle on.", "Returning. Nobody mention the incident.", "Inbound. Counting heads. Recounting heads." },
        };

        /// <summary>Flavour only: something off the radio for a team that is still out (the real story arrives with the report).</summary>
        static string ExpeditionChatter(Expedition e, float progress, int back = 0)
        {
            int phase = Math.Max(0, Math.Min(3, (int)(progress * 4f) - back));
            var lines = exChatter[phase];
            return lines[(int)((e.seed >> (phase * 3)) % (uint)lines.Length)];
        }

        static int ExpeditionPendingDecisions(Expedition e)
        {
            int n = 0;
            if (e.report != null) for (int i = 0; i < e.report.decisions.Count; i++) if (!e.report.decisions[i].resolved) n++;
            return n;
        }

        VNode ExpeditionCard(Expedition e)
        {
            var loc = WorldData.Loc(e.loc);
            string name = loc != null ? loc.name : "Somewhere";
            int id = e.id;
            var top = V.Row(null).St(new Style().Al(Align.Center));
            if (loc != null) top.Add(V.Art((p, w, h, t) => MissionArt.Location(p, w, h, loc, true), "pin:" + loc.id + ":True:" + MissionArt.LocationIsReal, 44, 44).St(new Style().Margin(0, 0, 10, 0)));
            var titles = V.Box(null, Kit.Cut(name, "t-bold").St(new Style().Grow(0).Basis(22)),
                V.Text(Game.ObjectiveName(e.objective) + " · " + Game.RiskName(e.risk), "t-cut c-dim").St(new Style().Font(FontId.Body, Theme.Fs(14.5f))));
            titles.St(new Style().Grow(1).Shrink(1).Basis(0));
            top.Add(titles);

            VNode card;
            if (e.state == "out")
            {
                Live();
                float prog = G.Progress(e);
                card = V.Button("card", () => OpenDialog("exlog", () => ExpeditionLogDialog(id)),
                    top,
                    Kit.Bar(prog, e.delayed ? Theme.Cyan : Theme.Hazard, (e.delayed ? "DELAYED  " : "") + Fmt.Time(G.Remaining(e)), 20).St(new Style().Margin(0, 8, 0, 6)),
                    V.Row("row",
                        Kit.SquadFaces(G, e.squad, 34, 4),
                        V.Text("“" + (e.delayed ? "Running late. Do not wait up." : ExpeditionChatter(e, prog)) + "”", "t-cut c-cyan").St(new Style().Font(FontId.Typewriter, Theme.Fs(14)).Grow(1).Shrink(1).Basis(0).Margin(10, 0, 0, 0))));
                card.sfx = "radio";
            }
            else if (e.state == "back")
            {
                int pending = ExpeditionPendingDecisions(e);
                bool claimed = e.report != null && e.report.claimed;
                top.Add(pending > 0 ? Kit.Badge(pending.ToString()).St(new Style().Margin(6, 0, 0, 0)) : null);
                card = V.Button("card", () => OpenReport(id),
                    top,
                    V.Row("row",
                        Kit.Icon("report", 20, Theme.Hazard).St(new Style().Margin(0, 0, 8, 0)),
                        V.Text(claimed ? "DECISION REQUIRED" : "REPORT READY", "t-cap c-hazard"),
                        V.Spacer(),
                        Kit.SquadFaces(G, e.squad, 30, 4)).St(new Style().Margin(0, 8, 0, 2)),
                    V.Text(e.report != null && e.report.headline != "" ? e.report.headline : "They are back, and they have opinions.", "t-wrap c-text").St(new Style().Font(FontId.Typewriter, Theme.Fs(15))),
                    pending > 0 ? V.Row("row", Kit.Icon("warn", 16, Theme.Bad).St(new Style().Margin(0, 0, 6, 0)), V.Text(Fmt.Plural(pending, "decision") + " waiting for you", "t-sm c-bad t-cut").St(new Style().Shrink(1))).St(new Style().Margin(0, 4, 0, 0)) : null);
                card.St(new Style().Border(3, Theme.Hazard).Pad(11));
                card.sfx = "paper";
            }
            else
            {
                card = V.Button("card", () => OpenReport(id),
                    top,
                    V.Row("row", Kit.Icon("check", 18, Theme.Good).St(new Style().Margin(0, 0, 8, 0)), V.Text("Filed. Tap to re-read, or to clear it away.", "t-sm c-dim t-cut").St(new Style().Shrink(1))).St(new Style().Margin(0, 6, 0, 0)));
                card.St(new Style().Opacity(0.85f));
                card.sfx = "paper";
            }
            card.Id("exp.card." + e.id);
            card.St(new Style().Margin(0, 0, 0, 8).Min(null, Theme.Touch));
            return card;
        }

        /// <summary>What else is going on outside: the pending fight, the patrol on the perimeter, anything loose.</summary>
        VNode PerimeterBlock()
        {
            var box = V.Box(null).St(new Style().Margin(0, 6, 0, 0));
            box.Add(V.Box(null).St(new Style().H(2).Bg(Theme.LineSoft).Margin(0, 0, 0, 8)));
            if (G.S.battle != null)
            {
                box.Add(Kit.WideBtn("btn.exp.battle", "Return To The Fight", () => Go("battle"), "danger", "battle"));
                return box;
            }
            string title, subtitle; bool alert = false; string arg = null;
            if (G.ExtinctionDue())
            {
                title = "Extinction Event At The Gates"; subtitle = G.NextExtinction().name + ". Expeditions can wait."; alert = true; arg = "extinction";
            }
            else if (!G.PatrolsUnlocked())
            {
                title = "Perimeter Watch"; subtitle = G.PatrolBlocker() ?? "Quiet.";
            }
            else
            {
                string why = G.PatrolBlocker();
                var p = G.CurrentPatrol();
                title = why == null ? p.title : "Perimeter Watch";
                subtitle = why ?? "Hostiles at level " + p.level + " on the perimeter. See them off for a bounty.";
                alert = why == null; arg = why == null ? "patrol" : null;
                if (why != null) Live();
            }
            string a = arg;
            box.Add(Kit.ListRow("btn.exp.perimeter", Kit.Icon(alert ? "warn" : "shield", 30, alert ? Theme.Hazard : Theme.Dim), title, subtitle,
                Kit.Icon("right", 20, Theme.Dim), () => Go("battle", a), alert));
            return box;
        }

        // ------------------------------------------------------------------ radio log (team still out)

        VNode ExpeditionLogDialog(int id)
        {
            var e = G != null ? G.ExpeditionById(id) : null;
            if (e == null) return null;
            if (e.state != "out")
                return Kit.Dialog("They Are Back",
                    Kit.Para("The squad walked in while you were listening to the radio, which they found very funny.", "t-body c-dim"),
                    Kit.Primary("btn.exlog.report", "Read The Report", () => { CloseModal("exlog"); OpenReport(id); }, "report"));
            Live();
            var loc = WorldData.Loc(e.loc);
            float prog = G.Progress(e);
            var lines = V.Box(null);
            int phases = Math.Max(1, Math.Min(4, (int)(prog * 4f) + 1));
            for (int i = 0; i < phases; i++) lines.Add(Kit.RadioLine(ExpeditionChatter(e, i / 4f + 0.01f), false, "c" + i));
            if (e.delayed) lines.Add(Kit.RadioLine("Running late. Something came up. It usually does.", false, "late"));
            lines.Add(V.Text("Unverified radio traffic. The full report arrives with the squad.", "t-sm c-faint t-wrap").St(new Style().Margin(0, 8, 0, 0)));

            var squad = V.Row(null).St(new Style().Wrap());
            for (int i = 0; i < e.squad.Count; i++)
            {
                if (!G.UnitExists(e.squad[i])) continue;
                squad.Add(V.Row("chip",
                    V.Box(null, V.Box(null, Kit.Portrait(G, e.squad[i], 30, 30)).St(new Style().Fill().J(Justify.End).Al(Align.Center))).St(new Style().Size(32, 32).Radius(16).Bg(Theme.Bg1).Clip().Margin(0, 0, 8, 0)),
                    V.Text(Game.First(G.UnitName(e.squad[i])) + "  L" + G.UnitLevel(e.squad[i]), "t-sm")).Key("u." + e.squad[i]).St(new Style().Margin(0, 2, 6, 2)));
            }
            var packed = new Dictionary<string, double>();
            if (e.food > 0) packed["food"] = e.food;
            if (e.water > 0) packed["water"] = e.water;
            if (e.meds > 0) packed["medicine"] = e.meds;

            var d = Kit.Dialog(loc != null ? loc.name : "Expedition",
                V.Box(null,
                    V.Text(Game.ObjectiveName(e.objective) + "  ·  " + Game.RiskName(e.risk) + " approach  ·  doctrine: " + e.strategy, "t-sm c-dim t-wrap"),
                    Kit.Bar(prog, e.delayed ? Theme.Cyan : Theme.Hazard, "BACK IN " + Fmt.Time(G.Remaining(e)), 24).St(new Style().Margin(0, 10, 0, 10)),
                    Kit.Crt(V.Text("RADIO LOG", "t-cap c-cyan").St(new Style().Margin(0, 0, 0, 4)), lines),
                    Kit.Section("The squad"),
                    squad,
                    Kit.Section("Packed"),
                    packed.Count > 0 ? Kit.ResRow(packed) : Kit.Dim("Nothing. They are living off the land, and the land is not keen."),
                    e.recalled ? Kit.Note("Recalled. They are on their way home with what they have.", "info", "info").St(new Style().Margin(0, 10, 0, 0)) : null),
                // the Game decides whether they can be called back and says what it costs
                e.recalled ? null : Kit.Ghost("btn.exlog.recall", "Recall", () => Confirm("Call them home?", G.RecallNote(e), "Recall",
                    () => { if (G.RecallExpedition(e)) { CloseModal("exlog"); Toast("Recalled. They have turned round.", "info"); } }, false, "Let Them Finish"), "left", G.RecallBlocker(e)),
                Kit.Primary("btn.exlog.close", "Leave Them To It", () => CloseModal("exlog")));
            d.St(new Style().W(Math.Min(640, CanvasWidth - 80)));
            return d;
        }

        // ------------------------------------------------------------------ planner

        VNode ExpeditionPlanner(LocDef loc)
        {
            int max = G.SquadMax("expedition");
            SquadOpen("exp:" + loc.id, max, false);
            exMeds = Math.Max(0, Math.Min(exMeds, G.MedkitsPackable(sqPick.Count)));
            var plan = G.PlanExpedition(loc.id, sqPick, exTier, exObjective, exRisk);
            var none = new List<string>();
            string hn = null;
            if (!string.IsNullOrEmpty(loc.hazard)) WorldData.HazardNames.TryGetValue(loc.hazard, out hn);

            // ---- orders (left)
            var orders = V.Box(null);
            orders.Add(Kit.Heading("Time away"));
            string[] tierNames = { "Short", "Standard", "Major" };
            var tierLabels = new string[3];
            bool roomy = Theme.TextScale <= 1.05f;      // large text: the tabs carry the name only and the time moves to the line beneath
            for (int t = 0; t < 3; t++) tierLabels[t] = roomy ? tierNames[t] + "  " + Fmt.Time(G.PlanExpedition(loc.id, sqPick, t, exObjective, exRisk).seconds) : tierNames[t];
            var tierTabs = Kit.Tabs("tab.exp.tier", new[] { "0", "1", "2" }, tierLabels, exTier.ToString(), v => { exTier = int.Parse(v); });
            for (int i = 0; tierTabs.kids != null && i < tierTabs.kids.Count; i++) tierTabs.kids[i].St(new Style().Pad(6, 4).Font(FontId.Bold, Theme.Fs(15.5f)));
            orders.Add(tierTabs);
            orders.Add(V.Text((roomy ? "" : "Away for " + Fmt.Time(plan.seconds) + ". ") + "Longer trips go deeper: more loot, more stories, worse company (threat level " + plan.level + ").", "t-sm c-dim t-wrap").St(new Style().Margin(0, 6, 0, 12)));

            orders.Add(Kit.Heading("Objective"));
            for (int i = 0; i < Game.ExpObjectives.Length; i++)
            {
                string o = Game.ExpObjectives[i];
                bool on = o == exObjective;
                orders.Add(Kit.RowTitleFit(Kit.ListRow("obj." + o, Kit.Icon(o == "specimens" ? "aliens" : o == "intel" ? "data" : o == "hunt" ? "battle" : "materials", 28, on ? Theme.Hazard : Theme.Dim),
                    Game.ObjectiveName(o), Game.ObjectiveDesc(o), on ? Kit.Icon("check", 22, Theme.Hazard) : null, () => { exObjective = o; }, on)));
            }

            orders.Add(Kit.Heading("Approach").St(new Style().Margin(0, 12, 0, 6)));
            var riskTabs = Kit.Tabs("tab.exp.risk", Game.ExpRisks, new[] { Game.RiskName("cautious"), Game.RiskName("balanced"), Game.RiskName("reckless") }, exRisk, v => { exRisk = v; });
            for (int i = 0; riskTabs.kids != null && i < riskTabs.kids.Count; i++) riskTabs.kids[i].St(new Style().Pad(6, 4).Font(FontId.Bold, Theme.Fs(16)));
            orders.Add(riskTabs);
            orders.Add(V.Text(Game.RiskDesc(exRisk), "t-sm c-dim t-wrap").St(new Style().Margin(0, 6, 0, 12)));

            orders.Add(Kit.Heading("If it comes to a fight"));
            var docTabs = Kit.Tabs("tab.exp.doctrine", new[] { "aggressive", "balanced", "defensive" }, new[] { "Aggressive", "Balanced", "Defensive" }, exDoctrine, v => { exDoctrine = v; });
            for (int i = 0; docTabs.kids != null && i < docTabs.kids.Count; i++) docTabs.kids[i].St(new Style().Pad(6, 4).Font(FontId.Bold, Theme.Fs(16)));
            orders.Add(docTabs);
            orders.Add(V.Text(Game.DoctrineDesc(exDoctrine), "t-sm c-dim t-wrap").St(new Style().Margin(0, 6, 0, 12)));

            orders.Add(Kit.Heading("Medkits"));
            int canPack = G.MedkitsPackable(sqPick.Count);
            orders.Add(Kit.Stepper("exp.meds", "Pack medkits", exMeds + " of " + canPack,
                () => { exMeds = Math.Max(0, exMeds - 1); }, () => { exMeds = Math.Min(canPack, exMeds + 1); },
                exMeds <= 0 ? "None packed." : null,
                exMeds >= canPack ? (sqPick.Count == 0 ? "Choose a squad first." : G.Res("medicine") < sqPick.Count && exMeds >= (int)G.Res("medicine") ? "That is all the medicine in the stores." : "One each is the limit. They only have two hands.") : null));
            orders.Add(V.Text("Each kit halves one injury's recovery. Unused kits come home with the squad.", "t-sm c-dim t-wrap").St(new Style().Margin(0, 4, 0, 0)));
            orders.Add(Kit.Gap(CoachPad() + 8));

            var left = V.Box("panel",
                V.Row("row",
                    V.Art((p, w, h, t) => MissionArt.Location(p, w, h, loc, true), "pin:" + loc.id + ":True:" + MissionArt.LocationIsReal, 48, 48).St(new Style().Margin(0, 0, 12, 0)),
                    V.Box(null,
                        V.Text("ORDERS", "t-cap c-hazard"),
                        V.Text(hn != null ? "Hazard: " + hn : "No hazard on record", "t-sm t-cut").St(new Style().Color(hn != null ? MissionArt.HazardColour(loc.hazard) : Theme.Dim))).St(new Style().Grow(1).Shrink(1).Basis(0))).St(new Style().Margin(0, 0, 0, 8)),
                V.Scroll(null, orders).Key("exp.orders").St(new Style().Grow(1).Shrink(1).Basis(0)));
            left.St(new Style().W(Math.Max(380, Math.Min(440, ExBodyW * 0.33f))).Pad(14).Margin(0, 0, 16, 0));

            // ---- squad (right, top)
            Func<string, string> warn = r => G.UnitHazardNote(r, loc.hazard) ?? G.UnitFearNote(r, loc.hazard, "", loc.enemies);
            var builder = SquadBuilder(max, warn, "Squad for " + loc.name);

            // ---- read-out and the button (right, bottom)
            Col oddsCol = plan.success >= 0.7f ? Theme.Good : plan.success >= 0.4f ? Theme.Hazard : Theme.Bad;
            string oddsWord = plan.success >= 0.85f ? "Comfortable" : plan.success >= 0.7f ? "Favourable" : plan.success >= 0.4f ? "Could go either way" : "Grim";
            var cost = new Dictionary<string, double>();
            if (plan.food > 0) cost["food"] = plan.food;
            if (plan.water > 0) cost["water"] = plan.water;
            var supplies = Kit.CostRow(G, cost, null, plan.seconds);
            if (exMeds > 0) supplies.Add(V.Row("chip", Kit.ResIcon("medicine", 22).St(new Style().Margin(0, 0, 6, 0)), V.Text(exMeds.ToString(), "t-num")).Key("meds").St(new Style().Margin(0, 2, 6, 2)));

            var facts = V.Box(null).St(new Style().Grow(1).Shrink(1).Basis(0).Margin(0, 0, 14, 0));
            if (sqPick.Count == 0)
                facts.Add(Kit.IconLine("people", "Nobody has volunteered. Tick some names above and DAVE will tell you how it is likely to go.", Theme.Dim, "t-sm"));
            else
            {
                string oddsIcon = plan.success >= 0.7f ? "check" : plan.success >= 0.4f ? "warn" : "skull";
                if (roomy || CanvasWidth >= 1500)
                    facts.Add(V.Row(null,
                        Kit.ReadOut("DAVE's estimate", Fmt.Pct(plan.success), oddsCol, oddsIcon),
                        Kit.ReadOut("Outlook", oddsWord, oddsCol),
                        Kit.ReadOut("Threat", "Level " + plan.level)).St(new Style().Al(Align.Start)));
                else
                    facts.Add(V.Row(null,
                        Kit.ReadOut("Estimate: " + oddsWord, Fmt.Pct(plan.success), oddsCol, oddsIcon),
                        Kit.ReadOut("Threat", "Level " + plan.level).St(new Style().Margin(0).Shrink(0))).St(new Style().Al(Align.Start)));
                facts.Add(Kit.PowerScale("Squad", plan.squadPower, "Opposition", plan.enemyPower).St(new Style().Margin(0, 6, 0, 0)));
            }
            for (int i = 0; i < plan.warnings.Count && i < 2; i++)
            {
                bool good = plan.warnings[i].StartsWith("Opportunity");
                facts.Add(V.Row("row",
                    Kit.Icon(good ? "star" : "warn", 16, good ? Theme.Good : Theme.Hazard).St(new Style().Margin(0, 0, 6, 0)),
                    V.Text(plan.warnings[i], "t-cut").St(new Style().Font(FontId.Body, Theme.Fs(15)).Color(good ? Theme.Good : Theme.Hazard).Shrink(1))).Key("w" + i).St(new Style().Margin(0, 4, 0, 0)));
            }

            var send = Kit.WideBtn("btn.exp.send", "Send Expedition", () =>
            {
                var sent = G.SendExpedition(loc.id, new List<string>(sqPick), exTier, exObjective, exRisk, exMeds, exDoctrine);
                if (sent == null) return;
                Toast("Squad dispatched to " + loc.name + ". Back in " + Fmt.Time(G.Remaining(sent)) + ".", "good");
                Track("expedition", "loc", loc.id);
                exPlanning = false;
                SquadForget();
            }, "primary", "map", plan.blocker);
            var action = V.Box(null,
                V.Text("PACKED AT THE DOOR", "t-cap").St(new Style().Font(FontId.Bold, Theme.Fs(12.5f)).Margin(0, 0, 0, 2)),
                supplies,
                V.Spacer(),
                plan.blocker != null ? V.Row("row", Kit.Icon("lock", 16, Theme.Hazard).St(new Style().Margin(0, 0, 6, 0)), V.Text(plan.blocker, "t-wrap c-hazard").St(new Style().Font(FontId.Body, Theme.Fs(14.5f)).Grow(1).Shrink(1).Basis(0))).St(new Style().Margin(0, 2, 0, 4)) : null,
                send).St(new Style().W(Math.Max(300, Math.Min(360, ExBodyW * 0.27f))));

            var readout = V.Row("panel-inset", facts, action).St(new Style().Margin(0, 10, 0, 0).Pad(12).Min(null, 148));

            var right = V.Box(null, builder, readout).St(new Style().Grow(1).Shrink(1).Basis(0));
            return Kit.Screen("Expedition: " + loc.name, "Choose who goes, what they are after and how careful they are meant to be",
                V.Row(null, left, right).St(new Style().Grow(1).Shrink(1).Basis(0)));
        }

        // ------------------------------------------------------------------ the debrief

        void OpenReport(int id)
        {
            OpenDialog("report", () => ExpeditionReport(id));
        }

        VNode ExpeditionReport(int id)
        {
            var e = G != null ? G.ExpeditionById(id) : null;
            if (e == null || e.report == null) return null;
            if (e.state == "out")       // a delayed team: the report is written, but it is still walking home with them
                return Kit.Dialog("Not Back Yet",
                    Kit.Para("The report exists, but it is in somebody's rucksack, and the rucksack is still " + Fmt.Time(G.Remaining(e)) + " away.", "t-body c-dim"),
                    Kit.Primary("btn.report.close", "Understood", () => CloseModal("report")));
            var rep = e.report;
            var loc = WorldData.Loc(e.loc);
            int pending = ExpeditionPendingDecisions(e);
            float dw = Math.Min(1080, CanvasWidth - 48 - SafeLeft - SafeRight);
            float dh = CanvasHeight - 32 - SafeTop - SafeBottom;

            string stampWord = rep.retreated ? "Withdrew" : rep.score >= 70 ? "Success" : rep.score >= 40 ? "Mixed" : "Shambles";
            string stampTone = rep.retreated ? "ink" : rep.score >= 70 ? "good" : rep.score >= 40 ? "hazard" : "bad";

            var head = V.Row(null,
                V.Box(null,
                    V.Text("FIELD REPORT  ·  FORM EX-7  ·  " + (loc != null ? loc.name.ToUpperInvariant() : "SOMEWHERE"), "t-type-sm c-inkdim t-cut"),
                    V.Text(rep.headline != "" ? rep.headline : "They Came Back", "t-h2 c-ink t-wrap"),
                    V.Text(Game.ObjectiveName(e.objective) + "  ·  " + Game.RiskName(e.risk) + " approach  ·  " + (rep.fights > 0 ? Fmt.Plural(rep.fights, "fight") + ", " + rep.wins + " won" : "no fighting") + "  ·  overall " + rep.score + "/100", "t-type-sm c-inkdim t-wrap"))
                    .St(new Style().Grow(1).Shrink(1).Basis(0).Margin(0, 0, 12, 0)),
                Kit.BigStamp(stampWord, stampTone, 6, 34)).St(new Style().Al(Align.Start));

            // ---- left: what happened
            var log = V.Box(null);
            for (int i = 0; i < rep.lines.Count; i++) log.Add(Kit.RadioLine(rep.lines[i], true, "l" + i));
            if (rep.lines.Count == 0) log.Add(V.Text("Nothing to report. The squad insists this is a good thing.", "t-type c-inkdim t-wrap"));
            var left = V.Box(null,
                Kit.PaperHead("1. What they say happened"),
                V.Scroll(null, log).Key("report.log." + id).St(new Style().Grow(1).Shrink(1).Basis(0)))
                .St(new Style().Grow(1).Shrink(1).Basis(0).Margin(0, 0, 18, 0));

            // ---- right: decisions, haul, the squad
            var right = V.Box(null);
            if (rep.decisions.Count > 0)
            {
                right.Add(V.Row("row",
                    Kit.PaperHead("2. Decisions for the Director"),
                    pending > 0 ? Kit.Badge(pending + " waiting").St(new Style().Margin(8, 0, 0, 0)) : Kit.Badge("all made", "good").St(new Style().Margin(8, 0, 0, 0))));
                for (int i = 0; i < rep.decisions.Count; i++) right.Add(DecisionCard(e, i));
            }

            right.Add(Kit.PaperHead((rep.decisions.Count > 0 ? "3" : "2") + ". The haul" + (rep.claimed ? " (claimed)" : "")));
            var haul = V.Row(null).St(new Style().Wrap().Al(Align.Center));
            foreach (var kv in rep.loot)
                if (kv.Value >= 0.5)
                    haul.Add(V.Row(null,
                        Kit.ResIcon(kv.Key, 22).St(new Style().Margin(0, 0, 5, 0)),
                        V.Text("+" + Fmt.Num(kv.Value), "t-bold c-ink"),
                        V.Text(RoomData.ResName(kv.Key), "t-type-sm c-inkdim").St(new Style().Margin(5, 0, 0, 0)))
                        .Key("r." + kv.Key).St(new Style().Al(Align.Center).Bg(Theme.PaperDark).Border(2, Theme.PaperLine).Radius(6).Pad(8, 3).Margin(0, 0, 6, 6)));
            foreach (var kv in rep.stock)
                if (kv.Value > 0)
                    haul.Add(V.Row(null,
                        Kit.Icon("gift", 20, Theme.Ink).St(new Style().Margin(0, 0, 5, 0)),
                        V.Text("+" + kv.Value + " " + Game.StockName(kv.Key), "t-bold c-ink"))
                        .Key("s." + kv.Key).St(new Style().Al(Align.Center).Bg(Theme.PaperDark).Border(2, Theme.PaperLine).Radius(6).Pad(8, 3).Margin(0, 0, 6, 6)));
            if (haul.kids == null && rep.itemDefs.Count == 0) right.Add(V.Text("Nothing. They did bring back the flask.", "t-type c-inkdim t-wrap"));
            else right.Add(haul);
            if (e.doubled) right.Add(V.Text("Basic resources doubled by the sponsor.", "t-type-sm c-inkdim"));
            for (int i = 0; i < rep.itemDefs.Count; i++)
            {
                var def = ItemData.Get(rep.itemDefs[i]);
                int rar = i < rep.itemRarity.Count ? rep.itemRarity[i] : 0;
                right.Add(V.Row("row",
                    Kit.ItemPic(rep.itemDefs[i], rar, 48).St(new Style().Margin(0, 0, 10, 0)),
                    V.Box(null,
                        V.Text(def != null ? def.name : "An item", "t-bold c-ink t-cut"),
                        V.Text(ItemData.RarityNames[Math.Max(0, Math.Min(ItemData.RarityNames.Length - 1, rar))] + " " + (def != null ? Kit.SlotName(def.slot).ToLowerInvariant() : "item"), "t-type-sm c-inkdim t-cut")).St(new Style().Grow(1).Shrink(1).Basis(0)))
                    .Key("i" + i).St(new Style().Margin(0, 2, 0, 4)));
            }

            right.Add(Kit.PaperHead((rep.decisions.Count > 0 ? "4" : "3") + ". The squad"));
            for (int i = 0; i < e.squad.Count; i++)
            {
                string r = e.squad[i];
                if (!G.UnitExists(r)) { right.Add(V.Text("One of them did not come back to be listed.", "t-type-sm c-inkdim").Key("gone" + i)); continue; }
                int xp; rep.xp.TryGetValue(r, out xp);
                int hurt; rep.hurt.TryGetValue(r, out hurt);
                long inj = G.UnitInjuredUntil(r);
                right.Add(V.Row("row",
                    V.Box(null, V.Box(null, Kit.Portrait(G, r, 40, 40)).St(new Style().Fill().J(Justify.End).Al(Align.Center))).St(new Style().Size(44, 44).Radius(6).Bg(Theme.PaperDark).Border(2, Theme.PaperLine).Clip().Margin(0, 0, 10, 0)),
                    V.Box(null,
                        V.Text(G.UnitName(r), "t-bold c-ink t-cut"),
                        V.Text("Level " + G.UnitLevel(r) + (xp > 0 ? "  ·  +" + xp + " XP" : ""), "t-type-sm c-inkdim t-cut")).St(new Style().Grow(1).Shrink(1).Basis(0)),
                    hurt > 0
                        ? V.Row("row", Kit.Icon("medicine", 16, Theme.Bad).St(new Style().Margin(0, 0, 4, 0)), V.Text(inj > G.Now ? "Hurt " + Fmt.Time((inj - G.Now) / 1000.0) : "Hurt, mended", "t-bold c-bad").St(new Style().Font(FontId.Bold, Theme.Fs(14.5f))))
                        : V.Row("row", Kit.Icon("check", 16, Theme.GoodDark).St(new Style().Margin(0, 0, 4, 0)), V.Text("Unharmed", "t-bold").St(new Style().Font(FontId.Bold, Theme.Fs(14.5f)).Color(Theme.GoodDark))))
                    .Key("u." + r).St(new Style().Margin(0, 2, 0, 4)));
                if (inj > G.Now) Live();
            }

            var paper = Kit.Paper("Expedition " + e.id,
                head,
                Kit.PaperRule(),
                V.Row(null,
                    left,
                    V.Box(null).St(new Style().W(2).Bg(Theme.PaperLine).Margin(0, 0, 18, 0)),
                    V.Scroll(null, right).Key("report.right." + id).St(new Style().Grow(1).Shrink(1).Basis(0)))
                    .St(new Style().Grow(1).Shrink(1).Basis(0)));
            paper.St(new Style().Grow(1).Shrink(1).Basis(0));

            // ---- buttons
            var buttons = V.Row(null).St(new Style().Margin(0, 10, 0, 0).Al(Align.Center));
            buttons.Add(Kit.Ghost("btn.report.close", "Close", () => CloseModal("report")).St(new Style().Bg(Theme.Bg2)));
            buttons.Add(V.Spacer());
            if (e.state == "back" && !rep.claimed)
            {
                string adOff = RewardedOff("double", e.id.ToString());
                if (adOff == null) buttons.Add(Kit.Secondary("btn.report.double", "Double The Basics", () => OfferRewarded("double", id.ToString()), "ad").St(new Style().Margin(0, 0, 10, 0)));
                buttons.Add(Kit.Primary("btn.report.claim", "Claim The Haul", () =>
                {
                    if (!G.ClaimExpedition(e)) return;
                    P.Sfx("ui_stamp");
                    if (ExpeditionPendingDecisions(e) > 0) Toast("Haul claimed. The report still needs your decisions.", "warn");
                }, "check"));
            }
            else if (e.state == "back")
            {
                buttons.Add(Kit.Primary("btn.report.claim", "File Report", null, "check", Fmt.Plural(pending, "decision") + " still to make. The squad is waiting, with the thing, in the corridor."));
            }
            else
            {
                string again = G.ResendBlocker(e);
                buttons.Add(Kit.Secondary("btn.report.again", "Send Again", () =>
                {
                    var sent = G.Resend(e);
                    if (sent == null) return;
                    G.DismissExpedition(e);
                    CloseModal("report");
                }, "map", again).St(new Style().Margin(0, 0, 10, 0)));
                buttons.Add(Kit.Primary("btn.report.file", "File Away", () =>
                {
                    G.DismissExpedition(e); CloseModal("report"); P.Sfx("paper");
                    MaybeInterstitial("expedition");            // a debrief filed away: one of the two natural breaks
                }, "check"));
            }

            var d = V.Box(null, paper, buttons);
            d.St(new Style().Size(dw, dh));
            if (!Theme.ReducedMotion) d.enter = "pop";
            return d;
        }

        VNode DecisionCard(Expedition e, int idx)
        {
            var d = e.report.decisions[idx];
            var card = V.Box(null).Key("dec." + idx).St(new Style().Bg(Theme.Paper.Light(0.3f)).Border(2, d.resolved ? Theme.PaperLine : Theme.Bad).Radius(4).Pad(10).Margin(0, 0, 0, 10));
            var sp = d.kind == "capture" ? SpeciesData.Get(d.arg) : null;
            var text = V.Text(d.text, "t-type c-ink t-wrap").St(new Style().Grow(1).Shrink(1).Basis(0));
            if (sp != null)
            {
                bool known = G.S.codex.species.ContainsKey(sp.id);
                card.Add(V.Row(null,
                    V.Box(null, V.Box(null, known ? Kit.Creature(Kit.TypicalGenome(sp), sp.id, 68, 52) : Kit.Silhouette(sp.id, 68, 52)).St(new Style().Fill().J(Justify.End).Al(Align.Center)))
                        .St(new Style().Size(76, 60).Bg(Theme.Bg0).Radius(4).Clip().Border(2, Theme.PaperLine).Margin(0, 0, 10, 0)),
                    V.Box(null,
                        V.Text((known ? sp.name : "Unidentified specimen") + "  ·  " + SpeciesData.RarityNames[Math.Max(0, Math.Min(4, sp.rarity))], "t-bold c-ink t-wrap").St(new Style().Font(FontId.Bold, Theme.Fs(15.5f))),
                        text).St(new Style().Grow(1).Shrink(1).Basis(0))).St(new Style().Al(Align.Start)));
            }
            else card.Add(V.Row(null, Kit.Icon(d.kind == "rescue" ? "people" : d.kind == "relic" ? "research" : "gift", 24, Theme.Ink).St(new Style().Margin(0, 0, 10, 0)), text).St(new Style().Al(Align.Start)));

            if (d.resolved)
            {
                card.Add(V.Row(null,
                    Kit.Icon("check", 18, Theme.GoodDark).St(new Style().Margin(0, 2, 8, 0)),
                    V.Text(string.IsNullOrEmpty(d.outcome) ? "Decided." : d.outcome, "t-type-sm c-ink t-wrap").St(new Style().Grow(1).Shrink(1).Basis(0))).St(new Style().Margin(0, 8, 0, 0).Al(Align.Start)));
                return card;
            }
            for (int o = 0; o < d.options.Count; o++)
            {
                int opt = o;
                string why = G.DecisionBlocker(e, idx, o);
                string hint = G.DecisionHint(e, idx, o);
                var b = V.Button("btn btn-paper", null,
                    V.Box(null,
                        V.Text(d.options[o], "t-bold c-ink t-wrap"),
                        V.Text(why ?? hint, "t-wrap").St(new Style().Font(FontId.Typewriter, Theme.Fs(14)).Color(why != null ? Theme.Bad : Theme.InkDim)))
                        .St(new Style().Grow(1).Shrink(1).Basis(0)),
                    Kit.Icon(why != null ? "lock" : "right", 20, Theme.Ink).St(new Style().Margin(8, 0, 0, 0))).Id("btn.dec." + idx + "." + o);
                b.St(new Style().J(Justify.Start).Al(Align.Center).Pad(12, 6).Margin(0, 8, 0, 0).Text(TextAlign.Left));
                Kit.Wire(b, () =>
                {
                    string result = G.ResolveDecision(e, idx, opt);
                    if (result == null) return;
                    P.Sfx("ui_stamp");
                    if (result == "battle") { CloseModal("report"); Go("battle"); }
                }, why);
                card.Add(b);
            }
            return card;
        }

        // ------------------------------------------------------------------ tutorial pointers

        string ExpeditionTutorialTarget()
        {
            if (G.Stat("exp.sent") >= 1) return null;      // done: the Game notices within a couple of seconds, and nothing needs pressing meanwhile
            if (exPlanning) return sqPick.Count == 0 ? "btn.squad.best" : "btn.exp.send";
            if (ModalOpen("loc")) return "btn.exp.plan";
            for (int i = 0; i < WorldData.Locations.Count; i++)
                if (G.ExpeditionGate(WorldData.Locations[i].id) == null) return "loc." + WorldData.Locations[i].id;
            return null;
        }

        string ClaimTutorialTarget()
        {
            if (G.Stat("exp.claimed") >= 1) return null;
            Expedition back = null, any = null;
            for (int i = 0; i < G.S.expeditions.Count; i++)
            {
                var e = G.S.expeditions[i];
                if (e.state == "back" && e.report != null && !e.report.claimed && back == null) back = e;
                if (any == null) any = e;
            }
            if (ModalOpen("report")) return back != null ? "btn.report.claim" : null;
            if (ModalOpen("exlog")) return back != null ? "btn.exlog.report" : null;
            if (back != null) return "exp.card." + back.id;
            return any != null ? "exp.card." + any.id : null;
        }
    }
}
