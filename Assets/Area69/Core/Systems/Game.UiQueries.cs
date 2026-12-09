namespace Area69
{
    /// <summary>Read-only accessors for the presentation layer. No rules live here.</summary>
    public sealed partial class Game
    {
        /// <summary>Bumped by <see cref="Touch"/> whenever rooms, staff, research or modules change. The UI compares
        /// it between frames to know when a re-render is due.</summary>
        public int StateVersion { get { return statVer; } }
    }
}

// ---- staff, robots, workshop (people / robots / workshop screens) --------------------------------------------
namespace Area69
{
    using System;
    using System.Collections.Generic;

    public sealed partial class Game
    {
        /// <summary>The modifiers one item really gives (rarity and upgrade level applied, affix included), exactly as
        /// they are added to its wearer.</summary>
        public Dictionary<string, float> ItemModsOf(Item it)
        {
            var bag = new UnitStats();
            if (it != null) AddItemMods(bag, it.id);
            return bag.d;
        }

        /// <summary>What <see cref="SalvageItem"/> would pay out for this item.</summary>
        public Dictionary<string, double> SalvageYield(Item it)
        {
            var y = new Dictionary<string, double>();
            if (it == null) return y;
            var def = ItemData.Get(it.def);
            y["scrap"] = 15 * (def != null ? def.tier : 1) * (1 + it.rarity);
            if (it.rarity >= 2) y["circuits"] = it.rarity;
            return y;
        }

        /// <summary>Why <see cref="SalvageItem"/> would refuse (null = it can be broken up).</summary>
        public string SalvageBlocker(Item it)
        {
            if (it == null || !S.items.Contains(it)) return "Unknown item.";
            if (it.owner != "") return UnitName(it.owner) + " is using it. Unequip it first.";
            return null;
        }

        /// <summary>Why <see cref="Treat"/> would refuse (null = treatment can be paid for now).</summary>
        public string TreatBlocker(string unitRef)
        {
            if (!UnitExists(unitRef)) return "Unknown unit.";
            if (UnitInjuredUntil(unitRef) <= S.clock) return "Nothing needs treating.";
            if (!CanAfford(TreatCost(unitRef))) return "Not enough " + CostText(TreatCost(unitRef)) + ".";
            return null;
        }

        /// <summary>Why <see cref="Respec"/> would refuse.</summary>
        public string RespecBlocker(Human h)
        {
            if (h == null) return "Unknown person.";
            if (h.cls == "") return "No specialisation to undo.";
            if (h.busy != "") return First(h.name) + " is busy.";
            if (!CanAfford(RespecCost(h))) return "Not enough " + CostText(RespecCost(h)) + ".";
            return null;
        }

        /// <summary>Experience a training course pays out on completion (0 for attribute courses).</summary>
        public int CourseXp(string unitRef, string courseId)
        {
            int lvl = UnitLevel(unitRef);
            if (courseId == "xp") return 25 + (int)(XpToNext(lvl) * 0.08f);
            if (courseId == "xp2") return 100 + (int)(XpToNext(lvl) * 0.35f);
            return 0;
        }

        /// <summary>Why <see cref="InstallChip"/> would refuse.</summary>
        public string ChipBlocker(Robot r, string chipId)
        {
            if (r == null || ItemData.Chip(chipId) == null) return "Unknown chip.";
            if (r.chip == chipId) return "Already installed.";
            if (r.busy != "") return r.name + " is busy.";
            if (!CanAfford(ChipCost())) return "Not enough " + CostText(ChipCost()) + ".";
            return null;
        }

        /// <summary>Why <see cref="Service"/> would refuse.</summary>
        public string ServiceBlocker(Robot r)
        {
            if (r == null) return "Unknown robot.";
            if (r.glitch < 1) return "Nothing to debug. It is, for once, working.";
            if (!CanAfford(ServiceCost(r))) return "Not enough " + CostText(ServiceCost(r)) + ".";
            return null;
        }

        /// <summary>Why <see cref="ScrapRobot"/> would refuse.</summary>
        public string ScrapBlocker(Robot r)
        {
            if (r == null || !S.robots.Contains(r)) return "Unknown robot.";
            if (r.favourite) return r.name + " is marked as a favourite.";
            if (r.busy != "") return r.name + " is busy.";
            return null;
        }

        /// <summary>What <see cref="ScrapRobot"/> hands back.</summary>
        public Dictionary<string, double> ScrapRefund(Robot r)
        {
            var def = r != null ? ItemData.Robot(r.model) : null;
            return def != null ? Scale(def.cost, 0.4) : new Dictionary<string, double>();
        }

        /// <summary>How many robots the assembly line can build at once.</summary>
        public int RobotBuildSlots()
        {
            var room = RoomWithFunc("robots");
            return 1 + (room != null ? room.level / 3 : 0);
        }

