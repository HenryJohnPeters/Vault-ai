using System.Collections.Generic;

namespace Area69
{
    /// <summary>One variant of one body-part slot. Genes are the building blocks of every creature.</summary>
    public sealed class GeneDef
    {
        public string id, slot, name;
        public int dom;         // dominance: the higher allele of a pair is the one expressed
        public int tier;        // 0 common, 1 uncommon, 2 rare, 3 exotic
        public string ability = "";
        public string pro = "", con = "";
        public Dictionary<string, float> mods = new Dictionary<string, float>();
    }

    public sealed class CatTarget
    {
        public string slot, gene;
        public float w;
        public CatTarget(string slot, string gene, float w) { this.slot = slot; this.gene = gene; this.w = w; }
    }

    /// <summary>A mutagenic catalyst: what you pour on the specimen.</summary>
    public sealed class CatalystDef
    {
        public string id, name, desc, kind;   // kind: radioactive | biological | cybernetic | environmental | rare | admin | serum
        public float instab = 9;
        public float timeMult = 1f;
        public int dna = 10;                  // Alien DNA cost per use
        public string unlock = "";            // research id ("" = available from the start)
        public List<CatTarget> targets = new List<CatTarget>();
        public Dictionary<string, double> craft = new Dictionary<string, double>(); // lab synthesis cost for one dose
    }

    public sealed class SynergyDef
    {
        public string id, name, desc;
        public string[] genes;                // all must be expressed
        public string ability = "";
        public Dictionary<string, float> mods = new Dictionary<string, float>();
    }

    public static class GeneData
    {
        public static readonly string[] Slots = { "body", "skin", "eyes", "mouth", "arms", "legs", "back", "head", "brain", "core" };

        public static readonly Dictionary<string, string> SlotNames = new Dictionary<string, string>
        {
            { "body", "Body" }, { "skin", "Skin" }, { "eyes", "Eyes" }, { "mouth", "Mouth" }, { "arms", "Arms" },
            { "legs", "Legs" }, { "back", "Back" }, { "head", "Headgear" }, { "brain", "Brain" }, { "core", "Core Organ" },
        };

        static GeneDef G(string slot, string id, string name, int dom, int tier, string ability, string pro, string con, params object[] mods)
        {
            return new GeneDef { slot = slot, id = id, name = name, dom = dom, tier = tier, ability = ability, pro = pro, con = con, mods = RoomData.M(mods) };
        }

