using System;
using System.Collections.Generic;

namespace Area69
{
    public sealed class StatusInst
    {
        public string id;
        public int turns;
        public float val;
    }

    /// <summary>One combatant. Built by Game.Battles from a unit, an enemy definition or a defence structure.</summary>
    public sealed class Fighter
    {
        public int idx;
        public string refId = "";       // "h3" / "a2" / "r1" for the player's units, "" otherwise
        public string defId = "";       // enemy id, species id, robot model or structure id (drives the portrait)
        public string name = "", kind = "beast", element = "FLESH";
        public int side, row, level = 1;
        public float maxHp, hp, atk, def, spd, wits, healPow;
        public float crit, evade, pen;
        public List<string> abilities = new List<string>();
        public Dictionary<string, int> cd = new Dictionary<string, int>();
        public List<StatusInst> st = new List<StatusInst>();
        public ModBag mods = new ModBag();
        public bool boss, flying, summoned, structure;
        public string fear = "";
        public int kills;
        public float dealt, taken, healed;
        public bool usedRevive, usedLastStand, usedMedicRevive, fled;

        public bool Alive { get { return hp > 0 && !fled; } }
        public bool Machine { get { return kind == "robot" || kind == "structure" || mods.Get("ismachine") > 0; } }
        public float HpFrac { get { return maxHp <= 0 ? 0 : Math.Max(0f, hp / maxHp); } }

        public StatusInst Status(string id)
        {
            for (int i = 0; i < st.Count; i++) if (st[i].id == id) return st[i];
            return null;
        }

        public bool Has(string id) { return Status(id) != null; }

        public bool HasSpecial(string special)
        {
            for (int i = 0; i < abilities.Count; i++)
            {
                var a = AbilityData.Get(abilities[i]);
                if (a != null && a.type == "passive" && a.special == special) return true;
            }
            return false;
        }
    }

    /// <summary>Something that happened, in order. The battle screen animates these; reports summarise them.</summary>
    public sealed class BattleEvent
    {
        public string type = "";        // round | wave | use | hit | miss | heal | shield | status | resist | dot | skip | death | revive | summon | expire | text | end
        public int src = -1, dst = -1;
        public float amount;
        public bool crit;
        public float matchup = 1f;
        public string ability = "", status = "", text = "";
    }

    public sealed class AbilityOption
    {
        public AbilityDef def;
        public int cooldown;            // turns until ready (0 = usable)
        public bool needsTarget;
        public bool targetsAllies;
    }

    /// <summary>
    /// The turn-based battle engine. Deterministic for a given seed and sequence of choices, with no
    /// knowledge of the wider game: Game.Battles builds the fighters and applies the outcome.
    /// </summary>
    public sealed class Battle
    {
        public readonly List<Fighter> units = new List<Fighter>();
        public readonly List<BattleEvent> events = new List<BattleEvent>();
        public readonly List<List<Fighter>> waves = new List<List<Fighter>>();   // enemy waves still to come
        public readonly ModBag[] sideMods = { new ModBag(), new ModBag() };
        public Rng rng;
        public string kind = "patrol", modifier = "", doctrine = "balanced", title = "";
        /// <summary>Environmental hazard of the place being fought in (LocDef.hazard: rad | tox | dark | ai | open | void), "" at home.</summary>
        public string hazard = "";
        public int round, wave = 1, totalWaves = 1, maxRounds;
        public bool over, timedOut;
        /// <summary>The squad chose to withdraw (as opposed to the fight running out of rounds). timedOut is set in both cases.</summary>
        public bool withdrew;
        public int winner = -1;         // 0 = player, 1 = enemy
        public Fighter Current;
        public int captureBonus, lootBonus;

        readonly List<int> order = new List<int>();
        int orderPos;
        readonly List<int> extraTurns = new List<int>();

        /// <summary>
        /// Where the player's inputs are written as the fight is driven (null = not recorded). Game points this at the
        /// saved PendingBattle.journal, so whatever is on disk can always be replayed to the exact position.
        /// </summary>
        public BattleJournal journal;
        /// <summary>Most entries a journal holds. A fight cannot reach it inside the round limit with a normal squad;
        /// if one ever does, recording stops and a resumed fight picks up from that point.</summary>
        public const int JournalCap = 1500;
        bool replaying;

        public Battle(uint seed)
        {
            rng = new Rng(seed);
            maxRounds = Balance.Cur.maxRounds;
        }

        // ------------------------------------------------------------------ setup

        public Fighter Add(Fighter f)
        {
            f.idx = units.Count;
            if (f.hp <= 0) f.hp = f.maxHp;
            units.Add(f);
            return f;
        }

        public void AddWave(List<Fighter> enemies) { waves.Add(enemies); totalWaves = 1 + waves.Count; }

        BattleEvent Ev(string type, Fighter src = null, Fighter dst = null, float amount = 0, string ability = "", string status = "", string text = "")
        {
            var e = new BattleEvent { type = type, src = src != null ? src.idx : -1, dst = dst != null ? dst.idx : -1, amount = amount, ability = ability, status = status, text = text };
            events.Add(e);
            return e;
        }

        public void Begin()
        {
            round = 0;
            for (int i = 0; i < units.Count; i++) OnEnter(units[i]);
            NewRound();
        }

        void OnEnter(Fighter f)
        {
            if (f.mods.Get("ghost") > 0) AddStatus(f, f, "cloak", 1, 0, true);
            if (modifier == "blackout" && f.side == 0 && !f.structure) AddStatus(null, f, "slow", 3, 0.15f, true);
            // Phobias: a human who meets their fear starts the fight rattled.
            if (f.fear != "" && f.mods.Get("fearless") <= 0)
            {
                // Fears of a place rather than of an opponent: the dark, the open sky.
                if (HazardFearTriggered(f.fear)) { AddStatus(null, f, "fear", 3, 0.2f, true); Ev("text", f, null, 0, "", "", f.name + " is afraid of " + FearName(f.fear).ToLowerInvariant() + "."); return; }
                for (int i = 0; i < units.Count; i++)
                {
                    var o = units[i];
                    if (o.side == f.side || !o.Alive) continue;
                    if (FearTriggered(f.fear, o)) { AddStatus(null, f, "fear", 3, 0.2f, true); Ev("text", f, null, 0, "", "", f.name + " is afraid of " + FearName(f.fear).ToLowerInvariant() + "."); break; }
                }
            }
        }

        static string FearName(string fearId) { var d = HumanData.Fear(fearId); return d != null ? d.name : "that"; }

