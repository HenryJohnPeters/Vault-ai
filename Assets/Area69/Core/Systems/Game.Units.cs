using System;
using System.Collections.Generic;

namespace Area69
{
    /// <summary>A bag of named numeric modifiers. Missing keys read as zero.</summary>
    public class ModBag
    {
        public readonly Dictionary<string, float> d = new Dictionary<string, float>();

        public float Get(string key)
        {
            float v;
            return d.TryGetValue(key, out v) ? v : 0f;
        }

        public void Add(string key, float v)
        {
            float cur;
            d.TryGetValue(key, out cur);
            d[key] = cur + v;
        }

        public void AddAll(Dictionary<string, float> src, float scale = 1f)
        {
            if (src == null) return;
            foreach (var kv in src) Add(kv.Key, kv.Value * scale);
        }
    }

    /// <summary>
    /// Everything derived about one unit: combat numbers, abilities and its modifier bag.
    /// Built on demand from persistent state and cached until something structural changes.
    /// </summary>
    public sealed class UnitStats : ModBag
    {
        public string kind = "human";       // human | alien | robot
        public string element = "FLESH";
        public int row;                     // 0 front, 1 back
        public int level = 1;
        public float hp, atk, def, spd, wits, healPow;
        public List<string> abilities = new List<string>();
        /// <summary>A single headline number for squad-strength comparisons.</summary>
        public float Power { get { return (float)Math.Round((atk * 2.2f + def * 1.2f + hp * 0.22f + spd * 0.8f) * (1f + abilities.Count * 0.04f)); } }
    }

    public sealed partial class Game
    {
        int statVer;
        readonly Dictionary<string, UnitStats> statCache = new Dictionary<string, UnitStats>();
        readonly Dictionary<string, int> statCacheVer = new Dictionary<string, int>();
        /// <summary>Part-points of on-the-job experience. Lives in the save so a reload never loses or repeats any.</summary>
        Dictionary<string, float> xpFrac { get { return S.xpFrac; } }

        // ------------------------------------------------------------------ lookup

        public Human HumanById(int id)
        {
            var l = S.humans;
            for (int i = 0; i < l.Count; i++) if (l[i].id == id) return l[i];
            return null;
        }

        public Alien AlienById(int id)
        {
            var l = S.aliens;
            for (int i = 0; i < l.Count; i++) if (l[i].id == id) return l[i];
            return null;
        }

        public Robot RobotById(int id)
        {
            var l = S.robots;
            for (int i = 0; i < l.Count; i++) if (l[i].id == id) return l[i];
            return null;
        }

        public Item ItemById(int id)
        {
            if (id < 0) return null;
            var l = S.items;
            for (int i = 0; i < l.Count; i++) if (l[i].id == id) return l[i];
            return null;
        }

        public static string Ref(Human h) { return "h" + h.id; }
        public static string Ref(Alien a) { return "a" + a.id; }
        public static string Ref(Robot r) { return "r" + r.id; }

        static int RefId(string unitRef)
        {
            int id;
            return unitRef != null && unitRef.Length > 1 && int.TryParse(unitRef.Substring(1), out id) ? id : -1;
        }

        public Human HumanRef(string r) { return r != null && r.StartsWith("h") ? HumanById(RefId(r)) : null; }
        public Alien AlienRef(string r) { return r != null && r.StartsWith("a") ? AlienById(RefId(r)) : null; }
        public Robot RobotRef(string r) { return r != null && r.StartsWith("r") ? RobotById(RefId(r)) : null; }

        public bool UnitExists(string r) { return HumanRef(r) != null || AlienRef(r) != null || RobotRef(r) != null; }

        public string UnitName(string r)
        {
            var h = HumanRef(r); if (h != null) return h.name;
            var a = AlienRef(r); if (a != null) return a.name;
            var b = RobotRef(r); if (b != null) return b.name;
            return "Somebody";
        }

        public int UnitLevel(string r)
        {
            var h = HumanRef(r); if (h != null) return h.level;
            var a = AlienRef(r); if (a != null) return a.level;
            var b = RobotRef(r); if (b != null) return b.level;
            return 1;
        }

        public string UnitBusy(string r)
        {
            var h = HumanRef(r); if (h != null) return h.busy;
            var a = AlienRef(r); if (a != null) return a.busy;
            var b = RobotRef(r); if (b != null) return b.busy;
            return "";
        }

