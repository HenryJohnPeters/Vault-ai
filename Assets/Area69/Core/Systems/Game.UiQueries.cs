namespace Area69
{
    /// <summary>Read-only accessors for the presentation layer. No rules live here.</summary>
    public sealed partial class Game
    {
        /// <summary>Bumped by <see cref="Touch"/> whenever rooms, staff, research or modules change. The UI compares
        /// it between frames to know when a re-render is due.</summary>
        public int StateVersion { get { return statVer; } }
    }
}