        /// <summary>
        /// "haz:" fears fire where the battlefield itself has that hazard. A blackout siege counts as the dark
        /// and an air raid as the open sky, so both phobias can also matter at home.
        /// </summary>
        bool HazardFearTriggered(string fearId)
        {
            var d = HumanData.Fear(fearId);
            if (d == null || string.IsNullOrEmpty(d.trigger) || !d.trigger.StartsWith("haz:")) return false;
            string h = d.trigger.Substring(4);
            if (hazard != "" && hazard == h) return true;
            return (h == "dark" && modifier == "blackout") || (h == "open" && modifier == "airraid");
        }

        static bool FearTriggered(string fearId, Fighter enemy)
        {
            var d = HumanData.Fear(fearId);
            if (d == null || string.IsNullOrEmpty(d.trigger)) return false;
            string t = d.trigger;
            if (t.StartsWith("el:")) return enemy.element == t.Substring(3);
            if (t.StartsWith("sp:")) return enemy.defId == t.Substring(3) || (t == "sp:goose" && enemy.defId == "swanfoe");
            if (t.StartsWith("kind:")) return enemy.kind == t.Substring(5) || (t == "kind:robot" && enemy.Machine);
            if (t.StartsWith("gene:")) return enemy.mods.Get("gene." + t.Substring(5)) > 0;
            return false;
        }

        // ------------------------------------------------------------------ queries

        /// <summary>
        /// Who acts next, in order, for the rest of this round: the unit whose turn it is first (when one has been
        /// given the turn), then any queued extra turns, then the remainder of the initiative order. Units that are
        /// down are left out. Read-only: asking changes nothing. The list is exact for the current round; the next
        /// round's order is rolled when it starts.
        /// </summary>
        public List<Fighter> Upcoming(int max)
        {
            var list = new List<Fighter>();
            if (over || max <= 0) return list;
            if (Current != null) list.Add(Current);
            for (int i = 0; i < extraTurns.Count && list.Count < max; i++) { var f = units[extraTurns[i]]; if (f.Alive) list.Add(f); }
            for (int i = orderPos; i < order.Count && list.Count < max; i++) { var f = units[order[i]]; if (f.Alive && f != Current) list.Add(f); }
            return list;
        }

        public List<Fighter> Side(int side, bool aliveOnly = true)
        {
            var l = new List<Fighter>();
            for (int i = 0; i < units.Count; i++) if (units[i].side == side && (!aliveOnly || units[i].Alive)) l.Add(units[i]);
            return l;
        }

        public int AliveCount(int side)
        {
            int n = 0;
            for (int i = 0; i < units.Count; i++) if (units[i].side == side && units[i].Alive) n++;
            return n;
        }

        float Spd(Fighter f)
        {
            float s = f.spd;
            var haste = f.Status("haste"); if (haste != null) s *= 1f + (haste.val > 0 ? haste.val : 0.3f);
            var slow = f.Status("slow"); if (slow != null) s *= 1f - (slow.val > 0 ? slow.val : 0.3f);
            var bored = f.Status("bored"); if (bored != null) s *= 0.8f;
            if (f.Has("tangle")) s *= 0.01f;
            return s;
        }

        public List<AbilityOption> Options(Fighter f)
        {
            var list = new List<AbilityOption>();
            for (int i = 0; i < f.abilities.Count; i++)
            {
                var a = AbilityData.Get(f.abilities[i]);
                if (a == null || a.type == "passive") continue;
                int c; f.cd.TryGetValue(a.id, out c);
                bool ally = a.type == "heal" || a.type == "shield" || a.type == "buff";
                list.Add(new AbilityOption { def = a, cooldown = c, needsTarget = a.target == "one" || a.target == "row" || a.target == "ally", targetsAllies = ally || a.target == "ally" });
            }
            return list;
        }

        static bool Friendly(AbilityDef a) { return a.type == "heal" || a.type == "shield" || a.type == "buff" || a.type == "summon"; }

        /// <summary>Legal targets for an ability (empty when it needs none or nothing is in reach).</summary>
        public List<Fighter> Targets(Fighter f, AbilityDef a)
        {
            var list = new List<Fighter>();
            if (a.target == "self") { list.Add(f); return list; }
            if (Friendly(a))
            {
                for (int i = 0; i < units.Count; i++)
                {
                    var u = units[i];
                    if (u.side != f.side || !u.Alive) continue;
                    if (a.special == "machineheal" && a.target == "ally" && !u.Machine && AnyMachine(f.side)) continue;
                    list.Add(u);
                }
                return list;
            }
            int foe = 1 - f.side;
            var all = Side(foe);
            if (all.Count == 0) return list;
            bool area = a.target == "all" || a.target == "everyone";
            if (area) return all;

            // Taunts force single-target attention.
            var taunters = new List<Fighter>();
            for (int i = 0; i < all.Count; i++) if (all[i].Has("taunt")) taunters.Add(all[i]);
            if (taunters.Count > 0 && a.target == "one") return taunters;

            var visible = new List<Fighter>();
            for (int i = 0; i < all.Count; i++) if (!all[i].Has("cloak")) visible.Add(all[i]);
            if (visible.Count == 0) visible = all;

            bool reachesAll = a.reach != "melee" || a.special == "anyrow" || f.flying || (modifier == "tunnels" && f.side == 1);
            if (!reachesAll)
            {
                var front = new List<Fighter>();
                for (int i = 0; i < visible.Count; i++) if (visible[i].row == 0) front.Add(visible[i]);
                if (front.Count > 0) return front;
            }
            return visible;
        }

        bool AnyMachine(int side)
        {
            for (int i = 0; i < units.Count; i++) if (units[i].side == side && units[i].Alive && units[i].Machine) return true;
            return false;
        }

        List<Fighter> Resolve(Fighter f, AbilityDef a, Fighter target)
        {
            var list = new List<Fighter>();
            bool friendly = Friendly(a);
            switch (a.target)
            {
                case "self": list.Add(f); break;
                case "ally": if (target != null && target.Alive) list.Add(target); else list.Add(f); break;
                case "allies": list.AddRange(Side(f.side)); break;
                case "everyone": for (int i = 0; i < units.Count; i++) if (units[i].Alive && units[i] != f) list.Add(units[i]); break;
                case "all": list.AddRange(Side(friendly ? f.side : 1 - f.side)); break;
                case "row":
                {
                    if (target == null) break;
                    var foes = Side(target.side);
                    for (int i = 0; i < foes.Count; i++) if (foes[i].row == target.row) list.Add(foes[i]);
                    break;
                }
                default: if (target != null && target.Alive) list.Add(target); break;
            }
            return list;
        }

        // ------------------------------------------------------------------ round / turn flow

