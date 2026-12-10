using System;
using System.Collections.Generic;

namespace Area69
{
    public sealed class ExpPlan
    {
        public string blocker;
        public double seconds;
        public int food, water, level;
        public float success;           // 0..1 rough estimate
        public float squadPower, enemyPower;
        public List<string> warnings = new List<string>();
    }

    public sealed partial class Game
    {
        public static readonly string[] ExpObjectives = { "scavenge", "specimens", "intel", "hunt" };
        public static readonly string[] ExpRisks = { "cautious", "balanced", "reckless" };

        public static string ObjectiveName(string o)
        {
            switch (o)
            {
                case "specimens": return "Specimen Hunt";
                case "intel": return "Gather Intel";
                case "hunt": return "Search & Destroy";
                default: return "Scavenge";
            }
        }

        public static string ObjectiveDesc(string o)
        {
            switch (o)
            {
                case "specimens": return "Twice the chance of finding a specimen. Less ordinary loot.";
                case "intel": return "Much more Research Data and Alien DNA. Less of everything else.";
                case "hunt": return "More fights, more experience, more ammunition and circuitry.";
                default: return "Bring back as much as the squad can carry.";
            }
        }

        // ------------------------------------------------------------------ availability

        public int ExpeditionSlots() { return HasRoom("exphq") ? B.expMaxActive + (int)Mod("slots.exp") : 0; }

        public int ActiveExpeditions()
        {
            int n = 0;
            for (int i = 0; i < S.expeditions.Count; i++) if (S.expeditions[i].state == "out") n++;
            return n;
        }

        public int MapTier()
        {
            int t = 1;
            for (int i = 2; i <= 5; i++) if (HasFeat("maptier" + i)) t = i; else break;
            return t;
        }

        public bool LocUnlocked(LocDef loc) { return loc != null && loc.tier <= MapTier(); }

        public bool IsHot(string locId) { return S.daily.hotLocs.Contains(locId); }

        public int LocLevel(LocDef loc, int tier, string risk)
        {
            float r = risk == "cautious" ? 0.75f : (risk == "reckless" ? 1.3f : 1f);
            return Math.Max(1, (int)Math.Round(loc.danger * r) + tier + (int)Mod("enemy.level"));
        }

        float SquadSum(List<string> squad, string key)
        {
            float v = 0;
            for (int i = 0; i < squad.Count; i++) v += StatsOf(squad[i]).Get(key);
            return v;
        }

        float SquadMaxOf(List<string> squad, string key)
        {
            float v = 0;
            for (int i = 0; i < squad.Count; i++) v = Math.Max(v, StatsOf(squad[i]).Get(key));
            return v;
        }

        /// <summary>What an expedition would take and face, and why it cannot leave (blocker null = it can). Read-only.</summary>
        public ExpPlan PlanExpedition(string locId, List<string> squad, int tier, string objective, string risk)
        {
            var p = new ExpPlan();
            var loc = WorldData.Loc(locId);
            tier = Math.Max(0, Math.Min(2, tier));
            if (loc == null) { p.blocker = "Unknown location."; return p; }
            squad = squad ?? new List<string>();
            double baseSec = loc.secs[tier] * (risk == "cautious" ? 1.1 : (risk == "reckless" ? 0.9 : 1.0));
            p.seconds = Duration(baseSec / (1.0 + Mod("exp.speed") + SquadSum(squad, "exp.speed")), null) / 1000.0;
            int eaters = 0;
            for (int i = 0; i < squad.Count; i++) if (!squad[i].StartsWith("r")) eaters++;
            // "supplies" is a reduction (e.g. −0.25 for a quartermaster): the best one in the squad sets the ration, hence Min.
            float sup = 0; for (int i = 0; i < squad.Count; i++) sup = Math.Min(sup, StatsOf(squad[i]).Get("supplies"));
            double supplyMult = Math.Max(0.4, 1.0 + sup);
            p.food = (int)Math.Ceiling(eaters * loc.secs[tier] / 60.0 * 0.12 * supplyMult);
            p.water = p.food;
            p.level = LocLevel(loc, tier, risk);

            p.squadPower = SquadPower(squad);
            int foes = Math.Max(2, Math.Min(4, squad.Count));
            float ep = 0;
            for (int i = 0; i < foes && loc.enemies.Length > 0; i++)
            {
                var e = EnemyFighter(loc.enemies[i % loc.enemies.Length], p.level);
                if (e != null) ep += (float)Math.Round(e.atk * 2.2f + e.def * 1.2f + e.maxHp * 0.22f + e.spd * 0.8f);
            }
            p.enemyPower = ep;
            float ratio = ep <= 0 ? 2f : p.squadPower / ep;
            p.success = Math.Max(0.03f, Math.Min(0.98f, 0.5f + (ratio - 1f) * 0.6f + Mod("exp.safety")));

            if (loc.hazard != "" && squad.Count > 0)
            {
                string key = WorldData.HazardResist(loc.hazard);
                string hn; WorldData.HazardNames.TryGetValue(loc.hazard, out hn);
                bool proof = SquadMaxOf(squad, "hazardproof") > 0;
                if (!proof && key != "")
                {
                    int exposed = 0;
                    for (int i = 0; i < squad.Count; i++) if (StatsOf(squad[i]).Get(key) < 0.4f && !(squad[i].StartsWith("r") && (loc.hazard == "rad" || loc.hazard == "tox"))) exposed++;
                    if (exposed > 0) p.warnings.Add((hn ?? "Hazard") + ": " + exposed + " of the squad " + (exposed == 1 ? "has" : "have") + " no protection.");
                }
                else if (!proof) p.warnings.Add((hn ?? "Hazard") + ": expect company.");
            }
            if (ratio < 0.7f && squad.Count > 0) p.warnings.Add("The squad is badly outmatched here.");
            if (IsHot(locId)) p.warnings.Add("Opportunity: +50% loot here today.");

            if (!HasRoom("exphq")) p.blocker = "Build an Expedition Headquarters.";
            else if (!LocUnlocked(loc)) p.blocker = "This region hasn't been scouted. Research Exploration.";
            else if (ActiveExpeditions() >= ExpeditionSlots()) p.blocker = "All expedition teams are already out.";
            else if (squad.Count == 0) p.blocker = "Choose a squad.";
            else if (squad.Count > B.squadMax) p.blocker = "A squad is at most " + B.squadMax + ".";
            else if (ExtinctionOverdue()) p.blocker = "The facility is under siege. Deal with the Extinction Event first.";
            else
            {
                for (int i = 0; i < squad.Count && p.blocker == null; i++) if (!UnitReady(squad[i])) p.blocker = UnitName(squad[i]) + " isn't available.";
                if (p.blocker == null && (Res("food") < p.food || Res("water") < p.water)) p.blocker = "Not enough supplies: needs " + p.food + " food and " + p.water + " water.";
            }
            return p;
        }