        // Labels only: a name and a favourite flag change no rule except that favourites cannot be scrapped or released.

        /// <summary>Why a person cannot take this name (null = fine). Keith stays Keith: his name is a rule.</summary>
        public string RenameHumanBlocker(Human h, string name)
        {
            name = (name ?? "").Trim();
            if (h == null) return "Unknown person.";
            if (name.Length == 0) return "A name needs at least one letter.";
            if (IsKeith(h)) return "Keith is a constant of the universe. The form to rename him does not exist.";
            if (name == "Keith" || name.StartsWith("Keith ")) return "There is only one Keith.";
            if (name != h.name && NameTaken(name)) return "Somebody already answers to that.";
            return null;
        }

        public bool RenameHuman(Human h, string name)
        {
            if (RenameHumanBlocker(h, name) != null) return false;
            name = name.Trim();
            if (name.Length > 24) name = name.Substring(0, 24);
            h.name = name;
            Touch();
            return true;
        }

        public void RenameRobot(Robot r, string name)
        {
            name = (name ?? "").Trim();
            if (r == null || name.Length == 0) return;
            if (name.Length > 18) name = name.Substring(0, 18);
            r.name = name;
            Touch();
        }

        public void SetFavourite(string unitRef, bool on)
        {
            var h = HumanRef(unitRef); if (h != null) h.favourite = on;
            var a = AlienRef(unitRef); if (a != null) a.favourite = on;
            var b = RobotRef(unitRef); if (b != null) b.favourite = on;
            Touch();
        }
    }
}

// ---- specimens, genetics, breeding (specimens / genetics / breeding / codex screens) -------------------------
namespace Area69
{
    using System;
    using System.Collections.Generic;

    public sealed partial class Game
    {
        /// <summary>Instability at which a genome starts to underperform (see the "wobble" in <see cref="AlienStats"/>).</summary>
        public const float InstabilityWobbleFrom = 60f;
        /// <summary>Instability at which <see cref="PreviewMutation"/> refuses further mutagens.</summary>
        public const float InstabilityLockAt = 90f;

        /// <summary>Fraction of health, attack and defence an unstable genome is currently losing (0 = none). Mirrors AlienStats.</summary>
        public float InstabilityPenalty(Alien a)
        {
            return a == null ? 0f : Math.Max(0f, a.instability - InstabilityWobbleFrom) / 400f;
        }

        /// <summary>How many specimens one containment room is built to hold (its share of <see cref="AlienCap"/>).</summary>
        public int ContainCapOf(Room room)
        {
            var def = room != null ? RoomData.Get(room.def) : null;
            return def == null || room.state == "building" ? 0 : def.alienCap * room.level;
        }

        /// <summary>Specimens whose home cell is in this room, wherever they are just now.</summary>
        public int ContainCountOf(Room room)
        {
            int n = 0;
            if (room != null) for (int i = 0; i < S.aliens.Count; i++) if (S.aliens[i].room == room.id) n++;
            return n;
        }

        /// <summary>Why <see cref="MoveAlien"/> would refuse (null = the specimen can be rehoused there).</summary>
        public string MoveAlienBlocker(Alien a, Room room)
        {
            var def = room != null ? RoomData.Get(room.def) : null;
            if (a == null || def == null || def.func != "contain") return "That is not a containment room.";
            if (room.state == "building") return "Still being built.";
            if (a.room == room.id) return a.name + " already lives here.";
            return null;
        }

        /// <summary>Why <see cref="PostAlien"/> would refuse to post this specimen to that room (null = it can help there).</summary>
        public string PostAlienBlocker(Alien a, Room room)
        {
            if (a == null || room == null) return "Unknown posting.";
            if (a.busy == "loose") return a.name + " is loose. Catch it first.";
            if (a.busy != "" || a.injuredUntil > S.clock) return a.name + " isn't available.";
            if (room.state == "building") return "Still being built.";
            if (SlotsOf(room) <= 0) return "Nothing to do in there.";
            if (a.work == room.id) return a.name + " already helps here.";
            if (room.guests.Count >= 2) return "Two helpers per room. Union rules.";
            return null;
        }

        /// <summary>Why <see cref="ReleaseAlien"/> would refuse (null = it can be let go).</summary>
        public string ReleaseBlocker(Alien a)
        {
            if (a == null || !S.aliens.Contains(a)) return "Unknown specimen.";
            if (a.favourite) return a.name + " is marked as a favourite. Unmark it first.";
            if (a.busy == "loose") return a.name + " has, in a sense, already released itself. Catch it first.";
            if (a.busy != "") return a.name + " is busy.";
            return null;
        }

        /// <summary>Alien DNA <see cref="ReleaseAlien"/> pays out for this specimen.</summary>
        public int ReleaseDna(Alien a) { return a == null ? 0 : 10 + a.level * 4 + AlienRarity(a) * 15; }

