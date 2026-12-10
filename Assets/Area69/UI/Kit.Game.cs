using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>Kit widgets that show game things: resources, costs, timers, units, and the overlay shells.</summary>
    public static partial class Kit
    {
        // ------------------------------------------------------------------ resources & costs

        /// <summary>Icon + amount. Works for resources and for stock items (catalysts, supplies).</summary>
        public static VNode ResChip(string resId, double amount, Col? colour = null, string prefix = null)
        {
            return V.Row("chip",
                ResIcon(resId, 22).St(S().Margin(0, 0, 6, 0)),
                V.Text((prefix ?? "") + Fmt.Num(amount), "t-num").St(colour.HasValue ? S().Color(colour.Value) : S()));
        }

        /// <summary>A reward or loot line: chips that wrap.</summary>
        public static VNode ResRow(Dictionary<string, double> amounts, string prefix = null)
        {
            var row = V.Row(null).St(S().Wrap().Al(Align.Center));
            if (amounts != null)
                foreach (var kv in amounts)
                    if (Math.Abs(kv.Value) >= 0.5) row.Add(ResChip(kv.Key, kv.Value, null, prefix).Key(kv.Key).St(S().Margin(0, 2, 6, 2)));
            return row;
        }

        /// <summary>
        /// What something costs against what is in the stores. Unaffordable entries are marked with a cross and
        /// "have/need" (never by colour alone); an optional blocker line from the Game explains the rest.
        /// </summary>
        public static VNode CostRow(Game g, Dictionary<string, double> cost, string blocker = null, double seconds = -1)
        {
            var row = V.Row(null).St(S().Wrap().Al(Align.Center));
            bool any = false;
            if (cost != null)
                foreach (var kv in cost)
                {
                    if (kv.Value <= 0) continue;
                    any = true;
                    double have = g != null ? g.Res(kv.Key) : kv.Value;
                    bool ok = have + 1e-6 >= kv.Value;
                    var chip = V.Row("chip").Key(kv.Key).St(S().Margin(0, 2, 6, 2).Border(2, ok ? Theme.LineSoft : Theme.Bad));
                    chip.Add(ResIcon(kv.Key, 22).St(S().Margin(0, 0, 6, 0)));
                    if (ok) chip.Add(V.Text(Fmt.Num(kv.Value), "t-num"));
                    else
                    {
                        chip.Add(V.Text(Fmt.Num(have) + "/" + Fmt.Num(kv.Value), "t-num c-bad"));
                        chip.Add(Icon("cross", 16, Theme.Bad).St(S().Margin(4, 0, 0, 0)));
                    }
                    row.Add(chip);
                }
            if (!any) row.Add(V.Text("Free", "t-bold c-good").St(S().Margin(0, 2, 8, 2)));
            if (seconds >= 0)
                row.Add(V.Row("chip", Icon("clock", 20, Theme.Dim).St(S().Margin(0, 0, 6, 0)), V.Text(Fmt.Time(seconds), "t-num")).Key("time").St(S().Margin(0, 2, 6, 2)));
            if (string.IsNullOrEmpty(blocker)) return row;
            return V.Box(null, row, Blocker(blocker));
        }

        /// <summary>The reason something cannot be done, as the Game phrased it.</summary>
        public static VNode Blocker(string reason)
        {
            return V.Row(null,
                Icon("lock", 20, Theme.Hazard).St(S().Margin(0, 2, 8, 0)),
                V.Text(reason, "t-sm c-hazard t-wrap").St(S().Grow(1).Shrink(1).Basis(0))).St(S().Margin(0, 4, 0, 0));
        }

        // ------------------------------------------------------------------ timers

        /// <summary>A countdown label. Marks the screen as live so it refreshes twice a second.</summary>
        public static VNode Timer(double secondsLeft, string cls = "t-num")
        {
            if (App != null) App.Live();
            return V.Row("row", Icon("clock", 20, Theme.Dim).St(S().Margin(0, 0, 6, 0)), V.Text(Fmt.Time(secondsLeft), cls));
        }

        /// <summary>Progress bar for a running job with the time left written on it.</summary>
        public static VNode JobBar(Game g, Job j, Col? colour = null, float height = 22)
        {
            if (App != null) App.Live();
            if (j == null) return Bar(0, colour, null, height);
            return Bar(g.Progress(j), colour ?? Theme.Hazard, j.done ? "READY" : Fmt.Time(g.Remaining(j)), height);
        }

        // ------------------------------------------------------------------ units

        public static string GenomeKey(Genome g)
        {
            if (g == null) return "-";
            var sb = new System.Text.StringBuilder();
            sb.Append(g.hue).Append('.').Append(g.hue2).Append('.').Append(g.pattern).Append('.').Append(g.lookSeed).Append('.').Append((int)(g.size * 100));
            for (int i = 0; i < GeneData.Slots.Length; i++) sb.Append('.').Append(Game.Expressed(g, GeneData.Slots[i]));
            return sb.ToString();
        }

        /// <summary>Picture of any unit ("h3" / "a2" / "r1"). bust = head and shoulders (humans only).</summary>
        public static VNode Portrait(Game g, string unitRef, float w, float h, bool bust = true, bool animated = false)
        {
            VNode art;
            var hu = g.HumanRef(unitRef); var al = g.AlienRef(unitRef); var ro = g.RobotRef(unitRef);
            if (hu != null)
            {
                var look = hu.look; string cls = hu.cls;
                string mood = hu.injuredUntil > g.Now ? "hurt" : hu.morale < 30 ? "angry" : hu.morale > 80 ? "happy" : "idle";
                art = V.Art((p, ww, hh, t) => UiArt.Human(p, ww, hh, look, cls, t, bust, mood),
                    "hu:" + hu.id + ":" + cls + ":" + mood + ":" + (bust ? "b" : "f") + ":" + look.skin + "." + look.hair + "." + look.hairCol + "." + look.face + "." + look.eyes + "." + look.mouth + "." + look.extra + "." + look.outfit + "." + look.body, w, h);
            }
            else if (al != null)
            {
                var genome = al.genome; string sp = al.species;
                string mood = al.injuredUntil > g.Now ? "hurt" : al.looseUntil > g.Now ? "loose" : al.mood < 30 ? "angry" : al.mood > 80 ? "happy" : "idle";
                art = V.Art((p, ww, hh, t) => CreatureArt.Draw(p, ww, hh, genome, sp, t, mood), "al:" + al.id + ":" + sp + ":" + mood + ":" + GenomeKey(genome), w, h);
            }
            else if (ro != null)
            {
                string model = ro.model; uint seed = (uint)ro.id * 2654435761u; bool glitch = ro.glitch > 60;
                art = V.Art((p, ww, hh, t) => RobotArt.Draw(p, ww, hh, model, seed, t, glitch), "ro:" + ro.id + ":" + model + ":" + glitch, w, h);
            }
            else art = Icon("people", Math.Min(w, h), Theme.Faint).St(S().Size(w, h));
            art.animated = animated && !Theme.ReducedMotion;
            return art;
        }

        /// <summary>What a unit is doing, in two or three words, and whether that makes it unavailable.</summary>
        public static string UnitStatus(Game g, string unitRef, out string tone)
        {
            tone = "info";
            long inj = g.UnitInjuredUntil(unitRef);
            if (inj > g.Now) { tone = "bad"; return "Injured " + Fmt.Time((inj - g.Now) / 1000.0); }
            string busy = g.UnitBusy(unitRef);
            if (busy.StartsWith("exp")) { tone = "warn"; return "On expedition"; }
            if (busy.StartsWith("job"))
            {
                tone = "warn";
                var j = g.JobOfUnit(unitRef);
                switch (j != null ? j.kind : "")
                {
                    case "train": return "Training";
                    case "mutate": return "Mutating";
                    case "breed": return "Breeding";
                    case "clone": return "Being cloned";
                    case "heal": return "In surgery";
                    default: return "Busy";
                }
            }
            if (busy != "") { tone = "warn"; return "Busy"; }
            var al = g.AlienRef(unitRef);
            if (al != null && al.looseUntil > g.Now) { tone = "bad"; return "LOOSE"; }
            var hu = g.HumanRef(unitRef);
            if (hu != null)
            {
                if (hu.room < 0) return "Idle";
                return Game.RoomTitle(g.RoomById(hu.room));
            }
            if (al != null && al.work >= 0) return "Helping: " + Game.RoomTitle(g.RoomById(al.work));
            var ro = g.RobotRef(unitRef);
            if (ro != null && ro.room >= 0) return Game.RoomTitle(g.RoomById(ro.room));
            return "Idle";
        }

        public static float UnitHp(Game g, string unitRef)
        {
            var hu = g.HumanRef(unitRef); if (hu != null) return hu.hp;
            var al = g.AlienRef(unitRef); if (al != null) return al.hp;
            var ro = g.RobotRef(unitRef); if (ro != null) return ro.hp;
            return 0;
        }

        public static string UnitKindIcon(string unitRef)
        {
            return unitRef.StartsWith("a") ? "aliens" : unitRef.StartsWith("r") ? "robots" : "people";
        }

        /// <summary>
        /// Portrait tile for grids and pickers: picture, level, name, health bar and current state.
        /// footer (optional) replaces the status line, e.g. the attribute a picker cares about.
        /// </summary>
        public static VNode UnitTile(Game g, string unitRef, string id, Action onClick, bool selected = false, string footer = null, string off = null, float width = 148)
        {
            string tone;
            string status = UnitStatus(g, unitRef, out tone);
            float hp = UnitHp(g, unitRef);
            var pic = V.Box(null,
                    Portrait(g, unitRef, width - 20, 92).St(S().Self(Align.Center)),
                    V.Row("badge badge-hazard", V.Text("L" + g.UnitLevel(unitRef))).St(S().Abs(0, 0, null, null)),
                    Icon(UnitKindIcon(unitRef), 20, Theme.Dim).St(S().Abs(null, 2, 2, null)))
                .St(S().H(92).Bg(Theme.Bg0).Radius(8).Clip());
            var tile = V.Button("card" + (selected ? " card-on" : ""), null,
                pic,
                V.Text(g.UnitName(unitRef), "t-bold t-cut t-center").St(S().Margin(0, 6, 0, 2)),
                Bar(hp / 100f, hp < 35 ? Theme.Bad : Theme.Good, null, 10),
                V.Row(null,
                    tone == "info" ? null : Icon(Theme.ToneIcon(tone), 14, Theme.Tone(tone)).St(S().Margin(0, 2, 4, 0)),
                    V.Text(footer ?? status, "t-sm t-cut").St(S().Color(footer != null ? Theme.Text : Theme.Tone(tone)).Shrink(1))).St(S().J(Justify.Center).Margin(0, 4, 0, 0).Min(null, 22)))
                .Id(id);
            tile.St(S().W(width).Pad(selected ? 9 : 10).Margin(0, 0, 8, 8));
            Wire(tile, onClick, off);
            return tile;
        }

        // ------------------------------------------------------------------ supporter lanyard

        public static readonly Col SupporterGold = Col.Hex(0xe8c36a);

        /// <summary>
        /// The Supporter lanyard (entitlement "badge:supporter"): a small gold card with a star. compact = just the
        /// card (next to the facility name in the HUD); otherwise the card and the word, for headers and paper.
        /// </summary>
        public static VNode SupporterBadge(bool compact = false, bool onPaper = false)
        {
            var card = V.Box(null, Icon("star", compact ? 12 : 14, Col.Hex(0x1d1702)))
                .St(S().Size(compact ? 18 : 22, compact ? 18 : 22).Center().Radius(4).Bg(SupporterGold).Border(2, Col.Hex(0x8a6d1c)));
            if (compact) return card.Id("badge.supporter");
            return V.Row(null,
                card.St(S().Margin(0, 0, 6, 0)),
                V.Text("SUPPORTER", null).St(S().Font(FontId.Bold, Theme.Fs(14)).Spacing(1.2f).Color(onPaper ? Col.Hex(0x6d5512) : SupporterGold)))
                .Id("badge.supporter").St(S().Al(Align.Center).Self(Align.Start).Pad(6, 2, 8, 2).Radius(6).Border(2, onPaper ? Col.Hex(0x8a6d1c) : SupporterGold));
        }

        // ------------------------------------------------------------------ screen furniture

        /// <summary>Top bar for every screen that is not the facility: back, title, optional right-hand nodes.</summary>
        public static VNode Header(string title, string subtitle, params VNode[] right)
        {
            var app = App;
            var titles = V.Box(null, V.Text(title, "t-h2 t-cut"));
            if (!string.IsNullOrEmpty(subtitle)) titles.Add(V.Text(subtitle, "t-sm c-dim t-cut"));
            titles.St(S().Grow(1).Shrink(1).Basis(0).Margin(12, 0, 12, 0).J(Justify.Center));
            var bar = V.Row("header",
                IconBtn("btn.back", "back", () => { if (app != null) app.OnBack(); }),
                titles);
            bar.Add(right);
            float sl = app != null ? app.SafeLeft : 0, sr = app != null ? app.SafeRight : 0, st = app != null ? app.SafeTop : 0;
            bar.St(S().Pad(8 + sl, 4 + st, 8 + sr, 4).H(Theme.HudH + st));
            return V.Box(null, bar, HazardEdge(app != null ? app.CanvasWidth : 1280));
        }

        /// <summary>Standard screen: header + padded body that fills the rest.</summary>
        public static VNode Screen(string title, string subtitle, VNode body, params VNode[] headerRight)
        {
            var app = App;
            float sl = app != null ? app.SafeLeft : 0, sr = app != null ? app.SafeRight : 0, sb = app != null ? app.SafeBottom : 0, st = app != null ? app.SafeTop : 0;
            float cw = app != null ? app.CanvasWidth : 1280;
            float bodyH = UiApp.CanvasHeight - Theme.HudH - st - EdgeH;
            // the body sits on the painted bunker wall; the wall lives in a padding-free wrapper so it fills edge to edge.
            // It is keyed by screen, so arriving on a screen fades its content in over the (already present) wall and
            // header, while work inside a screen (tabs, details, scrolling) keeps the same node and does not replay it.
            var content = V.Box(null, body).Key("body." + (app != null ? app.CurrentScreen : ""))
                .St(S().Grow(1).Shrink(1).Basis(0).Pad(Theme.Pad + sl, Theme.Pad, Theme.Pad + sr, Theme.Pad + sb));
            if (!Theme.ReducedMotion) content.enter = "fade";
            return V.Box("screen",
                Header(title, subtitle, headerRight),
                V.Box(null, Backdrop(cw, bodyH), content).Key("bodywrap").St(S().Grow(1).Shrink(1).Basis(0).Clip()));
        }

        /// <summary>Right-hand side sheet body (use with UiApp.OpenSheet). The close button pops the modal.</summary>
        public static VNode Sheet(string title, string subtitle, VNode body, VNode footer = null)
        {
            var app = App;
            float sr = app != null ? app.SafeRight : 0, st = app != null ? app.SafeTop : 0, sb = app != null ? app.SafeBottom : 0;
            var titles = V.Box(null, V.Text(title, "t-h2 t-wrap"));
            if (!string.IsNullOrEmpty(subtitle)) titles.Add(V.Text(subtitle, "t-sm c-dim t-wrap"));
            titles.St(S().Grow(1).Shrink(1).Basis(0).Margin(0, 0, 8, 0));
            var head = V.Row(null, titles, IconBtn("btn.close", "close", () => { if (app != null) app.CloseModal(); }))
                .St(S().Pad(20, 12 + st, 12 + sr, 10).Al(Align.Start).Bg(Theme.Bg0));
            var sheet = V.Box("sheet",
                V.Box("sheet-edge"),
                head,
                HazardEdge(Theme.SheetW + sr, 4).St(S().Margin(4, 0, 0, 0)),
                V.Scroll(null, body).Key("sheet." + title).St(S().Grow(1).Shrink(1).Basis(0).Pad(20, 12, 16 + sr, 12)));
            sheet.St(S().W(Theme.SheetW + sr));
            if (footer != null)
            {
                var foot = S().Pad(20, 10, 16 + sr, 12 + sb).Bg(Theme.Bg0).Border(0, Theme.LineSoft);
                foot.borderT = 2;
                sheet.Add(V.Box(null, footer).St(foot));
            }
            if (!Theme.ReducedMotion) sheet.enter = "slideleft";
            return sheet;
        }

        /// <summary>Centred dialog body (use with UiApp.OpenDialog): title, content, a row of buttons.</summary>
        public static VNode Dialog(string title, VNode body, params VNode[] buttons)
        {
            var d = V.Box("dialog");
            if (!string.IsNullOrEmpty(title))
            {
                d.Add(V.Text(title, "t-h2 t-wrap").St(S().Margin(6, 0, 6, 4)));
                d.Add(V.Box("divider").St(S().Margin(0, 2, 0, 12)));
            }
            if (body != null) d.Add(body.St(S().Shrink(1)));
            if (buttons != null && buttons.Length > 0)
            {
                var row = V.Row(null).St(S().J(Justify.End).Margin(0, 18, 0, 0).Wrap());
                for (int i = 0; i < buttons.Length; i++) if (buttons[i] != null) row.Add(buttons[i].St(S().Margin(10, 4, 0, 0)));
                d.Add(row);
            }
            d.Add(Rivets(9, 8));
            if (!Theme.ReducedMotion) d.enter = "pop";
            return d;
        }

        /// <summary>Section heading inside sheets and settings pages: a stencilled label over an engraved groove.</summary>
        public static VNode Section(string title, VNode right = null)
        {
            var r = V.Row("row", Label(title, true)).St(S().Margin(0, 14, 0, 6).Min(null, 24));
            if (right != null) r.Add(right);
            return V.Box(null, r, V.Box("divider").St(S().Margin(0, 0, 0, 8)));
        }
    }
}
