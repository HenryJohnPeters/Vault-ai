using System;
using System.Collections.Generic;

namespace Area69
{
    public sealed class TrainingCourse
    {
        public string id, name, desc;
        public Dictionary<string, double> cost = new Dictionary<string, double>();
        /// <summary>How long the course really takes for this unit right now, in seconds: training-speed bonuses and the time scale already applied.</summary>
        public double sec;
        /// <summary>The course's length before any bonus. Only the engine needs it; show <see cref="sec"/>.</summary>
        public double baseSec;
        public string blocker;      // null when available
    }

    public sealed partial class Game
    {
        // ------------------------------------------------------------------ generation

        public Human GenerateHuman(Rng r, string sex, string name, int quality = 0)
        {
            var h = new Human();
            h.sex = sex ?? (r.Chance(0.46f) ? "m" : (r.Chance(0.85f) ? "f" : "x"));
            if (name != null) h.name = name;
            else
            {
                for (int guard = 0; guard < 30; guard++)
                {
                    string[] pool = h.sex == "m" ? HumanData.MaleNames : (h.sex == "f" ? HumanData.FemaleNames : HumanData.NeutralNames);
                    string first = pool[r.Range(pool[0] == "Keith" ? 1 : 0, pool.Length)];   // there is only one Keith
                    h.name = first + " " + HumanData.Surnames[r.Range(0, HumanData.Surnames.Length)];
                    if (!NameTaken(h.name)) break;
                }
                h.name = UniqueName(h.name, NameTaken);      // thirty collisions in a row: a numeral settles it
            }
            h.age = 19 + r.Range(0, 30) + r.Range(0, 20);
            var job = HumanData.Jobs[r.Range(0, HumanData.Jobs.Length)];
            h.job = job[0];
            int fav = int.Parse(job[1]);
            for (int i = 0; i < 8; i++) h.attrs[i] = Math.Max(1, Math.Min(9, 3 + (int)Math.Round(r.Bell() * 2.4f)));
            h.attrs[fav] = Math.Min(10, h.attrs[fav] + 2);
            for (int i = 0; i < quality; i++) { int k = r.Range(0, 8); h.attrs[k] = Math.Min(10, h.attrs[k] + 1); }

            int traitCount = r.Chance(0.55f) ? 2 : 1;
            for (int guard = 0; guard < 40 && h.traits.Count < traitCount; guard++)
            {
                var t = HumanData.Traits[r.Range(0, HumanData.Traits.Count)];
                if (t.id == "stupid" && !r.Chance(0.25f)) continue;        // Keith should stay special
                if (TraitAllowed(h, t)) h.traits.Add(t.id);
            }
            h.fear = r.Chance(0.25f) ? "none" : HumanData.Fears[r.Range(0, HumanData.Fears.Count - 1)].id;
            h.ambition = HumanData.Ambitions[r.Range(0, HumanData.Ambitions.Count)].id;

            var look = h.look;
            look.skin = r.Range(0, 6); look.hair = r.Range(0, 10); look.hairCol = r.Range(0, 7); look.face = r.Range(0, 5);
            look.eyes = r.Range(0, 6); look.mouth = r.Range(0, 6); look.extra = r.Range(0, 9); look.outfit = r.Range(0, 6); look.body = r.Range(0, 4);
            if (h.age > 55 && r.Chance(0.6f)) look.hairCol = 6;      // grey
            h.morale = 55 + r.Range(0, 15);
            h.joinedDay = S.day.survivalDay;
            return h;
        }

        bool NameTaken(string name)
        {
            for (int i = 0; i < S.humans.Count; i++) if (S.humans[i].name == name) return true;
            for (int i = 0; i < S.applicants.Count; i++) if (S.applicants[i].name == name) return true;
            return false;
        }

        /// <summary>Renames a person (trimmed, at most 24 characters). False when <see cref="RenameHumanBlocker"/> objects.</summary>
        public bool RenameHuman(Human h, string name)
        {
            if (RenameHumanBlocker(h, name) != null) return false;
            name = name.Trim();
            if (name.Length > 24) name = name.Substring(0, 24);
            h.name = name;
            Touch();
            return true;
        }

        // ------------------------------------------------------------------ dismissal

        /// <summary>Why this person cannot be let go (null = they can).</summary>
        public string DismissBlocker(Human h)
        {
            if (h == null || !S.humans.Contains(h)) return "Unknown person.";
            if (IsKeith(h)) return "Keith cannot be dismissed. We have tried. He comes back, and he brings a form.";
            if (S.humans.Count <= B.minStaff) return "The facility cannot run on fewer than " + B.minStaff + " people. DAVE has checked the rota.";
            string r = Ref(h);
            if (InFight(r)) return First(h.name) + " is in a fight. Let them finish it first.";
            if (h.busy.StartsWith("exp:")) return First(h.name) + " is out on an expedition. Dismissing somebody by radio is bad form.";
            if (h.busy != "") return UnitBusyReason(r) ?? First(h.name) + " is busy.";
            for (int i = 0; i < S.jobs.Count; i++) if (S.jobs[i].unit == r || S.jobs[i].unit2 == r) return First(h.name) + " is needed in the Cloning Laboratory until the vat is opened.";
            return null;
        }