        void SetBusy(string r, string busy)
        {
            var h = HumanRef(r); if (h != null) { h.busy = busy; Touch(); return; }
            var a = AlienRef(r); if (a != null) { a.busy = busy; Touch(); return; }
            var b = RobotRef(r); if (b != null) { b.busy = busy; Touch(); }
        }

        public long UnitInjuredUntil(string r)
        {
            var h = HumanRef(r); if (h != null) return h.injuredUntil;
            var a = AlienRef(r); if (a != null) return a.injuredUntil;
            var b = RobotRef(r); if (b != null) return b.injuredUntil;
            return 0;
        }

        /// <summary>Free, healthy, at home and not committed to a pending battle: may be sent on a mission or put in a squad.</summary>
        public bool UnitReady(string r) { return UnitFit(r) && !InFight(r); }

        /// <summary>Free, healthy and at home, whether or not it is in the pending battle.</summary>
        bool UnitFit(string r)
        {
            if (!UnitExists(r)) return false;
            return UnitBusy(r) == "" && UnitInjuredUntil(r) <= S.clock;
        }

        /// <summary>
        /// Why a unit is not <see cref="UnitReady"/>, in words the Director can act on (null = it is ready): out on
        /// an expedition (and when it is due back), in training or in the laboratory (and for how long), loose,
        /// injured (and until when), or in the middle of a fight.
        /// </summary>
        static readonly string[] NameNumerals = { "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI", "XII" };

        /// <summary>
        /// A name nobody else has: the name itself when it is free, otherwise the name with the first unused
        /// numeral ("Brenda Okafor II"), and past XII a plain number. Used wherever a unit is named by the game,
        /// so two living units of one kind never share a name.
        /// </summary>
        static string UniqueName(string name, Func<string, bool> taken)
        {
            if (!taken(name)) return name;
            for (int i = 0; i < NameNumerals.Length; i++) if (!taken(name + " " + NameNumerals[i])) return name + " " + NameNumerals[i];
            for (int n = 13; ; n++) if (!taken(name + " " + n)) return name + " " + n;
        }

        public string UnitBusyReason(string r)
        {
            if (!UnitExists(r)) return "Unknown unit.";
            string name = r.StartsWith("h") ? First(UnitName(r)) : UnitName(r);
            string busy = UnitBusy(r);
            if (busy.StartsWith("exp:"))
            {
                var e = ExpeditionById(ParseInt(busy.Substring(4)));
                var loc = e != null ? WorldData.Loc(e.loc) : null;
                return name + " is out on an expedition" + (loc != null ? " to " + loc.name : "") + (e != null && e.state == "out" ? ", due back in " + Fmt.Time(Remaining(e)) + "." : ".");
            }
            if (busy.StartsWith("job:"))
            {
                var j = JobById(ParseInt(busy.Substring(4)));
                string what = j == null ? "busy" : j.kind == "train" ? "already training" : j.kind == "mutate" ? "in the Genetics Laboratory" : j.kind == "breed" ? "in the Breeding Chamber" : "busy";
                string when = j == null ? "." : j.done ? " and waiting to be collected." : " for another " + Fmt.Time(Remaining(j)) + ".";
                return name + " is " + what + when;
            }
            if (busy == "loose") return name + " is loose in the facility. Catch it first.";
            if (busy != "") return name + " is busy.";
            long until = UnitInjuredUntil(r);
            if (until > S.clock) return name + " is injured: " + (r.StartsWith("r") ? "in the repair bay" : "in the infirmary") + " for another " + Fmt.Time((until - S.clock) / 1000.0) + ".";
            if (InFight(r)) return name + " is in the middle of a fight. Finish the battle first.";
            return null;
        }

        /// <summary>Marks a person, specimen or robot as a favourite (a label: favourites cannot be dismissed, released or scrapped).</summary>
        public void SetFavourite(string unitRef, bool on)
        {
            var h = HumanRef(unitRef); if (h != null) h.favourite = on;
            var a = AlienRef(unitRef); if (a != null) a.favourite = on;
            var b = RobotRef(unitRef); if (b != null) b.favourite = on;
            Touch();
        }

        /// <summary>Marks a piece of equipment as a keeper: it is never salvaged, and never recycled when the stores overflow.</summary>
        public void SetItemFavourite(Item it, bool on)
        {
            if (it == null || !S.items.Contains(it) || it.favourite == on) return;
            it.favourite = on;
            Touch();
        }