        void NewRound()
        {
            round++;
            if (round > maxRounds)
            {
                // Out of rounds: nobody won. Recorded as "not a victory" (winner 1) so callers that only ask
                // "did we win?" keep working; timedOut without withdrew tells a stalemate from a retreat.
                timedOut = true;
                Ev("text", null, null, 0, "", "", "Neither side can finish it. The fighting peters out.");
                Finish(1);
                return;
            }
            Ev("round", null, null, round);
            order.Clear();
            var alive = new List<Fighter>();
            for (int i = 0; i < units.Count; i++) if (units[i].Alive) alive.Add(units[i]);
            // Stable, deterministic initiative: speed with a little jitter; "first strike" jumps the queue in round one.
            var keys = new Dictionary<int, float>();
            for (int i = 0; i < alive.Count; i++)
            {
                float k = Spd(alive[i]) * rng.Range(0.9f, 1.1f);
                if (round == 1 && alive[i].mods.Get("firststrike") > 0) k += 10000f;
                keys[alive[i].idx] = k;
            }
            alive.Sort((x, y) => { int c = keys[y.idx].CompareTo(keys[x.idx]); return c != 0 ? c : x.idx.CompareTo(y.idx); });
            for (int i = 0; i < alive.Count; i++) order.Add(alive[i].idx);
            orderPos = 0;
            if (modifier == "regenerate")
                for (int i = 0; i < units.Count; i++) { var u = units[i]; if (u.side == 1 && u.Alive && u.hp < u.maxHp) Heal(null, u, u.maxHp * 0.04f, ""); }
            if (modifier == "airraid" && round % 3 == 0)
            {
                var back = Side(0);
                for (int i = 0; i < back.Count; i++) if (back[i].row == 1) Damage(null, back[i], back[i].maxHp * 0.06f, "", false, 1f);
                Ev("text", null, null, 0, "", "", "Air raid! The back row takes a pounding.");
                CheckEnd();
            }
        }

        /// <summary>
        /// Advances to the next unit that gets to act and returns it (also stored in <see cref="Current"/>).
        /// Returns null when the battle is over. The caller then calls <see cref="Act"/> or <see cref="AutoAct"/>.
        /// </summary>
        public Fighter Next()
        {
            // A turn that was handed out and never taken cannot be written down: stop the journal where it is exact.
            if (Current != null && Recording) journal.full = true;
            Current = null;
            for (int guard = 0; guard < 2000 && !over; guard++)
            {
                Fighter f;
                if (extraTurns.Count > 0) { f = units[extraTurns[0]]; extraTurns.RemoveAt(0); }
                else
                {
                    if (orderPos >= order.Count) { NewRound(); continue; }
                    f = units[order[orderPos++]];
                }
                if (!f.Alive) continue;
                if (!BeginTurn(f)) { EndTurn(f); CheckEnd(); continue; }
                if (f.Has("charm"))
                {
                    Remove(f, "charm");
                    var mates = Side(f.side);
                    mates.Remove(f);
                    if (mates.Count > 0)
                    {
                        var victim = mates[rng.Range(0, mates.Count)];
                        Ev("text", f, victim, 0, "", "", f.name + " is confused and turns on " + victim.name + "!");
                        var basic = AbilityData.Get(f.abilities.Count > 0 ? f.abilities[0] : "strike") ?? AbilityData.Get("strike");
                        Strike(f, victim, basic, 0.7f);
                    }
                    EndTurn(f); CheckEnd();
                    continue;
                }
                Current = f;
                if (Recording) journal.turnOpen = true;
                return f;
            }
            return null;
        }

        bool BeginTurn(Fighter f)
        {
            // Damage over time and regeneration.
            for (int i = f.st.Count - 1; i >= 0 && f.Alive; i--)
            {
                var s = f.st[i];
                if (s.id == "poison" || s.id == "burn" || s.id == "rad")
                {
                    if (f.Machine && s.id != "burn") continue;
                    float d = f.maxHp * (s.val > 0 ? s.val : 0.05f);
                    if (f.boss) d *= 0.4f;
                    f.hp = Math.Max(0, f.hp - d); f.taken += d;
                    Ev("dot", null, f, d, "", s.id);
                    // Death (or a revive, which clears every status) empties f.st: nothing is left to tick, and
                    // carrying on down the old indices would read past the end of the list.
                    if (f.hp <= 0) { OnDeath(null, f); break; }
                }
                else if (s.id == "regen") Heal(null, f, f.maxHp * (s.val > 0 ? s.val : 0.06f), "");
            }
            if (!f.Alive) return false;
            float regen = f.mods.Get("regen");
            if (regen > 0 && f.hp < f.maxHp) Heal(null, f, f.maxHp * regen, "");
            if (f.summoned)
            {
                var life = f.Status("summoned");
                if (life == null) { f.hp = 0; Ev("expire", null, f); return false; }
            }
            var bleed = f.Status("bleed");
            if (bleed != null)
            {
                float d = f.maxHp * (bleed.val > 0 ? bleed.val : 0.05f) * (f.boss ? 0.4f : 1f);
                f.hp = Math.Max(0, f.hp - d); f.taken += d;
                Ev("dot", null, f, d, "", "bleed");
                if (f.hp <= 0) { OnDeath(null, f); if (!f.Alive) return false; }
            }
            // Things that cost a turn.
            if (f.Has("shock")) { Remove(f, "shock"); Ev("skip", f, null, 0, "", "shock"); return false; }
            if (f.Has("pin")) { Ev("skip", f, null, 0, "", "pin"); return false; }
            if (f.Has("disrupt") && f.Machine) { Ev("skip", f, null, 0, "", "disrupt"); return false; }
            if (f.Has("bored") && rng.Chance(0.2f)) { Ev("skip", f, null, 0, "", "bored"); return false; }
            return true;
        }

        void EndTurn(Fighter f)
        {
            var keys = new List<string>(f.cd.Keys);
            for (int i = 0; i < keys.Count; i++) if (f.cd[keys[i]] > 0) f.cd[keys[i]]--;
            for (int i = f.st.Count - 1; i >= 0; i--)
            {
                var s = f.st[i];
                s.turns--;
                if (s.turns <= 0)
                {
                    f.st.RemoveAt(i);
                    if (s.id == "summoned") { f.hp = 0; Ev("expire", null, f); }
                }
            }
        }

        void Remove(Fighter f, string status)
        {
            for (int i = f.st.Count - 1; i >= 0; i--) if (f.st[i].id == status) f.st.RemoveAt(i);
        }