        public Expedition SendExpedition(string locId, List<string> squad, int tier, string objective, string risk, int meds = 0, string strategy = "balanced")
        {
            tier = Math.Max(0, Math.Min(2, tier));
            if (Array.IndexOf(ExpObjectives, objective) < 0) objective = "scavenge";
            if (Array.IndexOf(ExpRisks, risk) < 0) risk = "balanced";
            var p = PlanExpedition(locId, squad, tier, objective, risk);
            if (p.blocker != null) { Toast(p.blocker, "bad"); return null; }
            var loc = WorldData.Loc(locId);
            Lose("food", p.food); Lose("water", p.water);
            meds = Math.Max(0, Math.Min(Math.Min(meds, squad.Count), (int)Res("medicine")));
            Lose("medicine", meds);
            var e = new Expedition
            {
                id = NewId(), loc = locId, squad = new List<string>(squad), start = S.clock, end = S.clock + (long)(p.seconds * 1000), tier = tier,
                objective = objective, risk = risk, strategy = strategy, food = p.food, water = p.water, meds = meds, seed = R.NextU(), hot = IsHot(locId),
            };
            S.expeditions.Add(e);
            for (int i = 0; i < squad.Count; i++)
            {
                // Everyone keeps their post: it simply stands empty until they are back.
                SetBusy(squad[i], "exp:" + e.id);
            }
            AddStat("exp.sent");
            AddLog("info", "An expedition has set out for " + loc.name + ".");
            Dave("expedition_sent", "loc", loc.name);
            Sfx("expedition_go");
            return e;
        }

        public Expedition ExpeditionById(int id)
        {
            for (int i = 0; i < S.expeditions.Count; i++) if (S.expeditions[i].id == id) return S.expeditions[i];
            return null;
        }

        public float Progress(Expedition e)
        {
            if (e.state != "out" || e.end <= e.start) return 1f;
            return Math.Max(0f, Math.Min(1f, (S.clock - e.start) / (float)(e.end - e.start)));
        }

        // ------------------------------------------------------------------ resolution

        void ResolveDueExpeditions()
        {
            for (int guard = 0; guard < 50; guard++)
            {
                Expedition next = null;
                for (int i = 0; i < S.expeditions.Count; i++)
                {
                    var e = S.expeditions[i];
                    if (e.state != "out" || e.end > S.clock) continue;
                    if (next == null || e.end < next.end) next = e;
                }
                if (next == null) break;
                ResolveExpedition(next);
            }
        }

        static readonly Dictionary<string, double> lootValue = new Dictionary<string, double>
        {
            { "food", 1.0 }, { "water", 1.0 }, { "scrap", 1.0 }, { "materials", 0.8 }, { "vouchers", 1.6 },
            { "data", 0.5 }, { "dna", 0.45 }, { "biomass", 0.6 }, { "circuits", 0.12 }, { "medicine", 0.16 }, { "ammo", 0.2 },
        };

