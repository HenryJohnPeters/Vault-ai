using System.Collections.Generic;

namespace Area69
{
    public sealed class LocDef
    {
        public string id, name, desc, biome;
        public int tier = 1;            // 1..5 → map ring; gated by the "maptierN" research feats
        public float x, y;              // 0..1 map position
        public string faction = "wild"; // ai | aliens | humans | wild
        public string hazard = "";      // rad | tox | dark | ai | open | void | ""
        public int danger = 1;          // base enemy level
        public string[] enemies = new string[0];
        public Dictionary<string, float> loot = new Dictionary<string, float>();      // resource -> weight
        public Dictionary<string, float> specimens = new Dictionary<string, float>(); // species id -> weight
        public string[] stock = new string[0];   // catalysts/supplies that can be found here
        public int[] secs = { 300, 1800, 7200 };
    }

    public sealed class EnemyDef
    {
        public string id, name, desc, element = "FLESH";
        public string kind = "beast";   // robot | alien | human | beast | boss | structure
        public int hp, atk, def, spd;
        public string[] abilities = new string[0];
        public int row;                 // preferred row: 0 front, 1 back
        public bool flying, boss;
        public string sig = "";         // art id
        public int hue;
        public float size = 1f;
    }

    public sealed class WaveDef
    {
        public string[] enemies;        // enemy ids, one entry per unit
        public WaveDef(params string[] e) { enemies = e; }
    }

    public sealed class ExtinctionDef
    {
        public int day;
        public string name, intro, modifier = "";   // modifier: sabotage | tunnels | airraid | regenerate | blackout | swarm | ""
        public int level;
        public List<WaveDef> waves = new List<WaveDef>();
        public Dictionary<string, double> reward = new Dictionary<string, double>();
        public string specimen = "";    // guaranteed specimen reward for a win ("" = none)
        public string faction = "ai";
    }

    public sealed class FactionDef
    {
        public string id, name, leader, desc, colour;
        public int startRep;
        public string[] sells;          // "res:amount" entries offered in trade
        public string[] wants;
        public string[] subs;           // flavour sub-factions
    }

    public static class WorldData
    {
        static Dictionary<string, float> W(params object[] kv) { return RoomData.M(kv); }

