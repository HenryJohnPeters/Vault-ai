using System;
using System.Collections.Generic;

namespace Area69.Tests
{
    /// <summary>
    /// A scripted player. It drives the game exclusively through the same public API the UI uses,
    /// with a simulated wall clock, so whole weeks of play can be run in milliseconds. Used by the
    /// automated tests (does anything throw? can the tutorial be finished? is progression sane?)
    /// and by the balance tool (dotnet/Area69.Tools).
    /// </summary>
    public sealed class SimBot
    {
        public Game g;
        public long wall;
        public DateTime local;
        public readonly Dictionary<string, int> count = new Dictionary<string, int>();
        public readonly List<string> journal = new List<string>();
        public bool fightExtinctions = true;
        public bool useAds = false;
        /// <summary>0 = does the bare minimum, 1 = sensible, 2 = optimiser.</summary>
        public int skill = 1;
        readonly Rng rng;

        static readonly string[] buildOrder =
        {
            "genelab", "contain", "exphq", "quarters", "lab", "water", "security", "workshop", "quarters", "medbay", "warehouse", "training", "canteen",
            "comms", "foodproc", "armoury", "mutation", "contain", "breeding", "quarters", "hydro", "reactor", "turret", "checkpoint", "pub",
            "robotics", "server", "weapons", "gym", "defcon", "edu", "radlab", "cloning", "quarters", "airesearch", "hangar", "shieldgen", "laser", "traps",
            "interro", "cyber", "hacking", "garage", "waste", "shelter", "cinema", "arcade", "contain", "quarters", "lab", "hydro", "water", "reactor",
        };

        public SimBot(uint seed, string mode = "standard")
        {
            rng = new Rng(seed ^ 0xB07u);
            wall = 1767258000000L;                              // 2026-01-01 09:00 UTC
            local = new DateTime(2026, 1, 1, 9, 0, 0);
            g = Game.New(seed, wall, local, mode);
        }

        public SimBot(Game game, long wallUtcMs, DateTime localNow)
        {
            rng = new Rng(game.S.seed ^ 0xB07u);
            g = game; wall = wallUtcMs; local = localNow;
        }

        void Inc(string key, int n = 1) { int v; count.TryGetValue(key, out v); count[key] = v + n; }
        public int Count(string key) { int v; return count.TryGetValue(key, out v) ? v : 0; }

        // ------------------------------------------------------------------ time

        public void Advance(double seconds)
        {
            wall += (long)(seconds * 1000);
            local = local.AddSeconds(seconds);
            g.Tick(wall, local);
            g.Signals.Clear();
        }

        /// <summary>Plays actively for a while, acting every few seconds like a person tapping about.</summary>
        public void Play(double minutes, double stepSec = 5)
        {
            g.BeginSession();
            Advance(1);
            int steps = (int)Math.Ceiling(minutes * 60 / stepSec);
            for (int i = 0; i < steps; i++)
            {
                Act();
                Advance(stepSec);
            }
            Act();
        }

        /// <summary>Closes the app for a while.</summary>
        public void Away(double hours) { Advance(hours * 3600); }

        /// <summary>One calendar day for a given play pattern: sessions × minutes, spread through the waking day.</summary>
        public void PlayDay(int sessions, double minutesEach)
        {
            double awake = 13.0;                                    // hours between first and last session
            double gap = sessions > 1 ? awake / (sessions - 1) : 0;
            double used = 0;
            for (int s = 0; s < sessions; s++)
            {
                Play(minutesEach);
                used += minutesEach / 60.0;
                if (s < sessions - 1) { double a = Math.Max(0.1, gap - minutesEach / 60.0); Away(a); used += a; }
            }
            Away(Math.Max(0.5, 24.0 - used));
        }

        // ------------------------------------------------------------------ one "turn" of player decisions