        /// <summary>What letting this person go means, in DAVE's words, for the confirmation dialog.</summary>
        public string DismissNote(Human h)
        {
            if (h == null) return "";
            int kit = 0;
            for (int i = 0; i < S.items.Count; i++) if (S.items[i].owner == Ref(h)) kit++;
            string s = h.name + " will be escorted to the surface with a packed lunch and a reference. This cannot be undone.";
            s += kit > 0 ? " Their equipment (" + Fmt.Plural(kit, "item") + ") goes back into the stores." : " They have no equipment to hand back.";
            var partner = h.partner >= 0 ? HumanById(h.partner) : null;
            if (partner != null) s += " " + First(partner.name) + " will take it badly.";
            return s;
        }

        /// <summary>
        /// Lets a member of staff go for good. Their equipment returns to the stores, their post falls vacant, and
        /// the people who were fond of them lose a little morale (a partner loses rather more). Nothing is refunded.
        /// </summary>
        public bool DismissHuman(Human h)
        {
            string why = DismissBlocker(h);
            if (why != null) { Toast(why, "bad"); return false; }
            string r = Ref(h);
            Unassign(h.id);
            ReleaseItemsOf(r);
            h.weapon = h.armour = h.gadget = h.cyber = -1;
            S.xpFrac.Remove(r);
            for (int i = 0; i < S.humans.Count; i++)
            {
                var o = S.humans[i];
                if (o == h) continue;
                int aff;
                bool wasPartner = o.partner == h.id;
                if (wasPartner) { o.partner = -1; o.morale = Math.Max(0, o.morale - 12); Remember(o, h.name + " was dismissed."); }
                else if (o.rel.TryGetValue(h.id, out aff) && aff >= 40) o.morale = Math.Max(0, o.morale - 3);
                if (o.mentor == h.id) o.mentor = -1;
                o.rel.Remove(h.id);
            }
            S.humans.Remove(h);
            AddStat("staff.dismissed");
            AddLog("info", h.name + " has been dismissed and escorted to the surface. The lanyard has been recovered.");
            Sfx("door");
            Touch();
            if (Mod("auto.assign") > 0) AutoAssign();
            Emit("save", "dismiss");
            return true;
        }

        static bool TraitAllowed(Human h, TraitDef t)
        {
            if (h.traits.Contains(t.id)) return false;
            for (int i = 0; i < t.excludes.Length; i++) if (h.traits.Contains(t.excludes[i])) return false;
            for (int i = 0; i < h.traits.Count; i++)
            {
                var other = HumanData.Trait(h.traits[i]);
                if (other == null) continue;
                for (int k = 0; k < other.excludes.Length; k++) if (other.excludes[k] == t.id) return false;
            }
            return true;
        }

        public void AddHuman(Human h, bool announce = true)
        {
            h.id = NewId();
            h.joinedDay = S.day.survivalDay;
            S.humans.Add(h);
            S.stats["population"] = Math.Max(Stat("population"), S.humans.Count);
            AddStat("recruits");
            Touch();
            if (announce)
            {
                AddLog("good", h.name + " (former " + h.job + ") has joined the facility.");
                Dave("recruit", "h", h.name, "job", h.job);
                Sfx("recruit");
                if (Mod("auto.assign") > 0) AutoAssign();
            }
        }

        public static string First(string fullName)
        {
            if (string.IsNullOrEmpty(fullName)) return "Someone";
            int sp = fullName.IndexOf(' ');
            return sp > 0 ? fullName.Substring(0, sp) : fullName;
        }

        public static bool IsKeith(Human h) { return h.name == "Keith" || h.name.StartsWith("Keith "); }

        public static string Pronoun(Human h, string form)
        {
            switch (form)
            {
                case "he": return h.sex == "m" ? "he" : (h.sex == "f" ? "she" : "they");
                case "him": return h.sex == "m" ? "him" : (h.sex == "f" ? "her" : "them");
                case "his": return h.sex == "m" ? "his" : (h.sex == "f" ? "her" : "their");
                case "He": return h.sex == "m" ? "He" : (h.sex == "f" ? "She" : "They");
                case "His": return h.sex == "m" ? "His" : (h.sex == "f" ? "Her" : "Their");
                default: return "";
            }
        }

