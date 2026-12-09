using System.Collections.Generic;

namespace Area69
{
    public sealed class SpeciesDef
    {
        public string id, name, tagline, desc;
        public string element;          // RAD MOIST SPARK MIND FLESH STEEL VOID ADMIN
        public int rarity;              // 0 common, 1 uncommon, 2 rare, 3 epic, 4 legendary
        public int hp, atk, def, spd, wits;   // base stats at level 1
        public string ability;          // innate signature ability
        public string ability2 = "";    // learned at level 8
        public string sig;              // signature visual feature set (see CreatureArt)
        public int hue, hue2;           // default palette
        public float size = 1f;
        public int contain = 10;        // base containment difficulty
        public string group;            // biology group for breeding compatibility
        public string role;             // natural role
        public string weakness = "";    // flavour for classified reports
        public string threat = "";      // flavour threat level
        public string quirk = "";       // containment behaviour line
        public string[] genes;          // default expressed gene per slot, in GeneData.Slots order
        public string[] personas;       // likely personalities
        public Dictionary<string, float> mods = new Dictionary<string, float>();
    }

    public sealed class PersonaDef
    {
        public string id, name, desc, behaviour;   // behaviour: containment antics template ({a} = name)
        public Dictionary<string, float> mods = new Dictionary<string, float>();
    }

    public sealed class SkillDef
    {
        public string id, name, desc;
        public int tier = 1;            // 1..3, needs (tier-1) skills from the same tree first
        public string ability = "";
        public Dictionary<string, float> mods = new Dictionary<string, float>();
    }

    public sealed class RoleDef
    {
        public string id, name, desc;
        public Dictionary<string, float> mods = new Dictionary<string, float>();
        public List<SkillDef> skills = new List<SkillDef>();
    }

    public static class SpeciesData
    {
        static string[] Gn(string body, string skin, string eyes, string mouth, string arms, string legs, string back, string head, string brain, string core)
        {
            return new[] { body, skin, eyes, mouth, arms, legs, back, head, brain, core };
        }