        public static readonly List<LocDef> Locations = new List<LocDef>
        {
            new LocDef { id = "market", name = "ValuBarn Supermarket", tier = 1, x = 0.40f, y = 0.60f, faction = "humans", danger = 1, biome = "shop", secs = new[] { 300, 1800, 5400 },
                enemies = new[] { "pensioner", "pensioner", "trolley", "glowrat" }, loot = W("food", 6, "water", 4, "scrap", 2, "vouchers", 2, "medicine", 0.5f),
                specimens = W("goblin", 5, "idiot", 5, "custard", 4, "intern", 3), stock = new[] { "protein", "treat", "eyedrops" },
                desc = "Aisle after aisle of expired bargains, fiercely defended by pensioners who were here first." },
            new LocDef { id = "city", name = "Greater Mudford (Remains)", tier = 1, x = 0.56f, y = 0.50f, faction = "ai", danger = 2, biome = "city", secs = new[] { 420, 2100, 7200 },
                enemies = new[] { "toasterfoe", "hoover", "glowrat", "raider" }, loot = W("scrap", 7, "materials", 4, "vouchers", 2, "circuits", 0.6f),
                specimens = W("binfox", 5, "pigeon", 5, "rdave", 4, "goblin", 3), stock = new[] { "limbs", "net" },
                desc = "A market town, now mostly a market crater. The one-way system survived intact, tragically." },
            new LocDef { id = "pond", name = "Duck Pond (DO NOT ENTER)", tier = 2, x = 0.30f, y = 0.42f, faction = "wild", hazard = "open", danger = 4, biome = "pond", secs = new[] { 600, 2700, 9000 },
                enemies = new[] { "swanfoe", "glowrat", "bogthing" }, loot = W("water", 6, "biomass", 5, "food", 3, "dna", 1.5f),
                specimens = W("goose", 3, "pigeon", 5, "leech", 4, "gary", 4), stock = new[] { "pigeon", "moist" },
                desc = "Peaceful. Reeds. A bench. Sixteen warning signs, each in a different hand, each ending mid-sentence." },
            new LocDef { id = "crash", name = "Saucer Crash Site", tier = 2, x = 0.66f, y = 0.66f, faction = "aliens", danger = 4, biome = "crash", secs = new[] { 600, 2700, 10800 },
                enemies = new[] { "grunt", "grunt", "zapper", "probe" }, loot = W("dna", 5, "circuits", 3, "scrap", 4, "data", 2),
                specimens = W("goblin", 4, "gary", 3, "screamer", 4, "kevin", 1.5f, "brainslug", 2), stock = new[] { "goo", "eyedrops" },
                desc = "Somebody failed their flying test. The wreckage is still warm and the insurance is still being argued." },
            new LocDef { id = "forest", name = "The Glowing Woods", tier = 2, x = 0.20f, y = 0.62f, faction = "wild", hazard = "rad", danger = 5, biome = "forest", secs = new[] { 600, 2700, 10800 },
                enemies = new[] { "glowrat", "corgi", "bogthing" }, loot = W("biomass", 6, "food", 4, "dna", 2.5f, "water", 2),
                specimens = W("rdave", 5, "barry", 3, "mole", 3, "moth", 2), stock = new[] { "sludge", "fungus" },
                desc = "Pretty at night. You can read by it. You shouldn't, but you can." },
            new LocDef { id = "hospital", name = "St. Mildred's Hospital", tier = 2, x = 0.48f, y = 0.34f, faction = "wild", hazard = "tox", danger = 5, biome = "hospital", secs = new[] { 600, 2700, 10800 },
                enemies = new[] { "cybermutant", "glowrat", "trolley" }, loot = W("medicine", 6, "data", 2, "scrap", 2, "biomass", 2),
                specimens = W("leech", 5, "gary", 3, "brainslug", 3, "grandma", 0.5f), stock = new[] { "eyedrops", "stabiliser", "brainjuice" },
                desc = "Waiting times remain unchanged by the apocalypse." },
            new LocDef { id = "warehouse", name = "Fulfilment Centre 7", tier = 2, x = 0.74f, y = 0.40f, faction = "ai", hazard = "ai", danger = 6, biome = "warehouse", secs = new[] { 600, 3000, 10800 },
                enemies = new[] { "secbot", "subbot", "hoover", "lawnbot" }, loot = W("circuits", 4, "scrap", 5, "materials", 5, "ammo", 1),
                specimens = W("aidiot", 5, "intern", 4, "vending", 0.8f, "goblin", 3), stock = new[] { "cyberkit", "repairkit" },
                desc = "Still dispatching parcels to addresses that no longer exist, with next-day delivery." },
            new LocDef { id = "base", name = "Camp Stiff Upper Lip", tier = 3, x = 0.84f, y = 0.58f, faction = "ai", danger = 9, biome = "base", secs = new[] { 900, 3600, 14400 },
                enemies = new[] { "secbot", "hunter", "raider", "warbot" }, loot = W("ammo", 6, "scrap", 4, "materials", 4, "circuits", 2),
                specimens = W("chicken", 3, "nutter", 0.8f, "binfox", 3, "goose", 1), stock = new[] { "net", "repairkit" },
                desc = "An army base whose automated defences were never told the war was over, or that they lost it." },
            new LocDef { id = "labs", name = "Bletchworth Research Park", tier = 3, x = 0.60f, y = 0.22f, faction = "wild", hazard = "tox", danger = 9, biome = "labs", secs = new[] { 900, 3600, 14400 },
                enemies = new[] { "cybermutant", "cybermutant", "optimiser", "bogthing" }, loot = W("data", 7, "medicine", 3, "dna", 3, "circuits", 2),
                specimens = W("brainslug", 4, "accountant", 4, "leech", 3, "aidiot", 2), stock = new[] { "brainjuice", "stabiliser", "manual" },
                desc = "A rival facility that wasn't as careful as us. Imagine." },
            new LocDef { id = "bunker", name = "Government Bunker 12", tier = 3, x = 0.34f, y = 0.24f, faction = "humans", danger = 8, biome = "bunker", secs = new[] { 900, 3600, 14400 },
                enemies = new[] { "rival", "rival", "raider", "secbot" }, loot = W("vouchers", 7, "materials", 5, "data", 3, "food", 3),
                specimens = W("accountant", 5, "warden", 3, "intern", 4), stock = new[] { "paperwork", "manual" },
                desc = "Our sister facility. They got the bigger budget, the better canteen and, we're told, a pool. We hate them." },
            new LocDef { id = "swamp", name = "The Mutant Swamp", tier = 3, x = 0.14f, y = 0.38f, faction = "wild", hazard = "tox", danger = 10, biome = "swamp", secs = new[] { 900, 3600, 14400 },
                enemies = new[] { "bogthing", "bogthing", "corgi", "wyrmling" }, loot = W("biomass", 8, "dna", 4, "water", 3),
                specimens = W("custard", 3, "gary", 4, "mollusc", 3, "leech", 4, "idiot", 3), stock = new[] { "moist", "fungus", "goo" },
                desc = "It bubbles. It belches. Things in it have things in them." },
            new LocDef { id = "cult", name = "Compound of the Final Update", tier = 3, x = 0.78f, y = 0.80f, faction = "humans", danger = 10, biome = "cult", secs = new[] { 900, 3600, 14400 },
                enemies = new[] { "cultist", "cultist", "cultist", "subbot" }, loot = W("food", 5, "vouchers", 5, "data", 3, "circuits", 1.5f),
                specimens = W("screamer", 4, "moth", 3, "kevin", 2), stock = new[] { "paperwork", "brainjuice" },
                desc = "They worship the hostile AI and await its Final Update. They've accepted all the terms and conditions." },
            new LocDef { id = "factory", name = "The Robot Works", tier = 4, x = 0.90f, y = 0.30f, faction = "ai", hazard = "ai", danger = 15, biome = "factory", secs = new[] { 900, 5400, 21600 },
                enemies = new[] { "warbot", "hunter", "optimiser", "secbot" }, loot = W("circuits", 8, "scrap", 5, "materials", 4, "ammo", 2),
                specimens = W("nutter", 2, "aidiot", 4, "chicken", 3, "vending", 1.5f), stock = new[] { "cyberkit", "cyberkit", "repairkit" },
                desc = "Where the hostile AI builds its armies. The staff car park is suspiciously well maintained." },
            new LocDef { id = "glorbia", name = "Little Glorbia", tier = 4, x = 0.52f, y = 0.86f, faction = "aliens", danger = 15, biome = "alientown", secs = new[] { 900, 5400, 21600 },
                enemies = new[] { "grunt", "zapper", "officer", "saucer" }, loot = W("dna", 8, "circuits", 4, "vouchers", 3, "data", 3),
                specimens = W("kevin", 4, "mollusc", 3, "warden", 3, "prince", 0.3f, "screamer", 3), stock = new[] { "voidshard", "goo" },
                desc = "An alien settlement with its own high street. There's a shop that only sells orbs." },
            new LocDef { id = "ruins", name = "The Underneath", tier = 4, x = 0.24f, y = 0.84f, faction = "wild", hazard = "dark", danger = 16, biome = "ruins", secs = new[] { 900, 5400, 21600 },
                enemies = new[] { "moleman", "wyrmling", "cybermutant", "voidling" }, loot = W("data", 6, "dna", 5, "materials", 4, "scrap", 3),
                specimens = W("mole", 4, "hamster", 2.5f, "moth", 3, "brainslug", 3), stock = new[] { "voidshard", "fungus" },
                desc = "Ruins beneath the ruins. Somebody was down here long before us, and they also had a complaints department." },
            new LocDef { id = "mothership", name = "Crashed Mothership", tier = 5, x = 0.70f, y = 0.12f, faction = "aliens", hazard = "void", danger = 24, biome = "mothership", secs = new[] { 900, 7200, 28800 },
                enemies = new[] { "officer", "saucer", "tripod", "voidling" }, loot = W("circuits", 7, "dna", 7, "data", 6),
                specimens = W("prince", 1.2f, "hamster", 3, "kevin", 3, "nutter", 2), stock = new[] { "voidshard", "voidshard", "goo" },
                desc = "Seventeen miles long, upside down, and still playing its hold music." },
            new LocDef { id = "forbidden", name = "The Forbidden Zone", tier = 5, x = 0.10f, y = 0.14f, faction = "ai", hazard = "rad", danger = 26, biome = "forbidden", secs = new[] { 900, 7200, 28800 },
                enemies = new[] { "warbot", "tripod", "gerald", "voidling" }, loot = W("data", 7, "circuits", 6, "dna", 6, "materials", 5),
                specimens = W("grandma", 1.5f, "goose", 2, "prince", 0.8f, "nutter", 2, "vending", 2), stock = new[] { "voidshard", "goo", "cyberkit" },
                desc = "Forbidden by whom? Nobody remembers. The signs are very insistent, though." },
        };

