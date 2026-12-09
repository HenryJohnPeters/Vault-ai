using System;
using System.Collections.Generic;

namespace Area69
{
    /// <summary>The morning briefing DAVE hands the Director on each new survival day.</summary>
    public sealed class DailyReport
    {
        public int day;
        public string headline = "", daveLine = "";
        public List<string> lines = new List<string>();
        public int daysToExtinction;
        public string extinctionName = "";
    }

    public sealed partial class Game
    {
        // ================================================================== the daily cycle

        int todayKey;

        /// <summary>
        /// Rolls the calendar forward. The survival day advances by exactly one for each distinct calendar
        /// day on which the game is opened, and never twice for the same date (a clock set backwards and
        /// forwards again gains nothing). This is a local guard, not anti-cheat: see docs/SAVES.md.
        /// </summary>
        void EnsureDaily(DateTime localNow)
        {
            int key = Fmt.DateKey(localNow);
            todayKey = key;
            if (S.runOver) return;
            if (key > S.day.maxDateKeySeen)
            {
                bool first = S.day.maxDateKeySeen == 0;
                S.day.maxDateKeySeen = key;
                if (!first && key != S.day.lastAdvanceKey) AdvanceDay();
                S.day.lastAdvanceKey = key;
            }
            if (key >= S.day.maxDateKeySeen && S.daily.dateKey != key) NewDaily(key);
            if (S.monet.adsDateKey != key && key >= S.day.maxDateKeySeen)
            {
                S.monet.adsDateKey = key;
                S.monet.interstitialsToday = 0;
                S.monet.rewardedToday = 0;
            }
            int wk = Fmt.WeekKey(localNow);
            if (wk > S.weekly.weekKey) NewWeekly(wk);
            if (metaAt != S.clock / 2000) { metaAt = S.clock / 2000; RefreshDerivedStats(); CheckAchievements(); UpdateTutorial(); UpdateRecords(); RunDaveChores(); }
        }

        long metaAt = -1;

        void AdvanceDay()
        {
            S.day.survivalDay++;
            S.daily.reportSeen = false;
            AddStat("days");
            int left = DaysToExtinction();
            var ext = NextExtinction();
            AddLog("info", "Survival day " + S.day.survivalDay + " begins.");
            if (left == 0) { Dave("extinction_today", "name", ext.name); AddLog("bad", "EXTINCTION EVENT: " + ext.name + " has arrived."); }
            else if (left <= 2) Dave("extinction_near", "days", left.ToString(), "name", ext.name);
            else Dave("day_advance", "day", S.day.survivalDay.ToString());
            if (!quiet) Sfx("day");
            Touch();
        }

        void NewDaily(int key)
        {
            S.daily.dateKey = key;
            S.daily.objectives.Clear();
            var rng = new Rng(Rng.Mix(S.seed, (uint)key));
            var pool = new List<ObjectiveDef>();
            for (int i = 0; i < MetaData.Objectives.Count; i++) if (Meets(MetaData.Objectives[i].needs)) pool.Add(MetaData.Objectives[i]);
            rng.Shuffle(pool);
            var usedStats = new List<string>();
            for (int i = 0; i < pool.Count && S.daily.objectives.Count < 3; i++)
            {
                if (usedStats.Contains(pool[i].stat)) continue;      // no "2 expeditions" next to "4 expeditions"
                usedStats.Add(pool[i].stat);
                S.daily.objectives.Add(new Objective { def = pool[i].id, baseline = Stat(pool[i].stat), target = pool[i].target });
            }
            // Dynamic opportunities: one or two reachable locations are "hot" today.
            S.daily.hotLocs.Clear();
            var locs = new List<LocDef>();
            for (int i = 0; i < WorldData.Locations.Count; i++) if (LocUnlocked(WorldData.Locations[i])) locs.Add(WorldData.Locations[i]);
            rng.Shuffle(locs);
            for (int i = 0; i < locs.Count && i < (locs.Count > 4 ? 2 : 1); i++) S.daily.hotLocs.Add(locs[i].id);
            RollTrades(key, rng);
        }

        // ------------------------------------------------------------------ objectives

        public double ObjectiveProgress(Objective o)
        {
            var def = MetaData.Objective(o.def);
            if (def == null) return 0;
            return Math.Max(0, Math.Min(o.target, Stat(def.stat) - o.baseline));
        }

        public bool ObjectiveReady(Objective o) { return !o.claimed && ObjectiveProgress(o) >= o.target; }

