using System.Collections.Generic;

namespace Area69
{
    public sealed class TraitDef
    {
        public string id, name, desc;
        public Dictionary<string, float> mods = new Dictionary<string, float>();
        public string[] excludes = new string[0];
    }

    public sealed class FearDef { public string id, name, trigger; }      // trigger: "el:MOIST" | "sp:goose" | "haz:dark" | "kind:robot" | "kind:alien"

    public sealed class AmbitionDef { public string id, text, check; public int target; }

    public sealed class ClassDef
    {
        public string id, name, desc, element = "FLESH";
        public Attr a1, a2;                 // primary attributes (grow faster, drive combat)
        public string reach = "ranged";
        public string basic = "shoot";
        public string ability;              // granted on taking the class
        public string[] roomTags = new string[0];   // +work in rooms with these tags
        public Dictionary<string, float> mods = new Dictionary<string, float>();
        public List<SkillDef> skills = new List<SkillDef>();   // two branches (A = index 0..2, B = 3..5), three tiers each
    }

    public static class HumanData
    {
        public static readonly string[] AttrNames = { "Strength", "Technical", "Intelligence", "Survival", "Combat", "Social", "Dexterity", "Resilience" };
        public static readonly string[] AttrShort = { "STR", "TEC", "INT", "SUR", "COM", "SOC", "DEX", "RES" };
        public static readonly string[] AttrDesc =
        {
            "Lifting, carrying, hitting. Melee damage and excavation.",
            "Machines, reactors, repairs and robots.",
            "Research, genetics, medicine and not pressing that.",
            "Farming, foraging, handling specimens, expeditions.",
            "Weapon handling and battlefield nous.",
            "Morale, trade, recruitment and negotiation.",
            "Speed, aim, dodging and fine work.",
            "Health, radiation tolerance and putting up with it all.",
        };

        public static readonly string[] MaleNames = { "Keith", "Nigel", "Trevor", "Colin", "Derek", "Clive", "Gavin", "Norman", "Rupert", "Desmond", "Malcolm", "Graham", "Terry", "Roy", "Alan", "Brian", "Dennis", "Stuart", "Neville", "Howard", "Raj", "Tariq", "Kwame", "Wei", "Piotr", "Hamish", "Dai", "Seamus", "Cedric", "Barnaby" };
        public static readonly string[] FemaleNames = { "Sharon", "Tracey", "Maureen", "Brenda", "Doreen", "Pauline", "Linda", "Janet", "Susan", "Beryl", "Gladys", "Wendy", "Denise", "Yvonne", "Mavis", "Priya", "Aisha", "Ngozi", "Mei", "Agnieszka", "Morag", "Bronwen", "Siobhan", "Fiona", "Deborah", "Hazel", "Olive", "Edna", "Philippa", "Winifred" };
        public static readonly string[] NeutralNames = { "Sam", "Alex", "Jo", "Charlie", "Robin", "Pat", "Ash", "Morgan", "Frankie", "Jules" };
        public static readonly string[] Surnames = { "Higginbottom", "Crumb", "Pilkington", "Sprocket", "Biggins", "Thistlewood", "Grimsby", "Ramsbottom", "Wainwright", "Nettles", "Pratt", "Bottomley", "Scroggins", "Fudge", "Marrow", "Gubbins", "Tuppence", "Winterbottom", "Smedley", "Oddie", "Patel", "Khan", "Okafor", "Chen", "Kowalski", "McTavish", "Evans", "O'Malley", "Blenkinsop", "Trubshaw", "Wigglesworth", "Entwistle", "Dankworth", "Clutterbuck", "Shufflebottom", "Postlethwaite", "Mudge", "Crabtree", "Lumley", "Stubbs" };

