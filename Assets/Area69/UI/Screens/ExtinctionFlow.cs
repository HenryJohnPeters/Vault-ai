using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// The Extinction Event briefing: the dossier DAVE has prepared (what is coming, how much of it he is able to say,
    /// what a defeat costs in this save's mode), the standing defences, and the squad for the wall. It is readable on
    /// any day; the fight itself can only be started once the Game says the event is due. The waves are fought on the
    /// ordinary battle screen and the aftermath is its result page.
    /// </summary>
    public sealed partial class UiApp
    {
        VNode ExtinctionBriefing()
        {
            var ext = G.NextExtinction();
            bool due = G.ExtinctionDue(), overdue = G.ExtinctionOverdue();
            int days = G.DaysToExtinction();
            int level = G.ExtinctionThreatLevel();
            bool forecast = G.ExtinctionForecast();
            var fd = WorldData.Faction(ext.faction);
            string gate = G.ExtinctionGate();
            var everyone = new List<string>();
            for (int w = 0; w < ext.waves.Count; w++) everyone.AddRange(ext.waves[w].enemies);

            var d = V.Box(null);
            d.Add(DossierHead("Threat assessment  ·  day " + G.NextExtinctionDay(), ext.name,
                overdue ? "Overdue" : due ? "Today" : days + (days == 1 ? " day" : " days"), due ? "bad" : "ink", Kit.FactionEmblem(ext.faction, 46)));
            d.Add(Kit.PaperRule());
            d.Add(V.Text(ext.intro, "t-type c-ink t-wrap"));
            d.Add(V.Row(null,
                PaperFigure("Source", fd != null ? fd.name : "Local wildlife"),
                PaperFigure("Threat", "Level " + level),
                PaperFigure("Waves", ext.waves.Count.ToString())).St(new Style().Margin(0, 8, 0, 2)));
            string siege = G.SiegeNote();
            if (siege != null) d.Add(PaperWarn(siege));

            d.Add(Kit.PaperHead("1. Complication"));
            if (!string.IsNullOrEmpty(ext.modifier))
            {
                d.Add(V.Text(Game.ModifierName(ext.modifier).ToUpperInvariant(), "t-bold c-ink"));
                d.Add(V.Text(Game.ModifierDesc(ext.modifier), "t-type-sm c-ink t-wrap"));
            }
            else d.Add(V.Text("None on file. DAVE finds this more worrying than a complication.", "t-type-sm c-ink t-wrap"));

            d.Add(Kit.PaperHead("2. Order of battle"));
            var intel = G.ExtinctionIntel();
            if (forecast)
            {
                for (int w = 0; w < ext.waves.Count; w++)
                {
                    d.Add(V.Text("WAVE " + (w + 1) + " OF " + ext.waves.Count, "t-type-sm c-inkdim").Key("wh" + w).St(new Style().Margin(0, w == 0 ? 0 : 2, 0, 4)));
                    d.Add(EnemyCards(ext.waves[w].enemies, level, 98).Key("wc" + w));
                }
                // whatever else the forecast says (what they are mostly made of, and what that is weak to)
                for (int i = 0; i < intel.Count; i++)
                    if (intel[i].StartsWith("Mostly ")) d.Add(V.Row(null, Kit.Icon("star", 18, Theme.GoodDark).St(new Style().Margin(0, 2, 6, 0)), V.Text(intel[i], "t-type c-ink t-wrap").St(new Style().Grow(1).Shrink(1).Basis(0))).Key("weak" + i).St(new Style().Al(Align.Start)));
            }
            else
            {
                for (int w = 0; w < ext.waves.Count; w++)
                    d.Add(V.Row(null,
                        V.Text("WAVE " + (w + 1), "t-type-sm c-inkdim").St(new Style().W(70)),
                        V.Box(null).St(new Style().Grow(1).H(16).Bg(Theme.Ink).Radius(2).Margin(0, 0, 8, 0)),
                        V.Text("WITHHELD", "t-type-sm c-inkdim")).Key("wr" + w).St(new Style().Al(Align.Center).Margin(0, 2)));
                d.Add(V.Text(intel.Count > 0 ? intel[intel.Count - 1] : "No forecast available.", "t-type-sm c-ink t-wrap").St(new Style().Margin(0, 6, 0, 0)));
            }

            d.Add(Kit.PaperHead("3. Standing defences"));
            var rooms = G.DefenceRooms();
            if (rooms.Count == 0)
                d.Add(V.Text("None running. Turrets, barricades and guard posts fight alongside the squad when they are built, staffed and powered.", "t-type-sm c-ink t-wrap"));
            else
            {
                var row = V.Row(null).St(new Style().Wrap().Al(Align.Start));
                for (int i = 0; i < rooms.Count; i++)
                {
                    var f = G.StructureFighter(rooms[i]);
                    if (f == null) continue;
                    string sid = f.defId;
                    row.Add(V.Box(null,
                        V.Box(null, V.Art((p, w, h, t) => MissionArt.Structure(p, w, h, sid), "struct:" + sid, 76, 60)).St(new Style().H(66).Center().Bg(Theme.Bg0).Radius(6).Border(2, Theme.PaperLine)),
                        V.Text(f.name, "c-ink t-center t-wrap").St(new Style().Font(FontId.Bold, Theme.Fs(13.5f)).Margin(0, 3, 0, 0)),
                        V.Text("Level " + f.level + "  ·  " + Fmt.Num(f.maxHp) + " HP", "c-inkdim t-center").St(new Style().Font(FontId.Body, Theme.Fs(12.5f))))
                        .Key("d." + rooms[i].id).St(new Style().W(98).Margin(0, 0, 8, 8)));
                }
                d.Add(row);
                d.Add(V.Text("They fire on their own and do not take orders.", "t-type-sm c-inkdim t-wrap"));
            }

            d.Add(Kit.PaperHead("4. If the line breaks"));
            d.Add(StakesLine("Standard", G.ExtinctionStakes(false), !G.Hardcore));
            d.Add(StakesLine("Hardcore", G.ExtinctionStakes(true), G.Hardcore));
            d.Add(V.Text(G.ExtinctionDrawNote(), "t-type-sm c-inkdim t-wrap").St(new Style().Margin(0, 4, 0, 0)));
            d.Add(V.Text(G.KnockoutNote("extinction", level), "t-type-sm c-inkdim t-wrap").St(new Style().Margin(0, 4, 0, 0)));

            d.Add(Kit.PaperHead("5. If it holds"));
            string sp = G.ExtinctionSpecimenName();
            d.Add(PaperLoot(ext.reward, sp != "" ? "Specimen: " + sp : null));
            d.Add(V.Text("Plus whatever useful falls off them.", "t-type-sm c-inkdim t-wrap"));
            d.Add(Kit.PaperQuote(due ? "I have put the kettle on and the shutters down. One of those will help." : "I have pencilled it in. In pen."));

            int count = everyone.Count;
            return Briefing("extinction", "", "Extinction Event: " + ext.name,
                due ? "They are at the gates. Choose who stands on the wall." : "Not here yet. Read, plan, worry.",
                "Form 69-X", d, G.SquadMax("extinction"), due,
                r => G.UnitFearNote(r, "", ext.modifier, everyone), gate, due ? "Man The Defences" : "Not Yet",
                forecast ? count + " in " + Fmt.Plural(ext.waves.Count, "wave") : Fmt.Plural(ext.waves.Count, "wave") + ", level " + level, null, null);
        }

        static VNode PaperFigure(string caption, string value)
        {
            return V.Box(null,
                V.Text(caption.ToUpperInvariant(), "t-type-sm c-inkdim").St(new Style().Font(FontId.Typewriter, Theme.Fs(13.5f))),
                V.Text(value, "t-bold c-ink t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0).Bg(Theme.PaperDark).Border(2, Theme.PaperLine).Radius(6).Pad(8, 4).Margin(0, 0, 6, 0));
        }

        /// <summary>One mode's stakes with a tick box: the box (and the words THIS SAVE) say which applies, not the colour.</summary>
        static VNode StakesLine(string mode, string text, bool mine)
        {
            return V.Row(null,
                V.Box(null, mine ? Kit.Icon("check", 16, Theme.Ink) : null).St(new Style().Size(22, 22).Center().Border(2, Theme.Ink).Radius(3).Margin(0, 2, 8, 0)),
                V.Box(null,
                    V.Text(mode.ToUpperInvariant() + (mine ? "  ·  THIS SAVE" : ""), "t-type-sm").St(new Style().Color(mine ? Theme.Ink : Theme.InkDim)),
                    V.Text(text, "t-type-sm t-wrap").St(new Style().Color(mine ? Theme.Ink : Theme.InkDim))).St(new Style().Grow(1).Shrink(1).Basis(0)))
                .Key("stakes." + mode).St(new Style().Al(Align.Start).Margin(0, 2).Opacity(mine ? 1f : 0.75f));
        }
    }
}