        /// <summary>Why <see cref="ChangeRole"/> would refuse (null = the retraining can be paid for now).</summary>
        public string RoleChangeBlocker(Alien a, string roleId)
        {
            if (a == null || SpeciesData.Role(roleId) == null) return "Unknown role.";
            if (a.role == roleId) return "Already its role.";
            if (a.busy != "") return a.name + " is busy.";
            if (!CanAfford(RoleChangeCost(a))) return "Not enough " + CostText(RoleChangeCost(a)) + ".";
            return null;
        }

        /// <summary>Why <see cref="GiveTreat"/> would refuse.</summary>
        public string TreatSnackBlocker(Alien a)
        {
            if (a == null) return "Unknown specimen.";
            if (Stock("treat") <= 0) return "No Suspicious Treats in stock. The Workshop makes them.";
            if (a.busy.StartsWith("exp")) return a.name + " is out in the wasteland.";
            return null;
        }

        /// <summary>The mutation or breeding job this specimen is in, or null.</summary>
        public Job LabJobOf(Alien a)
        {
            if (a == null) return null;
            string r = Ref(a);
            for (int i = 0; i < S.jobs.Count; i++)
            {
                var j = S.jobs[i];
                if ((j.kind == "mutate" || j.kind == "breed") && (j.unit == r || j.unit2 == r)) return j;
            }
            return null;
        }

        /// <summary>How much of a mutation's instability gain the stabilisation score (0..1) removes.</summary>
        public float StabiliseReduction(float score) { return B.stabiliseMaxReduce * Math.Max(0f, Math.Min(1f, score)); }

        /// <summary>Score at or above which a stabilisation counts as perfect (extra rare chance, see RareChance).</summary>
        public const float StabilisePerfect = 0.9f;

        /// <summary>The side-effect chance, rare-gene chance and instability gain of a running mutation for a given
        /// stabilisation score (pass a negative score for "as it stands now", i.e. the job's own recorded score).</summary>
        public void MutationRisks(Job j, float score, out float side, out float rare, out float instabGain)
        {
            side = 0; rare = 0; instabGain = 0;
            if (j == null || j.kind != "mutate") return;
            var a = AlienRef(j.unit); var c = GeneData.Catalyst(j.def);
            if (c == null) return;
            instabGain = c.instab;
            if (a == null || c.instab <= 0) return;
            float s = score < 0 ? j.bonus : Math.Max(0f, Math.Min(1f, score));
            side = SideChance(a, c, s);
            rare = RareChance(a, s);
            instabGain = c.instab * (1f - B.stabiliseMaxReduce * s);
        }

        /// <summary>How many breeding chambers can take a pair right now, and how many exist and run.</summary>
        public int BreedingSlots()
        {
            int n = 0;
            for (int i = 0; i < S.facility.rooms.Count; i++)
            {
                var room = S.facility.rooms[i];
                var def = RoomData.Get(room.def);
                if (def != null && def.func == "breed" && RoomRunning(room)) n++;
            }
            return n;
        }

        /// <summary>True while a specimen is currently expressing or carrying this gene somewhere in the facility.</summary>
        public bool GeneOwned(string geneId)
        {
            for (int i = 0; i < S.aliens.Count; i++)
                foreach (var kv in S.aliens[i].genome.slots)
                    if (kv.Value.a == geneId || kv.Value.b == geneId) return true;
            return false;
        }

        /// <summary>Seconds until this specimen may breed again (0 = rested).</summary>
        public double BreedRest(Alien a) { return a == null ? 0 : CooldownLeft("breed:" + a.id); }
    }
}

// ---- bureau: incidents, daily briefing, records, run-over, shop (those screens) ---------------------------------
namespace Area69
{
    using System;
    using System.Collections.Generic;

    /// <summary>One line of the score sheet: what was counted, how many of it, and what each is worth.</summary>
    public sealed class ScoreLine
    {
        public string label = "";
        public double count;
        public int each;
        public double points;
    }

    public sealed partial class Game
    {
        /// <summary>Seconds until an unanswered incident lapses by itself (which carries no penalty).</summary>
        public double IncidentSecondsLeft(Incident inc)
        {
            if (inc == null || inc.resolved) return 0;
            return Math.Max(0, (inc.t + IncidentExpiryMs - S.clock) / 1000.0);
        }