        public void Act()
        {
            var S = g.S;
            if (S.runOver) return;
            if (S.away != null) g.DismissAway();
            var step = g.TutorialStep;
            if (step != null && step.target == "ack") g.AckTutorial();
            if (!S.daily.reportSeen) { g.BuildDailyReport(); g.DismissDailyReport(); }
            if (g.CalendarAvailable()) { g.ClaimCalendar(); Inc("calendar"); }
            for (int i = 0; i < S.daily.objectives.Count; i++) if (g.ObjectiveReady(S.daily.objectives[i])) { g.ClaimObjective(S.daily.objectives[i]); Inc("objectives"); }
            if (g.WeeklyReady()) { g.ClaimWeekly(); Inc("weeklies"); }
            g.CollectAll(true);

            if (S.battle != null) FinishFight("resumed");
            Repairs();
            LabWork();
            People();
            Incidents();
            Expeditions();
            Containment();
            if (g.TutorialDone || (step != null && step.id == "capture")) Fights();
            Construction();
            Research();
            Genetics();
            if (g.TutorialDone && skill >= 1) { Training(); Crafting(); Robots(); Modules(); Trades(); }
            if (g.TutorialDone && skill >= 1) Essentials();
            g.AutoAssign();
        }

        /// <summary>
        /// What anybody does when the larder is emptying: with nobody idle to send, pull one person off a post that
        /// is not keeping anyone alive and put them where the shortage is. One move per essential per turn.
        /// </summary>
        void Essentials()
        {
            if (g.NetRate("food") < Margin) Reinforce(d => d.prod == "food" && (d.eat == "" || g.Res(d.eat) > 1));
            if (g.NetRate("water") < Margin) Reinforce(d => d.prod == "water");
            if (g.PowerSupply() < g.PowerDemand()) Reinforce(d => d.power < 0);
        }

        /// <summary>Food or water with less than this much to spare per minute counts as running short.</summary>
        const double Margin = 0.1;

        static bool Essential(RoomDef d) { return d != null && (d.prod == "food" || d.prod == "water" || d.power < 0); }

        void Reinforce(Func<RoomDef, bool> makesIt)
        {
            var S = g.S;
            Room target = null;
            for (int i = 0; i < S.facility.rooms.Count && target == null; i++)
            {
                var room = S.facility.rooms[i];
                var def = RoomData.Get(room.def);
                if (def != null && makesIt(def) && g.RoomRunning(room) && room.staff.Count < g.SlotsOf(room)) target = room;
            }
            if (target == null) return;                         // every post is filled: Construction() builds another
            for (int i = 0; i < S.humans.Count; i++)
                if (S.humans[i].room < 0 && S.humans[i].busy == "" && g.IsHumanAvailable(S.humans[i])) return;   // AutoAssign will send them
            // Whoever is best at the job among those whose post is not keeping anyone alive.
            int attr = (int)RoomData.Get(target.def).attr;
            Human pick = null;
            for (int i = 0; i < S.humans.Count; i++)
            {
                var h = S.humans[i];
                if (h.room < 0 || h.busy != "" || !g.IsHumanAvailable(h)) continue;
                var from = g.RoomById(h.room);
                if (from == null || Essential(RoomData.Get(from.def))) continue;
                if (pick == null || h.attrs[attr] > pick.attrs[attr]) pick = h;
            }
            if (pick == null) return;
            if (g.Assign(pick.id, target.id)) Inc("reassigned");
        }

        void Repairs()
        {
            var rooms = g.S.facility.rooms;
            for (int i = 0; i < rooms.Count; i++)
                if (rooms[i].state == "damaged" && g.RepairBlocker(rooms[i]) == null) { g.StartRepair(rooms[i]); Inc("repairs"); }
        }

        void LabWork()
        {
            var jobs = new List<Job>(g.S.jobs);
            for (int i = 0; i < jobs.Count; i++)
            {
                var j = jobs[i];
                if (j.kind == "mutate" && !j.bonusUsed && skill >= 1) g.Stabilise(j, skill >= 2 ? 0.92f : 0.7f);
                if (!j.done) continue;
                if (j.kind == "mutate") { var r = g.RevealMutation(j); if (r != null) { Inc("mutations"); if (r.isNewGene) Inc("newgenes"); if (r.sideEffects.Count > 0) Inc("sideeffects"); } }
                else if (j.kind == "breed") { if (g.HatchBlocker(j) == null && g.Hatch(j) != null) Inc("hatched"); }
                else if (j.kind == "clone") { if (g.RevealCloneBlocker(j) == null && g.RevealClone(j) != null) Inc("clones"); }
            }
        }