        public static readonly List<SpeciesDef> All = new List<SpeciesDef>
        {
            new SpeciesDef { id = "goblin", name = "The Wi-Fi Goblin", element = "SPARK", rarity = 0, hp = 70, atk = 13, def = 6, spd = 14, wits = 9, ability = "throttle", ability2 = "buffering",
                sig = "wifi", hue = 135, hue2 = 190, size = 0.85f, contain = 9, group = "gremlin", role = "saboteur",
                tagline = "Lives in the walls. Eats the signal.", weakness = "Aeroplane mode", threat = "Mildly Infuriating",
                quirk = "{a} has changed the containment door's password to its own name, misspelt.",
                desc = "A small green nuisance that feeds on wireless signal. Wherever it goes, everything buffers.",
                genes = Gn("blob", "smooth", "two", "grin", "long", "stubs", "antenna", "bald", "simple", "battery"), personas = new[] { "gremlin", "escape", "vandal" } },
            new SpeciesDef { id = "barry", name = "Nuclear Barry", element = "RAD", rarity = 1, hp = 110, atk = 15, def = 9, spd = 7, wits = 4, ability = "sneeze", ability2 = "tantrum",
                sig = "barry", hue = 75, hue2 = 50, size = 1.15f, contain = 16, group = "glow", role = "generator",
                tagline = "Generates electricity when angry. Is always angry.", weakness = "Unnecessary meetings", threat = "Administrative",
                quirk = "{a} is powering the corridor lights by being furious about the corridor lights.",
                desc = "A stout, glowing gentleman of uncertain origin and absolutely certain temper.",
                genes = Gn("pear", "radioactive", "two", "grin", "stubby", "stubs", "bare", "bald", "simple", "reactor"), personas = new[] { "grump", "formal", "glutton" }, mods = RoomData.M("power", 3f) },
            new SpeciesDef { id = "gary", name = "Moist Gary", element = "MOIST", rarity = 0, hp = 95, atk = 9, def = 9, spd = 8, wits = 8, ability = "clammyhug", ability2 = "damppatch",
                sig = "gary", hue = 195, hue2 = 170, size = 1f, contain = 8, group = "damp", role = "healer",
                tagline = "Nobody knows why. He just is.", weakness = "Silica gel sachets", threat = "Unpleasant",
                quirk = "{a} has left a damp patch on the ceiling. He has never been on the ceiling.",
                desc = "Permanently damp and permanently apologetic. His hugs heal wounds and ruin shirts.",
                genes = Gn("blob", "slimy", "two", "grin", "stubby", "slugfoot", "bare", "bald", "simple", "gland"), personas = new[] { "loyal", "romantic", "zen" } },
            new SpeciesDef { id = "chicken", name = "Chicken Prime", element = "STEEL", rarity = 2, hp = 105, atk = 18, def = 14, spd = 12, wits = 10, ability = "eggstrike", ability2 = "rollout",
                sig = "chicken", hue = 28, hue2 = 0, size = 1.05f, contain = 18, group = "avian", role = "attacker",
                tagline = "Leader of the Poultrons.", weakness = "Sage and onion", threat = "Elevated",
                quirk = "{a} has transformed into a small truck and is refusing to transform back.",
                desc = "Half chicken, half war machine, entirely convinced it has a destiny.",
                genes = Gn("pear", "metallic", "two", "beak", "cyberarms", "hoppers", "tail", "crest", "simple", "plain"), personas = new[] { "showoff", "formal", "loyal" } },
            new SpeciesDef { id = "accountant", name = "The Accountant", element = "ADMIN", rarity = 1, hp = 85, atk = 11, def = 10, spd = 9, wits = 17, ability = "audit", ability2 = "writeoff",
                sig = "accountant", hue = 215, hue2 = 40, size = 1f, contain = 6, group = "suit", role = "researcher",
                tagline = "It has come about your receipts.", weakness = "A shoebox of loose paperwork", threat = "Fiscal",
                quirk = "{a} has submitted a formal complaint about its containment, with appendices.",
                desc = "A grey creature in a business suit it appears to have grown. It balances books and unbalances minds.",
                genes = Gn("lanky", "smooth", "two", "tiny", "long", "stubs", "bare", "bald", "clever", "bureau"), personas = new[] { "formal", "paranoid", "philosopher" }, mods = RoomData.M("research", 2f) },
            new SpeciesDef { id = "brainslug", name = "Brain Slug", element = "MIND", rarity = 1, hp = 60, atk = 14, def = 5, spd = 10, wits = 18, ability = "borrowbrain", ability2 = "mindblast",
                sig = "brainslug", hue = 320, hue2 = 280, size = 0.75f, contain = 15, group = "damp", role = "researcher",
                tagline = "Would like to pop on your head for a moment.", weakness = "Hats", threat = "Persuasive",
                quirk = "{a} was found sitting on a handler's head. The handler's work has improved.",
                desc = "A small pink blob that thinks very hard. It is happiest when wearing somebody.",
                genes = Gn("slug", "slimy", "stalks", "sucker", "noarms", "slugfoot", "bare", "bald", "clever", "plain"), personas = new[] { "philosopher", "impostor", "zen" } },
            new SpeciesDef { id = "idiot", name = "The Multiplying Idiot", element = "FLESH", rarity = 0, hp = 80, atk = 10, def = 7, spd = 10, wits = 2, ability = "multiply", ability2 = "pileon",
                sig = "idiot", hue = 45, hue2 = 20, size = 0.95f, contain = 12, group = "gremlin", role = "tank",
                tagline = "There were three of them a minute ago.", weakness = "Counting", threat = "Cumulative",
                quirk = "{a} has filled its room with copies of itself. They are all stuck in the door.",
                desc = "Divides when startled, bored, happy, or for no reason. None of the copies are any brighter.",
                genes = Gn("blob", "smooth", "googly", "grin", "stubby", "stubs", "bare", "bald", "hive", "plain"), personas = new[] { "gremlin", "glutton", "lazy" } },
            new SpeciesDef { id = "screamer", name = "The Screamer", element = "MIND", rarity = 1, hp = 75, atk = 16, def = 6, spd = 13, wits = 7, ability = "shriek", ability2 = "chorus",
                sig = "screamer", hue = 5, hue2 = 340, size = 0.9f, contain = 14, group = "gremlin", role = "attacker",
                tagline = "AAAAAAAAAAAAAAAAAAAAAAAAAA.", weakness = "Being asked if it's alright", threat = "Audible",
                quirk = "{a} has been screaming since Tuesday. Staff have started harmonising.",
                desc = "It is not in pain. It is not afraid. It simply has a great deal to scream about.",
                genes = Gn("lanky", "smooth", "cyclops", "megaphone", "stubby", "hoppers", "bare", "mohawk", "feral", "plain"), personas = new[] { "diva", "paranoid", "gremlin" } },
            new SpeciesDef { id = "kevin", name = "Galactic Kevin", element = "VOID", rarity = 2, hp = 100, atk = 14, def = 11, spd = 9, wits = 13, ability = "anecdote", ability2 = "voidgulp",
                sig = "kevin", hue = 265, hue2 = 200, size = 1.1f, contain = 14, group = "cosmic", role = "support",
                tagline = "Has travelled the universe. Will tell you about it.", weakness = "'Anyway…'", threat = "Tedious",
                quirk = "{a} has cornered a guard with photographs of a nebula. It has been four hours.",
                desc = "An interstellar being of immense age whose stories have no ending and, increasingly, no middle.",
                genes = Gn("pear", "smooth", "many", "grin", "long", "tentaclewalk", "bare", "antlers", "twinbrain", "voidsac"), personas = new[] { "philosopher", "showoff", "lazy" } },
            new SpeciesDef { id = "aidiot", name = "The Artificial Idiot", element = "STEEL", rarity = 1, hp = 90, atk = 12, def = 13, spd = 8, wits = 1, ability = "wronganswer", ability2 = "analyse",
                sig = "monitor", hue = 185, hue2 = 120, size = 1f, contain = 7, group = "machine", role = "saboteur",
                tagline = "Confidently incorrect at 4 billion calculations a second.", weakness = "Follow-up questions", threat = "Unhelpful",
                quirk = "{a} told a handler the exit was 'just through the reactor'. The handler is fine now.",
                desc = "A hostile AI that failed quality control. It defected because nobody on its side would listen either.",
                genes = Gn("cube", "metallic", "cyclops", "grin", "stubby", "wheels", "antenna", "bald", "processor", "battery"), personas = new[] { "showoff", "gremlin", "loyal" } },
            new SpeciesDef { id = "rdave", name = "Radioactive Dave", element = "RAD", rarity = 0, hp = 90, atk = 14, def = 8, spd = 9, wits = 6, ability = "glowpunch", ability2 = "sneeze",
                sig = "rdave", hue = 95, hue2 = 60, size = 1f, contain = 11, group = "glow", role = "attacker",
                tagline = "No relation.", weakness = "Being confused with the other Dave", threat = "Luminous",
                quirk = "{a} keeps answering when anybody asks DAVE a question. DAVE is furious.",
                desc = "A cheerful green lad who glows in the dark. D.A.V.E. would like it noted that they have never met.",
                genes = Gn("blob", "radioactive", "two", "grin", "stubby", "stubs", "bare", "horns", "simple", "plain"), personas = new[] { "loyal", "lazy", "glutton" } },
            new SpeciesDef { id = "goose", name = "The Goose", element = "FLESH", rarity = 2, hp = 95, atk = 20, def = 9, spd = 15, wits = 5, ability = "honk", ability2 = "peck",
                sig = "goose", hue = 40, hue2 = 25, size = 1f, contain = 22, group = "avian", role = "attacker",
                tagline = "It is not an alien. We checked. It is worse.", weakness = "None recorded", threat = "Do Not Approach",
                quirk = "{a} has stolen a handler's keys, glasses and sense of safety.",
                desc = "Found at an alien crash site, standing on the wreckage. The aliens had surrendered to it.",
                genes = Gn("pear", "furry", "two", "beak", "noarms", "hoppers", "wings", "bald", "feral", "plain"), personas = new[] { "vandal", "escape", "grump" } },
            new SpeciesDef { id = "grandma", name = "Grandma Zero", element = "MIND", rarity = 3, hp = 120, atk = 13, def = 13, spd = 6, wits = 19, ability = "haveyoueaten", ability2 = "slipper",
                sig = "grandma", hue = 300, hue2 = 330, size = 0.95f, contain = 20, group = "suit", role = "healer",
                tagline = "Patient zero of something. She won't say what.", weakness = "Compliments about her cardigan", threat = "Maternal",
                quirk = "{a} has knitted a cosy for the containment door. It is now much harder to open.",
                desc = "The oldest life-form on record. Heals with soup, disciplines with a slipper, remembers everything.",
                genes = Gn("pear", "smooth", "two", "tiny", "stubby", "stubs", "bare", "bald", "psychic", "gland"), personas = new[] { "loyal", "formal", "zen" }, mods = RoomData.M("cute", 3f, "heal", 3f) },
            new SpeciesDef { id = "nutter", name = "The Terminutter", element = "STEEL", rarity = 3, hp = 115, atk = 22, def = 16, spd = 14, wits = 8, ability = "nutbarrage", ability2 = "illbeback",
                sig = "nutter", hue = 22, hue2 = 0, size = 0.9f, contain = 24, group = "machine", role = "attacker",
                tagline = "It absolutely will not stop. It wants the acorns.", weakness = "Bird feeders", threat = "Relentless",
                quirk = "{a} was dismantled for cleaning. It reassembled itself, slightly differently, and angrier.",
                desc = "A cybernetic squirrel sent back from a future nobody ordered. One red eye. No off switch.",
                genes = Gn("pear", "metallic", "cyclops", "fangs", "cyberarms", "cyberlegs", "tail", "bald", "processor", "plain"), personas = new[] { "grump", "escape", "loyal" } },
            new SpeciesDef { id = "custard", name = "Sentient Custard", element = "MOIST", rarity = 0, hp = 120, atk = 8, def = 12, spd = 5, wits = 6, ability = "skin", ability2 = "engulf",
                sig = "custard", hue = 52, hue2 = 45, size = 1.05f, contain = 10, group = "damp", role = "tank",
                tagline = "Left out since 1987.", weakness = "Spoons", threat = "Dessert",
                quirk = "{a} has formed a skin and is refusing all visitors.",
                desc = "A canteen pudding that achieved consciousness out of sheer neglect. Absorbs blows and biscuits.",
                genes = Gn("blob", "slimy", "googly", "grin", "noarms", "slugfoot", "bare", "bald", "smoothbrain", "regen"), personas = new[] { "lazy", "zen", "glutton" } },
            new SpeciesDef { id = "pigeon", name = "Pigeon of Doom", element = "VOID", rarity = 1, hp = 65, atk = 15, def = 6, spd = 17, wits = 9, ability = "precisionstrike", ability2 = "divebomb",
                sig = "pigeon", hue = 230, hue2 = 290, size = 0.8f, contain = 15, group = "avian", role = "scout",
                tagline = "Knows where you parked.", weakness = "Chips", threat = "Overhead",
                quirk = "{a} has delivered a message to the director. The message is on the director's coat.",
                desc = "One eye in this world, one eye in another. Superb scout, deplorable houseguest.",
                genes = Gn("orb", "furry", "compound", "beak", "noarms", "hoppers", "wings", "bald", "simple", "plain"), personas = new[] { "vandal", "escape", "paranoid" } },
            new SpeciesDef { id = "binfox", name = "Bin Fox Omega", element = "FLESH", rarity = 1, hp = 80, atk = 14, def = 8, spd = 16, wits = 12, ability = "rummage", ability2 = "ambush",
                sig = "binfox", hue = 18, hue2 = 35, size = 0.9f, contain = 17, group = "beast", role = "gatherer",
                tagline = "The final evolution of the urban fox.", weakness = "Wheelie bins with locks", threat = "Opportunistic",
                quirk = "{a} has been through the facility bins and reorganised them by 'best'.",
                desc = "Three tails, six eyes and an encyclopaedic knowledge of collection days. Finds loot nobody else can.",
                genes = Gn("lanky", "furry", "many", "fangs", "stubby", "hoppers", "tail", "bald", "clever", "plain"), personas = new[] { "gremlin", "escape", "glutton" }, mods = RoomData.M("gather", 4f) },
            new SpeciesDef { id = "hamster", name = "The Void Hamster", element = "VOID", rarity = 2, hp = 70, atk = 12, def = 8, spd = 18, wits = 7, ability = "cheekdimension", ability2 = "wheelspin",
                sig = "hamster", hue = 280, hue2 = 30, size = 0.7f, contain = 19, group = "beast", role = "generator",
                tagline = "Its wheel has been spinning since before the universe.", weakness = "Sunflower seeds", threat = "Exceptionally Angry",
                quirk = "{a} has stored the containment door in its cheeks. We'd like it back.",
                desc = "Its cheek pouches open onto a pocket dimension. Running in its wheel powers half a floor.",
                genes = Gn("orb", "furry", "two", "tiny", "stubby", "stubs", "bare", "bald", "feral", "voidsac"), personas = new[] { "grump", "glutton", "escape" }, mods = RoomData.M("power", 6f) },
            new SpeciesDef { id = "leech", name = "Tea Leech", element = "MOIST", rarity = 1, hp = 85, atk = 9, def = 9, spd = 9, wits = 12, ability = "nicecuppa", ability2 = "drain",
                sig = "leech", hue = 25, hue2 = 150, size = 0.85f, contain = 7, group = "damp", role = "healer",
                tagline = "Two sugars, and your sorrows.", weakness = "Coffee", threat = "Soothing",
                quirk = "{a} has drained the staff kettle again and is vibrating slightly.",
                desc = "Feeds exclusively on tea and worry. A session with it leaves you calmer and lightly exfoliated.",
                genes = Gn("slug", "smooth", "stalks", "sucker", "noarms", "slugfoot", "bare", "bald", "simple", "gland"), personas = new[] { "zen", "loyal", "romantic" } },
            new SpeciesDef { id = "warden", name = "The Parking Warden From Beyond", element = "ADMIN", rarity = 2, hp = 125, atk = 15, def = 17, spd = 6, wits = 11, ability = "penaltynotice", ability2 = "clamp",
                sig = "warden", hue = 150, hue2 = 55, size = 1.15f, contain = 13, group = "suit", role = "tank",
                tagline = "You were only gone two minutes. It knows.", weakness = "A valid ticket", threat = "Enforceable",
                quirk = "{a} has issued its own containment cell a ticket for obstruction.",
                desc = "An entity from a dimension of pure regulation. Immovable, incorruptible, mostly yellow.",
                genes = Gn("cube", "armoured", "two", "zipper", "long", "stubs", "bare", "crest", "simple", "bureau"), personas = new[] { "formal", "grump", "paranoid" } },
            new SpeciesDef { id = "mollusc", name = "Disco Mollusc", element = "SPARK", rarity = 2, hp = 90, atk = 12, def = 12, spd = 11, wits = 10, ability = "dropthebass", ability2 = "strobe",
                sig = "mollusc", hue = 300, hue2 = 180, size = 1f, contain = 12, group = "damp", role = "support",
                tagline = "Saturday night, since 1977.", weakness = "The lights coming on at 2am", threat = "Funky",
                quirk = "{a} has rewired its cell lighting to pulse in time with something only it can hear.",
                desc = "A mirrored shell, a strobing mantle and an unshakeable sense of rhythm. Allies fight faster around it.",
                genes = Gn("slug", "crystal", "stalks", "grin", "tentacles", "slugfoot", "shell", "bald", "simple", "battery"), personas = new[] { "diva", "showoff", "romantic" } },
            new SpeciesDef { id = "intern", name = "The Intern", element = "ADMIN", rarity = 0, hp = 75, atk = 9, def = 7, spd = 13, wits = 11, ability = "fetchcoffee", ability2 = "redtape",
                sig = "intern", hue = 160, hue2 = 20, size = 0.9f, contain = 3, group = "suit", role = "support",
                tagline = "Unpaid. Unclear what it is. Very keen.", weakness = "Vague instructions", threat = "Entry-Level",
                quirk = "{a} let itself out, did the filing, and let itself back in.",
                desc = "Arrived with a lanyard and has never been questioned. Works for 'experience'. Getting weirdly good.",
                genes = Gn("lanky", "smooth", "googly", "tiny", "long", "stubs", "bare", "bald", "simple", "plain"), personas = new[] { "loyal", "impostor", "paranoid" }, mods = RoomData.M("gather", 2f, "research", 2f) },
            new SpeciesDef { id = "mole", name = "Mole Baron", element = "FLESH", rarity = 1, hp = 110, atk = 13, def = 13, spd = 7, wits = 9, ability = "undermine", ability2 = "hunker",
                sig = "mole", hue = 30, hue2 = 350, size = 1.05f, contain = 16, group = "beast", role = "excavator",
                tagline = "Titled. Landed. Mostly underground.", weakness = "Daylight and death duties", threat = "Subterranean",
                quirk = "{a} has dug a second, nicer containment cell next to the first and moved in.",
                desc = "An aristocrat of the deep soil with a monocle and enormous claws. Digs faster than any machine.",
                genes = Gn("chonk", "furry", "none", "grin", "claws", "digger", "bare", "bald", "simple", "plain"), personas = new[] { "formal", "lazy", "grump" } },
            new SpeciesDef { id = "moth", name = "Steve (Mothman's Cousin)", element = "MIND", rarity = 2, hp = 80, atk = 16, def = 8, spd = 15, wits = 13, ability = "ominous", ability2 = "ambush",
                sig = "moth", hue = 250, hue2 = 10, size = 1.05f, contain = 18, group = "avian", role = "infiltrator",
                tagline = "Less famous. Still ominous. Loves a lamp.", weakness = "Any light source whatsoever", threat = "Foreboding",
                quirk = "{a} has been found perched on the reactor warning light, staring at it lovingly.",
                desc = "Appears before disasters, which around here means he's very busy. Excellent at getting in unnoticed.",
                genes = Gn("lanky", "furry", "compound", "tiny", "long", "stubs", "wings", "antlers", "simple", "plain"), personas = new[] { "philosopher", "paranoid", "romantic" } },
            new SpeciesDef { id = "vending", name = "The Thing In The Vending Machine", element = "STEEL", rarity = 3, hp = 140, atk = 17, def = 19, spd = 5, wits = 9, ability = "dispense", ability2 = "exactchange",
                sig = "vending", hue = 350, hue2 = 205, size = 1.2f, contain = 16, group = "machine", role = "tank",
                tagline = "B4 was not a snack.", weakness = "Being rocked gently from side to side", threat = "Coin-Operated",
                quirk = "{a} accepted a guard's money and dispensed nothing. The guard is still pressing the button.",
                desc = "Something moved into the canteen vending machine and wears it like a shell. DAVE considers it a personal enemy.",
                genes = Gn("cube", "armoured", "many", "multi", "tentacles", "stubs", "bare", "bald", "simple", "voidsac"), personas = new[] { "glutton", "grump", "impostor" } },
            new SpeciesDef { id = "prince", name = "Prince Blip", element = "VOID", rarity = 4, hp = 130, atk = 21, def = 15, spd = 13, wits = 16, ability = "royaltantrum", ability2 = "decree",
                sig = "prince", hue = 285, hue2 = 48, size = 1.1f, contain = 26, group = "cosmic", role = "support",
                tagline = "Nephew of Supreme Glorb. Thinks this is a gap year.", weakness = "Being told 'no'", threat = "Diplomatic Incident",
                quirk = "{a} has declared its containment cell a sovereign embassy and is charging admission.",
                desc = "Alien royalty of immense power and no life skills. The invasion fleet has politely declined to come and collect him.",
                genes = Gn("pear", "smooth", "many", "grin", "tentacles", "hover", "bare", "crown", "psychic", "voidsac"), personas = new[] { "diva", "showoff", "formal" } },
        };