        public void Remember(Human h, string line)
        {
            h.memories.Add("Day " + S.day.survivalDay + ": " + line);
            if (h.memories.Count > 12) h.memories.RemoveAt(0);
        }

        // ------------------------------------------------------------------ derived stats

        public float EffectiveAttr(Human h, Attr attr)
        {
            float v = h.attrs[(int)attr];
            if (h.mentor >= 0) v += 0.5f;
            return v;
        }

        public string HumanTitle(Human h)
        {
            var cls = HumanData.Class(h.cls);
            return cls != null ? cls.name : "Unassigned (ex-" + h.job + ")";
        }

        public UnitStats HumanMods(Human h)
        {
            string key = "h" + h.id;
            var s = Cached(key);
            if (s != null) return s;
            s = new UnitStats { kind = "human", level = h.level };
            for (int i = 0; i < h.traits.Count; i++) { var t = HumanData.Trait(h.traits[i]); if (t != null) s.AddAll(t.mods); }
            var cls = HumanData.Class(h.cls);
            if (cls != null)
            {
                s.AddAll(cls.mods);
                for (int i = 0; i < cls.roomTags.Length; i++) s.Add("work." + cls.roomTags[i], 0.15f);
                s.element = cls.element;
            }
            for (int i = 0; i < h.skills.Count; i++)
            {
                var sk = HumanData.Skill(h.skills[i]);
                if (sk == null) continue;
                foreach (var kv in sk.mods) if (!kv.Key.StartsWith("g.")) s.Add(kv.Key, kv.Value);
            }

            // Abilities: a basic attack, the class ability, learnt skills, then equipment.
            string basic = cls != null ? cls.basic : (h.attrs[(int)Attr.Str] > h.attrs[(int)Attr.Dex] ? "strike" : "shoot");
            string reach = cls != null ? cls.reach : (basic == "strike" ? "melee" : "ranged");
            var weapon = ItemById(h.weapon);
            var wdef = weapon != null ? ItemData.Get(weapon.def) : null;
            if (wdef != null && wdef.reach == "melee") { basic = "strike"; reach = "melee"; }
            else if (wdef != null && wdef.reach == "ranged") { if (basic == "strike") basic = "shoot"; reach = "ranged"; }
            else if (wdef != null && cls == null) { basic = "shoot"; reach = "ranged"; }
            s.abilities.Add(basic);
            if (cls != null && cls.ability != "") s.abilities.Add(cls.ability);
            for (int i = 0; i < h.skills.Count; i++)
            {
                var sk = HumanData.Skill(h.skills[i]);
                if (sk != null && sk.ability != "" && !s.abilities.Contains(sk.ability)) s.abilities.Add(sk.ability);
            }
            AddItemMods(s, h.weapon); AddItemMods(s, h.armour); AddItemMods(s, h.gadget); AddItemMods(s, h.cyber);
            s.row = reach == "melee" ? 0 : 1;

            float L = 1f + B.levelStatGrowth * (h.level - 1);
            float str = h.attrs[(int)Attr.Str], res = h.attrs[(int)Attr.Res], dex = h.attrs[(int)Attr.Dex], com = h.attrs[(int)Attr.Com], sur = h.attrs[(int)Attr.Sur], intel = h.attrs[(int)Attr.Int];
            float main = cls != null ? (h.attrs[(int)cls.a1] + h.attrs[(int)cls.a2]) * 0.5f : Math.Max(str, dex) * 0.8f;
            s.hp = (55f + res * 7f + str * 2f) * L * Math.Max(0.4f, 1f + s.Get("hp"));
            s.atk = (7f + main * 1.3f + com * 0.5f) * L * Math.Max(0.4f, 1f + s.Get("atk"));
            s.def = (4f + res * 0.7f + dex * 0.3f) * L * Math.Max(0.4f, 1f + s.Get("def"));
            s.spd = (6f + dex * 0.8f + sur * 0.2f) * (1f + 0.02f * (h.level - 1)) * Math.Max(0.4f, 1f + s.Get("spd"));
            s.wits = intel;
            s.healPow = (8f + intel * 1.5f) * L * Math.Max(0.4f, 1f + s.Get("heal"));
            Store(key, s);
            return s;
        }

        // ------------------------------------------------------------------ experience & levels

        public void GiveHumanXpFraction(Human h, float amount)
        {
            string key = "h" + h.id;
            float f;
            xpFrac.TryGetValue(key, out f);
            f += amount;
            if (f >= 1f)
            {
                int whole = (int)f;
                f -= whole;
                GiveHumanXp(h, whole, true);
            }
            xpFrac[key] = f;
        }

