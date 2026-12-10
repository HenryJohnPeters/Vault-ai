using System;
using System.Collections.Generic;

namespace Area69
{
    public sealed partial class Game
    {
        static readonly string[] alienNamesA =
        {
            "Gerald", "Bitey", "Mr Wobbles", "Susan", "Lord Squelch", "Pickles", "Nigel", "Doris", "Sir Honks", "Blip", "Mungo", "Twiglet", "Crumpet", "Baron Von Ooze",
            "Fluffy", "Dennis", "Smudge", "Professor Gribble", "Biscuit", "Clive", "Madame Zorp", "Tinker", "Brenda", "Sprocket", "Chairman Meep", "Wiggles", "Bernard",
            "Lady Gloop", "Stumpy", "Maurice", "Dot", "Captain Flaps", "Humphrey", "Squidge", "Norman", "Peanut", "Dame Tentacle", "Kevin Two", "Gubbins", "Marjorie",
            "Bob", "Ethel", "Zeb", "Admiral Nubbin", "Pudding", "Reginald", "Wendy", "Skip", "Lumpy", "Agatha", "Trevor", "Mooch", "Titch", "Percy", "Gloria", "Fergus",
        };

        // ------------------------------------------------------------------ genome helpers

        public static string Expressed(Genome g, string slot)
        {
            GenePair p;
            return g.slots.TryGetValue(slot, out p) ? p.a : "";
        }

        public static string Carried(Genome g, string slot)
        {
            GenePair p;
            return g.slots.TryGetValue(slot, out p) ? p.b : "";
        }

        public static bool Expresses(Alien a, string gene)
        {
            foreach (var kv in a.genome.slots) if (kv.Value.a == gene) return true;
            return false;
        }

        public static Genome CloneGenome(Genome g)
        {
            var c = new Genome { hue = g.hue, hue2 = g.hue2, size = g.size, pattern = g.pattern, lookSeed = g.lookSeed };
            foreach (var kv in g.slots) c.slots[kv.Key] = new GenePair { a = kv.Value.a, b = kv.Value.b };
            return c;
        }

        static GeneDef RandomGene(string slot, Rng rng, int maxTier, string not = null)
        {
            var list = GeneData.InSlot(slot);
            var w = new List<float>();
            for (int i = 0; i < list.Count; i++)
            {
                var g = list[i];
                float weight = g.tier > maxTier || g.id == not ? 0f : (g.tier == 0 ? 5f : (g.tier == 1 ? 3f : (g.tier == 2 ? 1.2f : 0.5f)));
                w.Add(weight);
            }
            int k = rng.Weighted(w);
            return k >= 0 && k < list.Count ? list[k] : (list.Count > 0 ? list[0] : null);
        }

        public Genome WildGenome(SpeciesDef sp, Rng rng)
        {
            var g = new Genome();
            for (int i = 0; i < GeneData.Slots.Length; i++)
            {
                string slot = GeneData.Slots[i];
                string def = sp.genes != null && i < sp.genes.Length ? sp.genes[i] : "";
                if (GeneData.Get(def) == null) { var any = RandomGene(slot, rng, 0); def = any != null ? any.id : ""; }
                var pair = new GenePair { a = def, b = def };
                // Wild specimens carry the odd hidden gene: breeding fodder.
                if (rng.Chance(0.22f)) { var hidden = RandomGene(slot, rng, 1, def); if (hidden != null) pair.b = hidden.id; }
                g.slots[slot] = pair;
            }
            g.hue = ((sp.hue + rng.Range(-14, 15)) % 360 + 360) % 360;
            g.hue2 = ((sp.hue2 + rng.Range(-20, 21)) % 360 + 360) % 360;
            g.size = Math.Max(0.6f, Math.Min(1.8f, sp.size + rng.Range(-0.08f, 0.08f)));
            g.pattern = rng.Chance(0.45f) ? rng.Range(1, 5) : 0;
            g.lookSeed = rng.NextU();
            return g;
        }

