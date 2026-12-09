using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// PLACEHOLDER BODIES. Each method below is a registered screen whose real implementation has not been written
    /// yet. To implement one: create Screens/<Name>Screen.cs, move the method there, replace the body, and delete it
    /// from this file. The ids, titles, icons, music and unlock rules live in Screens/Registry.cs.
    /// </summary>
    public sealed partial class UiApp
    {
        /// <summary>TODO(screen) marker body: title, what will live here, and a way back.</summary>
        VNode Stub(string id, string blurb)
        {
            return Kit.Screen(ScreenTitle(id), "Department under construction",
                V.Box(null,
                    V.Spacer(),
                    Kit.Empty(ScreenDefOf(id) != null ? ScreenDefOf(id).icon : "info", "TODO(screen): " + id, blurb,
                        Kit.Secondary("btn.stub.back", "Back To The Bunker", () => Home(), "home")),
                    V.Spacer()).St(new Style().Grow(1)));
        }

        VNode PeopleScreen() { return Stub("people", "Staff roster, dossiers, classes, skills, training and the queue at the blast door will be filed here. For now the staff are unsupervised, which explains a lot."); }
        VNode BreedingScreen() { return Stub("breeding", "Pairing, incubation and hatching. The chamber is ready; the candles were Keith's idea."); }
        VNode ResearchScreen() { return Stub("research", "The technology tree goes here once somebody finds the whiteboard pens."); }
        VNode WorkshopScreen() { return Stub("workshop", "Crafting, supplies, item upgrades and salvage. Currently a bench and a strongly worded sign."); }
        VNode RobotsScreen() { return Stub("robots", "Robot assembly, parts and personality chips. The toaster is watching you read this."); }
        VNode DaveScreen() { return Stub("dave", "DAVE's console: modules, mood, the facility log and his many opinions."); }
        VNode IncidentsScreen() { return Stub("incidents", "Incident reports and the decisions that made them worse."); }
        VNode DailyScreen() { return Stub("daily", "The daily report, objectives, the attendance calendar and this week's special event."); }
        VNode TradeScreen() { return Stub("trade", "Faction offers and reputations. The wrong number has called again."); }
        VNode CodexScreen() { return Stub("codex", "Species, genes, hybrids and everything else we were not supposed to write down."); }
        VNode RecordsScreen() { return Stub("records", "Best runs, achievements and other evidence."); }
        VNode ShopScreen() { return Stub("shop", "Supporter Edition, facility themes and cosmetics. Nothing here will ever sell you power."); }
        VNode ShareCardScreen() { return Stub("sharecard", "Printable evidence of your specimens, suitable for sharing."); }
        VNode SpecimensScreen() { return Stub("specimens", "The specimen roster and their dossiers. They can hear you."); }
        VNode GeneticsScreen() { return Stub("genetics", "Catalysts, odds, mutation and the big reveal."); }
        VNode ExpeditionsScreen() { return Stub("expeditions", "The wasteland map, squads, supplies and reports."); }
        VNode BattleScreen() { return Stub("battle", "Turn-based unpleasantness."); }
    }
}