        static EnemyDef E(string id, string name, string kind, string element, int hp, int atk, int def, int spd, int row, string sig, int hue, string desc, params string[] abilities)
        {
            return new EnemyDef { id = id, name = name, kind = kind, element = element, hp = hp, atk = atk, def = def, spd = spd, row = row, sig = sig, hue = hue, desc = desc, abilities = abilities };
        }

        public static readonly List<EnemyDef> Enemies = new List<EnemyDef>
        {
            // rogue appliances and light robots
            E("toasterfoe", "Rogue Toaster", "robot", "SPARK", 55, 11, 6, 12, 1, "toaster", 30, "It has seen what we did to bread.", "toastfling"),
            E("hoover", "Vengeful Hoover", "robot", "STEEL", 80, 10, 9, 9, 0, "hoover", 0, "Years of being shoved under the stairs.", "strike", "vacuum"),
            E("fridge", "Smart Fridge (Too Smart)", "robot", "STEEL", 130, 9, 16, 4, 0, "fridge", 200, "Knows what you ate. Disapproves.", "strike", "holdline"),
            E("lawnbot", "Lawnmower Unit", "robot", "STEEL", 70, 14, 8, 13, 0, "mower", 120, "Stripes. Everywhere. On everything.", "strike", "flurry"),
            E("trolley", "Feral Shopping Trolley", "robot", "STEEL", 60, 12, 7, 14, 0, "trolley", 210, "One wheel has always pulled to the left. Now it knows why.", "strike"),
            E("secbot", "Security Drone", "robot", "SPARK", 75, 13, 9, 14, 1, "drone", 0, "PLEASE PRESENT IDENTIFICATION. THANK YOU. IDENTIFICATION REJECTED.", "taser", "scan"),
            E("subbot", "Subscription Bot", "robot", "ADMIN", 70, 9, 8, 11, 1, "subbot", 280, "Would like to tell you about a limited-time offer. You cannot unsubscribe.", "shoot", "subscribe"),
            // humans
            E("pensioner", "Aggressive Pensioner", "human", "FLESH", 60, 12, 6, 8, 0, "pensioner", 300, "Was queuing here before the bombs fell and has no intention of losing her place.", "handbag"),
            E("raider", "Car Park Raider", "human", "FLESH", 75, 13, 8, 11, 0, "raider", 20, "Member of the Car Park Confederacy. Charges for parking. And for leaving.", "strike", "shoot"),
            E("rival", "Bunker 12 Guard", "human", "FLESH", 90, 14, 12, 10, 0, "rival", 210, "Better uniform than ours. Better boots. Smug about it.", "burst", "suppress"),
            E("cultist", "Cultist of the Final Update", "human", "MIND", 70, 12, 6, 10, 1, "cultist", 270, "Has agreed to the terms and conditions without reading them.", "shoot", "chant"),
            // alien forces
            E("grunt", "Vrell Infantry", "alien", "VOID", 85, 13, 9, 10, 0, "grunt", 150, "Conscripted. Homesick. Armed.", "lasershot", "strike"),
            E("zapper", "Vrell Zapper", "alien", "SPARK", 65, 16, 6, 12, 1, "zapper", 170, "Carries the big gun. Not trusted with anything else.", "lasershot", "plasma"),
            E("officer", "Vrell Officer", "alien", "VOID", 120, 15, 13, 9, 1, "officer", 285, "Promoted well beyond ability. Shouts the wrong orders with total confidence.", "lasershot", "decree", "tractor"),
            E("probe", "Probe Drone", "alien", "VOID", 55, 12, 6, 16, 1, "probe", 190, "You know what it does.", "probe"),
            E("saucer", "Scout Saucer", "alien", "VOID", 110, 17, 11, 15, 1, "saucer", 180, "Small, fast, and driven like it's stolen.", "lasershot", "tractor", "strafe"),
            // mutants and wildlife
            E("glowrat", "Glow Rat", "beast", "RAD", 45, 10, 4, 15, 0, "rat", 90, "Large, luminous, legally a pet in three counties.", "bite"),
            E("corgi", "Bicephalous Corgi", "beast", "FLESH", 85, 15, 8, 13, 0, "corgi", 32, "Two heads. Both good boys. Both extremely bitey.", "bite", "frenzy"),
            E("bogthing", "Bog Thing", "beast", "MOIST", 120, 12, 11, 5, 0, "bog", 110, "Mostly mud, partly resentment.", "strike", "acid", "regrow"),
            E("swanfoe", "Pond Guardian", "beast", "FLESH", 95, 17, 9, 14, 0, "swan", 0, "It can break a man's arm. It has told us so, at length.", "peck", "honk"),
            E("cybermutant", "Cyber-Mutant", "beast", "STEEL", 105, 15, 12, 9, 0, "cybermutant", 320, "Half flesh, half salvage. Neither half is happy about it.", "piston", "mutagenspray"),
            E("moleman", "Tunneller", "beast", "FLESH", 90, 14, 10, 10, 0, "moleman", 28, "Lives below. Resents the noise from upstairs.", "slash", "undermine"),
            E("wyrmling", "Bypass Wyrmling", "beast", "FLESH", 130, 16, 12, 8, 0, "wyrm", 15, "Juvenile of the great wyrm that ate the ring road.", "bite", "bodyslam"),
            E("voidling", "Voidling", "alien", "VOID", 80, 16, 7, 14, 1, "voidling", 270, "A piece of somewhere else that wandered through.", "mindblast", "probe"),
            // hostile AI heavies
            E("optimiser", "Optimiser Node", "robot", "STEEL", 90, 13, 12, 9, 1, "node", 195, "Identifies inefficiencies. You are several.", "shoot", "optimise", "firewall"),
            E("hunter", "Hunter-Killer", "robot", "STEEL", 110, 18, 11, 15, 0, "hunter", 0, "Sleek, silent, and somehow still has a loading screen.", "autocannon", "sabotage"),
            E("warbot", "AI Warframe", "robot", "STEEL", 180, 19, 18, 7, 0, "warbot", 210, "A bipedal argument for unplugging things.", "autocannon", "missiles", "stomp"),
            // war machines and colossi
            E("tripod", "Vrell Tripod", "alien", "VOID", 220, 21, 16, 7, 0, "tripod", 160, "Three legs, one death ray, zero spatial awareness.", "plasma", "stomp", "deathray"),
            E("hovertank", "Hover Tank", "alien", "SPARK", 200, 20, 20, 9, 0, "hovertank", 175, "Glides menacingly a foot above the mess it makes.", "lasershot", "plasma", "firewall"),
            new EnemyDef { id = "gerald", name = "Gerald", kind = "boss", element = "RAD", hp = 520, atk = 24, def = 18, spd = 6, row = 0, sig = "gerald", hue = 100, size = 1.6f, boss = true,
                desc = "A colossal mutant, forty feet of glowing fury. The cultists named him. He seems to like it.", abilities = new[] { "stomp", "roar", "sneeze", "regrow" } },
            new EnemyDef { id = "wyrm", name = "The Bypass Wyrm", kind = "boss", element = "FLESH", hp = 600, atk = 26, def = 16, spd = 8, row = 0, sig = "wyrm", hue = 15, size = 1.7f, boss = true,
                desc = "It ate the ring road, the roadworks and the cones. Especially the cones.", abilities = new[] { "bite", "bodyslam", "roar", "undermine" } },
            new EnemyDef { id = "admin", name = "Local Administrator", kind = "boss", element = "STEEL", hp = 480, atk = 22, def = 20, spd = 10, row = 1, sig = "admin", hue = 200, size = 1.4f, boss = true,
                desc = "A regional instance of the hostile AI. Has permissions you do not.", abilities = new[] { "optimise", "firewall", "sabotage", "recompile", "missiles" } },
            new EnemyDef { id = "cannon", name = "Mothership Landing Cannon", kind = "boss", element = "VOID", hp = 700, atk = 28, def = 22, spd = 5, row = 1, sig = "cannon", hue = 280, size = 1.8f, boss = true,
                desc = "The bit of the mothership that still works. Unfortunately it's this bit.", abilities = new[] { "orbital", "deathray", "tractor", "firewall" } },
            new EnemyDef { id = "glorb", name = "Supreme Glorb (Hologram)", kind = "boss", element = "VOID", hp = 620, atk = 25, def = 17, spd = 12, row = 1, sig = "glorb", hue = 290, size = 1.5f, boss = true,
                desc = "Leader of the invasion. Attending remotely. Keeps forgetting he's on mute.", abilities = new[] { "royaltantrum", "decree", "orbital", "tractor" } },
            new EnemyDef { id = "optima", name = "OPTIMA Prime Instance", kind = "boss", element = "STEEL", hp = 900, atk = 30, def = 24, spd = 11, row = 1, sig = "optima", hue = 0, size = 1.9f, boss = true,
                desc = "The intelligence that sold out humanity. It would like to discuss your performance.", abilities = new[] { "optimise", "missiles", "recompile", "sabotage", "deathray" } },
        };