        void CheckEnd()
        {
            if (over) return;
            if (AliveCount(0) == 0) { Finish(1); return; }
            if (AliveCount(1) == 0)
            {
                if (waves.Count > 0)
                {
                    var next = waves[0];
                    waves.RemoveAt(0);
                    wave++;
                    Ev("wave", null, null, wave);
                    for (int i = 0; i < next.Count; i++) { Add(next[i]); OnEnter(next[i]); extraTurns.Remove(next[i].idx); }
                    // New arrivals act from the next round; let the current round finish for the defenders.
                }
                else Finish(0);
            }
        }

        void Finish(int who)
        {
            if (over) return;
            over = true; winner = who; Current = null;
            Ev("end", null, null, who);
        }

        /// <summary>The player's squad withdraws. Counts as a defeat, but nobody else gets hurt.</summary>
        public void Retreat()
        {
            if (over) return;
            if (journal != null && !replaying) journal.withdrew = true;
            for (int i = 0; i < units.Count; i++) if (units[i].side == 0 && units[i].Alive && !units[i].structure) units[i].fled = true;
            timedOut = true; withdrew = true;
            Ev("text", null, null, 0, "", "", "The squad makes a tactical withdrawal.");
            Finish(1);
        }

        // ------------------------------------------------------------------ acting

        public bool CanUse(Fighter f, AbilityDef a)
        {
            if (a == null || a.type == "passive" || !f.abilities.Contains(a.id)) return false;
            int c; f.cd.TryGetValue(a.id, out c);
            return c <= 0;
        }

        /// <summary>Performs the current unit's action and finishes its turn.</summary>
        public void Act(Fighter f, AbilityDef a, Fighter target)
        {
            if (over || f == null || !f.Alive) return;
            Note(f, (a != null ? a.id : "") + (target != null ? ">" + target.idx : ""));
            Perform(f, a, target);
        }

        void Perform(Fighter f, AbilityDef a, Fighter target)
        {
            if (!CanUse(f, a)) a = AbilityData.Get(f.abilities.Count > 0 ? f.abilities[0] : "strike") ?? AbilityData.Get("strike");
            var legal = Targets(f, a);
            bool needs = a.target == "one" || a.target == "row" || a.target == "ally";
            if (needs && (target == null || !legal.Contains(target)))
                target = legal.Count > 0 ? legal[0] : null;
            if (a.special == "random" && legal.Count > 0) target = legal[rng.Range(0, legal.Count)];
            Use(f, a, target);
            EndTurn(f);
            CheckEnd();
            if (!over && f.Alive && f.HasSpecial("actagain") && rng.Chance(0.25f))
            {
                Ev("text", f, null, 0, "", "", f.name + " acts again!");
                extraTurns.Insert(0, f.idx);
            }
            if (!over && f.Alive && f.structure && f.defId == "turret" && sideMods[f.side].Get("turretdouble") > 0 && !extraTurns.Contains(f.idx) && rng.Chance(0.5f)) extraTurns.Add(f.idx);
            Current = null;
        }

        void Use(Fighter f, AbilityDef a, Fighter target)
        {
            Ev("use", f, target, 0, a.id);
            if (a.cd > 0) f.cd[a.id] = a.cd + 1;
            var targets = Resolve(f, a, target);
            float power = a.power;
            if (a.id == "trap") power *= 1f + f.mods.Get("trapbonus");

            switch (a.type)
            {
                case "attack":
                    for (int i = 0; i < targets.Count; i++) AttackTarget(f, targets[i], a, power, targets.Count > 1);
                    break;
                case "debuff":
                    for (int i = 0; i < targets.Count; i++)
                    {
                        var t = targets[i];
                        if (!t.Alive) continue;
                        if (a.special == "breakshield" && t.Has("shield")) { Remove(t, "shield"); Ev("text", f, t, 0, "", "", t.name + "'s shield is stripped away."); }
                        if (power > 0) AttackTarget(f, t, a, power, targets.Count > 1);
                        else TryStatus(f, t, a);
                        if (a.special == "hackturn" && t.Alive && t.Machine && t.side != f.side)
                        {
                            float p = 0.25f + f.mods.Get("hackturn") + sideMods[f.side].Get("hack");
                            if (t.boss) p *= 0.3f;
                            if (rng.Chance(p)) AddStatus(f, t, "charm", 1, 0, false);
                        }
                        if (a.special == "capturebonus") captureBonus++;
                    }
                    break;
                case "heal":
                    for (int i = 0; i < targets.Count; i++)
                    {
                        var t = targets[i];
                        if (!t.Alive) continue;
                        float amt = power * f.healPow * 1.6f;
                        if (a.special == "machineheal") amt *= t.Machine ? 1f + f.mods.Get("machineheal") : 0.35f;
                        Heal(f, t, amt, a.id);
                        if (a.special == "cleanse" || f.mods.Get("cleanse") > 0) Cleanse(t);
                        if (a.status != "") AddStatus(f, t, a.status, a.turns, a.sval, false);
                    }
                    break;
                case "shield":
                    for (int i = 0; i < targets.Count; i++)
                    {
                        var t = targets[i];
                        if (!t.Alive) continue;
                        float amt = power * f.healPow * 1.3f;
                        var cur = t.Status("shield");
                        if (cur != null) { cur.val = Math.Max(cur.val, amt); cur.turns = Math.Max(cur.turns, 3); }
                        else t.st.Add(new StatusInst { id = "shield", turns = 3, val = amt });
                        Ev("shield", f, t, amt, a.id);
                    }
                    break;
                case "buff":
                    for (int i = 0; i < targets.Count; i++)
                    {
                        var t = targets[i];
                        if (!t.Alive) continue;
                        if (a.status != "")
                        {
                            // Shields granted as a status are a share of the target's own health.
                            if (a.status == "shield") { t.st.Add(new StatusInst { id = "shield", turns = a.turns, val = t.maxHp * a.sval }); Ev("shield", f, t, t.maxHp * a.sval, a.id); }
                            else AddStatus(f, t, a.status, a.turns, a.sval, false);
                        }
                        if (a.special == "alsorage") AddStatus(f, t, "rage", 2, 0.2f, false);
                        if (a.special == "smallheal") Heal(f, t, t.maxHp * 0.12f, a.id);
                        if (a.special == "actnow" && t != f && !extraTurns.Contains(t.idx)) { extraTurns.Insert(0, t.idx); if (f.mods.Get("freeaction") > 0 && !extraTurns.Contains(f.idx)) extraTurns.Add(f.idx); }
                    }
                    if (a.special == "taunt") AddStatus(f, f, "taunt", 2, 0, false);
                    if (a.special == "selfrage") AddStatus(f, f, "rage", 3, 0.3f, false);
                    break;
                case "summon":
                    Summon(f, a);
                    break;
            }
            if (a.type == "attack" && a.special == "taunt") AddStatus(f, f, "taunt", 2, 0, false);
            if (a.type == "debuff" && a.special == "taunt") AddStatus(f, f, "taunt", 2, 0, false);
            if (a.selfStatus != "" && f.Alive) AddStatus(f, f, a.selfStatus, a.selfTurns, a.selfVal, false);
            if (a.special == "selfdestruct" && f.Alive) { f.hp = 0; Ev("death", f, f); }
        }

