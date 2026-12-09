using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// The squad builder shared by the expedition planner and every pre-battle briefing: slots along the top, the
    /// whole roster underneath. Nobody is hidden - a unit that cannot come stays in the list, dimmed, and says why
    /// when tapped. Who is "ready" is the Game's call (UnitReady); this file only keeps the tick-list.
    /// </summary>
    public sealed partial class UiApp
    {
        readonly List<string> sqPick = new List<string>();
        string sqContext = "";
        string sqFilter = "all";

        /// <summary>
        /// Claims the tick-list for a planner ("exp:market", "battle:patrol"...). A different context starts empty (or
        /// with the Game's best squad when prefill is set); anyone who stopped being available is stood down.
        /// </summary>
        void SquadOpen(string context, int max, bool prefill)
        {
            if (G == null) return;
            if (sqContext != context)
            {
                sqContext = context;
                sqPick.Clear();
                sqFilter = "all";
                if (prefill) sqPick.AddRange(G.BestSquad(max));
            }
            for (int i = sqPick.Count - 1; i >= 0; i--) if (!G.UnitReady(sqPick[i])) sqPick.RemoveAt(i);
            while (sqPick.Count > Math.Max(0, max)) sqPick.RemoveAt(sqPick.Count - 1);
        }

        void SquadForget() { sqContext = ""; sqPick.Clear(); }

        /// <summary>Why a unit cannot join a squad right now, in the Game's own terms (null = ready).</summary>
        string SquadUnitOff(string unitRef)
        {
            if (G.UnitReady(unitRef)) return null;
            string tone;
            string status = Kit.UnitStatus(G, unitRef, out tone);
            return G.UnitName(unitRef) + " can't come: " + (tone == "info" ? "not available" : status.ToLowerInvariant()) + ".";
        }

        List<string> SquadRoster()
        {
            var all = new List<string>();
            if (sqFilter == "all" || sqFilter == "staff") for (int i = 0; i < G.S.humans.Count; i++) all.Add(Game.Ref(G.S.humans[i]));
            if (sqFilter == "all" || sqFilter == "specimens") for (int i = 0; i < G.S.aliens.Count; i++) all.Add(Game.Ref(G.S.aliens[i]));
            if (sqFilter == "all" || sqFilter == "robots") for (int i = 0; i < G.S.robots.Count; i++) all.Add(Game.Ref(G.S.robots[i]));
            var power = new Dictionary<string, float>();
            for (int i = 0; i < all.Count; i++) power[all[i]] = G.StatsOf(all[i]).Power;
            all.Sort((x, y) =>
            {
                bool rx = G.UnitReady(x), ry = G.UnitReady(y);
                if (rx != ry) return rx ? -1 : 1;
                int c = power[y].CompareTo(power[x]);
                return c != 0 ? c : string.CompareOrdinal(x, y);
            });
            return all;
        }

        void SquadToggle(string unitRef, int max)
        {
            if (sqPick.Contains(unitRef)) { sqPick.Remove(unitRef); P.Sfx("ui_tick"); return; }
            if (sqPick.Count >= max) { Toast("The squad is full (" + max + "). Stand somebody down first.", "warn"); return; }
            sqPick.Add(unitRef);
            P.Sfx("ui_toggle");
        }

        /// <summary>
        /// The builder itself. warn(ref) = a caution for that unit in this particular mission (unprotected, afraid);
        /// it is advice, not a blocker. Fills the height it is given.
        /// </summary>
        VNode SquadBuilder(int max, Func<string, string> warn, string title = "Squad")
        {
            var slots = V.Row(null).St(new Style().Margin(0, 6, 0, 8));
            // Five across on a small phone leaves each chip about 150 wide: the picture shrinks and the cross goes so the name survives.
            bool tight = (CanvasWidth * 0.64f - 48 - 6 * (max - 1)) / Math.Max(1, max) < 175 * Theme.TextScale;
            for (int i = 0; i < max; i++)
            {
                int idx = i;
                bool filled = i < sqPick.Count;
                VNode slot;
                if (filled)
                {
                    string r = sqPick[i];
                    slot = V.Button(null, () => { sqPick.Remove(r); },
                        V.Box(null, V.Box(null, Kit.Portrait(G, r, tight ? 36 : 44, tight ? 36 : 44)).St(new Style().Fill().J(Justify.End).Al(Align.Center)))
                            .St(new Style().Size(tight ? 40 : 48, tight ? 40 : 48).Radius(8).Bg(Theme.Bg0).Clip().Margin(0, 0, tight ? 6 : 8, 0)),
                        V.Box(null,
                            V.Text(Game.First(G.UnitName(r)), "t-bold t-cut"),
                            V.Text("L" + G.UnitLevel(r) + " · " + (tight ? Kit.RowName(G.StatsOf(r).row).Replace(" row", "") : Kit.RowName(G.StatsOf(r).row)), "t-cut c-dim").St(new Style().Font(FontId.Body, Theme.Fs(13.5f))))
                            .St(new Style().Grow(1).Shrink(1).Basis(0)),
                        tight ? null : Kit.Icon("close", 18, Theme.Dim)).Id("squad.slot." + idx);
                    slot.St(new Style().Row().Al(Align.Center).Bg(Theme.Bg3).Border(2, Theme.Hazard).Radius(10).Pad(6, 4, tight ? 4 : 8, 4));
                    slot.sfx = "ui_tick";
                }
                else
                {
                    slot = V.Button(null, () => Toast("Pick somebody from the roster underneath.", "info"),
                        Kit.Icon("plus", 22, Theme.Faint).St(new Style().Margin(0, 0, 6, 0)),
                        V.Text("Empty", "t-sm c-faint t-cut").St(new Style().Shrink(1))).Id("squad.slot." + idx);
                    slot.St(new Style().Row().Center().Bg(Theme.Bg0).Border(2, Theme.LineSoft).Radius(10).Pad(6, 4));
                    slot.sfx = "";
                }
                slot.St(new Style().Grow(1).Shrink(1).Basis(0).Min(null, Theme.Touch).Margin(i == 0 ? 0 : 6, 0, 0, 0));
                slots.Add(slot);
            }

            var roster = SquadRoster();
            var grid = V.Row(null).St(new Style().Wrap());
            for (int i = 0; i < roster.Count; i++)
            {
                string r = roster[i];
                grid.Add(SquadTile(r, max, warn != null ? warn(r) : null));
            }
            VNode list;
            if (roster.Count == 0)
                list = Kit.Empty(sqFilter == "robots" ? "robots" : sqFilter == "specimens" ? "aliens" : "people", "Nobody In This Drawer",
                    sqFilter == "robots" ? "No robots have been built. The toaster has volunteered, and has been declined."
                    : sqFilter == "specimens" ? "No specimens on file. The cells are empty and suspiciously clean."
                    : "There is nobody here at all. This will make the mission short.");
            else list = grid;

            float total = G.SquadPower(sqPick);
            var head = V.Row("row",
                V.Text(title.ToUpperInvariant(), "t-cap c-hazard"),
                V.Text(sqPick.Count + " / " + max, "t-bold").St(new Style().Margin(10, 0, 0, 0)),
                V.Text("PWR " + Fmt.Num(total), "t-sm c-dim").St(new Style().Margin(12, 0, 0, 0)),
                V.Spacer(),
                Kit.Secondary("btn.squad.best", "Best Available", () =>
                {
                    sqPick.Clear();
                    sqPick.AddRange(G.BestSquad(max));
                    if (sqPick.Count == 0) Toast("Nobody is available. Everyone is busy, injured or hiding.", "warn");
                }, "star").St(new Style().Pad(14, 4).Font(FontId.Bold, Theme.Fs(17))),
                Kit.Ghost("btn.squad.clear", "Clear", () => sqPick.Clear(), null, sqPick.Count == 0 ? "The squad is already empty." : null)
                    .St(new Style().Pad(14, 4).Margin(8, 0, 0, 0).Font(FontId.Bold, Theme.Fs(17))));

            var tabs = Kit.Tabs("tab.squad", new[] { "all", "staff", "specimens", "robots" },
                new[] { "Everyone", "Staff " + G.S.humans.Count, "Specimens " + G.S.aliens.Count, "Robots " + G.S.robots.Count },
                sqFilter, v => { sqFilter = v; });
            for (int i = 0; tabs.kids != null && i < tabs.kids.Count; i++) tabs.kids[i].St(new Style().Font(FontId.Bold, Theme.Fs(16)).Pad(8, 4));

            return V.Box(null,
                head,
                slots,
                tabs,
                V.Scroll(null, list).Key("squad.grid." + sqFilter).St(new Style().Grow(1).Shrink(1).Basis(0).Margin(0, 8, 0, 0)))
                .St(new Style().Grow(1).Shrink(1).Basis(0));
        }

        VNode SquadTile(string r, int max, string caution)
        {
            bool on = sqPick.Contains(r);
            string off = on ? null : SquadUnitOff(r);
            var st = G.StatsOf(r);
            string tone;
            string status = Kit.UnitStatus(G, r, out tone);
            float hp = Kit.UnitHp(G, r);

            var pic = V.Box(null,
                V.Box(null, Kit.Portrait(G, r, 60, 64)).St(new Style().Fill().J(Justify.End).Al(Align.Center)),
                V.Text("L" + G.UnitLevel(r), "badge badge-hazard").St(new Style().Abs(2, 2, null, null).Min(24, 20).Font(FontId.Bold, Theme.Fs(12.5f))))
                .St(new Style().Size(66, 70).Bg(Theme.Bg0).Radius(8).Clip().Margin(0, 0, 10, 0));

            VNode third;
            if (off != null)
                third = V.Row("row",
                    Kit.Icon(Theme.ToneIcon(tone == "info" ? "warn" : tone), 14, Theme.Tone(tone == "info" ? "warn" : tone)).St(new Style().Margin(0, 0, 4, 0)),
                    V.Text(status, "t-cut").St(new Style().Font(FontId.Bold, Theme.Fs(13.5f)).Color(Theme.Tone(tone == "info" ? "warn" : tone)).Shrink(1)));
            else if (!string.IsNullOrEmpty(caution))
                third = V.Row("row",
                    Kit.Icon("warn", 14, Theme.Hazard).St(new Style().Margin(0, 0, 4, 0)),
                    V.Text(caution, "t-cut").St(new Style().Font(FontId.Bold, Theme.Fs(13.5f)).Color(Theme.Hazard).Shrink(1)));
            else
                third = V.Text(hp < 60 ? "Walking wounded" : "Fit for duty", "t-cut c-faint").St(new Style().Font(FontId.Body, Theme.Fs(13.5f)));

            var text = V.Box(null,
                V.Row("row",
                    Kit.Cut(G.UnitName(r), "t-bold"),
                    on ? V.Text((sqPick.IndexOf(r) + 1).ToString(), "badge badge-hazard").St(new Style().Margin(4, 0, 0, 0)) : null),
                V.Row("row",
                    Kit.Icon(st.element, 15, Kit.ElementColour(st.element)).St(new Style().Margin(0, 0, 5, 0)),
                    V.Text("PWR " + Fmt.Num(st.Power) + " · " + (st.row == 0 ? "Front" : "Back"), "t-cut c-dim").St(new Style().Font(FontId.Body, Theme.Fs(14)).Shrink(1))),
                Kit.Bar(hp / 100f, hp < 35 ? Theme.Bad : hp < 60 ? Theme.Hazard : Theme.Good, null, 8).St(new Style().Margin(0, 3, 0, 3)),
                third).St(new Style().Grow(1).Shrink(1).Basis(0));

            var tile = V.Button("card" + (on ? " card-on" : ""), null, pic, text).Id("pick." + r);
            tile.St(new Style().Row().Al(Align.Center).Grow(1).Shrink(1).Basis(232).Min(220, 88).Max(360, null).Pad(on ? 7 : 8).Margin(0, 0, 8, 8));
            tile.sfx = "";
            Kit.Wire(tile, () => SquadToggle(r, max), off);
            return tile;
        }
    }
}
