using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// The whole front end as one object: owns the current Game, the navigation state and every
    /// screen. Hosts drive it with exactly these members (this public surface is the contract
    /// between the UI layer and its hosts - extend it, never change the meaning of what is here):
    ///
    ///   var app = new UiApp(platform); app.CanvasWidth = ...; app.Start();
    ///   every frame:  app.Frame(dtSeconds);  if (app.Version != lastVersion) host.Show(app.Render());
    ///   Android back: if (!app.OnBack()) platform.Quit();
    ///   app pause/resume/quit: app.OnPause(paused) / app.OnQuit()
    /// </summary>
    public sealed partial class UiApp
    {
        public readonly IPlatform P;
        /// <summary>The running game; null while the title / save-slot screens are showing.</summary>
        public Game G;
        /// <summary>Bumped whenever Render() could return something different. Hosts re-render on change.</summary>
        public int Version;
        /// <summary>Logical canvas width (the height is always 720). Set by the host; changes bump Version.</summary>
        public float CanvasWidth = 1280f;
        /// <summary>Safe-area insets in logical pixels (notches, rounded corners). Set by the host.</summary>
        public float SafeLeft, SafeRight, SafeTop, SafeBottom;
        /// <summary>Seconds since Start(); the time base for animated art.</summary>
        public double Time;

        public UiApp(IPlatform platform) { P = platform; }
    }
}
