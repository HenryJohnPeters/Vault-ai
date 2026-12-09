using System;
using System.Collections.Generic;

namespace Area69.UI
{
    /// <summary>
    /// THE one place where screens are registered. To add a screen: create Screens/<Name>Screen.cs as
    /// "partial class UiApp" with a "VNode <Name>Screen()" method and add one Register line here.
    /// </summary>
    public sealed partial class UiApp
    {
        void RegisterScreens()
        {
            // ---- outside a game
            Register("title", "AREA 69", "home", "menu", TitleScreen, null, false);
            Register("newgame", "New Facility", "plus", "menu", NewGameScreen, null, false);
            Register("settings", "Settings", "settings", null, SettingsScreen, null, false);

            // ---- the home screen
            Register("facility", "Facility", "home", "base", FacilityScreen, null, true, FacilityBack);

            // ---- departments (bodies replaced screen by screen; see Screens/StubScreens.cs)
            Register("people", "Staff", "people", "base", PeopleScreen);
            Register("specimens", "Specimens", "aliens", "lab", SpecimensScreen,
                () => G.S.aliens.Count > 0 || G.HasRoom("contain") ? null : "Build Alien Containment first. Specimens do not keep in a drawer.", true, SpecimensBack);
            Register("genetics", "Genetics", "dna", "lab", GeneticsScreen,
                () => G.HasRoom("genelab") || G.HasRoom("mutation") ? null : "Build a Genetics Laboratory first.", true, GeneticsBack);
            TutorialTarget("mutate", "genetics", GeneticsTutorialTarget);
            TutorialTarget("reveal", "genetics", GeneticsTutorialTarget);
            Register("breeding", "Breeding", "egg", "lab", BreedingScreen,
                () => !G.BreedingUnlocked() ? "Needs research: " + ResearchNameWithFeat("breeding") + "." : (G.RoomWithFunc("breed") == null ? "Build a Breeding Chamber first." : null), true, BreedingBack);
            Register("expeditions", "Expeditions", "map", "wasteland", ExpeditionsScreen,
                () => G.HasRoom("exphq") ? null : "Build Expedition Headquarters first.", true, ExpeditionsBack);
            TutorialTarget("expedition", "expeditions", ExpeditionTutorialTarget);
            TutorialTarget("claim", "expeditions", ClaimTutorialTarget);
            Register("battle", "Battle", "battle", "battle", BattleScreen, null, true, BattleBack);
            TutorialTarget("battle", "battle", BattleTutorialTarget);
            Register("research", "Research", "research", "lab", ResearchScreen,
                () => G.HasRoom("lab") ? null : "Build a Research Laboratory first.");
            Register("workshop", "Workshop", "craft", "base", WorkshopScreen,
                () => G.HasRoom("workshop") ? null : "Build a Maintenance Workshop first.");
            Register("robots", "Robots", "robots", "base", RobotsScreen,
                () => G.RobotsUnlocked() ? null : "Build a Robotics Factory first. The toaster does not count. Yet.");
            Register("dave", "DAVE", "dave", "base", DaveScreen);
            Register("incidents", "Incidents", "incident", "base", IncidentsScreen, null, true, IncidentsBack);
            Register("daily", "Daily Briefing", "daily", "base", DailyScreen,
                () => G.TutorialDone ? null : "Finish orientation first. DAVE insists.");
            Register("trade", "Trade", "trade", "wasteland", TradeScreen,
                () => G.HasRoom("comms") ? null : "Build a Communications Centre first.");
            Register("codex", "Codex", "codex", "lab", CodexScreen);
            Register("records", "Records", "trophy", "base", RecordsScreen);
            Register("shop", "Supporter Shop", "shop", "menu", ShopScreen);
            Register("runover", "Final Report", "hardcore", "menu", RunOverScreen, null, true, RunOverBack);
            Register("sharecard", "Share Card", "share", "base", ShareCardScreen);
        }

        /// <summary>Name of the research project that grants a feat (for "needs research" messages).</summary>
        static string ResearchNameWithFeat(string feat)
        {
            for (int i = 0; i < ResearchData.All.Count; i++)
            {
                var r = ResearchData.All[i];
                for (int k = 0; k < r.feats.Length; k++) if (r.feats[k] == feat) return r.name;
            }
            return "something not yet invented";
        }
    }
}