        public int GiveHumanXp(Human h, int amount, bool silent = false)
        {
            if (amount <= 0 || h.level >= B.humanMaxLevel) return 0;
            float mult = 1f + HumanMods(h).Get("xp") + Mod("xp.human") + (h.mentor >= 0 ? 0.1f : 0f);
            h.xp += Math.Max(1, (int)Math.Round(amount * Math.Max(0.2f, mult)));
            int gained = 0;
            while (h.level < B.humanMaxLevel && h.xp >= XpToNext(h.level))
            {
                h.xp -= XpToNext(h.level);
                h.level++;
                gained++;
                OnHumanLevel(h);
            }
            if (gained > 0)
            {
                Touch();
                AddStat("levelups.human", gained);
                if (IsKeith(h)) S.stats["keith.level"] = h.level;
                AddLog("good", h.name + " reached level " + h.level + ".");
                if (!silent || h.level == B.classLevel)
                {
                    Toast(First(h.name) + " is now level " + h.level + "!", "good");
                    Sfx("levelup");
                }
                if (h.level == B.classLevel && h.cls == "") Dave("level_up_human", "h", First(h.name), "level", h.level.ToString());
                CheckAmbitions();
            }
            return gained;
        }

        void OnHumanLevel(Human h)
        {
            if (h.level >= B.classLevel) h.skillPts++;
            h.hp = 100;
            if (h.level % 2 != 0) return;          // an attribute point every other level
            var cls = HumanData.Class(h.cls);
            var rng = new Rng(Rng.Mix(S.seed, (uint)(h.id * 131 + h.level)));
            int pick;
            if (cls != null && rng.Chance(0.65f)) pick = rng.Chance(0.55f) ? (int)cls.a1 : (int)cls.a2;
            else pick = rng.Range(0, 8);
            for (int guard = 0; guard < 8 && h.attrs[pick] >= 12; guard++) pick = (pick + 1) % 8;
            if (h.attrs[pick] < 12 && !(IsKeith(h) && pick == (int)Attr.Int)) h.attrs[pick]++;   // Keith's intelligence is a universal constant
            h.hp = 100;
        }

        // ------------------------------------------------------------------ specialisations & skills

        public bool CanChooseClass(Human h) { return h.cls == "" && h.level >= B.classLevel; }

        /// <summary>All classes this person could take, best fit first.</summary>
        public List<ClassDef> ClassOptions(Human h)
        {
            var list = new List<ClassDef>();
            for (int i = 0; i < HumanData.Classes.Count; i++)
            {
                var c = HumanData.Classes[i];
                if (c.id == "cyberop" && !HasFeat("cyberop")) continue;
                list.Add(c);
            }
            list.Sort((a, b) => ClassFit(h, b).CompareTo(ClassFit(h, a)));
            return list;
        }

        public int ClassFit(Human h, ClassDef c) { return h.attrs[(int)c.a1] * 3 + h.attrs[(int)c.a2] * 2; }

        public bool ChooseClass(Human h, string clsId)
        {
            var cls = HumanData.Class(clsId);
            if (cls == null || !CanChooseClass(h)) return false;
            if (clsId == "cyberop" && !HasFeat("cyberop")) return false;
            h.cls = clsId;
            Remember(h, "Became a " + cls.name + ".");
            AddLog("good", h.name + " is now a " + cls.name + ".");
            Dave("class_chosen", "h", First(h.name), "cls", cls.name);
            Sfx("ui_stamp");
            Touch();
            CheckAmbitions();
            return true;
        }

        public string SkillBlocker(Human h, string skillId)
        {
            var cls = HumanData.Class(h.cls);
            if (cls == null) return "Choose a specialisation first.";
            int idx = -1;
            for (int i = 0; i < cls.skills.Count; i++) if (cls.skills[i].id == skillId) idx = i;
            if (idx < 0) return "Not part of this specialisation.";
            if (h.skills.Contains(skillId)) return "Already learnt.";
            if (idx % 3 > 0 && !h.skills.Contains(cls.skills[idx - 1].id)) return "Learn " + cls.skills[idx - 1].name + " first.";
            int needLevel = B.classLevel + (idx % 3) * 4;
            if (h.level < needLevel) return "Needs level " + needLevel + ".";
            if (h.skillPts <= 0) return "No skill points.";
            return null;
        }

        public bool LearnSkill(Human h, string skillId)
        {
            if (SkillBlocker(h, skillId) != null) return false;
            h.skills.Add(skillId);
            h.skillPts--;
            Sfx("skill");
            Touch();
            CheckAmbitions();
            return true;
        }

        /// <summary>Wipes specialisation and skills, refunding the points. Costs vouchers: retraining paperwork.</summary>
        public Dictionary<string, double> RespecCost(Human h) { return new Dictionary<string, double> { { "vouchers", 150 + h.level * 40 } }; }