        // ------------------------------------------------------------------ creation

        public Alien NewAlien(string speciesId, Rng rng, string origin, int level = 1)
        {
            var sp = SpeciesData.Get(speciesId);
            if (sp == null) return null;
            rng = rng ?? R;
            var a = new Alien();
            a.species = speciesId;
            a.genome = WildGenome(sp, rng);
            a.persona = sp.personas != null && sp.personas.Length > 0 ? sp.personas[rng.Range(0, sp.personas.Length)] : SpeciesData.Personas[rng.Range(0, SpeciesData.Personas.Count)].id;
            a.role = sp.role;
            a.level = Math.Max(1, level);
            a.skillPts = a.level / 4;
            a.origin = origin ?? "";
            a.foundDay = S.day.survivalDay;
            a.name = PickAlienName(rng);
            a.mood = 45 + rng.Range(0, 25);
            return a;
        }

        string PickAlienName(Rng rng)
        {
            for (int guard = 0; guard < 40; guard++)
            {
                string n = alienNamesA[rng.Range(0, alienNamesA.Length)];
                bool taken = false;
                for (int i = 0; i < S.aliens.Count; i++) if (S.aliens[i].name == n) taken = true;
                if (!taken) return n;
            }
            return UniqueName("Specimen " + (S.aliens.Count + 1), AlienNameTaken);
        }

        bool AlienNameTaken(string name)
        {
            for (int i = 0; i < S.aliens.Count; i++) if (S.aliens[i].name == name) return true;
            return false;
        }

        public bool HasAlienSpace() { return S.aliens.Count < AlienCap(); }

        /// <summary>Adds a specimen to the facility, housing it in the emptiest containment room.</summary>
        public bool AddAlien(Alien a, bool announce = true)
        {
            if (a == null) return false;
            a.id = NewId();
            S.aliens.Add(a);
            a.room = EmptiestContainment();
            UpdateSynergies(a, false);
            int seen;
            S.codex.species.TryGetValue(a.species, out seen);
            S.codex.species[a.species] = seen + 1;
            foreach (var kv in a.genome.slots) NoteGene(kv.Value.a, false);
            S.stats["species.known"] = S.codex.species.Count;
            Touch();
            var sp = SpeciesData.Get(a.species);
            if (announce && sp != null)
            {
                AddLog("discovery", a.name + " (" + SpeciesName(a) + ") has been admitted to containment.");
                if (seen == 0) Dave("new_species", "species", sp.name);
            }
            return true;
        }

        public string SpeciesName(Alien a)
        {
            if (a.hybridName != "") return a.hybridName;
            var sp = SpeciesData.Get(a.species);
            return sp != null ? sp.name : "Unknown Organism";
        }

        public int AlienRarity(Alien a)
        {
            var sp = SpeciesData.Get(a.species); var sp2 = SpeciesData.Get(a.species2);
            int r = sp != null ? sp.rarity : 0;
            if (sp2 != null) r = Math.Max(r, sp2.rarity);
            return r;
        }

        void Remember(Alien a, string line)
        {
            a.memories.Add("Day " + S.day.survivalDay + ": " + line);
            if (a.memories.Count > 12) a.memories.RemoveAt(0);
        }

        /// <summary>Records a gene in the codex. Returns true when it is a first discovery.</summary>
        bool NoteGene(string gene, bool countAsDiscovery)
        {
            if (GeneData.Get(gene) == null) return false;
            int n;
            bool isNew = !S.codex.genes.TryGetValue(gene, out n);
            S.codex.genes[gene] = n + 1;
            if (isNew)
            {
                S.stats["genes.known"] = S.codex.genes.Count;
                if (countAsDiscovery) AddStat("newgenes");
            }
            return isNew;
        }