        public static readonly List<PersonaDef> Personas = new List<PersonaDef>
        {
            new PersonaDef { id = "gremlin", name = "Gremlin", desc = "Presses things. All the things.", behaviour = "{a} has pressed every button on the containment console in alphabetical order.", mods = RoomData.M("contain", 3f, "atk", 0.03f) },
            new PersonaDef { id = "escape", name = "Escape Artist", desc = "Treats containment as a puzzle.", behaviour = "{a} was found in the canteen queue holding a tray. Nobody saw it leave its cell.", mods = RoomData.M("contain", 8f, "stealth", 2f) },
            new PersonaDef { id = "vandal", name = "Vandal", desc = "Eats infrastructure.", behaviour = "{a} has eaten its containment door. A replacement door has been ordered. It is looking at the order form.", mods = RoomData.M("contain", 5f, "atk", 0.05f) },
            new PersonaDef { id = "formal", name = "Stickler", desc = "Follows procedure. Expects you to.", behaviour = "{a} has submitted a formal complaint regarding the thread count of its bedding.", mods = RoomData.M("contain", -4f, "research", 1f) },
            new PersonaDef { id = "diva", name = "Diva", desc = "Will not perform without its rider.", behaviour = "{a} is refusing to cooperate until it is provided with a television and 'the good biscuits'.", mods = RoomData.M("contain", 2f, "cute", 1f) },
            new PersonaDef { id = "impostor", name = "Impostor", desc = "Would like to be staff, please.", behaviour = "{a} was caught wearing a lab coat and a name badge reading 'DEFINITELY BRIAN'.", mods = RoomData.M("contain", 6f, "stealth", 3f) },
            new PersonaDef { id = "glutton", name = "Glutton", desc = "Always hungry.", behaviour = "{a} has eaten the week's biomass ration, the bucket and part of the ladle.", mods = RoomData.M("food", 0.3f, "hp", 0.06f) },
            new PersonaDef { id = "lazy", name = "Idle", desc = "Conserves energy. All of it.", behaviour = "{a} has not moved in two days. Handlers check hourly. It sighs at them.", mods = RoomData.M("contain", -5f, "spd", -0.05f, "food", -0.15f) },
            new PersonaDef { id = "loyal", name = "Devoted", desc = "Genuinely fond of its handlers.", behaviour = "{a} brought its handler a gift. It is a dead pigeon, but the thought was there.", mods = RoomData.M("contain", -6f, "def", 0.04f) },
            new PersonaDef { id = "zen", name = "Serene", desc = "At peace with captivity and everything else.", behaviour = "{a} is meditating. The other specimens have gone quiet out of respect.", mods = RoomData.M("contain", -8f, "instab", -0.005f) },
            new PersonaDef { id = "showoff", name = "Show-Off", desc = "Needs an audience.", behaviour = "{a} is performing tricks for the security camera and checking whether anyone is watching.", mods = RoomData.M("atk", 0.05f, "cute", 1f) },
            new PersonaDef { id = "paranoid", name = "Suspicious", desc = "Trusts nobody. Correctly.", behaviour = "{a} has covered its cell camera with porridge. Again.", mods = RoomData.M("detect", 3f, "contain", 2f) },
            new PersonaDef { id = "philosopher", name = "Thinker", desc = "Asks difficult questions at 3am.", behaviour = "{a} asked a guard whether the guard was the one in containment, really. The guard has requested leave.", mods = RoomData.M("research", 2f, "spd", -0.03f) },
            new PersonaDef { id = "grump", name = "Permanently Livid", desc = "Furious. Cause unknown.", behaviour = "{a} is glaring at a wall. The wall has developed a crack.", mods = RoomData.M("atk", 0.07f, "cute", -1f, "contain", 3f) },
            new PersonaDef { id = "romantic", name = "Soppy", desc = "In love with someone, or something.", behaviour = "{a} has been writing poetry to the vending machine. Some of it is quite good.", mods = RoomData.M("cute", 2f, "contain", -2f) },
        };