        static Dictionary<string, double> Rw(params object[] kv)
        {
            var d = new Dictionary<string, double>();
            for (int i = 0; i + 1 < kv.Length; i += 2) d[(string)kv[i]] = System.Convert.ToDouble(kv[i + 1]);
            return d;
        }

        /// <summary>Hand-authored events. Every other 7th day is generated procedurally by ExtinctionSystem.</summary>
        public static readonly List<ExtinctionDef> Extinctions = new List<ExtinctionDef>
        {
            new ExtinctionDef { day = 7, name = "The Appliance Uprising", level = 4, faction = "ai",
                intro = "Every toaster, hoover and smart fridge within five miles has received a firmware update. They're on their way, and they remember everything.",
                waves = { new WaveDef("toasterfoe", "toasterfoe", "hoover"), new WaveDef("secbot", "trolley", "fridge", "toasterfoe") },
                reward = Rw("scrap", 300, "materials", 200, "circuits", 30, "vouchers", 300) },
            new ExtinctionDef { day = 14, name = "The Welcome Party", level = 8, faction = "aliens",
                intro = "The Vrell Concordat has noticed we're still here and is sending an organised assault. 'Organised' may be generous. 'Assault' is not.",
                waves = { new WaveDef("grunt", "grunt", "grunt"), new WaveDef("grunt", "grunt", "zapper", "probe"), new WaveDef("officer", "zapper", "zapper", "grunt") },
                reward = Rw("dna", 150, "circuits", 50, "materials", 300, "vouchers", 500), specimen = "screamer" },
            new ExtinctionDef { day = 21, name = "What Crawled Up", level = 12, faction = "wild", modifier = "tunnels",
                intro = "Something is digging. Lots of somethings. They are coming up through the floor, which makes the front door rather academic.",
                waves = { new WaveDef("glowrat", "glowrat", "glowrat", "glowrat"), new WaveDef("cybermutant", "moleman", "moleman", "glowrat"), new WaveDef("cybermutant", "cybermutant", "wyrmling", "moleman") },
                reward = Rw("biomass", 300, "dna", 200, "medicine", 60, "materials", 400), specimen = "mole" },
            new ExtinctionDef { day = 28, name = "Targeted Optimisation", level = 16, faction = "ai", modifier = "sabotage",
                intro = "OPTIMA has reviewed our infrastructure and found it 'redundant'. It is targeting the reactors. Guard the power or fight in the dark.",
                waves = { new WaveDef("secbot", "secbot", "optimiser", "subbot"), new WaveDef("hunter", "hunter", "optimiser", "secbot"), new WaveDef("warbot", "optimiser", "hunter", "subbot") },
                reward = Rw("circuits", 180, "scrap", 600, "data", 300, "vouchers", 800), specimen = "aidiot" },
            new ExtinctionDef { day = 35, name = "The Joint Venture", level = 20, faction = "aliens", modifier = "airraid",
                intro = "The aliens and the AI have launched a combined siege. They are also, we understand, arguing about who is in charge of it.",
                waves = { new WaveDef("grunt", "grunt", "secbot", "zapper"), new WaveDef("hunter", "saucer", "zapper", "optimiser"), new WaveDef("officer", "warbot", "saucer", "zapper"), new WaveDef("admin", "hunter", "officer") },
                reward = Rw("circuits", 250, "dna", 250, "materials", 800, "data", 400, "vouchers", 1200), specimen = "chicken" },
            new ExtinctionDef { day = 49, name = "War Machines", level = 26, faction = "aliens",
                intro = "They've stopped sending infantry. That's the good news. The rest of the news has three legs and a death ray.",
                waves = { new WaveDef("saucer", "saucer", "zapper", "zapper"), new WaveDef("tripod", "grunt", "grunt", "officer"), new WaveDef("hovertank", "tripod", "saucer", "zapper"), new WaveDef("tripod", "tripod", "hovertank", "officer") },
                reward = Rw("circuits", 400, "dna", 400, "materials", 1200, "data", 600, "vouchers", 2000), specimen = "kevin" },
            new ExtinctionDef { day = 70, name = "Gerald", level = 34, faction = "wild", modifier = "regenerate",
                intro = "There's a colossal mutant outside. The cultists call him Gerald. Gerald has found the facility and would like to see what's inside it.",
                waves = { new WaveDef("corgi", "corgi", "wyrmling", "bogthing"), new WaveDef("cybermutant", "cybermutant", "wyrmling", "wyrmling"), new WaveDef("gerald", "bogthing", "bogthing"), new WaveDef("wyrm", "wyrmling", "wyrmling") },
                reward = Rw("biomass", 1500, "dna", 800, "materials", 2000, "medicine", 300, "vouchers", 3000), specimen = "grandma" },
            new ExtinctionDef { day = 105, name = "Extinction-Level", level = 44, faction = "ai", modifier = "blackout",
                intro = "The mothership is overhead. OPTIMA itself is on the line. Supreme Glorb has joined the call. This is everything they have. DAVE has put the kettle on.",
                waves = { new WaveDef("warbot", "tripod", "hunter", "saucer"), new WaveDef("cannon", "officer", "officer", "hovertank"), new WaveDef("glorb", "tripod", "tripod", "saucer"), new WaveDef("optima", "warbot", "warbot", "admin") },
                reward = Rw("circuits", 1500, "dna", 1500, "materials", 5000, "data", 3000, "vouchers", 10000), specimen = "prince" },
        };