        /// <summary>Recomputes which gene synergies are active. Returns the newly gained ones.</summary>
        List<SynergyDef> UpdateSynergies(Alien a, bool announce)
        {
            var gained = new List<SynergyDef>();
            var now = new List<string>();
            for (int i = 0; i < GeneData.Synergies.Count; i++)
            {
                var syn = GeneData.Synergies[i];
                bool all = true;
                for (int k = 0; k < syn.genes.Length; k++) if (!Expresses(a, syn.genes[k])) { all = false; break; }
                if (!all) continue;
                now.Add(syn.id);
                if (!a.synergies.Contains(syn.id))
                {
                    gained.Add(syn);
                    int n; S.codex.synergies.TryGetValue(syn.id, out n);
                    S.codex.synergies[syn.id] = n + 1;
                    S.stats["synergies.known"] = S.codex.synergies.Count;
                    if (announce)
                    {
                        AddLog("discovery", a.name + " has developed a genetic synergy: " + syn.name + ". " + syn.desc);
                        Remember(a, "Developed the " + syn.name + " synergy.");
                    }
                }
            }
            a.synergies = now;
            Touch();
            return gained;
        }

        public static SynergyDef Synergy(string id)
        {
            for (int i = 0; i < GeneData.Synergies.Count; i++) if (GeneData.Synergies[i].id == id) return GeneData.Synergies[i];
            return null;
        }

        // ------------------------------------------------------------------ derived stats

        public UnitStats AlienStats(Alien a)
        {
            string key = "a" + a.id;
            var s = a.id > 0 ? Cached(key) : null;
            if (s != null) return s;
            s = new UnitStats { kind = "alien", level = a.level };
            var sp = SpeciesData.Get(a.species);
            var sp2 = SpeciesData.Get(a.species2);
            if (sp == null) { s.hp = 60; s.atk = 8; s.def = 5; s.spd = 8; s.abilities.Add("strike"); return s; }

            float bHp = sp.hp, bAtk = sp.atk, bDef = sp.def, bSpd = sp.spd, bWits = sp.wits;
            s.AddAll(sp.mods);
            if (sp2 != null)
            {
                // Hybrid vigour: the better part of both parents and a little extra.
                bHp = (sp.hp * 0.6f + sp2.hp * 0.4f) * 1.06f; bAtk = (sp.atk * 0.6f + sp2.atk * 0.4f) * 1.06f; bDef = (sp.def * 0.6f + sp2.def * 0.4f) * 1.06f;
                bSpd = (sp.spd * 0.6f + sp2.spd * 0.4f) * 1.03f; bWits = Math.Max(sp.wits, sp2.wits);
                s.AddAll(sp2.mods, 0.5f);
            }
            s.element = sp.element;

            var role = SpeciesData.Role(a.role);
            bool back = role != null && (role.id == "healer" || role.id == "support" || role.id == "researcher" || role.id == "generator" || role.id == "scout");
            s.abilities.Add(back ? (sp.element == "SPARK" ? "zapbasic" : "shoot") : "strike");
            s.row = back ? 1 : 0;
            if (sp.ability != "") s.abilities.Add(sp.ability);
            if (a.level >= 8 && sp.ability2 != "") s.abilities.Add(sp.ability2);
            if (sp2 != null && a.level >= 5 && sp2.ability != "" && !s.abilities.Contains(sp2.ability)) s.abilities.Add(sp2.ability);

            for (int i = 0; i < GeneData.Slots.Length; i++)
            {
                var g = GeneData.Get(Expressed(a.genome, GeneData.Slots[i]));
                if (g == null) continue;
                s.AddAll(g.mods);
                if (g.ability != "" && !s.abilities.Contains(g.ability)) s.abilities.Add(g.ability);
            }
            var persona = SpeciesData.Persona(a.persona);
            if (persona != null) s.AddAll(persona.mods);
            if (role != null) s.AddAll(role.mods);
            for (int i = 0; i < a.skills.Count; i++)
            {
                var sk = SpeciesData.RoleSkill(a.skills[i]);
                if (sk == null) continue;
                s.AddAll(sk.mods);
                if (sk.ability != "" && !s.abilities.Contains(sk.ability))
                {
                    // "Patch Up (if it has no heal yet)"
                    if (sk.id == "r_heal1" && HasHeal(s.abilities)) continue;
                    s.abilities.Add(sk.ability);
                }
            }
            for (int i = 0; i < a.synergies.Count; i++)
            {
                var syn = Synergy(a.synergies[i]);
                if (syn == null) continue;
                s.AddAll(syn.mods);
                if (syn.ability != "" && !s.abilities.Contains(syn.ability)) s.abilities.Add(syn.ability);
            }
            AddItemMods(s, a.gear);

            float L = 1f + B.levelStatGrowth * (a.level - 1);
            float wobble = 1f - Math.Max(0f, a.instability - 60f) / 400f;      // very unstable genomes underperform
            float size = a.genome.size;
            s.hp = bHp * (0.7f + 0.3f * size) * L * Math.Max(0.3f, 1f + s.Get("hp")) * wobble;
            s.atk = bAtk * L * Math.Max(0.3f, 1f + s.Get("atk")) * wobble;
            s.def = bDef * L * Math.Max(0.3f, 1f + s.Get("def")) * wobble;
            s.spd = bSpd * (1.15f - 0.15f * size) * (1f + 0.02f * (a.level - 1)) * Math.Max(0.3f, 1f + s.Get("spd"));
            s.wits = bWits * Math.Max(0.3f, 1f + s.Get("int")) + a.level * 0.15f;
            s.healPow = (8f + s.wits * 0.9f + s.Get("heal") * 2f) * L;
            if (a.id > 0) Store(key, s);
            return s;
        }

