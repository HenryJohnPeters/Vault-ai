using System;
using System.Collections.Generic;

namespace Area69
{
    /// <summary>
    /// The incident engine. Content is pure data (see Data/EventDefs.cs and Data/Content/*); this file
    /// decides which event may happen, binds its cast, resolves text, and applies consequences.
    /// Rules that protect the player: units are never killed, rooms are never destroyed, offline
    /// consequences are clamped, and an unanswered incident expires without penalty.
    /// </summary>
    public sealed partial class Game
    {
        const long IncidentExpiryMs = 36 * 3600000L;
        const int IncidentHistory = 10;

        // ------------------------------------------------------------------ queries

        public List<Incident> PendingIncidents()
        {
            var l = new List<Incident>();
            for (int i = 0; i < S.incidents.Count; i++) if (!S.incidents[i].resolved) l.Add(S.incidents[i]);
            return l;
        }

        public int PendingIncidentCount()
        {
            int n = 0;
            for (int i = 0; i < S.incidents.Count; i++) if (!S.incidents[i].resolved) n++;
            return n;
        }

        public Incident IncidentById(int id)
        {
            for (int i = 0; i < S.incidents.Count; i++) if (S.incidents[i].id == id) return S.incidents[i];
            return null;
        }

        public static EventDef DefOf(Incident inc) { return inc == null ? null : ContentRegistry.Event(inc.ev); }

        // ------------------------------------------------------------------ eligibility & casting

        bool EventEligible(EventDef e, bool offline)
        {
            if (e == null || e.chainOnly) return false;
            if (offline ? !e.offline : !e.online) return false;
            int day = S.day.survivalDay;
            if (day < e.minDay || day > e.maxDay) return false;
            int seen;
            S.eventSeen.TryGetValue(e.id, out seen);
            if (e.once && seen > 0) return false;
            long cd;
            if (S.cooldowns.TryGetValue("ev:" + e.id, out cd) && cd > S.clock) return false;
            for (int i = 0; i < S.incidents.Count; i++) if (!S.incidents[i].resolved && S.incidents[i].ev == e.id) return false;
            return Meets(e.needs);
        }

        bool HumanFits(Human h, CastReq q)
        {
            if (h.busy.StartsWith("exp")) return false;
            if (InFight(Ref(h))) return false;          // mid-battle: an incident must not injure or move a fighter
            if (q.named && !IsKeith(h)) return false;
            if (q.trait != "" && !h.traits.Contains(q.trait)) return false;
            if (q.notTrait != "" && h.traits.Contains(q.notTrait)) return false;
            if (q.cls != "" && h.cls != q.cls) return false;
            if (q.room != "") { var room = RoomById(h.room); if (room == null || room.def != q.room) return false; }
            return true;
        }

        bool AlienFits(Alien a, CastReq q)
        {
            if (a.busy != "" || InFight(Ref(a))) return false;
            if (q.species != "" && a.species != q.species && a.species2 != q.species) return false;
            if (q.gene != "" && !Expresses(a, q.gene)) return false;
            if (q.persona != "" && a.persona != q.persona) return false;
            if (q.room != "")
            {
                var home = RoomById(a.room); var work = RoomById(a.work);
                if ((home == null || home.def != q.room) && (work == null || work.def != q.room)) return false;
            }
            return true;
        }

        bool RobotFits(Robot r, CastReq q)
        {
            if (r.busy != "" || InFight(Ref(r))) return false;
            if (q.model != "" && r.model != q.model) return false;
            if (q.room != "") { var room = RoomById(r.room); if (room == null || room.def != q.room) return false; }
            return true;
        }

        bool RoomFits(Room room, CastReq q)
        {
            if (room.state == "building") return false;
            var def = RoomData.Get(room.def);
            if (def == null) return false;
            if (q.room != "" && room.def != q.room) return false;
            if (q.tag != "" && !HasTag(def, q.tag)) return false;
            return true;
        }