        public bool ClaimObjective(Objective o)
        {
            var def = MetaData.Objective(o.def);
            if (def == null || !ObjectiveReady(o)) return false;
            if (!S.daily.objectives.Contains(o)) return false;   // yesterday's list (stale reference) has expired
            o.claimed = true;
            Grant(def.reward, true);
            if (def.stock != "") AddStock(def.stock, 1);
            AddStat("objectives");
            bool all = true;
            for (int i = 0; i < S.daily.objectives.Count; i++) if (!S.daily.objectives[i].claimed) all = false;
            if (all)
            {
                double bonus = 150 + 20 * Math.Min(60, S.day.survivalDay);
                Gain("vouchers", bonus, true);
                AddStat("dailies.done");
                Toast("All daily objectives complete: +" + Fmt.Num(bonus) + " Vouchers", "good");
            }
            Sfx("ui_stamp");
            Emit("save", "objective");
            return true;
        }

        public int ObjectivesReady()
        {
            int n = 0;
            for (int i = 0; i < S.daily.objectives.Count; i++) if (ObjectiveReady(S.daily.objectives[i])) n++;
            return n;
        }

        // ------------------------------------------------------------------ daily report

        /// <summary>
        /// The morning report for the current survival day. Read-only: asking twice on the same day gives the same
        /// report, DAVE's remark included, and nothing in the save changes.
        /// </summary>
        public DailyReport BuildDailyReport()
        {
            var r = new DailyReport { day = S.day.survivalDay };
            var ext = NextExtinction();
            r.daysToExtinction = DaysToExtinction();
            r.extinctionName = ext.name;
            r.headline = "SURVIVAL DAY " + r.day;
            r.lines.Add("Staff: " + S.humans.Count + "/" + PopCap() + "   Specimens: " + S.aliens.Count + "/" + AlienCap() + (S.robots.Count > 0 ? "   Robots: " + S.robots.Count : ""));
            r.lines.Add("Morale: " + Math.Round(FacilityMorale()) + "%   Power: " + Math.Round(PowerSupply()) + "/" + Math.Round(PowerDemand()));
            string[] basics = { "food", "water" };
            for (int i = 0; i < basics.Length; i++)
            {
                double net = NetRate(basics[i]);
                string rate = Fmt.Rate(net);
                if (!rate.StartsWith("-")) continue;        // a loss too small to print is not worth a line
                r.lines.Add(RoomData.ResName(basics[i]) + " is falling (" + rate + ")." + (Res(basics[i]) / -net < 120 ? " Runs out in " + Fmt.Time(Res(basics[i]) / -net * 60) + "." : ""));
            }
            int damaged = 0;
            for (int i = 0; i < S.facility.rooms.Count; i++) if (S.facility.rooms[i].state == "damaged") damaged++;
            if (damaged > 0) r.lines.Add(Fmt.Plural(damaged, "room") + " awaiting repair.");
            int loose = LooseAliens().Count;
            if (loose > 0) r.lines.Add(Fmt.Plural(loose, "specimen") + " currently at large.");
            if (r.daysToExtinction <= 0) r.lines.Add("EXTINCTION EVENT IN PROGRESS: " + ext.name + ".");
            else r.lines.Add("Next Extinction Event: " + ext.name + " in " + Fmt.Plural(r.daysToExtinction, "day") + ".");
            var wk = MetaData.Weekly(S.weekly.ev);
            if (wk != null) r.lines.Add("This week: " + wk.name + ".");
            r.daveLine = DaveLinePeek("daily_report", new Dictionary<string, string> { { "day", r.day.ToString() } }, (uint)r.day);
            return r;
        }

        public void DismissDailyReport() { S.daily.reportSeen = true; }

        // ------------------------------------------------------------------ login calendar

        public bool CalendarAvailable() { return TutorialDone && todayKey != 0 && todayKey >= S.day.maxDateKeySeen && S.daily.calendarKey != todayKey; }

        public CalendarDef CalendarToday() { return MetaData.Calendar[S.daily.calendarIndex % MetaData.Calendar.Count]; }

        public float CalendarScale() { return 1f + 0.5f * (S.daily.calendarIndex / MetaData.Calendar.Count); }

