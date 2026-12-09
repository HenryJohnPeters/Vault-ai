using System;
using System.Collections.Generic;

namespace Area69
{
    // =====================================================================================
    //  Persistent game state. Everything in this file is plain data (public fields only) so
    //  the reflection JSON mapper can round-trip it. Behaviour lives in Systems/*.
    //  RULE: only add fields, never rename/remove, and bump GameState.CurrentVersion with a
    //  migration step in SaveSystem when semantics change.
    // =====================================================================================

    public enum Attr { Str = 0, Tec = 1, Int = 2, Sur = 3, Com = 4, Soc = 5, Dex = 6, Res = 7 }

    public sealed class GameState
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public uint seed;
        public uint rng;                    // running PRNG state for "live" randomness
        public string facilityName = "AREA 69";
        public string mode = "standard";    // "standard" | "hardcore"
        public bool runOver;                // hardcore only: the run has ended

        // ---- time
        public long createdUtc;             // wall clock (ms since Unix epoch) at creation
        public long lastWallUtc;            // last wall clock seen by the simulation
        public long clock;                  // sanitised monotonic game clock (ms). All timers use this.
        public long playedMs;               // foreground time
        public int clockRollbacks;          // times the device clock went backwards (diagnostic)

        // ---- economy
        public Dictionary<string, double> res = new Dictionary<string, double>();
        public Dictionary<string, int> stock = new Dictionary<string, int>(); // catalysts, supplies, parts

        // ---- world
        public Facility facility = new Facility();
        public List<Human> humans = new List<Human>();
        public List<Alien> aliens = new List<Alien>();
        public List<Robot> robots = new List<Robot>();
        public List<Human> applicants = new List<Human>();   // survivors waiting at the blast door
        public List<Item> items = new List<Item>();
        public List<Job> jobs = new List<Job>();
        public List<Expedition> expeditions = new List<Expedition>();
        public ResearchState research = new ResearchState();
        public Dictionary<string, int> factionRep = new Dictionary<string, int>();
        public Dictionary<string, int> locVisits = new Dictionary<string, int>();
        public List<TradeOffer> trades = new List<TradeOffer>();
        public int tradesDateKey;

        // ---- progression cycles
        public DayState day = new DayState();
        public DailyState daily = new DailyState();
        public WeeklyState weekly = new WeeklyState();

        // ---- narrative
        public List<LogEntry> log = new List<LogEntry>();
        public List<Incident> incidents = new List<Incident>();
        public Dictionary<string, int> eventSeen = new Dictionary<string, int>();
        public Dictionary<string, long> cooldowns = new Dictionary<string, long>();
        public List<ChainedEvent> chains = new List<ChainedEvent>();
        public AwayReport away;             // "while you were gone" summary awaiting display

        // ---- collection / records
        public Codex codex = new Codex();
        public Records records = new Records();
        public List<string> achievements = new List<string>();
        public Dictionary<string, double> stats = new Dictionary<string, double>();

        // ---- meta
        public DaveState dave = new DaveState();
        public int tutorial;                // index into Tutorial.Steps; >= count means finished
        public Settings settings = new Settings();
        public MonetState monet = new MonetState();
        public int nextId = 1;
        public PendingBattle battle;        // an interactive battle that was started but not resolved

        // ---- carry-over fractions (added after v1; absent in older saves, which simply start from zero)
        public Dictionary<string, float> xpFrac = new Dictionary<string, float>(); // unit ref -> experience earned on the job but not yet a whole point

