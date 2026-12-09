using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// The first phase of the battle screen: who is at the door, who we are sending, and what it costs if it goes
    /// badly. One layout for every kind of fight (a dossier on the left, the squad builder on the right); with nothing
    /// particular asked for, the War Room lists every fight currently on offer.
    /// Every blocker, level, bounty and consequence shown here is read from the Game.
    /// </summary>
    public sealed partial class UiApp
    {
        VNode BattlePrep(string arg)
        {
            arg = arg ?? "";
            if (G.S.runOver) return WarRoom();
            if (arg == "extinction") return ExtinctionBriefing();
            if (arg == "tutorial" && G.TutorialBattleOffered()) return TutorialBriefing();
            if (arg == "patrol" && G.PatrolsUnlocked()) return PatrolBriefing();
            if (arg.StartsWith("breach:"))
            {
                var a = G.AlienRef("a" + arg.Substring(7));
                if (a != null && a.busy == "loose") return BreachBriefing(a);
            }
            return WarRoom();
        }

        // ------------------------------------------------------------------ shared furniture

        /// <summary>Resources typed onto a paper form (dark chips do not sit well on manila).</summary>
        static VNode PaperLoot(Dictionary<string, double> res, string extra = null)
        {
            var row = V.Row(null).St(new Style().Wrap().Al(Align.Center));
            if (res != null)
                foreach (var kv in res)
                    if (kv.Value >= 0.5)
                        row.Add(V.Row(null,
                            Kit.ResIcon(kv.Key, 20).St(new Style().Margin(0, 0, 5, 0)),
                            V.Text(Fmt.Num(kv.Value), "t-bold c-ink"),
                            V.Text(RoomData.ResName(kv.Key), "t-type-sm c-inkdim").St(new Style().Margin(5, 0, 0, 0)))
                            .Key("r." + kv.Key).St(new Style().Al(Align.Center).Bg(Theme.PaperDark).Border(2, Theme.PaperLine).Radius(6).Pad(8, 3).Margin(0, 0, 6, 6)));
            if (!string.IsNullOrEmpty(extra))
                row.Add(V.Row(null, Kit.Icon("aliens", 20, Theme.Ink).St(new Style().Margin(0, 0, 5, 0)), V.Text(extra, "t-bold c-ink"))
                    .Key("extra").St(new Style().Al(Align.Center).Bg(Theme.PaperDark).Border(2, Theme.PaperLine).Radius(6).Pad(8, 3).Margin(0, 0, 6, 6)));
            return row;
        }

        /// <summary>Opponents grouped by kind ("×2") for an intelligence sheet.</summary>
        static VNode EnemyCards(IList<string> ids, int level, float width = 104)
        {
            var order = new List<string>(); var count = new Dictionary<string, int>();
            for (int i = 0; ids != null && i < ids.Count; i++)
            {
                int c;
                if (!count.TryGetValue(ids[i], out c)) order.Add(ids[i]);
                count[ids[i]] = c + 1;
            }
            var row = V.Row(null).St(new Style().Wrap().Al(Align.Start));
            for (int i = 0; i < order.Count; i++)
            {
                var card = Kit.EnemyCard(WorldData.Enemy(order[i]), level, width, true, count[order[i]]);
                if (card != null) row.Add(card.Key("e." + order[i]));
            }
            return row;
        }

        static VNode PaperWarn(string text)
        {
            return V.Box(null, V.Text(text, "t-type-sm c-bad t-wrap")).St(new Style().Border(2, Theme.Bad).Radius(4).Pad(8, 4).Margin(0, 6, 0, 2));
        }

        /// <summary>
        /// The briefing layout. gate = why this fight cannot start at all (null = it can, squad permitting);
        /// autoOff = why it cannot be auto-resolved. The dossier scrolls inside its page.
        /// </summary>
        VNode Briefing(string kind, string arg, string title, string subtitle, string form, VNode dossier, int max, bool prefill,
            Func<string, string> warn, string gate, string startLabel, string opposition, string autoOff, Alien breach)
        {
            SquadOpen("battle:" + kind + ":" + arg, max, prefill);
            string blocker = gate ?? G.SquadBlocker(sqPick, kind);

            float leftW = Math.Max(400, Math.Min(500, ExBodyW * 0.37f));
            var paper = Kit.Paper(form, V.Scroll(null, dossier).Key("prep.dossier." + kind).St(new Style().Grow(1).Shrink(1).Basis(0)));
            paper.St(new Style().W(leftW).Margin(0, 0, 16, CoachPad()));

            var builder = SquadBuilder(max, warn, "Squad");

            // Large text on a small phone: the two figures stack as plain lines rather than fight the buttons for room.
            bool stacked = Theme.TextScale > 1.05f && CanvasWidth < 1500;
            VNode figures;
            if (stacked)
                figures = V.Box(null,
                    V.Row("row", V.Text("SQUAD", "t-cap").St(new Style().Margin(0, 0, 8, 0)), V.Text(Fmt.Num(G.SquadPower(sqPick)), "t-bold t-cut").St(new Style().Color(sqPick.Count == 0 ? Theme.Faint : Theme.Text).Shrink(1))),
                    opposition != null ? V.Row("row", V.Text("VS", "t-cap").St(new Style().Margin(0, 0, 8, 0)), V.Text(opposition, "t-bold t-cut").St(new Style().Color(Theme.Bad).Shrink(1))) : null);
            else
                figures = V.Row(null,
                    Kit.ReadOut("Squad power", Fmt.Num(G.SquadPower(sqPick)), sqPick.Count == 0 ? Theme.Faint : Theme.Text, "people"),
                    opposition != null ? Kit.ReadOut("Opposition", opposition, Theme.Bad).St(new Style().Margin(0)) : null).St(new Style().Al(Align.Start));
            var info = V.Box(null, figures).St(new Style().Grow(1).Shrink(1).Basis(0).Margin(0, 0, 12, 0).J(Justify.Center));
            if (blocker != null)
                info.Add(V.Row("row", Kit.Icon("lock", 16, Theme.Hazard).St(new Style().Margin(0, 0, 6, 0)),
                    V.Text(blocker, "t-wrap c-hazard").St(new Style().Font(FontId.Body, Theme.Fs(14.5f)).Grow(1).Shrink(1).Basis(0))).St(new Style().Margin(0, 4, 0, 0)));

            var auto = Kit.Btn("btn.battle.autoresolve", "Auto-Resolve", () => BattleAutoAsk(kind, arg, breach), "secondary", "speed", blocker ?? autoOff)
                .St(new Style().Margin(0, 0, 10, 0).Pad(14, 4));
            var start = Kit.Btn("btn.battle.start", startLabel, () => BattleBegin(kind, arg, breach), kind == "extinction" ? "danger" : "primary", "battle", blocker)
                .St(new Style().Min(200, null));
            var strip = V.Row("panel-inset", info, auto, start).St(new Style().Al(Align.Center).Margin(0, 10, 0, 0).Pad(12, 10));

            var right = V.Box(null, builder, strip).St(new Style().Grow(1).Shrink(1).Basis(0));
            return Kit.Screen(title, subtitle, V.Row(null, paper, right).St(new Style().Grow(1).Shrink(1).Basis(0)));
        }

        /// <summary>Starts the fight with the ticked squad. The Game has the last word (and says why when it refuses).</summary>
        bool BattleBegin(string kind, string arg, Alien breach)
        {
            if (G == null) return false;
            var squad = new List<string>(sqPick);
            Battle b;
            if (kind == "breach")
            {
                bool ok = breach != null && G.RecaptureBattle(breach, squad);
                b = ok ? G.ActiveBattle : null;
                if (!ok && G.S.battle == null && (breach == null || breach.busy != "loose")) Toast("It has already wandered home. Typical.", "info");
            }
            else b = G.StartBattle(kind, arg, squad);
            if (b == null) return false;
            SquadForget();
            btOutcome = null; btRunOver = false; btAuto = false;
            Track("battle_start", "kind", kind);
            return true;
        }

        void BattleAutoAsk(string kind, string arg, Alien breach)
        {
            var items = new List<PickItem>
            {
                new PickItem { id = "aggressive", title = "Aggressive", subtitle = Game.DoctrineDesc("aggressive"), icon = "battle" },
                new PickItem { id = "balanced", title = "Balanced", subtitle = Game.DoctrineDesc("balanced"), icon = "people" },
                new PickItem { id = "defensive", title = "Defensive", subtitle = Game.DoctrineDesc("defensive"), icon = "shield" },
            };
            PickOption("Auto-Resolve", "DAVE plays the whole fight out at once: same rules, same dice, same consequences. You get the report, not the suspense. Choose the squad's standing orders.",
                items, doctrine =>
                {
                    if (!BattleBegin(kind, arg, breach)) return;
                    BattleShowOutcome(G.AutoResolve(doctrine));
                });
        }

        VNode DossierHead(string overline, string headline, string stampWord, string stampTone, VNode emblem = null)
        {
            return V.Row(null,
                emblem != null ? emblem.St(new Style().Margin(0, 2, 10, 0)) : null,
                V.Box(null,
                    V.Text(overline.ToUpperInvariant(), "t-type-sm c-inkdim t-wrap"),
                    V.Text(headline, "t-h2 c-ink t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0).Margin(0, 0, 8, 0)),
                stampWord != null ? Kit.Stamp(stampWord, stampTone, 5).St(new Style().Margin(6, 6, 4, 0).Font(FontId.Display, Theme.Fs(22))) : null).St(new Style().Al(Align.Start));
        }

        // ------------------------------------------------------------------ the tutorial capture

        VNode TutorialBriefing()
        {
            var d = V.Box(null,
                DossierHead("Pest control request", "Something In The Vents", "Urgent", "bad"),
                Kit.PaperRule(),
                V.Row(null,
                    Kit.Photo(Kit.Silhouette("goblin", 104, 96), 124, 116, Theme.Hazard).St(new Style().Margin(0, 0, 12, 0)),
                    V.Box(null,
                        Kit.PaperFact("Subject", "Unidentified. Small. Giggling."),
                        Kit.PaperFact("Last seen", "Inside the ventilation, eating the Wi-Fi."),
                        Kit.PaperFact("Threat", "Level 1. To the router, considerable."),
                        Kit.PaperFact("Numbers", "One. It sounds like more.")).St(new Style().Grow(1).Shrink(1).Basis(0))).St(new Style().Al(Align.Start)),
                Kit.PaperHead("Objective"),
                V.Text("Catch it alive. Win the fight and it goes straight into containment as specimen number one.", "t-type c-ink t-wrap"),
                !G.HasAlienSpace() ? PaperWarn("Containment is full: even a win cannot hold it. Make room first.") : null,
                Kit.PaperHead("How a fight works"),
                V.Text("Units take turns in speed order. On your turn pick an action, then tap a highlighted target. The front row shields the back row from close-up attacks.", "t-type-sm c-ink t-wrap"),
                Kit.PaperHead("If it goes wrong"),
                V.Text(G.RetreatNote("tutorial"), "t-type-sm c-ink t-wrap"),
                V.Text(G.KnockoutNote("tutorial", 1), "t-type-sm c-ink t-wrap").St(new Style().Margin(0, 4, 0, 0)),
                Kit.PaperQuote("Gently. We need it in one piece. Its piece, I mean. Yours are your own affair."));
            return Briefing("tutorial", "", "Something In The Vents", "Pick who goes in after it", "Form 3b", d, G.SquadMax("tutorial"), true,
                r => G.UnitFearNote(r, "", "", new[] { "goblin" }), null, "Go In After It", "1 at level 1",
                "DAVE insists you watch the first one. It builds character.", null);
        }

        // ------------------------------------------------------------------ patrols

        VNode PatrolBriefing()
        {
            var p = G.CurrentPatrol();
            string gate = G.PatrolBlocker();
            if (gate != null) Live();
            var fd = WorldData.Faction(p.faction);
            var d = V.Box(null,
                DossierHead("Perimeter report  ·  " + (fd != null ? fd.name : "local wildlife"), p.title, gate == null ? "Hostile" : "Quiet", gate == null ? "bad" : "ink", Kit.FactionEmblem(p.faction, 46)),
                Kit.PaperRule(),
                V.Text(p.desc, "t-type c-ink t-wrap"),
                Kit.PaperHead("Sighted  ·  level " + p.level),
                EnemyCards(p.enemies, p.level),
                Kit.PaperHead("Bounty for seeing them off"),
                PaperLoot(p.reward),
                Kit.PaperHead("If it goes wrong"),
                V.Text(G.RetreatNote("patrol"), "t-type-sm c-ink t-wrap"),
                V.Text(G.KnockoutNote("patrol", p.level), "t-type-sm c-ink t-wrap").St(new Style().Margin(0, 4, 0, 0)));
            return Briefing("patrol", "", p.title, "Perimeter defence: see them off before they find the lift", "Form 9", d, G.SquadMax("patrol"), false,
                r => G.UnitFearNote(r, "", "", p.enemies), gate, "Engage", p.enemies.Count + " at level " + p.level, null, null);
        }

        // ------------------------------------------------------------------ recapture

        VNode BreachBriefing(Alien a)
        {
            var st = G.AlienStats(a);
            var d = V.Box(null,
                DossierHead("Missing property notice  ·  specimen " + a.id, a.name, "At Large", "bad"),
                Kit.PaperRule(),
                V.Row(null,
                    Kit.Photo(Kit.AlienArt(G, a, 112, 100, true), 132, 120, Theme.Rarity(G.AlienRarity(a))).St(new Style().Margin(0, 0, 12, 0)),
                    V.Box(null,
                        Kit.PaperFact("Species", G.SpeciesName(a)),
                        Kit.PaperFact("Level", a.level.ToString()),
                        Kit.PaperFact("Element", Kit.ElementName(st.element)),
                        Kit.PaperFact("Status", "Out of its cell and enjoying it.")).St(new Style().Grow(1).Shrink(1).Basis(0))).St(new Style().Al(Align.Start)),
                Kit.PaperHead("Objective"),
                V.Text("Win the fight and " + a.name + " goes back in its cell, unharmed and unrepentant.", "t-type c-ink t-wrap"),
                V.Text("Freedom agrees with it: expect it to take more putting down than its file suggests, though it hits a little softer.", "t-type-sm c-ink t-wrap").St(new Style().Margin(0, 4, 0, 0)),
                Kit.PaperHead("If it goes wrong"),
                V.Text(G.RetreatNote("breach"), "t-type-sm c-ink t-wrap"),
                V.Text(G.KnockoutNote("breach", a.level), "t-type-sm c-ink t-wrap").St(new Style().Margin(0, 4, 0, 0)));
            return Briefing("breach", a.id.ToString(), "Recapture: " + a.name, "It got out. Put it back.", "Form 14", d, G.SquadMax("breach"), false,
                r => G.UnitFearNote(r, "", "", new[] { a.species }), null, "Corner It", "1 at level " + a.level, null, a);
        }

        // ------------------------------------------------------------------ the War Room (nothing particular asked for)

        /// <summary>From the War Room into a briefing; Back (and the end of the fight) then return to the War Room.</summary>
        void WarGo(string arg) { btHub = true; Go("battle", arg); }

        VNode WarCard(string key, VNode emblem, string caption, string title, VNode body, VNode action)
        {
            var card = V.Box("panel",
                V.Row(null,
                    emblem != null ? emblem.St(new Style().Margin(0, 0, 12, 0)) : null,
                    V.Box(null,
                        V.Text(caption.ToUpperInvariant(), "t-cap c-hazard"),
                        V.Text(title, "t-h3 t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0))).St(new Style().Al(Align.Center).Margin(0, 0, 0, 8)),
                V.Scroll(null, body).Key("war.scroll." + key).St(new Style().Grow(1).Shrink(1).Basis(0)),
                action != null ? action.St(new Style().Margin(0, 10, 0, 0)) : null).Key("war." + key);
            card.St(new Style().Grow(1).Shrink(1).Basis(0).Pad(14));
            return card;
        }

        VNode WarRoom()
        {
            if (G.S.runOver)
                return Kit.Screen("War Room", "Closed",
                    V.Box(null, V.Spacer(), Kit.Empty("hardcore", "Nothing Left To Defend", "The facility has fallen. The War Room is now a room.",
                        Kit.Secondary("btn.war.home", "Back To What Remains", () => Home(), "home")), V.Spacer()).St(new Style().Grow(1)));

            // ---- the Extinction Event
            var ext = G.NextExtinction();
            bool due = G.ExtinctionDue();
            int days = G.DaysToExtinction();
            var eb = V.Box(null,
                V.Text(ext.intro, "t-sm c-dim t-wrap"),
                V.Row(null,
                    Kit.Stat("Day", G.NextExtinctionDay().ToString()),
                    Kit.Stat("Threat", "L" + G.ExtinctionThreatLevel()),
                    Kit.Stat("Waves", ext.waves.Count.ToString()).St(new Style().Margin(0))).St(new Style().Margin(0, 10, 0, 8)),
                due ? Kit.Note(G.SiegeNote() ?? "It is here. Today. Everything else can wait.", "bad", "warn")
                    : Kit.IconLine("clock", "Due in " + Fmt.Plural(days, "day") + ". DAVE suggests using them.", Theme.Dim, "t-sm", 18),
                !string.IsNullOrEmpty(ext.modifier) ? Kit.IconLine("warn", Game.ModifierName(ext.modifier) + ": " + Game.ModifierDesc(ext.modifier), Theme.Hazard, "t-sm", 18) : null);
            var defences = G.DefenceRooms();
            eb.Add(Kit.IconLine("shield", defences.Count == 0 ? "No defence structures are running. The squad will be the wall."
                : Fmt.Plural(defences.Count, "defence structure") + " will fight alongside the squad.", Theme.Dim, "t-sm", 18));
            var extCard = WarCard("extinction", Kit.FactionEmblem(ext.faction, 52), due ? "Extinction Event: at the gates" : "Next Extinction Event", ext.name, eb,
                Kit.WideBtn("btn.war.extinction", due ? "Man The Defences" : "Read The Briefing", () => WarGo("extinction"), due ? "danger" : "secondary", due ? "shield" : "report"));

            // ---- the perimeter
            VNode patrolCard;
            if (G.TutorialBattleOffered())
            {
                patrolCard = WarCard("tutorial", Kit.Icon("warn", 46, Theme.Hazard), "Pest control", "Something In The Vents",
                    V.Box(null, V.Text("Something has been eating the Wi-Fi. It is in the vents and it is giggling. DAVE would like it caught, alive, today.", "t-sm c-dim t-wrap")),
                    Kit.WideBtn("btn.war.tutorial", "Brief The Squad", () => WarGo("tutorial"), "primary", "battle"));
            }
            else if (!G.PatrolsUnlocked())
            {
                patrolCard = WarCard("patrol", Kit.Icon("lock", 46, Theme.Faint), "Perimeter watch", "Nobody Is Watching",
                    V.Box(null, V.Text("With a Security Office, hostile patrols can be spotted on the perimeter and seen off for a bounty. Without one they wander past unbothered, and so do we.", "t-sm c-dim t-wrap")),
                    Kit.WideBtn("btn.war.patrol", "Brief The Squad", null, "secondary", "battle", G.PatrolBlocker() ?? "Nothing to fight."));
            }
            else
            {
                string why = G.PatrolBlocker();
                if (why != null) Live();
                var p = G.CurrentPatrol();
                var pb = V.Box(null);
                if (why != null)
                    pb.Add(Kit.IconLine("clock", why, Theme.Dim, "t-sm", 18));
                else
                {
                    pb.Add(V.Text(p.desc, "t-sm c-dim t-wrap"));
                    pb.Add(V.Row(null,
                        Kit.Stat("Hostiles", p.enemies.Count.ToString()),
                        Kit.Stat("Level", p.level.ToString()).St(new Style().Margin(0))).St(new Style().Margin(0, 10, 0, 8)));
                    var seen = V.Row(null).St(new Style().Wrap().Al(Align.Start));
                    var kinds = new List<string>();
                    for (int i = 0; i < p.enemies.Count; i++) if (!kinds.Contains(p.enemies[i])) kinds.Add(p.enemies[i]);
                    for (int i = 0; i < kinds.Count; i++)
                    {
                        int n = 0;
                        for (int k = 0; k < p.enemies.Count; k++) if (p.enemies[k] == kinds[i]) n++;
                        var ec = Kit.EnemyCard(WorldData.Enemy(kinds[i]), 0, 104, false, n);
                        if (ec != null) seen.Add(ec.Key("e." + kinds[i]));
                    }
                    pb.Add(seen);
                    pb.Add(V.Text("BOUNTY", "t-cap").St(new Style().Margin(0, 0, 0, 2)));
                    pb.Add(Kit.Rewards(p.reward));
                }
                patrolCard = WarCard("patrol", Kit.FactionEmblem(why == null ? p.faction : "", 52), "Perimeter watch", why == null ? p.title : "All Quiet", pb,
                    Kit.WideBtn("btn.war.patrol", "Brief The Squad", () => WarGo("patrol"), "primary", "battle", why));
            }

            // ---- things of ours that got out
            var loose = G.LooseAliens();
            var lb = V.Box(null);
            for (int i = 0; i < loose.Count; i++)
            {
                var a = loose[i];
                lb.Add(Kit.ListRow("war.breach." + a.id,
                    V.Box(null, V.Box(null, Kit.AlienArt(G, a, 48, 48)).St(new Style().Fill().J(Justify.End).Al(Align.Center))).St(new Style().Size(52, 52).Radius(8).Bg(Theme.Bg0).Clip()),
                    a.name, G.SpeciesName(a) + "  ·  level " + a.level + "  ·  at large", Kit.Icon("right", 20, Theme.Dim), () => WarGo("breach:" + a.id)));
            }
            if (loose.Count == 0)
                lb.Add(Kit.Empty("aliens", "All Present", "Everything that belongs in a cell is in a cell. DAVE has counted twice and is counting again."));
            var looseCard = WarCard("breach", Kit.Icon("aliens", 46, loose.Count > 0 ? Theme.Hazard : Theme.Faint), "Escaped specimens", loose.Count > 0 ? Fmt.Plural(loose.Count, "Specimen") + " At Large" : "Containment Holding", lb, null);

            extCard.St(new Style().Margin(0, 0, 14, 0));
            patrolCard.St(new Style().Margin(0, 0, 14, 0));
            return Kit.Screen("War Room", "Everything currently trying to get in, and everything of ours that got out",
                V.Row(null, extCard, patrolCard, looseCard).St(new Style().Grow(1).Shrink(1).Basis(0).Pad(0, 0, 0, CoachPad())));
        }
    }
}