        void People()
        {
            var S = g.S;
            for (int i = S.applicants.Count - 1; i >= 0; i--)
                if (g.AcceptBlocker() == null) { g.AcceptApplicant(S.applicants[i].id); Inc("recruits"); }
            for (int i = 0; i < S.humans.Count; i++)
            {
                var h = S.humans[i];
                if (g.CanChooseClass(h)) { var opts = g.ClassOptions(h); if (opts.Count > 0) g.ChooseClass(h, opts[0].id); }
                var cls = HumanData.Class(h.cls);
                if (cls != null && h.skillPts > 0)
                    for (int k = 0; k < cls.skills.Count && h.skillPts > 0; k++)
                        if (g.SkillBlocker(h, cls.skills[k].id) == null) g.LearnSkill(h, cls.skills[k].id);
                if (h.injuredUntil > S.clock && skill >= 1 && g.CanAfford(g.TreatCost(Game.Ref(h))) && g.Res("medicine") > 12) g.Treat(Game.Ref(h));
            }
            for (int i = 0; i < S.aliens.Count; i++)
            {
                var a = S.aliens[i];
                var role = SpeciesData.Role(a.role);
                if (role != null && a.skillPts > 0)
                    for (int k = 0; k < role.skills.Count && a.skillPts > 0; k++)
                        if (g.AlienSkillBlocker(a, role.skills[k].id) == null) g.LearnAlienSkill(a, role.skills[k].id);
            }
            // Hand out any spare kit.
            for (int i = 0; i < S.items.Count; i++)
            {
                var it = S.items[i];
                if (it.owner != "") continue;
                var def = ItemData.Get(it.def);
                if (def == null) continue;
                if (def.slot == "gear")
                {
                    for (int k = 0; k < S.aliens.Count; k++) if (S.aliens[k].gear < 0 && g.EquipBlocker(Game.Ref(S.aliens[k]), it) == null) { g.Equip(Game.Ref(S.aliens[k]), it.id); break; }
                }
                else
                {
                    for (int k = 0; k < S.humans.Count; k++)
                    {
                        var h = S.humans[k];
                        int cur = def.slot == "weapon" ? h.weapon : def.slot == "armour" ? h.armour : def.slot == "gadget" ? h.gadget : h.cyber;
                        if (cur < 0 && g.EquipBlocker(Game.Ref(h), it) == null) { g.Equip(Game.Ref(h), it.id); break; }
                    }
                }
            }
        }

        void Incidents()
        {
            var pending = g.PendingIncidents();
            for (int i = 0; i < pending.Count; i++)
            {
                var inc = pending[i];
                var def = Game.DefOf(inc);
                int pick = -1; float best = -1;
                if (def != null)
                    for (int c = 0; c < def.choices.Count; c++)
                    {
                        if (g.ChoiceBlocker(inc, c) != null) continue;
                        float odds = g.ChoiceOdds(inc, c);
                        float score = odds < 0 ? 0.55f : odds;
                        score += rng.Float() * 0.3f;            // people are not consistent
                        if (score > best) { best = score; pick = c; }
                    }
                if (pick < 0 && !g.CanIgnore(inc)) continue;
                if (g.ResolveIncident(inc, pick) != null) Inc("incidents");
            }
            var all = new List<Incident>(g.S.incidents);
            for (int i = 0; i < all.Count; i++) if (all[i].resolved) g.DismissIncident(all[i]);
        }