        /// <summary>What <see cref="Score"/> is made of, before the mode multiplier (see <see cref="ScoreMultiplier"/>).</summary>
        public List<ScoreLine> ScoreBreakdown()
        {
            double levels = 0;
            for (int i = 0; i < S.humans.Count; i++) levels += S.humans[i].level;
            for (int i = 0; i < S.aliens.Count; i++) levels += S.aliens[i].level;
            for (int i = 0; i < S.robots.Count; i++) levels += S.robots[i].level;
            var l = new List<ScoreLine>();
            ScoreAdd(l, "Days survived", S.day.survivalDay, 100);
            ScoreAdd(l, "Extinction Events survived", S.day.extinctionsSurvived, 600);
            ScoreAdd(l, "Species catalogued", S.codex.species.Count, 150);
            ScoreAdd(l, "Gene variants discovered", S.codex.genes.Count, 40);
            ScoreAdd(l, "Hybrids bred", S.codex.hybrids.Count, 200);
            ScoreAdd(l, "Synergies found", S.codex.synergies.Count, 150);
            ScoreAdd(l, "Research projects completed", S.research.done.Count, 60);
            ScoreAdd(l, "Rooms standing", S.facility.rooms.Count, 40);
            ScoreAdd(l, "Combined levels of everyone", levels, 10);
            ScoreAdd(l, "Achievements", S.achievements.Count, 100);
            return l;
        }

        static void ScoreAdd(List<ScoreLine> l, string label, double count, int each)
        {
            l.Add(new ScoreLine { label = label, count = count, each = each, points = count * each });
        }

        /// <summary>The multiplier <see cref="Score"/> applies for the mode of this run.</summary>
        public double ScoreMultiplier() { return Hardcore ? 1.5 : 1.0; }

        /// <summary>This run as it would be written into the hall of records right now. Changes nothing.</summary>
        public RunRecord RunSummary() { return MakeRunRecord(S.lastWallUtc); }

        /// <summary>Why the run ended, as it was logged at the time ("" while the run is alive or the log has moved on).</summary>
        public string RunOverCause()
        {
            if (!S.runOver) return "";
            const string head = "THE RUN IS OVER on survival day ";
            for (int i = S.log.Count - 1; i >= 0; i--)
            {
                string t = S.log[i].text ?? "";
                if (!t.StartsWith(head)) continue;
                int dot = t.IndexOf(". ", head.Length);
                return dot >= 0 ? t.Substring(dot + 2) : "";
            }
            return "";
        }

        /// <summary>Seconds until the daily cycle turns over (objectives, trade offers, the calendar step, advert caps): local midnight.</summary>
        public static double SecondsToNextDay(DateTime localNow)
        {
            return Math.Max(0, (localNow.Date.AddDays(1) - localNow).TotalSeconds);
        }

        /// <summary>Seconds until the weekly challenge is replaced: the next Monday, local time (see Fmt.WeekKey).</summary>
        public static double SecondsToNextWeek(DateTime localNow)
        {
            var epoch = new DateTime(2024, 1, 1);
            var next = epoch.AddDays((Fmt.WeekKey(localNow) + 1) * 7.0);
            return Math.Max(0, (next - localNow).TotalSeconds);
        }

        /// <summary>The Voucher bonus <see cref="ClaimObjective"/> adds when the last of the day's objectives is claimed.</summary>
        public double DailyBonusVouchers() { return 150 + 20 * Math.Min(60, S.day.survivalDay); }

        /// <summary>The step of the attendance track at a cumulative index (the track loops after its last step).</summary>
        public static CalendarDef CalendarStepAt(int cumulativeIndex)
        {
            int n = MetaData.Calendar.Count;
            return MetaData.Calendar[((cumulativeIndex % n) + n) % n];
        }

        /// <summary>The resources <see cref="ClaimCalendar"/> pays at a cumulative index, scaled for the lap it falls in.</summary>
        public static Dictionary<string, double> CalendarResAt(int cumulativeIndex)
        {
            var def = CalendarStepAt(cumulativeIndex);
            float scale = 1f + 0.5f * (Math.Max(0, cumulativeIndex) / MetaData.Calendar.Count);
            var d = new Dictionary<string, double>();
            foreach (var kv in def.res) d[kv.Key] = Math.Round(kv.Value * scale);
            return d;
        }

        // Label only: which frame the share card is drawn with. The gold one comes with the Supporter Edition.

        /// <summary>Why a share-card style cannot be used (null = fine). Styles: "default", "gold".</summary>
        public string CardBlocker(string cardId)
        {
            if (cardId == "default") return null;
            if (cardId == "gold") return Owns("card:gold") ? null : "Comes with the Supporter Edition.";
            return "Unknown card style.";
        }

        public bool EquipCard(string cardId)
        {
            if (CardBlocker(cardId) != null) return false;
            S.monet.equippedCard = cardId;
            Emit("save", "card");
            return true;
        }
    }
}

// ---- expeditions, battles, Extinction Events (expeditions / battle screens) -----------------------------------
namespace Area69
{
    using System;
    using System.Collections.Generic;

    public sealed partial class Game
    {
        /// <summary>Seconds until an expedition walks back through the blast door (0 once it has).</summary>
        public double Remaining(Expedition e) { return e == null || e.state != "out" ? 0 : Math.Max(0, (e.end - S.clock) / 1000.0); }