        public bool Respec(Human h)
        {
            if (h.cls == "" || h.busy != "") return false;
            if (!Pay(RespecCost(h))) { Toast("Not enough vouchers.", "bad"); return false; }
            h.skillPts += h.skills.Count;
            h.skills.Clear();
            h.cls = "";
            Touch();
            return true;
        }

        // ------------------------------------------------------------------ ambitions

        public int AmbitionProgress(Human h)
        {
            var a = HumanData.Ambition(h.ambition);
            if (a == null) return 0;
            switch (a.check)
            {
                case "level": return h.level;
                case "expeditions": return h.expeditions;
                case "battles": return h.battles;
                case "class": return h.cls != "" ? 1 : 0;
                case "partner": return h.partner >= 0 ? 1 : 0;
                case "friends": { int n = 0; foreach (var kv in h.rel) if (kv.Value >= 40) n++; return n; }
                case "kills": return h.kills;
                case "repairs": return h.repairs;
                case "skills": return h.skills.Count;
                case "rareweapon": { var w = ItemById(h.weapon); return w != null && w.rarity >= 2 ? 1 : 0; }
                default: return 0;
            }
        }

        void CheckAmbitions()
        {
            for (int i = 0; i < S.humans.Count; i++)
            {
                var h = S.humans[i];
                if (h.ambitionDone) continue;
                var a = HumanData.Ambition(h.ambition);
                if (a == null || AmbitionProgress(h) < a.target) continue;
                h.ambitionDone = true;
                h.morale = Math.Min(100, h.morale + 20);
                int k = (int)HumanData.Class(h.cls == "" ? "soldier" : h.cls).a1;
                if (h.attrs[k] < 12 && !(IsKeith(h) && k == (int)Attr.Int)) h.attrs[k]++;
                Remember(h, "Achieved a life ambition: " + a.text.ToLowerInvariant() + ".");
                AddLog("good", h.name + " has achieved a lifelong ambition: " + a.text.ToLowerInvariant() + ". Morale and ability improved.");
                Toast(First(h.name) + " achieved an ambition!", "good");
                AddStat("ambitions");
                Touch();
            }
        }

        // ------------------------------------------------------------------ relationships

        /// <summary>Deterministic chemistry between two people: −1 (oil and water) .. +1 (instant friends).</summary>
        public float Chemistry(Human a, Human b)
        {
            int lo = Math.Min(a.id, b.id), hi = Math.Max(a.id, b.id);
            uint hsh = Rng.Mix(Rng.Mix(S.seed, (uint)lo * 7919u), (uint)hi * 104729u);
            float c = (hsh % 2000) / 1000f - 1f;
            return c * 0.75f + 0.25f;      // people mostly rub along
        }

        public int Affinity(Human a, Human b)
        {
            int v;
            return a.rel.TryGetValue(b.id, out v) ? v : 0;
        }

        public void ChangeAffinity(Human a, Human b, int delta)
        {
            if (a == null || b == null || a.id == b.id || delta == 0) return;
            int before = Affinity(a, b);
            int after = Math.Max(-100, Math.Min(100, before + delta));
            a.rel[b.id] = after; b.rel[a.id] = after;
            if (before < 40 && after >= 40)
            {
                AddLog("story", a.name + " and " + b.name + " have become friends.");
                Remember(a, "Made friends with " + First(b.name) + "."); Remember(b, "Made friends with " + First(a.name) + ".");
                AddStat("friendships");
                CheckAmbitions();
            }
            else if (before > -40 && after <= -40)
            {
                AddLog("story", a.name + " and " + b.name + " are no longer on speaking terms. A rota has been drawn up to keep them apart.");
                Remember(a, "Fell out with " + First(b.name) + "."); Remember(b, "Fell out with " + First(a.name) + ".");
                AddStat("rivalries");
            }
        }

        public bool Romance(Human a, Human b)
        {
            if (a == null || b == null || a.id == b.id || a.partner >= 0 || b.partner >= 0) return false;
            if (a.cloneOf == b.id || b.cloneOf == a.id) return false;
            a.partner = b.id; b.partner = a.id;
            int v = Math.Max(Affinity(a, b), 70);
            a.rel[b.id] = v; b.rel[a.id] = v;
            AddLog("story", a.name + " and " + b.name + " are officially an item. HR has been informed and has gone for a lie down.");
            Remember(a, "Fell for " + First(b.name) + "."); Remember(b, "Fell for " + First(a.name) + ".");
            AddStat("romances");
            CheckAmbitions();
            return true;
        }

