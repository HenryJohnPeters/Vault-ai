using System;
using System.Collections.Generic;

namespace Area69
{
    /// <summary>
    /// Seven-day Extinction Events. One falls due on every 7th survival day. It is fought when the
    /// Director chooses to (never while they are away); until then the facility is "under siege"
    /// with a mild production penalty and expeditions grounded. Losing in standard mode costs
    /// resources and damages rooms – it never deletes the facility. Hardcore mode ends the run.
    /// </summary>
    /// <summary>What a lost Extinction Event costs (see <see cref="Game.ExtinctionLossTerms"/>).</summary>
    public sealed class ExtinctionLoss
    {
        public bool endsRun;                // hardcore: the run is over and nothing below applies
        public float share;                 // fraction of each lootable store that is taken
        public int rooms;                   // at most this many rooms are wrecked
        public int morale;                  // points of morale every member of staff loses
        public string[] lootable = new string[0];   // the stores the attackers help themselves to
    }

    public sealed partial class Game
    {
        public int NextExtinctionDay() { return S.day.lastExtinctionDay + B.extinctionEvery; }

        public int DaysToExtinction() { return Math.Max(0, NextExtinctionDay() - S.day.survivalDay); }

        public bool ExtinctionDue() { return !S.runOver && S.day.survivalDay >= NextExtinctionDay(); }

        /// <summary>Due since an earlier day: the siege penalty applies. Never during orientation, so a player
        /// who takes a week over the tutorial is not locked out of the expedition it asks for.</summary>
        public bool ExtinctionOverdue() { return !S.runOver && TutorialDone && S.day.survivalDay > NextExtinctionDay(); }

        /// <summary>Share of every room's output lost while an Extinction Event is overdue.</summary>
        public const float SiegePenalty = 0.10f;

        ExtinctionDef cachedExt;
        int cachedExtDay = -1;

        /// <summary>The event that is due next (authored for the landmark days, generated for the rest).</summary>
        public ExtinctionDef NextExtinction()
        {
            int day = NextExtinctionDay();
            if (cachedExt != null && cachedExtDay == day) return cachedExt;
            ExtinctionDef def = null;
            for (int i = 0; i < WorldData.Extinctions.Count; i++) if (WorldData.Extinctions[i].day == day) def = WorldData.Extinctions[i];
            if (def == null) def = GenerateExtinction(day);
            cachedExt = def; cachedExtDay = day;
            return def;
        }

        static readonly string[][] extNames =
        {
            new[] { "Scheduled Maintenance", "The Recall Notice", "Mandatory Update", "Efficiency Drive", "Terms Of Service Enforcement", "The Audit" },
            new[] { "The Second Wave (Delayed)", "Planning Permission Denied", "Glorb's Birthday Parade", "Hostile Takeover", "The Away Fixture", "Customs Inspection" },
            new[] { "Feeding Time", "The Stampede", "Something Hatched", "Pest Problem", "The Long Night", "Migration Season" },
        };

        static readonly string[][] extIntros =
        {
            new[] { "OPTIMA has scheduled the facility for decommissioning and sent the appropriate machinery.", "A column of machines is rolling down the bypass with a clipboard and a great many guns." },
            new[] { "The Concordat has found the paperwork for our sector and intends to file us under 'conquered'.", "Saucers are circling the car park. One of them has knocked over the sign again." },
            new[] { "Every glowing thing in the county has picked today to come and see what smells so interesting.", "The ground is moving. The ground should not be moving." },
        };

