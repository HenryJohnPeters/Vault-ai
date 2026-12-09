using System;
using System.Collections.Generic;

namespace Area69
{
    /// <summary>A local notification the simulation would like shown while the app is closed.</summary>
    public sealed class PlannedNote
    {
        public string id;          // stable per purpose: "expedition.14", "extinction", "daily" ...
        public string channel;     // expeditions | lab | build | training | extinction | daily
        public string title, body;
        public long fireUtcMs;
    }

    public sealed partial class Game
    {
        /// <summary>
        /// What should be scheduled if the app closed right now. Respects the player's notification
        /// settings and quiet hours; never more than a handful, never repeated nagging.
        /// </summary>
        public List<PlannedNote> PlannedNotifications(long wallUtcMs, DateTime localNow)
        {
            return new List<PlannedNote>();
        }
    }
}