        public UnitStats StatsOf(string r)
        {
            var h = HumanRef(r); if (h != null) return HumanMods(h);
            var a = AlienRef(r); if (a != null) return AlienStats(a);
            var b = RobotRef(r); if (b != null) return RobotStats(b);
            return new UnitStats();
        }

        public bool IsHumanAvailable(Human h) { return h.busy == "" && h.injuredUntil <= S.clock; }

        /// <summary>Puts a unit out of action for a while. Units are never killed in standard play.</summary>
        public void Injure(string r, double minutes)
        {
            if (minutes <= 0) return;
            minutes *= B.injuryHealMult;
            long until = S.clock + (long)(minutes * 60000);
            var h = HumanRef(r);
            if (h != null) { h.injuredUntil = Math.Max(h.injuredUntil, until); h.hp = Math.Min(h.hp, 35); Touch(); return; }
            var a = AlienRef(r);
            if (a != null) { a.injuredUntil = Math.Max(a.injuredUntil, until); a.hp = Math.Min(a.hp, 35); Touch(); return; }
            var b = RobotRef(r);
            if (b != null) { b.injuredUntil = Math.Max(b.injuredUntil, until); b.hp = Math.Min(b.hp, 35); Touch(); }
        }

        public void HealUnit(string r)
        {
            var h = HumanRef(r); if (h != null) { h.injuredUntil = 0; h.hp = 100; }
            var a = AlienRef(r); if (a != null) { a.injuredUntil = 0; a.hp = 100; }
            var b = RobotRef(r); if (b != null) { b.injuredUntil = 0; b.hp = 100; }
            Touch();
        }

        /// <summary>Spends medicine (or scrap for robots) to halve the remaining recovery time.</summary>
        public Dictionary<string, double> TreatCost(string r)
        {
            int lvl = UnitLevel(r);
            if (r.StartsWith("r")) return new Dictionary<string, double> { { "scrap", 20 + lvl * 6 }, { "circuits", 1 + lvl / 5 } };
            return new Dictionary<string, double> { { "medicine", 3 + lvl / 2 } };
        }

        public bool Treat(string r)
        {
            long until = UnitInjuredUntil(r);
            if (until <= S.clock) return false;
            var cost = TreatCost(r);
            if (!Pay(cost)) { Toast("Not enough " + CostText(cost) + ".", "bad"); return false; }
            long remaining = until - S.clock;
            long cut = Math.Max(remaining / 2, Math.Min(remaining, 60000));
            var h = HumanRef(r); if (h != null) h.injuredUntil -= cut;
            var a = AlienRef(r); if (a != null) a.injuredUntil -= cut;
            var b = RobotRef(r); if (b != null) b.injuredUntil -= cut;
            Sfx("heal");
            Touch();
            return true;
        }

        void SimulateHealing(double minutes)
        {
            float speed = Mod("heal.speed");
            float regen = (float)(minutes * (0.45f + speed * 0.5f + (HasRoom("medbay") ? 0.35f : 0f)));
            long bonus = (long)(minutes * 60000 * Math.Max(0, speed));
            for (int i = 0; i < S.humans.Count; i++)
            {
                var h = S.humans[i];
                if (h.busy.StartsWith("exp")) continue;
                if (h.injuredUntil > S.clock) h.injuredUntil -= (long)(bonus * (1f + HumanMods(h).Get("healing")));
                if (h.hp < 100) h.hp = Math.Min(100, h.hp + regen);
            }
            for (int i = 0; i < S.aliens.Count; i++)
            {
                var a = S.aliens[i];
                if (a.busy.StartsWith("exp")) continue;
                if (a.injuredUntil > S.clock) a.injuredUntil -= bonus;
                if (a.hp < 100) a.hp = Math.Min(100, a.hp + regen * (1f + AlienStats(a).Get("regenpassive")));
            }
            for (int i = 0; i < S.robots.Count; i++)
            {
                var b = S.robots[i];
                if (b.busy.StartsWith("exp")) continue;
                if (b.injuredUntil > S.clock) b.injuredUntil -= (long)(minutes * 60000 * Math.Max(0, Mod("repair.speed")));
                if (b.hp < 100) b.hp = Math.Min(100, b.hp + regen);
            }
        }

        // ------------------------------------------------------------------ experience

