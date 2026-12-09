using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// The Research Laboratory: twelve fields down the page, tiers left to right, a line for every prerequisite.
    /// Tapping a project opens its sheet (what it does, what it needs, what it unlocks, what it costs).
    /// States, blockers, costs and durations are the Game's (ResearchState / ResearchBlocker / ResearchCost /
    /// ResearchSeconds); the "unlocks" lists are a plain scan of the data tables for defs gated by the project.
    /// </summary>
    public sealed partial class UiApp
    {
        string researchSel;                                     // project whose sheet is open
        Game researchSeenFor;                                   // the game the set below belongs to
        HashSet<string> researchSeen = new HashSet<string>();   // completed projects already announced

        const int TechCols = 6;

        sealed class TechUnlock { public string icon, item, name, kind; }

        /// <summary>Tree geometry for the current canvas; every connector is laid out from these numbers.</summary>
        struct TechGrid
        {
            public float w, pitch, nodeW, nodeH, headH, rowH, left;
            public float X(int col) { return left + col * pitch; }
            public float Gutter(int col) { return X(col) - 15; }
            public float RowTop(int row) { return row * rowH; }
            public float NodeTop(int row) { return RowTop(row) + 6 + headH; }
            public float Mid(int row) { return NodeTop(row) + nodeH / 2f; }
        }

        TechGrid TechLayout()
        {
            var g = new TechGrid();
            g.w = CanvasWidth - SafeLeft - SafeRight - Theme.Pad * 2 - 10;
            g.left = 18;
            g.pitch = (float)Math.Floor((g.w - g.left) / TechCols);
            g.nodeW = g.pitch - 30;
            g.nodeH = Theme.TextScale > 1.05f ? 104 : 86;
            g.headH = Theme.Fs(15) + 10;
            g.rowH = 6 + g.headH + g.nodeH + 14;
            return g;
        }

        static int BranchIndex(string branch)
        {
            for (int i = 0; i < ResearchData.Branches.Length; i++) if (ResearchData.Branches[i][0] == branch) return i;
            return 0;
        }

        Job ResearchJob(string id)
        {
            for (int i = 0; i < G.S.jobs.Count; i++) if (G.S.jobs[i].kind == "research" && G.S.jobs[i].def == id) return G.S.jobs[i];
            return null;
        }

        VNode ResearchScreen()
        {
            ResearchAnnounce();
            int done = G.S.research.done.Count, total = ResearchData.All.Count;
            var jobs = JobsOfKind(G, "research");
            string sub = done >= total ? "Everything has been researched. The whiteboard is finally clean."
                : done + " of " + total + " projects filed" + (jobs.Count > 0 ? "  ·  " + jobs.Count + " in progress" : "  ·  nothing in progress");
            bool sheetOpen = ModalOpen("research") && ResearchData.Get(researchSel) != null;
            var body = V.Box(null,
                LabStrip(jobs, done, total).St(Ps().Margin(0, 0, 0, 10)),
                Kit.ScrollY("research.tree", TechTree(sheetOpen), V.Gap(8, G.TutorialDone ? 6 : 84))).St(Ps().Grow(1).Shrink(1).Basis(0));
            return Kit.Screen("Research", sub, body, ResStrip("data"));
        }

        /// <summary>What the laboratory is doing right now: one cell per project slot, and how much of the tree is filed.</summary>
        VNode LabStrip(List<Job> jobs, int done, int total)
        {
            int slots = G.ResearchSlots();
            var row = V.Row(null).St(Ps().Al(Align.Stretch));
            row.Add(V.Box(null,
                V.Text("IN THE LAB", "t-cap c-hazard"),
                V.Text(jobs.Count + " / " + slots, "t-num")).St(Ps().J(Justify.Center).Margin(0, 0, 12, 0)));
            int cells = Math.Max(slots, jobs.Count);
            for (int i = 0; i < cells; i++)
            {
                VNode cell;
                if (i < jobs.Count)
                {
                    var j = jobs[i];
                    var d = ResearchData.Get(j.def);
                    string id = j.def;
                    cell = JobSlotCard(j, d != null ? d.name : "Something Classified", Kit.Icon("research", 30, Theme.Cyan), Theme.Cyan);
                    cell.onClick = () => OpenResearch(id);
                    cell.Id("research.job." + j.def);
                }
                else cell = FreeSlotCard("free" + i, jobs.Count == 0 && i == 0 ? "Idle. The scientists are doing the crossword." : "Slot free");
                row.Add(cell.St(Ps().Grow(1).Shrink(1).Basis(0).Margin(i == 0 ? 0 : 8, 0, 0, 0).Min(null, 68)));
            }
            if (cells == 0) row.Add(FreeSlotCard("none", "No laboratory. Research is currently a man with a clipboard.").St(Ps().Grow(1).Shrink(1).Basis(0)));
            row.Add(V.Box("panel-inset",
                V.Row("row",
                    V.Text("FILED", "t-cap").St(Ps().Margin(0, 0, 8, 0)),
                    V.Spacer(),
                    V.Text(done + " / " + total, "t-num")),
                Kit.Bar(total > 0 ? done / (float)total : 0, Theme.Good, null, 12).St(Ps().Margin(0, 6, 0, 0))).St(Ps().W(190).Pad(12, 8).J(Justify.Center).Margin(8, 0, 0, 0)));
            return row;
        }

        // ------------------------------------------------------------------ the tree

        static VNode TechBar(float x, float y, float w, float h, Col col)
        {
            return V.Box(null).St(Ps().Abs(x, y, null, null).Size(w, h).Bg(col).Radius(2));
        }

        static VNode TechDot(float cx, float cy, float r, Col col)
        {
            return V.Box(null).St(Ps().Abs(cx - r, cy - r, null, null).Size(r * 2, r * 2).Bg(col).Radius(r));
        }

        /// <summary>Colour of the line from a prerequisite into a project.</summary>
        Col TechLinkColour(ResearchDef from, ResearchDef to)
        {
            if (G.Researched(to.id)) return Theme.GoodDark;
            if (!G.Researched(from.id)) return Theme.Line;
            return G.IsResearching(to.id) ? Theme.Hazard : Theme.CyanDark;
        }

        /// <summary>
        /// An elbowed route from one project's right edge to another's left edge that never crosses a card: out into
        /// the gutter beside the source, along the gap above or below the target's row, down the target's gutter, in.
        /// </summary>
        static void TechRoute(VNode into, VNode ends, TechGrid g, ResearchDef from, ResearchDef to, Col col, float t)
        {
            int r1 = BranchIndex(from.branch), r2 = BranchIndex(to.branch), c1 = from.tier - 1, c2 = to.tier - 1;
            float y1 = g.Mid(r1), y2 = g.Mid(r2);
            float gx1 = g.Gutter(c1 + 1), gx2 = g.Gutter(c2);
            float h = t / 2f;
            into.Add(TechBar(g.X(c1) + g.nodeW, y1 - h, gx1 - (g.X(c1) + g.nodeW) + h, t, col));
            if (Math.Abs(gx1 - gx2) < 0.5f)
                into.Add(TechBar(gx1 - h, Math.Min(y1, y2) - h, t, Math.Abs(y2 - y1) + t, col));
            else
            {
                float lane = (r1 < r2 ? g.RowTop(r2) : g.RowTop(r2 + 1)) + 2;
                into.Add(TechBar(gx1 - h, Math.Min(y1, lane) - h, t, Math.Abs(lane - y1) + t, col));
                into.Add(TechBar(Math.Min(gx1, gx2) - h, lane - h, Math.Abs(gx2 - gx1) + t, t, col));
                into.Add(TechBar(gx2 - h, Math.Min(y2, lane) - h, t, Math.Abs(y2 - lane) + t, col));
            }
            into.Add(TechBar(gx2 - h, y2 - h, g.X(c2) - gx2 + h, t, col));
            ends.Add(TechDot(g.X(c2), y2, t + 2, col));
            ends.Add(TechDot(g.X(c1) + g.nodeW, y1, t + 1, col));
        }

        VNode TechTree(bool sheetOpen)
        {
            var g = TechLayout();
            var sel = sheetOpen ? ResearchData.Get(researchSel) : null;
            var tree = V.Box(null).St(Ps().W(g.w));
            // with the sheet open, the cards slide left so the chosen project is not hiding underneath it
            // (the field headings stay where they are)
            float shift = 0;
            if (sel != null)
            {
                float visible = g.w + 10 + Theme.Pad - Theme.SheetW - 12;
                float right = g.X(sel.tier - 1) + g.nodeW + 18;
                if (right > visible) shift = right - visible;
            }

            for (int r = 0; r < ResearchData.Branches.Length; r++)
            {
                string branch = ResearchData.Branches[r][0];
                var defs = new List<ResearchDef>();
                int filed = 0;
                for (int i = 0; i < ResearchData.All.Count; i++)
                    if (ResearchData.All[i].branch == branch) { defs.Add(ResearchData.All[i]); if (G.Researched(ResearchData.All[i].id)) filed++; }
                bool complete = filed == defs.Count;

                // the heading sits on a plate of page colour: a route that crosses it passes behind the words
                var head = V.Row(null,
                    V.Row(null,
                        V.Text(ResearchData.Branches[r][1].ToUpperInvariant(), "t-cap").St(Ps().Color(complete ? Theme.Good : Theme.Hazard).Margin(0, 0, 10, 0)),
                        V.Text(ResearchData.Branches[r][2], "t-sm c-faint")).St(Ps().Al(Align.Center).Bg(Theme.Bg1).Pad(0, 2, 8, 2)),
                    V.Spacer(),
                    complete ? Kit.Icon("check", 16, Theme.Good).St(Ps().Margin(0, 0, 4, 0)) : null,
                    V.Text(filed + " / " + defs.Count, "t-sm").St(Ps().Color(complete ? Theme.Good : Theme.Dim).Margin(0, 0, 14, 0)))
                    .St(Ps().Al(Align.Center).H(g.headH).Margin(g.left, 6, 0, 0));

                var lane = V.Box(null).St(Ps().H(g.nodeH + 14).Move(-shift, 0));
                float mid = g.nodeH / 2f;
                // prerequisites inside the field: straight across to the next tier, or ducking under a tier that is skipped
                for (int i = 0; i < defs.Count; i++)
                {
                    var d = defs[i];
                    for (int k = 0; k < d.req.Length; k++)
                    {
                        var q = ResearchData.Get(d.req[k]);
                        if (q == null || q.branch != branch) continue;
                        Col col = TechLinkColour(q, d);
                        float x1 = g.X(q.tier - 1) + g.nodeW, x2 = g.X(d.tier - 1);
                        if (d.tier - q.tier == 1) lane.Add(TechBar(x1, mid - 2, x2 - x1, 4, col));
                        else
                        {
                            float under = g.nodeH + 6;
                            // elbows sit either side of the gutter line that cross-field routes use
                            lane.Add(TechBar(x1, mid - 2, 7, 4, col));
                            lane.Add(TechBar(x1 + 3, mid - 2, 4, under - mid + 4, col));
                            lane.Add(TechBar(x1 + 3, under - 2, x2 - x1 - 8, 4, col));
                            lane.Add(TechBar(x2 - 9, mid - 2, 4, under - mid + 4, col));
                            lane.Add(TechBar(x2 - 9, mid - 2, 9, 4, col));
                        }
                        lane.Add(TechDot(x2, mid, 5, col));
                    }
                }
                for (int i = 0; i < defs.Count; i++)
                    lane.Add(TechNode(defs[i], g.X(defs[i].tier - 1), 0, g.nodeW, g.nodeH, sel == defs[i]));
                tree.Add(V.Box(null, head, lane).Key("branch." + branch).St(Ps().H(g.rowH)));
            }

            // the open project's connections to other fields, routed through the gutters
            if (sel != null)
            {
                var over = V.Box(null).Key("routes." + sel.id).St(Ps().Abs(0, 0, null, null).Size(g.w, 1).Move(-shift, 0));
                var ends = V.Box(null).Key("routeends." + sel.id).St(Ps().Abs(0, 0, null, null).Size(g.w, 1).Move(-shift, 0));
                for (int i = 0; i < ResearchData.All.Count; i++)
                {
                    var d = ResearchData.All[i];
                    if (d.branch == sel.branch || Array.IndexOf(d.req, sel.id) < 0) continue;
                    TechRoute(over, ends, g, sel, d, Theme.Cyan.A(0.55f), 3);
                }
                for (int k = 0; k < sel.req.Length; k++)
                {
                    var q = ResearchData.Get(sel.req[k]);
                    if (q == null || q.branch == sel.branch) continue;
                    TechRoute(over, ends, g, q, sel, G.Researched(q.id) ? Theme.Good : Theme.Hazard, 4);
                }
                // lines first in the pile, so headings and cards are drawn over them; the plugs at each end go on top
                if (over.kids != null)
                {
                    if (!Theme.ReducedMotion) { over.enter = "fade"; ends.enter = "fade"; }
                    tree.kids.Insert(0, over);
                    tree.Add(ends);
                }
            }

            return V.Box(null, tree).St(Ps().Clip());
        }

        VNode TechNode(ResearchDef d, float x, float y, float w, float h, bool selected)
        {
            string id = d.id;
            string state = G.ResearchState(d);
            bool cross = false;
            for (int k = 0; k < d.req.Length; k++) { var q = ResearchData.Get(d.req[k]); if (q != null && q.branch != d.branch) cross = true; }

            Col bg, border, ink;
            VNode foot;
            switch (state)
            {
                case "done":
                    bg = Col.Lerp(Theme.Bg1, Theme.Good, 0.16f); border = Theme.GoodDark; ink = Theme.Text;
                    foot = V.Row("row", Kit.Icon("check", 16, Theme.Good).St(Ps().Margin(0, 0, 5, 0)), V.Text("Filed", "t-sm c-good"));
                    break;
                case "active":
                {
                    bg = Theme.Bg2; border = Theme.Hazard; ink = Theme.Text;
                    var job = ResearchJob(d.id);
                    foot = job != null ? Kit.JobBar(G, job, Theme.Hazard, 18) : (VNode)V.Text("In progress", "t-sm c-hazard");
                    break;
                }
                case "available":
                {
                    string why = G.ResearchBlocker(d);
                    var cost = G.ResearchCost(d);
                    double data; cost.TryGetValue("data", out data);
                    bool afford = G.CanAfford(cost);
                    bg = Theme.Bg2; border = why == null ? Theme.Cyan : Theme.Line; ink = Theme.Text;
                    foot = V.Row("row",
                        Kit.ResIcon("data", 18).St(Ps().Margin(0, 0, 4, 0)),
                        V.Text(Fmt.Num(data) + (cost.Count > 1 ? " +" : ""), "t-sm").St(Ps().Font(FontId.Bold).Color(afford ? Theme.Text : Theme.Bad)),
                        V.Spacer(),
                        Kit.Icon("clock", 14, Theme.Faint).St(Ps().Margin(0, 0, 4, 0)),
                        V.Text(Fmt.Time(G.ResearchSeconds(d)), "t-sm c-dim"));
                    break;
                }
                default:
                {
                    // the line into the card already says "do the one before"; spell out only the less obvious reasons
                    string why = G.ResearchBlocker(d) ?? "";
                    bool obvious = false;
                    for (int k = 0; k < d.req.Length; k++)
                    {
                        var q = ResearchData.Get(d.req[k]);
                        if (q != null && q.branch == d.branch && !G.Researched(q.id)) obvious = true;
                    }
                    if (why.StartsWith("Requires: ")) why = "Needs " + why.Substring(10);
                    else if (why.StartsWith("Needs Command Centre level ")) why = (w >= 200 ? "Command Centre " : Theme.TextScale > 1.05f ? "Command " : "Command lv ") + why.Substring(27);
                    bg = Theme.Bg1; border = Theme.LineSoft; ink = Theme.Faint;
                    if (obvious)
                    {
                        var cost = G.ResearchCost(d);
                        double data; cost.TryGetValue("data", out data);
                        foot = V.Row("row",
                            Kit.Icon("lock", 14, Theme.Faint).St(Ps().Margin(0, 0, 6, 0)),
                            V.Text(Fmt.Num(data) + (cost.Count > 1 ? " +" : ""), "t-sm c-faint"),
                            V.Spacer(),
                            V.Text(Fmt.Time(G.ResearchSeconds(d)), "t-sm c-faint"));
                    }
                    else foot = V.Row("row", Kit.Icon("lock", 14, Theme.Hazard).St(Ps().Margin(0, 0, 5, 0)), Kit.Cut(why.TrimEnd('.'), "t-sm").St(Ps().Color(Theme.Dim)));
                    break;
                }
            }
            float bw = selected ? 3 : 2;
            // short titles get two lines of 15; the long ones three lines of 14, so nothing is ever cut mid-title
            bool longName = d.name.Length > 26;
            float namePx = Theme.Fs(longName ? 14 : 15);
            var name = V.Box(null, V.Text(d.name, "t-wrap").St(Ps().Font(FontId.Bold, namePx).Color(ink))).St(Ps().Max(null, (float)Math.Floor(namePx * 1.22f * (longName ? 3 : 2) + 1)).Clip());
            var b = V.Button(null, () => OpenResearch(id), name, V.Spacer(), foot).Id("research." + d.id).Key("n." + d.id);
            b.St(Ps().Abs(x, y, null, null).Size(w, h).Pad(11 - bw, 8 - bw, 11 - bw, 9 - bw).Radius(10).Bg(selected ? Col.Lerp(bg, Theme.Text, 0.08f) : bg).Border(bw, selected ? Theme.Text : border));
            b.sfx = "ui_tick";
            if (cross)
            {
                // a notch on the corner: this project also needs something from another field
                var notch = Kit.Icon("swap", 14, state == "locked" ? Theme.Faint : Theme.Dim).St(Ps().Abs(null, 6, 6, null));
                b.Add(notch);
                name.St(Ps().Pad(0, 0, 16, 0));
            }
            return b;
        }

        // ------------------------------------------------------------------ the project sheet

        void OpenResearch(string id)
        {
            if (ResearchData.Get(id) == null) return;
            researchSel = id;
            if (!ModalOpen("research")) OpenSheet("research", ResearchSheet, true);
        }

        /// <summary>Everything gated by a project: rooms, recipes, supplies, robots, catalysts, DAVE modules and permits.</summary>
        static List<TechUnlock> TechUnlocks(ResearchDef d)
        {
            var l = new List<TechUnlock>();
            foreach (var r in RoomData.Rooms) if (r.unlock == d.id) l.Add(new TechUnlock { icon = "build", name = r.name, kind = "Room" });
            foreach (var i in ItemData.All) if (i.unlock == d.id) l.Add(new TechUnlock { item = i.id, name = i.name, kind = Kit.SlotName(i.slot) + " recipe" });
            foreach (var s in ItemData.Supplies) if (s.unlock == d.id) l.Add(new TechUnlock { item = s.id, name = s.name, kind = "Workshop supply" });
            foreach (var b in ItemData.Robots) if (b.unlock == d.id) l.Add(new TechUnlock { icon = "robots", name = b.name, kind = "Robot model" });
            foreach (var c in GeneData.Catalysts) if (c.unlock == d.id) l.Add(new TechUnlock { icon = "dna", name = c.name, kind = "Catalyst" });
            foreach (var m in MetaData.DaveModules) if (m.unlock == d.id) l.Add(new TechUnlock { icon = "dave", name = m.name, kind = "DAVE module" });
            for (int k = 0; k < d.feats.Length; k++)
            {
                string f = d.feats[k], name = null, icon = "star";
                if (f == "deepdig1") { name = "Excavation below level 5"; icon = "build"; }
                else if (f == "deepdig2") { name = "Excavation below level 9"; icon = "build"; }
                else if (f == "breeding") { name = "Specimen breeding"; icon = "egg"; }
                else if (f == "hybrids") { name = "Cross-species hybrids"; icon = "dna"; }
                else if (f == "robots") { name = "Robot assembly"; icon = "robots"; }
                else if (f == "cyberop") { var c = HumanData.Class("cyberop"); if (c != null) { name = c.name; icon = "people"; } }
                else if (f.StartsWith("maptier")) { name = "Wasteland map ring " + f.Substring(7); icon = "map"; }
                if (name != null) l.Add(new TechUnlock { icon = icon, name = name, kind = f == "cyberop" ? "Staff class" : "Permit" });
            }
            return l;
        }

        static VNode TechUnlockRow(TechUnlock u, bool have)
        {
            VNode pic = u.item != null ? Kit.ItemPic(u.item, 0, 40)
                : V.Box(null, Kit.Icon(u.icon, 24, have ? Theme.Good : Theme.Cyan)).St(Ps().Size(40, 40).Center().Bg(Theme.Bg0).Radius(8));
            return V.Row("row",
                pic,
                V.Box(null,
                    V.Text(u.name, "t-bold t-wrap"),
                    V.Text(u.kind, "t-sm c-dim")).St(Ps().Grow(1).Shrink(1).Basis(0).Margin(10, 0, 0, 0)),
                have ? Kit.Icon("check", 18, Theme.Good) : null).St(Ps().Margin(0, 3));
        }

        VNode TechLinkRow(string idPrefix, ResearchDef q)
        {
            string qid = q.id;
            string st = G.ResearchState(q);
            string icon = st == "done" ? "check" : st == "active" ? "clock" : st == "available" ? "right" : "lock";
            Col col = st == "done" ? Theme.Good : st == "active" ? Theme.Hazard : st == "available" ? Theme.Cyan : Theme.Faint;
            string word = st == "done" ? "Filed" : st == "active" ? "In progress" : st == "available" ? "Available" : "Locked";
            var b = V.Button("panel-inset", () => { researchSel = qid; },
                Kit.Icon(icon, 20, col).St(Ps().Margin(0, 0, 10, 0)),
                V.Box(null,
                    V.Text(q.name, "t-bold t-wrap"),
                    V.Text(ResearchData.BranchName(q.branch) + "  ·  " + word, "t-sm c-dim t-wrap")).St(Ps().Grow(1).Shrink(1).Basis(0)),
                Kit.Icon("right", 16, Theme.Faint)).Id(idPrefix + q.id);
            b.St(Ps().Row().Al(Align.Center).Pad(12, 6).Min(null, Theme.Touch).Margin(0, 0, 0, 6));
            b.sfx = "ui_tick";
            return b;
        }

        VNode ResearchSheet()
        {
            var d = ResearchData.Get(researchSel);
            if (d == null) return null;
            string id = d.id;
            string state = G.ResearchState(d);
            string why = G.ResearchBlocker(d);
            var job = ResearchJob(d.id);
            var body = V.Box(null);

            Col tone = state == "done" ? Theme.Good : state == "active" ? Theme.Hazard : state == "available" ? Theme.Cyan : Theme.Faint;
            string word = state == "done" ? "Filed" : state == "active" ? "In Progress" : state == "available" ? "Available" : "Locked";
            string icon = state == "done" ? "check" : state == "active" ? "clock" : state == "available" ? "research" : "lock";
            body.Add(V.Row(null,
                Kit.Tag(word, tone, icon).St(Ps().Margin(0, 0, 6, 0)),
                Kit.Tag("Tier " + d.tier, Theme.Dim)).St(Ps().Margin(0, 2, 0, 8)));
            body.Add(Kit.Para(d.desc, "t-type-sm"));

            // requirements
            if (d.req.Length > 0 || d.cmd > 1)
            {
                body.Add(Kit.Section("Requires"));
                for (int k = 0; k < d.req.Length; k++)
                {
                    var q = ResearchData.Get(d.req[k]);
                    if (q != null) body.Add(TechLinkRow("research.req.", q));
                }
                if (d.cmd > 1)
                {
                    bool ok = state == "done" || G.CommandLevel >= d.cmd;
                    body.Add(V.Row("row",
                        Kit.Icon(ok ? "check" : "lock", 20, ok ? Theme.Good : Theme.Bad).St(Ps().Margin(12, 0, 10, 0)),
                        V.Text("Command Centre level " + d.cmd, "t-sm t-wrap").St(Ps().Color(ok ? Theme.Dim : Theme.Text).Grow(1).Shrink(1).Basis(0)),
                        ok ? null : V.Text("now " + G.CommandLevel, "t-sm c-bad").St(Ps().Margin(8, 0, 12, 0))).St(Ps().Min(null, 32)));
                }
            }

            // unlocks
            var unlocks = TechUnlocks(d);
            body.Add(Kit.Section(state == "done" ? "Unlocked" : "Unlocks"));
            if (unlocks.Count == 0) body.Add(Kit.Dim("Nothing you can hold. The improvement above is the whole of it, and the laboratory would like that to be enough."));
            else for (int i = 0; i < unlocks.Count; i++) body.Add(TechUnlockRow(unlocks[i], state == "done").Key("u" + i));

            // what it leads to
            var next = new List<ResearchDef>();
            for (int i = 0; i < ResearchData.All.Count; i++) if (Array.IndexOf(ResearchData.All[i].req, d.id) >= 0) next.Add(ResearchData.All[i]);
            if (next.Count > 0)
            {
                body.Add(Kit.Section("Leads to"));
                for (int i = 0; i < next.Count; i++) body.Add(TechLinkRow("research.next.", next[i]));
            }
            body.Add(V.Gap(8, 8));

            VNode footer;
            if (state == "done")
                footer = V.Row("row",
                    Kit.Icon("check", 22, Theme.Good).St(Ps().Margin(0, 0, 10, 0)),
                    V.Text("Researched, written up and filed. Nobody will read it.", "t-sm c-good t-wrap").St(Ps().Grow(1).Shrink(1).Basis(0))).St(Ps().Min(null, 48));
            else if (state == "active" && job != null)
            {
                string jid = job.id.ToString();
                string adOff = RewardedOff("trim", jid);
                footer = V.Box(null,
                    V.Row("row", V.Text("THE SCIENTISTS ARE ON IT", "t-cap c-hazard")).St(Ps().Margin(0, 0, 0, 6)),
                    Kit.JobBar(G, job, Theme.Hazard, 24),
                    adOff == null ? Kit.WideBtn("btn.research.trim", "Hurry Them Along", () => OfferRewarded("trim", jid), "secondary", "ad").St(Ps().Margin(0, 10, 0, 0)) : null);
            }
            else
                footer = V.Box(null,
                    Kit.CostRow(G, G.ResearchCost(d), why, G.ResearchSeconds(d)),
                    Kit.WideBtn("btn.research.start", "Begin Research", () =>
                    {
                        if (G.StartResearch(id)) Toast("Research begun: " + d.name + ".", "good");
                    }, "primary", "research", why).St(Ps().Margin(0, 10, 0, 0)));

            return Kit.Sheet(d.name, ResearchData.BranchName(d.branch), body, footer).Key("research.sheet");
        }

        // ------------------------------------------------------------------ completion

        /// <summary>Announces projects that finished since this screen last looked (the Game has already toasted and logged them).</summary>
        void ResearchAnnounce()
        {
            var done = G.S.research.done;
            if (researchSeenFor != G || done.Count < researchSeen.Count)
            {
                researchSeenFor = G;
                researchSeen = new HashSet<string>(done);
                return;
            }
            if (done.Count == researchSeen.Count) return;
            var fresh = new List<string>();
            for (int i = 0; i < done.Count; i++) if (researchSeen.Add(done[i])) fresh.Add(done[i]);
            if (fresh.Count == 0 || ModalOpen("research.done")) return;
            OpenDialog("research.done", () => ResearchDoneDialog(fresh));
        }

        VNode ResearchDoneDialog(List<string> ids)
        {
            var col = V.Box(null);
            var all = new List<TechUnlock>();
            col.Add(V.Row(null,
                V.Box(null, Kit.Icon("research", 44, Theme.Good)).St(Ps().Size(72, 72).Center().Bg(Theme.Bg0).Radius(36).Border(3, Theme.GoodDark)),
                V.Box(null,
                    V.Text(ids.Count == 1 ? "RESEARCH COMPLETE" : ids.Count + " PROJECTS COMPLETE", "t-cap c-good"),
                    V.Text(ids.Count == 1 ? ResearchData.Get(ids[0]).name : "The Laboratory Has Been Busy", "t-h2 t-wrap")).St(Ps().Grow(1).Shrink(1).Basis(0).Margin(16, 0, 0, 0).J(Justify.Center)),
                Kit.Stamp("FILED", "good", -9).St(Ps().Margin(12, 4, 4, 0))).St(Ps().Al(Align.Center)));
            for (int i = 0; i < ids.Count; i++)
            {
                var d = ResearchData.Get(ids[i]);
                if (d == null) continue;
                if (ids.Count > 1) col.Add(V.Text(d.name, "t-bold t-wrap").St(Ps().Margin(0, 10, 0, 0)));
                col.Add(Kit.Para(d.desc, "t-type-sm c-dim").St(Ps().Margin(0, ids.Count > 1 ? 2 : 12, 0, 0)));
                all.AddRange(TechUnlocks(d));
            }
            if (all.Count > 0)
            {
                col.Add(Kit.Section("Now available"));
                var grid = V.Row(null).St(Ps().Wrap());
                for (int i = 0; i < all.Count; i++)
                    grid.Add(V.Box(null, TechUnlockRow(all[i], false)).Key("u" + i).St(Ps().WPct(all.Count > 1 ? 50 : 100).Pad(0, 0, 10, 0)));
                col.Add(grid);
            }
            var body = V.Box(null, V.Scroll(null, col).Key("research.done").St(Ps().Shrink(1))).St(Ps().W(600).Max(null, 470));
            return Kit.Dialog(null, body,
                Kit.Primary("btn.research.ok", ids.Count == 1 ? "Splendid" : "Splendid, All Of It", () => CloseModal("research.done"), "check"));
        }
    }
}
