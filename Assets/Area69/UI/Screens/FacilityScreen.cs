using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// The home screen: a cross-section of the bunker. Surface strip on top, the dig grid below (vertical scroll),
    /// rooms drawn across their width with name plate, level pips, state overlays and their staff standing inside.
    /// Modes: normal (tap a room → inspector), dig, build (tray → pick a room → tap a cavity), move.
    /// Every rule (what can be dug, built, moved) is asked of the Game through its XxxBlocker methods.
    /// </summary>
    public sealed partial class UiApp
    {
        string facMode = "";            // "" | dig | build | move
        string buildCat = "infra";
        string buildDef;                // room def being placed (build mode); null = the tray is open
        int moveRoom = -1;
        int inspectRoom = -1;

        const float CellH = 124f;
        const float SurfaceH = 112f;
        const float TrayH = 300f;

        void ResetFacilityView() { facMode = ""; buildDef = null; moveRoom = -1; inspectRoom = -1; buildCat = "infra"; }

        bool FacilityBack()
        {
            if (facMode == "") return false;
            if (facMode == "build" && buildDef != null) { buildDef = null; return true; }
            facMode = ""; buildDef = null; moveRoom = -1;
            return true;
        }

        void SetMode(string mode)
        {
            facMode = mode; buildDef = null; moveRoom = -1;
            if (mode != "") CloseModal("room");
        }

        /// <summary>How far the bottom-left dock (DAVE, the coach) must rise to clear the build tray or the mode banner.</summary>
        float DockLift()
        {
            if (G == null || CurrentScreen != "facility") return 0;
            if (facMode == "build" && buildDef == null) return TrayH;
            return facMode != "" ? 104 : 0;
        }

        float FacCellW()
        {
            float avail = CanvasWidth - Theme.RailW - SafeLeft - SafeRight;
            return (float)Math.Floor(Math.Min(avail / G.S.facility.cols, 156f));
        }

        VNode FacilityScreen()
        {
            var fac = G.S.facility;
            float availW = CanvasWidth - Theme.RailW - SafeLeft - SafeRight;
            float cw = FacCellW();
            float gridW = cw * fac.cols;
            float offX = (float)Math.Floor((availW - gridW) / 2f);
            int rows = Math.Max(G.MaxDepth, G.Depth);
            Col rock = Theme.Hex(Theme.Facility.rock, Col.Hex(0x3a2f2a));

            // ---- the scrolling world
            var local = Local();
            float dayPhase = (local.Hour * 60 + local.Minute) / 1440f;
            bool siege = G.ExtinctionOverdue();
            // room at the bottom so the deepest row can always be scrolled clear of the tray, banner or dock
            float tail = 64 + (facMode == "build" && buildDef == null ? TrayH : 100);
            var world = V.Box(null).St(new Style().Size(availW, SurfaceH + rows * CellH + tail).Bg(rock.Dark(0.35f)));
            world.Add(V.Art((p, w, h, t) => UiArt.Surface(p, w, h, dayPhase, t, siege), "surface:" + (local.Hour * 6 + local.Minute / 10) + ":" + siege, availW, SurfaceH).Key("surface").St(new Style().Abs(0, 0, null, null)));
            var grid = V.Box(null).Key("grid").St(new Style().Abs(offX, SurfaceH, null, null).Size(gridW, rows * CellH));
            RoomDef placing = facMode == "build" && buildDef != null ? RoomData.Get(buildDef) : null;
            Room moving = facMode == "move" ? G.RoomById(moveRoom) : null;
            if (facMode == "move" && moving == null) { facMode = ""; moveRoom = -1; }
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < fac.cols; x++)
                    if (G.RoomAt(x, y) == null) grid.Add(CellNode(x, y, cw, placing, moving));
            for (int i = 0; i < fac.rooms.Count; i++) grid.Add(RoomNode(fac.rooms[i], cw));
            world.Add(grid);
            // depth gauge down the left margin and the "no deeper yet" strip at the bottom
            string deeper = G.DigBlocker(fac.shaftX, rows);
            world.Add(V.Row(null,
                Kit.Icon("lock", 22, Theme.Faint).St(new Style().Margin(0, 0, 8, 0)),
                V.Text(deeper ?? "More rock. There is always more rock.", "t-type-sm c-faint t-wrap").St(new Style().Shrink(1))).Key("deeper").St(new Style().Abs(offX, SurfaceH + rows * CellH + 14, null, null).W(gridW).J(Justify.Center).Al(Align.Center)));

            var scroll = V.Scroll(null, world).Key("facility.scroll").St(new Style().Fill());

            // ---- overlays on the viewport
            var main = V.Box(null, scroll).St(new Style().Grow(1).Shrink(1).Basis(0).Clip());
            main.Add(FacilityAlerts());
            if (facMode == "build" && buildDef == null) main.Add(BuildTray());
            else if (facMode != "") main.Add(ModeBanner(placing, moving));
            else main.Add(FacilityDock());

            return V.Box("screen",
                Hud(),
                V.Row(null, NavRail(), main).St(new Style().Grow(1).Shrink(1).Basis(0)));
        }

        // ------------------------------------------------------------------ cells

        /// <summary>Where a room of this type would go if the player tapped cell (x,y): the tapped cell may be any part of the footprint.</summary>
        int PlacementOrigin(RoomDef def, int x, int y, int ignoreRoomId)
        {
            for (int ox = x; ox > x - def.w; ox--)
                if (G.PlaceBlocker(def, ox, y, ignoreRoomId) == null) return ox;
            return -1;
        }

        static string FeatureShort(string feature)
        {
            string full = Game.FeatureName(feature);
            int colon = full.IndexOf(':');
            return colon > 0 ? full.Substring(0, colon) : full;
        }

        VNode CellNode(int x, int y, float cw, RoomDef placing, Room moving)
        {
            var fac = G.S.facility;
            bool dug = G.IsDug(x, y);
            bool shaft = x == fac.shaftX;
            uint seed = Rng.Mix(G.S.seed, (uint)(x * 131 + y * 7919 + 5));
            string feature = G.CellFeature(x, y);
            var theme = Theme.Facility;
            VNode art;
            if (dug && shaft) art = V.Art((p, w, h, t) => UiArt.Lift(p, w, h, theme, y), "lift:" + y + ":" + theme.id, cw, CellH);
            else if (dug) art = V.Art((p, w, h, t) => UiArt.Cavity(p, w, h, seed, theme, y), "cav:" + seed + ":" + y + ":" + theme.id, cw, CellH);
            else art = V.Art((p, w, h, t) => UiArt.Rock(p, w, h, seed, feature, theme, y), "rock:" + seed + ":" + y + ":" + feature + ":" + theme.id, cw, CellH);

            var cell = V.Button(null, null, art).Id("cell." + x + "." + y);
            cell.St(new Style().Abs(x * cw, y * CellH, null, null).Size(cw, CellH));
            cell.sfx = "";

            Job digJob = null;
            for (int i = 0; i < G.S.jobs.Count; i++) { var j = G.S.jobs[i]; if (j.kind == "dig" && j.x == x && j.y == y) digJob = j; }
            if (digJob != null)
            {
                cell.Add(V.Box(null,
                    Kit.Icon("dig", 30, Theme.Hazard).St(new Style().Self(Align.Center)),
                    Kit.JobBar(G, digJob, Theme.Hazard, 20).St(new Style().Margin(10, 6, 10, 0))).St(new Style().Fill().J(Justify.Center).Bg(Theme.Bg0.A(0.55f))));
            }
            if (dug && !shaft && feature != "")
                cell.Add(V.Text(FeatureShort(feature).ToUpperInvariant(), "t-cap t-center t-cut").St(new Style().Abs(4, null, 4, 6).Color(Theme.Good).Font(FontId.Bold, Theme.Fs(11))));

            // ---- behaviour per mode
            if (facMode == "dig")
            {
                if (!dug && digJob == null)
                {
                    string why = G.DigBlocker(x, y);
                    if (why == null)
                    {
                        var cost = G.DigCost(y);
                        cell.Add(Reticle(cw, Theme.Hazard, "dig", CostLine(cost)));
                        cell.onClick = () => { if (G.StartDig(x, y)) Toast("Excavation started. Mind the dust.", "info"); };
                        cell.sfx = null;
                    }
                    else cell.onClick = () => Toast(why, "bad");
                }
                else cell.onClick = () => { };
            }
            else if (placing != null || moving != null)
            {
                var def = placing ?? RoomData.Get(moving.def);
                int ignore = moving != null ? moving.id : -1;
                if (dug && !shaft && def != null)
                {
                    int ox = PlacementOrigin(def, x, y, ignore);
                    if (ox >= 0)
                    {
                        cell.Add(Reticle(cw, Theme.Good, placing != null ? "build" : "swap", null));
                        if (placing != null) cell.onClick = () => { var r = G.StartBuild(def.id, ox, y); if (r != null) { SetMode(""); Toast("Construction started: " + def.name + ".", "good"); } };
                        else cell.onClick = () => { if (G.Move(moving, ox, y)) { SetMode(""); Toast(def.name + " relocated. Nobody packed the mugs.", "good"); } };
                        cell.sfx = null;
                    }
                    else { string why = G.PlaceBlocker(def, x, y, ignore); cell.onClick = () => Toast(why ?? "Doesn't fit.", "bad"); }
                }
                else if (def != null) { string why = G.PlaceBlocker(def, x, y, ignore); cell.onClick = () => Toast(why ?? "Doesn't fit.", "bad"); }
                else cell.onClick = () => { };
            }
            else
            {
                if (dug && shaft) cell.onClick = () => Toast("The lift. It goes up, it goes down, it judges nobody.", "info");
                else if (dug) cell.onClick = () => { if (feature != "") Toast(Game.FeatureName(feature), "info"); SetMode("build"); };
                else if (digJob != null) cell.onClick = () => Toast("Being excavated: " + Fmt.Time(G.Remaining(digJob)) + " to go.", "info");
                else
                {
                    string why = G.DigBlocker(x, y);
                    if (why == null) cell.onClick = () => SetMode("dig");
                    else cell.onClick = () => Toast(Game.StratumName(y) + ". " + why, "info");
                }
            }
            return cell;
        }

        static string CostLine(Dictionary<string, double> cost)
        {
            if (cost == null) return null;
            double total = 0;
            foreach (var kv in cost) if (kv.Key == "scrap") total = kv.Value;
            return total > 0 ? Fmt.Num(total) : null;
        }

        /// <summary>Placement highlight: bracket corners, tinted veil, an icon and (for digging) the scrap cost.</summary>
        VNode Reticle(float cw, Col c, string icon, string label)
        {
            var corners = V.Art((p, w, h, t) => UiDraw.Corners(p, w, h, c, 7, 20, 5), "reticle:" + c.Css(), cw, CellH).St(new Style().Abs(0, 0, null, null));
            if (!Theme.ReducedMotion) corners.anim = "pulse";
            var mid = V.Box(null, Kit.Icon(icon, 34, c).St(new Style().Self(Align.Center)));
            if (label != null)
                mid.Add(V.Row("chip", Kit.ResIcon("scrap", 18).St(new Style().Margin(0, 0, 4, 0)), V.Text(label, "t-bold")).St(new Style().Self(Align.Center).Margin(0, 6, 0, 0).Pad(6, 1)));
            mid.St(new Style().Fill().J(Justify.Center).Bg(c.A(0.16f)));
            return V.Box("fill", mid, corners).Key("reticle");
        }

        // ------------------------------------------------------------------ rooms

        string RoomArtState(Room room)
        {
            if (room.state == "building" || room.state == "upgrading" || room.state == "damaged") return room.state;
            if (room.offlineUntil > G.Now) return "off";
            return "ok";
        }

        VNode RoomNode(Room room, float cw)
        {
            var def = RoomData.Get(room.def);
            int wCells = def != null ? def.w : 1;
            float w = wCells * cw;
            var theme = Theme.Facility;
            string artState = RoomArtState(room);
            string defId = room.def; int level = room.level;
            var box = V.Box(null).Key("room." + room.id).St(new Style().Abs(room.x * cw, room.y * CellH, null, null).Size(w, CellH).Clip());
            box.Add(V.Art((p, ww, hh, t) => UiArt.Room(p, ww, hh, defId, level, theme, t, artState), "room:" + defId + ":" + level + ":" + theme.id + ":" + artState, w, CellH));

            // staff standing in the room
            float fx = 10, fh = 46, fw = 34;
            var people = V.Row(null).St(new Style().Abs(8, null, 8, 5).Al(Align.End).Clip().H(fh));
            int maxFigures = Math.Max(1, (int)((w - 20) / (fw - 4)));
            int shown = 0;
            for (int i = 0; i < room.staff.Count && shown < maxFigures; i++, shown++) people.Add(Kit.Portrait(G, "h" + room.staff[i], fw, fh, false).Key("h" + room.staff[i]).St(new Style().Margin(0, 0, -4, 0)));
            for (int i = 0; i < room.bots.Count && shown < maxFigures; i++, shown++) people.Add(Kit.Portrait(G, "r" + room.bots[i], fw, fh - 6, false).Key("r" + room.bots[i]).St(new Style().Margin(0, 0, -4, 0)));
            for (int i = 0; i < room.guests.Count && shown < maxFigures; i++, shown++) people.Add(Kit.Portrait(G, "a" + room.guests[i], fw, fh - 8, false).Key("a" + room.guests[i]).St(new Style().Margin(0, 0, -4, 0)));
            // specimens living in containment
            if (def != null && def.alienCap > 0)
                for (int i = 0; i < G.S.aliens.Count && shown < maxFigures; i++)
                    if (G.S.aliens[i].room == room.id && G.S.aliens[i].busy == "") { people.Add(Kit.Portrait(G, "a" + G.S.aliens[i].id, fw + 4, fh - 4, false).Key("c" + G.S.aliens[i].id).St(new Style().Margin(0, 0, -2, 0))); shown++; }
            if (fx > 0 && shown > 0) box.Add(people);

            // overlays for state
            Job job = G.JobFor(room.id);
            bool construction = job != null && (job.kind == "build" || job.kind == "upgrade" || job.kind == "repair");
            if (room.state == "building" || room.state == "upgrading")
            {
                box.Add(V.Box(null,
                    V.Row("row", Kit.Icon(room.state == "building" ? "build" : "up", 22, Theme.Hazard).St(new Style().Margin(0, 0, 6, 0)), V.Text(room.state == "building" ? "BUILDING" : "UPGRADING", "t-cap c-hazard")).St(new Style().J(Justify.Center)),
                    Kit.JobBar(G, job, Theme.Hazard, 20).St(new Style().Margin(14, 6, 14, 0))).St(new Style().Fill().J(Justify.Center).Bg(Theme.Bg0.A(room.state == "building" ? 0.66f : 0.45f))));
            }
            else if (room.state == "damaged")
            {
                var veil = V.Box(null,
                    V.Row("tag", Kit.Icon("warn", 16, Col.White).St(new Style().Margin(0, 0, 4, 0)), V.Text("DAMAGED " + room.damage + "%")).St(new Style().Self(Align.Center).Bg(Theme.Bad).Border(2, Col.White).Color(Col.White)))
                    .St(new Style().Fill().J(Justify.Center).Bg(Theme.BadDark.A(0.45f)));
                if (construction) veil.Add(Kit.JobBar(G, job, Theme.Good, 20).St(new Style().Margin(14, 6, 14, 0)));
                box.Add(veil);
            }
            else if (room.offlineUntil > G.Now)
            {
                Live();
                box.Add(V.Box(null,
                    V.Row("tag", Kit.Icon("pause", 16, Theme.Hazard).St(new Style().Margin(0, 0, 4, 0)), V.Text("OFFLINE " + Fmt.Time((room.offlineUntil - G.Now) / 1000.0))).St(new Style().Self(Align.Center).Bg(Theme.Bg0).Border(2, Theme.Hazard).Color(Theme.Hazard)))
                    .St(new Style().Fill().J(Justify.Center).Bg(Theme.Bg0.A(0.55f))));
            }

            // name plate: gunmetal, bevelled, with the department's colour down its leading edge
            int maxLevel = G.B.maxRoomLevel;
            Col dept = Theme.DeptCol(def != null ? def.cat : "");
            var plate = V.Row(null,
                V.Box(null).St(new Style().W(4).Self(Align.Stretch).Radius(2).Grad(dept.Light(0.25f), dept.Dark(0.3f)).Margin(0, 0, 6, 0)),
                V.Box(null,
                    V.Text(def != null ? def.name : room.def, "t-cut").St(new Style().Font(FontId.Bold, Theme.Fs(14)).Spacing(0.3f).Color(Theme.Text)),
                    def != null && def.id == "corridor" ? null : Kit.Pips(room.level, maxLevel).St(new Style().Margin(-2, 2, 0, 0))).St(new Style().Shrink(1)))
                .St(new Style().Abs(5, 5, null, null).Max(w - 10, null).Grad(Col.Hex(0x2b373e, 0.95f), Col.Hex(0x0e1519, 0.95f))
                    .Bevel(Col.White.A(0.2f), Col.Black.A(0.45f), Col.Black.A(0.75f), 1, 2).Radius(6).Pad(4, 4, 9, 4));
            box.Add(plate);

            // warning chips (bottom right): shapes + icons, not just colour
            var warn = V.Row(null).St(new Style().Abs(null, null, 5, 5));
            if (def != null && G.RoomRunning(room))
            {
                var eff = G.Efficiency(room);
                if (G.SlotsOf(room) > 0 && room.staff.Count == 0) warn.Add(WarnChip("people", Theme.Hazard, "nostaff"));
                if (def.power > 0 && eff.power < 0.999f) warn.Add(WarnChip("SPARK", Theme.Bad, "power"));
                if (def.eat != "" && eff.input <= 0.001f) warn.Add(WarnChip(RoomData.Res(def.eat) != null ? RoomData.Res(def.eat).icon : "warn", Theme.Bad, "input"));
            }
            if (warn.kids != null) box.Add(warn);

            // the room itself is one big button; things you can tap *on* it are siblings layered above
            int id = room.id;
            var hit = V.Button("fill", null).Id("room." + room.id);
            if (facMode == "") hit.onClick = () => OpenRoom(id);
            else if (facMode == "dig") hit.onClick = () => Toast("That is a room. Rooms are where the digging stops.", "info");
            else hit.onClick = () => Toast("Occupied.", "bad");
            if (inspectRoom == room.id && ModalOpen("room")) hit.St(new Style().Border(3, Theme.Hazard).Radius(4));
            if (moveRoom == room.id) hit.St(new Style().Border(3, Theme.Cyan).Radius(4));
            box.Add(hit);

            int crates = G.CratesIn(room);
            if (crates > 0 && facMode == "" && def != null)
            {
                var bubble = V.Button(null, () => { double got = G.Collect(room); if (got > 0) Toast("+" + Fmt.Num(got) + " " + RoomData.ResName(def.prod), "good"); },
                    Kit.ResIcon(def.prod, 26),
                    V.Text("x" + crates, "t-bold").St(new Style().Margin(5, 0, 0, 0).Color(Theme.Text))).Id("collect." + room.id);
                bubble.St(new Style().Row().Center().Abs(null, 4, 4, null).Size(Theme.Touch + 14, Theme.Touch).Radius(Theme.Touch / 2).Bg(Theme.Bg0.A(0.94f)).Border(3, Theme.Hazard));
                bubble.sfx = "";
                if (!Theme.ReducedMotion) bubble.anim = "bob";
                box.Add(bubble);
            }
            else if (job != null && job.done && facMode == "")
            {
                string screen = FuncScreen(def);
                var ready = V.Button(null, () => { if (screen != null) Go(screen); },
                    Kit.Icon("check", 20, Col.Hex(0x10240a)), V.Text("READY", "t-cap").St(new Style().Margin(4, 0, 0, 0).Color(Col.Hex(0x10240a)))).Id("ready." + room.id);
                ready.St(new Style().Row().Center().Abs(null, 4, 4, null).Size(96, 46).Radius(23).Bg(Theme.Good).Border(3, Col.Hex(0x10240a)));
                if (!Theme.ReducedMotion) ready.anim = "bob";
                box.Add(ready);
            }
            return box;
        }

        VNode WarnChip(string icon, Col c, string key)
        {
            return V.Box(null, Kit.Icon(icon, 18, c)).Key(key).St(new Style().Size(28, 28).Center().Radius(14).Bg(Theme.Bg0).Border(2, c).Margin(4, 0, 0, 0));
        }

        /// <summary>Which screen runs a room's function (inspector shortcut, READY bubbles).</summary>
        static string FuncScreen(RoomDef def)
        {
            if (def == null) return null;
            switch (def.func)
            {
                case "mutate": return "genetics";
                case "breed": return "breeding";
                case "contain": return "specimens";
                case "expedition": return "expeditions";
                case "research": return "research";
                case "craft": case "weapons": case "armoury": case "cyber": return "workshop";
                case "robots": return "robots";
                case "comms": return "trade";
                case "command": case "ai": return "dave";
                case "train": case "gym": case "heal": case "clone": case "edu": return "people";
                case "security": case "defcon": return "battle";
                default: return null;
            }
        }

        // ------------------------------------------------------------------ viewport overlays

        VNode Crews()
        {
            int busy = G.BusyCrews, total = G.BuildCrews;
            var row = V.Button(null, OpenCrews).Id("hud.crews");
            row.St(new Style().Row().Al(Align.Center));
            row.Add(V.Text("CREWS", "t-cap").St(new Style().Margin(0, 0, 8, 0)));
            for (int i = 0; i < total; i++)
                row.Add(V.Box(null, Kit.Icon("build", 18, i < busy ? Theme.HazardInk : Theme.Faint)).Key("c" + i).St(new Style().Size(30, 30).Center().Radius(15).Margin(2, 0).Bg(i < busy ? Theme.Hazard : Theme.Bg0).Border(2, i < busy ? Theme.HazardDark : Theme.Line)));
            row.Add(V.Text((total - busy) + " free", "t-bold").St(new Style().Margin(8, 0, 0, 0).Color(busy >= total ? Theme.Bad : Theme.Text)));
            row.St(new Style().Bg(Theme.Bg0.A(0.92f)).Border(2, Theme.LineSoft).Radius(12).Pad(12, 0).H(Theme.Touch));
            return row;
        }

        void OpenCrews() { OpenPopover("crews", CrewsPopover, "tr"); }

        /// <summary>What the construction crews are up to: every dig, build, upgrade and repair with its timer.</summary>
        VNode CrewsPopover()
        {
            if (G == null) return null;
            var list = V.Box(null);
            int shown = 0;
            for (int i = 0; i < G.S.jobs.Count; i++)
            {
                var j = G.S.jobs[i];
                if (j.kind != "dig" && j.kind != "build" && j.kind != "upgrade" && j.kind != "repair") continue;
                var room = j.room > 0 ? G.RoomById(j.room) : null;
                var def = room != null ? RoomData.Get(room.def) : null;
                string what = j.kind == "dig" ? "Digging at level " + (j.y + 1) + " down"
                    : (j.kind == "build" ? "Building the " : j.kind == "upgrade" ? "Upgrading the " : "Repairing the ") + (def != null ? def.name : "room");
                list.Add(V.Box(null,
                    V.Text(what, "t-bold t-wrap"),
                    Kit.JobBar(G, j).St(new Style().Margin(0, 4, 0, 0))).Key("job" + j.id).St(new Style().Margin(0, 0, 0, 12)));
                shown++;
            }
            if (shown == 0) list.Add(Kit.Para("Nobody is building anything. The crews are \"reviewing the plans\", which is what they call the kettle.", "t-body c-dim"));
            var pop = Kit.Panel(
                V.Row("row",
                    V.Box(null,
                        V.Text("CONSTRUCTION CREWS", "t-cap c-hazard"),
                        V.Text(G.BusyCrews + " of " + G.BuildCrews + " busy", "t-h3")).St(new Style().Grow(1).Shrink(1).Basis(0)),
                    Kit.IconBtn("btn.crews.close", "close", () => CloseModal("crews"), 0, null, null, true)),
                Kit.Para("Each dig, build, upgrade and repair needs a free crew. A higher Command Centre brings more of them.", "t-sm c-dim"),
                Kit.Divider(),
                list).Id("pop.crews");
            pop.St(new Style().W(Math.Min(460, CanvasWidth - 40)).Pad(16));
            return pop;
        }

        VNode FacilityDock()
        {
            int crates = G.TotalCrates();
            var dock = V.Row(null).Key("dock.actions").St(new Style().Abs(null, null, 12 + SafeRight, 12 + SafeBottom).Al(Align.Center));
            dock.Add(Crews());
            if (crates > 0)
                dock.Add(Kit.Btn("btn.collect", "Collect " + crates, () =>
                {
                    var got = G.CollectAll();
                    var parts = new List<string>();
                    foreach (var kv in got) parts.Add("+" + Fmt.Num(kv.Value) + " " + RoomData.ResName(kv.Key));
                    if (parts.Count > 0) Toast(string.Join(", ", parts.ToArray()), "good");
                }, "good", "gift").St(new Style().Margin(10, 0, 0, 0)));
            dock.Add(Kit.Secondary("btn.dig", "Dig", () => SetMode("dig"), "dig").St(new Style().Margin(10, 0, 0, 0)));
            dock.Add(Kit.Primary("btn.build", "Build", () => SetMode("build"), "build").St(new Style().Margin(10, 0, 0, 0)));
            return dock;
        }

        VNode ModeBanner(RoomDef placing, Room moving)
        {
            var banner = V.Row(null).Key("banner").St(new Style().Abs(null, null, 12 + SafeRight, 12 + SafeBottom).Al(Align.Center).Bg(Theme.Bg0.A(0.95f)).Border(3, Theme.Hazard).Radius(14).Pad(14, 8).Max(CanvasWidth - Theme.RailW - SafeLeft - SafeRight - 24, null));
            if (facMode == "dig")
            {
                bool busy = G.BusyCrews >= G.BuildCrews;
                banner.Add(Kit.Icon("dig", 34, Theme.Hazard).St(new Style().Margin(0, 0, 12, 0)));
                banner.Add(V.Box(null,
                    V.Text("EXCAVATION", "t-cap c-hazard"),
                    V.Text(busy ? "Every crew is busy. Wait for one to finish." : "Tap highlighted rubble. Deeper rock costs more.", "t-bold t-wrap")).St(new Style().Shrink(1).Margin(0, 0, 14, 0).Max(360, null)));
                banner.Add(Crews());
                banner.Add(Kit.Primary("btn.mode.done", "Done", () => SetMode(""), "check").St(new Style().Margin(10, 0, 0, 0)));
            }
            else if (placing != null)
            {
                string why = null; bool space = false;
                var fac = G.S.facility;
                for (int y = 0; y < fac.dug.Count && !space; y++)
                    for (int x = 0; x < fac.cols && !space; x++)
                        if (G.PlaceBlocker(placing, x, y) == null) { space = true; why = G.BuildBlocker(placing, x, y); }
                if (!space) why = G.RoomLocked(placing) ?? "There is no excavated space " + (placing.w > 1 ? placing.w + " cells wide" : "free") + ". Dig first.";
                string pid = placing.id; var theme = Theme.Facility;
                banner.Add(V.Art((p, w, h, t) => UiArt.Room(p, w, h, pid, 1, theme, t, "ok"), "thumb:" + pid + ":" + theme.id, 92, 52).St(new Style().Margin(0, 0, 12, 0)));
                banner.Add(V.Box(null,
                    V.Text("PLACING  ·  " + placing.w + (placing.w == 1 ? " CELL" : " CELLS") + " WIDE", "t-cap c-hazard"),
                    V.Text(placing.name, "t-bold t-wrap"),
                    Kit.CostRow(G, placing.cost, why, G.Duration(placing.buildSec, "build.speed") / 1000.0)).St(new Style().Shrink(1).Margin(0, 0, 14, 0).Max(430, null)));
                banner.Add(Kit.Secondary("btn.build.change", "Change", () => { buildDef = null; }, "swap"));
                banner.Add(Kit.Ghost("btn.mode.done", "Cancel", () => SetMode(""), "close").St(new Style().Margin(10, 0, 0, 0)));
            }
            else if (moving != null)
            {
                var def = RoomData.Get(moving.def);
                banner.Add(Kit.Icon("swap", 34, Theme.Cyan).St(new Style().Margin(0, 0, 12, 0)));
                banner.Add(V.Box(null,
                    V.Text("RELOCATING", "t-cap c-cyan"),
                    V.Text((def != null ? def.name : "Room") + ": tap a highlighted cavity.", "t-bold t-wrap"),
                    Kit.CostRow(G, G.MoveCost(moving), moving.state != "active" ? G.MoveBlocker(moving, moving.x, moving.y) : null)).St(new Style().Shrink(1).Margin(0, 0, 14, 0).Max(430, null)));
                banner.Add(Kit.Ghost("btn.mode.done", "Cancel", () => SetMode(""), "close"));
            }
            return Kit.Swallow(banner);
        }

        VNode FacilityAlerts()
        {
            var S = G.S;
            var col = V.Box(null).Key("alerts").St(new Style().Abs(null, 10, 12 + SafeRight, null).Al(Align.End));
            var step = G.TutorialStep;
            if (S.battle != null) col.Add(Alert("alert.battle", "battle", "Battle in progress", Theme.Bad, () => Go("battle")));
            else if (step != null && step.id == "capture") col.Add(Alert("alert.battle", "warn", "Something is giggling in the vents", Theme.Hazard, () => Go("battle", "tutorial")));
            int loose = G.LooseAliens().Count;
            if (loose > 0) col.Add(Alert("alert.loose", "aliens", Fmt.Plural(loose, "specimen") + " on the loose!", Theme.Bad, () => Go("specimens")));
            int back = NavBadge("expeditions");
            if (back > 0) col.Add(Alert("alert.expedition", "map", back == 1 ? "An expedition has returned" : back + " expeditions have returned", Theme.Good, () => Go("expeditions")));
            int reveal = NavBadge("genetics");
            if (reveal > 0) col.Add(Alert("alert.reveal", "dna", "A mutation is ready to reveal", Theme.Good, () => Go("genetics")));
            if (NavBadge("breeding") > 0) col.Add(Alert("alert.hatch", "egg", "An egg is ready to hatch", Theme.Good, () => Go("breeding")));
            if (S.applicants.Count > 0 && G.TutorialDone) col.Add(Alert("alert.applicants", "people", Fmt.Plural(S.applicants.Count, "survivor") + " at the blast door", Theme.Cyan, () => Go("people")));
            if (G.TutorialDone && G.PatrolsUnlocked() && G.PatrolBlocker() == null && S.battle == null) col.Add(Alert("alert.patrol", "shield", "Hostiles sighted on the perimeter", Theme.Hazard, () => Go("battle", "patrol")));
            // keep the pile short; the rail badges carry the rest
            while (col.kids != null && col.kids.Count > 3) col.kids.RemoveAt(col.kids.Count - 1);
            return col;
        }

        VNode Alert(string id, string icon, string text, Col c, Action onClick)
        {
            var b = V.Button(null, onClick,
                Kit.Icon(icon, 26, c).St(new Style().Margin(0, 0, 10, 0)),
                V.Text(text, "t-bold t-wrap").St(new Style().Shrink(1)),
                Kit.Icon("right", 20, Theme.Dim).St(new Style().Margin(8, 0, 0, 0))).Id(id);
            b.St(new Style().Row().Al(Align.Center).Min(null, 56).Max(430, null).Pad(14, 6).Radius(28).Margin(0, 0, 0, 8).Bg(Theme.Bg0.A(0.94f)).Border(3, c));
            if (!Theme.ReducedMotion) b.enter = "slideleft";
            return b;
        }

        // ------------------------------------------------------------------ build tray

        static readonly string[] buildCats = { "infra", "science", "military", "life" };
        static readonly string[] buildCatNames = { "Infrastructure", "Science", "Military", "Quality of Life" };

        VNode BuildTray()
        {
            var cards = V.Scroll(null).Key("build.cards." + buildCat).St(new Style().Row().Grow(1).Shrink(1).Basis(0).Pad(0, 8, 0, 0));
            // available first, then locked, so the useful cards are under the thumb
            var defs = new List<RoomDef>();
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < RoomData.Rooms.Count; i++)
                {
                    var d = RoomData.Rooms[i];
                    if (d.cat != buildCat || d.id == "command") continue;
                    bool locked = G.RoomLocked(d) != null;
                    if ((pass == 0) != locked) defs.Add(d);
                }
            for (int i = 0; i < defs.Count; i++) cards.Add(BuildCard(defs[i]));
            var tray = V.Box(null,
                V.Row("row",
                    Kit.Grow(Kit.Tabs("tab.build", buildCats, buildCatNames, buildCat, c => { buildCat = c; }, buildCats)),
                    Kit.Gap(10),
                    Crews(),
                    Kit.Gap(10),
                    Kit.IconBtn("btn.mode.done", "close", () => SetMode(""))),
                cards).Key("tray").Id("tray.build");
            tray.St(new Style().Abs(0, null, 0, 0).H(TrayH + SafeBottom).Bg(Theme.Bg1).Border(0, Theme.Hazard).Pad(12, 10, 12 + SafeRight, 10 + SafeBottom));
            tray.style.borderT = 4;
            Kit.Swallow(tray);
            if (!Theme.ReducedMotion) tray.enter = "slideup";
            return tray;
        }

        VNode BuildCard(RoomDef d)
        {
            string locked = G.RoomLocked(d);
            var theme = Theme.Facility;
            string id = d.id;
            int have = G.CountRooms(d.id);
            var body = V.Button("card", null,
                V.Art((p, w, h, t) => UiArt.Room(p, w, h, id, 1, theme, t, "ok"), "thumb:" + id + ":" + theme.id, 220, 56).St(new Style().Self(Align.Center).Opacity(locked != null ? 0.5f : 1f)),
                V.Text(d.name, "t-bold t-cut").St(new Style().Margin(0, 6, 0, 4).Font(FontId.Bold, Theme.Fs(18)).Shrink(0)),
                locked != null
                    ? Kit.Blocker(locked)
                    : Kit.CostRow(G, d.cost, null, G.Duration(d.buildSec, "build.speed") / 1000.0),
                V.Text(d.w + (d.w == 1 ? " cell" : " cells") + (d.max < 9 ? "  ·  " + have + "/" + d.max + " built" : have > 0 ? "  ·  " + have + " built" : ""), "t-cap").St(new Style().Abs(12, null, null, 8))).Id("card.build." + d.id);
            body.St(new Style().Size(244, 208).Pad(10, 10, 10, 26).Clip());
            Kit.Wire(body, () => { buildDef = id; }, locked);
            var wrap = V.Box(null, body,
                Kit.IconBtn("info.build." + d.id, "info", () => RoomInfo(d), 0, null, null, true, Theme.Text).St(new Style().Abs(null, 2, 2, null).Size(56, 56).Bg(Theme.Bg0.A(0.6f)).Radius(28))).Key(d.id).St(new Style().Margin(0, 0, 10, 0));
            return wrap;
        }

        /// <summary>The fact sheet for a room type (build tray "i" and the inspector).</summary>
        void RoomInfo(RoomDef d)
        {
            var facts = V.Box(null);
            if (d.prod != "") facts.Add(Kit.KeyVal("Produces", RoomData.ResName(d.prod) + (d.rate > 0 ? "  " + Fmt.Rate(d.rate) : "")));
            if (d.eat != "") facts.Add(Kit.KeyVal("Consumes", RoomData.ResName(d.eat) + "  " + Fmt.Rate(-d.eatRate)));
            facts.Add(Kit.KeyVal("Power", d.power < 0 ? "Supplies " + (-d.power) : d.power > 0 ? "Uses " + d.power : "None"));
            if (d.slots > 0) facts.Add(Kit.KeyVal("Staff posts", d.slots + "  ·  works best with " + HumanData.AttrNames[(int)d.attr]));
            if (d.pop > 0) facts.Add(Kit.KeyVal("Beds", "+" + d.pop));
            if (d.alienCap > 0) facts.Add(Kit.KeyVal("Specimen cells", "+" + d.alienCap));
            if (d.robotCap > 0) facts.Add(Kit.KeyVal("Robot bays", "+" + d.robotCap));
            if (d.morale != 0) facts.Add(Kit.KeyVal("Morale", (d.morale > 0 ? "+" : "") + d.morale));
            if (d.security > 0) facts.Add(Kit.KeyVal("Security", "+" + d.security));
            if (d.caps.Count > 0) facts.Add(Kit.KeyVal("Storage", "Adds capacity for " + d.caps.Count + " resources"));
            if (d.likes.Length > 0) facts.Add(Kit.KeyVal("Likes being next to", TagNames(d.likes)));
            if (d.dislikes.Length > 0) facts.Add(Kit.KeyVal("Dislikes being next to", TagNames(d.dislikes)));
            Info(d.name, d.desc, V.Box(null, Kit.Gap(8), facts).St(new Style().Min(520, null)));
        }

        /// <summary>Turns adjacency tags into room names the player recognises ("lab" → "Research Laboratory").</summary>
        static string TagNames(string[] tags)
        {
            var names = new List<string>();
            for (int i = 0; i < tags.Length; i++)
            {
                var exact = RoomData.Get(tags[i]);
                string best = exact != null ? exact.name : null;
                if (best == null)
                {
                    int n = 0; string only = null;
                    for (int k = 0; k < RoomData.Rooms.Count; k++)
                        if (Array.IndexOf(RoomData.Rooms[k].tags, tags[i]) >= 0) { n++; only = RoomData.Rooms[k].name; }
                    best = n == 1 ? only : Fmt.Cap(tags[i]) + " rooms";
                }
                if (!names.Contains(best)) names.Add(best);
            }
            return string.Join(", ", names.ToArray());
        }

        // ------------------------------------------------------------------ tutorial pointers on this screen

        string FacilityTutorialTarget(TutorialStep step)
        {
            string t = step.target;
            bool sheet = ModalOpen("room");
            if (t.StartsWith("room:"))
            {
                var room = G.RoomOfDef(t.Substring(5));
                if (room == null) return null;
                if (sheet && inspectRoom == room.id) return room.state == "damaged" && !G.JobInRoom(room.id, "repair") ? "btn.repair" : null;
                if (sheet) return "btn.close";
                if (facMode != "") return "btn.mode.done";
                return G.JobInRoom(room.id, "repair") ? null : "room." + room.id;
            }
            if (t == "battle") return sheet ? "btn.close" : "alert.battle";
            if (t.StartsWith("build:"))
            {
                var def = RoomData.Get(t.Substring(6));
                if (def == null || G.RoomOfDef(def.id) != null) return null;     // already under construction: just wait
                if (sheet) return "btn.close";
                var fac = G.S.facility;
                int px = -1, py = -1;
                for (int y = 0; y < fac.dug.Count && px < 0; y++)
                    for (int x = 0; x < fac.cols && px < 0; x++)
                        if (G.PlaceBlocker(def, x, y) == null) { px = x; py = y; }
                if (px < 0) return DigTutorialTarget();
                if (facMode != "build") return facMode == "" ? "btn.build" : "btn.mode.done";
                if (buildDef == null) return buildCat != def.cat ? "tab.build." + def.cat : "card.build." + def.id;
                if (buildDef != def.id) return "btn.build.change";
                return "cell." + px + "." + py;
            }
            if (t == "dig") return sheet ? "btn.close" : DigTutorialTarget();
            return null;
        }

        string DigTutorialTarget()
        {
            if (facMode != "dig") return facMode == "" ? "btn.dig" : "btn.mode.done";
            var fac = G.S.facility;
            // widen an existing level first (that is what makes space for a two-cell room), then go deeper
            for (int y = 0; y < fac.dug.Count; y++)
                for (int x = 0; x < fac.cols; x++)
                    if (x != fac.shaftX && !G.IsDug(x, y) && G.DigBlocker(x, y) == null) return "cell." + x + "." + y;
            for (int y = 0; y <= fac.dug.Count; y++)
                for (int x = 0; x < fac.cols; x++)
                    if (!G.IsDug(x, y) && G.DigBlocker(x, y) == null) return "cell." + x + "." + y;
            return null;
        }
    }
}