        void Expeditions()
        {
            var S = g.S;
            var list = new List<Expedition>(S.expeditions);
            for (int i = 0; i < list.Count; i++)
            {
                var e = list[i];
                if (e.state == "back" && e.report != null)
                {
                    if (!e.report.claimed)
                    {
                        if (useAds && g.RewardedBlocker("double", e.id.ToString()) == null) g.GrantRewarded("bot-" + e.id, "double", e.id.ToString());
                        Inc("exp.back"); Inc("exp.score", e.report.score); if (e.report.retreated) Inc("exp.retreats");
                        g.ClaimExpedition(e);
                    }
                    for (int d = 0; d < e.report.decisions.Count; d++)
                    {
                        var dec = e.report.decisions[d];
                        if (dec.resolved) continue;
                        int[] order;
                        switch (dec.kind)
                        {
                            case "capture": order = new[] { 0, 1, 2 }; break;
                            case "cache": order = new[] { 1, 0, 2 }; break;
                            case "rescue": order = new[] { 0, 1 }; break;
                            default: order = new[] { 0, 1 }; break;
                        }
                        for (int o = 0; o < order.Length; o++)
                        {
                            if (g.DecisionBlocker(e, d, order[o]) != null) continue;
                            string res = g.ResolveDecision(e, d, order[o]);
                            if (res == "battle") { var outc = FinishFight("capture"); if (outc != null && outc.capturedAlienId >= 0) Inc("captures"); }
                            else if (res != null && dec.kind == "capture" && order[o] == 0 && res.StartsWith("Captured")) Inc("captures");
                            if (res != null) break;
                        }
                    }
                }
                if (e.state == "done") g.DismissExpedition(e);
            }
            if (g.RoomWithFunc("expedition") == null) return;
            int guard = 0;
            while (g.ActiveExpeditions() < g.ExpeditionSlots() && guard++ < 3)
            {
                // Keep the strongest defenders at home on the day an Extinction Event is due.
                if (g.ExtinctionDue()) break;
                var squad = g.BestSquad(g.B.squadMax);
                if (squad.Count == 0) break;
                LocDef pick = null; int pickTier = 0; double pickValue = -1;
                for (int i = 0; i < WorldData.Locations.Count; i++)
                {
                    var loc = WorldData.Locations[i];
                    if (!g.LocUnlocked(loc)) continue;
                    for (int tier = 0; tier < 3; tier++)
                    {
                        var plan = g.PlanExpedition(loc.id, squad, tier, "scavenge", "balanced");
                        if (plan.blocker != null) continue;
                        if (plan.success < (skill >= 2 ? 0.65f : 0.5f)) continue;
                        double value = plan.success * (1 + loc.tier) * (g.IsHot(loc.id) ? 1.4 : 1.0) * (tier == 1 ? 1.2 : 1.0) + rng.Float() * 0.5;
                        if (value > pickValue) { pickValue = value; pick = loc; pickTier = tier; }
                    }
                }
                if (pick == null) break;
                string objective = S.aliens.Count < g.AlienCap() && g.TutorialDone ? (rng.Chance(0.5f) ? "specimens" : "scavenge") : (rng.Chance(0.3f) ? "intel" : "scavenge");
                var sent = g.SendExpedition(pick.id, squad, pickTier, objective, "balanced", Math.Min(2, (int)(g.Res("medicine") / 10)));
                if (sent == null) break;
                Inc("exp.sent");
            }
        }

        void Containment()
        {
            var loose = g.LooseAliens();
            for (int i = 0; i < loose.Count; i++)
            {
                if (g.Stock("treat") > 0 && g.GiveTreat(loose[i])) { Inc("lured"); continue; }
                var squad = g.BestSquad(g.B.squadMax);
                if (squad.Count > 0 && g.RecaptureBattle(loose[i], squad)) FinishFight("breach");
            }
        }

        BattleOutcome FinishFight(string label)
        {
            var o = g.AutoResolve(skill >= 2 ? "balanced" : "aggressive");
            if (o == null) return null;
            Inc("fights." + label);
            if (o.won) Inc("wins." + label);
            return o;
        }

        void Fights()
        {
            var S = g.S;
            var step = g.TutorialStep;
            if (step != null && step.id == "capture")
            {
                var squad = g.BestSquad(g.B.squadMax);
                if (squad.Count > 0 && g.StartBattle("tutorial", "", squad) != null) FinishFight("tutorial");
                return;
            }
            if (g.ExtinctionDue() && fightExtinctions)
            {
                var squad = g.BestSquad(g.SquadMax("extinction"));
                if (squad.Count > 0)
                {
                    var ext = g.NextExtinction();
                    int day = g.NextExtinctionDay();
                    if (g.StartBattle("extinction", "", squad) != null)
                    {
                        var o = FinishFight("extinction");
                        journal.Add("day " + S.day.survivalDay + ": extinction '" + ext.name + "' (due day " + day + ", L" + ext.level + ") " + (o != null && o.won ? "WON" : "LOST") + " in " + (o != null ? o.rounds : 0) + " rounds, squad " + squad.Count + ", power " + Math.Round(g.SquadPower(squad)));
                    }
                }
            }
            if (g.PatrolsUnlocked() && g.PatrolBlocker() == null && S.battle == null)
            {
                var squad = g.BestSquad(g.B.squadMax);
                if (squad.Count >= 2 && g.StartBattle("patrol", "", squad) != null) FinishFight("patrol");
            }
        }

        bool TryPlace(string defId)
        {
            var def = RoomData.Get(defId);
            if (def == null || g.RoomLocked(def) != null) return false;
            var fac = g.S.facility;
            for (int y = 0; y < fac.dug.Count; y++)
                for (int x = 0; x < fac.cols; x++)
                    if (g.BuildBlocker(def, x, y) == null) { if (g.StartBuild(defId, x, y) != null) { Inc("built"); return true; } }
            return false;
        }