        static bool HasHeal(List<string> abilities)
        {
            for (int i = 0; i < abilities.Count; i++) { var ab = AbilityData.Get(abilities[i]); if (ab != null && ab.type == "heal") return true; }
            return false;
        }

        // ------------------------------------------------------------------ experience, roles & skills

        public int GiveAlienXp(Alien a, int amount, bool silent = false)
        {
            if (amount <= 0 || a.level >= B.alienMaxLevel) return 0;
            a.xp += Math.Max(1, (int)Math.Round(amount * (1f + Mod("xp.alien"))));
            int gained = 0;
            while (a.level < B.alienMaxLevel && a.xp >= XpToNext(a.level))
            {
                a.xp -= XpToNext(a.level);
                a.level++;
                gained++;
                if (a.level % 4 == 0 && a.level <= 12) a.skillPts++;
                a.hp = 100;
            }
            if (gained > 0)
            {
                Touch();
                AddStat("levelups.alien", gained);
                AddLog("good", a.name + " reached level " + a.level + ".");
                if (!silent) { Toast(a.name + " is now level " + a.level + "!", "good"); Sfx("levelup"); }
                var sp = SpeciesData.Get(a.species);
                if (sp != null && a.level >= 8 && a.level - gained < 8 && sp.ability2 != "")
                {
                    var ab = AbilityData.Get(sp.ability2);
                    if (ab != null) AddLog("discovery", a.name + " has learnt " + ab.name + ".");
                }
            }
            return gained;
        }

        public Dictionary<string, double> RoleChangeCost(Alien a) { return new Dictionary<string, double> { { "dna", 30 + a.level * 6 }, { "biomass", 40 } }; }

        public bool ChangeRole(Alien a, string roleId)
        {
            var role = SpeciesData.Role(roleId);
            if (role == null || a.role == roleId || a.busy != "") return false;
            if (!Pay(RoleChangeCost(a))) { Toast("Not enough " + CostText(RoleChangeCost(a)) + ".", "bad"); return false; }
            a.skillPts += a.skills.Count;
            a.skills.Clear();
            a.role = roleId;
            Remember(a, "Retrained as " + role.name + ".");
            Sfx("ui_stamp");
            Touch();
            return true;
        }