        void AttackTarget(Fighter f, Fighter t, AbilityDef a, float power, bool area)
        {
            if (!t.Alive) return;
            if (a.special == "breakshield" && t.Has("shield")) { Remove(t, "shield"); Ev("text", f, t, 0, "", "", t.name + "'s shield shatters."); }
            bool any = false;
            int hits = Math.Max(1, a.hits);
            if (a.special == "perally") power *= Math.Max(1, AliveCount(f.side));
            for (int h = 0; h < hits && t.Alive && f.Alive; h++) any |= Strike(f, t, a, power, area);
            if (any && t.Alive) TryStatus(f, t, a);
            if (any && area && t.Alive && f.mods.Get("areastun") > 0 && rng.Chance(f.mods.Get("areastun"))) AddStatus(f, t, "shock", 1, 0, false);
            if (any && a.special == "sabotage" && t.Alive) AddStatus(f, t, "fear", 2, 0.2f, false);
            if (any && a.special == "steal") lootBonus++;
            if (a.special == "capturebonus") captureBonus++;
        }

        /// <summary>One hit. Returns false on a miss.</summary>
        bool Strike(Fighter f, Fighter t, AbilityDef a, float power, bool area = false)
        {
            var B = Balance.Cur;
            bool helpless = t.Has("pin") || t.Has("shock");
            if (a.special != "sure" && !helpless)
            {
                float ev = t.evade + (t.flying && a.reach == "melee" ? 0.12f : 0f);
                if (ev > 0 && rng.Chance(Math.Min(0.6f, ev))) { Ev("miss", f, t, 0, a.id); return false; }
            }
            float atk = f.atk;
            var rage = f.Status("rage"); if (rage != null) atk *= 1f + (rage.val > 0 ? rage.val : 0.3f);
            var fear = f.Status("fear"); if (fear != null) atk *= 1f - (fear.val > 0 ? fear.val : 0.2f);
            var tangle = f.Status("tangle"); if (tangle != null) atk *= 1f - (tangle.val > 0 ? tangle.val : 0.2f);
            if (f.Has("bored")) atk *= 0.8f;
            atk *= Math.Max(0.3f, 1f + sideMods[f.side].Get("atk"));

            float def = t.def;
            var guard = t.Status("guard"); if (guard != null) def *= 1f + (guard.val > 0 ? guard.val : 0.5f) * 2.5f;
            if (t.Has("rad")) def *= 0.75f;
            if (t.Has("disrupt") && t.Machine) def *= 0.7f;
            float pen = Math.Max(0f, Math.Min(1f, a.pen + f.pen));
            def *= 1f - pen;

            float dmg = power * 1.7f * atk * atk / Math.Max(1f, atk + def);
            string el = a.element != "" ? a.element : f.element;
            if (a.special == "randomelement") { string[] els = { "RAD", "MOIST", "SPARK", "MIND", "FLESH", "STEEL", "VOID", "ADMIN" }; el = els[rng.Range(0, els.Length)]; }
            float matchup = AbilityData.Matchup(el, t.element);
            dmg *= matchup;
            bool crit = rng.Chance(Math.Min(0.75f, f.crit));
            if (crit) dmg *= B.critMult + f.mods.Get("critdmg");
            var mark = t.Status("mark"); if (mark != null) dmg *= 1f + (mark.val > 0 ? mark.val : 0.25f) + sideMods[f.side].Get("markbonus");
            if (t.Machine) { if (a.special == "vsmachine") dmg *= 1.5f; dmg *= 1f + f.mods.Get("antirobot"); }
            if (t.kind == "alien" && f.side == 0) dmg *= 1f + sideMods[0].Get("vsalien");
            if (a.special == "execute" && t.HpFrac < 0.3f) dmg *= 2f;
            if (a.special == "sabotage" && t.structure) dmg *= 1.5f;
            if (t.boss) dmg *= 1f + f.mods.Get("bossdmg");
            if (t.row == 1) dmg *= 1f + f.mods.Get("backrow");
            if (area) dmg *= 1f + f.mods.Get("area");
            dmg *= rng.Range(0.9f, 1.1f);
            dmg = Math.Max(1f, dmg);

            float done = Damage(f, t, dmg, a.id, crit, matchup);
            if (a.special == "lifesteal" && done > 0 && f.Alive) Heal(f, f, done * 0.5f, a.id);
            if (a.reach == "melee" && f.Alive && f != t)
            {
                if (t.HasSpecial("radaura") && !f.Machine) AddStatus(t, f, "rad", 2, 0.05f, true);
                float thorns = t.mods.Get("thorns");
                if (thorns > 0 && done > 0) Damage(t, f, done * thorns, "", false, 1f);
            }
            else if (a.reach != "melee" && t.HasSpecial("refract") && done > 0 && f.Alive && f != t) Damage(t, f, done / 3f, "", false, 1f);
            return true;
        }

        /// <summary>Applies damage through shields. Returns the health actually lost.</summary>
        float Damage(Fighter src, Fighter t, float dmg, string ability, bool crit, float matchup)
        {
            if (!t.Alive || dmg <= 0) return 0;
            var shield = t.Status("shield");
            if (shield != null)
            {
                float absorbed = Math.Min(shield.val, dmg);
                shield.val -= absorbed; dmg -= absorbed;
                if (shield.val <= 0.5f) t.st.Remove(shield);
                if (dmg <= 0) { var e0 = Ev("hit", src, t, 0, ability); e0.text = "absorbed"; return 0; }
            }
            if (dmg >= t.hp && t.mods.Get("laststand") > 0 && !t.usedLastStand) { t.usedLastStand = true; dmg = Math.Max(0, t.hp - 1); Ev("text", null, t, 0, "", "", t.name + " refuses to go down!"); }
            t.hp = Math.Max(0, t.hp - dmg);
            t.taken += dmg;
            if (src != null) src.dealt += dmg;
            var e = Ev("hit", src, t, dmg, ability);
            e.crit = crit; e.matchup = matchup;
            if (t.hp <= 0) OnDeath(src, t);
            return dmg;
        }