        // Mod keys understood by AlienSystem: hp atk def spd int (percent, 0.10 = +10%) · gather research detect stealth dig heal
        // (flat skill points) · food (upkeep multiplier add) · contain (difficulty add) · power (flat supply) · instab (passive gain/min)
        // · fly (flag) · radres toxres coldres aires darkres (0..1 hazard resistance) · cute (morale) · evade crit (flat chance)
        public static readonly List<GeneDef> Genes = new List<GeneDef>
        {
            // ---------------------------------------------------------------- body
            G("body", "blob", "Blob", 3, 0, "", "A dependable, load-bearing blob.", ""),
            G("body", "pear", "Pear", 3, 0, "", "Low centre of gravity: hard to knock over.", "Sits down mid-battle.", "def", 0.08f, "spd", -0.04f),
            G("body", "lanky", "Lanky", 2, 0, "", "Reaches the top shelf.", "Snaps in a stiff breeze.", "spd", 0.08f, "gather", 2f, "hp", -0.08f),
            G("body", "chonk", "Absolute Unit", 2, 1, "bodyslam", "Enormous health. Unlocks Body Slam.", "Eats for three. Gets stuck in doors.", "hp", 0.30f, "spd", -0.12f, "food", 0.6f, "contain", 6f),
            G("body", "orb", "Perfect Orb", 1, 1, "", "Rolls. Surprisingly quick downhill.", "Cannot use stairs with dignity.", "spd", 0.10f, "evade", 0.05f, "def", -0.04f),
            G("body", "slug", "Slug", 2, 1, "", "Flat, dense and difficult to injure.", "Leaves a trail the cleaners have named.", "def", 0.14f, "hp", 0.10f, "spd", -0.14f, "toxres", 0.3f),
            G("body", "cube", "Cube", 1, 2, "", "Stackable. Excellent in storage.", "Has corners. Uses them.", "def", 0.20f, "atk", 0.05f, "spd", -0.08f, "contain", -4f),
            G("body", "twin", "Conjoined Twin-Lobe", 1, 3, "doubleact", "Two torsos, one overdraft. Acts twice now and then.", "They disagree about everything.", "hp", 0.15f, "atk", 0.10f, "food", 0.5f, "instab", 0.01f, "contain", 8f),

            // ---------------------------------------------------------------- skin
            G("skin", "smooth", "Smooth", 3, 0, "", "Wipe-clean.", ""),
            G("skin", "scaly", "Scaly", 3, 0, "", "Natural armour.", "Sheds. Everywhere.", "def", 0.12f, "coldres", -0.1f),
            G("skin", "furry", "Furry", 2, 0, "", "Warm, strokeable, good for morale.", "Blocks every drain in the facility.", "coldres", 0.6f, "cute", 2f, "hp", 0.05f),
            G("skin", "slimy", "Slimy", 2, 1, "", "Enemies struggle to get a grip.", "So do the handlers.", "evade", 0.10f, "toxres", 0.3f, "contain", 7f),
            G("skin", "armoured", "Armour Plated", 2, 1, "", "Shrugs off small-arms fire and most criticism.", "Slow, loud, itchy underneath.", "def", 0.32f, "spd", -0.14f, "stealth", -3f),
            G("skin", "radioactive", "Radioactive", 2, 2, "radaura", "Generates electricity and irradiates attackers.", "Staff nearby require lead underpants.", "power", 5f, "radres", 1f, "contain", 10f, "cute", -2f, "atk", 0.06f),
            G("skin", "metallic", "Chrome Finish", 1, 2, "", "Cybernetic plating: tough and immune to poison.", "Vulnerable to electricity and magnets.", "def", 0.22f, "toxres", 1f, "aires", -0.2f, "food", -0.2f),
            G("skin", "camo", "Adaptive Camouflage", 1, 2, "ambush", "Unlocks Ambush. Brilliant at hide and seek.", "Regularly lost by its own handlers.", "stealth", 6f, "evade", 0.06f, "contain", 9f),
            G("skin", "crystal", "Living Crystal", 1, 3, "refract", "Refracts beams back at the sender.", "Brittle. Do not drop.", "def", 0.18f, "hp", -0.12f, "radres", 0.5f, "aires", 0.3f),

            // ---------------------------------------------------------------- eyes
            G("eyes", "two", "Two Eyes", 3, 0, "", "The classic.", ""),
            G("eyes", "cyclops", "Cyclops", 2, 0, "", "Incredible focus: more critical hits.", "No depth perception. Walks into doors.", "crit", 0.08f, "detect", -2f),
            G("eyes", "googly", "Googly", 2, 0, "", "Unbearably endearing.", "They don't actually do anything.", "cute", 4f, "detect", -1f),
            G("eyes", "many", "Far Too Many Eyes", 2, 1, "", "Sees everything. Excellent detection.", "Needs so many eye tests.", "detect", 6f, "crit", 0.03f, "food", 0.15f),
            G("eyes", "stalks", "Eye Stalks", 2, 1, "", "Can look round corners. Superb scout.", "Gets them shut in things.", "detect", 4f, "stealth", 2f, "hp", -0.04f),
            G("eyes", "laser", "Laser Eyes", 1, 2, "eyebeam", "Unlocks Eye Beam. Also toast.", "Cannot wink safely.", "atk", 0.10f, "contain", 8f, "food", 0.2f),
            G("eyes", "none", "No Eyes At All", 1, 2, "", "Navigates by vibes. Immune to blinding and fear.", "Faces the wrong way in photographs.", "int", 0.10f, "darkres", 1f, "crit", -0.04f),
            G("eyes", "compound", "Compound Eyes", 1, 2, "", "Reacts absurdly fast.", "Sees 4,000 of you. Finds it stressful.", "spd", 0.12f, "detect", 3f, "evade", 0.04f),

            // ---------------------------------------------------------------- mouth
            G("mouth", "grin", "Big Grin", 3, 0, "", "Friendly. Possibly.", ""),
            G("mouth", "tiny", "Tiny Mouth", 3, 0, "", "Eats like a bird. A small one.", "Cannot do a convincing roar.", "food", -0.35f, "atk", -0.03f),
            G("mouth", "fangs", "Fangs", 2, 0, "bite", "Unlocks Bite.", "Dental plan not included.", "atk", 0.10f),
            G("mouth", "beak", "Beak", 2, 1, "peck", "Unlocks Peck, which ignores armour.", "Honks.", "atk", 0.06f, "gather", 2f),
            G("mouth", "sucker", "Sucker", 2, 1, "drain", "Unlocks Drain: heals while it harms.", "Leaves marks on the windows.", "hp", 0.06f, "contain", 4f),
            G("mouth", "multi", "Multiple Mouths", 1, 2, "chorus", "Unlocks Chorus, an area scream.", "Food consumption is frankly heroic.", "food", 0.9f, "atk", 0.08f),
            G("mouth", "megaphone", "Megaphone Throat", 1, 2, "shriek", "Unlocks Shriek, which stuns.", "No indoor voice.", "atk", 0.05f, "stealth", -5f, "contain", 5f),
            G("mouth", "zipper", "Zipper", 1, 3, "", "Completely silent. Superb infiltrator.", "Won't tell you what's wrong.", "stealth", 6f, "food", -0.2f, "evade", 0.04f),

            // ---------------------------------------------------------------- arms
            G("arms", "noarms", "No Arms", 3, 0, "", "Streamlined.", "Useless at carrying the shopping.", "spd", 0.05f, "gather", -3f),
            G("arms", "stubby", "Stubby Arms", 3, 0, "", "Adequate for waving.", ""),
            G("arms", "long", "Noodle Arms", 2, 0, "", "Tremendous reach for gathering.", "Tangles.", "gather", 4f, "atk", 0.03f),
            G("arms", "claws", "Claws", 2, 1, "slash", "Unlocks Slash, causing bleeding.", "Cannot be trusted with balloons.", "atk", 0.14f, "gather", -1f, "contain", 4f),
            G("arms", "four", "Four Arms", 2, 1, "flurry", "Unlocks Flurry. Carries twice as much.", "Twice the sleeves. More food.", "atk", 0.10f, "gather", 5f, "food", 0.3f),
            G("arms", "tentacles", "Tentacles", 2, 1, "grapple", "Unlocks Grapple, pinning an enemy.", "Opens its own cage. Repeatedly.", "gather", 3f, "contain", 10f, "def", 0.04f),
            G("arms", "cyberarms", "Cybernetic Arms", 1, 2, "piston", "Unlocks Piston Punch. Mends machinery.", "Needs charging. Crushes mugs.", "atk", 0.18f, "dig", 3f, "power", -1f, "aires", -0.15f),
            G("arms", "pincers", "Pincers", 1, 2, "snip", "Unlocks Snip: cuts through shields.", "Handshakes are a disciplinary matter.", "atk", 0.12f, "def", 0.06f, "dig", 2f),

            // ---------------------------------------------------------------- legs
            G("legs", "stubs", "Stubby Legs", 3, 0, "", "They get there eventually.", ""),
            G("legs", "hoppers", "Hoppers", 2, 0, "", "Fast, springy, hard to hit.", "Bounces into ceilings.", "spd", 0.16f, "evade", 0.04f),
            G("legs", "slugfoot", "Slug Foot", 2, 0, "", "Unshakeable. Climbs walls.", "Speed of a Sunday.", "def", 0.10f, "spd", -0.16f, "toxres", 0.2f),
            G("legs", "tentaclewalk", "Walking Tentacles", 2, 1, "", "Good on any terrain, including ceilings.", "Squelches.", "spd", 0.06f, "dig", 1f, "contain", 4f),
            G("legs", "spider", "Too Many Legs", 2, 1, "", "Very fast. Very unsettling.", "Staff refuse to share a lift.", "spd", 0.22f, "cute", -3f, "contain", 5f),
            G("legs", "wheels", "Wheels", 1, 2, "", "Blistering pace on flat ground.", "Defeated by a single step.", "spd", 0.28f, "dig", -3f, "power", -1f),
            G("legs", "cyberlegs", "Cybernetic Legs", 1, 2, "kick", "Unlocks Hydraulic Kick. Never tires.", "Sets off every alarm.", "spd", 0.18f, "atk", 0.06f, "power", -1f, "stealth", -2f),
            G("legs", "hover", "Hover Pads", 1, 3, "", "Floats. Ignores ground hazards entirely.", "Drifts off when it falls asleep.", "spd", 0.14f, "fly", 1f, "toxres", 0.4f, "power", -2f, "contain", 6f),
            G("legs", "digger", "Burrowing Claws", 1, 2, "", "Outstanding excavator.", "Has redesigned the floor of its enclosure.", "dig", 8f, "spd", 0.04f, "contain", 9f),

            // ---------------------------------------------------------------- back
            G("back", "bare", "Nothing Unusual", 3, 0, "", "A normal back.", ""),
            G("back", "tail", "Tail", 3, 0, "tailwhip", "Unlocks Tail Whip.", "Knocks things off desks.", "atk", 0.05f, "evade", 0.03f),
            G("back", "spikes", "Spikes", 2, 1, "", "Hurts whoever hits it.", "Nobody wants to sit next to it.", "thorns", 0.25f, "def", 0.05f, "cute", -1f),
            G("back", "shell", "Shell", 2, 1, "hunker", "Unlocks Hunker Down.", "Hides during performance reviews.", "def", 0.22f, "spd", -0.10f),
            G("back", "wings", "Wings", 2, 1, "divebomb", "Flight! Unlocks Dive Bomb and aerial scouting.", "Light bones. Escapes upwards.", "fly", 1f, "spd", 0.10f, "detect", 3f, "def", -0.10f, "contain", 8f),
            G("back", "antenna", "Antenna Array", 1, 2, "", "Excellent reception. Boosts research.", "Picks up the shipping forecast.", "research", 4f, "int", 0.06f, "aires", -0.2f),
            G("back", "fin", "Dorsal Fin", 1, 1, "", "Quick, and dramatic in corridors.", "Plays its own theme music.", "spd", 0.08f, "atk", 0.05f, "toxres", 0.2f),
            G("back", "jetpack", "Grafted Jetpack", 1, 3, "strafe", "Flight and Strafing Run.", "Fuel is a line item now.", "fly", 1f, "spd", 0.20f, "power", -2f, "stealth", -4f, "contain", 6f),

            // ---------------------------------------------------------------- head
            G("head", "bald", "Bare Head", 3, 0, "", "Aerodynamic.", ""),
            G("head", "horns", "Horns", 3, 0, "headbutt", "Unlocks Headbutt.", "Gets stuck in doorframes.", "atk", 0.06f),
            G("head", "crest", "Crest", 2, 0, "", "Intimidating display.", "Requires product.", "atk", 0.03f, "cute", 1f),
            G("head", "antlers", "Antlers", 2, 1, "", "Majestic. Doubles as a coat rack.", "Seasonal shedding.", "def", 0.05f, "gather", 2f),
            G("head", "bulb", "Lure Bulb", 1, 1, "", "Lights up dark places.", "Attracts moths. Large ones.", "darkres", 0.8f, "detect", 2f, "stealth", -2f),
            G("head", "mohawk", "Mohawk", 2, 1, "", "+Attitude.", "Refuses to wear a helmet.", "atk", 0.07f, "def", -0.03f),
            G("head", "crown", "Natural Crown", 1, 2, "decree", "Unlocks Royal Decree, rallying allies.", "Insufferable.", "int", 0.05f, "contain", 5f),
            G("head", "aerial", "Satellite Dish", 1, 3, "", "Sees the whole map. Astonishing scout.", "Tilts head constantly to get a signal.", "detect", 7f, "research", 2f, "aires", -0.25f),

            // ---------------------------------------------------------------- brain
            G("brain", "simple", "Simple Brain", 3, 0, "", "Does the job.", ""),
            G("brain", "feral", "Feral Brain", 3, 0, "frenzy", "Unlocks Frenzy. Hits like a lorry.", "Cannot be reasoned with. Or house-trained.", "atk", 0.16f, "int", -0.20f, "contain", 8f),
            G("brain", "smoothbrain", "Smooth Brain", 2, 0, "", "Immune to fear, psychic attacks and nuance.", "Not a thinker.", "int", -0.25f, "hp", 0.10f, "def", 0.06f),
            G("brain", "clever", "Enhanced Brain", 2, 1, "", "A gifted research assistant.", "Clever enough to pick locks.", "int", 0.25f, "research", 5f, "contain", 7f),
            G("brain", "hive", "Hive Mind", 1, 2, "multiply", "Unlocks Multiply: splits off a temporary copy.", "Each copy wants feeding.", "int", 0.05f, "food", 0.3f, "contain", 9f),
            G("brain", "processor", "Implanted Processor", 1, 2, "analyse", "Unlocks Analyse, exposing weak points.", "Can be hacked. Reboots at bad moments.", "int", 0.20f, "research", 3f, "aires", -0.3f, "power", -1f),
            G("brain", "twinbrain", "Two Brains", 1, 2, "", "Twice the thinking.", "They bicker. Slows everything down.", "int", 0.30f, "research", 4f, "spd", -0.10f),
            G("brain", "psychic", "Psychic Lobe", 1, 3, "mindblast", "Unlocks Mind Blast, ignoring armour.", "Knows what you had for lunch. Judges it.", "int", 0.22f, "detect", 3f, "contain", 12f, "instab", 0.01f),

            // ---------------------------------------------------------------- core organ
            G("core", "plain", "Ordinary Innards", 3, 0, "", "Nothing to report.", ""),
            G("core", "gland", "Healing Gland", 2, 1, "goo", "Unlocks Soothing Goo, healing an ally.", "The goo gets on everything.", "heal", 5f, "hp", 0.05f),
            G("core", "regen", "Regenerative Tissue", 2, 1, "", "Heals a little every turn.", "Ravenous afterwards.", "regen", 0.06f, "food", 0.3f),
            G("core", "spore", "Spore Sac", 2, 1, "sporecloud", "Unlocks Spore Cloud, poisoning a row.", "The canteen now requires masks.", "toxres", 1f, "cute", -1f, "contain", 5f),
            G("core", "battery", "Bio-Battery", 1, 2, "zap", "Unlocks Zap. Trickle-charges the facility.", "Static shocks on every door handle.", "power", 3f, "spd", 0.05f, "aires", 0.2f),
            G("core", "reactor", "Internal Reactor", 1, 2, "meltdown", "Major power source. Unlocks Meltdown.", "Glows through clothing. Unstable.", "power", 9f, "radres", 1f, "instab", 0.02f, "contain", 12f),
            G("core", "bureau", "Bureaucratic Organ", 1, 2, "redtape", "Unlocks Red Tape, tying an enemy up in forms.", "Demands everything in triplicate.", "int", 0.08f, "research", 2f, "contain", -6f),
            G("core", "voidsac", "Void Pocket", 1, 3, "voidgulp", "Unlocks Void Gulp. Carries extra loot home.", "Things go in. Not everything comes out.", "gather", 6f, "instab", 0.02f, "contain", 10f),
        };