        /// <summary>Claims today's step of the cumulative reward track. Missing a day never resets it.</summary>
        public List<string> ClaimCalendar()
        {
            if (!CalendarAvailable()) return null;
            var def = CalendarToday();
            float scale = CalendarScale();
            var got = new List<string>();
            foreach (var kv in def.res) { double n = Math.Round(kv.Value * scale); Gain(kv.Key, n, true); got.Add("+" + Fmt.Num(n) + " " + RoomData.ResName(kv.Key)); }
            if (def.stock != "" && def.stockN > 0) { AddStock(def.stock, def.stockN); got.Add("+" + def.stockN + " " + StockName(def.stock)); }
            var rng = new Rng(Rng.Mix(S.seed, (uint)(9000 + S.daily.calendarIndex)));
            if (def.special.StartsWith("item:"))
            {
                var it = RandomItem(Math.Max(1, Math.Min(4, CommandLevel + 1)), ParseInt(def.special.Substring(5)), rng);
                if (it != null) got.Add(ItemName(it));
            }
            else if (def.special.StartsWith("specimen:"))
            {
                int rarity = ParseInt(def.special.Substring(9));
                var pool = new List<SpeciesDef>();
                for (int i = 0; i < SpeciesData.All.Count; i++) if (SpeciesData.All[i].rarity == rarity) pool.Add(SpeciesData.All[i]);
                if (pool.Count > 0 && HasAlienSpace())
                {
                    var a = NewAlien(pool[rng.Range(0, pool.Count)].id, rng, "DAVE's cupboard", Math.Max(1, S.day.survivalDay / 5));
                    if (AddAlien(a, true)) got.Add("New specimen: " + a.name + " (" + SpeciesName(a) + ")");
                }
                else { Gain("dna", 120 * scale, true); got.Add("+" + Fmt.Num(120 * scale) + " Alien DNA (containment was full)"); }
            }
            S.daily.calendarIndex++;
            S.daily.calendarKey = todayKey;
            AddStat("calendar");
            Sfx("collect_big");
            Emit("save", "calendar");
            return got;
        }

        // ================================================================== weekly events

        void NewWeekly(int weekKey)
        {
            bool first = S.weekly.weekKey == 0;
            S.weekly.weekKey = weekKey;
            var rng = new Rng(Rng.Mix(S.seed ^ 0x5EEDu, (uint)weekKey));
            WeeklyDef pick = null;
            for (int tries = 0; tries < 6; tries++)
            {
                pick = MetaData.Weeklies[rng.Range(0, MetaData.Weeklies.Count)];
                if (pick.id != S.weekly.ev) break;
            }
            S.weekly.ev = pick.id;
            S.weekly.baseline = Stat(pick.stat);
            S.weekly.claimed = false;
            Touch();
            if (!first)
            {
                AddLog("info", "This week: " + pick.name + ". " + pick.desc);
                Dave("weekly_start", "name", pick.name);
            }
        }

        public WeeklyDef Weekly() { return MetaData.Weekly(S.weekly.ev); }

        public double WeeklyProgress()
        {
            var w = Weekly();
            return w == null ? 0 : Math.Max(0, Math.Min(w.target, Stat(w.stat) - S.weekly.baseline));
        }

        public bool WeeklyReady() { var w = Weekly(); return w != null && !S.weekly.claimed && WeeklyProgress() >= w.target; }

        public bool ClaimWeekly()
        {
            var w = Weekly();
            if (!WeeklyReady()) return false;
            S.weekly.claimed = true;
            Grant(w.reward, true);
            if (w.stock != "") AddStock(w.stock, 2);
            AddStat("weeklies.done");
            AddLog("good", "Weekly challenge complete: " + w.name + ".");
            Sfx("collect_big");
            Emit("save", "weekly");
            return true;
        }

        // ================================================================== factions & trade

        public int Rep(string faction)
        {
            int v;
            return S.factionRep.TryGetValue(faction, out v) ? v : 0;
        }

        public void ChangeRep(string faction, int delta)
        {
            if (delta == 0 || WorldData.Faction(faction) == null) return;
            int before = Rep(faction);
            int after = Math.Max(-100, Math.Min(100, before + delta));
            S.factionRep[faction] = after;
            if (RepBand(before) != RepBand(after))
                AddLog(after > before ? "good" : "bad", WorldData.Faction(faction).name + " now regards the facility as: " + RepName(after) + ".");
        }

        static int RepBand(int rep) { return rep <= -60 ? 0 : rep <= -20 ? 1 : rep < 20 ? 2 : rep < 60 ? 3 : 4; }

        public static string RepName(int rep)
        {
            switch (RepBand(rep))
            {
                case 0: return "Kill On Sight";
                case 1: return "Hostile";
                case 2: return "Wary";
                case 3: return "Cordial";
                default: return "Allied (On Paper)";
            }
        }