        // ---- deliveries that are owed but have nowhere to go yet (added after v1; absent in older saves)
        public List<PendingArrival> arrivals = new List<PendingArrival>();   // specimens waiting for a containment cell
    }

    // ------------------------------------------------------------------------- facility

    public sealed class Facility
    {
        public int cols = 9;
        public int shaftX = 4;
        /// <summary>One bitmask per excavated row (bit x set ⇒ cell is dug).</summary>
        public List<int> dug = new List<int>();
        public List<Room> rooms = new List<Room>();
        public string theme = "default";
    }

    public sealed class Room
    {
        public int id;
        public string def;
        public int x, y;
        public int level = 1;
        /// <summary>"building" | "active" | "upgrading" | "damaged"</summary>
        public string state = "building";
        public int damage;                  // 0..100, >0 only while damaged
        public double buffer;               // uncollected production
        public string spec = "";            // chosen specialisation id
        public long offlineUntil;           // temporarily disabled by an incident
        public List<int> staff = new List<int>();   // human ids
        public List<int> guests = new List<int>();  // alien ids working here
        public List<int> bots = new List<int>();    // robot ids working here
        public string theme = "";
        public float breach;                // containment pressure 0..100 (containment rooms only)
    }

    // ------------------------------------------------------------------------- units

    public sealed class HumanLook
    {
        public int skin, hair, hairCol, face, eyes, mouth, extra, outfit, body;
    }

    public sealed class Human
    {
        public int id;
        public string name = "";
        public string sex = "x";            // 'm' | 'f' | 'x' – only used for name/pronoun pools
        public int age = 30;
        public HumanLook look = new HumanLook();
        public int[] attrs = new int[8];
        public string cls = "";             // specialisation id, "" until chosen (level 3+)
        public int level = 1;
        public int xp;
        public int skillPts;
        public List<string> skills = new List<string>();
        public List<string> traits = new List<string>();
        public string fear = "";
        public string ambition = "";
        public bool ambitionDone;
        public string job = "";             // flavour profession from the old world
        public float hp = 100;              // 0..100 condition
        public long injuredUntil;
        public float morale = 60;
        public int room = -1;               // assigned room id
        public string busy = "";            // "" | "exp:ID" | "job:ID"
        public int weapon = -1, armour = -1, gadget = -1, cyber = -1; // item ids
        public Dictionary<int, int> rel = new Dictionary<int, int>(); // other human id -> affinity -100..100
        public int partner = -1;
        public int mentor = -1;
        public int cloneOf = -1;
        public int joinedDay = 1;
        public int kills, expeditions, battles, repairs;
        public int trained;                 // attribute points gained from training courses
        public List<string> memories = new List<string>(); // short personal history lines
        public bool favourite;
    }

    public sealed class GenePair
    {
        public string a = "";               // first allele
        public string b = "";               // second allele
    }

    public sealed class Genome
    {
        /// <summary>slot id -> allele pair. The expressed gene is resolved by dominance.</summary>
        public Dictionary<string, GenePair> slots = new Dictionary<string, GenePair>();
        public int hue;                     // 0..359 primary skin hue
        public int hue2;                    // accent hue
        public float size = 1f;             // 0.6..1.8
        public int pattern;                 // 0 none, 1 spots, 2 stripes, 3 patches, 4 freckles
        public uint lookSeed;               // small per-individual variation
    }

    public sealed class Alien
    {
        public int id;
        public string name = "";
        public string species = "";         // species id of the dominant lineage
        public string species2 = "";        // second lineage for hybrids ("" if pure)
        public string hybridName = "";      // display species name for hybrids
        public Genome genome = new Genome();
        public int level = 1;
        public int xp;
        public int skillPts;
        public List<string> skills = new List<string>();
        public string role = "";            // chosen role specialisation id
        public string persona = "";         // personality id
        public float hp = 100;
        public long injuredUntil;
        public float instability;           // 0..100
        public float mood = 60;
        public int room = -1;               // containment room id
        public int work = -1;               // room id it is assigned to help in
        public string busy = "";
        public int gear = -1;               // item id
        public int generation = 1;
        public int mutations;
        public int parentA = -1, parentB = -1;
        public int foundDay = 1;
        public string origin = "";          // where it came from (location / "bred" / "starter")
        public int kills, expeditions, battles, escapes;
        public long looseUntil;             // while "loose": when it wanders home by itself
        public List<string> synergies = new List<string>();
        public List<string> memories = new List<string>();
        public bool favourite;
    }

    public sealed class Robot
    {
        public int id;
        public string name = "";
        public string model = "";
        public int level = 1;
        public int xp;
        public Dictionary<string, int> parts = new Dictionary<string, int>(); // slot -> upgrade tier
        public string chip = "";            // personality chip id
        public float hp = 100;
        public long injuredUntil;
        public float glitch;                // 0..100 malfunction build-up
        public int room = -1;
        public string busy = "";
        public int kills, expeditions, battles;
        public List<string> memories = new List<string>();
        public bool favourite;
    }

    public sealed class Item
    {
        public int id;
        public string def = "";
        public int rarity;                  // 0 common .. 4 legendary
        public int level;                   // upgrade level
        public string affix = "";           // unique effect id
        public string owner = "";           // unit ref "h3" / "a2" / "r1" or ""
        public bool isNew = true;
        public bool favourite;              // kept: never salvaged or recycled automatically
    }

    // ------------------------------------------------------------------------- timed activities

    public sealed class Job
    {
        public int id;
        /// <summary>dig | build | upgrade | repair | research | mutate | breed | clone | train | heal | craft | robot | salvage</summary>
        public string kind = "";
        public long start, end;
        public int room = -1;               // room where it happens (or target room for build/upgrade)
        public string def = "";             // def id (room def, research id, catalyst, recipe, model…)
        public string unit = "";            // primary unit ref
        public string unit2 = "";           // secondary unit ref (breeding partner)
        public int x, y;                    // grid target for dig/build
        public uint seed;                   // outcome seed fixed at commit time
        public float bonus;                 // player-earned bonus (e.g. stabilisation score 0..1)
        public bool bonusUsed;
        public bool done;                   // finished and waiting for the player to reveal/collect
        public bool adBoosted;
        public string arg = "";
    }

    public sealed class Expedition
    {
        public int id;
        public string loc = "";
        public List<string> squad = new List<string>();   // unit refs
        public long start, end;
        public int tier;                    // 0 short, 1 standard, 2 major
        public string objective = "scavenge";
        public string risk = "balanced";    // cautious | balanced | reckless
        public string strategy = "balanced";// combat doctrine
        public int food, water, meds;       // packed supplies
        public List<int> gear = new List<int>();
        public uint seed;
        /// <summary>"out" | "back" (resolved, report waiting) | "done"</summary>
        public string state = "out";
        public ExpReport report;
        public bool doubled;                // rewarded-ad doubling already applied
        public bool hot;                    // launched during a dynamic opportunity
        public bool delayed;                // the report is written but the squad is still on its way home (a "time+" story beat)
        public bool recalled;               // ordered home early: the report covers only the part of the trip that was made
        public float recallShare;           // share of the planned trip completed when the recall was ordered (0..1)
    }

    public sealed class ExpReport
    {
        public List<string> lines = new List<string>();
        public Dictionary<string, double> loot = new Dictionary<string, double>();
        public Dictionary<string, int> stock = new Dictionary<string, int>();
        public List<string> itemDefs = new List<string>();
        public List<int> itemRarity = new List<int>();
        public List<ExpDecision> decisions = new List<ExpDecision>();
        public Dictionary<string, int> xp = new Dictionary<string, int>();   // unit ref -> xp
        public Dictionary<string, int> hurt = new Dictionary<string, int>(); // unit ref -> minutes injured
        public int score;                   // 0..100 overall success
        public int fights, wins;
        public bool retreated;
        public bool claimed;
        public string headline = "";
    }

    public sealed class ExpDecision
    {
        public string kind = "";            // capture | rescue | cache | trade | relic
        public string text = "";
        public string arg = "";             // species id / faction id / etc.
        public uint seed;
        public bool resolved;
        public string outcome = "";
        public List<string> options = new List<string>();
    }

    public sealed class PendingBattle
    {
        public string kind = "";            // patrol | capture | extinction | breach | defence
        public string arg = "";
        public uint seed;
        public List<string> squad = new List<string>();
        public int expedition = -1;
        public long started;
        // ---- added after v1 so an interrupted fight resumes where it stopped (absent in older saves: those restart at round one)
        /// <summary>Both sides exactly as they stood when the fight began (opaque text owned by Battle.Snapshot / Battle.Restore).</summary>
        public List<string> setup = new List<string>();
        /// <summary>The player's inputs so far. The engine is deterministic, so setup + seed + journal reproduce the position.</summary>
        public BattleJournal journal = new BattleJournal();
        public bool auto;                   // the AUTO switch on the battle screen
        public string doctrine = "balanced";// aggressive | balanced | defensive: how units left to themselves behave
    }

    /// <summary>
    /// The inputs of an interactive battle, in order. Written by <see cref="Battle"/> as the fight is driven
    /// (Next, then Act or AutoAct for the unit it returned) and replayed by Battle.Replay.
    /// </summary>
    public sealed class BattleJournal
    {
        /// <summary>
        /// One entry per turn taken by a unit that takes orders (the player's own, not structures or summons):
        /// "ability" or "ability>targetIndex" for an order, "~a" / "~b" / "~d" for a turn left to the squad under
        /// the aggressive / balanced / defensive doctrine. Enemy and structure turns need no entry.
        /// </summary>
        public List<string> inputs = new List<string>();
        public int acts;                    // turns completed so far by anybody (orders, auto turns, enemy turns)
        public bool turnOpen;               // a unit has been handed the turn and has not acted yet
        public bool withdrew;               // the squad was ordered to withdraw
        public bool full;                   // the list reached Battle.JournalCap: nothing later is recorded and a resume stops there
    }

    /// <summary>A specimen that is owed to the facility and is delivered as soon as there is a containment cell for it.</summary>
    public sealed class PendingArrival
    {
        public string species = "";
        public int level = 1;
        public string origin = "";          // where it came from, as Alien.origin
        public uint seed;                   // fixes its genome, name and temperament
        public string note = "";            // why it is owed, for the log line when it arrives ("tutorial" = the goblin from the vents)
    }

    // ------------------------------------------------------------------------- research / cycles

    public sealed class ResearchState
    {
        public List<string> done = new List<string>();
        public int breakthroughs;
    }

    public sealed class DayState
    {
        public int survivalDay = 1;
        public int lastAdvanceKey;          // date key of the last advancement
        public int maxDateKeySeen;          // guards against advancing again after a clock rollback
        public int extinctionsSurvived;
        public int extinctionsFailed;
        public int lastExtinctionDay;       // last 7-multiple that has been fought (won or lost)
        public bool extinctionWon;
        public int repairsOwed;
    }

    public sealed class Objective
    {
        public string def = "";
        public double baseline;             // stat value when issued
        public int target;
        public bool claimed;
    }

    public sealed class DailyState
    {
        public int dateKey;
        public List<Objective> objectives = new List<Objective>();
        public int calendarIndex;           // cumulative login rewards claimed (never resets)
        public int calendarKey;             // date key of last calendar claim
        public bool reportSeen;
        public List<string> hotLocs = new List<string>();
    }

    public sealed class WeeklyState
    {
        public int weekKey;
        public string ev = "";
        public double baseline;
        public bool claimed;
    }

    public sealed class TradeOffer
    {
        public string faction = "";
        public string give = "";            // resource/stock the player pays
        public int giveAmt;
        public string get = "";
        public int getAmt;
        public bool isStock;                // "get" is a stock item rather than a resource
        public bool used;
        public string text = "";
    }

    // ------------------------------------------------------------------------- narrative

    public sealed class LogEntry
    {
        public long t;
        public int day;
        public string kind = "";            // info | good | bad | dave | story | discovery
        public string text = "";
    }

    public sealed class Incident
    {
        public int id;
        public string ev = "";              // event def id
        public long t;
        public Dictionary<string, string> cast = new Dictionary<string, string>(); // role -> unit ref / room id
        public string text = "";            // resolved text
        public bool resolved;
        public string outcome = "";
        public uint seed;
        public bool offline;
        public int choice = -1;             // index of the option the player picked
        public bool passed;                 // result of the skill check, if the choice had one
        public List<string> effects = new List<string>(); // human-readable consequences, for the result card
    }

    public sealed class ChainedEvent
    {
        public string ev = "";
        public long at;
        public Dictionary<string, string> cast = new Dictionary<string, string>();
    }

    public sealed class AwayReport
    {
        public long seconds;
        public bool capped;
        public Dictionary<string, double> produced = new Dictionary<string, double>();
        public List<string> lines = new List<string>();
        public int jobsDone, expeditionsBack, incidents;
        public string daveLine = "";
    }

    // ------------------------------------------------------------------------- collection / records

    public sealed class Codex
    {
        public Dictionary<string, int> species = new Dictionary<string, int>();   // id -> times obtained
        public Dictionary<string, int> genes = new Dictionary<string, int>();     // gene id -> times seen
        public Dictionary<string, int> hybrids = new Dictionary<string, int>();   // "a+b" -> count
        public Dictionary<string, int> synergies = new Dictionary<string, int>();
        public Dictionary<string, int> outcomes = new Dictionary<string, int>();  // "catalyst>gene" discovered
        public List<string> seenRooms = new List<string>();
        public List<string> seenEnemies = new List<string>();
    }

    public sealed class RunRecord
    {
        public string mode = "standard";
        public int day;
        public int score;
        public int extinctions;
        public long endedUtc;
        public uint seed;
        public bool assisted;               // any ad/purchase advantage used
        public string facility = "";
    }

    public sealed class Records
    {
        public int bestDay;
        public int bestScore;
        public int hardcoreBestDay;
        public int hardcoreBestScore;
        public List<RunRecord> runs = new List<RunRecord>();
        public bool assisted;               // this save has used gameplay-affecting ad boosts
    }

    // ------------------------------------------------------------------------- meta

    public sealed class DaveState
    {
        public List<string> modules = new List<string>();
        public int mood = 50;
        public int linesSaid;
        public string lastLine = "";
        public long lastLineAt;
    }

    public sealed class Settings
    {
        public float music = 0.7f;
        public float sfx = 0.9f;
        public float voice = 0.8f;
        public bool haptics = true;
        public bool shake = true;
        public bool reducedMotion;
        public bool largeText;
        public bool colourAids = true;      // icons/shapes in addition to colour
        public int quality = 1;             // 0 battery saver, 1 balanced, 2 fancy
        public bool notifications = true;
        public bool notifyExpeditions = true, notifyLab = true, notifyBuild = true, notifyTraining = true, notifyExtinction = true;
        public int quietFrom = 22, quietTo = 8;
        public bool analytics;              // opt-in
        public bool introSeen;
        public long debugTimeOffsetMs;      // developer time travel
    }

    public sealed class MonetState
    {
        public List<string> owned = new List<string>();     // entitlement ids (mirrors the store)
        public int sessions;
        public long lastInterstitialAt;
        public int interstitialsToday;
        public int adsDateKey;
        public int rewardedToday;
        public List<string> grantedTokens = new List<string>(); // idempotency tokens for reward grants
        public string equippedTheme = "default";
        public string equippedCard = "default";
    }
}