        /// <summary>Why a region cannot be visited yet (null = scouted): names the research that opens the next map ring.</summary>
        public string LocLockReason(LocDef loc)
        {
            if (loc == null) return "Unknown location.";
            if (LocUnlocked(loc)) return null;
            string feat = "maptier" + (MapTier() + 1);
            string name = null;
            for (int i = 0; i < ResearchData.All.Count && name == null; i++)
                for (int k = 0; k < ResearchData.All[i].feats.Length; k++) if (ResearchData.All[i].feats[k] == feat) name = ResearchData.All[i].name;
            return "Unscouted: map ring " + loc.tier + ". Research " + (name ?? "Exploration") + (loc.tier > MapTier() + 1 ? " and beyond." : ".");
        }

        /// <summary>The warning PlanExpedition would count this unit under for a hazard (null = protected or not affected).</summary>
        public string UnitHazardNote(string unitRef, string hazard)
        {
            if (string.IsNullOrEmpty(hazard) || !UnitExists(unitRef)) return null;
            string key = WorldData.HazardResist(hazard);
            if (key == "") return null;
            if (unitRef.StartsWith("r") && (hazard == "rad" || hazard == "tox")) return null;
            var st = StatsOf(unitRef);
            if (st.Get("hazardproof") > 0 || st.Get(key) >= 0.4f) return null;
            string hn; WorldData.HazardNames.TryGetValue(hazard, out hn);
            return "No protection: " + (hn ?? "hazard").ToLowerInvariant();
        }

        /// <summary>
        /// Whether a person's phobia would fire in a fight with these opponents (enemy or species ids) in this place
        /// (the same triggers Battle uses when a fighter enters). null = calm.
        /// </summary>
        public string UnitFearNote(string unitRef, string hazard, string modifier, IList<string> opponentIds)
        {
            var h = HumanRef(unitRef);
            if (h == null || h.fear == "") return null;
            var d = HumanData.Fear(h.fear);
            if (d == null || string.IsNullOrEmpty(d.trigger) || StatsOf(unitRef).Get("fearless") > 0) return null;
            string t = d.trigger;
            bool hit = false;
            if (t.StartsWith("haz:"))
            {
                string hz = t.Substring(4);
                hit = (!string.IsNullOrEmpty(hazard) && hazard == hz) || (hz == "dark" && modifier == "blackout") || (hz == "open" && modifier == "airraid");
            }
            else if (opponentIds != null)
            {
                for (int i = 0; i < opponentIds.Count && !hit; i++)
                {
                    var e = WorldData.Enemy(opponentIds[i]);
                    var sp = e == null ? SpeciesData.Get(opponentIds[i]) : null;
                    string id = e != null ? e.id : sp != null ? sp.id : "";
                    string element = e != null ? e.element : sp != null ? sp.element : "";
                    string kind = e != null ? (e.kind == "boss" ? (e.element == "STEEL" ? "robot" : "beast") : e.kind) : sp != null ? "alien" : "";
                    if (t.StartsWith("el:")) hit = element == t.Substring(3);
                    else if (t.StartsWith("sp:")) hit = id == t.Substring(3) || (t == "sp:goose" && id == "swanfoe");
                    else if (t.StartsWith("kind:")) hit = kind == t.Substring(5);
                }
            }
            return hit ? "Afraid of " + d.name.ToLowerInvariant() : null;
        }

        /// <summary>What the Game knows about one option of an expedition decision: its odds and what it pays or costs.</summary>
        public string DecisionHint(Expedition e, int idx, int option)
        {
            if (e == null || e.report == null || idx < 0 || idx >= e.report.decisions.Count) return "";
            var d = e.report.decisions[idx];
            switch (d.kind)
            {
                case "capture":
                {
                    var sp = SpeciesData.Get(d.arg);
                    if (option == 0) return Fmt.Pct(NetChance(d.arg, e.squad)) + " chance. Uses one Containment Net (" + Stock("net") + " in stock).";
                    if (option == 1) return "Starts a capture fight with whoever from the squad is fit. Win it and the specimen comes home.";
                    return "Certain: +" + Fmt.Num(15 + (sp != null ? sp.rarity * 15 : 0)) + " Alien DNA. No specimen.";
                }
                case "cache":
                {
                    int lvl = Math.Max(1, ParseInt(d.arg));
                    if (option == 2) return "Certain: +" + Fmt.Num(60 + lvl * 25) + " vouchers.";
                    Attr attr = option == 0 ? Attr.Str : Attr.Tec;
                    Human best = null; float bv = -1;
                    for (int i = 0; i < S.humans.Count; i++) { float v = EffectiveAttr(S.humans[i], attr); if (IsHumanAvailable(S.humans[i]) && v > bv) { bv = v; best = S.humans[i]; } }
                    if (best == null) { best = S.humans.Count > 0 ? S.humans[0] : null; bv = best != null ? EffectiveAttr(best, attr) : 3; }
                    int need = 9 + Math.Min(6, lvl / 3), ok = 0;
                    for (int roll = 1; roll <= 10; roll++) if (bv + roll >= need) ok++;
                    return (best != null ? First(best.name) : "Somebody") + " tries: " + Fmt.Pct(ok / 10f) + " chance of an item and " + Fmt.Num(40 + lvl * 12) + " materials. Otherwise " + Fmt.Num(20 + lvl * 5) + " scrap.";
                }
                case "rescue":
                    if (option == 0) return "A new member of staff. Beds: " + S.humans.Count + " of " + PopCap() + " taken.";
                    return "Costs 20 food. The Remnant think better of us (+3).";
                case "relic":
                {
                    int lvl = Math.Max(1, ParseInt(d.arg));
                    if (option == 0) return "Certain: +" + Fmt.Num(40 + lvl * 14) + " Research Data.";
                    return "Certain: +" + Fmt.Num(120 + lvl * 40) + " vouchers.";
                }
            }
            return "";
        }