        /// <summary>True when every existing room of this type is fully staffed or under construction (so another one would actually help).</summary>
        bool AllStaffed(string defId)
        {
            var rooms = g.S.facility.rooms;
            for (int i = 0; i < rooms.Count; i++)
                if (rooms[i].def == defId && rooms[i].state != "building" && rooms[i].staff.Count < g.SlotsOf(rooms[i])) return false;
            for (int i = 0; i < rooms.Count; i++) if (rooms[i].def == defId && rooms[i].state == "building") return false;
            return true;
        }

        bool HasSpaceFor(RoomDef def)
        {
            var fac = g.S.facility;
            for (int y = 0; y < fac.dug.Count; y++)
                for (int x = 0; x < fac.cols; x++)
                    if (g.PlaceBlocker(def, x, y) == null) return true;
            return false;
        }

        bool DigSomething()
        {
            var fac = g.S.facility;
            for (int y = 0; y <= fac.dug.Count && y < g.MaxDepth; y++)
                for (int x = 0; x < fac.cols; x++)
                    if (g.DigBlocker(x, y) == null) { if (g.StartDig(x, y)) { Inc("dug"); return true; } }
            return false;
        }

        void Construction()
        {
            var S = g.S;
            var step = g.TutorialStep;
            if (step != null)
            {
                if (step.id == "genelab" && g.RoomOfDef("genelab") == null) TryPlace("genelab");
                if (step.id == "dig") DigSomething();
                if (step.id == "contain" && g.RoomOfDef("contain") == null) { if (!TryPlace("contain")) DigSomething(); }
                if (step.id == "exphq" && g.RoomOfDef("exphq") == null) { if (!TryPlace("exphq")) DigSomething(); }
                return;
            }
            // Upgrades first: the Command Centre gates everything else.
            var cmd = g.RoomOfDef("command");
            if (cmd != null && g.UpgradeBlocker(cmd) == null) { g.StartUpgrade(cmd); Inc("upgrades"); }
            if (g.BusyCrews >= g.BuildCrews) return;

            // Emergencies, most pressing first: food, water, power, beds. Something to eat is never outbid by a
            // reactor or a bunk, and an emergency that cannot be paid for yet is saved up for: nothing on the wish
            // list (or the upgrade list) spends the scrap it is waiting for.
            string urgent = null;
            if (g.NetRate("food") < Margin && g.Res("food") < g.Cap("food") * 0.5 && AllStaffed("hydro")) urgent = "hydro";
            else if (g.NetRate("water") < Margin && g.Res("water") < g.Cap("water") * 0.5 && AllStaffed("water") && g.RoomLocked(RoomData.Get("water")) == null) urgent = "water";
            else if (g.PowerSupply() < g.PowerDemand() * 1.02f && AllStaffed("reactor")) urgent = "reactor";
            else if (S.applicants.Count > 0 && S.humans.Count >= g.PopCap()) urgent = "quarters";
            if (urgent != null)
            {
                if (g.CanAfford(RoomData.Get(urgent).cost))
                {
                    if (TryPlace(urgent)) return;
                    if (!HasSpaceFor(RoomData.Get(urgent))) { DigSomething(); return; }
                }
                else if (urgent != "quarters" && skill >= 1) return;
            }
            // Then the wish list, in order, one of each before repeats.
            var have = new Dictionary<string, int>();
            for (int i = 0; i < S.facility.rooms.Count; i++) { int v; have.TryGetValue(S.facility.rooms[i].def, out v); have[S.facility.rooms[i].def] = v + 1; }
            var want = new Dictionary<string, int>();
            for (int i = 0; i < buildOrder.Length; i++)
            {
                string id = buildOrder[i];
                int w; want.TryGetValue(id, out w); want[id] = ++w;
                int h; have.TryGetValue(id, out h);
                if (h >= w) continue;
                var def = RoomData.Get(id);
                if (def == null || g.RoomLocked(def) != null) continue;
                if (!g.CanAfford(def.cost)) break;                 // save up for the next thing on the list
                if (TryPlace(id)) return;
                if (!HasSpaceFor(def)) { DigSomething(); return; }
                break;
            }
            // Spare resources go into upgrades.
            if (skill >= 1)
                for (int i = 0; i < S.facility.rooms.Count; i++)
                {
                    var room = S.facility.rooms[i];
                    if (g.UpgradeBlocker(room) != null) continue;
                    var cost = g.UpgradeCost(room);
                    bool comfortable = true;
                    foreach (var kv in cost) if (g.Res(kv.Key) < kv.Value * 1.6) comfortable = false;
                    if (!comfortable) continue;
                    g.StartUpgrade(room); Inc("upgrades");
                    break;
                }
            for (int i = 0; i < S.facility.rooms.Count; i++)
            {
                var room = S.facility.rooms[i];
                if (!g.CanSpecialise(room)) continue;
                var def = RoomData.Get(room.def);
                if (def.specs != null && def.specs.Length > 0) g.ChooseSpec(room, def.specs[rng.Range(0, def.specs.Length)]);
            }
        }