        static CatalystDef Cat(string id, string name, string kind, float instab, int dna, string unlock, string desc, Dictionary<string, double> craft, params object[] t)
        {
            var c = new CatalystDef { id = id, name = name, kind = kind, instab = instab, dna = dna, unlock = unlock, desc = desc, craft = craft };
            for (int i = 0; i + 2 < t.Length; i += 3) c.targets.Add(new CatTarget((string)t[i], (string)t[i + 1], System.Convert.ToSingle(t[i + 2])));
            return c;
        }

        static Dictionary<string, double> K(params object[] kv)
        {
            var d = new Dictionary<string, double>();
            for (int i = 0; i + 1 < kv.Length; i += 2) d[(string)kv[i]] = System.Convert.ToDouble(kv[i + 1]);
            return d;
        }

        public static readonly List<CatalystDef> Catalysts = new List<CatalystDef>
        {
            Cat("limbs", "Assorted Spare Limbs", "biological", 8, 8, "", "A bucket labelled 'ARMS (MISC)'. Do not ask about the supplier.", K("biomass", 20),
                "arms", "long", 4, "arms", "four", 3, "arms", "claws", 3, "arms", "tentacles", 2, "arms", "pincers", 1, "legs", "hoppers", 3, "legs", "spider", 2, "legs", "tentaclewalk", 2, "back", "tail", 2),
            Cat("eyedrops", "The Wrong Eye Drops", "biological", 7, 8, "", "Found in the medical bay behind the right eye drops.", K("biomass", 12, "water", 30),
                "eyes", "many", 4, "eyes", "cyclops", 3, "eyes", "googly", 4, "eyes", "stalks", 3, "eyes", "compound", 1.5f, "eyes", "none", 1, "eyes", "laser", 0.7f),
            Cat("sludge", "Glowing Sludge", "radioactive", 12, 10, "", "Skimmed off the reactor coolant. Pleasantly warm.", K("scrap", 30, "water", 20),
                "skin", "radioactive", 4, "core", "reactor", 2, "core", "battery", 3, "eyes", "laser", 2, "eyes", "many", 2, "skin", "scaly", 2, "head", "bulb", 2, "body", "chonk", 1),
            Cat("protein", "Protein Shake of Doom", "biological", 8, 8, "", "Banana flavour. The banana is not accounted for in the ingredients.", K("food", 60),
                "body", "chonk", 4, "body", "pear", 3, "body", "lanky", 3, "skin", "armoured", 2, "skin", "scaly", 3, "mouth", "fangs", 3, "head", "horns", 3, "back", "shell", 2, "back", "spikes", 2),
            Cat("pigeon", "Essence of Pigeon", "environmental", 9, 10, "gen_1", "Concentrated from the last flock in the county. They had it coming.", K("biomass", 30, "food", 20),
                "back", "wings", 5, "mouth", "beak", 4, "legs", "hoppers", 3, "back", "fin", 2, "head", "crest", 3, "eyes", "compound", 1, "body", "orb", 2),
            Cat("moist", "Industrial Moisturiser", "environmental", 7, 8, "gen_1", "5-litre drum. 'For external use only on life forms we understand.'", K("water", 80),
                "skin", "slimy", 5, "skin", "smooth", 2, "legs", "slugfoot", 4, "body", "slug", 3, "mouth", "sucker", 3, "core", "gland", 3, "legs", "tentaclewalk", 2, "core", "regen", 2),
            Cat("brainjuice", "Brain Juice", "biological", 11, 14, "gen_2", "Not from concentrate.", K("data", 40, "biomass", 20),
                "brain", "clever", 5, "brain", "twinbrain", 2, "brain", "hive", 2, "brain", "feral", 3, "brain", "smoothbrain", 3, "brain", "psychic", 1, "head", "antlers", 2, "back", "antenna", 2),
            Cat("fungus", "Fungal Culture", "environmental", 8, 10, "gen_2", "It was a sandwich once. It has moved on.", K("biomass", 40),
                "core", "spore", 5, "core", "regen", 3, "skin", "furry", 4, "head", "bulb", 3, "skin", "camo", 1.5f, "legs", "digger", 2, "mouth", "multi", 1),
            Cat("cyberkit", "Cyber Graft Kit", "cybernetic", 10, 12, "cyb_1", "Some assembly required. Some disassembly also required.", K("circuits", 12, "scrap", 40),
                "arms", "cyberarms", 4, "legs", "cyberlegs", 3, "legs", "wheels", 3, "brain", "processor", 3, "skin", "metallic", 3, "back", "jetpack", 1, "back", "antenna", 2, "legs", "hover", 1, "head", "aerial", 1),
            Cat("paperwork", "Form 27B/6 (Triplicate)", "admin", 6, 10, "con_2", "Exposure to sufficient bureaucracy causes measurable physical change.", K("vouchers", 120),
                "core", "bureau", 5, "head", "crown", 2, "mouth", "zipper", 2, "brain", "smoothbrain", 3, "body", "cube", 3, "mouth", "tiny", 3, "eyes", "none", 1),
            Cat("voidshard", "Void Shard", "rare", 16, 20, "xt_1", "A splinter of somewhere else. It hums a tune you almost recognise.", K("data", 150, "circuits", 20),
                "core", "voidsac", 4, "skin", "crystal", 3, "eyes", "none", 2, "brain", "psychic", 3, "legs", "hover", 2, "body", "twin", 1.5f, "body", "cube", 2, "head", "aerial", 1.5f),
            Cat("goo", "Mystery Goo", "rare", 15, 12, "", "Nobody knows what it is. Three people have tasted it.", K("biomass", 50, "dna", 10)),
            new CatalystDef { id = "stabiliser", name = "Stabiliser Serum", kind = "serum", instab = -30, dna = 6, unlock = "gen_1", timeMult = 0.5f,
                desc = "Calms an unstable genome. Tastes of tea, for some reason.", craft = K("medicine", 6, "water", 20) },
        };