        static SkillDef S(string id, string name, int tier, string ability, string desc, params object[] mods)
        {
            return new SkillDef { id = id, name = name, tier = tier, ability = ability, desc = desc, mods = RoomData.M(mods) };
        }

        public static readonly List<RoleDef> Roles = new List<RoleDef>
        {
            new RoleDef { id = "attacker", name = "Attacker", desc = "Deals the damage. Receives the blame.", mods = RoomData.M("atk", 0.12f),
                skills = { S("r_att1", "Go For The Ankles", 1, "", "+10% attack, +4% critical chance.", "atk", 0.10f, "crit", 0.04f), S("r_att2", "No Indoor Voice", 2, "warcry", "Unlocks War Cry: the whole squad hits harder.", "atk", 0.05f), S("r_att3", "Apex Nuisance", 3, "", "+20% attack and attacks pierce some armour.", "atk", 0.20f, "pen", 0.2f) } },
            new RoleDef { id = "tank", name = "Tank", desc = "Stands in front. Complains later.", mods = RoomData.M("hp", 0.15f, "def", 0.10f),
                skills = { S("r_tank1", "Thick Skin", 1, "", "+15% health.", "hp", 0.15f), S("r_tank2", "Oi, Over Here", 2, "taunt", "Unlocks Taunt: enemies must attack this unit.", "def", 0.08f), S("r_tank3", "Immovable Object", 3, "", "+25% defence and shrugs off stuns.", "def", 0.25f, "stunres", 0.6f) } },
            new RoleDef { id = "healer", name = "Healer", desc = "Keeps the others alive, somehow.", mods = RoomData.M("heal", 4f),
                skills = { S("r_heal1", "Bedside Manner", 1, "patchup", "Unlocks Patch Up (if it has no heal yet) and +3 healing.", "heal", 3f), S("r_heal2", "Group Hug", 2, "grouphug", "Unlocks Group Hug: heals the whole squad.", "heal", 2f), S("r_heal3", "Miracle Worker", 3, "", "Heals are 40% stronger and cure ailments.", "heal", 6f, "cleanse", 1f) } },
            new RoleDef { id = "scout", name = "Scout", desc = "Sees trouble first. Runs fastest.", mods = RoomData.M("detect", 4f, "spd", 0.08f),
                skills = { S("r_sc1", "Eyes Everywhere", 1, "", "+4 detection: expeditions find more.", "detect", 4f), S("r_sc2", "Shortcut", 2, "", "Expeditions with this unit return 8% sooner.", "exp.speed", 0.08f), S("r_sc3", "Sixth Sense", 3, "", "Squad avoids the first ambush of every expedition.", "ambushproof", 1f, "evade", 0.08f) } },
            new RoleDef { id = "gatherer", name = "Gatherer", desc = "Carries everything. Finds more.", mods = RoomData.M("gather", 5f),
                skills = { S("r_ga1", "Deep Pockets", 1, "", "+5 gathering.", "gather", 5f), S("r_ga2", "Finders Keepers", 2, "", "+12% expedition loot.", "exp.loot", 0.12f), S("r_ga3", "Hoarder", 3, "", "Chance to bring back an extra item.", "exp.item", 0.25f, "gather", 4f) } },
            new RoleDef { id = "researcher", name = "Research Assistant", desc = "Holds the clipboard. Occasionally is the experiment.", mods = RoomData.M("research", 5f),
                skills = { S("r_re1", "Lab Rat", 1, "", "+5 research when assigned to a lab.", "research", 5f), S("r_re2", "Willing Subject", 2, "", "Its own mutations have 30% fewer side effects.", "selfside", -0.3f), S("r_re3", "Eureka", 3, "", "+8 research; breakthroughs are more likely.", "research", 8f, "breakthrough", 0.05f) } },
            new RoleDef { id = "generator", name = "Energy Generator", desc = "A living power station with feelings.", mods = RoomData.M("power", 4f),
                skills = { S("r_ge1", "Warm Glow", 1, "", "+4 power.", "power", 4f), S("r_ge2", "Surge", 2, "overcharge", "Unlocks Overcharge: electrifies every enemy.", "power", 2f), S("r_ge3", "Fusion Core", 3, "", "+10 power. Robots near it never run flat.", "power", 10f) } },
            new RoleDef { id = "infiltrator", name = "Stealth Infiltrator", desc = "Was here the whole time.", mods = RoomData.M("stealth", 5f, "evade", 0.05f),
                skills = { S("r_in1", "Light Feet", 1, "", "+5 stealth.", "stealth", 5f), S("r_in2", "Backstab", 2, "backstab", "Unlocks Backstab: huge damage to the back row.", "crit", 0.05f), S("r_in3", "Ghost", 3, "", "Untargetable on the first round of every fight.", "ghost", 1f, "evade", 0.10f) } },
            new RoleDef { id = "support", name = "Support", desc = "Makes everyone else better. Mentions it often.", mods = RoomData.M("int", 0.10f),
                skills = { S("r_su1", "Pep Talk", 1, "peptalk", "Unlocks Pep Talk: an ally acts sooner and hits harder.", "int", 0.05f), S("r_su2", "Mascot", 2, "", "+3 facility morale while it lives here.", "cute", 6f), S("r_su3", "Force Multiplier", 3, "", "The whole squad gains +8% to everything.", "squadbuff", 0.08f) } },
            new RoleDef { id = "excavator", name = "Excavator", desc = "Loves a hole.", mods = RoomData.M("dig", 6f),
                skills = { S("r_ex1", "Good Boy Digs", 1, "", "+6 digging: excavation is faster.", "dig", 6f), S("r_ex2", "Tunnel Rat", 2, "undermine", "Unlocks Undermine against structures and tanks.", "dig", 3f), S("r_ex3", "Motherlode", 3, "", "Excavation sometimes strikes extra resources.", "dig", 6f, "dig.find", 0.3f) } },
            new RoleDef { id = "saboteur", name = "Mechanical Saboteur", desc = "The natural enemy of the machine.", mods = RoomData.M("antirobot", 0.20f),
                skills = { S("r_sa1", "Spanner In The Works", 1, "spanner", "Unlocks Spanner: disrupts a machine.", "antirobot", 0.10f), S("r_sa2", "Short Circuit", 2, "", "+25% damage to robots and structures.", "antirobot", 0.25f), S("r_sa3", "Total System Failure", 3, "emp", "Unlocks EMP: disrupts every machine on the field.", "aires", 0.3f) } },
        };

