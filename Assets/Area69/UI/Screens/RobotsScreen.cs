using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// The robot bay: the roster and the assembly line side by side, and a unit record per robot (parts, personality
    /// chip, glitches and servicing, posting, history). Costs, blockers and outcomes all come from the Game.
    /// </summary>
    public sealed partial class UiApp
    {
        string robotTab = "parts";          // parts | chip | service | history
        string robotRenameDraft = "";

        static string RoleName(string role)
        {
            switch (role)
            {
                case "security": return "Security"; case "combat": return "Combat"; case "repair": return "Repairs"; case "medical": return "Medical";
                case "scav": return "Scavenging"; case "construction": return "Construction"; case "recon": return "Reconnaissance"; case "domestic": return "Domestic";
                default: return "General";
            }
        }

        static VNode RobotPic(string model, uint seed, float w, float h, bool glitch = false)
        {
            string m = model ?? "";
            return V.Art((p, ww, hh, t) => RobotArt.Draw(p, ww, hh, m, seed, t, glitch), "robotdef:" + m + ":" + seed + ":" + glitch, w, h);
        }

        VNode RobotsScreen()
        {
            var bot = G.RobotRef(Arg);
            if (bot != null) return RobotRecord(bot);

            var S = G.S;
            int cap = G.RobotCap();
            var jobs = JobsOfKind(G, "robot");
            float rightW = CanvasWidth >= 1500 ? 520 : 452;
            float leftW = CanvasWidth - SafeLeft - SafeRight - Theme.Pad * 2 - rightW - 16;

            // ---- left: the bay
            var left = V.Box(null);
            left.Add(V.Row("row",
                Kit.Label("THE BAY", true),
                V.Text(S.robots.Count + " of " + cap + " bays occupied" + (jobs.Count > 0 ? "  ·  " + jobs.Count + " on the line" : ""), "t-sm c-dim")).St(Ps().Min(null, 28)));
            left.Add(V.Box(null).St(Ps().H(2).Bg(Theme.LineSoft).Margin(0, 6, 0, 10)));
            if (S.robots.Count == 0)
            {
                left.Add(V.Box(null, V.Spacer(),
                    Kit.Empty("robots", "The Bay Is Empty",
                        cap > 0 ? "No robots yet. The assembly line is to your right and has been making an expectant humming noise."
                                : "No bays and no robots. Somewhere in the Workshop a toaster is watching you read this."),
                    V.Spacer()).St(Ps().Grow(1).Shrink(1).Basis(0)));
            }
            else if (cap <= 4 && S.robots.Count <= 4)
            {
                // a small bay is a showroom: one tall, spot-lit bay per slot, filling the column
                int n = Math.Max(1, Math.Max(cap, S.robots.Count));
                float bw = (float)Math.Floor((leftW + 8) / n) - 8;
                var bay = V.Row(null).St(Ps().Grow(1).Shrink(1).Basis(0).Margin(0, 0, 0, G.TutorialDone ? 8 : 84));
                var bots = SortedBots(S.robots);
                for (int i = 0; i < bots.Count; i++) bay.Add(RobotTile(bots[i], bw, true).St(Ps().Margin(0, 0, i < n - 1 ? 8 : 0, 0)));
                for (int i = bots.Count; i < n; i++) bay.Add(VacantBay(i, i - bots.Count < jobs.Count, bw, true).St(Ps().Margin(0, 0, i < n - 1 ? 8 : 0, 0)));
                left.Add(bay);
            }
            else
            {
                int cols = Math.Max(2, (int)Math.Floor((leftW + 8) / 186f));
                float tileW = (float)Math.Floor((leftW - 2) / cols) - 8;
                var grid = V.Row(null).St(Ps().Wrap());
                var bots = SortedBots(S.robots);
                for (int i = 0; i < bots.Count; i++) grid.Add(RobotTile(bots[i], tileW));
                // the bays nobody is parked in yet
                for (int i = bots.Count; i < cap && i < bots.Count + 12; i++) grid.Add(VacantBay(i, i - bots.Count < jobs.Count, tileW, false));
                left.Add(Kit.ScrollY("robots.grid", grid, V.Gap(8, G.TutorialDone ? 8 : 84)));
            }

            // ---- right: the assembly line
            var line = V.Box("panel").St(Ps().Pad(14, 10, 14, 12));
            int lineSlots = G.RobotBuildSlots();
            line.Add(V.Row("row",
                Kit.Label("ASSEMBLY LINE", true),
                V.Text(jobs.Count + " / " + lineSlots + " in build", "t-num")).St(Ps().Min(null, 28)));
            line.Add(V.Box(null).St(Ps().H(2).Bg(Theme.LineSoft).Margin(0, 6, 0, 8)));
            for (int i = 0; i < jobs.Count; i++)
            {
                var def = ItemData.Robot(jobs[i].def);
                line.Add(JobSlotCard(jobs[i], def != null ? def.name : "Something with wheels", V.Box(null, RobotPic(jobs[i].def, jobs[i].seed, 48, 48)).St(Ps().Size(48, 48).Clip()), Theme.Hazard).St(Ps().Margin(0, 0, 0, 8)));
            }
            var models = V.Box(null);
            for (int i = 0; i < ItemData.Robots.Count; i++) models.Add(RobotModelCard(ItemData.Robots[i]));
            line.Add(Kit.ScrollY("robots.models", models));

            return Kit.Screen("Robots", "Second-hand friends, assembled to order",
                Kit.Split(left, line, rightW),
                ResStrip("scrap", "materials", "circuits"),
                HeaderChip("robots", S.robots.Count + " / " + cap + " bays", S.robots.Count + jobs.Count >= cap ? Theme.Hazard : Theme.Dim));
        }

        static List<Robot> SortedBots(List<Robot> all)
        {
            var bots = new List<Robot>(all);
            bots.Sort((a, b) => { if (a.favourite != b.favourite) return a.favourite ? -1 : 1; int c = b.level.CompareTo(a.level); return c != 0 ? c : a.id.CompareTo(b.id); });
            return bots;
        }

        /// <summary>An empty bay: a recessed well with a dashed parking outline. tall = showroom size (stretches to the row).</summary>
        static VNode VacantBay(int i, bool reserved, float w, bool tall)
        {
            var bay = V.Box("panel-inset",
                Kit.Icon(reserved ? "clock" : "plus", tall ? 40 : 30, reserved ? Theme.Hazard : Theme.Faint),
                V.Text("BAY " + (i + 1), "t-cap").St(Ps().Margin(0, 8, 0, 2)),
                V.Text(reserved ? "Reserved for the one on the line" : "Vacant. Slight smell of oil.", "t-sm c-faint t-wrap t-center"))
                .Key("bay" + i).St(Ps().W(w).Center().Pad(12));
            if (tall) bay.Add(BayPad(Math.Min(w - 40, 190), reserved).Key("pad").St(Ps().Margin(0, 18, 0, 0).Opacity(0.55f)));
            else bay.St(Ps().Min(null, 196).Margin(0, 0, 8, 8));
            return bay;
        }

        /// <summary>The hazard-ringed parking pad a robot stands on in the showroom bay.</summary>
        static VNode BayPad(float w, bool lit)
        {
            float h = Math.Max(14f, w * 0.16f);
            return V.Art((p, ww, hh, t) =>
            {
                float cx = ww * 0.5f, cy = hh * 0.5f, rx = ww * 0.5f - 2, ry = hh * 0.5f - 2;
                p.Ellipse(cx, cy, rx, ry, Theme.Shade);
                p.Ellipse(cx, cy, rx, ry, Col.Clear, (lit ? Theme.Hazard : Theme.HazardSkirt), 3f);
                p.Ellipse(cx, cy - 1, rx * 0.72f, ry * 0.6f, Theme.Bg2);
                p.Ellipse(cx, cy - 1, rx * 0.72f, ry * 0.6f, Col.Clear, Theme.LitSoft, 1.5f);
            }, "baypad:" + (int)w + ":" + lit, w, h);
        }

        /// <summary>A cone of light from the bay's ceiling lamp (alpha only, so it works over any card colour).</summary>
        static VNode BaySpot(float w, float h)
        {
            return V.Art((p, ww, hh, t) =>
            {
                float cx = ww * 0.5f;
                p.Begin(); p.AddPoly(cx - ww * 0.12f, 0, cx + ww * 0.12f, 0, cx + ww * 0.46f, hh, cx - ww * 0.46f, hh); p.Fill(Theme.Cyan.A(0.06f));
                p.Begin(); p.AddPoly(cx - ww * 0.06f, 0, cx + ww * 0.06f, 0, cx + ww * 0.28f, hh, cx - ww * 0.28f, hh); p.Fill(Theme.Cyan.A(0.05f));
                p.Rect(cx - ww * 0.14f, 0, ww * 0.28f, 5, Theme.Lit, 2f);
                p.Rect(cx - ww * 0.12f, 5, ww * 0.24f, 2, Theme.Cyan.A(0.7f));
            }, "bayspot:" + (int)w + ":" + (int)h, w, h);
        }

        VNode RobotTile(Robot r, float w, bool tall = false)
        {
            string rf = Game.Ref(r);
            var def = ItemData.Robot(r.model);
            string tone; string status = Kit.UnitStatus(G, rf, out tone);
            if (r.injuredUntil > G.Now) status = "Rebooting " + Fmt.Time((r.injuredUntil - G.Now) / 1000.0);
            if (r.injuredUntil > G.Now) Live();
            Col gc = r.glitch >= 75 ? Theme.Bad : r.glitch >= 40 ? Theme.Hazard : Theme.Cyan;
            float picW = tall ? Math.Min(w - 24, 220) : w - 24, picH = tall ? Math.Min(w - 24, 220) * 0.9f : 104;
            var pic = V.Box(null,
                tall ? BaySpot(w - 20, 300).Key("spot").St(Ps().Abs(0, 0, null, null)) : null,
                Kit.Portrait(G, rf, picW, picH).St(Ps().Self(Align.Center)),
                tall ? BayPad(Math.Min(w - 40, 190), true).Key("pad").St(Ps().Self(Align.Center).Margin(0, -10, 0, 0)) : null,
                V.Row("badge badge-hazard", V.Text("L" + r.level)).Key("lv" + r.level).St(Ps().Abs(0, 0, null, null)),
                r.favourite ? Kit.Icon("star", 22, Theme.Hazard).St(Ps().Abs(null, 3, 4, null)) : null,
                r.glitch >= 75 ? V.Row(null,
                    Kit.Icon("warn", 14, Col.White).St(Ps().Margin(0, 0, 4, 0)),
                    V.Text("GLITCHING", "t-cap").St(Ps().Color(Col.White).Font(FontId.Bold, Theme.Fs(12)))).St(Ps().Abs(0, null, null, 0).Bg(Theme.Bad).Pad(6, 1).Radius(4).Al(Align.Center)) : null)
                .St(tall ? Ps().Grow(1).Shrink(1).Basis(0).Min(null, 150).Bg(Theme.Bg0).Radius(8).Clip().J(Justify.Center)
                         : Ps().H(104).Bg(Theme.Bg0).Radius(8).Clip());
            var tile = V.Button("card", () => PushScreen("robots", rf),
                pic,
                V.Text(r.name, "t-bold t-cut t-center").St(Ps().Margin(0, 6, 0, 0)),
                V.Text(def != null ? def.name : "Unknown model", "t-sm t-cut t-center c-cyan"),
                V.Row(null,
                    tone == "info" ? null : Kit.Icon(Theme.ToneIcon(tone), 14, Theme.Tone(tone)).St(Ps().Margin(0, 3, 4, 0)),
                    V.Text(status, "t-sm t-cut").St(Ps().Color(Theme.Tone(tone)).Shrink(1))).St(Ps().J(Justify.Center).Min(null, 24)),
                V.Row("row",
                    Kit.Icon("warn", 14, gc).St(Ps().Margin(0, 0, 5, 0)),
                    Kit.Bar(r.glitch / 100f, gc, null, 8).St(Ps().Grow(1).Shrink(1).Basis(0))).St(Ps().Margin(0, 4, 0, 0)))
                .Id("robot." + r.id);
            tile.St(tall ? Ps().W(w).Pad(10) : Ps().W(w).Pad(10).Margin(0, 0, 8, 8));
            return tile;
        }

        VNode RobotModelCard(RobotDef d)
        {
            string why = G.RobotBuildBlocker(d);
            string id = d.id;
            bool researched = G.Researched(d.unlock);
            var head = V.Row(null,
                V.Box(null, RobotPic(d.id, 7u, 72, 72)).St(Ps().Size(72, 72).Bg(Theme.Bg0).Radius(8).Clip().Opacity(researched ? 1f : 0.55f)),
                V.Box(null,
                    V.Text(d.name, "t-bold t-wrap"),
                    // at large text the four figures get a line of their own rather than losing the last one to an ellipsis
                    Theme.TextScale > 1.05f
                        ? V.Box(null,
                            Kit.Tag(RoleName(d.role), Theme.Cyan).St(Ps().Self(Align.Start)),
                            V.Text("HP " + d.hp + "  ATK " + d.atk + "  DEF " + d.def + "  SPD " + d.spd, "c-dim t-wrap").St(Ps().Font(FontId.Bold, Theme.Fs(14)).Margin(0, 3, 0, 0))).St(Ps().Margin(0, 3, 0, 3))
                        : V.Row("row",
                            Kit.Tag(RoleName(d.role), Theme.Cyan).St(Ps().Self(Align.Center)),
                            V.Text("  HP " + d.hp + "  ATK " + d.atk + "  DEF " + d.def + "  SPD " + d.spd, "t-cut c-dim").St(Ps().Font(FontId.Bold, Theme.Fs(14)).Shrink(1))).St(Ps().Margin(0, 3, 0, 3)),
                    V.Text(d.desc, "t-type-sm c-dim t-wrap")).St(Ps().Grow(1).Shrink(1).Basis(0).Margin(12, 0, 0, 0)));
            var perks = Kit.ModList(d.mods);
            var card = V.Box("card",
                head,
                perks.kids != null ? perks.St(Ps().Margin(0, 6, 0, 0)) : null,
                V.Row(null,
                    Kit.Grow(Kit.CostRow(G, d.cost, why, G.Duration(d.buildSec, "robot.speed") / 1000.0)),
                    Kit.Btn("btn.robot.build." + d.id, "Build", () =>
                    {
                        if (G.StartRobot(id)) Toast("Assembly started: " + d.name + ".", "good");
                    }, why == null ? "primary" : "secondary", "build", why).St(Ps().Margin(10, 0, 0, 0).Self(Align.End))).St(Ps().Margin(0, 8, 0, 0).Al(Align.End)))
                .Key("model." + d.id);
            card.St(Ps().Margin(0, 0, 0, 8));
            return card;
        }

        // ------------------------------------------------------------------ unit record

        VNode RobotRecord(Robot r)
        {
            string rf = Game.Ref(r);
            var def = ItemData.Robot(r.model);
            var stats = G.RobotStats(r);
            string tone; string status = Kit.UnitStatus(G, rf, out tone);
            bool down = r.injuredUntil > G.Now;
            Col gc = r.glitch >= 75 ? Theme.Bad : r.glitch >= 40 ? Theme.Hazard : Theme.Cyan;
            uint seed = (uint)r.id * 2654435761u;

            // ---- left: the unit plate
            var plate = V.Box("panel-raised").St(Ps().Pad(14).Grow(1).Shrink(1).Basis(0));
            var info = V.Box(null);
            info.Add(V.Box(null,
                Kit.Portrait(G, rf, 230, 208, true, true).St(Ps().Self(Align.Center)),
                V.Row("badge badge-hazard", V.Text("LEVEL " + r.level)).Key("lv" + r.level).Enter(Theme.ReducedMotion ? null : "pop").St(Ps().Abs(8, 8, null, null).Pad(10, 0)),
                r.favourite ? Kit.Icon("star", 26, Theme.Hazard).St(Ps().Abs(null, 8, 8, null)) : null)
                .St(Ps().H(208).Bg(Theme.Bg0).Radius(10).Clip()));
            info.Add(V.Text(def != null ? def.name : "Unknown model", "t-bold c-cyan t-wrap").St(Ps().Margin(0, 8, 0, 2)));
            info.Add(V.Row("row",
                Kit.Tag(RoleName(def != null ? def.role : ""), Theme.Cyan).St(Ps().Self(Align.Center)),
                V.Spacer(),
                tone == "info" ? null : Kit.Icon(Theme.ToneIcon(tone), 16, Theme.Tone(tone)).St(Ps().Margin(0, 0, 4, 0)),
                V.Text(down ? "Rebooting" : status, "t-sm t-cut").St(Ps().Color(Theme.Tone(tone)).Shrink(1))));
            info.Add(Kit.XpBar(G, r.level, r.xp, G.B.robotMaxLevel, 20).St(Ps().Margin(0, 8, 0, 8)));
            info.Add(Kit.Meter("heart", "Chassis", r.hp / 100f, r.hp < 35 ? Theme.Bad : Theme.Good, Math.Round(r.hp) + "%", 76));
            info.Add(Kit.Meter("warn", "Glitches", r.glitch / 100f, gc, Math.Round(r.glitch) + "%", 76));
            info.Add(V.Row(null,
                Kit.Stat("Power", Fmt.Num(stats.Power), Theme.Hazard),
                Kit.Stat("HP", Fmt.Num(Math.Round(stats.hp))),
                Kit.Stat("ATK", Fmt.Num(Math.Round(stats.atk))),
                Kit.Stat("DEF", Fmt.Num(Math.Round(stats.def)))).St(Ps().Margin(0, 8, -6, 0)));
            var abil = new List<string>();
            for (int i = 0; i < stats.abilities.Count; i++) { var ab = AbilityData.Get(stats.abilities[i]); if (ab != null) abil.Add(ab.name); }
            if (abil.Count > 0) info.Add(Kit.Dim("Routines: " + string.Join(", ", abil.ToArray()) + ".").St(Ps().Margin(0, 6, 0, 0)));
            plate.Add(Kit.ScrollY("robot.plate", info));
            bool fav = r.favourite;
            var actions = V.Row(null,
                Kit.Grow(Kit.Btn("btn.robot.rename", "Rename", () => OpenRenameRobot(r.id), "secondary", "edit").St(Ps().Pad(10, 8))),
                Kit.Gap(8),
                Kit.Grow(Kit.Btn("btn.robot.fav", fav ? "Unstar" : Theme.TextScale > 1.05f ? "Star" : "Favourite", () => { G.SetFavourite(rf, !fav); }, fav ? "primary" : "secondary", "star").St(Ps().Pad(10, 8)))).St(Ps().Margin(0, 10, 0, 0));
            var left = V.Box(null, plate, actions).St(Ps().W(CanvasWidth >= 1500 ? 380 : 348).Shrink(0).Margin(0, 0, 16, 0));

            // ---- right: tabs
            string[] tabs = { "parts", "chip", "service", "history" };
            string[] names = { "Parts", "Personality", "Service", "History" };
            string[] flags = { null, null, r.glitch >= 75 || down ? "!" : null, null };
            string[] icons = { "settings", "dave", "build", "report" };
            if (Array.IndexOf(tabs, robotTab) < 0) robotTab = "parts";
            VNode content;
            switch (robotTab)
            {
                case "chip": content = RobotChips(r); break;
                case "service": content = RobotService(r); break;
                case "history": content = RobotHistory(r); break;
                default: content = RobotParts(r); break;
            }
            var right = V.Box(null,
                Kit.FlagTabs("tab.robot", tabs, names, robotTab, v => robotTab = v, icons, flags),
                V.Box("panel", Kit.ScrollY("robot." + robotTab, content, V.Gap(8, G.TutorialDone ? 4 : 80))).St(Ps().Grow(1).Shrink(1).Basis(0).Margin(0, 10, 0, 0).Pad(16, 4, 12, 8)))
                .St(Ps().Grow(1).Shrink(1).Basis(0));

            var order = new List<Robot>(G.S.robots);
            int at = order.IndexOf(r);
            string prev = order.Count > 1 ? Game.Ref(order[(at - 1 + order.Count) % order.Count]) : null;
            string next = order.Count > 1 ? Game.Ref(order[(at + 1) % order.Count]) : null;
            string alone = order.Count > 1 ? null : "It is the only robot. It knows.";
            return Kit.Screen(r.name, (def != null ? def.name : "Robot") + "  ·  level " + r.level,
                V.Row(null, left, right).St(Ps().Grow(1).Shrink(1).Basis(0)),
                ResStrip("scrap", "materials", "circuits"),
                Kit.IconBtn("btn.robot.prev", "left", () => Go("robots", prev), 0, null, alone).St(Ps().Margin(10, 0, 0, 0)),
                Kit.IconBtn("btn.robot.next", "right", () => Go("robots", next), 0, null, alone).St(Ps().Margin(8, 0, 0, 0)));
        }

        void OpenRenameRobot(int robotId)
        {
            var who = G.RobotById(robotId);
            if (who == null) return;
            robotRenameDraft = who.name;
            OpenDialog("rename", () =>
            {
                var r = G != null ? G.RobotById(robotId) : null;
                if (r == null) return null;
                string draft = robotRenameDraft.Trim();
                string why = draft.Length == 0 ? "A designation needs at least one character." : draft == r.name ? "Type a different name first." : null;
                return Kit.Dialog("Re-Stencil The Casing",
                    V.Box(null,
                        Kit.Para("Eighteen characters at most; that is all the stencil holds. It will answer to anything, eventually.", "t-body c-dim").St(Ps().Margin(0, 0, 0, 12)),
                        Input("input.robot.name", robotRenameDraft, v => robotRenameDraft = v, r.name, 18)),
                    Kit.Ghost("btn.rename.cancel", "Cancel", () => CloseModal("rename")),
                    Kit.Primary("btn.rename.ok", "Stencil It", () =>
                    {
                        G.RenameRobot(r, robotRenameDraft);
                        CloseModal("rename");
                        Toast("The casing now reads “" + r.name + "”.", "good");
                    }, "check", why));
            });
        }

        // ------------------------------------------------------------------ record: parts

        VNode RobotParts(Robot r)
        {
            var col = V.Box(null);
            col.Add(Kit.Section("Parts", V.Text("tier " + Game.MaxPartTier + " is the limit", "t-sm c-faint")));
            for (int i = 0; i < ItemData.RobotParts.Length; i++)
            {
                string part = ItemData.RobotParts[i];
                int tier = Game.Part(r, part);
                bool maxed = tier >= Game.MaxPartTier;
                string why = G.PartBlocker(r, part);
                string name, desc;
                if (!ItemData.RobotPartNames.TryGetValue(part, out name)) name = part;
                if (!ItemData.RobotPartDesc.TryGetValue(part, out desc)) desc = "";
                var text = V.Box(null,
                    V.Row("row",
                        Kit.Cut(name, "t-bold"),
                        Kit.Steps(tier, Game.MaxPartTier, maxed ? Theme.Good : Theme.Hazard).Key("t" + tier).St(Ps().Margin(8, 0, 0, 0))),
                    V.Text(desc, "t-sm c-dim t-wrap"),
                    maxed ? V.Row("row", Kit.Icon("check", 16, Theme.Good).St(Ps().Margin(0, 0, 6, 0)), V.Text("Fully upgraded.", "t-sm c-good")).St(Ps().Margin(0, 4, 0, 0))
                          : Kit.CostRow(G, G.PartCost(r, part), why).St(Ps().Margin(0, 4, 0, 0)))
                    .St(Ps().Grow(1).Shrink(1).Basis(0).Margin(0, 0, 10, 0));
                var row = V.Row("panel-inset", text).Key("part." + part).St(Ps().Al(Align.Center).Margin(0, 0, 0, 8).Pad(12, 10));
                if (!maxed)
                    row.Add(Kit.Btn("btn.part." + part, "Upgrade", () =>
                    {
                        if (G.UpgradePart(r, part)) Toast(r.name + ": " + name + " upgraded to tier " + Game.Part(r, part) + ".", "good");
                    }, "secondary", "up", why));
                col.Add(row);
            }
            return col;
        }

        // ------------------------------------------------------------------ record: personality

        VNode RobotChips(Robot r)
        {
            var col = V.Box(null);
            var cur = ItemData.Chip(r.chip);
            col.Add(Kit.Section("Personality chip", V.Text(cur != null ? "installed: " + cur.name : "", "t-sm c-faint")));
            col.Add(Kit.Dim("One chip at a time. Each swap costs the same and rattles the circuits a little, which the glitch meter will notice."));
            col.Add(Kit.CostRow(G, G.ChipCost()).St(Ps().Margin(0, 6, 0, 8)));
            for (int i = 0; i < ItemData.Chips.Count; i++)
            {
                var c = ItemData.Chips[i];
                bool on = (r.chip ?? "") == c.id;
                string why = on ? null : G.ChipBlocker(r, c.id);
                string cid = c.id;
                string key = c.id == "" ? "default" : c.id;
                var text = V.Box(null,
                    V.Row("row", Kit.Cut(c.name, "t-bold"), on ? Kit.Tag("Installed", Theme.Good, "check").Key("on").Enter(Theme.ReducedMotion ? null : "pop").St(Ps().Self(Align.Center)) : null),
                    V.Text(c.desc, "t-sm c-dim t-wrap"),
                    V.Text("“" + (c.quirk ?? "").Replace("{r}", r.name) + "”", "t-type-sm c-faint t-wrap").St(Ps().Margin(0, 3, 0, 0)))
                    .St(Ps().Grow(1).Shrink(1).Basis(0).Margin(12, 0, 10, 0));
                var row = V.Row(on ? "card card-on" : "panel-inset",
                    Kit.Icon(on ? "check" : "dave", 30, on ? Theme.Good : Theme.Cyan),
                    text).Key("chip." + key).St(Ps().Al(Align.Center).Margin(0, 0, 0, 8));
                if (!on)
                    row.Add(Kit.Btn("btn.chip." + key, "Install", () =>
                    {
                        if (G.InstallChip(r, cid)) Toast(r.name + " has a new personality: " + c.name + ".", "good");
                    }, "secondary", "swap", why));
                col.Add(row);
            }
            return col;
        }

        // ------------------------------------------------------------------ record: service

        VNode RobotService(Robot r)
        {
            string rf = Game.Ref(r);
            var col = V.Box(null);
            Col gc = r.glitch >= 75 ? Theme.Bad : r.glitch >= 40 ? Theme.Hazard : Theme.Cyan;
            var chip = ItemData.Chip(r.chip) ?? ItemData.Chip("");

            // glitches
            col.Add(Kit.Section("Glitch meter"));
            col.Add(V.Row("row",
                Kit.Icon("warn", 22, gc).St(Ps().Margin(0, 0, 8, 0)),
                Kit.Bar(r.glitch / 100f, gc, null, 22).St(Ps().Grow(1).Shrink(1).Basis(0)),
                V.Text(Math.Round(r.glitch) + "%", "t-num").St(Ps().Margin(12, 0, 8, 0)),
                Kit.Tag(r.glitch >= 75 ? "About to go" : r.glitch >= 40 ? "Twitchy" : "Nominal", gc).St(Ps().Self(Align.Center))));
            col.Add(Kit.Dim("Glitches build up with use, faster while posted to a room. When the meter fills, the unit reboots itself and is out of action for a while. Nothing is ever lost except dignity.").St(Ps().Margin(0, 6, 0, 0)));
            if (chip != null && !string.IsNullOrEmpty(chip.quirk))
                col.Add(V.Text("When it goes: “" + chip.quirk.Replace("{r}", r.name) + "”", "t-type-sm c-faint t-wrap").St(Ps().Margin(0, 6, 0, 0)));
            string swhy = G.ServiceBlocker(r);
            col.Add(V.Row(null,
                Kit.Grow(Kit.CostRow(G, G.ServiceCost(r), swhy)),
                Kit.Btn("btn.robot.service", "Debug", () =>
                {
                    if (G.Service(r)) Toast(r.name + " has been debugged. It says thank you, twice, identically.", "good");
                }, swhy == null ? "primary" : "secondary", "build", swhy).St(Ps().Margin(10, 0, 0, 0))).St(Ps().Margin(0, 8, 0, 0).Al(Align.End)));

            // repairs
            if (r.injuredUntil > G.Now)
            {
                string twhy = G.TreatBlocker(rf);
                col.Add(Kit.Section("Out of action"));
                col.Add(V.Row("row",
                    Kit.StateTag("Rebooting", "bad").St(Ps().Self(Align.Center)),
                    V.Spacer(),
                    Kit.Timer((r.injuredUntil - G.Now) / 1000.0)));
                col.Add(Kit.Dim("A patch-up halves what is left on the clock.").St(Ps().Margin(0, 6, 0, 0)));
                col.Add(V.Row(null,
                    Kit.Grow(Kit.CostRow(G, G.TreatCost(rf), twhy)),
                    Kit.Btn("btn.robot.repair", "Patch Up", () => { if (G.Treat(rf)) Toast(r.name + " has been hit with the good spanner.", "good"); }, twhy == null ? "good" : "secondary", "build", twhy).St(Ps().Margin(10, 0, 0, 0))).St(Ps().Margin(0, 8, 0, 0).Al(Align.End)));
                if (RewardedOff("treat", rf) == null)
                    col.Add(Kit.Secondary("btn.robot.repair.ad", "Halve It (optional advert)", () => OfferRewarded("treat", rf), "ad").St(Ps().Margin(0, 8, 0, 0).Self(Align.Start)));
            }

            // posting
            col.Add(Kit.Section("Posting"));
            var room = r.room >= 0 ? G.RoomById(r.room) : null;
            col.Add(V.Row("row",
                Kit.Icon(room != null ? "home" : "robots", 28, room != null ? Theme.Text : Theme.Faint).St(Ps().Margin(0, 0, 10, 0)),
                V.Box(null,
                    Kit.Cut(room != null ? Game.RoomTitle(room) : "Not posted", "t-bold").St(Ps().Grow(0).Basis(Theme.Fs(24))),
                    V.Text(room != null ? "Lending a manipulator. Learning on the job; glitching faster for it." : "Standing in its bay with the lights off. Glitches slowly, learns nothing.", "t-sm c-dim t-wrap")).St(Ps().Grow(1).Shrink(1).Basis(0))).St(Ps().Margin(0, 0, 0, 8)));
            col.Add(V.Row(null,
                Kit.Grow(Kit.Btn("btn.robot.post", room != null ? "Move To Another Room" : "Post To A Room", () => PickRobotPost(r.id), "secondary", "swap", r.busy != "" ? r.name + " is busy." : null)),
                room != null ? Kit.Gap(8) : null,
                room != null ? Kit.Grow(Kit.Ghost("btn.robot.recall", "Recall", () => { G.PostRobot(r.id, -1); Toast(r.name + " is back in its bay.", "info"); }, "close")) : null));

            // scrapping
            col.Add(Kit.Section("Decommission"));
            string xwhy = G.ScrapBlocker(r);
            var refund = G.ScrapRefund(r);
            col.Add(V.Row("row",
                V.Box(null,
                    Kit.Dim("Dismantled for parts. You get back:"),
                    Kit.ResRow(refund, "+").St(Ps().Margin(0, 4, 0, 0)),
                    xwhy != null ? Kit.Blocker(xwhy) : null).St(Ps().Grow(1).Shrink(1).Basis(0)),
                Kit.Btn("btn.robot.scrap", "Scrap", () => Confirm("Scrap " + r.name + "?",
                    "It will be dismantled respectfully and cannot be reassembled. Its upgrades and its level go with it. It has asked that you tell the toaster it was sorry.",
                    "Scrap It", () => { string name = r.name; if (G.ScrapRobot(r)) { if (StackDepth > 1) Back(); Toast(name + " has been recycled.", "info"); } }, true,
                    "Keep It", Kit.ResRow(refund, "+").St(Ps().Margin(0, 10, 0, 0))), "ghost", "trash", xwhy).St(Ps().Margin(10, 0, 0, 0))));
            return col;
        }

        void PickRobotPost(int robotId)
        {
            var r = G.RobotById(robotId);
            if (r == null) return;
            var items = new List<PickItem>();
            for (int i = 0; i < G.S.facility.rooms.Count; i++)
            {
                var room = G.S.facility.rooms[i];
                var def = RoomData.Get(room.def);
                if (def == null || G.SlotsOf(room) <= 0) continue;
                string off = room.id == r.room ? "Already posted here." : room.state == "building" ? "Still under construction." : room.bots.Count >= 2 ? "Two robots already work here. A third would unionise." : null;
                items.Add(new PickItem
                {
                    id = room.id.ToString(),
                    title = Game.RoomTitle(room),
                    subtitle = room.staff.Count + "/" + G.SlotsOf(room) + " staff  ·  " + Fmt.Plural(room.bots.Count, "robot") + " helping",
                    icon = def.cat,
                    off = off,
                    selected = room.id == r.room,
                });
            }
            PickOption("Post " + r.name, "A posted robot props up the room's staffing and learns as it goes. Up to two per room.", items, id =>
            {
                int rid; if (!int.TryParse(id, out rid)) return;
                var bot = G.RobotById(robotId); var room = G.RoomById(rid);
                if (bot == null || room == null) return;
                bool ok = G.PostRobot(robotId, rid);
                Toast(ok ? bot.name + " now helps in " + Game.RoomTitle(room) + "." : "That did not work. The room may be full.", ok ? "good" : "bad");
            }, "Nowhere To Go", "No room has a post for it. Build something that needs doing.");
        }

        // ------------------------------------------------------------------ record: history

        VNode RobotHistory(Robot r)
        {
            var def = ItemData.Robot(r.model);
            var col = V.Box(null);
            int partTiers = 0;
            for (int i = 0; i < ItemData.RobotParts.Length; i++) partTiers += Game.Part(r, ItemData.RobotParts[i]);
            col.Add(Kit.Section("Service record"));
            col.Add(V.Row(null,
                Kit.Stat("Battles", r.battles.ToString()),
                Kit.Stat("Defeated", r.kills.ToString()),
                Kit.Stat("Expeditions", r.expeditions.ToString()),
                Kit.Stat("Part tiers", partTiers.ToString())).St(Ps().Margin(0, 0, -6, 0)));
            if (def != null)
            {
                col.Add(Kit.Section("Manufacturer's notes"));
                col.Add(Kit.Para(def.desc, "t-type-sm c-dim"));
                var perks = Kit.ModList(def.mods);
                if (perks.kids != null) { col.Add(Kit.Dim("While it is on the books:").St(Ps().Margin(0, 6, 0, 2))); col.Add(perks); }
            }
            col.Add(Kit.Section("Event log", V.Text(r.memories.Count > 0 ? "newest first" : "", "t-sm c-faint")));
            if (r.memories.Count == 0)
                col.Add(Kit.Empty("report", "Log Empty", r.name + " has nothing to report. It would like that noted, as a report."));
            else
            {
                var page = V.Box(null);
                for (int i = r.memories.Count - 1; i >= 0; i--)
                    page.Add(V.Text(r.memories[i], "t-term-sm t-wrap").Key("m" + i).St(Ps().Margin(0, 3)));
                col.Add(V.Box("panel-inset", page));
            }
            return col;
        }
    }
}