        public static readonly List<SynergyDef> Synergies = new List<SynergyDef>
        {
            new SynergyDef { id = "falloutglider", name = "Fallout Glider", genes = new[] { "wings", "radioactive" }, desc = "Irradiates the whole enemy line from above.", ability = "fallout", mods = RoomData.M("atk", 0.10f) },
            new SynergyDef { id = "overthinker", name = "Overthinker", genes = new[] { "many", "clever" }, desc = "Sees every angle. Tremendous research, hesitant in a fight.", mods = RoomData.M("research", 6f, "spd", -0.08f) },
            new SynergyDef { id = "bunker", name = "Walking Bunker", genes = new[] { "armoured", "shell" }, desc = "Practically indestructible. Also practically stationary.", ability = "fortress", mods = RoomData.M("def", 0.25f, "spd", -0.10f) },
            new SynergyDef { id = "toaster", name = "Mostly Toaster", genes = new[] { "cyberarms", "cyberlegs", "processor" }, desc = "More machine than monster. Counts as a robot for repairs.", mods = RoomData.M("atk", 0.15f, "def", 0.15f, "aires", -0.2f, "food", -0.4f) },
            new SynergyDef { id = "frictionless", name = "Frictionless", genes = new[] { "slimy", "slugfoot" }, desc = "Nothing can catch it, hold it or explain it.", mods = RoomData.M("evade", 0.15f, "contain", 6f) },
            new SynergyDef { id = "powerstation", name = "Portable Power Station", genes = new[] { "reactor", "metallic" }, desc = "A walking generator. Powers a whole wing on its own.", mods = RoomData.M("power", 8f) },
            new SynergyDef { id = "thirdeye", name = "Third Eye", genes = new[] { "psychic", "none" }, desc = "Sees without seeing. Its attacks never miss.", mods = RoomData.M("crit", 0.15f, "detect", 5f) },
            new SynergyDef { id = "hugger", name = "Hugger", genes = new[] { "tentacles", "sucker" }, desc = "Grapples now drain health as well.", mods = RoomData.M("hp", 0.10f, "atk", 0.08f) },
            new SynergyDef { id = "showoff", name = "Show-Off", genes = new[] { "wings", "hover" }, desc = "Never touches the ground. Melee attackers mostly miss.", mods = RoomData.M("evade", 0.18f) },
            new SynergyDef { id = "bitey", name = "Bitey", genes = new[] { "fangs", "feral" }, desc = "Bites twice. Has been asked not to. Bites the person asking.", mods = RoomData.M("atk", 0.18f, "contain", 5f) },
            new SynergyDef { id = "management", name = "Middle Management", genes = new[] { "bureau", "crown" }, desc = "Calls a Mandatory Meeting, stunning absolutely everybody.", ability = "meeting", mods = RoomData.M("int", 0.10f) },
            new SynergyDef { id = "toocute", name = "Unbearably Cute", genes = new[] { "googly", "tiny" }, desc = "Enemies hesitate to hit it. Staff morale soars.", mods = RoomData.M("cute", 6f, "evade", 0.10f) },
            new SynergyDef { id = "mouldy", name = "Gone Off", genes = new[] { "spore", "furry" }, desc = "Spore clouds last longer and smell like a gym bag.", mods = RoomData.M("atk", 0.08f, "toxres", 0.5f, "cute", -3f) },
            new SynergyDef { id = "hotspot", name = "Mobile Hotspot", genes = new[] { "antenna", "processor" }, desc = "Free Wi-Fi follows it around. Research surges.", mods = RoomData.M("research", 8f) },
            new SynergyDef { id = "choir", name = "Full Choir", genes = new[] { "multi", "hive" }, desc = "Every mouth, every copy, one terrible note.", mods = RoomData.M("atk", 0.20f, "stealth", -6f) },
            new SynergyDef { id = "tunnelking", name = "Tunnel King", genes = new[] { "digger", "slug" }, desc = "Excavates at an astonishing rate and enjoys it far too much.", mods = RoomData.M("dig", 8f) },
            new SynergyDef { id = "disco", name = "Disco Ball", genes = new[] { "crystal", "laser" }, desc = "Eye beams bounce off its own skin and hit everyone.", ability = "discoinferno", mods = RoomData.M("atk", 0.10f) },
            new SynergyDef { id = "lorry", name = "Runaway Lorry", genes = new[] { "chonk", "wheels" }, desc = "A great deal of mass, moving very fast, with no brakes.", mods = RoomData.M("atk", 0.20f, "spd", 0.10f) },
        };