        public int XpToNext(int level) { return (int)Math.Round(B.xpBase * Math.Pow(Math.Max(1, level), B.xpPower)); }

        UnitStats Cached(string key)
        {
            int v;
            UnitStats s;
            if (statCacheVer.TryGetValue(key, out v) && v == statVer && statCache.TryGetValue(key, out s)) return s;
            return null;
        }

        void Store(string key, UnitStats s)
        {
            if (statCache.Count > 400) { statCache.Clear(); statCacheVer.Clear(); }
            statCache[key] = s;
            statCacheVer[key] = statVer;
        }

        /// <summary>Grants experience to any unit by reference. Returns the number of levels gained.</summary>
        public int GiveXp(string r, int amount, bool silent = false)
        {
            var h = HumanRef(r); if (h != null) return GiveHumanXp(h, amount, silent);
            var a = AlienRef(r); if (a != null) return GiveAlienXp(a, amount, silent);
            var b = RobotRef(r); if (b != null) return GiveRobotXp(b, amount, silent);
            return 0;
        }

        // ------------------------------------------------------------------ training manuals

        /// <summary>Experience one Training Manual is worth to a unit of the given level: 40% of its next level, at least 40.</summary>
        public int ManualXp(int level) { return Math.Max(40, (int)Math.Round(XpToNext(level) * 0.4)); }

        /// <summary>Why a Training Manual cannot be given to this unit right now (null = fine).</summary>
        public string ManualBlocker(string unitRef)
        {
            if (!UnitExists(unitRef)) return "Unknown unit.";
            if (Stock("manual") <= 0) return "No Training Manuals in stock.";
            if (UnitLevel(unitRef) >= MaxLevelOf(unitRef)) return UnitName(unitRef) + " has nothing left to learn from a book.";
            return null;
        }

        /// <summary>Spends one Training Manual ("manual" supply) on a unit for a chunk of experience. Returns false if blocked.</summary>
        public bool UseManual(string unitRef)
        {
            string why = ManualBlocker(unitRef);
            if (why != null) { Toast(why, "bad"); return false; }
            AddStock("manual", -1);
            GiveXp(unitRef, ManualXp(UnitLevel(unitRef)));
            AddStat("manuals.used");
            Sfx("ui_stamp");
            return true;
        }

        // ------------------------------------------------------------------ items

        float ItemScale(Item it) { return 1f + 0.15f * it.rarity + 0.10f * it.level; }

        void AddItemMods(UnitStats s, int itemId)
        {
            var it = ItemById(itemId);
            if (it == null) return;
            var def = ItemData.Get(it.def);
            if (def == null) return;
            float scale = ItemScale(it);
            foreach (var kv in def.mods)
            {
                // Penalties and flat utility values don't grow with rarity; bonuses do.
                bool scales = kv.Value > 0 && kv.Key != "contain" && kv.Key != "food";
                s.Add(kv.Key, kv.Value * (scales ? scale : 1f));
            }
            var affix = ItemData.Affix(it.affix);
            if (affix != null) s.AddAll(affix.mods);
            if (def.ability != "" && !s.abilities.Contains(def.ability)) s.abilities.Add(def.ability);
        }

        public string ItemName(Item it)
        {
            var def = ItemData.Get(it.def);
            if (def == null) return "Unidentified Object";
            var affix = ItemData.Affix(it.affix);
            string n = def.name;
            if (affix != null) n += " " + affix.name;
            if (it.level > 0) n += " +" + it.level;
            return n;
        }

        public Item AddItem(string defId, int rarity, Rng rng = null)
        {
            var def = ItemData.Get(defId);
            if (def == null) return null;
            rng = rng ?? R;
            var it = new Item { id = NewId(), def = defId, rarity = Math.Max(0, Math.Min(4, rarity)) };
            if (it.rarity >= 2) it.affix = ItemData.Affixes[rng.Range(0, ItemData.Affixes.Count)].id;
            S.items.Add(it);
            AddStat("items.found");
            RecycleOverflow(it);
            return it;
        }

        /// <summary>How many pieces of equipment the stores hold.</summary>
        public int ItemCap() { return Math.Max(1, B.itemCap); }