        void ResolveExpedition(Expedition e)
        {
            var loc = WorldData.Loc(e.loc);
            // Second leg of a delayed return: everything was decided the first time round.
            if (e.delayed && e.report != null) { CompleteReturn(e, loc); return; }
            var rep = new ExpReport();
            e.report = rep;
            e.state = "back";
            var rng = new Rng(e.seed);
            var squad = new List<string>();
            for (int i = 0; i < e.squad.Count; i++) if (UnitExists(e.squad[i])) squad.Add(e.squad[i]);
            if (loc == null || squad.Count == 0) { rep.headline = "Nobody came back because nobody went."; FreeSquad(e); return; }

            // A recalled squad only made part of the trip: everything that scales with time out scales with that share.
            float share = e.recalled ? Math.Max(0.02f, Math.Min(1f, e.recallShare)) : 1f;
            double minutes = loc.secs[e.tier] / 60.0 * share;
            int level = LocLevel(loc, e.tier, e.risk);
            var hp = new Dictionary<string, float>();
            for (int i = 0; i < squad.Count; i++) hp[squad[i]] = 1f;
            float detect = SquadSum(squad, "detect") * (1f + Mod("exp.scout"));     // drone hangars and scout drones sharpen everyone's eyes
            float lootMult = 1f, xpMult = 1f;

            // --- environmental hazard
            if (loc.hazard != "")
            {
                string key = WorldData.HazardResist(loc.hazard);
                string hn; WorldData.HazardNames.TryGetValue(loc.hazard, out hn);
                if (SquadMaxOf(squad, "hazardproof") > 0) rep.lines.Add("The squad's survivalist read the terrain and steered everyone clear of the " + (hn ?? "hazard").ToLowerInvariant() + ".");
                else if (key != "")
                {
                    float sev = 0.2f * share * (1f + (loc.hazard == "rad" ? Mod("hazard.rad") : 0f)) * (e.risk == "cautious" ? 0.7f : (e.risk == "reckless" ? 1.2f : 1f));
                    float gen = (loc.hazard == "rad" || loc.hazard == "tox") ? Mod("hazard.resist") : 0f;
                    string worst = null; float worstHit = 0;
                    for (int i = 0; i < squad.Count; i++)
                    {
                        if (squad[i].StartsWith("r") && (loc.hazard == "rad" || loc.hazard == "tox")) continue;      // machines don't breathe
                        float res = Math.Min(1f, StatsOf(squad[i]).Get(key) + gen);
                        float hit = sev * (1f - res);
                        hp[squad[i]] = Math.Max(0.25f, hp[squad[i]] - hit);
                        if (hit > worstHit) { worstHit = hit; worst = squad[i]; }
                    }
                    if (worst != null && worstHit > 0.08f) rep.lines.Add((hn ?? "The hazard") + " took its toll. " + First(UnitName(worst)) + " got the worst of it.");
                }
            }

            // --- encounters, fought with the real battle engine
            int encounters = 1 + e.tier + (e.objective == "hunt" ? 1 : 0) + (loc.hazard == "open" && detect < 6 ? 1 : 0);
            if (e.risk == "cautious" && encounters > 1 && rng.Chance(0.5f)) encounters--;
            // Stealth: a quiet squad can slip past one encounter; a loud one attracts an extra.
            float stealth = SquadSum(squad, "stealth") / Math.Max(1, squad.Count);
            if (stealth > 0 && encounters > 1) { if (rng.Chance(Math.Min(0.5f, stealth * 0.05f))) { encounters--; rep.lines.Add("The squad slipped past something large without being noticed."); } }
            else if (stealth < 0) { if (rng.Chance(Math.Min(0.5f, -stealth * 0.05f))) { encounters++; rep.lines.Add("The squad was not quiet. Something came to see what the noise was."); } }
            if (e.recalled) encounters = (int)Math.Floor(encounters * share);      // only the trouble they had already reached
            bool ambushProof = SquadMaxOf(squad, "ambushproof") > 0;
            bool routed = false;
            int totalKills = 0;
            for (int n = 0; n < encounters && !routed; n++)
            {
                if (n == 0 && ambushProof && rng.Chance(0.6f)) { rep.lines.Add("The scouts spotted an ambush early and the squad walked round it."); continue; }
                var b = new Battle(rng.NextU()) { kind = "expedition", doctrine = e.strategy, hazard = loc.hazard };
                int alive = 0;
                for (int i = 0; i < squad.Count; i++)
                {
                    if (hp[squad[i]] <= 0.01f) continue;
                    var f = ToFighter(squad[i]);
                    f.hp = f.maxHp * hp[squad[i]];
                    b.Add(f); alive++;
                }
                if (alive == 0) { routed = true; break; }
                int count = Math.Max(2, Math.Min(4, alive + rng.Range(-1, 2)));
                var names = new List<string>();
                for (int i = 0; i < count && loc.enemies.Length > 0; i++)
                {
                    var foe = EnemyFighter(loc.enemies[rng.Range(0, loc.enemies.Length)], level);
                    if (foe == null) continue;
                    b.Add(foe);
                    if (!names.Contains(foe.name)) names.Add(foe.name);
                }
                EnsureFrontRow(b, 0); EnsureFrontRow(b, 1);
                ApplySquadAuras(b);
                b.Begin();
                b.Run(true);
                NoteEnemiesMet(b);
                rep.fights++;
                Fighter star = null;
                for (int i = 0; i < b.units.Count; i++)
                {
                    var f = b.units[i];
                    if (f.side != 0 || f.refId == "") continue;
                    hp[f.refId] = f.HpFrac;
                    totalKills += f.kills;
                    var hh = HumanRef(f.refId); if (hh != null) { hh.kills += f.kills; hh.battles++; }
                    var aa = AlienRef(f.refId); if (aa != null) { aa.kills += f.kills; aa.battles++; }
                    var rr = RobotRef(f.refId); if (rr != null) { rr.kills += f.kills; rr.battles++; }
                    if (star == null || f.kills > star.kills || (f.kills == star.kills && f.dealt > star.dealt)) star = f;
                }
                string who = names.Count == 0 ? "something" : (names.Count == 1 ? Fmt.Plural(count, names[0]) : names[0] + " and friends");
                if (b.winner == 0)
                {
                    rep.wins++;
                    rep.lines.Add("Ran into " + who + ". " + (star != null && star.kills > 0 ? star.name + " dealt with " + (star.kills > 1 ? star.kills + " of them" : "one personally") + "." : "They were seen off."));
                    if (loc.faction == "ai" || loc.faction == "aliens" || loc.faction == "humans") ChangeRep(loc.faction, -1);
                    lootMult += 0.08f * b.lootBonus;
                }
                else
                {
                    routed = true;
                    rep.retreated = true;
                    // Out of rounds is still an early trip home, but nobody "came off worse".
                    if (b.timedOut && !b.withdrew) rep.lines.Add("Ran into " + who + ". Neither side could finish it, so the squad broke off and headed home early.");
                    else rep.lines.Add("Ran into " + who + " and came off worse. The squad grabbed what it could and legged it.");
                }
            }
            AddStat("kills", totalKills);
            AddStat("battles", rep.fights); AddStat("battles.won", rep.wins);

            // --- story beats
            var human = new List<string>(); var alien = new List<string>(); var robot = new List<string>();
            for (int i = 0; i < squad.Count; i++) { if (squad[i].StartsWith("h")) human.Add(squad[i]); else if (squad[i].StartsWith("a")) alien.Add(squad[i]); else robot.Add(squad[i]); }
            var pool = new List<ExpStoryDef>();
            var stories = ContentRegistry.Stories;
            for (int i = 0; i < stories.Count; i++)
            {
                var st = stories[i];
                if (st.where != "any" && st.where != loc.biome && st.where != loc.faction) continue;
                if (st.needs.IndexOf('h') >= 0 && human.Count == 0) continue;
                if (st.needs.IndexOf('a') >= 0 && alien.Count == 0) continue;
                if (st.needs.IndexOf('r') >= 0 && robot.Count == 0) continue;
                pool.Add(st);
            }
            int beats = Math.Min(pool.Count, 1 + e.tier);
            if (e.recalled) beats = (int)Math.Floor(beats * share);
            double bonusData = 0, bonusDna = 0;
            long lateMs = 0;
            long tripMs = Math.Max(0, e.end - e.start);
            for (int n = 0; n < beats; n++)
            {
                int k = rng.Range(0, pool.Count);
                var st = pool[k]; pool.RemoveAt(k);
                var vars = new Dictionary<string, string> { { "loc", loc.name } };
                if (human.Count > 0) vars["h"] = First(UnitName(human[rng.Range(0, human.Count)]));
                if (alien.Count > 0) vars["a"] = UnitName(alien[rng.Range(0, alien.Count)]);
                if (robot.Count > 0) vars["r"] = UnitName(robot[rng.Range(0, robot.Count)]);
                rep.lines.Add(Fmt.Fill(st.text, vars));
                switch (st.effect)
                {
                    case "loot+": lootMult += 0.15f; break;
                    case "loot-": lootMult -= 0.10f; break;
                    case "xp": xpMult += 0.2f; break;
                    case "hurt": { string u = squad[rng.Range(0, squad.Count)]; hp[u] = Math.Max(0.1f, hp[u] - 0.15f); break; }
                    // A detour: the squad gets home late (15% of the trip per mishap, between half a minute and half an hour).
                    case "time+": if (!e.recalled) lateMs += Math.Max(30000L, Math.Min(30 * 60000L, (long)(tripMs * 0.15))); break;
                    case "data": bonusData += 10 + level * 2; break;
                    case "dna": bonusDna += 8 + level * 2; break;
                    case "morale": for (int i = 0; i < human.Count; i++) { var hh = HumanRef(human[i]); if (hh != null) hh.morale = Math.Min(100, hh.morale + 4); } break;
                }
            }

            // --- score & loot
            float safety = Mod("exp.safety") + SquadSum(squad, "safety") / Math.Max(1, squad.Count);
            int score = 55 + rep.wins * 15 - (rep.retreated ? 35 : 0) + (int)Math.Min(15, detect) + (int)(safety * 20);
            float avgHp = 0; foreach (var kv in hp) avgHp += kv.Value; avgHp /= hp.Count;
            score += (int)((avgHp - 0.6f) * 25);
            rep.score = Math.Max(5, Math.Min(100, score));

            double points = 14.0 * Math.Pow(minutes, 0.8) * (1.0 + 0.35 * (loc.tier - 1)) * B.expLootScale;
            double mult = (0.5 + rep.score / 100.0) * Math.Max(0.3, lootMult) * (1.0 + Mod("exp.loot") + SquadSum(squad, "loot") + SquadSum(squad, "exp.loot") + SquadSum(squad, "gather") * 0.012);
            mult *= e.risk == "cautious" ? 0.8 : (e.risk == "reckless" ? 1.3 : 1.0);
            if (e.hot) mult *= 1.5;
            if (rep.retreated) mult *= 0.5;
            float wsum = 0; foreach (var kv in loc.loot) wsum += kv.Value;
            foreach (var kv in loc.loot)
            {
                double v; if (!lootValue.TryGetValue(kv.Key, out v)) v = 0.5;
                double amt = points * mult * (kv.Value / Math.Max(0.01f, wsum)) * v;
                bool science = kv.Key == "data" || kv.Key == "dna";
                bool war = kv.Key == "ammo" || kv.Key == "circuits";
                if (e.objective == "intel") amt *= science ? 1.9 : 0.5;
                else if (e.objective == "specimens") amt *= 0.6;
                else if (e.objective == "hunt") amt *= war ? 1.7 : 0.8;
                amt *= 1.0 + Mod("exp." + kv.Key) + SquadSum(squad, "exp." + kv.Key);
                amt *= rng.Range(0.85f, 1.15f);
                if (amt >= 1) rep.loot[kv.Key] = Math.Round(amt);
            }
            if (bonusData > 0) rep.loot["data"] = (rep.loot.ContainsKey("data") ? rep.loot["data"] : 0) + Math.Round(bonusData);
            if (bonusDna > 0) rep.loot["dna"] = (rep.loot.ContainsKey("dna") ? rep.loot["dna"] : 0) + Math.Round(bonusDna);
            float sciData = SquadSum(squad, "exp.data");
            if (sciData > 0 && !rep.loot.ContainsKey("data")) rep.loot["data"] = Math.Round(points * mult * 0.1 * sciData);

            // --- finds: catalysts, supplies, equipment
            if (!rep.retreated)
            {
                for (int i = 0; i < loc.stock.Length; i++)
                    if (rng.Chance((0.14f + 0.1f * e.tier + detect * 0.004f) * share))
                    {
                        int cur; rep.stock.TryGetValue(loc.stock[i], out cur);
                        rep.stock[loc.stock[i]] = cur + 1;
                    }
                float itemChance = ((e.tier == 0 ? 0.08f : (e.tier == 1 ? 0.25f : 0.5f)) + SquadSum(squad, "exp.item")) * share;
                if (rng.Chance(itemChance))
                {
                    var poolItems = new List<ItemDef>();
                    for (int i = 0; i < ItemData.All.Count; i++) if (ItemData.All[i].tier <= Math.Max(1, (loc.tier + 1) / 2 + e.tier / 2 + 1)) poolItems.Add(ItemData.All[i]);
                    if (poolItems.Count > 0)
                    {
                        int rarity = 0;
                        while (rarity < 4 && rng.Chance(0.22f + loc.tier * 0.03f + e.tier * 0.04f)) rarity++;
                        rep.itemDefs.Add(poolItems[rng.Range(0, poolItems.Count)].id);
                        rep.itemRarity.Add(rarity);
                    }
                }
            }

            // --- decisions waiting for the director
            if (!rep.retreated) GenerateDecisions(e, loc, rep, rng, squad, detect, level, share);

            // --- experience, injuries, counters (applied now so the squad is immediately usable)
            int medsLeft = e.meds;
            for (int i = 0; i < squad.Count; i++)
            {
                string u = squad[i];
                int xp = (int)Math.Round(minutes * B.expXpPerMinute * (1.0 + rep.fights * 0.25) * xpMult * (0.6 + level * 0.08) * (rep.retreated ? 0.6 : 1.0)) + (int)Math.Round(6 * share);
                rep.xp[u] = xp;
                GiveXp(u, xp, true);
                var hh = HumanRef(u); if (hh != null) { hh.expeditions++; hh.hp = Math.Max(10, hp[u] * 100); Remember(hh, "Went to " + loc.name + "."); }
                var aa = AlienRef(u); if (aa != null) { aa.expeditions++; aa.hp = Math.Max(10, hp[u] * 100); }
                var rr = RobotRef(u); if (rr != null) { rr.expeditions++; rr.hp = Math.Max(10, hp[u] * 100); rr.glitch = Math.Min(100, rr.glitch + 6); }
                if (hp[u] <= 0.01f)
                {
                    double mins = (10 + level * 3) * Math.Max(0.3, 1.0 - safety) * (Hardcore ? 2 : 1);
                    if (medsLeft > 0) { mins *= 0.5; medsLeft--; }
                    rep.hurt[u] = (int)Math.Round(mins);
                }
            }
            Gain("medicine", medsLeft, true);        // unused medkits come home
            rep.headline = rep.retreated ? "They came back. Most of them. Quickly." : (rep.score >= 85 ? "A triumph, by local standards." : (rep.score >= 60 ? "Mission accomplished." : "Could have gone worse."));
            if (e.recalled && !rep.retreated)
            {
                rep.headline = "Recalled early. They brought back what they had.";
                rep.lines.Insert(0, "The squad was called home with about " + Fmt.Pct(share) + " of the trip behind it. Everything found up to that point came back with them.");
            }
            if (lateMs > 0)
            {
                // Held up on the way back. The outcome is settled, but nobody is home (or free) until the new time.
                e.state = "out";
                e.delayed = true;
                e.end = S.clock + Math.Min(lateMs, 60 * 60000L);
                return;
            }
            CompleteReturn(e, loc);
        }