        /// <summary>Share of the lootable stores a lost Extinction Event takes in standard mode.</summary>
        public float ExtinctionLossShare() { return (float)Math.Max(0.05, Math.Min(0.6, B.extinctionLossPct * (1.0 + Mod("raid.loss")))); }

        /// <summary>What losing the next Extinction Event means in this save's mode, in one sentence.</summary>
        public string ExtinctionDefeatNote()
        {
            if (Hardcore) return "Hardcore: defeat ends the run. The facility is lost and goes into the records.";
            int rooms = 2 + Math.Min(2, NextExtinction().level / 10);
            return "Standard: the attackers take " + Fmt.Pct(ExtinctionLossShare()) + " of the basic stores and wreck up to " + rooms + " rooms. Morale drops. Nobody dies and the facility carries on.";
        }

        /// <summary>What withdrawing from a battle of this kind costs, as FinishBattle will apply it.</summary>
        public string RetreatNote(string kind)
        {
            switch (kind)
            {
                case "tutorial": return "No penalty. The goblin goes back into the vents, everyone is patched up, and you can try again at once.";
                case "patrol":
                {
                    var p = CurrentPatrol();
                    double lost = Math.Min(Res("scrap"), 20 + p.level * 5);
                    return "Counts as a defeat. The patrol helps itself to " + Fmt.Num(lost) + " scrap and the squad earns less experience. Nobody who withdraws is injured. The next sweep comes in " + Fmt.Time(Duration(900) / 1000.0) + ".";
                }
                case "capture":
                {
                    float c = CaptureAfterLossChance(ActiveBattle != null ? ActiveBattle.captureBonus : 0);
                    return c > 0 ? "The specimen escapes unless the net holds: " + Fmt.Pct(c) + " chance of dragging it home anyway." : "The specimen escapes. No net has landed, so there is no second chance.";
                }
                case "breach": return "It stays on the loose and the squad earns less experience. It will wander home when it gets hungry.";
                case "extinction": return "Withdrawing is a defeat. " + ExtinctionDefeatNote();
                default: return "Counts as a defeat.";
            }
        }

        /// <summary>
        /// The genome the wild specimen in the pending battle will have if it is caught (same seed as the capture), so
        /// the creature on the battlefield is the one that turns up in containment. null for other battle kinds.
        /// </summary>
        public Genome BattleWildLook()
        {
            var pb = S.battle;
            if (pb == null) return null;
            Alien a = null;
            if (pb.kind == "tutorial") a = NewAlien("goblin", new Rng(Rng.Mix(pb.seed, 7)), "", 1);
            else if (pb.kind == "capture") { var d = FindDecision(pb.arg); if (d != null) a = NewAlien(d.arg, new Rng(d.seed ^ 0x5bd1e995u), "", 1); }
            else if (pb.kind == "breach") a = AlienById(ParseInt(pb.arg));
            return a != null ? a.genome : null;
        }
    }

    /// <summary>Read-only views of a running <see cref="Battle"/> for the battle screen.</summary>
    public static class BattleView
    {
        static System.Reflection.FieldInfo fOrder, fPos, fExtra;
        static bool probed;