        void OnDeath(Fighter src, Fighter t)
        {
            if (t.HasSpecial("revive") && !t.usedRevive)
            {
                t.usedRevive = true;
                t.hp = t.maxHp * 0.5f;
                t.st.Clear();
                Ev("revive", null, t, t.hp);
                return;
            }
            // A medic with the right training gets one ally back on their feet per battle.
            if (!t.summoned && !t.structure)
            {
                for (int i = 0; i < units.Count; i++)
                {
                    var m = units[i];
                    if (m.side != t.side || !m.Alive || m == t || m.usedMedicRevive || m.mods.Get("reviveally") <= 0) continue;
                    m.usedMedicRevive = true;
                    t.hp = t.maxHp * 0.3f;
                    t.st.Clear();
                    Ev("revive", m, t, t.hp);
                    return;
                }
            }
            Ev("death", src, t);
            if (src != null && src != t) src.kills++;
            t.st.Clear();
        }

        void Heal(Fighter src, Fighter t, float amount, string ability)
        {
            if (!t.Alive || amount <= 0) return;
            float before = t.hp;
            t.hp = Math.Min(t.maxHp, t.hp + amount);
            float done = t.hp - before;
            if (src != null) src.healed += done;
            if (done >= 1f) Ev("heal", src, t, done, ability);
        }

        void Cleanse(Fighter t)
        {
            for (int i = t.st.Count - 1; i >= 0; i--)
            {
                var d = AbilityData.Status(t.st[i].id);
                if (d != null && d.bad) t.st.RemoveAt(i);
            }
        }

        void TryStatus(Fighter f, Fighter t, AbilityDef a)
        {
            if (a.status == "" || !t.Alive) return;
            float chance = a.chance;
            if (a.id == "trap" && f.mods.Get("trapbonus") > 0) chance = 1f;
            if (!rng.Chance(chance)) return;
            AddStatus(f, t, a.status, a.turns, a.sval, false);
        }

        bool AddStatus(Fighter src, Fighter t, string id, int turns, float val, bool silent)
        {
            if (!t.Alive) return false;
            var def = AbilityData.Status(id);
            bool bad = def != null && def.bad;
            bool control = id == "shock" || id == "pin" || id == "disrupt" || id == "charm";
            if (bad)
            {
                if (id == "disrupt" && !t.Machine) return false;
                if ((id == "poison" || id == "rad") && t.Machine) return false;
                if (id == "fear" && t.mods.Get("fearless") > 0) return false;
                if (control)
                {
                    float resist = t.mods.Get("stunres") + (t.boss ? 0.5f : 0f) + (t.structure && id != "disrupt" ? 0.5f : 0f);
                    if (id == "disrupt" || id == "charm") resist += t.mods.Get("aires");
                    if (resist > 0 && rng.Chance(Math.Min(0.95f, resist))) { if (!silent) Ev("resist", src, t, 0, "", id); return false; }
                    if (t.boss) turns = Math.Min(turns, 1);
                }
            }
            var cur = t.Status(id);
            if (cur != null) { cur.turns = Math.Max(cur.turns, turns); cur.val = Math.Max(cur.val, val); }
            else t.st.Add(new StatusInst { id = id, turns = Math.Max(1, turns), val = val });
            if (!silent) Ev("status", src, t, val, "", id);
            return true;
        }

        void Summon(Fighter f, AbilityDef a)
        {
            if (Side(f.side).Count >= 7) { Ev("text", f, null, 0, "", "", "There's no room for reinforcements."); return; }
            float scale = a.power * (1f + f.mods.Get("summon"));
            var s = new Fighter
            {
                refId = "", side = f.side, row = a.special == "drone" ? 1 : f.row, level = f.level, element = a.special == "drone" ? "STEEL" : f.element,
                kind = a.special == "drone" ? "robot" : f.kind, defId = a.special == "drone" ? "secdrone" : f.defId,
                name = a.special == "drone" ? "Pocket Drone" : f.name + " (copy)",
                maxHp = Math.Max(10f, f.maxHp * scale), atk = f.atk * Math.Max(0.4f, scale + 0.2f), def = f.def * 0.7f, spd = f.spd * 1.05f, wits = f.wits, healPow = f.healPow * 0.5f,
                crit = f.crit, evade = f.evade, summoned = true, flying = a.special == "drone",
            };
            s.hp = s.maxHp;
            s.abilities.Add(a.special == "drone" ? "dronestrike" : (f.abilities.Count > 0 ? f.abilities[0] : "strike"));
            s.st.Add(new StatusInst { id = "summoned", turns = 3 + (f.mods.Get("summon") > 0 ? 1 : 0), val = 0 });
            Add(s);
            Ev("summon", f, s, 0, a.id);
        }

        // ------------------------------------------------------------------ AI

        float Estimate(Fighter f, Fighter t, AbilityDef a)
        {
            float atk = f.atk, def = t.def * (1f - Math.Max(0f, Math.Min(1f, a.pen + f.pen)));
            float d = a.power * 1.7f * atk * atk / Math.Max(1f, atk + def) * Math.Max(1, a.hits);
            d *= AbilityData.Matchup(a.element != "" ? a.element : f.element, t.element);
            if (t.Machine && a.special == "vsmachine") d *= 1.5f;
            if (a.special == "execute" && t.HpFrac < 0.3f) d *= 2f;
            if (t.Has("mark")) d *= 1.25f;
            return d;
        }