        /// <summary>The squad walks back through the blast door: frees everyone, applies injuries, files the report.</summary>
        void CompleteReturn(Expedition e, LocDef loc)
        {
            var rep = e.report;
            e.state = "back";
            e.delayed = false;
            FreeSquad(e);
            foreach (var kv in rep.hurt) Injure(kv.Key, kv.Value);
            if (loc == null) return;

            // A squad called back before the halfway mark never really got there: it is not a visit and not a
            // completed expedition (so recalling at once is no shortcut to either), just people coming home.
            if (!e.recalled || e.recallShare >= 0.5f)
            {
                int visits; S.locVisits.TryGetValue(e.loc, out visits);
                S.locVisits[e.loc] = visits + 1;
                AddStat("exp.done");
            }
            AddLog(rep.retreated ? "bad" : "good", "The expedition to " + loc.name + " has returned. " + rep.headline);
            if (!quiet)
            {
                Dave(rep.retreated ? "expedition_back_bad" : "expedition_back_good", "loc", loc.name);
                Toast("Expedition returned from " + loc.name + ".", rep.retreated ? "bad" : "good");
                Sfx("expedition_back");
            }
            Emit("notifydone", "expedition", e.loc);
            CheckAmbitions();
        }

        void FreeSquad(Expedition e)
        {
            for (int i = 0; i < e.squad.Count; i++) if (UnitBusy(e.squad[i]) == "exp:" + e.id) SetBusy(e.squad[i], "");
            if (Mod("auto.assign") > 0) AutoAssign();
        }