        public string AlienSkillBlocker(Alien a, string skillId)
        {
            var role = SpeciesData.Role(a.role);
            if (role == null) return "No role.";
            int idx = -1;
            for (int i = 0; i < role.skills.Count; i++) if (role.skills[i].id == skillId) idx = i;
            if (idx < 0) return "Not part of this role.";
            if (a.skills.Contains(skillId)) return "Already learnt.";
            if (idx > 0 && !a.skills.Contains(role.skills[idx - 1].id)) return "Learn " + role.skills[idx - 1].name + " first.";
            if (a.skillPts <= 0) return "No skill points. One is earned at levels 4, 8 and 12.";
            return null;
        }

        public bool LearnAlienSkill(Alien a, string skillId)
        {
            if (AlienSkillBlocker(a, skillId) != null) return false;
            a.skills.Add(skillId);
            a.skillPts--;
            Sfx("skill");
            Touch();
            return true;
        }

        public void RenameAlien(Alien a, string name)
        {
            name = (name ?? "").Trim();
            if (name.Length == 0) return;
            name = Fmt.ClipName(name, 18);
            a.name = name;
            Touch();
        }

        public bool GiveTreat(Alien a)
        {
            if (Stock("treat") <= 0) { Toast("No Suspicious Treats in stock.", "bad"); return false; }
            AddStock("treat", -1);
            a.mood = Math.Min(100, a.mood + 30);
            if (a.busy == "loose") { ReturnHome(a, a.name + " followed the smell of a Suspicious Treat straight back into its cell."); Dave("breach_resolved", "a", a.name); }
            Sfx("munch");
            return true;
        }

        // ------------------------------------------------------------------ containment

        int EmptiestContainment()
        {
            int best = -1, bestN = 9999;
            for (int i = 0; i < S.facility.rooms.Count; i++)
            {
                var room = S.facility.rooms[i];
                var def = RoomData.Get(room.def);
                if (def == null || def.func != "contain" || room.state == "building") continue;
                int n = 0;
                for (int k = 0; k < S.aliens.Count; k++) if (S.aliens[k].room == room.id) n++;
                float load = n / (float)Math.Max(1, def.alienCap * room.level);
                int score = (int)(load * 1000);
                if (score < bestN) { bestN = score; best = room.id; }
            }
            return best;
        }

        public bool MoveAlien(Alien a, int roomId)
        {
            var room = RoomById(roomId);
            var def = room != null ? RoomData.Get(room.def) : null;
            if (def == null || def.func != "contain" || room.state == "building") return false;
            a.room = roomId;
            Touch();
            return true;
        }

        /// <summary>How hard this specimen is to keep in a box.</summary>
        public float ContainDifficulty(Alien a)
        {
            var sp = SpeciesData.Get(a.species);
            float d = (sp != null ? sp.contain : 10) + AlienStats(a).Get("contain") + a.instability * 0.12f + a.level * 0.25f;
            d += (55f - a.mood) * 0.12f;
            return Math.Max(2f, d);
        }

        public float ContainSecurity(Room room)
        {
            var def = RoomData.Get(room.def);
            if (def == null) return 1;
            float sec = def.security * room.level + Mod("contain.security");
            // Security Offices next door add theirs.
            var seen = new List<int>();
            for (int dx = -1; dx <= def.w; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    if ((dy != 0) == (dx == -1 || dx == def.w)) continue;   // orthogonal neighbours only
                    var n = RoomAt(room.x + dx, room.y + dy);
                    if (n == null || n.id == room.id || seen.Contains(n.id) || !RoomRunning(n)) continue;
                    seen.Add(n.id);
                    var nd = RoomData.Get(n.def);
                    if (nd != null && nd.func != "contain" && nd.security > 0) sec += nd.security * n.level * (n.staff.Count > 0 ? 1f : 0.5f);
                }
            }
            for (int i = 0; i < room.staff.Count; i++)
            {
                var h = HumanById(room.staff[i]);
                if (h == null || !IsHumanAvailable(h)) continue;
                var hm = HumanMods(h);
                sec += 4f + hm.Get("security") + hm.Get("handler") * 20f + EffectiveAttr(h, Attr.Sur) * 0.6f;
            }
            if (!RoomRunning(room)) sec *= 0.5f;
            if (PowerFactor() < 0.7f) sec *= 0.8f;       // the door locks are electric. Of course they are.
            return Math.Max(1f, sec);
        }