        /// <summary>
        /// Who acts next, in order, for the rest of this round (the unit whose turn it is first). The initiative
        /// queue is private to Battle and Combat.cs is not this file's to change, so it is read by reflection;
        /// exact is false if that ever fails and the list falls back on raw speed.
        /// </summary>
        public static List<Fighter> Upcoming(Battle b, int max, out bool exact)
        {
            var list = new List<Fighter>();
            exact = false;
            if (b == null || b.over) return list;
            if (!probed)
            {
                probed = true;
                try
                {
                    var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                    fOrder = typeof(Battle).GetField("order", flags);
                    fPos = typeof(Battle).GetField("orderPos", flags);
                    fExtra = typeof(Battle).GetField("extraTurns", flags);
                }
                catch (Exception) { fOrder = null; }
            }
            if (b.Current != null) list.Add(b.Current);
            try
            {
                var order = fOrder != null ? fOrder.GetValue(b) as List<int> : null;
                var extra = fExtra != null ? fExtra.GetValue(b) as List<int> : null;
                if (order != null && fPos != null)
                {
                    int pos = (int)fPos.GetValue(b);
                    if (extra != null) for (int i = 0; i < extra.Count && list.Count < max; i++) { var f = b.units[extra[i]]; if (f.Alive) list.Add(f); }
                    for (int i = pos; i < order.Count && list.Count < max; i++) { var f = b.units[order[i]]; if (f.Alive && f != b.Current) list.Add(f); }
                    exact = true;
                    return list;
                }
            }
            catch (Exception) { }
            var rest = new List<Fighter>();
            for (int i = 0; i < b.units.Count; i++) if (b.units[i].Alive && b.units[i] != b.Current) rest.Add(b.units[i]);
            rest.Sort((x, y) => { int c = y.spd.CompareTo(x.spd); return c != 0 ? c : x.idx.CompareTo(y.idx); });
            for (int i = 0; i < rest.Count && list.Count < max; i++) list.Add(rest[i]);
            return list;
        }
    }
}

namespace Area69
{
    public sealed partial class Game
    {
        /// <summary>What an expedition's risk setting changes (the multipliers PlanExpedition and the loot roll apply).</summary>
        public static string RiskDesc(string risk)
        {
            switch (risk)
            {
                case "cautious": return "Takes 10% longer against weaker opposition. 20% less loot.";
                case "reckless": return "10% quicker against tougher opposition. 30% more loot, if they make it.";
                default: return "By the book. No adjustments, no heroics.";
            }
        }

        public static string RiskName(string risk) { return risk == "cautious" ? "Cautious" : risk == "reckless" ? "Reckless" : "Balanced"; }

        /// <summary>How a squad left to itself picks its moves in a fight (Battle.doctrine).</summary>
        public static string DoctrineDesc(string doctrine)
        {
            switch (doctrine)
            {
                case "aggressive": return "Unsupervised, they favour hitting things.";
                case "defensive": return "Unsupervised, they favour healing and cover.";
                default: return "Unsupervised, they use their judgement. Such as it is.";
            }
        }
    }
}

namespace Area69
{
    public sealed partial class Game
    {
        /// <summary>How long one batch of a supply takes at the workbench right now (what <see cref="StartSupply"/> uses).</summary>
        public double SupplySeconds() { return CraftSeconds(45); }
    }
}

namespace Area69
{
    public sealed partial class Game
    {
        /// <summary>
        /// Whether two specimens could ever be paired, and why, in words. Says nothing about cost, rest, level or a
        /// free chamber (PreviewBreeding's blocker covers those). Uses the same test as SpeciesCompatible.
        /// </summary>
        public string BreedCompatibilityNote(Alien a, Alien b, out bool compatible)
        {
            compatible = false;
            if (a == null || b == null || a.id == b.id) return "Choose two different specimens.";
            compatible = SpeciesCompatible(a, b);
            bool same = a.species == b.species && a.species2 == b.species2;
            if (same) return a.species2 == "" ? "Same species. Nature has no objections and neither does the paperwork." : "Two of the same hybrid. They breed true.";
            if (compatible) return HasFeat("hybrids") ? "Different species, crossed by Xeno-Compatibility. The result will be a hybrid." : "Related families. They can produce a hybrid without assistance.";
            if (a.species2 != "" || b.species2 != "") return "Hybrids only pair with their own kind until Xeno-Compatibility is researched.";
            return "Unrelated families. Research Xeno-Compatibility to cross anything with anything.";
        }
    }
}

namespace Area69
{
    using System;

    public sealed partial class Game
    {
        /// <summary>
        /// Why no expedition can leave for this place whoever is in the squad (null = choose a squad): the same
        /// gates PlanExpedition applies before it looks at the squad itself, with the unlock reason spelled out.
        /// </summary>
        public string ExpeditionGate(string locId)
        {
            var loc = WorldData.Loc(locId);
            if (loc == null) return "Unknown location.";
            if (!HasRoom("exphq")) return "Build an Expedition Headquarters.";
            if (!LocUnlocked(loc)) return LocLockReason(loc);
            if (ActiveExpeditions() >= ExpeditionSlots()) return "All expedition teams are already out.";
            if (ExtinctionOverdue()) return "The facility is under siege. Deal with the Extinction Event first.";
            return null;
        }

        /// <summary>How many medkits SendExpedition would accept for a squad of this size (one each, from what is in stock).</summary>
        public int MedkitsPackable(int squadSize) { return Math.Max(0, Math.Min(squadSize, (int)Res("medicine"))); }

