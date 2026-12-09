using System;
using System.Collections.Generic;

namespace Area69
{
    /// <summary>A local notification the simulation would like shown while the app is closed.</summary>
    public sealed class PlannedNote
    {
        public string id;          // stable, one per channel: "expeditions", "lab", "build", "training", "extinction", "daily"
        public string channel;     // expeditions | lab | build | training | extinction | daily
        public string title, body;
        public long fireUtcMs;
    }

    public sealed partial class Game
    {
        /// <summary>Nothing is scheduled closer than this: the player has only just put the phone down.</summary>
        public const long NotifyMinLeadMs = 2 * 60000L;
        public const int NotifyMaxNotes = 6;
        const int NotifyMorningHour = 9;            // "it is due today" lands at breakfast…
        const int NotifyReminderHour = 10;          // …and the gentle reminder a little later
        const long NotifyExtinctionNudgeMs = 4 * 3600000L;

        /// <summary>
        /// What should be scheduled if the app closed right now. Respects the player's notification
        /// settings and quiet hours; never more than a handful, never repeated nagging.
        ///
        /// Pure: reads the state, changes nothing and draws no random numbers, so the host may call it
        /// as often as it likes (on pause, on every save) and always gets the same plan for the same state.
        ///
        /// Timers live on the game clock (S.clock), which Tick advances by the wall-clock time elapsed
        /// since S.lastWallUtc. A timer that ends at game time E therefore completes at wall time
        /// lastWallUtc + (E − clock), whatever happens to production while the app is closed.
        /// </summary>
        public List<PlannedNote> PlannedNotifications(long wallUtcMs, DateTime localNow)
        {
            var notes = new List<PlannedNote>();
            var set = S.settings;
            if (set == null || !set.notifications || S.runOver) return notes;

            // If the device clock is behind the last time we saw, the next Tick restarts from "now".
            long anchor = S.lastWallUtc <= 0 || wallUtcMs < S.lastWallUtc ? wallUtcMs : S.lastWallUtc;
            long earliest = wallUtcMs + NotifyMinLeadMs;
            string title = string.IsNullOrEmpty(S.facilityName) ? "AREA 69" : S.facilityName;

            // ---- expeditions: one note when the last squad is home
            if (set.notifyExpeditions)
            {
                Expedition last = null; int n = 0;
                for (int i = 0; i < S.expeditions.Count; i++)
                {
                    var e = S.expeditions[i];
                    if (e.state != "out") continue;
                    n++;
                    if (last == null || e.end > last.end || (e.end == last.end && e.id > last.id)) last = e;
                }
                if (last != null)
                {
                    var loc = WorldData.Loc(last.loc);
                    string line = DaveLinePeek("notify_expedition", Vars("loc", loc != null ? loc.name : "the surface"), (uint)last.id);
                    AddNote(notes, "expeditions", title, CountPrefix(n, "expeditions are back.") + line, anchor + (last.end - S.clock), earliest, wallUtcMs, localNow);
                }
            }

            // ---- timed jobs, grouped by channel
            Job lab = null, build = null, train = null; int nLab = 0, nBuild = 0, nTrain = 0;
            for (int i = 0; i < S.jobs.Count; i++)
            {
                var j = S.jobs[i];
                if (j.done) continue;
                switch (j.kind)
                {
                    case "mutate": case "breed": case "clone": case "research":
                        nLab++; if (Later(j, lab)) lab = j; break;
                    case "build": case "upgrade":
                        nBuild++; if (Later(j, build)) build = j; break;
                    case "train":
                        nTrain++; if (Later(j, train)) train = j; break;
                }
            }
            if (set.notifyLab && lab != null)
                AddNote(notes, "lab", title, CountPrefix(nLab, "lab jobs are finished.") + LabLine(lab), anchor + (lab.end - S.clock), earliest, wallUtcMs, localNow);
            if (set.notifyBuild && build != null)
            {
                var def = RoomData.Get(build.def);
                if (def == null) { var room = RoomById(build.room); if (room != null) def = RoomData.Get(room.def); }
                string line = DaveLinePeek("notify_build", Vars("room", def != null ? def.name : "new room"), (uint)build.id);
                AddNote(notes, "build", title, CountPrefix(nBuild, "building jobs are finished.") + line, anchor + (build.end - S.clock), earliest, wallUtcMs, localNow);
            }
            if (set.notifyTraining && train != null)
            {
                string line = DaveLinePeek("notify_training", Vars("h", UnitName(train.unit)), (uint)train.id);
                AddNote(notes, "training", title, CountPrefix(nTrain, "training courses are finished.") + line, anchor + (train.end - S.clock), earliest, wallUtcMs, localNow);
            }

            // ---- the Extinction Event: only ever "it is ready", because the Director starts it
            DateTime tomorrow = localNow.Date.AddDays(1);
            bool extinctionTomorrow = false;
            if (set.notifyExtinction && TutorialDone)
            {
                long fire = -1;
                if (ExtinctionDue()) fire = wallUtcMs + NotifyExtinctionNudgeMs;                     // due today, not yet fought
                else if (DaysToExtinction() == 1) fire = WallAt(tomorrow.AddHours(NotifyMorningHour), wallUtcMs, localNow);   // due on the next day opened
                if (fire >= 0)
                {
                    string line = DaveLinePeek("notify_extinction", Vars("name", NextExtinction().name), (uint)NextExtinctionDay());
                    var note = AddNote(notes, "extinction", title, line, fire, earliest, wallUtcMs, localNow);
                    if (note != null) extinctionTomorrow = LocalAt(note.fireUtcMs, wallUtcMs, localNow).Date == tomorrow;
                }
            }

            // ---- one gentle reminder tomorrow, unless the Extinction note already covers that morning
            if (!extinctionTomorrow)
            {
                long fire = OutOfQuietHours(WallAt(tomorrow.AddHours(NotifyReminderHour), wallUtcMs, localNow), wallUtcMs, localNow);
                int h = LocalAt(fire, wallUtcMs, localNow).Hour;
                string part = h < 5 ? "night" : h < 12 ? "morning" : h < 18 ? "afternoon" : h < 22 ? "evening" : "night";
                AddNote(notes, "daily", title, DaveLinePeek("greet_" + part, null, (uint)Fmt.DateKey(tomorrow)), fire, earliest, wallUtcMs, localNow);
            }

            notes.Sort(CompareNotes);
            while (notes.Count > NotifyMaxNotes) notes.RemoveAt(notes.Count - 1);
            return notes;
        }