        /// <summary>share: how much of the planned trip was made (1 unless the squad was recalled): every chance of a find scales with it.</summary>
        void GenerateDecisions(Expedition e, LocDef loc, ExpReport rep, Rng rng, List<string> squad, float detect, int level, float share)
        {
            // A specimen sighting.
            if (loc.specimens.Count > 0)
            {
                float chance = (0.2f + (e.objective == "specimens" ? 0.3f : 0f) + detect * 0.008f) * (e.tier == 0 ? 0.7f : 1f) * (1f + Mod("exp.specimen"));
                if (!TutorialDone) chance = 0;
                if (rng.Chance(Math.Min(0.92f, chance) * share))
                {
                    var ids = new List<string>(); var w = new List<float>();
                    foreach (var kv in loc.specimens)
                    {
                        var sp = SpeciesData.Get(kv.Key);
                        if (sp == null) continue;
                        ids.Add(kv.Key);
                        w.Add(kv.Value * (sp.rarity >= 1 ? 1f + Mod("exp.rare") : 1f));
                    }
                    if (ids.Count > 0)
                    {
                        var sp = SpeciesData.Get(ids[rng.Weighted(w)]);
                        var d = new ExpDecision { kind = "capture", arg = sp.id, seed = rng.NextU() };
                        d.text = "The squad has cornered a wild specimen: " + sp.name + ". " + sp.tagline;
                        d.options.Add("Throw a Containment Net"); d.options.Add("Wrestle it into the van"); d.options.Add("Take a sample and leave");
                        rep.decisions.Add(d);
                    }
                }
            }
            // A locked cache.
            if (rng.Chance((0.12f + 0.09f * e.tier) * share))
            {
                var d = new ExpDecision { kind = "cache", seed = rng.NextU(), arg = level.ToString() };
                d.text = "The squad dragged home a locked government strongbox marked 'NOT TO BE OPENED BY ANYONE, ESPECIALLY YOU'.";
                d.options.Add("Force it (Strength)"); d.options.Add("Pick the lock (Technical)"); d.options.Add("Sell it unopened");
                rep.decisions.Add(d);
            }
            // A survivor.
            if (rep.decisions.Count < 2 && TutorialDone && rng.Chance((0.03f + 0.025f * e.tier + (loc.faction == "humans" ? 0.03f : 0f)) * share))
            {
                var d = new ExpDecision { kind = "rescue", seed = rng.NextU() };
                d.text = "A survivor followed the squad home and is asking, politely, if there's room for one more.";
                d.options.Add("Take them in"); d.options.Add("Give them supplies and directions");
                rep.decisions.Add(d);
            }
            // A curio.
            if (rep.decisions.Count < 2 && rng.Chance((0.08f + (e.objective == "intel" ? 0.12f : 0f)) * share))
            {
                var d = new ExpDecision { kind = "relic", seed = rng.NextU(), arg = level.ToString() };
                d.text = "Among the haul is an object nobody can identify. It is warm, it hums, and it has a serial number.";
                d.options.Add("Hand it to the scientists"); d.options.Add("Sell it to a passing trader");
                rep.decisions.Add(d);
            }
        }