        /// <summary>Old-world professions: name, favoured attribute index.</summary>
        public static readonly string[][] Jobs =
        {
            new[] { "Regional Manager", "5" }, new[] { "Lollipop Man", "7" }, new[] { "Traffic Warden", "7" }, new[] { "Estate Agent", "5" },
            new[] { "Dinner Lady", "3" }, new[] { "IT Support", "1" }, new[] { "Pub Landlord", "5" }, new[] { "Bus Driver", "6" },
            new[] { "Tax Inspector", "2" }, new[] { "Dog Groomer", "3" }, new[] { "Geography Teacher", "2" }, new[] { "Lifeguard", "0" },
            new[] { "Wedding DJ", "5" }, new[] { "Call Centre Agent", "7" }, new[] { "Plumber", "1" }, new[] { "Vicar", "5" },
            new[] { "Influencer", "5" }, new[] { "Bin Man", "0" }, new[] { "Librarian", "2" }, new[] { "Taxidermist", "6" },
            new[] { "Mime", "6" }, new[] { "Middle Manager", "5" }, new[] { "Car Park Attendant", "3" }, new[] { "Chiropodist", "6" },
            new[] { "Nuclear Physicist (Honest)", "2" }, new[] { "Magician's Assistant", "6" }, new[] { "Florist", "3" }, new[] { "Milkman", "3" },
            new[] { "Bouncer", "4" }, new[] { "Quantity Surveyor", "1" }, new[] { "Paintball Instructor", "4" }, new[] { "Scout Leader", "3" },
            new[] { "Security Guard", "4" }, new[] { "Electrician", "1" }, new[] { "Vet", "2" }, new[] { "Scaffolder", "0" },
        };

        // Human mod keys: work (all room work) · work.<tag> · xp · atk def hp spd (percent) · crit evade (flat) · loot safety (expeditions)
        // · moraleSelf · aura (facility morale) · rel (relationship speed) · radres toxres · handler · trade · incident · research
        static TraitDef T(string id, string name, string desc, params object[] mods) { return new TraitDef { id = id, name = name, desc = desc, mods = RoomData.M(mods) }; }
        static TraitDef TX(string id, string name, string desc, string[] excl, params object[] mods) { var t = T(id, name, desc, mods); t.excludes = excl; return t; }

