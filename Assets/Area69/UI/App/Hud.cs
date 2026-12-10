using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// In-game chrome for the facility (home) screen: the resource bar with its breakdown popover, the day counter and
    /// Extinction countdown, alert badges, and the navigation rail with unlock gating. Other screens use Kit.Screen
    /// (back button + title) and may put <see cref="ResStrip"/> in their header.
    /// </summary>
    public sealed partial class UiApp
    {
        static readonly string[] hudResOrder = { "food", "water", "scrap", "materials", "vouchers", "dna", "data", "biomass", "circuits", "medicine", "ammo" };

        /// <summary>A resource is shown once the facility has any use for it.</summary>
        bool ResVisible(string id)
        {
            var def = RoomData.Res(id);
            if (def == null) return false;
            if (def.tier == 0) return true;
            if (G.Res(id) >= 1 && def.tier == 1) return true;
            if (def.tier == 1) return G.HasRoom("genelab") || G.HasRoom("lab") || G.HasRoom("contain");
            return G.CommandLevel >= 2 || G.Res(id) > G.Cap(id) * 0.2 || G.NetRate(id) > 0;
        }

        VNode HudResChip(string id)
        {
            double amount = G.Res(id), cap = G.Cap(id), rate = G.NetRate(id);
            bool full = amount >= cap - 0.5 && rate >= 0;
            bool low = rate < -0.01 && amount < cap * 0.2;
            Col bar = full ? Theme.Hazard : low ? Theme.Bad : Theme.ResColour(id);
            var chip = V.Button(null, () => OpenStores(id),
                V.Row("row",
                    Kit.ResIcon(id, 24).St(new Style().Margin(0, 0, 5, 0)),
                    V.Text(Fmt.Num(amount), "t-num").St(new Style().Color(low ? Theme.Bad : Theme.Text))).St(new Style().J(Justify.Center)),
                Kit.Bar(cap <= 0 ? 0 : (float)(amount / cap), bar, null, 6).St(new Style().Margin(4, 3, 4, 0).Border(0, Theme.Bg0)),
                full ? Kit.Icon("warn", 16, Theme.Hazard).St(new Style().Abs(null, 0, 0, null)) : null,
                low ? Kit.Icon("down", 16, Theme.Bad).St(new Style().Abs(null, 0, 0, null)) : null).Id("res." + id);
            chip.St(new Style().W(HudChipW - 4).H(Theme.Touch - 4).J(Justify.Center).Radius(12).Margin(2, 0, 2, 0)
                .Bg(Theme.Bg0.A(0.55f)).Bevel(Theme.Lo, Theme.LineSoft.A(0.6f), Col.Lerp(Theme.LineSoft, Theme.Hi, 0.35f)));
            return chip;
        }

        const float HudChipW = 84f;

        /// <summary>Compact, non-interactive resource read-out for other screens' headers: ResStrip("dna", "data").</summary>
        public VNode ResStrip(params string[] ids)
        {
            var row = V.Row("row");
            if (G == null) return row;
            for (int i = 0; i < ids.Length; i++) row.Add(Kit.ResChip(ids[i], G.Res(ids[i])).Key(ids[i]).St(new Style().Margin(6, 0, 0, 0)));
            return row;
        }

        VNode Hud()
        {
            var S = G.S;
            // ---- left: day + facility name
            // the Supporter lanyard hangs next to the facility's name (entitlement "badge:supporter")
            var nameRow = V.Row("row",
                G.Owns("badge:supporter") ? Kit.SupporterBadge(true).St(new Style().Margin(0, 0, 5, 0)) : null,
                V.Text(S.facilityName, "t-cap t-cut").St(new Style().Grow(1).Shrink(1).Basis(0)));
            var dayBlock = V.Button(null, () => Go("daily"),
                Kit.Shadowed("DAY " + S.day.survivalDay, "t-h2 c-hazard"),
                nameRow).Id("hud.day");
            dayBlock.St(new Style().W(150).H(Theme.Touch).J(Justify.Center).Pad(6, 0, 6, 0));

            // ---- right: extinction, daily, incidents, dave, settings
            int days = G.DaysToExtinction();
            bool due = G.ExtinctionDue();
            var ext = V.Button(null, OpenExtinction,
                Kit.Icon("skull", 28, due ? Col.White : Theme.Bad).St(new Style().Margin(0, 0, 8, 0)),
                V.Box(null,
                    V.Text(due ? "DUE NOW" : "EXTINCTION", "t-cap").St(new Style().Color(due ? Col.White : Theme.Dim)),
                    V.Text(due ? "DEFEND!" : (days == 1 ? "1 day" : days + " days"), "t-bold").St(new Style().Color(due ? Col.White : Theme.Text)))).Id("hud.extinction");
            ext.St(new Style().Row().Al(Align.Center).H(Theme.Touch).Pad(10, 0, 12, 0).Radius(14).Margin(4, 0, 4, 0)
                .Bg(due ? Theme.Bad : Col.Lerp(Theme.Bg2, Theme.BadDark, 0.4f))
                .Bevel(due ? Col.White : Theme.Bad.Dark(0.25f), due ? Col.White : Theme.BadDark, due ? Theme.BadDark : Theme.Lo, 2, 4));
            if (due && !Theme.ReducedMotion) ext.anim = "pulse";

            int dailyBadge = G.TutorialDone ? G.ObjectivesReady() + (G.CalendarAvailable() ? 1 : 0) + (G.WeeklyReady() ? 1 : 0) + (!S.daily.reportSeen ? 1 : 0) : 0;
            int incidents = G.PendingIncidentCount();
            var right = V.Row("row",
                ext,
                Kit.IconBtn("hud.daily", "daily", () => Go("daily"), dailyBadge, "badge-hazard", ScreenLocked("daily"), true),
                Kit.IconBtn("hud.incidents", "incident", () => Go("incidents"), incidents, null, null, true),
                Kit.IconBtn("hud.dave", "dave", () => Go("dave"), 0, null, null, true, Theme.Cyan),
                Kit.IconBtn("hud.settings", "settings", () => Go("settings"), 0, null, null, true));

            // ---- middle: as many resource chips as fit, in priority order
            float rightW = 150 + 4 * Theme.Touch + 16;
            float avail = CanvasWidth - SafeLeft - SafeRight - 16 - 150 - rightW - 84;   // 84 = power chip
            int fit = Math.Max(3, (int)Math.Floor(avail / HudChipW));
            var res = V.Row("row").St(new Style().Grow(1).Shrink(1).Basis(0).Clip());
            int shown = 0;
            for (int i = 0; i < hudResOrder.Length && shown < fit; i++)
            {
                if (!ResVisible(hudResOrder[i])) continue;
                res.Add(HudResChip(hudResOrder[i]));
                shown++;
            }
            float pf = G.PowerFactor();
            var power = V.Button(null, () => OpenStores("power"),
                V.Row("row",
                    Kit.Icon("SPARK", 24, pf < 0.999f ? Theme.Bad : Theme.Hazard).St(new Style().Margin(0, 0, 4, 0)),
                    V.Text(Math.Round(G.PowerSupply() - G.PowerDemand()).ToString("+0;-0;0"), "t-num").St(new Style().Color(pf < 0.999f ? Theme.Bad : Theme.Text))).St(new Style().J(Justify.Center)),
                V.Text(pf < 0.999f ? "BROWN-OUT" : "POWER", "t-cap t-center").St(new Style().Color(pf < 0.999f ? Theme.Bad : Theme.Faint).Font(FontId.Bold, Theme.Fs(11)))).Id("res.power");
            power.St(new Style().W(80).H(Theme.Touch - 4).J(Justify.Center).Radius(12).Margin(2, 0, 2, 0)
                .Bg(Theme.Bg0.A(0.55f)).Bevel(Theme.Lo, Theme.LineSoft.A(0.6f), Col.Lerp(Theme.LineSoft, Theme.Hi, 0.35f)));
            res.Add(power);

            var bar = V.Row("hud", Kit.ConsoleBack(Theme.HudH + SafeTop), dayBlock,
                V.Box(null).St(new Style().W(3).H(44).Bg(Theme.Lo).BorderRight(1, Theme.Hi.A(0.4f)).Margin(4, 0, 6, 0)), res, right);
            bar.St(new Style().Pad(8 + SafeLeft, 4 + SafeTop, 8 + SafeRight, 4).H(Theme.HudH + SafeTop));
            return V.Box(null, bar, Kit.HazardEdge()).Key("hud");
        }

        // ------------------------------------------------------------------ navigation rail

        int NavBadge(string screen)
        {
            var S = G.S;
            switch (screen)
            {
                case "people": return S.applicants.Count;
                case "specimens": return G.LooseAliens().Count;
                case "genetics": { int n = 0; for (int i = 0; i < S.jobs.Count; i++) if (S.jobs[i].done && S.jobs[i].kind == "mutate") n++; return n; }
                case "breeding": { int n = 0; for (int i = 0; i < S.jobs.Count; i++) if (S.jobs[i].done && S.jobs[i].kind == "breed") n++; return n; }
                case "expeditions": { int n = 0; for (int i = 0; i < S.expeditions.Count; i++) if (S.expeditions[i].state == "back") n++; return n; }
                case "incidents": return G.PendingIncidentCount();
                case "daily": return G.TutorialDone ? G.ObjectivesReady() + (G.CalendarAvailable() ? 1 : 0) : 0;
                default: return 0;
            }
        }

        static readonly string[] railLabels = { "Base", "Staff", "Specimens", "Genetics", "Missions", "Research", "Workshop" };

        VNode NavRail()
        {
            var rail = V.Box("rail").Key("rail");
            rail.St(new Style().W(Theme.RailW + SafeLeft).Pad(6 + SafeLeft, 4, 6, 4 + SafeBottom).J(Justify.Between));
            rail.Add(Kit.RailBack(Theme.RailW + SafeLeft, CanvasHeight - Theme.HudH - SafeTop - Kit.EdgeH));
            for (int i = 0; i < railScreens.Length; i++) rail.Add(RailButton(railScreens[i], railLabels[i]));
            var more = V.Button("rail-btn", OpenMoreMenu, Kit.Icon("menu", 30, Theme.Dim), V.Text("More", "t-center")).Id("nav.more");
            int moreBadge = 0;
            for (int i = 0; i < moreScreens.Length; i++) moreBadge += NavBadge(moreScreens[i]);
            if (moreBadge > 0) more.Add(Kit.Badge(moreBadge.ToString()).St(new Style().Abs(null, 2, 4, null)));
            rail.Add(more);
            return rail;
        }

        VNode RailButton(string screen, string label)
        {
            var def = ScreenDefOf(screen);
            bool on = CurrentScreen == screen;
            string locked = ScreenLocked(screen);
            Col c = on ? Theme.Hazard : locked != null ? Theme.Faint : Theme.Text;
            var b = V.Button("rail-btn" + (on ? " rail-on" : ""), null,
                Kit.Icon(def != null ? def.icon : "info", 30, c),
                V.Text(label, "t-center").St(new Style().Color(c))).Id("nav." + screen);
            // the lit indicator lamp beside the department you are in
            if (on) b.Add(V.Box(null).St(new Style().Abs(-8, 16, null, 16).W(4).Radius(2).Bg(Theme.Hazard)));
            if (locked != null) b.Add(Kit.Icon("lock", 18, Theme.Hazard).St(new Style().Abs(null, 4, 6, null)));
            else
            {
                int badge = NavBadge(screen);
                if (badge > 0) b.Add(Kit.Badge(badge.ToString()).St(new Style().Abs(null, 2, 4, null)));
            }
            string s = screen;
            Kit.Wire(b, () => { if (on) Home(); else Go(s); }, locked);
            b.sfx = "ui_tab";
            return b;
        }

        static readonly string[] moreScreens = { "breeding", "robots", "incidents", "daily", "trade", "dave", "codex", "records", "shop", "settings" };

        void OpenMoreMenu()
        {
            OpenDialog("more", () =>
            {
                if (G == null) return null;
                var grid = V.Row(null).St(new Style().Wrap());
                for (int i = 0; i < moreScreens.Length; i++)
                {
                    string s = moreScreens[i];
                    var def = ScreenDefOf(s);
                    if (def == null) continue;
                    string locked = ScreenLocked(s);
                    var tile = V.Button("card", null,
                        Kit.Icon(def.icon, 40, locked != null ? Theme.Faint : Theme.Hazard).St(new Style().Self(Align.Center)),
                        V.Text(def.title, "t-bold t-center t-wrap").St(new Style().Margin(0, 6, 0, 0)),
                        locked != null ? V.Text(locked, "t-sm c-dim t-center t-wrap") : null).Id("more." + s);
                    tile.St(new Style().W(196).Min(null, 118).Margin(0, 0, 10, 10).J(Justify.Center));
                    int badge = locked == null ? NavBadge(s) : 0;
                    if (badge > 0) tile.Add(Kit.Badge(badge.ToString()).St(new Style().Abs(null, 6, 6, null)));
                    if (locked != null) tile.Add(Kit.Icon("lock", 20, Theme.Hazard).St(new Style().Abs(null, 8, 8, null)));
                    Kit.Wire(tile, () => { CloseModal("more"); Go(s); }, locked);
                    grid.Add(tile);
                }
                var d = Kit.Dialog("Departments", grid, Kit.Ghost("btn.more.close", "Close", () => CloseModal("more")));
                d.St(new Style().W(Math.Min(1090, CanvasWidth - 80)).Max(1090, 680));
                return d;
            });
        }

        // ------------------------------------------------------------------ popovers

        string storesFocus = "";

        void OpenStores(string focus)
        {
            storesFocus = focus ?? "";
            OpenPopover("stores", StoresPopover, "tl");
        }

        VNode StoresPopover()
        {
            if (G == null) return null;
            Live();
            var S = G.S;
            var rows = V.Box(null);
            for (int i = 0; i < RoomData.Resources.Count; i++)
            {
                var def = RoomData.Resources[i];
                if (!ResVisible(def.id)) continue;
                double amount = G.Res(def.id), cap = G.Cap(def.id), rate = G.NetRate(def.id), upkeep = G.Upkeep(def.id);
                bool focus = storesFocus == def.id;
                string rateIcon = rate > 0.005 ? "up" : rate < -0.005 ? "down" : "minus";
                Col rateCol = rate > 0.005 ? Theme.Good : rate < -0.005 ? Theme.Bad : Theme.Faint;
                var row = V.Row("row",
                    Kit.ResIcon(def.id, 28).St(new Style().Margin(0, 0, 10, 0)),
                    V.Box(null,
                        V.Text(def.name, "t-bold t-cut"),
                        focus ? V.Text(def.desc, "t-sm c-dim t-wrap") : null,
                        upkeep > 0.005 ? V.Text("Upkeep " + Fmt.Rate(-upkeep), "t-sm c-faint") : null).St(new Style().Grow(1).Shrink(1).Basis(0)),
                    V.Box(null,
                        V.Text(Fmt.Num(amount) + " / " + Fmt.Num(cap), "t-num t-right"),
                        Kit.Bar(cap <= 0 ? 0 : (float)(amount / cap), amount >= cap - 0.5 ? Theme.Hazard : Theme.ResColour(def.id), null, 8)).St(new Style().W(150).Margin(8, 0, 12, 0)),
                    Kit.Icon(rateIcon, 18, rateCol).St(new Style().Margin(0, 0, 4, 0)),
                    V.Text(Fmt.Rate(rate), "t-num").St(new Style().Color(rateCol).W(84))).Key(def.id);
                row.St(new Style().Pad(8, 6).Radius(8).Bg(focus ? Theme.Bg3 : Theme.Bg2).Margin(0, 1));
                rows.Add(row);
            }
            float pf = G.PowerFactor();
            var power = V.Row("row",
                Kit.Icon("SPARK", 28, pf < 0.999f ? Theme.Bad : Theme.Hazard).St(new Style().Margin(0, 0, 10, 0)),
                V.Box(null,
                    V.Text("Power", "t-bold"),
                    V.Text(pf < 0.999f ? "Brown-out: powered rooms run at " + Fmt.Pct(pf) + ". Build or staff a reactor." : "Supply covers demand. The hum is the good hum.", "t-sm c-dim t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0)),
                V.Text(Math.Round(G.PowerSupply()) + " / " + Math.Round(G.PowerDemand()) + " used", "t-num").St(new Style().Color(pf < 0.999f ? Theme.Bad : Theme.Text).Margin(8, 0, 0, 0)));
            power.St(new Style().Pad(8, 6).Radius(8).Bg(storesFocus == "power" ? Theme.Bg3 : Theme.Bg2).Margin(0, 1));
            var people = V.Row("row",
                Kit.Tag("Staff " + S.humans.Count + "/" + G.PopCap(), Theme.Text, "people").St(new Style().Margin(0, 0, 8, 0)),
                Kit.Tag("Specimens " + S.aliens.Count + "/" + G.AlienCap(), Theme.Good, "aliens").St(new Style().Margin(0, 0, 8, 0)),
                S.robots.Count > 0 ? Kit.Tag("Robots " + S.robots.Count + "/" + G.RobotCap(), Theme.Cyan, "robots").St(new Style().Margin(0, 0, 8, 0)) : null,
                Kit.Tag("Morale " + Math.Round(G.FacilityMorale()), G.FacilityMorale() < 40 ? Theme.Bad : Theme.Hazard, "heart")).St(new Style().Margin(0, 10, 0, 0).Wrap());
            var pop = V.Box("popover",
                V.Row("row", Kit.Cut("Stores & Supplies", "t-h3"), V.Text("per minute", "t-cap")),
                Kit.Gap(6),
                (storesFocus == "power" ? V.Scroll(null, power, rows) : V.Scroll(null, rows, power)).Key("stores.scroll").St(new Style().Max(null, 470)),
                people).Id("pop.stores");
            pop.St(new Style().W(Math.Min(620, CanvasWidth - 40)));
            return pop;
        }

        void OpenExtinction() { OpenPopover("extinction", ExtinctionPopover, "tr"); }

        VNode ExtinctionPopover()
        {
            if (G == null) return null;
            var ext = G.NextExtinction();
            bool due = G.ExtinctionDue();
            int days = G.DaysToExtinction();
            var page = V.Box(null,
                V.Row(null,
                    V.Box(null,
                        V.Text("THREAT ASSESSMENT · DAY " + G.NextExtinctionDay(), "t-type-sm c-inkdim"),
                        V.Text(ext.name, "t-h2 c-ink t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0)),
                    Kit.Stamp(due ? "Due" : days + (days == 1 ? " day" : " days"), due ? "bad" : "ink", 5)).St(new Style().Al(Align.Start)),
                Kit.PaperRule(),
                V.Text(ext.intro, "t-type c-ink t-wrap"));
            var intel = G.ExtinctionIntel();
            for (int i = 0; i < intel.Count; i++) page.Add(V.Text("- " + intel[i], "t-type-sm c-ink t-wrap").Key("i" + i).St(new Style().Margin(0, 4, 0, 0)));
            if (G.ExtinctionOverdue()) page.Add(V.Text("OVERDUE: the facility is under siege. All production is down 10% until this is dealt with.", "t-type c-bad-ink t-wrap").St(new Style().Margin(0, 8, 0, 0)));
            var pop = V.Box(null,
                Kit.Paper("Extinction Event", page),
                V.Row(null,
                    Kit.Ghost("btn.ext.close", "Close", () => CloseModal("extinction")),
                    Kit.Gap(10),
                    due ? null : Kit.Secondary("btn.ext.brief", "Full Briefing", () => { CloseModal("extinction"); Go("battle", "extinction"); }, "report"),
                    due ? null : Kit.Gap(10),
                    due ? Kit.Danger("btn.ext.defend", "Man The Defences", () => { CloseModal("extinction"); Go("battle", "extinction"); }, "shield")
                        : Kit.Secondary("btn.ext.prepare", "Review Squad", () => { CloseModal("extinction"); Go("people"); }, "people")).St(new Style().J(Justify.End).Margin(0, 10, 0, 0))).Id("pop.extinction");
            pop.St(new Style().W(Math.Min(580, CanvasWidth - 40)).Bg(Theme.Bg1.A(0.97f)).Border(2, Theme.Line).Radius(14).Pad(12, 4, 12, 12));
            return pop;
        }
    }
}
