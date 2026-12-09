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

        VNode ExpeditionsScreen() { return Stub("expeditions", "The wasteland map, squads, supplies and reports."); }
        VNode BattleScreen() { return Stub("battle", "Turn-based unpleasantness."); }
    }
}