        static Dictionary<string, GeneDef> byId;
        static Dictionary<string, CatalystDef> catById;
        static Dictionary<string, List<GeneDef>> bySlot;

        public static GeneDef Get(string id)
        {
            if (byId == null)
            {
                var d = new Dictionary<string, GeneDef>();
                foreach (var g in Genes) d[g.id] = g;
                byId = d;
            }
            GeneDef def;
            return id != null && byId.TryGetValue(id, out def) ? def : null;
        }

        public static List<GeneDef> InSlot(string slot)
        {
            if (bySlot == null)
            {
                var d = new Dictionary<string, List<GeneDef>>();
                foreach (var s in Slots) d[s] = new List<GeneDef>();
                foreach (var g in Genes) d[g.slot].Add(g);
                bySlot = d;
            }
            List<GeneDef> l;
            return bySlot.TryGetValue(slot, out l) ? l : new List<GeneDef>();
        }

        public static CatalystDef Catalyst(string id)
        {
            if (catById == null)
            {
                var d = new Dictionary<string, CatalystDef>();
                foreach (var c in Catalysts) d[c.id] = c;
                catById = d;
            }
            CatalystDef def;
            return id != null && catById.TryGetValue(id, out def) ? def : null;
        }

        public static readonly string[] TierNames = { "Common", "Uncommon", "Rare", "Exotic" };
    }
}