        void SimulateRelationships(double minutes)
        {
            // Colleagues who share a room slowly form opinions of each other.
            float baseRate = (float)(minutes / 45.0) * (1f + Mod("rel.speed"));
            if (baseRate <= 0) return;
            for (int i = 0; i < S.facility.rooms.Count; i++)
            {
                var room = S.facility.rooms[i];
                if (room.staff.Count < 2) continue;
                for (int x = 0; x < room.staff.Count; x++)
                    for (int y = x + 1; y < room.staff.Count; y++)
                    {
                        var a = HumanById(room.staff[x]); var b = HumanById(room.staff[y]);
                        if (a == null || b == null) continue;
                        float chem = Chemistry(a, b);
                        float speed = Math.Max(0.1f, 1f + HumanMods(a).Get("rel") * 0.5f + HumanMods(b).Get("rel") * 0.5f);
                        float p = baseRate * speed * Math.Abs(chem);
                        if (chem < 0) p *= Math.Max(0.2f, 1f + Mod("rel.conflict"));
                        if (!R.Chance(Math.Min(0.9f, p))) continue;
                        ChangeAffinity(a, b, chem >= 0 ? 1 : -1);
                        int aff = Affinity(a, b);
                        if (aff >= 80 && chem > 0.55f && a.partner < 0 && b.partner < 0 && R.Chance(0.05f)) Romance(a, b);
                        if (aff >= 60 && a.mentor < 0 && b.mentor < 0 && Math.Abs(a.level - b.level) >= 5 && R.Chance(0.05f))
                        {
                            var junior = a.level < b.level ? a : b; var senior = a.level < b.level ? b : a;
                            junior.mentor = senior.id;
                            AddLog("story", senior.name + " has taken " + junior.name + " under " + Pronoun(senior, "his") + " wing. Expect opinions about 'how we did it in my day'.");
                            Touch();
                        }
                    }
            }
        }

        // ------------------------------------------------------------------ recruitment

        public const int MaxApplicants = 3;

        void SimulateRecruitment(double minutes)
        {
            if (!TutorialDone) return;
            if (S.applicants.Count >= MaxApplicants) return;
            float speed = 1f + Mod("recruit.speed");
            for (int i = 0; i < S.humans.Count; i++) speed += HumanMods(S.humans[i]).Get("recruit");
            if (S.humans.Count < 6) speed *= 2.5f;                   // a nearly empty bunker attracts attention
            speed /= 1f + S.humans.Count / 8f;                      // the bigger the crowd, the pickier the applicants
            if (S.humans.Count >= PopCap()) speed *= 0.35f;          // word gets round that there are no beds
            double p = Stat("recruit.progress") + minutes * speed / B.recruitEveryMin;
            if (p >= 1)
            {
                p -= 1;
                var rng = R.Fork(0xA11CEu);
                var h = GenerateHuman(rng, null, null, Math.Min(6, CommandLevel - 1 + (rng.Chance(0.2f) ? 2 : 0)));
                h.id = NewId();
                S.applicants.Add(h);
                AddLog("info", h.name + ", a former " + h.job + ", is waiting at the blast door asking if we're hiring.");
                if (!quiet) { Toast("A survivor is at the blast door.", "info"); Sfx("knock"); }
            }
            S.stats["recruit.progress"] = p;
        }

        public string AcceptBlocker()
        {
            if (S.humans.Count >= PopCap()) return "No free beds. Build or upgrade Living Quarters.";
            return null;
        }

        public bool AcceptApplicant(int id)
        {
            Human h = null;
            for (int i = 0; i < S.applicants.Count; i++) if (S.applicants[i].id == id) h = S.applicants[i];
            if (h == null) return false;
            string why = AcceptBlocker();
            if (why != null) { Toast(why, "bad"); return false; }
            S.applicants.Remove(h);
            AddHuman(h, true);
            return true;
        }

        public void DeclineApplicant(int id)
        {
            for (int i = 0; i < S.applicants.Count; i++)
                if (S.applicants[i].id == id)
                {
                    AddLog("info", S.applicants[i].name + " was turned away and has gone to try Bunker 12.");
                    S.applicants.RemoveAt(i);
                    return;
                }
        }

        /// <summary>Adds a survivor directly if there is a bed (events, rescues). Returns null when full.</summary>
        public Human RecruitNow(Rng rng, int quality = 0)
        {
            if (S.humans.Count >= PopCap()) return null;
            var h = GenerateHuman(rng ?? R, null, null, quality);
            AddHuman(h, true);
            return h;
        }

        // ------------------------------------------------------------------ training

        public int TrainingSlots()
        {
            var room = RoomWithFunc("train");
            if (room == null) return 0;
            return 1 + room.level / 2 + (int)Mod("slots.train");
        }

        public int AttrTrainCap()
        {
            var room = RoomWithFunc("train");
            return room == null ? 0 : 1 + room.level;
        }