        ExtinctionDef GenerateExtinction(int day)
        {
            var rng = new Rng(Rng.Mix(S.seed ^ 0xE671u, (uint)day));
            int n = day / Math.Max(1, B.extinctionEvery);
            int level = Math.Max(1, (int)Math.Round(1 + day * 0.42));
            int f = rng.Range(0, 3);
            string faction = f == 0 ? "ai" : f == 1 ? "aliens" : "wild";
            string[] light, heavy, boss;
            switch (faction)
            {
                case "ai":
                    light = level < 8 ? new[] { "toasterfoe", "hoover", "trolley", "lawnbot", "secbot" } : new[] { "secbot", "subbot", "optimiser", "hunter" };
                    heavy = level < 14 ? new[] { "fridge", "hunter", "optimiser" } : new[] { "warbot", "hunter", "optimiser" };
                    boss = new[] { "admin", "optima" };
                    break;
                case "aliens":
                    light = level < 12 ? new[] { "grunt", "grunt", "zapper", "probe" } : new[] { "grunt", "zapper", "officer", "saucer" };
                    heavy = level < 18 ? new[] { "officer", "saucer", "zapper" } : new[] { "tripod", "hovertank", "saucer", "officer" };
                    boss = new[] { "cannon", "glorb" };
                    break;
                default:
                    light = level < 8 ? new[] { "glowrat", "glowrat", "corgi" } : new[] { "corgi", "cybermutant", "moleman", "bogthing" };
                    heavy = level < 16 ? new[] { "bogthing", "cybermutant", "wyrmling" } : new[] { "wyrmling", "cybermutant", "voidling", "bogthing" };
                    boss = new[] { "gerald", "wyrm" };
                    break;
            }
            var def = new ExtinctionDef { day = day, level = level, faction = faction };
            def.name = rng.Pick(extNames[f]);
            def.intro = rng.Pick(extIntros[f]);
            string[] modsPool = { "", "", "sabotage", "tunnels", "airraid", "regenerate", "blackout", "swarm" };
            def.modifier = n >= 3 ? modsPool[rng.Range(0, modsPool.Length)] : "";
            int waves = Math.Min(4, 2 + n / 3);
            for (int w = 0; w < waves; w++)
            {
                int size = Math.Min(4, 3 + (w > 0 ? 1 : 0));
                var list = new string[size];
                bool last = w == waves - 1;
                for (int i = 0; i < size; i++)
                {
                    bool useHeavy = rng.Chance(0.2f + 0.2f * w);
                    list[i] = useHeavy ? heavy[rng.Range(0, heavy.Length)] : light[rng.Range(0, light.Length)];
                }
                if (last && n >= 5 && n % 2 == 1) list[0] = boss[rng.Range(0, boss.Length)];
                def.waves.Add(new WaveDef(list));
            }
            double scale = 1.0 + day * 0.22;
            def.reward["materials"] = Math.Round(120 * scale);
            def.reward["scrap"] = Math.Round(140 * scale);
            def.reward["vouchers"] = Math.Round(180 * scale);
            if (faction == "ai") def.reward["circuits"] = Math.Round(14 * scale);
            else if (faction == "aliens") { def.reward["dna"] = Math.Round(50 * scale); def.reward["circuits"] = Math.Round(6 * scale); }
            else { def.reward["biomass"] = Math.Round(90 * scale); def.reward["dna"] = Math.Round(30 * scale); }
            def.reward["data"] = Math.Round(40 * scale);
            return def;
        }

        public static string ModifierName(string modifier)
        {
            switch (modifier)
            {
                case "sabotage": return "Sabotage";
                case "tunnels": return "Tunnels";
                case "airraid": return "Air Raid";
                case "regenerate": return "Regeneration";
                case "blackout": return "Blackout";
                case "swarm": return "Swarm";
                default: return "";
            }
        }

        public static string ModifierDesc(string modifier)
        {
            switch (modifier)
            {
                case "sabotage": return "Defence structures start the battle at reduced strength. A Hacking Department limits the damage.";
                case "tunnels": return "They come up through the floor: your back row is exposed from the first round.";
                case "airraid": return "Every third round the defenders' back row is bombed for 6% of its health. Keep the healers busy, or fight from the front.";
                case "regenerate": return "The attackers heal a little every round. Burn, poison and focused fire are your friends.";
                case "blackout": return "The lights are out: your squad starts the battle slowed while everyone finds a torch. Defence structures are unaffected.";
                case "swarm": return "Every wave arrives with an extra body.";
                default: return "";
            }
        }