        static double TradeValue(string id)
        {
            switch (id)
            {
                case "food": case "water": return 1.0;
                case "scrap": return 1.2;
                case "materials": return 1.6;
                case "vouchers": return 0.5;
                case "biomass": return 2.0;
                case "data": return 3.0;
                case "dna": return 4.0;
                case "ammo": return 4.0;
                case "medicine": return 6.0;
                case "circuits": return 10.0;
                case "net": return 60;
                case "treat": return 45;
                case "goo": return 160;
                case "voidshard": return 320;
                default: return 50;
            }
        }

        void RollTrades(int key, Rng rng)
        {
            S.trades.Clear();
            S.tradesDateKey = key;
            for (int f = 0; f < WorldData.Factions.Count; f++)
            {
                var fd = WorldData.Factions[f];
                if (fd.sells == null || fd.sells.Length == 0 || fd.wants == null || fd.wants.Length == 0) continue;
                int offers = fd.id == "humans" ? 2 : 1;
                for (int k = 0; k < offers; k++)
                {
                    string[] sell = fd.sells[rng.Range(0, fd.sells.Length)].Split(':');
                    string get = sell[0];
                    int getAmt = sell.Length > 1 ? Math.Max(1, ParseInt(sell[1])) : 1;
                    bool isStock = RoomData.Res(get) == null;
                    if (!isStock) getAmt = (int)Math.Round(getAmt * (1.0 + 0.04 * Math.Min(50, S.day.survivalDay)) * rng.Range(0.8f, 1.3f));
                    string give = fd.wants[rng.Range(0, fd.wants.Length)];
                    if (give == get) give = "vouchers";
                    double price = TradeValue(get) * getAmt * rng.Range(0.9f, 1.15f);
                    int giveAmt = (int)Math.Max(1, Math.Ceiling(price / TradeValue(give)));
                    S.trades.Add(new TradeOffer { faction = fd.id, give = give, giveAmt = giveAmt, get = get, getAmt = getAmt, isStock = isStock });
                }
            }
        }

        /// <summary>What the offer costs right now: reputation and trade skills move the price.</summary>
        public int TradePrice(TradeOffer t)
        {
            double f = 1.25 - Rep(t.faction) / 200.0;           // −100 → ×1.75, +100 → ×0.75
            // The best haggler on the staff ("trade" trait modifier) improves every price a little.
            float haggle = 0;
            for (int i = 0; i < S.humans.Count; i++) if (IsHumanAvailable(S.humans[i])) haggle = Math.Max(haggle, HumanMods(S.humans[i]).Get("trade"));
            f *= Math.Max(0.5, 1.0 - Mod("trade.rate") - haggle);
            return (int)Math.Max(1, Math.Ceiling(t.giveAmt * f));
        }

        public string TradeBlocker(TradeOffer t)
        {
            if (t == null || t.used) return "Already traded.";
            if (RoomWithFunc("comms") == null) return "Build a Communications Centre.";
            if (Rep(t.faction) <= -60) return WorldData.Faction(t.faction).name + " will not deal with you.";
            if (Res(t.give) < TradePrice(t)) return "Not enough " + RoomData.ResName(t.give) + ".";
            return null;
        }

        public bool DoTrade(TradeOffer t)
        {
            string why = TradeBlocker(t);
            if (why != null) { Toast(why, "bad"); return false; }
            Lose(t.give, TradePrice(t));
            if (t.isStock) AddStock(t.get, t.getAmt); else Gain(t.get, t.getAmt, true);
            t.used = true;
            AddStat("trades");
            ChangeRep(t.faction, 2);
            Dave("trade");
            Sfx("trade");
            Emit("save", "trade");
            return true;
        }

        // ================================================================== achievements, score, records

        void RefreshDerivedStats()
        {
            S.stats["genes.known"] = S.codex.genes.Count;
            S.stats["species.known"] = S.codex.species.Count;
            S.stats["hybrids.known"] = S.codex.hybrids.Count;
            S.stats["synergies.known"] = S.codex.synergies.Count;
            S.stats["day"] = S.day.survivalDay;
            S.stats["rooms"] = S.facility.rooms.Count;
            S.stats["depth"] = S.facility.dug.Count;
            S.stats["population"] = S.humans.Count;
            S.stats["robots"] = S.robots.Count;
            int keith = 0;
            for (int i = 0; i < S.humans.Count; i++) if (IsKeith(S.humans[i]) && S.humans[i].cloneOf < 0) keith = Math.Max(keith, S.humans[i].level);
            S.stats["keith.level"] = keith;
        }