        /// <summary>Fills every role of the event with a distinct unit/room. Roles already present in <paramref name="cast"/> are kept if still valid.</summary>
        bool BindCast(EventDef e, Rng rng, Dictionary<string, string> cast)
        {
            var used = new List<string>();
            foreach (var kv in cast) used.Add(kv.Value);
            var pool = new List<string>();
            for (int c = 0; c < e.cast.Count; c++)
            {
                var q = e.cast[c];
                string have;
                if (cast.TryGetValue(q.role, out have) && CastValid(have, q.kind)) continue;
                pool.Clear();
                switch (q.kind)
                {
                    case "human":
                        for (int i = 0; i < S.humans.Count; i++) { string r = Ref(S.humans[i]); if (!used.Contains(r) && HumanFits(S.humans[i], q)) pool.Add(r); }
                        break;
                    case "alien":
                        for (int i = 0; i < S.aliens.Count; i++) { string r = Ref(S.aliens[i]); if (!used.Contains(r) && AlienFits(S.aliens[i], q)) pool.Add(r); }
                        break;
                    case "robot":
                        for (int i = 0; i < S.robots.Count; i++) { string r = Ref(S.robots[i]); if (!used.Contains(r) && RobotFits(S.robots[i], q)) pool.Add(r); }
                        break;
                    case "room":
                        for (int i = 0; i < S.facility.rooms.Count; i++) { string r = "room:" + S.facility.rooms[i].id; if (!used.Contains(r) && RoomFits(S.facility.rooms[i], q)) pool.Add(r); }
                        break;
                }
                if (pool.Count == 0) return false;
                string pick = pool[rng.Range(0, pool.Count)];
                cast[q.role] = pick;
                used.Add(pick);
            }
            return true;
        }

        bool CastValid(string value, string kind)
        {
            if (string.IsNullOrEmpty(value)) return false;
            if (kind == "room") return CastRoom(value) != null;
            return UnitExists(value);
        }

        Room CastRoom(string value)
        {
            if (value == null || !value.StartsWith("room:")) return null;
            return RoomById(ParseInt(value.Substring(5)));
        }

        // ------------------------------------------------------------------ text

        Dictionary<string, string> CastVars(Dictionary<string, string> cast)
        {
            var v = new Dictionary<string, string>();
            v["facility"] = S.facilityName;
            v["day"] = S.day.survivalDay.ToString();
            v["dave"] = "DAVE";
            if (cast == null) return v;
            foreach (var kv in cast)
            {
                string role = kv.Key;
                var room = CastRoom(kv.Value);
                if (room != null) { var def = RoomData.Get(room.def); v[role] = def != null ? def.name : "a room"; continue; }
                var h = HumanRef(kv.Value);
                if (h != null)
                {
                    v[role] = First(h.name);
                    v[role + ".name"] = h.name;
                    v[role + ".job"] = h.job;
                    v[role + ".he"] = Pronoun(h, "he"); v[role + ".him"] = Pronoun(h, "him"); v[role + ".his"] = Pronoun(h, "his");
                    v[role + ".He"] = Pronoun(h, "He"); v[role + ".His"] = Pronoun(h, "His");
                    continue;
                }
                var a = AlienRef(kv.Value);
                if (a != null) { v[role] = a.name; v[role + ".species"] = SpeciesName(a); continue; }
                var r = RobotRef(kv.Value);
                if (r != null) { v[role] = r.name; var rd = ItemData.Robot(r.model); v[role + ".model"] = rd != null ? rd.name : "robot"; continue; }
                v[role] = "someone";    // the unit has since left; keep the sentence readable
            }
            return v;
        }

        public string EventText(string template, Dictionary<string, string> cast) { return Fmt.Fill(template ?? "", CastVars(cast)); }

        // ------------------------------------------------------------------ spawning