        /// <summary>
        /// What DAVE can tell you about the next event. Without the Threat Forecasting module the wave
        /// details are withheld; with it you get the full roster and what it is weak against.
        /// </summary>
        public List<string> ExtinctionIntel()
        {
            var ext = NextExtinction();
            var l = new List<string>();
            var fd = WorldData.Faction(ext.faction);
            l.Add("Source: " + (fd != null ? fd.name : "The local wildlife"));
            l.Add("Threat level: " + ExtinctionThreatLevel() + "   Waves: " + ext.waves.Count);
            if (ext.modifier != "") l.Add(ModifierName(ext.modifier) + ": " + ModifierDesc(ext.modifier));
            if (Mod("auto.forecast") <= 0) { l.Add("Install DAVE's Threat Forecasting module for the full roster."); return l; }
            var elements = new Dictionary<string, int>();
            for (int w = 0; w < ext.waves.Count; w++)
            {
                var names = new List<string>();
                for (int i = 0; i < ext.waves[w].enemies.Length; i++)
                {
                    var e = WorldData.Enemy(ext.waves[w].enemies[i]);
                    if (e == null) continue;
                    names.Add(e.name);
                    int c; elements.TryGetValue(e.element, out c); elements[e.element] = c + 1;
                }
                l.Add("Wave " + (w + 1) + ": " + string.Join(", ", names.ToArray()));
            }
            string top = ""; int best = 0;
            foreach (var kv in elements) if (kv.Value > best) { best = kv.Value; top = kv.Key; }
            if (top != "")
            {
                var counters = new List<string>();
                foreach (var kv in AbilityData.ElementNames)
                    if (AbilityData.Matchup(kv.Key, top) > 1f) counters.Add(kv.Value);
                string name; AbilityData.ElementNames.TryGetValue(top, out name);
                if (counters.Count > 0) l.Add("Mostly " + (name ?? top) + ". Weak to: " + string.Join(", ", counters.ToArray()) + ".");
            }
            return l;
        }

        /// <summary>
        /// What losing the next Extinction Event costs in a given mode, as numbers. This is the single source:
        /// <see cref="FinishExtinction"/> applies exactly these terms and every briefing sentence
        /// (<see cref="ExtinctionStakes"/>, <see cref="ExtinctionDefeatNote"/>, <see cref="RetreatNote"/>) is written
        /// from them, so what the Director is told and what happens cannot disagree.
        /// </summary>
        public ExtinctionLoss ExtinctionLossTerms(bool hardcore)
        {
            var t = new ExtinctionLoss { endsRun = hardcore };
            if (hardcore) return t;
            t.share = (float)Math.Max(0.05, Math.Min(0.6, B.extinctionLossPct * (1.0 + Mod("raid.loss"))));
            t.rooms = 2 + Math.Min(2, NextExtinction().level / 10);
            t.morale = 12;
            t.lootable = new[] { "food", "water", "scrap", "materials", "vouchers", "ammo", "medicine", "biomass" };
            return t;
        }