        public static readonly List<TraitDef> Traits = new List<TraitDef>
        {
            T("curious", "Dangerously Curious", "+12% research. Causes rather more incidents.", "research", 0.12f, "incident", 0.25f),
            TX("stupid", "Chronically Stupid", "Hopeless at science; immune to fear and bad morale.", new[] { "competent", "quiz" }, "research", -0.25f, "fearless", 1f, "moraleSelf", 6f),
            T("button", "Compulsive Button Presser", "+10% technical work. Occasionally presses THE button.", "work.utility", 0.10f, "work.reactor", 0.10f, "incident", 0.2f),
            TX("competent", "Surprisingly Competent", "+8% to all work. Nobody saw it coming.", new[] { "stupid", "clumsy" }, "work", 0.08f),
            T("lucky", "Suspiciously Lucky", "More loot, fewer injuries, more critical hits.", "loot", 0.12f, "safety", 0.15f, "crit", 0.06f),
            T("paperwork", "Allergic to Paperwork", "−15% research, +10% attack. Sneezes near forms.", "research", -0.15f, "atk", 0.10f),
            T("conspiracy", "Conspiracy Theorist", "Spots things others miss. Hard to share a room with.", "detect", 3f, "rel", -0.2f, "safety", 0.05f),
            T("secretalien", "Secretly an Alien", "Brilliant with specimens. Resistant to radiation. Blinks sideways.", "handler", 0.25f, "radres", 0.5f, "work.contain", 0.15f),
            TX("angry", "Permanently Angry", "+12% attack. Makes friends slowly and enemies quickly.", new[] { "optimist" }, "atk", 0.12f, "rel", -0.35f),
            T("ambitious", "Unnecessarily Ambitious", "+15% experience. Has a five-year plan. In a bunker.", "xp", 0.15f, "moraleSelf", -3f),
            TX("brave", "Reckless", "+8% attack, +6% speed, gets hurt more.", new[] { "coward" }, "atk", 0.08f, "spd", 0.06f, "safety", -0.10f),
            TX("coward", "Tactical Retreater", "Dodges superbly. Attacks apologetically.", new[] { "brave" }, "evade", 0.10f, "atk", -0.06f, "safety", 0.12f),
            T("tea", "Runs on Tea", "+10% to all work while water is plentiful.", "work", 0.06f, "teapowered", 1f),
            TX("clumsy", "Catastrophically Clumsy", "−6% work. A magnet for workplace incidents.", new[] { "competent" }, "work", -0.06f, "incident", 0.3f, "evade", -0.03f),
            TX("optimist", "Relentless Optimist", "Lifts the whole facility's morale. Can be a lot before 9am.", new[] { "pessimist", "angry" }, "aura", 2f, "moraleSelf", 8f),
            TX("pessimist", "Seasoned Pessimist", "Never disappointed. Morale barely moves, in either direction.", new[] { "optimist" }, "moralefloor", 45f, "aura", -1f),
            T("gossip", "Office Gossip", "Relationships form twice as fast. So do feuds.", "rel", 1.0f, "trade", 0.05f),
            T("loner", "Prefers Own Company", "+8% work, forms relationships slowly.", "work", 0.08f, "rel", -0.5f),
            T("manager", "Former Middle Manager", "+12% in admin rooms. Schedules meetings about meetings.", "work.admin", 0.12f, "aura", -1f),
            TX("quiz", "Pub Quiz Champion", "+10% research. Insufferable on Thursdays.", new[] { "stupid" }, "research", 0.10f),
            T("knowsaguy", "Knows A Guy", "Better trades and more recruits.", "trade", 0.15f, "recruit", 0.15f),
            T("greenfingers", "Green Fingers", "+18% in food and bio rooms.", "work.food", 0.18f, "work.bio", 0.18f),
            T("ironstomach", "Iron Stomach", "Eats anything. Resists toxins. Needs less food.", "toxres", 0.6f, "eat", -0.3f),
            T("glows", "Glows Slightly", "Radiation resistant. Handy in a power cut.", "radres", 0.7f, "work.hazard", 0.10f),
            T("unionrep", "Union Representative", "Raises facility morale. Slows everything down by 2%.", "aura", 3f, "work", -0.02f),
            T("overconfident", "Dangerously Overconfident", "+10% attack, −8% defence.", "atk", 0.10f, "def", -0.08f),
            T("nightowl", "Night Owl", "Experience comes faster during overnight work.", "xp", 0.08f, "work.lab", 0.05f),
            T("handy", "Good With Their Hands", "+15% repairs and crafting.", "repair", 0.15f, "work.workshop", 0.12f),
            T("softie", "Soft Touch", "Specimens adore them. +20% handling.", "handler", 0.20f, "moraleSelf", 2f),
            T("hardnut", "Hard As Nails", "+15% health, heals faster.", "hp", 0.15f, "healing", 0.25f),
            T("whistler", "Tuneless Whistler", "Works 5% faster. Everyone nearby wishes they wouldn't.", "work", 0.05f, "aura", -1f),
            T("mechanic", "Speaks Fluent Machine", "+15% with robots and reactors.", "work.robotics", 0.15f, "work.reactor", 0.10f, "work.ai", 0.10f),
        };

        public static readonly List<FearDef> Fears = new List<FearDef>
        {
            new FearDef { id = "legs", name = "Things with too many legs", trigger = "gene:spider" },
            new FearDef { id = "dark", name = "The dark", trigger = "haz:dark" },
            new FearDef { id = "forms", name = "Official paperwork", trigger = "el:ADMIN" },
            new FearDef { id = "geese", name = "Geese", trigger = "sp:goose" },
            new FearDef { id = "moist", name = "Anything moist", trigger = "el:MOIST" },
            new FearDef { id = "robots", name = "Robots", trigger = "kind:robot" },
            new FearDef { id = "sky", name = "The open sky", trigger = "haz:open" },
            new FearDef { id = "glow", name = "Things that glow", trigger = "el:RAD" },
            new FearDef { id = "voidf", name = "The concept of infinity", trigger = "el:VOID" },
            new FearDef { id = "smalltalk", name = "Small talk", trigger = "el:MIND" },
            new FearDef { id = "sparks", name = "Static shocks", trigger = "el:SPARK" },
            new FearDef { id = "none", name = "Nothing (worryingly)", trigger = "" },
        };