        Incident SpawnIncident(EventDef e, Dictionary<string, string> cast, bool offline)
        {
            var inc = new Incident { id = NewId(), ev = e.id, t = S.clock, cast = cast, seed = R.NextU(), offline = offline };
            inc.text = EventText(e.text, cast);
            int seen; S.eventSeen.TryGetValue(e.id, out seen); S.eventSeen[e.id] = seen + 1;
            S.cooldowns["ev:" + e.id] = S.clock + e.cooldownHours * 3600000L;
            AddStat("incidents");
            var rng = new Rng(Rng.Mix(inc.seed, 1));
            ApplyFxList(e.auto, inc, rng, offline);
            S.incidents.Add(inc);
            if (e.choices.Count == 0)
            {
                inc.resolved = true;
                inc.outcome = "";
                AddLog(LogKind(e), e.title + ": " + inc.text);
                AddStat("incidents.resolved");
            }
            else
            {
                AddLog(LogKind(e), "INCIDENT: " + e.title + ". Your decision is required.");
            }
            if (!quiet)
            {
                Emit("incident", inc.id.ToString(), e.tone);
                Sfx(e.tone == "bad" ? "incident_bad" : "incident");
            }
            TrimIncidents();
            return inc;
        }

        static string LogKind(EventDef e) { return e.tone == "good" ? "good" : (e.tone == "bad" ? "bad" : "story"); }

        void TrimIncidents()
        {
            int resolved = 0;
            for (int i = 0; i < S.incidents.Count; i++) if (S.incidents[i].resolved) resolved++;
            for (int i = 0; i < S.incidents.Count && resolved > IncidentHistory; i++)
                if (S.incidents[i].resolved) { S.incidents.RemoveAt(i); i--; resolved--; }
        }

        void ExpireIncidents()
        {
            for (int i = 0; i < S.incidents.Count; i++)
            {
                var inc = S.incidents[i];
                if (inc.resolved || S.clock - inc.t < IncidentExpiryMs) continue;
                inc.resolved = true;
                inc.outcome = "Nobody dealt with it, so it sorted itself out. Most things do, down here.";
            }
        }

        /// <summary>Picks and fires one random eligible event. Returns null when nothing can happen right now.</summary>
        Incident TryRandomIncident(bool offline)
        {
            var all = ContentRegistry.Events;
            var pool = new List<EventDef>();
            var weights = new List<float>();
            for (int i = 0; i < all.Count; i++)
            {
                var e = all[i];
                if (!EventEligible(e, offline)) continue;
                int seen; S.eventSeen.TryGetValue(e.id, out seen);
                pool.Add(e);
                float w = Math.Max(0.1f, e.weight) / (1f + seen);        // fresh stories first
                if (IsReactorEvent(e)) w *= Math.Max(0.1f, 1f + Mod("reactor.fault"));   // Safe-ish Mode / Overclocked
                weights.Add(w);
            }
            for (int attempt = 0; attempt < 8 && pool.Count > 0; attempt++)
            {
                int idx = R.Weighted(weights);
                var e = pool[idx];
                var cast = new Dictionary<string, string>();
                if (BindCast(e, R, cast)) return SpawnIncident(e, cast, offline);
                pool.RemoveAt(idx); weights.RemoveAt(idx);
            }
            return null;
        }

        /// <summary>An incident that happens in a reactor: its odds follow the "reactor.fault" modifier.</summary>
        public static bool IsReactorEvent(EventDef e)
        {
            if (e == null) return false;
            for (int i = 0; i < e.cast.Count; i++) if (e.cast[i].kind == "room" && e.cast[i].room == "reactor") return true;
            return false;
        }

        /// <summary>
        /// How much more (or less) often incidents turn up during play because of who is on the staff: the sum
        /// of every survivor's "incident" trait modifier (Dangerously Curious, Compulsive Button Presser…),
        /// kept between half and double the normal rate.
        /// </summary>
        public float IncidentRateMult()
        {
            float sum = 0;
            for (int i = 0; i < S.humans.Count; i++) sum += HumanMods(S.humans[i]).Get("incident");
            return Math.Max(0.5f, Math.Min(2f, 1f + sum));
        }