        void CheckAchievements()
        {
            for (int i = 0; i < MetaData.Achievements.Count; i++)
            {
                var a = MetaData.Achievements[i];
                if (S.achievements.Contains(a.id) || Stat(a.stat) < a.target) continue;
                S.achievements.Add(a.id);
                Gain("vouchers", a.vouchers, true);
                AddLog("good", "Achievement: " + a.name + " (+" + a.vouchers + " Vouchers).");
                if (!quiet) { Toast("Achievement: " + a.name, "good"); Sfx("achievement"); }
                Dave("achievement", "name", a.name);
            }
        }

        /// <summary>
        /// A single number for bragging rights. It is computed on the device from local state: treat any
        /// leaderboard built on it as "for fun" – see docs/SAVES.md for what is and is not protected.
        /// </summary>
        public int Score()
        {
            double levels = 0;
            for (int i = 0; i < S.humans.Count; i++) levels += S.humans[i].level;
            for (int i = 0; i < S.aliens.Count; i++) levels += S.aliens[i].level;
            for (int i = 0; i < S.robots.Count; i++) levels += S.robots[i].level;
            double s = S.day.survivalDay * 100.0
                + S.day.extinctionsSurvived * 600.0
                + S.codex.species.Count * 150.0
                + S.codex.genes.Count * 40.0
                + S.codex.hybrids.Count * 200.0
                + S.codex.synergies.Count * 150.0
                + S.research.done.Count * 60.0
                + S.facility.rooms.Count * 40.0
                + levels * 10.0
                + S.achievements.Count * 100.0;
            if (Hardcore) s *= 1.5;
            return (int)Math.Round(s);
        }

        void UpdateRecords()
        {
            int score = Score();
            if (Hardcore)
            {
                S.records.hardcoreBestDay = Math.Max(S.records.hardcoreBestDay, S.day.survivalDay);
                S.records.hardcoreBestScore = Math.Max(S.records.hardcoreBestScore, score);
            }
            else
            {
                S.records.bestDay = Math.Max(S.records.bestDay, S.day.survivalDay);
                S.records.bestScore = Math.Max(S.records.bestScore, score);
            }
        }

        RunRecord MakeRunRecord(long wallUtcMs)
        {
            return new RunRecord
            {
                mode = S.mode, day = S.day.survivalDay, score = Score(), extinctions = S.day.extinctionsSurvived,
                endedUtc = wallUtcMs, seed = S.seed, assisted = S.records.assisted, facility = S.facilityName,
            };
        }

        /// <summary>Hardcore only: the run is over. The facility stays viewable but time stops.</summary>
        void EndRun(string reason)
        {
            if (S.runOver) return;
            UpdateRecords();
            S.runOver = true;
            S.records.runs.Add(MakeRunRecord(S.lastWallUtc));
            if (S.records.runs.Count > 20) S.records.runs.RemoveAt(0);
            AddLog("bad", "THE RUN IS OVER on survival day " + S.day.survivalDay + ". " + reason);
            Dave("hardcore_end", "day", S.day.survivalDay.ToString());
            Emit("runover", reason);
            Emit("save", "runover");
        }

        /// <summary>
        /// Starts a fresh facility. Settings, purchases and the hall of records carry over; everything
        /// else is new. The run being abandoned is written to the records first.
        /// </summary>
        public static Game Restart(Game old, uint seed, long wallUtcMs, DateTime localNow, string mode)
        {
            var g = New(seed, wallUtcMs, localNow, mode);
            if (old != null)
            {
                var os = old.S;
                if (!os.runOver && os.day.survivalDay > 1)
                {
                    old.UpdateRecords();
                    os.records.runs.Add(old.MakeRunRecord(wallUtcMs));
                    if (os.records.runs.Count > 20) os.records.runs.RemoveAt(0);
                }
                g.S.settings = os.settings;
                g.S.monet = os.monet;
                g.S.records = os.records;
                g.S.records.assisted = false;
                // The advert cooldown is measured on the game clock, which starts again from zero: carrying the old
                // run's timestamp over would silence interstitials for as long as that run had lasted.
                g.S.monet.lastInterstitialAt = 0;
                g.S.facility.theme = os.monet.equippedTheme;
            }
            if (g.Hardcore) g.Dave("hardcore_start");
            return g;
        }

        public void RenameFacility(string name)
        {
            name = (name ?? "").Trim();
            if (name.Length == 0) return;
            if (name.Length > 24) name = name.Substring(0, 24);
            S.facilityName = name;
            Touch();
        }
    }
}
