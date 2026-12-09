using System.Collections.Generic;

namespace Area69
{
    /// <summary>
    /// Single lookup point for authored narrative content. Each content file exposes a static list;
    /// they are concatenated here on first use. To add content, add a file and register its list below.
    /// </summary>
    public static class ContentRegistry
    {
        static List<EventDef> events;
        static Dictionary<string, EventDef> eventById;
        static List<ExpStoryDef> stories;

        public static List<EventDef> Events
        {
            get
            {
                if (events == null)
                {
                    var l = new List<EventDef>();
                    l.AddRange(EventsFacility.All);
                    l.AddRange(EventsPeople.All);
                    l.AddRange(EventsSpecimens.All);
                    l.AddRange(EventsMachines.All);
                    l.AddRange(EventsWorld.All);
                    events = l;
                }
                return events;
            }
        }

        public static EventDef Event(string id)
        {
            if (eventById == null)
            {
                var d = new Dictionary<string, EventDef>();
                foreach (var e in Events) d[e.id] = e;
                eventById = d;
            }
            EventDef def;
            return id != null && eventById.TryGetValue(id, out def) ? def : null;
        }

        public static List<ExpStoryDef> Stories
        {
            get { return stories ?? (stories = new List<ExpStoryDef>(ExpStories.All)); }
        }
    }
}