        /// <summary>
        /// Keeps the equipment stores bounded: when a new item pushes them over the cap, the least valuable item
        /// is salvaged automatically and the player is told. Never the item that has just arrived, never one that
        /// somebody is wearing and never one marked as a favourite; if nothing else is left, the stores are simply
        /// allowed to run over.
        /// </summary>
        void RecycleOverflow(Item keep)
        {
            int guard = 0;
            while (S.items.Count > ItemCap() && guard++ < 8)
            {
                Item worst = null; int worstScore = int.MaxValue;
                for (int i = 0; i < S.items.Count; i++)
                {
                    var c = S.items[i];
                    if (c == keep || c.owner != "" || c.favourite) continue;
                    var d = ItemData.Get(c.def);
                    int score = c.rarity * 100 + (d != null ? d.tier : 1) * 10 + c.level;
                    if (score < worstScore) { worstScore = score; worst = c; }
                }
                if (worst == null) return;
                string name = ItemName(worst);
                if (!SalvageItem(worst)) return;
                AddStat("items.recycled");
                Toast("Stores full: " + name + " was recycled for scrap.", "info");
            }
        }

        /// <summary>Random equipment appropriate to a tier (1..4) – used by loot, events and rewards.</summary>
        public Item RandomItem(int maxTier, int minRarity, Rng rng)
        {
            var pool = new List<ItemDef>();
            for (int i = 0; i < ItemData.All.Count; i++) if (ItemData.All[i].tier <= Math.Max(1, maxTier)) pool.Add(ItemData.All[i]);
            if (pool.Count == 0) return null;
            var def = pool[rng.Range(0, pool.Count)];
            int rarity = minRarity;
            while (rarity < 4 && rng.Chance(0.28f)) rarity++;
            return AddItem(def.id, rarity, rng);
        }

        public string EquipBlocker(string unitRef, Item it)
        {
            var def = ItemData.Get(it.def);
            if (def == null) return "Unknown item.";
            if (!UnitExists(unitRef)) return "Unknown unit.";     // never hand kit to somebody who is not there
            if (UnitBusy(unitRef).StartsWith("exp")) return "They're out in the wasteland.";
            if (unitRef.StartsWith("h"))
            {
                if (def.slot == "gear") return "That's specimen equipment.";
                if (def.slot == "cyber" && !HasRoom("cyber")) return "Needs the Cybernetics Department.";
            }
            else if (unitRef.StartsWith("a")) { if (def.slot != "gear") return "Specimens can only wear specimen gear."; }
            else return "Robots use parts, not equipment.";
            return null;
        }

        public bool Equip(string unitRef, int itemId)
        {
            var it = ItemById(itemId);
            if (it == null) return false;
            string why = EquipBlocker(unitRef, it);
            if (why != null) { Toast(why, "bad"); return false; }
            var def = ItemData.Get(it.def);
            if (it.owner != "") Unequip(itemId);
            var h = HumanRef(unitRef);
            if (h != null)
            {
                int old = -1;
                switch (def.slot)
                {
                    case "weapon": old = h.weapon; h.weapon = itemId; break;
                    case "armour": old = h.armour; h.armour = itemId; break;
                    case "gadget": old = h.gadget; h.gadget = itemId; break;
                    case "cyber": old = h.cyber; h.cyber = itemId; break;
                }
                var prev = ItemById(old);
                if (prev != null) prev.owner = "";
            }
            var a = AlienRef(unitRef);
            if (a != null)
            {
                var prev = ItemById(a.gear);
                if (prev != null) prev.owner = "";
                a.gear = itemId;
            }
            it.owner = unitRef;
            it.isNew = false;
            Sfx("equip");
            Touch();
            CheckAmbitions();
            return true;
        }

        public void Unequip(int itemId)
        {
            var it = ItemById(itemId);
            if (it == null || it.owner == "") return;
            var h = HumanRef(it.owner);
            if (h != null)
            {
                if (h.weapon == itemId) h.weapon = -1;
                if (h.armour == itemId) h.armour = -1;
                if (h.gadget == itemId) h.gadget = -1;
                if (h.cyber == itemId) h.cyber = -1;
            }
            var a = AlienRef(it.owner);
            if (a != null && a.gear == itemId) a.gear = -1;
            it.owner = "";
            Touch();
        }

        /// <summary>Makes sure equipment pointers and owners agree (used after loading and after units leave).</summary>
        void ReleaseItemsOf(string unitRef)
        {
            for (int i = 0; i < S.items.Count; i++) if (S.items[i].owner == unitRef) S.items[i].owner = "";
        }
    }
}