        void Research()
        {
            int guard = 0;
            while (g.ResearchSlots() > g.CountJobs("research") && guard++ < 3)
            {
                ResearchDef pick = null;
                for (int i = 0; i < ResearchData.All.Count; i++)
                {
                    var r = ResearchData.All[i];
                    if (g.ResearchBlocker(r) != null) continue;
                    if (pick == null || r.data < pick.data) pick = r;
                }
                if (pick == null || !g.StartResearch(pick.id)) break;
                Inc("research");
            }
        }

        void Genetics()
        {
            var S = g.S;
            if (g.RoomWithFunc("mutate") == null) return;
            for (int i = 0; i < S.aliens.Count; i++)
            {
                var a = S.aliens[i];
                if (g.CountJobs("mutate") >= g.MutationSlots()) break;
                if (a.busy != "" || a.injuredUntil > S.clock) continue;
                if (a.instability > (skill >= 2 ? 45 : 70)) { if (g.Stock("stabiliser") > 0) { var p0 = g.PreviewMutation(a, "stabiliser"); if (p0.blocker == null) g.StartMutation(a, "stabiliser"); } continue; }
                foreach (var kv in new Dictionary<string, int>(S.stock))
                {
                    if (kv.Value <= 0) continue;
                    var c = GeneData.Catalyst(kv.Key);
                    if (c == null || c.id == "stabiliser") continue;
                    var p = g.PreviewMutation(a, c.id);
                    if (p.blocker != null) continue;
                    if (g.StartMutation(a, c.id) != null) { Inc("mutations.started"); break; }
                }
            }
            // Make more catalysts when DNA is piling up.
            if (g.TutorialDone && g.Res("dna") > 80)
                for (int i = 0; i < GeneData.Catalysts.Count; i++)
                {
                    var c = GeneData.Catalysts[i];
                    if (g.Stock(c.id) > 0 || g.SynthBlocker(c) != null) continue;
                    if (g.Synthesise(c.id)) { Inc("synth"); break; }
                }
            if (g.BreedingUnlocked() && g.HasAlienSpace() && g.CountJobs("breed") == 0)
            {
                for (int i = 0; i < S.aliens.Count; i++)
                    for (int k = i + 1; k < S.aliens.Count; k++)
                    {
                        var p = g.PreviewBreeding(S.aliens[i], S.aliens[k]);
                        if (p.blocker != null) continue;
                        if (g.StartBreeding(S.aliens[i], S.aliens[k]) != null) { Inc("breedings"); return; }
                    }
            }
        }

        void Training()
        {
            var S = g.S;
            if (g.RoomWithFunc("train") == null || g.CountJobs("train") >= g.TrainingSlots()) return;
            if (g.Res("vouchers") < 300) return;
            string pick = null; int lowest = 999;
            for (int i = 0; i < S.humans.Count; i++) { string r = Game.Ref(S.humans[i]); if (g.UnitReady(r) && S.humans[i].level < lowest) { lowest = S.humans[i].level; pick = r; } }
            for (int i = 0; i < S.aliens.Count; i++) { string r = Game.Ref(S.aliens[i]); if (g.UnitReady(r) && S.aliens[i].level < lowest) { lowest = S.aliens[i].level; pick = r; } }
            if (pick == null) return;
            var courses = g.Courses(pick);
            for (int i = 0; i < courses.Count; i++)
                if (courses[i].blocker == null && (courses[i].id == "xp" || (skill >= 2 && courses[i].id == "xp2"))) { if (g.StartTraining(pick, courses[i].id)) { Inc("training"); return; } }
        }