        public static readonly List<AmbitionDef> Ambitions = new List<AmbitionDef>
        {
            new AmbitionDef { id = "level", text = "Reach level 10", check = "level", target = 10 },
            new AmbitionDef { id = "explorer", text = "Go on 5 expeditions", check = "expeditions", target = 5 },
            new AmbitionDef { id = "veteran", text = "Fight in 8 battles", check = "battles", target = 8 },
            new AmbitionDef { id = "promotion", text = "Get a proper job title", check = "class", target = 1 },
            new AmbitionDef { id = "love", text = "Find love (terms and conditions apply)", check = "partner", target = 1 },
            new AmbitionDef { id = "friends", text = "Make three friends", check = "friends", target = 3 },
            new AmbitionDef { id = "hero", text = "Defeat 15 enemies", check = "kills", target = 15 },
            new AmbitionDef { id = "fixer", text = "Complete 6 repairs", check = "repairs", target = 6 },
            new AmbitionDef { id = "surface", text = "See the sky again", check = "expeditions", target = 1 },
            new AmbitionDef { id = "tooled", text = "Own a rare weapon", check = "rareweapon", target = 1 },
            new AmbitionDef { id = "master", text = "Learn four skills", check = "skills", target = 4 },
        };

        static SkillDef S(string id, string name, int tier, string ability, string desc, params object[] mods)
        {
            return new SkillDef { id = id, name = name, tier = tier, ability = ability, desc = desc, mods = RoomData.M(mods) };
        }