        /// <summary>Fires a specific event (debug menu, tests, scripted moments). Ignores cooldowns but still needs a valid cast.</summary>
        public Incident FireEvent(string id, Dictionary<string, string> presetCast = null)
        {
            var e = ContentRegistry.Event(id);
            if (e == null) return null;
            var cast = presetCast != null ? new Dictionary<string, string>(presetCast) : new Dictionary<string, string>();
            if (!BindCast(e, R, cast)) return null;
            return SpawnIncident(e, cast, false);
        }

        double incidentAccum;

        void OnlineIncidentTick(long dtMs)
        {
            ExpireIncidents();
            if (!TutorialDone || S.battle != null || S.runOver) return;
            if (PendingIncidentCount() >= B.maxPendingIncidents) return;
            if (OnCooldown("incident")) return;
            incidentAccum += dtMs / 60000.0 / Math.Max(1f, B.onlineIncidentEveryMin) * IncidentRateMult();
            // Evaluate about once a second of play so the roll does not depend on frame rate.
            if (incidentAccum < 1.0 / (B.onlineIncidentEveryMin * 60.0)) return;
            double p = incidentAccum;
            incidentAccum = 0;
            if (!R.Chance((float)Math.Min(1.0, p))) return;
            if (TryRandomIncident(false) != null) S.cooldowns["incident"] = S.clock + 150000;
        }

        void GenerateOfflineIncidents(long dtMs)
        {
            ExpireIncidents();
            if (!TutorialDone || S.runOver) return;
            double minutes = Math.Min(dtMs / 60000.0, OfflineCapHours() * 60.0);
            int want = (int)Math.Floor(minutes / Math.Max(5f, B.offlineIncidentEveryMin));
            if (want <= 0 && R.Chance((float)(minutes / B.offlineIncidentEveryMin))) want = 1;
            want = Math.Min(want, B.maxOfflineIncidents);
            int made = 0;
            for (int i = 0; i < want; i++)
            {
                if (PendingIncidentCount() >= B.maxPendingIncidents) break;
                if (TryRandomIncident(true) == null) break;
                made++;
            }
            if (awayReport != null) awayReport.incidents = made;
        }

        void ProcessChains()
        {
            if (S.chains.Count == 0 || S.runOver) return;
            for (int i = 0; i < S.chains.Count; i++)
            {
                var c = S.chains[i];
                if (c.at > S.clock) continue;
                S.chains.RemoveAt(i); i--;
                var e = ContentRegistry.Event(c.ev);
                if (e == null) continue;
                var cast = new Dictionary<string, string>(c.cast);
                // Keep only the roles this follow-up actually uses; rebind anyone who has since left.
                var keep = new Dictionary<string, string>();
                for (int k = 0; k < e.cast.Count; k++) { string v; if (cast.TryGetValue(e.cast[k].role, out v) && CastValid(v, e.cast[k].kind)) keep[e.cast[k].role] = v; }
                if (!BindCast(e, R, keep)) continue;
                SpawnIncident(e, keep, false);
            }
        }

        // ------------------------------------------------------------------ choices

        public bool CanIgnore(Incident inc)
        {
            var e = DefOf(inc);
            if (e == null) return true;
            for (int i = 0; i < e.choices.Count; i++) if (ChoiceBlocker(inc, i) == null) return false;
            return true;
        }

        public string ChoiceLabel(Incident inc, int idx)
        {
            var e = DefOf(inc);
            if (e == null || idx < 0 || idx >= e.choices.Count) return "";
            return EventText(e.choices[idx].label, inc.cast);
        }

        public string ChoiceBlocker(Incident inc, int idx)
        {
            var e = DefOf(inc);
            if (e == null || inc.resolved) return "Already dealt with.";
            if (idx < 0 || idx >= e.choices.Count) return "Not an option.";
            var c = e.choices[idx];
            if (!Meets(c.needs)) return "Not available.";
            if (c.cost.Count > 0 && !CanAfford(c.cost)) return "Needs " + CostText(c.cost) + ".";
            if (c.checkRole != "" && CheckHuman(inc, c) == null) return "Nobody is available to try.";
            return null;
        }