        /// <summary>
        /// The courses a unit could take, each with its price, its real duration (<see cref="TrainingCourse.sec"/>,
        /// speed bonuses included: exactly what <see cref="StartTraining"/> will schedule) and why it cannot start.
        /// </summary>
        public List<TrainingCourse> Courses(string unitRef)
        {
            var list = new List<TrainingCourse>();
            int lvl = UnitLevel(unitRef);
            string common = null;
            if (RoomWithFunc("train") == null) common = "Build a Combat Training Centre.";
            else if (!UnitReady(unitRef)) common = UnitBusyReason(unitRef) ?? "Not available right now.";
            else if (CountJobs("train") >= TrainingSlots()) common = "All training slots are in use.";

            var drill = new TrainingCourse { id = "xp", name = "Basic Drills", desc = "A solid chunk of experience.", sec = 600 + lvl * 300 };
            drill.cost["vouchers"] = 40 + lvl * 18; drill.cost["food"] = 15 + lvl * 4;
            drill.blocker = common ?? (lvl >= MaxLevelOf(unitRef) ? "Already at the maximum level." : null);
            list.Add(drill);

            var intense = new TrainingCourse { id = "xp2", name = "Intensive Course", desc = "Four times the experience. Considerably more shouting.", sec = 3600 + lvl * 900 };
            intense.cost["vouchers"] = 140 + lvl * 55; intense.cost["food"] = 50 + lvl * 12; intense.cost["medicine"] = 2 + lvl / 6;
            intense.blocker = common ?? (lvl >= MaxLevelOf(unitRef) ? "Already at the maximum level." : (CommandLevel < 2 ? "Needs Command Centre level 2." : null));
            list.Add(intense);

            var h = HumanRef(unitRef);
            if (h != null)
            {
                for (int i = 0; i < 8; i++)
                {
                    var c = new TrainingCourse { id = "attr:" + i, name = HumanData.AttrNames[i] + " Training", desc = "Permanently +1 " + HumanData.AttrNames[i] + ".", sec = 900 + h.attrs[i] * 500 };
                    c.cost["vouchers"] = 120 + h.attrs[i] * 60; c.cost["food"] = 60;
                    c.blocker = common;
                    if (c.blocker == null && h.attrs[i] >= 12) c.blocker = "Can't improve any further.";
                    if (c.blocker == null && h.trained >= AttrTrainCap()) c.blocker = "Upgrade the Training Centre to train " + First(h.name) + " further.";
                    if (c.blocker == null && IsKeith(h) && i == (int)Attr.Int) c.blocker = "We tried. The instructor has resigned.";
                    list.Add(c);
                }
            }
            for (int i = 0; i < list.Count; i++)
            {
                var c = list[i];
                c.baseSec = c.sec;
                c.sec = Duration(c.baseSec, "train.speed") / 1000.0;
                if (c.blocker == null && !CanAfford(c.cost)) c.blocker = "Not enough " + CostText(c.cost) + ".";
            }
            return list;
        }

        int MaxLevelOf(string unitRef)
        {
            return unitRef.StartsWith("h") ? B.humanMaxLevel : (unitRef.StartsWith("a") ? B.alienMaxLevel : B.robotMaxLevel);
        }

        public bool StartTraining(string unitRef, string courseId)
        {
            TrainingCourse c = null;
            var all = Courses(unitRef);
            for (int i = 0; i < all.Count; i++) if (all[i].id == courseId) c = all[i];
            if (c == null) return false;
            if (c.blocker != null) { Toast(c.blocker, "bad"); return false; }
            Pay(c.cost);
            var room = RoomWithFunc("train");
            var j = new Job { id = NewId(), kind = "train", room = room.id, unit = unitRef, def = courseId, start = S.clock, end = S.clock + Duration(c.baseSec, "train.speed"), seed = R.NextU() };
            S.jobs.Add(j);
            SetBusy(unitRef, "job:" + j.id);
            Sfx("whistle");
            return true;
        }

        void RepeatTraining(string unitRef, string courseId)
        {
            var all = Courses(unitRef);
            for (int i = 0; i < all.Count; i++)
                if (all[i].id == courseId && all[i].blocker == null) { StartTraining(unitRef, courseId); return; }
        }