        void Crafting()
        {
            var S = g.S;
            if (g.RoomWithFunc("craft") == null || g.CountJobs("craft") >= g.CraftSlots()) return;
            if (g.Stock("net") < 2 && g.SupplyBlocker(ItemData.Supply("net")) == null) { g.StartSupply("net"); Inc("crafted"); return; }
            if (g.Stock("treat") < 1 && ItemData.Supply("treat") != null && g.SupplyBlocker(ItemData.Supply("treat")) == null) { g.StartSupply("treat"); Inc("crafted"); return; }
            int spare = 0;
            for (int i = 0; i < S.items.Count; i++) if (S.items[i].owner == "") spare++;
            if (spare >= 2) return;
            ItemDef best = null;
            for (int i = 0; i < ItemData.All.Count; i++)
            {
                var def = ItemData.All[i];
                if (g.CraftBlocker(def) != null) continue;
                bool comfortable = true;
                foreach (var kv in g.CraftCost(def.cost)) if (g.Res(kv.Key) < kv.Value * 2.5) comfortable = false;
                if (!comfortable) continue;
                if (best == null || def.tier > best.tier || (def.tier == best.tier && rng.Chance(0.3f))) best = def;
            }
            if (best != null && g.StartCraft(best.id)) Inc("crafted");
        }

        void Robots()
        {
            var S = g.S;
            if (!g.RobotsUnlocked() || S.robots.Count >= g.RobotCap() || g.CountJobs("robot") > 0) return;
            for (int i = ItemData.Robots.Count - 1; i >= 0; i--)
                if (g.RobotBuildBlocker(ItemData.Robots[i]) == null) { if (g.StartRobot(ItemData.Robots[i].id)) { Inc("robots"); return; } }
        }

        void Modules()
        {
            for (int i = 0; i < MetaData.DaveModules.Count; i++)
            {
                var m = MetaData.DaveModules[i];
                if (g.ModuleBlocker(m) != null) continue;
                bool comfortable = true;
                foreach (var kv in m.cost) if (g.Res(kv.Key) < kv.Value * 1.5) comfortable = false;
                if (comfortable && g.BuyModule(m.id)) { Inc("modules"); return; }
            }
        }

        void Trades()
        {
            var S = g.S;
            if (g.RoomWithFunc("comms") == null) return;
            for (int i = 0; i < S.trades.Count; i++)
            {
                var t = S.trades[i];
                if (g.TradeBlocker(t) != null) continue;
                if (g.Res(t.give) < g.TradePrice(t) * 3) continue;
                if (!t.isStock && g.Res(t.get) > g.Cap(t.get) * 0.6) continue;
                if (g.DoTrade(t)) { Inc("trades"); return; }
            }
        }

        // ------------------------------------------------------------------ reporting

        public string Summary()
        {
            var S = g.S;
            int lvH = 0, lvA = 0;
            for (int i = 0; i < S.humans.Count; i++) lvH += S.humans[i].level;
            for (int i = 0; i < S.aliens.Count; i++) lvA += S.aliens[i].level;
            return "day " + S.day.survivalDay
                + " | cmd " + g.CommandLevel + " rooms " + S.facility.rooms.Count + " depth " + S.facility.dug.Count
                + " | pop " + S.humans.Count + "/" + g.PopCap() + " (avgL " + (S.humans.Count > 0 ? (lvH / (float)S.humans.Count).ToString("0.0") : "-") + ")"
                + " aliens " + S.aliens.Count + "/" + g.AlienCap() + " (avgL " + (S.aliens.Count > 0 ? (lvA / (float)S.aliens.Count).ToString("0.0") : "-") + ")"
                + " robots " + S.robots.Count
                + " | research " + S.research.done.Count + " genes " + S.codex.genes.Count + " species " + S.codex.species.Count
                + " | morale " + Math.Round(g.FacilityMorale())
                + " | food " + Fmt.Num(g.Res("food")) + " water " + Fmt.Num(g.Res("water")) + " scrap " + Fmt.Num(g.Res("scrap")) + " mat " + Fmt.Num(g.Res("materials"))
                + " data " + Fmt.Num(g.Res("data")) + " dna " + Fmt.Num(g.Res("dna")) + " vch " + Fmt.Num(g.Res("vouchers")) + " circ " + Fmt.Num(g.Res("circuits"))
                + " | ext " + S.day.extinctionsSurvived + "W/" + S.day.extinctionsFailed + "L score " + g.Score();
        }
    }
}