        public static readonly List<ClassDef> Classes = new List<ClassDef>
        {
            new ClassDef { id = "scientist", name = "Scientist", a1 = Attr.Int, a2 = Attr.Tec, element = "MIND", basic = "shoot", ability = "hypothesis", roomTags = new[] { "lab", "science" },
                desc = "Thinks first. Usually. Drives research and exposes enemy weaknesses.", mods = RoomData.M("research", 0.15f),
                skills = { S("sci_a1", "Peer Review", 1, "", "+12% research.", "research", 0.12f), S("sci_a2", "Breakthrough Artist", 2, "", "Research projects finish 10% faster facility-wide while working in a lab.", "g.research.speed", 0.10f), S("sci_a3", "Nobel Adjacent", 3, "", "+25% research; breakthroughs more likely.", "research", 0.25f, "breakthrough", 0.08f),
                           S("sci_b1", "Field Notes", 1, "", "Marks last a turn longer and expeditions gather research data.", "exp.data", 0.2f), S("sci_b2", "Applied Science", 2, "grenade", "Unlocks Experimental Grenade.", "atk", 0.06f), S("sci_b3", "Controlled Experiment", 3, "", "Marked enemies take even more damage from the whole squad.", "markbonus", 0.15f) } },
            new ClassDef { id = "soldier", name = "Soldier", a1 = Attr.Com, a2 = Attr.Res, basic = "shoot", ability = "burst", roomTags = new[] { "military", "security" },
                desc = "Reliable damage and a steady nerve.", mods = RoomData.M("atk", 0.10f, "hp", 0.08f),
                skills = { S("sol_a1", "Drilled", 1, "", "+10% attack.", "atk", 0.10f), S("sol_a2", "Fire Discipline", 2, "suppress", "Unlocks Suppressing Fire.", "crit", 0.03f), S("sol_a3", "Veteran", 3, "", "+18% attack, +6% critical chance.", "atk", 0.18f, "crit", 0.06f),
                           S("sol_b1", "Body Armour Drills", 1, "", "+12% defence.", "def", 0.12f), S("sol_b2", "Squad Leader", 2, "warcry", "Unlocks War Cry.", "aura", 1f), S("sol_b3", "Last One Standing", 3, "", "+20% health; cannot be reduced below 1 HP once per battle.", "hp", 0.20f, "laststand", 1f) } },
            new ClassDef { id = "engineer", name = "Engineer", a1 = Attr.Tec, a2 = Attr.Str, element = "STEEL", reach = "melee", basic = "strike", ability = "wrench", roomTags = new[] { "reactor", "utility", "workshop" },
                desc = "Keeps the lights on and the walls up. Hits machines very hard.", mods = RoomData.M("work.reactor", 0.15f, "work.utility", 0.15f, "repair", 0.2f),
                skills = { S("eng_a1", "Preventive Maintenance", 1, "", "+15% repairs; rooms they staff break down less.", "repair", 0.15f, "incident", -0.2f), S("eng_a2", "Structural Genius", 2, "", "Construction and upgrades 8% faster facility-wide.", "g.build.speed", 0.08f), S("eng_a3", "Chief Engineer", 3, "", "+25% in power and utility rooms.", "work.reactor", 0.25f, "work.utility", 0.25f),
                           S("eng_b1", "Combat Engineer", 1, "barricade", "Unlocks Improvised Barricade.", "def", 0.06f), S("eng_b2", "Demolitions", 2, "", "+30% damage to machines and structures.", "antirobot", 0.30f), S("eng_b3", "Fortifier", 3, "", "Defence structures are 15% stronger while they are in the defence squad.", "g.defence.struct", 0.15f) } },
            new ClassDef { id = "medic", name = "Medic", a1 = Attr.Int, a2 = Attr.Dex, basic = "shoot", ability = "patchup", roomTags = new[] { "medical" },
                desc = "The reason anyone is still alive.", mods = RoomData.M("heal", 0.25f, "work.medical", 0.2f),
                skills = { S("med_a1", "Steady Hands", 1, "", "+20% healing.", "heal", 0.20f), S("med_a2", "Combat Medic", 2, "triage", "Unlocks Triage.", "heal", 0.10f), S("med_a3", "Surgeon General", 3, "", "+40% healing; revives one fallen ally per battle.", "heal", 0.40f, "reviveally", 1f),
                           S("med_b1", "Bedside Manner", 1, "", "Injuries facility-wide heal 10% faster.", "g.heal.speed", 0.10f), S("med_b2", "Stimulant Program", 2, "adrenaline", "Unlocks Adrenaline Shot.", "spd", 0.06f), S("med_b3", "Pharmacist", 3, "", "+30% medicine production.", "work.medical", 0.30f) } },
            new ClassDef { id = "scout", name = "Scout", a1 = Attr.Sur, a2 = Attr.Dex, basic = "shoot", ability = "flare", roomTags = new[] { "exphq" },
                desc = "Finds the way there, and more importantly the way back.", mods = RoomData.M("detect", 4f, "spd", 0.10f, "safety", 0.08f),
                skills = { S("sco_a1", "Pathfinder", 1, "", "Expeditions return 6% sooner.", "exp.speed", 0.06f), S("sco_a2", "Keen Eye", 2, "", "+4 detection; more specimens and caches found.", "detect", 4f, "loot", 0.06f), S("sco_a3", "Cartographer", 3, "", "Expeditions are safer and return 10% sooner.", "exp.speed", 0.10f, "safety", 0.15f),
                           S("sco_b1", "Skirmisher", 1, "quickshot", "Unlocks Quick Shot.", "spd", 0.06f), S("sco_b2", "Slippery", 2, "", "+10% dodge.", "evade", 0.10f), S("sco_b3", "First Strike", 3, "", "Always acts first in round one; +10% attack.", "firststrike", 1f, "atk", 0.10f) } },
            new ClassDef { id = "sniper", name = "Sniper", a1 = Attr.Dex, a2 = Attr.Com, basic = "shoot", ability = "headshot", roomTags = new[] { "security", "defence" },
                desc = "One shot. Then a long wait. Then another shot.", mods = RoomData.M("crit", 0.10f, "atk", 0.08f, "hp", -0.05f),
                skills = { S("sni_a1", "Breath Control", 1, "", "+8% critical chance.", "crit", 0.08f), S("sni_a2", "Patient", 2, "overwatch", "Unlocks Overwatch.", "atk", 0.05f), S("sni_a3", "Never Misses", 3, "", "Critical hits deal far more damage.", "critdmg", 0.5f, "crit", 0.06f),
                           S("sni_b1", "Armour Piercing", 1, "", "Attacks ignore 20% of armour.", "pen", 0.20f), S("sni_b2", "Priority Targets", 2, "", "+25% damage to the back row.", "backrow", 0.25f), S("sni_b3", "Giant Slayer", 3, "", "+30% damage to bosses and colossal enemies.", "bossdmg", 0.30f) } },
            new ClassDef { id = "heavy", name = "Heavy Weapons Specialist", a1 = Attr.Str, a2 = Attr.Res, basic = "shoot", ability = "minigun", roomTags = new[] { "armoury", "weapons" },
                desc = "Carries the big one. Solves problems in bulk.", mods = RoomData.M("hp", 0.15f, "atk", 0.06f, "spd", -0.08f),
                skills = { S("hvy_a1", "Belt Fed", 1, "", "+12% area damage.", "area", 0.12f), S("hvy_a2", "Ordnance", 2, "rocket", "Unlocks Rocket.", "atk", 0.05f), S("hvy_a3", "Walking Arsenal", 3, "", "+20% attack; area attacks may stun.", "atk", 0.20f, "areastun", 0.15f),
                           S("hvy_b1", "Load Bearing", 1, "", "+15% health.", "hp", 0.15f), S("hvy_b2", "Human Shield", 2, "taunt", "Unlocks Taunt.", "def", 0.10f), S("hvy_b3", "Juggernaut", 3, "", "+25% defence and immune to pins.", "def", 0.25f, "stunres", 0.7f) } },
            new ClassDef { id = "technician", name = "Technician", a1 = Attr.Tec, a2 = Attr.Dex, element = "SPARK", basic = "zapbasic", ability = "fieldrepair", roomTags = new[] { "workshop", "weapons", "server" },
                desc = "Builds it, mends it, improves it, voids the warranty.", mods = RoomData.M("craft", 0.2f, "work.workshop", 0.15f),
                skills = { S("tec_a1", "Tinkerer", 1, "", "+15% crafting speed.", "craft", 0.15f), S("tec_a2", "Quality Control", 2, "", "Crafted items are more likely to be rare.", "craftrare", 0.12f), S("tec_a3", "Master Artificer", 3, "", "Crafting costs 15% less facility-wide.", "g.craft.cost", -0.15f),
                           S("tec_b1", "Jump Leads", 1, "overclock", "Unlocks Overclock.", "spd", 0.05f), S("tec_b2", "Field Workshop", 2, "", "Machine heals are 30% stronger.", "machineheal", 0.30f), S("tec_b3", "Turret Whisperer", 3, "", "Turrets act twice a round while in the defence squad.", "g.turretdouble", 1f) } },
            new ClassDef { id = "hacker", name = "Hacker", a1 = Attr.Int, a2 = Attr.Dex, element = "SPARK", basic = "zapbasic", ability = "hack", roomTags = new[] { "hacking", "ai", "server" },
                desc = "Turns the enemy's machines into our machines, briefly.", mods = RoomData.M("antirobot", 0.20f, "work.ai", 0.15f),
                skills = { S("hak_a1", "Script Kiddie", 1, "", "+20% damage to machines.", "antirobot", 0.20f), S("hak_a2", "Malware Author", 2, "virus", "Unlocks Virus.", "atk", 0.05f), S("hak_a3", "Root Access", 3, "", "Hack turns machines far more often.", "hackturn", 0.35f),
                           S("hak_b1", "Firewall Admin", 1, "", "AI sabotage is 20% less effective against the facility.", "g.ai.sabotage", -0.20f), S("hak_b2", "Data Miner", 2, "", "Expeditions to AI sites return circuitry.", "exp.circuits", 0.25f), S("hak_b3", "Ghost In The Machine", 3, "emp", "Unlocks EMP.", "aires", 0.4f) } },
            new ClassDef { id = "geneticist", name = "Geneticist", a1 = Attr.Int, a2 = Attr.Sur, element = "MIND", basic = "shoot", ability = "mutagendart", roomTags = new[] { "genetics", "mutation", "breeding" },
                desc = "Reads genomes like a menu and orders everything.", mods = RoomData.M("work.genetics", 0.2f),
                skills = { S("gen_a1", "Careful Hands", 1, "", "Mutations they supervise have 20% fewer side effects.", "g.mutate.side", -0.02f), S("gen_a2", "Selective Breeder", 2, "", "Breeding is 15% faster and rare traits pass on more.", "g.breed.rare", 0.04f, "g.breed.speed", 0.15f), S("gen_a3", "Playing God (Competently)", 3, "", "Rare mutation outcomes are far more likely.", "g.mutate.rare", 0.05f),
                           S("gen_b1", "Sample Collector", 1, "", "+25% Alien DNA from expeditions.", "exp.dna", 0.25f), S("gen_b2", "Combat Splicer", 2, "splice", "Unlocks Field Splice.", "handler", 0.1f), S("gen_b3", "Symbiosis", 3, "", "Alien allies in the same squad gain +12% to everything.", "alienbuff", 0.12f) } },
            new ClassDef { id = "roboticist", name = "Robotics Specialist", a1 = Attr.Tec, a2 = Attr.Int, element = "STEEL", basic = "shoot", ability = "reboot", roomTags = new[] { "robotics", "hangar" },
                desc = "Prefers machines to people. The machines are undecided.", mods = RoomData.M("work.robotics", 0.2f),
                skills = { S("rob_a1", "Assembly Line", 1, "", "Robots are built 15% faster.", "g.robot.speed", 0.15f), S("rob_a2", "Firmware Updates", 2, "", "Robots gain 20% more experience and glitch less.", "g.xp.robot", 0.20f, "g.robot.glitch", -0.25f), S("rob_a3", "Chief Roboticist", 3, "", "Robots in the facility are 10% stronger.", "g.robot.power", 0.10f),
                           S("rob_b1", "Pocket Drone", 1, "launchdrone", "Unlocks Launch Drone.", "atk", 0.04f), S("rob_b2", "Remote Operator", 2, "", "Robot allies in the same squad gain +15% to everything.", "robotbuff", 0.15f), S("rob_b3", "Swarm Logic", 3, "", "Summoned drones last longer and hit harder.", "summon", 0.4f) } },
            new ClassDef { id = "handler", name = "Alien Handler", a1 = Attr.Sur, a2 = Attr.Soc, basic = "shoot", ability = "sic", roomTags = new[] { "contain", "breeding" },
                desc = "Speaks fluent growl. Smells permanently of biomass.", mods = RoomData.M("handler", 0.3f, "work.contain", 0.2f),
                skills = { S("han_a1", "Firm But Fair", 1, "", "+10 containment security in their room.", "security", 10f), S("han_a2", "Enrichment Officer", 2, "", "Contained specimens gain XP and stay calmer.", "g.contain.calm", 0.10f, "g.xp.alien", 0.05f), S("han_a3", "Alien Whisperer", 3, "", "Breaches in their wing become rare.", "security", 20f, "handler", 0.3f),
                           S("han_b1", "Catcher", 1, "net", "Unlocks Containment Net. Captures are easier.", "capture", 0.15f), S("han_b2", "Pack Leader", 2, "", "Alien allies in the same squad gain +10% attack and speed.", "alienbuff", 0.10f), S("han_b3", "Beastmaster", 3, "", "Sic 'Em costs no turn and captures are much easier.", "capture", 0.25f, "freeaction", 1f) } },
            new ClassDef { id = "survivalist", name = "Survivalist", a1 = Attr.Sur, a2 = Attr.Res, reach = "melee", basic = "strike", ability = "trap", roomTags = new[] { "food", "hydro", "bio" },
                desc = "Was preparing for this for years. Is a bit smug about it.", mods = RoomData.M("safety", 0.15f, "work.food", 0.15f, "toxres", 0.3f, "radres", 0.2f),
                skills = { S("sur_a1", "Forager", 1, "", "+12% food and water from expeditions.", "exp.food", 0.12f, "loot", 0.04f), S("sur_a2", "Lives Off The Land", 2, "forage", "Unlocks Forage. Squad needs fewer supplies.", "supplies", -0.25f), S("sur_a3", "Apex Survivor", 3, "", "Squad ignores one hazard per expedition.", "hazardproof", 1f, "safety", 0.15f),
                           S("sur_b1", "Thick Skinned", 1, "", "+15% health; resists poison and radiation.", "hp", 0.15f, "toxres", 0.3f, "radres", 0.3f), S("sur_b2", "Trapper", 2, "", "Traps always pin and deal more damage.", "trapbonus", 0.4f), S("sur_b3", "Unkillable", 3, "", "Regenerates a little every turn.", "regen", 0.06f) } },
            new ClassDef { id = "cyberop", name = "Cybernetic Operative", a1 = Attr.Str, a2 = Attr.Tec, element = "STEEL", reach = "melee", basic = "strike", ability = "piston", roomTags = new[] { "cyber", "security" },
                desc = "60% person, 40% aftermarket. Requires the Cybernetics Department.", mods = RoomData.M("atk", 0.10f, "def", 0.10f, "aires", -0.1f),
                skills = { S("cyb_a1", "Subdermal Plating", 1, "", "+15% defence.", "def", 0.15f), S("cyb_a2", "Reflex Booster", 2, "", "+15% speed, +5% dodge.", "spd", 0.15f, "evade", 0.05f), S("cyb_a3", "Chrome Legend", 3, "overdrive", "Unlocks Overdrive.", "atk", 0.15f),
                           S("cyb_b1", "Optical Camouflage", 1, "cloak", "Unlocks Cloak.", "stealth", 3f), S("cyb_b2", "Hardened Firmware", 2, "", "No longer vulnerable to hacking and disruption.", "aires", 0.5f, "stunres", 0.3f), S("cyb_b3", "Ghost Protocol", 3, "backstab", "Unlocks Backstab.", "crit", 0.08f) } },
        };