        // ------------------------------------------------------------------ claiming & decisions

        /// <summary>Collects the haul from a returned expedition.</summary>
        public bool ClaimExpedition(Expedition e)
        {
            if (e == null || e.state != "back" || e.report == null || e.report.claimed) return false;
            var rep = e.report;
            Grant(rep.loot, true);
            foreach (var kv in rep.stock) AddStock(kv.Key, kv.Value);
            var rng = new Rng(Rng.Mix(e.seed, 99));
            for (int i = 0; i < rep.itemDefs.Count; i++) AddItem(rep.itemDefs[i], i < rep.itemRarity.Count ? rep.itemRarity[i] : 0, rng);
            rep.claimed = true;
            AddStat("exp.claimed");
            Sfx("collect_big");
            Emit("haptic", "medium");
            CloseIfDone(e);
            return true;
        }

        void CloseIfDone(Expedition e)
        {
            if (e.report == null || !e.report.claimed) return;
            for (int i = 0; i < e.report.decisions.Count; i++) if (!e.report.decisions[i].resolved) return;
            e.state = "done";
        }

        /// <summary>Removes a finished expedition from the list (after the report has been read).</summary>
        public void DismissExpedition(Expedition e)
        {
            if (e != null && e.state == "done") S.expeditions.Remove(e);
        }

        ExpDecision FindDecision(string arg)
        {
            var parts = (arg ?? "").Split(':');
            if (parts.Length < 2) return null;
            var e = ExpeditionById(ParseInt(parts[0]));
            int idx = ParseInt(parts[1]);
            if (e == null || e.report == null || idx < 0 || idx >= e.report.decisions.Count) return null;
            return e.report.decisions[idx];
        }

        int DecisionLevel(string arg)
        {
            var parts = (arg ?? "").Split(':');
            var e = parts.Length > 0 ? ExpeditionById(ParseInt(parts[0])) : null;
            var loc = e != null ? WorldData.Loc(e.loc) : null;
            return loc == null ? 1 : Math.Max(1, (int)Math.Round(loc.danger * 0.6f));
        }

        // What each expedition decision pays. ResolveDecision pays from these and DecisionHint quotes them.
        static double SampleDna(SpeciesDef sp) { return 15 + (sp != null ? sp.rarity * 15 : 0); }
        static double CacheSale(int lvl) { return 60 + lvl * 25; }
        static int CacheNeed(int lvl) { return 9 + Math.Min(6, lvl / 3); }
        static double CacheMaterials(int lvl) { return 40 + lvl * 12; }
        static double CacheScrap(int lvl) { return 20 + lvl * 5; }
        static double RelicData(int lvl) { return 40 + lvl * 14; }
        static double RelicSale(int lvl) { return 120 + lvl * 40; }
        const double RescueGiftFood = 20;

        /// <summary>Who would have a go at a locked strongbox: the best available person at the attribute, and their score.</summary>
        Human CacheOpener(Attr attr, out float score)
        {
            Human best = null; score = -1;
            for (int i = 0; i < S.humans.Count; i++) { float v = EffectiveAttr(S.humans[i], attr); if (IsHumanAvailable(S.humans[i]) && v > score) { score = v; best = S.humans[i]; } }
            if (best == null) { best = S.humans.Count > 0 ? S.humans[0] : null; score = best != null ? EffectiveAttr(best, attr) : 3; }
            return best;
        }

        /// <summary>
        /// Chance that a capture fight which was not won still brings the specimen home, from the number of
        /// times it was netted during the battle (Battle.captureBonus). Nothing without a net.
        /// </summary>
        public static float CaptureAfterLossChance(int netsLanded)
        {
            return netsLanded <= 0 ? 0f : Math.Min(0.75f, 0.30f * netsLanded);
        }

        public float NetChance(string speciesId, List<string> squad)
        {
            var sp = SpeciesData.Get(speciesId);
            float c = 0.85f - (sp != null ? sp.rarity * 0.08f : 0f);
            if (squad != null) c += SquadSum(squad, "capture") + SquadSum(squad, "handler") * 0.1f;
            return Math.Max(0.2f, Math.Min(0.98f, c));
        }

