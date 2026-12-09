using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// The trade desk: the three powers of the wasteland, what each thinks of the facility, and today's offers.
    /// Prices, blockers and the exchange itself are Game.Meta's (TradePrice / TradeBlocker / DoTrade); this screen
    /// only lays them out and supplies the small talk.
    /// </summary>
    public sealed partial class UiApp
    {
        static readonly string[] haggleAi =
        {
            "OPTIMA has calculated the highest price you will pay. This is that price.",
            "Your counter-offer was received, analysed and deleted.",
            "A satisfaction survey will follow. Completion is mandatory.",
            "This offer is optimal. Your feelings about it have been logged as noise.",
        };
        static readonly string[] haggleAliens =
        {
            "The Supreme Glorb shouted this number personally. It is final until he forgets it.",
            "Haggling is a sacred Vrell tradition. They have not yet worked out how it goes.",
            "The Orb Merchants accept payment in anything edible. They are not fussy about 'edible'.",
            "Price includes invasion tax. The invasion is running late; the tax is not.",
        };
        static readonly string[] haggleHumans =
        {
            "'Cash only,' says the Wandering Mart, of a currency that no longer exists.",
            "Mudford Parish Council has approved this exchange, six votes to five, with one abstention in a hedge.",
            "The seller insists it fell off the back of a lorry. So did the lorry.",
            "No refunds, no receipts, no eye contact.",
        };

        static string HaggleLine(TradeOffer t, int index)
        {
            string[] set = t.faction == "ai" ? haggleAi : t.faction == "aliens" ? haggleAliens : haggleHumans;
            uint h = Rng.Hash(t.faction + ":" + t.get + ":" + t.give) + (uint)(t.giveAmt * 7 + t.getAmt + index);
            return set[(int)(h % (uint)set.Length)];
        }

        static string GoodsName(string id)
        {
            return RoomData.Res(id) != null ? RoomData.ResName(id) : Game.StockName(id);
        }

        static Col RepColour(int rep) { return rep <= -60 ? Theme.Bad : rep <= -20 ? Theme.Hazard : rep < 20 ? Theme.Dim : rep < 60 ? Theme.Cyan : Theme.Good; }

        VNode TradeScreen()
        {
            var S = G.S;
            var cols = V.Row(null).St(new Style().Grow(1).Shrink(1).Basis(0));
            for (int f = 0; f < WorldData.Factions.Count; f++)
                cols.Add(TradeFaction(WorldData.Factions[f], f == WorldData.Factions.Count - 1));

            string comms = G.RoomWithFunc("comms") == null ? "The Communications Centre is not built, so nobody can hear your offers. Build one and the desk opens." : null;
            var body = V.Box(null,
                comms != null ? Kit.Note(comms, "warn").St(new Style().Margin(0, 0, 0, 10)) : null,
                cols).St(new Style().Grow(1).Shrink(1).Basis(0));
            return Kit.Screen("Trade", "Today's offers from the neighbours. Prices follow reputation.", body,
                V.Row("row", V.Text("New offers in", "t-sm c-dim").St(new Style().Margin(0, 0, 8, 0)), Kit.Timer(Game.SecondsToNextDay(Local()))).St(new Style().Margin(0, 0, 8, 0)));
        }

        /// <summary>A resource icon, or for stock (catalysts, supplies) the glyph and colour the rest of the game uses for it.</summary>
        static VNode GoodsIcon(string id, float size)
        {
            if (RoomData.Res(id) != null) return Kit.ResIcon(id, size);
            var cat = GeneData.Catalyst(id);
            if (cat != null) return Kit.Icon(Kit.CatalystIcon(cat.kind), size, Kit.CatalystColour(cat.kind));
            return Kit.Icon(Kit.SlotIcon(id), size, Theme.Hazard);
        }

        VNode GoodsRow(string fid, string caption, string[] ids)
        {
            var row = V.Row("row").St(new Style().Wrap().Margin(0, 3, 0, 0));
            row.Add(V.Text(caption, "t-cap").St(new Style().W(64)));
            var seen = new HashSet<string>();
            for (int i = 0; ids != null && i < ids.Length; i++)
            {
                string id = ids[i];
                int cut = id.IndexOf(':');
                if (cut > 0) id = id.Substring(0, cut);
                if (!seen.Add(id)) continue;
                string name = GoodsName(id);
                row.Add(V.Button(null, () => Toast(name, "info"), GoodsIcon(id, 24)).Id("trade.goods." + fid + "." + caption.ToLowerInvariant() + "." + id)
                    .St(new Style().Size(38, 38).Radius(8).Center().Bg(Theme.Bg0).Border(2, Theme.LineSoft).Margin(0, 2, 5, 2)));
            }
            return row;
        }

        VNode TradeFaction(FactionDef fd, bool last)
        {
            var S = G.S;
            int rep = G.Rep(fd.id);
            Col fc = Theme.Hex(fd.colour, Theme.Dim);
            Col rc = RepColour(rep);

            var head = V.Row(null,
                Kit.FactionEmblem(fd.id, 64).St(new Style().Margin(0, 0, 12, 0)),
                V.Box(null,
                    V.Text(fd.name, "t-h3 t-wrap").St(new Style().Color(fc)),
                    V.Text("Speaks for them: " + fd.leader, "t-sm c-dim t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0)),
                Kit.InfoDot("btn.trade.info." + fd.id, fd.name, fd.desc + "\n\nKnown associates: " + string.Join(", ", fd.subs) + ".")).St(new Style().Al(Align.Center));

            double factor = G.TradePriceFactor(fd.id);
            int pct = (int)Math.Round(Math.Abs(factor - 1.0) * 100);
            string standingNote = G.FactionRefusesTrade(fd.id) ? "They will not trade at all until relations improve."
                : factor > 1 && pct > 0 ? "Today they charge you " + pct + "% over list price. Better standing brings it down, and every trade warms them a little."
                : factor < 1 && pct > 0 ? "Today you pay " + pct + "% under list price. Every completed trade warms them further."
                : "Today you pay list price exactly. Every completed trade warms them a little.";
            var standing = V.Box("panel-inset",
                V.Row("row",
                    V.Text("STANDING", "t-cap"),
                    V.Spacer(),
                    V.Text(Game.RepName(rep), "t-bold t-cut").St(new Style().Color(rc).Shrink(1)),
                    V.Text("  " + (rep > 0 ? "+" : "") + rep, "t-num").St(new Style().Color(rc))),
                Kit.Bar((rep + 100) / 200f, rc, null, 14).St(new Style().Margin(0, 4, 0, 4)),
                V.Text(standingNote, "t-sm c-dim t-wrap")).St(new Style().Margin(0, 10, 0, 6).Pad(12, 8));

            var offers = V.Box(null);
            int n = 0;
            for (int i = 0; i < S.trades.Count; i++)
            {
                if (S.trades[i].faction != fd.id) continue;
                offers.Add(TradeOfferCard(S.trades[i], i, n++));
            }
            if (n == 0)
                offers.Add(V.Box("panel-inset",
                    V.Text("No offers today", "t-bold"),
                    V.Text(fd.id == "ai" ? "OPTIMA is busy optimising something. Screams optional." : fd.id == "aliens" ? "The Concordat's trade ship is double-parked on the moon." : "The Wandering Mart has wandered. Try tomorrow.", "t-sm c-dim t-wrap")).St(new Style().Margin(0, 4)));

            var col = V.Box("panel",
                head,
                Kit.ScrollY("trade." + fd.id,
                    standing,
                    GoodsRow(fd.id, "WANT", fd.wants),
                    GoodsRow(fd.id, "SELL", fd.sells),
                    V.Row("row", Kit.Cut("TODAY'S OFFERS", "t-cap c-hazard")).St(new Style().Margin(0, 10, 0, 4)),
                    offers)).St(new Style().Grow(1).Shrink(1).Basis(0).Pad(14, 12, 14, 8).Margin(0, 0, last ? 0 : 12, 0));
            return col;
        }

        VNode TradeOfferCard(TradeOffer t, int index, int nth)
        {
            int price = G.TradePrice(t);
            string why = t.used ? null : G.TradeBlocker(t);
            bool dearer = price > t.giveAmt, cheaper = price < t.giveAmt;
            bool cant = !t.used && G.Res(t.give) + 1e-6 < price;

            var give = V.Box(null,
                V.Text("YOU GIVE", "t-cap"),
                V.Row("row", GoodsIcon(t.give, 30).St(new Style().Margin(0, 0, 6, 0)),
                    V.Text(Fmt.Num(price), "t-h3").St(new Style().Color(cant ? Theme.Bad : Theme.Text))),
                V.Text(GoodsName(t.give), "t-sm c-dim t-cut")).St(new Style().Grow(1).Shrink(1).Basis(0));
            var get = V.Box(null,
                V.Text("YOU GET", "t-cap"),
                V.Row("row", GoodsIcon(t.get, 30).St(new Style().Margin(0, 0, 6, 0)), V.Text(Fmt.Num(t.getAmt), "t-h3 c-good")),
                V.Text(GoodsName(t.get), "t-sm c-dim t-cut")).St(new Style().Grow(1).Shrink(1).Basis(0));

            string priceNote = cheaper ? "List price " + Fmt.Num(t.giveAmt) + ". You pay less: good standing, good haggling, or both."
                : dearer ? "List price " + Fmt.Num(t.giveAmt) + ". You pay more: your standing with them is low."
                : "List price. No mark-up, no favours.";
            if (cant) priceNote += " You have " + Fmt.Num(G.Res(t.give)) + ".";

            VNode action;
            if (t.used)
                action = V.Row("row", Kit.Stamp("Sold", "good", -4), V.Text("Pleasure doing business. Allegedly.", "t-sm c-dim t-wrap").St(new Style().Grow(1).Shrink(1).Basis(0).Margin(12, 0, 0, 0))).St(new Style().Min(null, Theme.Touch));
            else
                action = Kit.Btn("btn.trade.do." + index, "Shake On It", () => { G.DoTrade(t); }, "primary", "trade", why).Cls("btn-wide");

            var card = V.Box("panel-inset",
                V.Row(null, give, Kit.Icon("right", 26, Theme.Hazard).St(new Style().Margin(6, 0, 6, 0).Self(Align.Center)), get),
                V.Text(priceNote, "t-sm t-wrap").St(new Style().Color(cant ? Theme.Bad : dearer ? Theme.Hazard : Theme.Dim).Margin(0, 6, 0, 0)),
                V.Text("“" + HaggleLine(t, nth) + "”", "t-sm c-dim t-wrap").St(new Style().Margin(0, 4, 0, 8)),
                action).Key("offer" + index).St(new Style().Margin(0, 4).Pad(12, 10).Opacity(t.used ? 0.8f : 1f));
            return card;
        }
    }
}