        static Dictionary<string, TraitDef> traitById;
        static Dictionary<string, ClassDef> classById;
        static Dictionary<string, SkillDef> skillById;
        static Dictionary<string, FearDef> fearById;
        static Dictionary<string, AmbitionDef> ambById;

        public static TraitDef Trait(string id)
        {
            if (traitById == null) { var d = new Dictionary<string, TraitDef>(); foreach (var t in Traits) d[t.id] = t; traitById = d; }
            TraitDef def;
            return id != null && traitById.TryGetValue(id, out def) ? def : null;
        }

        public static ClassDef Class(string id)
        {
            if (classById == null) { var d = new Dictionary<string, ClassDef>(); foreach (var t in Classes) d[t.id] = t; classById = d; }
            ClassDef def;
            return !string.IsNullOrEmpty(id) && classById.TryGetValue(id, out def) ? def : null;
        }

        public static SkillDef Skill(string id)
        {
            if (skillById == null)
            {
                var d = new Dictionary<string, SkillDef>();
                foreach (var c in Classes) foreach (var s in c.skills) d[s.id] = s;
                skillById = d;
            }
            SkillDef def;
            return id != null && skillById.TryGetValue(id, out def) ? def : null;
        }

        public static FearDef Fear(string id)
        {
            if (fearById == null) { var d = new Dictionary<string, FearDef>(); foreach (var t in Fears) d[t.id] = t; fearById = d; }
            FearDef def;
            return id != null && fearById.TryGetValue(id, out def) ? def : null;
        }

        public static AmbitionDef Ambition(string id)
        {
            if (ambById == null) { var d = new Dictionary<string, AmbitionDef>(); foreach (var t in Ambitions) d[t.id] = t; ambById = d; }
            AmbitionDef def;
            return id != null && ambById.TryGetValue(id, out def) ? def : null;
        }
    }
}