        /// <summary>Chooses and performs an action for the current unit (enemies, structures, auto-battle).</summary>
        public void AutoAct(Fighter f)
        {
            if (over || f == null || !f.Alive) return;
            Note(f, doctrine == "aggressive" ? "~a" : doctrine == "defensive" ? "~d" : "~b");
            string doc = f.side == 0 ? doctrine : "balanced";
            float aggro = doc == "aggressive" ? 1.25f : 1f, care = doc == "defensive" ? 1.4f : 1f;
            AbilityDef best = null; Fighter bestT = null; float bestV = -1;
            var allies = Side(f.side); var foes = Side(1 - f.side);
            for (int i = 0; i < f.abilities.Count; i++)
            {
                var a = AbilityData.Get(f.abilities[i]);
                if (a == null || !CanUse(f, a)) continue;
                var legal = Targets(f, a);
                float v = 0; Fighter pick = null;
                switch (a.type)
                {
                    case "attack":
                    case "debuff":
                    {
                        if (foes.Count == 0) break;
                        if (a.target == "all" || a.target == "everyone")
                        {
                            for (int k = 0; k < foes.Count; k++) v += a.power > 0 ? Math.Min(foes[k].hp, Estimate(f, foes[k], a)) : 0;
                            if (a.status != "") { int fresh = 0; for (int k = 0; k < foes.Count; k++) if (!foes[k].Has(a.status)) fresh++; v += f.atk * 0.45f * fresh * a.chance; }
                            if (a.target == "everyone") v *= allies.Count > 2 ? 0.5f : 1f;
                            if (a.special == "selfdestruct") v *= f.HpFrac < 0.35f ? 1.2f : 0.15f;
                        }
                        else
                        {
                            for (int k = 0; k < legal.Count; k++)
                            {
                                var t = legal[k];
                                float tv = 0;
                                if (a.target == "row") { for (int m = 0; m < foes.Count; m++) if (foes[m].row == t.row) tv += a.power > 0 ? Math.Min(foes[m].hp, Estimate(f, foes[m], a)) : 0; }
                                else
                                {
                                    float est = a.power > 0 ? Estimate(f, t, a) : 0;
                                    tv = Math.Min(t.hp, est) * (est >= t.hp ? 1.5f : 1f) * (1.25f - 0.4f * t.HpFrac);
                                }
                                if (a.status != "" && !t.Has(a.status)) tv += f.atk * 0.6f * a.chance * (a.status == "disrupt" && !t.Machine ? 0f : 1f);
                                if (tv > v) { v = tv; pick = t; }
                            }
                        }
                        v *= aggro;
                        break;
                    }
                    case "heal":
                    {
                        float amt = a.power * f.healPow * 1.6f;
                        if (a.target == "allies" || a.target == "all") { for (int k = 0; k < allies.Count; k++) v += Math.Min(allies[k].maxHp - allies[k].hp, amt); pick = f; }
                        else
                        {
                            var pool = a.target == "self" ? new List<Fighter> { f } : legal;
                            for (int k = 0; k < pool.Count; k++)
                            {
                                var t = pool[k];
                                float tv = Math.Min(t.maxHp - t.hp, amt * (a.special == "machineheal" && !t.Machine ? 0.35f : 1f));
                                if (t.HpFrac < 0.35f) tv *= 1.5f;
                                if (tv > v) { v = tv; pick = t; }
                            }
                        }
                        v *= 1.15f * care;
                        if (v < f.atk * 0.5f) v = 0;       // don't waste a turn topping up a scratch
                        break;
                    }
                    case "shield":
                    {
                        float amt = a.power * f.healPow * 1.3f;
                        var pool = a.target == "self" ? new List<Fighter> { f } : allies;
                        int need = 0;
                        for (int k = 0; k < pool.Count; k++) if (!pool[k].Has("shield")) need++;
                        v = amt * 0.55f * need * care;
                        pick = f;
                        break;
                    }
                    case "buff":
                    {
                        string st = a.status != "" ? a.status : a.selfStatus;
                        var pool = a.target == "self" ? new List<Fighter> { f } : (a.target == "ally" ? legal : allies);
                        if (a.target == "ally")
                        {
                            // Buff the hardest hitter who doesn't have it yet.
                            float top = -1;
                            for (int k = 0; k < pool.Count; k++) if (!pool[k].Has(st) && pool[k].atk > top && !pool[k].structure) { top = pool[k].atk; pick = pool[k]; }
                            v = pick != null ? pick.atk * 0.8f : 0;
                        }
                        else
                        {
                            int need = 0;
                            for (int k = 0; k < pool.Count; k++) if (st == "" || !pool[k].Has(st)) need++;
                            v = f.atk * 0.5f * need;
                            if (a.special == "taunt") v = f.Has("taunt") ? 0 : f.atk * (f.HpFrac > 0.5f ? 0.9f : 0.2f);
                            pick = f;
                        }
                        v *= care;
                        break;
                    }
                    case "summon":
                        v = Side(f.side).Count >= 6 ? 0 : f.atk * 1.3f;
                        pick = f;
                        break;
                }
                if (v <= 0) continue;
                v *= rng.Range(0.92f, 1.08f);
                if (v > bestV) { bestV = v; best = a; bestT = pick; }
            }
            if (best == null)
            {
                best = AbilityData.Get(f.abilities.Count > 0 ? f.abilities[0] : "strike") ?? AbilityData.Get("strike");
                var legal = Targets(f, best);
                bestT = legal.Count > 0 ? legal[rng.Range(0, legal.Count)] : null;
            }
            // Enemies are not perfectly ruthless: sometimes they just hit whoever is nearest.
            if (f.side == 1 && best.target == "one" && !Friendly(best) && rng.Chance(0.3f))
            {
                var legal = Targets(f, best);
                if (legal.Count > 0) bestT = legal[rng.Range(0, legal.Count)];
            }
            Perform(f, best, bestT);
        }

        /// <summary>Plays the battle out. With playerAuto false it stops whenever a player unit needs orders.</summary>
        public Fighter Run(bool playerAuto)
        {
            for (int guard = 0; guard < 5000 && !over; guard++)
            {
                var f = Current ?? Next();      // a unit already holding the turn (a resumed fight) goes first
                if (f == null) break;
                if (!playerAuto && TakesOrders(f)) return f;
                AutoAct(f);
            }
            return null;
        }

        // ------------------------------------------------------------------ journal: record and replay

        /// <summary>Whether this unit waits for the player's orders (the player's own: not a structure, not a summon).</summary>
        public static bool TakesOrders(Fighter f) { return f != null && f.side == 0 && !f.structure && !f.summoned; }

        bool Recording { get { return journal != null && !replaying && !journal.full; } }

        /// <summary>Writes one completed turn to the journal. Only turns driven the documented way (Next, then Act or
        /// AutoAct on the unit it returned) can be replayed, so anything else closes the journal instead.</summary>
        void Note(Fighter f, string entry)
        {
            if (!Recording) return;
            if (f != Current) { journal.full = true; return; }
            if (TakesOrders(f))
            {
                if (journal.inputs.Count >= JournalCap) { journal.full = true; return; }
                journal.inputs.Add(entry);
            }
            journal.acts++;
            journal.turnOpen = false;
        }