        /// <summary>Times an expedition has come back from a place.</summary>
        public int LocVisits(string locId) { int v; return S.locVisits.TryGetValue(locId ?? "", out v) ? v : 0; }

        /// <summary>The level a wild specimen found by this expedition decision fights (and is captured) at.</summary>
        public int CaptureLevel(Expedition e) { return e == null ? 1 : DecisionLevel(e.id + ":0"); }
    }
}

namespace Area69
{
    using System;

    public sealed partial class Game
    {
        /// <summary>Whether DAVE's Threat Forecasting module is installed (ExtinctionIntel then names every wave).</summary>
        public bool ExtinctionForecast() { return Mod("auto.forecast") > 0; }

        /// <summary>What being overdue for an Extinction Event is costing, in one sentence (null when not under siege).</summary>
        public string SiegeNote()
        {
            if (!ExtinctionOverdue()) return null;
            int late = S.day.survivalDay - NextExtinctionDay();
            return "Overdue by " + Fmt.Plural(late, "day") + ": the facility is under siege. All production is down 10% and no expedition may leave until this is dealt with.";
        }

        /// <summary>What happens to a squad member who is knocked out in a battle of this kind (FinishBattle's injury rule).</summary>
        public string KnockoutNote(string kind, int enemyLevel)
        {
            if (kind == "tutorial") return "Nobody is injured in this one. Pride excepted.";
            double minutes = (8 + Math.Max(1, enemyLevel) * 2.5) * (Hardcore ? 2.0 : 1.0) * B.injuryHealMult;
            return "Anyone knocked out is sent to the infirmary for about " + Fmt.Time(minutes * 60) + ". Those still standing at the end are not.";
        }

        /// <summary>The specimen a won Extinction Event leaves in the wreckage ("" = none), by species name.</summary>
        public string ExtinctionSpecimenName()
        {
            var sp = SpeciesData.Get(NextExtinction().specimen);
            return sp != null ? sp.name : "";
        }
    }
}

namespace Area69
{
    public sealed partial class Game
    {
        /// <summary>Why the Extinction battle cannot be started yet (null = it is at the gates), with the day it is due.</summary>
        public string ExtinctionGate()
        {
            if (S.runOver) return "This run is over.";
            if (ExtinctionDue()) return null;
            int days = DaysToExtinction();
            return "Not here yet: due on day " + NextExtinctionDay() + " (" + Fmt.Plural(days, "day") + " from now). There is nothing to defend against. Yet.";
        }

        /// <summary>Whether the tutorial's capture fight is the current step (the goblin is in the vents right now).</summary>
        public bool TutorialBattleOffered() { var st = TutorialStep; return st != null && st.id == "capture" && S.battle == null; }
    }
}

namespace Area69
{
    public sealed partial class Game
    {
        /// <summary>The level the next Extinction Event's attackers arrive at (the authored level plus the difficulty modifier), as BuildBattle fields them.</summary>
        public int ExtinctionThreatLevel() { return NextExtinction().level + (int)Mod("enemy.level"); }
    }
}

namespace Area69
{
    using System;

    public sealed partial class Game
    {
        /// <summary>What losing the next Extinction Event costs in the given mode, as FinishExtinction applies it (for a briefing that shows both).</summary>
        public string ExtinctionStakes(bool hardcore)
        {
            if (hardcore) return "Defeat ends the run. The facility is lost and goes into the records.";
            int rooms = 2 + Math.Min(2, NextExtinction().level / 10);
            return "Defeat costs " + Fmt.Pct(ExtinctionLossShare()) + " of the basic stores and wrecks up to " + rooms + " rooms. Morale drops. Nobody dies and the facility carries on.";
        }

        /// <summary>The third way an Extinction Event can end: the round limit runs out with defenders still standing.</summary>
        public string ExtinctionDrawNote() { return "Outlast them to the final round and it is a draw in either mode: nothing won, nothing taken, and the calendar moves on."; }
    }
}

// ============================================================================================ bureau (retirement)

namespace Area69
{
    public sealed partial class Game
    {
        /// <summary>
        /// Whether <see cref="Restart"/> would write this run into the hall of records if it were retired now.
        /// A run that is already over is in the records; a facility still on its first day is not worth a line.
        /// </summary>
        public bool RetirementIsRecorded() { return !S.runOver && S.day.survivalDay > 1; }

        /// <summary>
        /// What this faction charges today as a multiple of its list prices (1.0 = list), standing, haggling and
        /// research included. Asked of <see cref="TradePrice"/> itself, so the rule stays in one place.
        /// </summary>
        public double TradePriceFactor(string faction) { return TradePrice(new TradeOffer { faction = faction, giveAmt = 100000 }) / 100000.0; }

        /// <summary>Whether the faction's standing is so low that <see cref="TradeBlocker"/> turns every offer away.</summary>
        public bool FactionRefusesTrade(string faction) { return Rep(faction) <= -60; }
    }
}