        /// <summary>Why a decision option cannot be taken right now (null = fine).</summary>
        public string DecisionBlocker(Expedition e, int idx, int option)
        {
            if (e == null || e.report == null || idx < 0 || idx >= e.report.decisions.Count) return "Unknown decision.";
            if (e.state == "out") return "The squad isn't back yet.";     // a delayed return already has its report
            var d = e.report.decisions[idx];
            if (d.resolved) return "Already decided.";
            // The wrestling match for this specimen is still on (the Director stepped away from it): the fight decides.
            if (S.battle != null && S.battle.kind == "capture" && S.battle.arg == e.id + ":" + idx) return "The squad is still wrestling it. Finish the fight first.";
            if (d.kind == "capture" && option < 2)
            {
                if (!HasAlienSpace()) return "No space in containment.";
                if (option == 0 && Stock("net") <= 0) return "No Containment Nets in stock.";
                if (option == 1) { bool any = false; for (int i = 0; i < e.squad.Count; i++) if (UnitReady(e.squad[i])) any = true; if (!any) return "Nobody from the squad is fit to wrestle anything."; }
            }
            if (d.kind == "rescue" && option == 0 && S.humans.Count >= PopCap()) return "No free beds.";
            return null;
        }

        /// <summary>
        /// Takes a decision from an expedition report. Returns the outcome text, or "battle" when it
        /// has started an interactive fight (the decision then resolves when the battle finishes).
        /// </summary>
        public string ResolveDecision(Expedition e, int idx, int option)
        {
            string why = DecisionBlocker(e, idx, option);
            if (why != null) { Toast(why, "bad"); return null; }
            var d = e.report.decisions[idx];
            var rng = new Rng(d.seed);
            var loc = WorldData.Loc(e.loc);
            string text = "";
            switch (d.kind)
            {
                case "capture":
                {
                    var sp = SpeciesData.Get(d.arg);
                    if (option == 0)
                    {
                        AddStock("net", -1);
                        if (rng.Chance(NetChance(d.arg, e.squad))) text = CaptureSpecimen(d.arg, DecisionLevel(e.id + ":" + idx), loc != null ? loc.name : "the wasteland", new Rng(d.seed ^ 0x5bd1e995u));
                        else { text = "The net landed perfectly. On the squad. " + (sp != null ? sp.name : "It") + " left, laughing."; Dave("capture_fail", "species", sp != null ? sp.name : "It"); AddStat("captures.failed"); }
                    }
                    else if (option == 1)
                    {
                        var squad = new List<string>();
                        for (int i = 0; i < e.squad.Count; i++) if (UnitReady(e.squad[i])) squad.Add(e.squad[i]);
                        if (StartBattle("capture", e.id + ":" + idx, squad) != null) return "battle";
                        return null;
                    }
                    else
                    {
                        double dna = SampleDna(sp);
                        Gain("dna", dna, true);
                        text = "The squad took a polite swab and backed away slowly. +" + Fmt.Num(dna) + " Alien DNA.";
                    }
                    break;
                }
                case "cache":
                {
                    int lvl = Math.Max(1, ParseInt(d.arg));
                    if (option == 2) { double v = CacheSale(lvl); Gain("vouchers", v, true); text = "Sold, unopened, to a collector of unopened things. +" + Fmt.Num(v) + " vouchers."; break; }
                    float bv;
                    Human best = CacheOpener(option == 0 ? Attr.Str : Attr.Tec, out bv);
                    int roll = rng.Range(1, 11);
                    string who = best != null ? First(best.name) : "Somebody";
                    if (bv + roll >= CacheNeed(lvl))
                    {
                        var it = RandomItem(1 + lvl / 6, 1, rng);
                        double mats = CacheMaterials(lvl);
                        Gain("materials", mats, true);
                        if (best != null) GiveHumanXp(best, 25 + lvl * 3);
                        text = who + (option == 0 ? " opened it with a crowbar and a short run-up." : " had it open in under a minute, humming.") + " Inside: " + (it != null ? ItemName(it) + " and " : "") + Fmt.Num(mats) + " materials.";
                    }
                    else
                    {
                        double scrap = CacheScrap(lvl);
                        Gain("scrap", scrap, true);
                        text = who + (option == 0 ? " forced it. The contents did not survive being forced." : " triggered the anti-tamper device, which was a small firework.") + " Salvaged " + Fmt.Num(scrap) + " scrap.";
                    }
                    break;
                }
                case "rescue":
                {
                    if (option == 0)
                    {
                        var h = GenerateHuman(rng, null, null, 1 + (loc != null ? loc.tier / 2 : 0));
                        AddHuman(h, true);
                        text = h.name + ", former " + h.job + ", has moved in and has already complained about the tea.";
                    }
                    else
                    {
                        Lose("food", RescueGiftFood);
                        ChangeRep("humans", 3);
                        text = "They left with a packed lunch and a hand-drawn map. Word of our generosity will spread. (The Remnant +3)";
                    }
                    break;
                }
                case "relic":
                {
                    int lvl = Math.Max(1, ParseInt(d.arg));
                    if (option == 0) { double v = RelicData(lvl); Gain("data", v, true); text = "The scientists poked it for a day and learned a great deal, mostly about not poking it. +" + Fmt.Num(v) + " Research Data."; }
                    else { double v = RelicSale(lvl); Gain("vouchers", v, true); text = "A trader swapped it for vouchers and left hurriedly, which is either a good sign or a very bad one. +" + Fmt.Num(v) + " vouchers."; }
                    break;
                }
            }
            d.resolved = true;
            d.outcome = text;
            AddStat("decisions");
            CloseIfDone(e);
            return text;
        }