        static readonly string[] noteChannels = { "expeditions", "lab", "build", "training", "extinction", "daily" };

        static int CompareNotes(PlannedNote a, PlannedNote b)
        {
            int c = a.fireUtcMs.CompareTo(b.fireUtcMs);
            return c != 0 ? c : Array.IndexOf(noteChannels, a.channel).CompareTo(Array.IndexOf(noteChannels, b.channel));
        }

        static bool Later(Job j, Job best) { return best == null || j.end > best.end || (j.end == best.end && j.id > best.id); }

        static Dictionary<string, string> Vars(string key, string value) { return new Dictionary<string, string> { { key, value ?? "" } }; }

        static string CountPrefix(int n, string what) { return n > 1 ? n + " " + what + " " : ""; }

        string LabLine(Job j)
        {
            switch (j.kind)
            {
                case "mutate": return DaveLinePeek("notify_mutation", Vars("a", UnitName(j.unit)), (uint)j.id);
                case "breed": return Fmt.Cap(DaveLinePeek("notify_breed", Vars("a", UnitName(j.unit) + "'s offspring"), (uint)j.id));
                case "clone": return DaveLinePeek("clone", Vars("h", UnitName(j.unit)), (uint)j.id);
                default:
                {
                    var r = ResearchData.Get(j.def);
                    return DaveLinePeek("notify_research", Vars("tech", r != null ? r.name : "the project"), (uint)j.id);
                }
            }
        }

        /// <summary>Adds a note unless it would fire too soon. Quiet hours move it to the moment they end.</summary>
        PlannedNote AddNote(List<PlannedNote> notes, string channel, string title, string body, long fireUtcMs, long earliest, long wallUtcMs, DateTime localNow)
        {
            if (fireUtcMs < earliest || string.IsNullOrEmpty(body)) return null;
            var note = new PlannedNote { id = channel, channel = channel, title = title, body = body, fireUtcMs = OutOfQuietHours(fireUtcMs, wallUtcMs, localNow) };
            notes.Add(note);
            return note;
        }

        /// <summary>True when a local hour falls inside the player's quiet hours (which may wrap past midnight).</summary>
        public bool InQuietHours(int hour)
        {
            int from = ((S.settings.quietFrom % 24) + 24) % 24, to = ((S.settings.quietTo % 24) + 24) % 24;
            if (from == to) return false;
            return from < to ? hour >= from && hour < to : hour >= from || hour < to;
        }

        static DateTime LocalAt(long utcMs, long wallUtcMs, DateTime localNow) { return localNow.AddMilliseconds(utcMs - wallUtcMs); }

        static long WallAt(DateTime local, long wallUtcMs, DateTime localNow) { return wallUtcMs + (long)Math.Round((local - localNow).TotalMilliseconds); }

        long OutOfQuietHours(long fireUtcMs, long wallUtcMs, DateTime localNow)
        {
            DateTime local = LocalAt(fireUtcMs, wallUtcMs, localNow);
            if (!InQuietHours(local.Hour)) return fireUtcMs;
            int to = ((S.settings.quietTo % 24) + 24) % 24;
            DateTime end = local.Date.AddHours(to);
            if (end <= local) end = end.AddDays(1);
            return WallAt(end, wallUtcMs, localNow);
        }
    }
}