        /// <summary>
        /// Brings a battle that has just begun to the position a journal describes, then keeps recording into that
        /// journal. The battle must have the seed and the fighters of the one that wrote it (see Snapshot / Restore);
        /// the engine is deterministic, so the same inputs give the same fight. Returns false when the journal does
        /// not fit this battle (it ends early or asks for more orders than were written); the battle is then in an
        /// undefined position and should be thrown away.
        /// </summary>
        public bool Replay(BattleJournal j)
        {
            if (j == null) return true;
            bool ok = true;
            string keep = doctrine;
            replaying = true;
            try
            {
                int next = 0;
                for (int n = 0; n < j.acts && ok; n++)
                {
                    var f = Next();
                    if (f == null) { ok = false; break; }
                    if (!TakesOrders(f)) { AutoAct(f); continue; }
                    if (next >= j.inputs.Count) { ok = false; break; }
                    string e = j.inputs[next++] ?? "";
                    if (e.StartsWith("~"))
                    {
                        doctrine = e == "~a" ? "aggressive" : e == "~d" ? "defensive" : "balanced";
                        AutoAct(f);
                    }
                    else
                    {
                        int cut = e.IndexOf('>');
                        int ti = -1;
                        if (cut >= 0 && !int.TryParse(e.Substring(cut + 1), out ti)) ti = -1;
                        Act(f, AbilityData.Get(cut >= 0 ? e.Substring(0, cut) : e), ti >= 0 && ti < units.Count ? units[ti] : null);
                    }
                }
                if (ok && next != j.inputs.Count) ok = false;
                if (ok && !over)
                {
                    if (j.withdrew) Retreat();
                    else if (j.turnOpen) ok = Next() != null;
                }
            }
            finally { replaying = false; doctrine = keep; }
            journal = j;
            return ok;
        }

        // ------------------------------------------------------------------ snapshot: both sides as they stood before Begin()

        const char FS = '\u001f', LS = '\u001e', KS = '\u001d';
        const string SnapshotTag = "A69B1";

        static string Clean(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.IndexOf(FS) < 0 && s.IndexOf(LS) < 0 && s.IndexOf(KS) < 0 ? s : s.Replace(FS, ' ').Replace(LS, ' ').Replace(KS, ' ');
        }

        static string F(float v) { return v.ToString("R", System.Globalization.CultureInfo.InvariantCulture); }
        static float PF(string s) { return float.Parse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture); }
        static int PI(string s) { return int.Parse(s, System.Globalization.CultureInfo.InvariantCulture); }

        static string PackMods(ModBag m)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var kv in m.d)
            {
                if (sb.Length > 0) sb.Append(LS);
                sb.Append(Clean(kv.Key)).Append(KS).Append(F(kv.Value));
            }
            return sb.ToString();
        }

        static void UnpackMods(string text, ModBag into)
        {
            if (string.IsNullOrEmpty(text)) return;
            string[] parts = text.Split(LS);
            for (int i = 0; i < parts.Length; i++)
            {
                int cut = parts[i].IndexOf(KS);
                if (cut > 0) into.d[parts[i].Substring(0, cut)] = PF(parts[i].Substring(cut + 1));
            }
        }

        static string PackFighter(string where, Fighter f)
        {
            string flags = (f.boss ? "1" : "0") + (f.flying ? "1" : "0") + (f.summoned ? "1" : "0") + (f.structure ? "1" : "0");
            string[] v =
            {
                where, Clean(f.refId), Clean(f.defId), Clean(f.name), Clean(f.kind), Clean(f.element),
                f.side.ToString(), f.row.ToString(), f.level.ToString(),
                F(f.maxHp), F(f.hp), F(f.atk), F(f.def), F(f.spd), F(f.wits), F(f.healPow), F(f.crit), F(f.evade), F(f.pen),
                flags, Clean(f.fear), string.Join(LS.ToString(), f.abilities.ToArray()), PackMods(f.mods),
            };
            return string.Join(FS.ToString(), v);
        }

        static Fighter UnpackFighter(string[] v)
        {
            var f = new Fighter
            {
                refId = v[1], defId = v[2], name = v[3], kind = v[4], element = v[5],
                side = PI(v[6]), row = PI(v[7]), level = PI(v[8]),
                maxHp = PF(v[9]), hp = PF(v[10]), atk = PF(v[11]), def = PF(v[12]), spd = PF(v[13]), wits = PF(v[14]), healPow = PF(v[15]),
                crit = PF(v[16]), evade = PF(v[17]), pen = PF(v[18]),
                boss = v[19][0] == '1', flying = v[19][1] == '1', summoned = v[19][2] == '1', structure = v[19][3] == '1',
                fear = v[20],
            };
            if (v[21].Length > 0) f.abilities.AddRange(v[21].Split(LS));
            UnpackMods(v[22], f.mods);
            return f;
        }

        /// <summary>
        /// Everything this battle was built from, as opaque text lines: a header, every fighter on the field and every
        /// fighter still to arrive. Take it before <see cref="Begin"/>; <see cref="Restore"/> with the same seed then
        /// gives a battle that plays out identically. The text is this class's own business: nothing else reads it.
        /// </summary>
        public List<string> Snapshot()
        {
            var lines = new List<string>();
            string[] head = { SnapshotTag, Clean(kind), Clean(title), Clean(modifier), Clean(hazard), Clean(doctrine), maxRounds.ToString(), PackMods(sideMods[0]), PackMods(sideMods[1]) };
            lines.Add(string.Join(FS.ToString(), head));
            for (int i = 0; i < units.Count; i++) lines.Add(PackFighter("u", units[i]));
            for (int w = 0; w < waves.Count; w++)
                for (int i = 0; i < waves[w].Count; i++) lines.Add(PackFighter("w" + w, waves[w][i]));
            return lines;
        }

        /// <summary>Rebuilds a battle from <see cref="Snapshot"/> text. Returns null when the text is not a snapshot
        /// this build can read (an older or damaged save), in which case the caller builds the fight afresh.</summary>
        public static Battle Restore(uint seed, IList<string> lines)
        {
            if (lines == null || lines.Count < 2) return null;
            try
            {
                string[] head = (lines[0] ?? "").Split(FS);
                if (head.Length != 9 || head[0] != SnapshotTag) return null;
                var b = new Battle(seed) { kind = head[1], title = head[2], modifier = head[3], hazard = head[4], doctrine = head[5], maxRounds = PI(head[6]) };
                UnpackMods(head[7], b.sideMods[0]);
                UnpackMods(head[8], b.sideMods[1]);
                var reserve = new List<List<Fighter>>();
                for (int i = 1; i < lines.Count; i++)
                {
                    string[] v = (lines[i] ?? "").Split(FS);
                    if (v.Length != 23 || v[19].Length != 4) return null;
                    var f = UnpackFighter(v);
                    if (v[0] == "u") { b.Add(f); continue; }
                    if (!v[0].StartsWith("w")) return null;
                    int w = PI(v[0].Substring(1));
                    if (w < 0 || w > 64) return null;
                    while (reserve.Count <= w) reserve.Add(new List<Fighter>());
                    reserve[w].Add(f);
                }
                for (int w = 0; w < reserve.Count; w++) if (reserve[w].Count > 0) b.AddWave(reserve[w]);
                if (b.AliveCount(0) == 0 || b.AliveCount(1) == 0) return null;
                return b;
            }
            catch (Exception) { return null; }
        }
    }
}