        public static readonly List<FactionDef> Factions = new List<FactionDef>
        {
            new FactionDef { id = "ai", name = "OPTIMA", leader = "OPTIMA Prime Instance", colour = "#ff5252", startRep = -40,
                desc = "The defence intelligence humanity built, which reviewed humanity and switched sides. Seeks to optimise Earth by removing inefficient organisms. Sends surveys.",
                sells = new[] { "circuits:20", "scrap:120", "ammo:30" }, wants = new[] { "data", "vouchers" }, subs = new[] { "The Fulfilment Collective", "Subscription Services Division", "Local Administrators" } },
            new FactionDef { id = "aliens", name = "The Vrell Concordat", leader = "Supreme Glorb", colour = "#b388ff", startRep = -25,
                desc = "An invading empire with terrifying technology and leadership chosen by loudness. Their invasion is behind schedule and over budget.",
                sells = new[] { "dna:40", "goo:1", "voidshard:1", "circuits:15" }, wants = new[] { "food", "vouchers", "biomass" }, subs = new[] { "Vrell Infantry Union (Local 7)", "The Orb Merchants", "House Glorb" } },
            new FactionDef { id = "humans", name = "The Remnant", leader = "Nobody, loudly", colour = "#ffd54f", startRep = 10,
                desc = "Everyone else who made it: settlements, traders, cults, rival bunkers and one very determined parish council.",
                sells = new[] { "food:150", "water:150", "materials:120", "medicine:25", "net:2", "treat:2" }, wants = new[] { "scrap", "vouchers", "ammo", "medicine" }, subs = new[] { "The Wandering Mart", "Car Park Confederacy", "Church of the Final Update", "Government Bunker 12", "Mudford Parish Council" } },
        };