        // Biology groups that can interbreed without special research. Everything else needs "gen_5" (Xeno-Compatibility).
        static readonly Dictionary<string, string[]> compat = new Dictionary<string, string[]>
        {
            { "gremlin", new[] { "gremlin", "glow", "beast" } },
            { "glow", new[] { "glow", "gremlin", "damp" } },
            { "damp", new[] { "damp", "glow", "cosmic" } },
            { "avian", new[] { "avian", "beast" } },
            { "beast", new[] { "beast", "avian", "gremlin" } },
            { "suit", new[] { "suit", "cosmic" } },
            { "cosmic", new[] { "cosmic", "damp", "suit" } },
            { "machine", new[] { "machine" } },
        };

        public static bool NaturallyCompatible(string groupA, string groupB)
        {
            string[] a;
            if (groupA == null || groupB == null || !compat.TryGetValue(groupA, out a)) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] == groupB) return true;
            return false;
        }

        static Dictionary<string, SpeciesDef> byId;
        static Dictionary<string, PersonaDef> personaById;
        static Dictionary<string, RoleDef> roleById;
        static Dictionary<string, SkillDef> skillById;

        public static SpeciesDef Get(string id)
        {
            if (byId == null) { var d = new Dictionary<string, SpeciesDef>(); foreach (var s in All) d[s.id] = s; byId = d; }
            SpeciesDef def;
            return id != null && byId.TryGetValue(id, out def) ? def : null;
        }

        public static PersonaDef Persona(string id)
        {
            if (personaById == null) { var d = new Dictionary<string, PersonaDef>(); foreach (var s in Personas) d[s.id] = s; personaById = d; }
            PersonaDef def;
            return id != null && personaById.TryGetValue(id, out def) ? def : null;
        }

        public static RoleDef Role(string id)
        {
            if (roleById == null) { var d = new Dictionary<string, RoleDef>(); foreach (var s in Roles) d[s.id] = s; roleById = d; }
            RoleDef def;
            return id != null && roleById.TryGetValue(id, out def) ? def : null;
        }

        public static SkillDef RoleSkill(string id)
        {
            if (skillById == null)
            {
                var d = new Dictionary<string, SkillDef>();
                foreach (var r in Roles) foreach (var s in r.skills) d[s.id] = s;
                skillById = d;
            }
            SkillDef def;
            return id != null && skillById.TryGetValue(id, out def) ? def : null;
        }

        public static readonly string[] RarityNames = { "Common", "Uncommon", "Rare", "Epic", "Legendary" };
        public static readonly string[] RarityColours = { "#b0bec5", "#69f0ae", "#40c4ff", "#e040fb", "#ffd740" };
    }
}