        public float ContainLoad(Room room)
        {
            float sum = 0;
            for (int i = 0; i < S.aliens.Count; i++) { var a = S.aliens[i]; if (a.room == room.id && a.busy != "loose" && !a.busy.StartsWith("exp")) sum += ContainDifficulty(a); }
            return sum;
        }

        /// <summary>"Secure" | "Restless" | "Critical" – a readable summary for the room inspector.</summary>
        public string ContainStatus(Room room)
        {
            float ratio = ContainLoad(room) / ContainSecurity(room);
            if (room.breach >= 70 || ratio > 1.6f) return "Critical";
            if (ratio > 1.0f) return "Restless";
            return "Secure";
        }

        bool breachedThisAway;

        void SimulateContainment(double minutes)
        {
            float calm = Math.Min(0.8f, Mod("contain.calm"));
            bool hungry = Res("biomass") <= 0 && Upkeep("biomass") > 0;
            // Rooms: pressure rises when the residents out-muscle the security, and bleeds away otherwise.
            for (int i = 0; i < S.facility.rooms.Count; i++)
            {
                var room = S.facility.rooms[i];
                var def = RoomData.Get(room.def);
                if (def == null || def.func != "contain" || room.state == "building") continue;
                float load = ContainLoad(room), sec = ContainSecurity(room);
                float ratio = load / sec;
                if (ratio > 1f) room.breach += (float)(minutes * B.breachPressurePerMin * Math.Min(3f, ratio - 1f + 0.15f) * (1f - calm) * (hungry ? 1.5f : 1f));
                else room.breach = Math.Max(0, room.breach - (float)(minutes * 0.5f));
                if (room.breach >= 100f)
                {
                    room.breach = 35f;
                    Alien worst = null; float wd = -1;
                    for (int k = 0; k < S.aliens.Count; k++)
                    {
                        var a = S.aliens[k];
                        if (a.room != room.id || a.busy != "") continue;
                        float d = ContainDifficulty(a);
                        if (d > wd) { wd = d; worst = a; }
                    }
                    if (worst != null) Breach(worst);
                }
            }

            float xpTrickle = (float)(minutes * Mod("xp.alien") * 3f);
            for (int i = 0; i < S.aliens.Count; i++)
            {
                var a = S.aliens[i];
                if (a.busy == "loose")
                {
                    if (a.looseUntil <= S.clock) ReturnHome(a, a.name + " wandered back to containment on its own, looking extremely pleased with itself.");
                    continue;
                }
                if (a.busy.StartsWith("exp")) continue;
                // Mood drifts towards a target set by how it is being kept.
                float target = 55f + calm * 40f + AlienStats(a).Get("cute") * 0.5f + (HasRoom("nightclub") ? 8f : 0f);
                if (hungry) target -= 30f;
                if (S.aliens.Count > AlienCap()) target -= 15f;
                if (a.work >= 0) target += 5f;
                target = Math.Max(5f, Math.Min(95f, target));
                float step = (float)(minutes * 0.12f);
                if (a.mood < target) a.mood = Math.Min(target, a.mood + step); else a.mood = Math.Max(target, a.mood - step);

                float drift = AlienStats(a).Get("instab") - B.instabilityDecayPerMin;
                a.instability = Math.Max(0f, Math.Min(100f, a.instability + (float)(drift * minutes)));

                if (xpTrickle > 0 || a.work >= 0)
                {
                    string key = "a" + a.id;
                    float f; xpFrac.TryGetValue(key, out f);
                    f += xpTrickle + (a.work >= 0 ? (float)(B.workXpPerMin * 0.7 * minutes) : 0f);
                    if (f >= 1f) { int whole = (int)f; f -= whole; GiveAlienXp(a, whole, true); }
                    xpFrac[key] = f;
                }
            }
        }