        Human CheckHuman(Incident inc, EvChoice c)
        {
            if (c.checkRole == "best")
            {
                Human best = null; float bv = -1;
                for (int i = 0; i < S.humans.Count; i++)
                {
                    var h = S.humans[i];
                    if (h.busy.StartsWith("exp")) continue;
                    float v = EffectiveAttr(h, c.checkAttr);
                    if (v > bv) { bv = v; best = h; }
                }
                return best;
            }
            string r;
            return inc.cast.TryGetValue(c.checkRole, out r) ? HumanRef(r) : null;
        }

        /// <summary>Who would attempt the check for this choice (for "Brenda will try: TEC 7") – null if there is no check.</summary>
        public Human ChoiceChecker(Incident inc, int idx)
        {
            var e = DefOf(inc);
            if (e == null || idx < 0 || idx >= e.choices.Count || e.choices[idx].checkRole == "") return null;
            return CheckHuman(inc, e.choices[idx]);
        }

        /// <summary>Honest success chance for a skill-check choice (attribute + d10 ≥ dc), or −1 when there is no check.</summary>
        public float ChoiceOdds(Incident inc, int idx)
        {
            var e = DefOf(inc);
            if (e == null || idx < 0 || idx >= e.choices.Count) return -1;
            var c = e.choices[idx];
            if (c.checkRole == "") return -1;
            var h = CheckHuman(inc, c);
            if (h == null) return 0;
            int attr = (int)Math.Floor(EffectiveAttr(h, c.checkAttr));
            int winning = 10 - (c.dc - attr) + 1;     // faces of the d10 that succeed
            return Math.Max(0, Math.Min(10, winning)) / 10f;
        }

        /// <summary>Resolves an incident with the given choice (−1 = ignore, allowed only when nothing else is possible).</summary>
        public string ResolveIncident(Incident inc, int idx)
        {
            var e = DefOf(inc);
            if (inc == null || inc.resolved) return null;
            if (e == null || (idx < 0 && CanIgnore(inc)))
            {
                inc.resolved = true;
                inc.outcome = "You pretend not to have seen it. A proud tradition of management.";
                return inc.outcome;
            }
            string why = ChoiceBlocker(inc, idx);
            if (why != null) { Toast(why, "bad"); return null; }
            var c = e.choices[idx];
            Pay(c.cost);
            var rng = new Rng(Rng.Mix(inc.seed, (uint)(idx + 2)));
            inc.effects.Clear();
            inc.choice = idx;
            ApplyFxList(c.fx, inc, rng, false);
            string text = c.text;
            if (c.checkRole != "")
            {
                var h = CheckHuman(inc, c);
                int attr = h != null ? (int)Math.Floor(EffectiveAttr(h, c.checkAttr)) : 0;
                int roll = rng.Range(1, 11);
                inc.passed = attr + roll >= c.dc;
                if (h != null)
                {
                    inc.effects.Insert(0, First(h.name) + ": " + HumanData.AttrShort[(int)c.checkAttr] + " " + attr + " + " + roll + " vs " + c.dc + (inc.passed ? " — passed" : " — failed"));
                    GiveHumanXp(h, inc.passed ? 18 : 8, true);
                }
                ApplyFxList(inc.passed ? c.ok : c.fail, inc, rng, false);
                text = inc.passed ? c.okText : c.failText;
            }
            inc.resolved = true;
            inc.outcome = EventText(text, inc.cast);
            AddStat("incidents.resolved");
            AddLog(LogKind(e), e.title + ": " + inc.outcome);
            Sfx(c.checkRole == "" ? "ui_stamp" : (inc.passed ? "check_pass" : "check_fail"));
            Touch();
            CheckAmbitions();
            TrimIncidents();
            Emit("save", "incident");
            return inc.outcome;
        }

        public void DismissIncident(Incident inc)
        {
            if (inc != null && inc.resolved) S.incidents.Remove(inc);
        }

        // ------------------------------------------------------------------ consequences

