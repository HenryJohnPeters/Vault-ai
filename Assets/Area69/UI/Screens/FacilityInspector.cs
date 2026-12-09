using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>The room inspector: a side sheet with everything one room can tell you and everything you can do to it.</summary>
    public sealed partial class UiApp
    {
        /// <summary>Opens the inspector for a room (the facility stays tappable behind it).</summary>
        public void OpenRoom(int roomId)
        {
            inspectRoom = roomId;
            OpenSheet("room", () => RoomInspector(inspectRoom), true, () => { inspectRoom = -1; });
        }

        static readonly string[] catNames = { "infra", "Infrastructure", "science", "Science", "military", "Military", "life", "Quality of Life" };
        static string CatName(string cat) { for (int i = 0; i < catNames.Length; i += 2) if (catNames[i] == cat) return catNames[i + 1]; return cat; }

        VNode RoomInspector(int roomId)
        {
            var room = G != null ? G.RoomById(roomId) : null;
            if (room == null) return null;
            var def = RoomData.Get(room.def);
            if (def == null) return null;
            var S = G.S;
            var body = V.Box(null);
            Job job = G.JobFor(room.id);
            bool construction = job != null && (job.kind == "build" || job.kind == "upgrade" || job.kind == "repair");

            // ---- header facts
            body.Add(V.Row("row",
                Kit.Pips(room.level, G.B.maxRoomLevel),
                V.Text("  LEVEL " + room.level, "t-cap c-hazard"),
                V.Spacer(),
                Kit.Tag(CatName(def.cat), Theme.Dim, def.cat).St(new Style().Self(Align.Center))).St(new Style().Margin(0, 0, 0, 6)));
            body.Add(Kit.Para(def.desc, "t-type-sm c-dim"));

            // ---- state
            if (room.state == "building" || room.state == "upgrading" || (room.state == "damaged" && construction))
            {
                body.Add(Kit.Section(room.state == "building" ? "Under construction" : room.state == "upgrading" ? "Upgrading to level " + (room.level + 1) : "Repairs under way"));
                body.Add(Kit.JobBar(G, job, room.state == "damaged" ? Theme.Good : Theme.Hazard, 26));
                if (job != null && G.RewardedBlocker("trim", job.id.ToString()) == null && P.RewardedReady)
                {
                    string jid = job.id.ToString();
                    body.Add(Kit.Secondary("btn.trim", "Speed Up (optional advert)", () => OfferRewarded("trim", jid), "ad").St(new Style().Margin(0, 8, 0, 0)));
                }
            }
            if (room.state == "damaged" && !construction)
            {
                body.Add(Kit.Section("Damaged  " + room.damage + "%"));
                body.Add(Kit.Para("Out of action until somebody fixes it. Somebody means a construction crew, not Keith.", "t-sm c-dim"));
                string why = G.RepairBlocker(room);
                body.Add(Kit.CostRow(G, G.RepairCost(room), why, G.RepairDuration(room) / 1000.0).St(new Style().Margin(0, 6, 0, 8)));
                body.Add(Kit.Primary("btn.repair", "Repair", () => { if (G.StartRepair(room)) Toast("Repair crew dispatched.", "good"); }, "build", why));
                int kits = G.Stock("repairkit");
                if (kits > 0)
                    body.Add(Kit.Secondary("btn.repair.kit", "Use Repair Kit (" + kits + " left): instant", () => { G.StartRepair(room, true); }, "gift").St(new Style().Margin(0, 8, 0, 0)));
            }
            if (room.offlineUntil > G.Now)
            {
                body.Add(Kit.Section("Offline"));
                body.Add(V.Row("row", Kit.Grow(Kit.Para("Shut down by an incident. It will sort itself out.", "t-sm c-dim")), Kit.Timer((room.offlineUntil - G.Now) / 1000.0)));
            }

            // ---- output
            bool running = G.RoomRunning(room);
            var eff = G.Efficiency(room);
            if (def.prod != "" || def.power != 0 || def.eat != "")
            {
                body.Add(Kit.Section("Output"));
                if (def.prod != "")
                {
                    double outPerMin = G.RoomOutput(room);
                    body.Add(V.Row("row",
                        Kit.ResIcon(def.prod, 26).St(new Style().Margin(0, 0, 8, 0)),
                        Kit.Cut("Produces " + RoomData.ResName(def.prod), "t-bold"),
                        V.Text(running ? Fmt.Rate(outPerMin) : "stopped", "t-num").St(new Style().Color(running && outPerMin > 0 ? Theme.Good : Theme.Bad))).St(new Style().Min(null, 32)));
                }
                if (def.eat != "")
                    body.Add(V.Row("row",
                        Kit.ResIcon(def.eat, 26).St(new Style().Margin(0, 0, 8, 0)),
                        Kit.Cut("Consumes " + RoomData.ResName(def.eat), "t-bold"),
                        V.Text(!running ? "stopped" : eff.input <= 0.001f ? "run out" : "stocked", "t-num").St(new Style().Color(eff.input <= 0.001f && running ? Theme.Bad : Theme.Text))).St(new Style().Min(null, 32)));
                if (def.power != 0)
                    body.Add(V.Row("row",
                        Kit.Icon("SPARK", 26, Theme.Hazard).St(new Style().Margin(0, 0, 8, 0)),
                        Kit.Cut(def.power < 0 ? "Supplies power" : "Uses power", "t-bold"),
                        V.Text(!running ? "stopped" : (def.power < 0 ? "+" : "") + Math.Round(Math.Abs(def.power)) + " base", "t-num").St(new Style().Color(!running ? Theme.Bad : def.power < 0 ? Theme.Good : Theme.Text))).St(new Style().Min(null, 32)));
                if (running && (def.prod != "" || def.power < 0))
                {
                    var b = V.Box("panel-inset").St(new Style().Margin(0, 6, 0, 0).Pad(12, 6));
                    b.Add(EffRow("Staffing", eff.staff, G.SlotsOf(room) > 0 ? room.staff.Count + "/" + G.SlotsOf(room) + " posts" : "automatic"));
                    if (def.power > 0) b.Add(EffRow("Power", eff.power, eff.power < 0.999f ? "brown-out" : "fine"));
                    b.Add(EffRow("Neighbours & geology", eff.adjacency, eff.adjacency > 1.001f ? "good spot" : eff.adjacency < 0.999f ? "bad neighbours" : "neutral"));
                    if (room.spec != "") b.Add(EffRow("Specialisation", eff.spec, RoomData.Spec(room.spec) != null ? RoomData.Spec(room.spec).name : ""));
                    b.Add(EffRow("Research & modules", eff.global, G.ExtinctionOverdue() ? "under siege" : ""));
                    if (def.eat != "") b.Add(EffRow("Supplies of " + RoomData.ResName(def.eat), eff.input, eff.input <= 0.001f ? "run out" : "stocked"));
                    b.Add(EffRow("Room level", G.LevelMult(room), "level " + room.level));
                    b.Add(V.Box(null).St(new Style().H(2).Bg(Theme.LineSoft).Margin(0, 4)));
                    b.Add(V.Row("row", Kit.Cut("Efficiency", "t-bold"), V.Text(Fmt.Pct(eff.total), "t-num c-hazard")));
                    body.Add(b);
                }
            }

            // ---- what it adds to the facility
            var adds = V.Box(null);
            if (def.pop > 0) adds.Add(Kit.KeyVal("Beds", "facility total " + G.PopCap()));
            if (def.alienCap > 0) adds.Add(Kit.KeyVal("Specimen cells", "facility total " + G.AlienCap()));
            if (def.func == "contain") adds.Add(Kit.KeyVal("Containment", G.ContainStatus(room)));
            if (def.robotCap > 0) adds.Add(Kit.KeyVal("Robot bays", "facility total " + G.RobotCap()));
            if (def.morale != 0) adds.Add(Kit.KeyVal("Staff morale", (def.morale > 0 ? "raises it" : "lowers it") + " while running"));
            if (def.caps.Count > 0) adds.Add(Kit.KeyVal("Storage", "more room for " + def.caps.Count + " kinds of supplies"));
            if (def.id == "command") adds.Add(Kit.KeyVal("Room limit", S.facility.rooms.Count + " / " + G.RoomCap()));
            if (adds.kids != null) { body.Add(Kit.Section("Facility")); body.Add(adds); }
            if (room.spec != "" && RoomData.Spec(room.spec) != null)
            {
                var sp = RoomData.Spec(room.spec);
                body.Add(Kit.Section("Specialisation"));
                body.Add(V.Text(sp.name, "t-bold c-hazard t-wrap"));
                body.Add(Kit.Para(sp.desc, "t-sm c-dim"));
            }

            // ---- staff
            int slots = G.SlotsOf(room);
            if (slots > 0 && room.state != "building")
            {
                body.Add(Kit.Section("Staff  " + room.staff.Count + "/" + slots + "  ·  " + HumanData.AttrNames[(int)def.attr],
                    Kit.Ghost("btn.autoassign", "Auto", () => { int n = G.AutoAssign(); Toast(n > 0 ? Fmt.Plural(n, "person", "people") + " sent to where they are least useless." : "Nobody idle to assign.", n > 0 ? "good" : "info"); }, "people").St(new Style().Min(null, 44).Pad(12, 2).Font(FontId.Bold, Theme.Fs(15)))));
                for (int i = 0; i < slots; i++)
                {
                    if (i < room.staff.Count)
                    {
                        var h = G.HumanById(room.staff[i]);
                        if (h == null) continue;
                        int hid = h.id;
                        string tone; string status = Kit.UnitStatus(G, "h" + hid, out tone);
                        bool away = !G.IsHumanAvailable(h);
                        body.Add(V.Row("btn-row",
                            V.Box(null, Kit.Portrait(G, "h" + hid, 52, 52)).St(new Style().Size(52, 52).Bg(Theme.Bg0).Radius(8).Clip()),
                            V.Box(null,
                                Kit.Cut(h.name, "t-bold").St(new Style().Grow(0).Basis(22)),
                                V.Text(HumanData.AttrShort[(int)def.attr] + " " + Math.Round(G.EffectiveAttr(h, def.attr)) + "  ·  L" + h.level + (away ? "  ·  " + status : ""), "t-sm t-cut").St(new Style().Color(away ? Theme.Tone(tone) : Theme.Dim))).St(new Style().Grow(1).Shrink(1).Basis(0).Margin(10, 0, 6, 0)),
                            Kit.IconBtn("staff.remove." + hid, "close", () => { G.Unassign(hid); }, 0, null, null, true, Theme.Dim)).Key("s" + hid).St(new Style().Margin(0, 3).Pad(8, 4)));
                    }
                    else
                    {
                        body.Add(V.Button("btn-row", () => PickStaff(room.id),
                            V.Box(null, Kit.Icon("plus", 26, Theme.Hazard)).St(new Style().Size(52, 52).Center().Radius(8).Border(2, Theme.Line).Bg(Theme.Bg0)),
                            Kit.Cut("Assign someone", "t-bold c-hazard").St(new Style().Margin(10, 0, 0, 0))).Id("staff.add." + i).St(new Style().Margin(0, 3).Pad(8, 4)));
                    }
                }
                // helpers: a posted specimen or robot adds to the staffing factor
                for (int i = 0; i < room.guests.Count; i++) { var a = G.AlienById(room.guests[i]); if (a != null) body.Add(HelperRow("a" + a.id, a.name, G.SpeciesName(a), () => G.PostAlien(a.id, -1))); }
                for (int i = 0; i < room.bots.Count; i++) { var r = G.RobotById(room.bots[i]); if (r != null) body.Add(HelperRow("r" + r.id, r.name, "Robot helper", () => G.PostRobot(r.id, -1))); }
                var extra = V.Row(null).St(new Style().Margin(0, 4, 0, 0).Wrap());
                if (S.aliens.Count > 0 && room.guests.Count < 2) extra.Add(Kit.Ghost("btn.post.alien", "Post a specimen", () => PickHelper(room.id, true), "aliens").St(new Style().Margin(0, 0, 8, 0)));
                if (S.robots.Count > 0 && room.bots.Count < 2) extra.Add(Kit.Ghost("btn.post.robot", "Post a robot", () => PickHelper(room.id, false), "robots"));
                if (extra.kids != null) body.Add(extra);
            }

            // ---- upgrade
            if (room.state == "active" && def.id != "corridor")
            {
                string why = G.UpgradeBlocker(room);
                bool maxed = room.level >= G.B.maxRoomLevel;
                body.Add(Kit.Section(maxed ? "Fully upgraded" : "Upgrade to level " + (room.level + 1)));
                if (maxed) body.Add(Kit.Para("There is nothing left to bolt on. DAVE checked.", "t-sm c-dim"));
                else
                {
                    var gains = UpgradeGains(room, def);
                    for (int i = 0; i < gains.Count; i++)
                        body.Add(V.Row(null, Kit.Icon("up", 16, Theme.Good).St(new Style().Margin(0, 3, 8, 0)), Kit.Grow(Kit.Para(gains[i], "t-sm"))).Key("g" + i).St(new Style().Margin(0, 1)));
                    body.Add(Kit.CostRow(G, G.UpgradeCost(room), why, G.UpgradeDuration(room) / 1000.0).St(new Style().Margin(0, 6, 0, 8)));
                    body.Add(Kit.Primary("btn.upgrade", "Upgrade", () => { if (G.StartUpgrade(room)) Toast("Upgrade started: " + def.name + ".", "good"); }, "up", why));
                }
            }
            if (G.CanSpecialise(room))
            {
                body.Add(Kit.Section("Choose a specialisation"));
                body.Add(Kit.Para("Permanent. Like most decisions down here.", "t-sm c-dim"));
                for (int i = 0; i < def.specs.Length; i++)
                {
                    var sp = RoomData.Spec(def.specs[i]);
                    if (sp == null) continue;
                    string sid = sp.id;
                    body.Add(Kit.ListRow("btn.spec." + sid, Kit.Icon("star", 28, Theme.Hazard), sp.name, sp.desc, null,
                        () => Confirm("Specialise: " + sp.name + "?", sp.desc + " This cannot be changed later.", "Specialise", () => { if (G.ChooseSpec(room, sid)) Toast(def.name + " is now " + sp.name + ".", "good"); })));
                }
            }

            // ---- other actions
            body.Add(Kit.Section("Actions"));
            int crates = G.CratesIn(room);
            if (crates > 0)
                body.Add(Kit.Btn("btn.collect.room", "Collect " + Fmt.Plural(crates, "crate"), () => { double got = G.Collect(room); if (got > 0) Toast("+" + Fmt.Num(got) + " " + RoomData.ResName(def.prod), "good"); }, "good", "gift").St(new Style().Margin(0, 0, 0, 8)));
            string screen = FuncScreen(def);
            if (screen != null && room.state != "building")
                body.Add(Kit.Secondary("btn.goto", "Open " + ScreenTitle(screen), () => { Go(screen); }, ScreenDefOf(screen) != null ? ScreenDefOf(screen).icon : null, ScreenLocked(screen)).St(new Style().Margin(0, 0, 0, 8)));
            string moveWhy = room.state != "active" ? G.MoveBlocker(room, room.x, room.y) : null;
            body.Add(V.Row(null,
                Kit.Grow(Kit.Ghost("btn.move", "Relocate", () => { int id = room.id; SetMode("move"); moveRoom = id; }, "swap", moveWhy)),
                Kit.Gap(8),
                Kit.Grow(Kit.Ghost("btn.demolish", "Demolish", () => ConfirmDemolish(room), "trash", G.DemolishBlocker(room)))));

            // ---- sticky footer: the one thing you most likely came here to do
            return Kit.Sheet(def.name, room.state == "damaged" ? "Damaged" : room.state == "building" ? "Under construction" : room.state == "upgrading" ? "Upgrading" : Game.StratumName(room.y) + "  ·  level " + (room.y + 1) + " down", body);
        }

        VNode EffRow(string label, float factor, string note)
        {
            Col c = factor > 1.001f ? Theme.Good : factor < 0.999f ? Theme.Bad : Theme.Dim;
            string icon = factor > 1.001f ? "up" : factor < 0.999f ? "down" : "minus";
            return V.Row("row",
                V.Box(null, Kit.Cut(label, "t-sm").St(new Style().Grow(0).Basis(20)), string.IsNullOrEmpty(note) ? null : V.Text(note, "t-cut c-faint").St(new Style().Font(FontId.Body, Theme.Fs(13)))).St(new Style().Grow(1).Shrink(1).Basis(0)),
                Kit.Icon(icon, 14, c).St(new Style().Margin(6, 0, 4, 0)),
                V.Text("×" + factor.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), "t-bold").St(new Style().Color(c).W(58).Text(TextAlign.Right))).St(new Style().Min(null, 34));
        }

        VNode HelperRow(string unitRef, string name, string kind, Action remove)
        {
            return V.Row("btn-row",
                V.Box(null, Kit.Portrait(G, unitRef, 52, 52)).St(new Style().Size(52, 52).Bg(Theme.Bg0).Radius(8).Clip()),
                V.Box(null, Kit.Cut(name, "t-bold").St(new Style().Grow(0).Basis(22)), V.Text(kind + "  ·  helper", "t-sm c-dim t-cut")).St(new Style().Grow(1).Shrink(1).Basis(0).Margin(10, 0, 6, 0)),
                Kit.IconBtn("staff.remove." + unitRef, "close", remove, 0, null, null, true, Theme.Dim)).Key(unitRef).St(new Style().Margin(0, 3).Pad(8, 4));
        }

        /// <summary>What the next level brings, phrased from the room definition (numbers only where they are plain constants).</summary>
        List<string> UpgradeGains(Room room, RoomDef def)
        {
            var l = new List<string>();
            int next = room.level + 1;
            if (def.id == "command") l.Add("Unlocks new room types, raises the room limit and lets every other room climb a level higher.");
            if (def.prod != "") l.Add("+" + Fmt.Pct(G.B.levelProdBonus) + " " + RoomData.ResName(def.prod) + " output (of the level 1 rate).");
            if (def.power < 0) l.Add("More power for the grid.");
            if (def.slots > 0 && (next == 3 || next == 5)) l.Add("One more staff post.");
            if (def.pop > 0) l.Add("More beds.");
            if (def.alienCap > 0) l.Add("More specimen cells.");
            if (def.robotCap > 0) l.Add("More robot bays.");
            if (def.caps.Count > 0) l.Add("More storage.");
            if (def.mods.Count > 0) l.Add("Stronger facility-wide bonus.");
            if (def.morale != 0) l.Add("A bigger effect on morale.");
            if (def.security > 0) l.Add("More containment security.");
            if (def.specs.Length > 0 && next == 3) l.Add("Unlocks a specialisation.");
            if (l.Count == 0) l.Add("It becomes a slightly better version of itself.");
            return l;
        }

        void PickStaff(int roomId)
        {
            var room = G.RoomById(roomId);
            var def = room != null ? RoomData.Get(room.def) : null;
            if (def == null) return;
            var refs = new List<string>();
            var people = new List<Human>(G.S.humans);
            people.Sort((a, b) => G.EffectiveAttr(b, def.attr).CompareTo(G.EffectiveAttr(a, def.attr)));
            for (int i = 0; i < people.Count; i++) if (!room.staff.Contains(people[i].id)) refs.Add("h" + people[i].id);
            string attr = HumanData.AttrShort[(int)def.attr];
            PickUnit("Assign to " + def.name,
                "This post runs on " + HumanData.AttrNames[(int)def.attr] + ". Best candidates first; anyone already posted elsewhere will be moved.",
                refs,
                r => { var h = G.HumanRef(r); return attr + " " + Math.Round(G.EffectiveAttr(h, def.attr)) + "  ·  " + (h.room >= 0 ? Game.RoomTitle(G.RoomById(h.room)) : "Idle"); },
                r => G.AssignBlocker(G.HumanRef(r), room),
                r => { var h = G.HumanRef(r); if (h != null && G.Assign(h.id, roomId)) Toast(Game.First(h.name) + " now works in " + def.name + ".", "good"); },
                "Everybody is already in here. It is getting stuffy.");
        }

        void PickHelper(int roomId, bool alien)
        {
            var room = G.RoomById(roomId);
            var def = room != null ? RoomData.Get(room.def) : null;
            if (def == null) return;
            var refs = new List<string>();
            if (alien) { for (int i = 0; i < G.S.aliens.Count; i++) if (G.S.aliens[i].work != roomId) refs.Add("a" + G.S.aliens[i].id); }
            else { for (int i = 0; i < G.S.robots.Count; i++) if (G.S.robots[i].room != roomId) refs.Add("r" + G.S.robots[i].id); }
            PickUnit(alien ? "Post a specimen to " + def.name : "Post a robot to " + def.name,
                alien ? "A specimen lends a claw, tentacle or opinion. Up to two helpers per room." : "A robot keeps the room ticking over. Up to two per room.",
                refs, null,
                r => G.UnitReady(r) ? null : "Not available right now.",
                r =>
                {
                    bool ok = alien ? (G.AlienRef(r) != null && G.PostAlien(G.AlienRef(r).id, roomId)) : (G.RobotRef(r) != null && G.PostRobot(G.RobotRef(r).id, roomId));
                    Toast(ok ? G.UnitName(r) + " now helps in " + def.name + "." : "That did not work. The room may be full.", ok ? "good" : "bad");
                });
        }

        void ConfirmDemolish(Room room)
        {
            var def = RoomData.Get(room.def);
            if (def == null) return;
            Confirm("Demolish " + def.name + "?",
                "The room and its upgrades are gone for good. Staff are sent back to the corridor to look busy. Some of the building materials are salvaged.",
                "Demolish", () => { if (G.Demolish(room)) { CloseModal("room"); Toast(def.name + " demolished.", "info"); } }, true);
        }
    }
}