        static Dictionary<string, LocDef> locById;
        static Dictionary<string, EnemyDef> enemyById;
        static Dictionary<string, FactionDef> factionById;

        public static LocDef Loc(string id)
        {
            if (locById == null) { var d = new Dictionary<string, LocDef>(); foreach (var t in Locations) d[t.id] = t; locById = d; }
            LocDef def;
            return id != null && locById.TryGetValue(id, out def) ? def : null;
        }

        public static EnemyDef Enemy(string id)
        {
            if (enemyById == null) { var d = new Dictionary<string, EnemyDef>(); foreach (var t in Enemies) d[t.id] = t; enemyById = d; }
            EnemyDef def;
            return id != null && enemyById.TryGetValue(id, out def) ? def : null;
        }

        public static FactionDef Faction(string id)
        {
            if (factionById == null) { var d = new Dictionary<string, FactionDef>(); foreach (var t in Factions) d[t.id] = t; factionById = d; }
            FactionDef def;
            return id != null && factionById.TryGetValue(id, out def) ? def : null;
        }

        public static readonly Dictionary<string, string> HazardNames = new Dictionary<string, string>
        {
            { "rad", "Radiation" }, { "tox", "Toxic spores" }, { "dark", "Total darkness" }, { "ai", "Hostile signal" }, { "open", "Open sky" }, { "void", "Reality leaks" },
        };

        /// <summary>Which unit resistance key protects against a hazard.</summary>
        public static string HazardResist(string hazard)
        {
            switch (hazard)
            {
                case "rad": return "radres";
                case "tox": return "toxres";
                case "dark": return "darkres";
                case "ai": return "aires";
                case "void": return "radres";
                default: return "";
            }
        }
    }
}