        void FinishTraining(Job j)
        {
            SetBusy(j.unit, "");
            if (!UnitExists(j.unit)) return;
            string name = UnitName(j.unit);
            if (j.def == "xp" || j.def == "xp2") GiveXp(j.unit, CourseXp(j.unit, j.def));
            else if (j.def.StartsWith("attr:"))
            {
                var h = HumanRef(j.unit);
                int k;
                if (h != null && int.TryParse(j.def.Substring(5), out k) && k >= 0 && k < 8 && h.attrs[k] < 12)
                {
                    h.attrs[k]++; h.trained++;
                    Remember(h, "Completed " + HumanData.AttrNames[k].ToLowerInvariant() + " training.");
                    Touch();
                }
            }
            AddStat("train.done");
            AddLog("good", name + " has completed training.");
            if (!quiet) { Toast(First(name) + " has completed training.", "good"); Sfx("levelup"); }
            Emit("notifydone", "training", j.unit);
            // Standing Orders: the same course starts again while it can be paid for. Never during offline
            // catch-up, so a long absence cannot quietly spend the stores.
            if (Mod("auto.repeat") > 0 && !quiet && UnitExists(j.unit)) RepeatTraining(j.unit, j.def);
            if (Mod("auto.assign") > 0) AutoAssign();
        }

        // ------------------------------------------------------------------ cloning (people)

        public Dictionary<string, double> CloneCost(Human h)
        {
            return new Dictionary<string, double> { { "dna", 80 + h.level * 12 }, { "biomass", 120 + h.level * 10 }, { "medicine", 10 + h.level } };
        }

        public string CloneBlocker(Human h)
        {
            var room = RoomWithFunc("clone");
            if (room == null) return "Build a Cloning Laboratory.";
            if (JobInRoom(room.id, "clone")) return "The vat is occupied.";
            if (h.cloneOf >= 0) return "Clones of clones come out… smudged. DAVE has forbidden it.";
            if (!IsHumanAvailable(h)) return First(h.name) + " isn't available.";
            if (!CanAfford(CloneCost(h))) return "Not enough " + CostText(CloneCost(h)) + ".";
            return null;
        }

        public bool StartClone(Human h)
        {
            string why = CloneBlocker(h);
            if (why != null) { Toast(why, "bad"); return false; }
            Pay(CloneCost(h));
            var room = RoomWithFunc("clone");
            S.jobs.Add(new Job { id = NewId(), kind = "clone", room = room.id, unit = Ref(h), start = S.clock, end = S.clock + Duration(3600 + h.level * 300, "mutate.speed"), seed = R.NextU() });
            Sfx("bubble");
            return true;
        }

        public string RevealCloneBlocker(Job j)
        {
            if (j == null || j.kind != "clone" || !j.done || !S.jobs.Contains(j)) return "Not ready.";   // one vat, one clone
            if (S.humans.Count >= PopCap()) return "No free bed for the clone. It is waiting in the vat, tapping on the glass.";
            return null;
        }

        /// <summary>Opens the vat. Returns the new person, or null if blocked.</summary>
        public Human RevealClone(Job j)
        {
            if (RevealCloneBlocker(j) != null) { Toast(RevealCloneBlocker(j), "bad"); return null; }
            var src = HumanRef(j.unit);
            S.jobs.Remove(j);
            if (src == null) return null;
            var c = MakeClone(src, new Rng(j.seed));
            Dave("clone", "h", First(src.name));
            return c;
        }

        Human MakeClone(Human src, Rng rng)
        {
            var c = new Human();
            // "Brian II", "Brian III"…: the first numeral nobody living is using (an earlier clone may be gone, or renamed).
            c.name = UniqueName(First(src.name), n => n == First(src.name) || NameTaken(n));
            c.sex = src.sex; c.age = 0; c.job = "Clone of " + First(src.name);
            c.look = new HumanLook { skin = src.look.skin, hair = src.look.hair, hairCol = src.look.hairCol, face = src.look.face, eyes = src.look.eyes, mouth = src.look.mouth, extra = src.look.extra, outfit = rng.Range(0, 6), body = src.look.body };
            for (int i = 0; i < 8; i++) c.attrs[i] = Math.Max(1, src.attrs[i] - (rng.Chance(0.6f) ? 1 : 0));
            c.traits.AddRange(src.traits);
            if (rng.Chance(0.5f)) { var t = HumanData.Traits[rng.Range(0, HumanData.Traits.Count)]; if (TraitAllowed(c, t)) c.traits.Add(t.id); }
            c.fear = src.fear; c.ambition = HumanData.Ambitions[rng.Range(0, HumanData.Ambitions.Count)].id;
            c.cloneOf = src.id;
            c.level = Math.Max(1, src.level / 2);
            c.skillPts = Math.Max(0, c.level - B.classLevel + 1);
            AddHuman(c, false);
            c.rel[src.id] = rng.Chance(0.5f) ? 35 : -35; src.rel[c.id] = c.rel[src.id];
            AddLog("story", "The Cloning Laboratory has produced " + c.name + ". " + First(src.name) + " is " + (c.rel[src.id] > 0 ? "delighted" : "deeply unsettled") + ".");
            AddStat("clones");
            Sfx("reveal");
            return c;
        }
    }
}
