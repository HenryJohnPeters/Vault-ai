using System;
using System.Collections.Generic;
using Area69.UI;

namespace Area69.Preview
{
    /// <summary>
    /// Preview-only shortcuts for play-testing the mission screens (expeditions, battle, Extinction Events). They
    /// put the save where hours of play would, using the Game's own API where one exists. Nothing here ships.
    ///   kit=tut&step=exphq   jump the orientation to a step (the genetics steps belong to another playtest)
    ///   kit=rooms            Expedition HQ, Security Office and a few defence structures, built and staffed
    ///   kit=due | overdue    the next Extinction Event is due today | was due yesterday
    ///   kit=day&n=42         set the survival day outright
    ///   kit=mode&v=hardcore  switch the save's mode
    ///   kit=loose            the first specimen gets out of its cell
    ///   kit=forecast&v=1     install (or remove) DAVE's Threat Forecasting module
    ///   kit=strong           level every member of staff and specimen up (a squad that can win)
    ///   kit=nets&n=3         Containment Nets in stock
    /// </summary>
    static class CheatsMissions
    {
        public static void Kit(UiApp app, string kit, System.Collections.Specialized.NameValueCollection q, Action<long> tick)
        {
            var g = app.G;
            if (g == null) return;
            var S = g.S;
            int n; int.TryParse(q["n"] ?? "", out n);
            switch (kit)
            {
                case "tut":
                {
                    string step = q["step"] ?? "exphq";
                    for (int i = 0; i < Tutorial.Steps.Count; i++) if (Tutorial.Steps[i].id == step) S.tutorial = i;
                    break;
                }
                case "rooms":
                    foreach (var r in RoomData.Resources) g.Gain(r.id, 6000, true);
                    foreach (string id in new[] { "contain", "exphq", "security", "barricade", "turret", "laser", "medbay" })
                        if (g.CountRooms(id) == 0) Build(g, id, tick);
                    while (g.S.humans.Count < Math.Min(8, g.PopCap()) && g.RecruitNow(g.R) != null) { }
                    g.AutoAssign();
                    break;
                case "due": S.day.survivalDay = g.NextExtinctionDay(); break;
                case "overdue": S.day.survivalDay = g.NextExtinctionDay() + 1; break;
                case "day": S.day.survivalDay = Math.Max(1, n); break;
                case "mode": S.mode = q["v"] == "hardcore" ? "hardcore" : "standard"; break;
                case "loose":
                    if (S.aliens.Count > 0) { S.aliens[0].busy = "loose"; S.aliens[0].looseUntil = S.clock + 3600000L; }
                    break;
                case "forecast":
                    S.dave.modules.Remove("forecast");
                    if (q["v"] != "0") S.dave.modules.Add("forecast");
                    break;
                case "strong":
                    for (int i = 0; i < S.humans.Count; i++)
                        for (int guard = 0; guard < 600 && S.humans[i].level < Math.Max(2, n); guard++) g.GiveHumanXp(S.humans[i], 80, true);
                    for (int i = 0; i < S.aliens.Count; i++) S.aliens[i].level = Math.Max(S.aliens[i].level, Math.Max(2, n));
                    break;
                case "nets": g.AddStock("net", Math.Max(1, n)); break;
            }
            g.Touch();
            tick(1000);
            app.Version++;
        }

        static void Unlock(Game g, string research)
        {
            if (string.IsNullOrEmpty(research) || g.S.research.done.Contains(research)) return;
            var d = ResearchData.Get(research);
            if (d != null) for (int i = 0; i < d.req.Length; i++) Unlock(g, d.req[i]);
            g.S.research.done.Add(research);
        }

        /// <summary>Builds one room through the real API (digging whatever it needs), then lets construction finish at once.</summary>
        static Room Build(Game g, string defId, Action<long> tick)
        {
            var def = RoomData.Get(defId); var f = g.S.facility;
            if (def == null) return null;
            Unlock(g, def.unlock);
            var cmd = g.RoomOfDef("command");
            if (cmd != null && cmd.level < def.cmd) cmd.level = def.cmd;
            for (int guard = 0; guard < 6 && cmd != null && f.rooms.Count >= g.RoomCap(); guard++) cmd.level++;
            for (int y = 0; y < g.MaxDepth; y++)
            {
                while (f.dug.Count <= y) f.dug.Add(0);
                for (int x = 0; x + def.w <= f.cols; x++)
                {
                    bool free = true;
                    for (int dx = 0; dx < def.w; dx++) if (x + dx == f.shaftX || g.RoomAt(x + dx, y) != null) free = false;
                    if (!free) continue;
                    int saved = f.dug[y];
                    f.dug[y] |= 1 << f.shaftX;
                    for (int dx = 0; dx < def.w; dx++) f.dug[y] |= 1 << (x + dx);
                    if (g.BuildBlocker(def, x, y) != null) { f.dug[y] = saved; continue; }
                    var room = g.StartBuild(defId, x, y);
                    if (room == null) { f.dug[y] = saved; continue; }
                    for (int i = 0; i < g.S.jobs.Count; i++) if (g.S.jobs[i].kind == "build" && g.S.jobs[i].room == room.id) g.S.jobs[i].end = g.S.clock;
                    tick(1000); tick(1000);
                    return room;
                }
            }
            return null;
        }
    }
}