        void ApplyFxList(List<Fx> list, Incident inc, Rng rng, bool offline)
        {
            if (list == null) return;
            for (int i = 0; i < list.Count; i++) ApplyFx(list[i], inc, rng, offline);
        }

        string CastRef(Incident inc, string role)
        {
            string r;
            return inc.cast.TryGetValue(role, out r) ? r : "";
        }

        void Note(Incident inc, string line)
        {
            if (inc.effects.Count < 10) inc.effects.Add(line);
        }

        void ApplyFx(Fx f, Incident inc, Rng rng, bool offline)
        {
            string ra = CastRef(inc, f.a), rb = CastRef(inc, f.b);
            switch (f.op)
            {
                case "res":
                {
                    double n = f.n;
                    if (RoomData.Res(f.a) == null) { AddStock(f.a, (int)n); Note(inc, Fmt.Signed(n) + " " + StockName(f.a)); break; }
                    if (n >= 0) { double got = Gain(f.a, n, true); Note(inc, "+" + Fmt.Num(got) + " " + RoomData.ResName(f.a)); }
                    else
                    {
                        double lose = Math.Min(Res(f.a), -n);
                        if (offline) lose = Math.Min(lose, Res(f.a) * 0.10);
                        Lose(f.a, lose);
                        if (lose >= 1) Note(inc, "-" + Fmt.Num(lose) + " " + RoomData.ResName(f.a));
                    }
                    break;
                }
                case "respct":
                {
                    double frac = f.n;
                    if (offline && frac < -0.10) frac = -0.10;
                    double delta = Res(f.a) * frac;
                    if (delta >= 0) { double got = Gain(f.a, delta, true); if (got >= 1) Note(inc, "+" + Fmt.Num(got) + " " + RoomData.ResName(f.a)); }
                    else { Lose(f.a, -delta); if (-delta >= 1) Note(inc, "-" + Fmt.Num(-delta) + " " + RoomData.ResName(f.a)); }
                    break;
                }
                case "stock":
                    AddStock(f.a, (int)f.n);
                    Note(inc, Fmt.Signed(f.n) + " " + StockName(f.a));
                    break;
                case "morale":
                    for (int i = 0; i < S.humans.Count; i++) S.humans[i].morale = Math.Max(0, Math.Min(100, S.humans[i].morale + f.n));
                    Note(inc, "Morale " + Fmt.Signed(f.n));
                    break;
                case "mood":
                {
                    var h = HumanRef(ra); var a = AlienRef(ra);
                    if (h != null) { h.morale = Math.Max(0, Math.Min(100, h.morale + f.n)); Note(inc, First(h.name) + ": morale " + Fmt.Signed(f.n)); }
                    else if (a != null) { a.mood = Math.Max(0, Math.Min(100, a.mood + f.n)); Note(inc, a.name + ": mood " + Fmt.Signed(f.n)); }
                    break;
                }
                case "xp":
                {
                    if (!UnitExists(ra)) break;
                    int amount = (int)Math.Round(f.n * (1f + 0.15f * (UnitLevel(ra) - 1)));
                    GiveXp(ra, amount, true);
                    Note(inc, ShortName(ra) + ": +" + amount + " XP");
                    break;
                }
                case "hurt":
                {
                    if (!UnitExists(ra)) break;
                    double minutes = offline ? Math.Min(60, f.n) : f.n;
                    Injure(ra, minutes);
                    Note(inc, ShortName(ra) + " is out of action for " + Fmt.Time(minutes * 60 * B.injuryHealMult));
                    break;
                }
                case "heal":
                    if (UnitExists(ra)) { HealUnit(ra); Note(inc, ShortName(ra) + " is fully recovered"); }
                    break;
                case "rel":
                {
                    var h1 = HumanRef(ra); var h2 = HumanRef(rb);
                    if (h1 == null || h2 == null) break;
                    ChangeAffinity(h1, h2, (int)f.n);
                    Note(inc, First(h1.name) + " & " + First(h2.name) + ": " + (f.n >= 0 ? "closer" : "frostier"));
                    break;
                }
                case "trait":
                {
                    var h = HumanRef(ra); var t = HumanData.Trait(f.b);
                    if (h == null || t == null || h.traits.Contains(t.id)) break;
                    for (int i = 0; i < t.excludes.Length; i++) h.traits.Remove(t.excludes[i]);
                    h.traits.Add(t.id);
                    if (h.traits.Count > 5) h.traits.RemoveAt(0);
                    Remember(h, "Became \"" + t.name + "\".");
                    Note(inc, First(h.name) + " gained the trait " + t.name);
                    Touch();
                    break;
                }
                case "untrait":
                {
                    var h = HumanRef(ra); var t = HumanData.Trait(f.b);
                    if (h == null || !h.traits.Remove(f.b)) break;
                    Note(inc, First(h.name) + " lost the trait " + (t != null ? t.name : f.b));
                    Touch();
                    break;
                }
                case "attr":
                {
                    var h = HumanRef(ra);
                    int ai = (int)f.n, delta = (int)f.n2;
                    if (h == null || ai < 0 || ai > 7 || delta == 0) break;
                    if (IsKeith(h) && ai == (int)Attr.Int && delta > 0) { Note(inc, "Keith's Intelligence remains unchanged"); break; }
                    h.attrs[ai] = Math.Max(1, Math.Min(12, h.attrs[ai] + delta));
                    Note(inc, First(h.name) + ": " + HumanData.AttrNames[ai] + " " + (delta > 0 ? "+" : "") + delta);
                    Touch();
                    break;
                }
                case "roomoff":
                {
                    var room = CastRoom(ra);
                    if (room == null) break;
                    double minutes = offline ? Math.Min(30, f.n) : f.n;
                    if (room.def == "command") minutes = Math.Min(minutes, 10);
                    room.offlineUntil = Math.Max(room.offlineUntil, S.clock + (long)(minutes * 60000));
                    Note(inc, RoomTitle(room) + " is out of action for " + Fmt.Time(minutes * 60));
                    Touch();
                    break;
                }
                case "roomdmg":
                {
                    var room = CastRoom(ra);
                    if (room == null || room.def == "command") break;
                    int amount = (int)(offline ? Math.Min(25, f.n) : f.n);
                    DamageRoom(room, amount);
                    if (room.state == "damaged") { Note(inc, RoomTitle(room) + " is damaged"); if (!quiet) Dave("room_damaged", "room", RoomTitle(room)); }
                    break;
                }
                case "rep":
                    ChangeRep(f.a, (int)f.n);
                    { var fd = WorldData.Faction(f.a); Note(inc, (fd != null ? fd.name : f.a) + " reputation " + Fmt.Signed(f.n)); }
                    break;
                case "instab":
                {
                    var a = AlienRef(ra);
                    if (a == null) break;
                    a.instability = Math.Max(0, Math.Min(100, a.instability + f.n));
                    Note(inc, a.name + ": instability " + Fmt.Signed(f.n));
                    Touch();
                    break;
                }
                case "gene":
                {
                    var a = AlienRef(ra);
                    if (a == null) break;
                    string gene = SpontaneousGene(a, rng);
                    if (gene != "") Note(inc, a.name + " developed " + gene);
                    break;
                }
                case "persona":
                {
                    var a = AlienRef(ra);
                    if (a == null) break;
                    var p = f.b != "" ? SpeciesData.Persona(f.b) : SpeciesData.Personas[rng.Range(0, SpeciesData.Personas.Count)];
                    if (p == null || p.id == a.persona) break;
                    a.persona = p.id;
                    Note(inc, a.name + " is now " + p.name);
                    Touch();
                    break;
                }
                case "recruit":
                {
                    var h = RecruitNow(rng);
                    Note(inc, h != null ? h.name + " has joined the facility" : "No free beds: a would-be recruit was turned away");
                    break;
                }
                case "specimen":
                {
                    if (!HasAlienSpace()) { Note(inc, "No containment space: the specimen wandered off"); break; }
                    string sid = f.a;
                    if (sid == "" || SpeciesData.Get(sid) == null)
                    {
                        var commons = new List<SpeciesDef>();
                        for (int i = 0; i < SpeciesData.All.Count; i++) if (SpeciesData.All[i].rarity == 0) commons.Add(SpeciesData.All[i]);
                        sid = commons[rng.Range(0, commons.Count)].id;
                    }
                    var a = NewAlien(sid, rng, "incident", Math.Max(1, S.day.survivalDay / 6));
                    if (AddAlien(a, !quiet)) Note(inc, "New specimen: " + a.name + " (" + SpeciesName(a) + ")");
                    break;
                }
                case "item":
                {
                    var it = RandomItem(Math.Max(1, Math.Min(4, CommandLevel)), (int)f.n, rng);
                    if (it != null) Note(inc, "Found: " + ItemName(it));
                    break;
                }
                case "glitch":
                {
                    var r = RobotRef(ra);
                    if (r == null) break;
                    r.glitch = Math.Max(0, Math.Min(100, r.glitch + f.n));
                    Note(inc, r.name + ": glitch " + Fmt.Signed(f.n));
                    break;
                }
                case "stat":
                    AddStat(f.a, f.n);
                    break;
                case "chain":
                    S.chains.Add(new ChainedEvent { ev = f.a, at = S.clock + (long)(Math.Max(1, f.n) * 60000), cast = new Dictionary<string, string>(inc.cast) });
                    break;
                case "breach":
                {
                    var a = AlienRef(ra);
                    if (a == null || a.busy != "") break;
                    Breach(a);
                    if (a.busy == "loose") Note(inc, a.name + " has escaped containment");
                    break;
                }
                case "memory":
                {
                    string line = EventText(f.b, inc.cast);
                    var h = HumanRef(ra); var a = AlienRef(ra); var r = RobotRef(ra);
                    if (h != null) Remember(h, line);
                    else if (a != null) Remember(a, line);
                    else if (r != null) { r.memories.Add("Day " + S.day.survivalDay + ": " + line); if (r.memories.Count > 12) r.memories.RemoveAt(0); }
                    break;
                }
                case "research":
                {
                    Job best = null;
                    for (int i = 0; i < S.jobs.Count; i++) if (S.jobs[i].kind == "research" && !S.jobs[i].done && (best == null || S.jobs[i].end < best.end)) best = S.jobs[i];
                    if (best == null) { double got = Gain("data", Math.Abs(f.n) * 0.5, true); Note(inc, "+" + Fmt.Num(got) + " Research Data"); break; }
                    best.end = Math.Max(S.clock + 1000, best.end - (long)(f.n * 60000));
                    Note(inc, f.n >= 0 ? "Research sped up by " + Fmt.Time(f.n * 60) : "Research delayed by " + Fmt.Time(-f.n * 60));
                    break;
                }
                case "clone":
                {
                    var h = HumanRef(ra);
                    if (h == null) break;
                    if (S.humans.Count >= PopCap()) { Note(inc, "No free beds: the duplicate dissolved. Probably for the best."); break; }
                    var c = MakeClone(h, rng);
                    if (c != null) Note(inc, c.name + " now exists");
                    break;
                }
                case "romance":
                {
                    var h1 = HumanRef(ra); var h2 = HumanRef(rb);
                    if (h1 != null && h2 != null && Romance(h1, h2)) Note(inc, First(h1.name) + " and " + First(h2.name) + " are now an item");
                    break;
                }
            }
        }

        string ShortName(string unitRef)
        {
            var h = HumanRef(unitRef);
            return h != null ? First(h.name) : UnitName(unitRef);
        }

        public static string RoomTitle(Room room)
        {
            var def = room != null ? RoomData.Get(room.def) : null;
            return def != null ? def.name : "A room";
        }

        public static string StockName(string id)
        {
            var c = GeneData.Catalyst(id); if (c != null) return c.name;
            var s = ItemData.Supply(id); if (s != null) return s.name;
            return id;
        }
    }
}