        /// <summary>Adds a newly caught specimen and returns a line describing it.</summary>
        string CaptureSpecimen(string speciesId, int level, string where, Rng rng)
        {
            var a = NewAlien(speciesId, rng, where, level);
            if (a == null || !HasAlienSpace()) return "It got away.";
            AddAlien(a, true);
            AddStat("captures");
            var sp = SpeciesData.Get(speciesId);
            Dave("capture_success", "a", a.name, "species", sp != null ? sp.name : "specimen");
            Sfx("capture");
            Emit("haptic", "medium");
            return "Captured! The squad has named it " + a.name + ". It's a level " + a.level + " " + (sp != null ? sp.name : "specimen") + ".";
        }

        void FinishCaptureBattle(PendingBattle pb, Battle b, BattleOutcome o)
        {
            var d = FindDecision(pb.arg);
            if (d == null || d.resolved) return;       // already settled another way: the fight pays nothing on top
            var parts = pb.arg.Split(':');
            var e = ExpeditionById(ParseInt(parts[0]));
            var loc = e != null ? WorldData.Loc(e.loc) : null;
            var sp = SpeciesData.Get(d.arg);
            // A specimen that was netted during the fight can still be dragged home when the fight itself is
            // not won: each Containment Net that was thrown adds to the chance (see CaptureAfterLossChance).
            bool netted = !o.won && HasAlienSpace() && new Rng(d.seed ^ 0xC0FFEEu).Chance(CaptureAfterLossChance(b.captureBonus));
            if ((o.won || netted) && HasAlienSpace())
            {
                int before = S.aliens.Count;
                d.outcome = CaptureSpecimen(d.arg, DecisionLevel(pb.arg), loc != null ? loc.name : "the wasteland", new Rng(d.seed ^ 0x5bd1e995u));
                o.capturedAlienId = S.aliens.Count > before ? S.aliens[S.aliens.Count - 1].id : -1;
                o.headline = "Specimen Captured";
                if (netted) o.lines.Add("The fight went badly, but the net held. The squad dragged it home anyway.");
            }
            else
            {
                d.outcome = (sp != null ? sp.name : "It") + " fought its way free and vanished into the wasteland.";
                o.headline = "It Got Away";
                Dave("capture_fail", "species", sp != null ? sp.name : "It");
                AddStat("captures.failed");
            }
            o.lines.Add(d.outcome);
            d.resolved = true;
            if (e != null) CloseIfDone(e);
        }

        // ------------------------------------------------------------------ recalling a squad early

        /// <summary>How long the walk home takes if the squad is recalled now: a share (Balance.recallHomeShare) of the time it has been out.</summary>
        public double RecallHomeSeconds(Expedition e)
        {
            if (e == null) return 0;
            return Math.Max(3.0, (S.clock - e.start) / 1000.0 * B.recallHomeShare);
        }

        /// <summary>Why an expedition cannot be called back (null = it can).</summary>
        public string RecallBlocker(Expedition e)
        {
            if (e == null || !S.expeditions.Contains(e) || e.state != "out") return "That expedition is not out in the field.";
            if (e.recalled) return "Already recalled. They are on their way.";
            if (e.delayed) return "They are already on their way home, by the scenic route.";
            if (S.clock + (long)(RecallHomeSeconds(e) * 1000) >= e.end) return "They are nearly done. Calling them back now would not get them home any sooner.";
            return null;
        }

        /// <summary>What recalling this expedition means, for the confirmation dialog.</summary>
        public string RecallNote(Expedition e)
        {
            if (e == null) return "";
            float share = e.end > e.start ? Math.Max(0f, Math.Min(1f, (S.clock - e.start) / (float)(e.end - e.start))) : 1f;
            return "The squad turns round now and is home in " + Fmt.Time(RecallHomeSeconds(e)) + " instead of " + Fmt.Time(Remaining(e))
                + ". They keep whatever they have found so far (about " + Fmt.Pct(share) + " of the trip) and nobody is penalised for coming when called. The supplies they packed are not refunded"
                + (share < 0.5f ? ", and a trip abandoned before halfway does not count as a visit." : ".");
        }

        /// <summary>
        /// Calls an expedition home early. The squad needs a share of the time it has been out to walk back, the
        /// report covers only the part of the trip that was made (loot, finds, trouble and experience all scale
        /// with it), and it is not counted as a retreat: no loot is forfeited and nobody is hurt by the order.
        /// </summary>
        public bool RecallExpedition(Expedition e)
        {
            string why = RecallBlocker(e);
            if (why != null) { Toast(why, "bad"); return false; }
            long planned = Math.Max(1, e.end - e.start);
            e.recallShare = Math.Max(0f, Math.Min(1f, (S.clock - e.start) / (float)planned));
            e.recalled = true;
            e.end = S.clock + (long)(RecallHomeSeconds(e) * 1000);
            var loc = WorldData.Loc(e.loc);
            AddStat("exp.recalled");
            AddLog("info", "The expedition to " + (loc != null ? loc.name : "the wasteland") + " has been recalled.");
            Sfx("expedition_back");
            Touch();
            Emit("save", "recall");
            return true;
        }

        /// <summary>Why "Send Again" is unavailable for a returned expedition (null = fine). Needs DAVE's Standing Orders module.</summary>
        public string ResendBlocker(Expedition e)
        {
            if (e == null || e.state == "out") return "That expedition isn't back yet.";
            if (Mod("auto.repeat") <= 0) return "Install DAVE's Standing Orders module.";
            return null;
        }

        /// <summary>Sends the same squad to the same place again (Standing Orders module).</summary>
        public Expedition Resend(Expedition e)
        {
            string why = ResendBlocker(e);
            if (why != null) { Toast(why, "bad"); return null; }
            var squad = new List<string>();
            for (int i = 0; i < e.squad.Count; i++) if (UnitReady(e.squad[i])) squad.Add(e.squad[i]);
            return SendExpedition(e.loc, squad, e.tier, e.objective, e.risk, 0, e.strategy);
        }
    }
}