        void FinishExtinction(Battle b, BattleOutcome o)
        {
            var ext = NextExtinction();
            int day = NextExtinctionDay();
            var rng = new Rng(Rng.Mix(S.battle != null ? S.battle.seed : S.seed, 4242));
            S.day.lastExtinctionDay = day;
            S.day.extinctionWon = o.won;
            cachedExt = null;
            AddStat("extinctions.fought");
            if (!o.won && o.timedOut)
            {
                // The attackers ran out of time before they ran out of defenders: the line held. No spoils, no
                // looting, and (in Hardcore) no end of the run. It is not counted as a victory for the score.
                AddStat("extinctions.held");
                o.headline = "THE LINE HELD";
                o.lines.Add(ext.name + " could not break through. After " + o.rounds + " rounds the attackers gave up and went home. Nothing was won, and nothing was taken.");
                o.lines.Add("The next Extinction Event is in " + Fmt.Plural(Math.Max(0, DaysToExtinction()), "day") + ".");
                AddLog("info", "EXTINCTION EVENT HELD OFF: " + ext.name + " (day " + day + "). A draw, but everyone is still here.");
                return;
            }
            if (o.won)
            {
                S.day.extinctionsSurvived++;
                AddStat("extinctions.won");
                foreach (var kv in ext.reward) o.loot[kv.Key] = Math.Round(kv.Value * (1 + 0.15 * b.lootBonus));
                GrantOutcome(o);
                var it = RandomItem(Math.Max(1, Math.Min(4, 1 + ext.level / 7)), Math.Min(3, 1 + ext.level / 12), rng);
                if (it != null) o.itemName = ItemName(it);
                if (ext.specimen != "" && SpeciesData.Get(ext.specimen) != null)
                {
                    if (HasAlienSpace())
                    {
                        var a = NewAlien(ext.specimen, rng, ext.name, Math.Max(1, ext.level - 2));
                        if (AddAlien(a, false)) { o.capturedAlienId = a.id; o.lines.Add("Found in the wreckage: " + a.name + ", " + Fmt.WithA(SpeciesName(a)) + ". It seems to think it works here now."); AddStat("captures"); }
                    }
                    else { Gain("dna", 150, true); o.lines.Add("A specimen was found in the wreckage, but containment is full. It left a generous DNA sample and a rude gesture."); }
                }
                for (int i = 0; i < S.humans.Count; i++) S.humans[i].morale = Math.Min(100, S.humans[i].morale + 12);
                o.headline = "EXTINCTION AVERTED";
                o.lines.Insert(0, ext.name + " has been survived. The facility stands. " + (o.mvp != "" ? o.mvp + " is being insufferable about it." : ""));
                AddLog("good", "EXTINCTION EVENT SURVIVED: " + ext.name + " (day " + day + ").");
                Dave("extinction_win", "name", ext.name);
                if (!quiet) Sfx("victory_big");
            }
            else
            {
                S.day.extinctionsFailed++;
                var terms = ExtinctionLossTerms(Hardcore);
                if (terms.endsRun)
                {
                    o.headline = "THE FACILITY HAS FALLEN";
                    o.lines.Add(ext.name + " has overrun the facility. In Hardcore mode, that is the end of the story.");
                    // DAVE's "we go again" lines belong to a defeat the facility survives. Here the run is over,
                    // and EndRun says so in the hardcore_end voice: one line, and the right one.
                    EndRun(ext.name + " overran the facility.");
                    return;
                }
                // Standard mode: a painful setback, never a deleted save.
                string[] lootable = terms.lootable;
                var lost = new List<string>();
                for (int i = 0; i < lootable.Length; i++)
                {
                    double amount = Math.Floor(Res(lootable[i]) * terms.share);
                    if (amount < 1) continue;
                    Lose(lootable[i], amount);
                    lost.Add(Fmt.Num(amount) + " " + RoomData.ResName(lootable[i]));
                }
                var candidates = new List<Room>();
                for (int i = 0; i < S.facility.rooms.Count; i++) { var r = S.facility.rooms[i]; if (r.state == "active" && r.def != "command" && r.def != "quarters") candidates.Add(r); }
                rng.Shuffle(candidates);
                int wreck = Math.Min(candidates.Count, terms.rooms);
                var hit = new List<string>();
                for (int i = 0; i < wreck; i++) { DamageRoom(candidates[i], 35 + rng.Range(0, 30)); hit.Add(RoomTitle(candidates[i])); }
                for (int i = 0; i < S.humans.Count; i++) S.humans[i].morale = Math.Max(0, S.humans[i].morale - terms.morale);
                o.headline = "OVERRUN (BUT STILL HERE)";
                o.lines.Add(ext.name + " broke through, helped itself and left. Nobody was lost: everyone hid in the shelter and blamed each other.");
                if (lost.Count > 0) o.lines.Add("Taken: " + string.Join(", ", lost.ToArray()) + ".");
                if (hit.Count > 0) o.lines.Add("Damaged: " + string.Join(", ", hit.ToArray()) + ".");
                o.lines.Add("The next Extinction Event is in " + Fmt.Plural(Math.Max(0, DaysToExtinction()), "day") + ". Repair, regroup, mutate something.");
                AddLog("bad", "EXTINCTION EVENT LOST: " + ext.name + ". The facility was looted but stands.");
                Dave("extinction_lose", "name", ext.name);
            }
        }
    }
}