        /// <summary>The specimen gets out. It is never lost: it can be lured, recaptured, or it wanders home.</summary>
        public void Breach(Alien a)
        {
            if (a == null || a.busy != "" || InFight(Ref(a))) return;     // a specimen in a paused fight stays put
            if (quiet)
            {
                // While the player is away: at most one escape, no damage, and it comes home on its own.
                if (breachedThisAway) { a.mood = Math.Min(100, a.mood + 10); return; }
                breachedThisAway = true;
            }
            if (a.work >= 0) PostAlien(a.id, -1);
            a.busy = "loose";
            a.looseUntil = S.clock + (long)((quiet ? 20 : 120) * 60000L);
            a.escapes++;
            a.mood = Math.Min(100, a.mood + 15);
            AddStat("breaches");
            var sp = SpeciesData.Get(a.species);
            string quirk = sp != null && sp.quirk != "" ? " " + sp.quirk.Replace("{a}", a.name) : "";
            AddLog("bad", "CONTAINMENT BREACH: " + a.name + " is loose in the facility." + quirk);
            Remember(a, "Escaped containment. Regrets nothing.");
            if (!quiet)
            {
                // A loose specimen makes a modest mess of one nearby room.
                var home = RoomById(a.room);
                Room victim = null;
                if (home != null) victim = RoomAt(home.x - 1, home.y) ?? RoomAt(home.x + 2, home.y) ?? RoomAt(home.x, home.y - 1);
                if (victim != null && victim.def != "command" && victim.state == "active") DamageRoom(victim, 15);
                Dave("breach", "a", a.name);
                Toast("Containment breach: " + a.name + " is loose!", "bad");
                Sfx("alarm");
                Emit("haptic", "heavy");
            }
            Touch();
        }

        void ReturnHome(Alien a, string logLine)
        {
            // Only a loose specimen is freed: a recapture battle can finish after it has already wandered home and
            // been put to work, and that job's busy marker must survive.
            if (a.busy == "loose") a.busy = "";
            a.looseUntil = 0;
            if (RoomById(a.room) == null) a.room = EmptiestContainment();
            if (logLine != null) AddLog("good", logLine);
            Touch();
        }

        public List<Alien> LooseAliens()
        {
            var l = new List<Alien>();
            for (int i = 0; i < S.aliens.Count; i++) if (S.aliens[i].busy == "loose") l.Add(S.aliens[i]);
            return l;
        }

        /// <summary>Latest behaviour note for the specimen file: personality-driven flavour.</summary>
        public string BehaviourNote(Alien a)
        {
            var persona = SpeciesData.Persona(a.persona);
            var sp = SpeciesData.Get(a.species);
            uint pick = Rng.Mix((uint)a.id * 2654435761u, (uint)(S.day.survivalDay + S.clock / 3600000));
            string t = (pick & 1) == 0 && sp != null && sp.quirk != "" ? sp.quirk : (persona != null ? persona.behaviour : "");
            return t.Replace("{a}", a.name);
        }

        /// <summary>Releases a specimen back into the wild (the only way one ever leaves). Returns some DNA.</summary>
        public bool ReleaseAlien(Alien a)
        {
            if (a == null || a.busy != "" || a.favourite) return false;
            if (!S.aliens.Contains(a)) return false;      // already released (stale reference): no second DNA sample
            if (InFight(Ref(a))) return false;            // still in a pending battle's squad (see ReleaseBlocker)
            if (a.work >= 0) PostAlien(a.id, -1);
            S.xpFrac.Remove(Ref(a));
            ReleaseItemsOf(Ref(a));
            S.aliens.Remove(a);
            Gain("dna", 10 + a.level * 4 + AlienRarity(a) * 15, true);
            AddLog("info", a.name + " has been released into the wasteland with a packed lunch.");
            Touch();
            return true;
        }
    }
}
