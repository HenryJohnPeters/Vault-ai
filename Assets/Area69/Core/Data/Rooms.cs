using System.Collections.Generic;

namespace Area69
{
    public sealed class ResDef
    {
        public string id, name, icon, desc;
        public int tier;            // 0 shown from the start, 1 after the first lab, 2 later
        public string capKind;      // which base cap applies
        public string colour;       // UI accent
    }

    public sealed class RoomSpec
    {
        public string id, room, name, desc;
        public Dictionary<string, float> mods = new Dictionary<string, float>();
        public float prodMult = 1f;
    }

    public sealed class RoomDef
    {
        public string id, name, cat, desc;
        public int w = 2;
        public Dictionary<string, double> cost = new Dictionary<string, double>();
        public int buildSec = 60;
        public string unlock = "";      // research id required ("" = none)
        public int cmd = 1;             // minimum Command Centre level
        public int slots = 2;           // staff slots at level 1 (+1 at L3 and L5 when > 0)
        public Attr attr = Attr.Tec;
        public string prod = "";        // produced resource
        public double rate;             // per minute at level 1, fully staffed
        public string eat = "";         // consumed input resource
        public double eatRate;          // per minute at level 1
        public double power = 2;        // demand; negative = supply
        public Dictionary<string, float> mods = new Dictionary<string, float>(); // global modifiers PER LEVEL
        public Dictionary<string, double> caps = new Dictionary<string, double>(); // storage PER LEVEL
        public int pop, alienCap, robotCap;   // per level
        public int morale;              // facility-wide morale while active (per level, halved after L1)
        public int security;            // containment security PER LEVEL
        public string func = "";        // gameplay function flag
        public string[] tags = new string[0];
        public string[] likes = new string[0];
        public string[] dislikes = new string[0];
        public string[] specs = new string[0];
        public int max = 9;             // how many may be built
        public string defence = "";     // structure id fielded in defence battles
    }

    public static class RoomData
    {
        public static readonly List<ResDef> Resources = new List<ResDef>
        {
            new ResDef { id = "food", name = "Food", icon = "food", tier = 0, capKind = "basic", colour = "#8fd14f", desc = "Technically edible. Nobody has been brave enough to ask a follow-up question." },
            new ResDef { id = "water", name = "Water", icon = "water", tier = 0, capKind = "basic", colour = "#4fc3f7", desc = "Recycled so many times it now has opinions." },
            new ResDef { id = "scrap", name = "Scrap", icon = "scrap", tier = 0, capKind = "build", colour = "#c98a4b", desc = "The remains of civilisation, conveniently pre-broken." },
            new ResDef { id = "materials", name = "Materials", icon = "materials", tier = 0, capKind = "build", colour = "#b0bec5", desc = "Scrap that has been told to pull itself together." },
            new ResDef { id = "vouchers", name = "Vouchers", icon = "vouchers", tier = 0, capKind = "vouchers", colour = "#ffd54f", desc = "Government luncheon vouchers. Nobody cancelled the funding, so they keep arriving." },
            new ResDef { id = "data", name = "Research Data", icon = "data", tier = 1, capKind = "science", colour = "#b388ff", desc = "Facts, findings and at least one doodle of a horse." },
            new ResDef { id = "dna", name = "Alien DNA", icon = "dna", tier = 1, capKind = "science", colour = "#69f0ae", desc = "Collected politely where possible." },
            new ResDef { id = "biomass", name = "Biomass", icon = "biomass", tier = 1, capKind = "science", colour = "#aed581", desc = "It's green, it's warm and it's what the specimens eat. Do not ask what it was." },
            new ResDef { id = "circuits", name = "Circuitry", icon = "circuits", tier = 2, capKind = "advanced", colour = "#ffab40", desc = "Advanced circuitry salvaged from machines that wanted us dead." },
            new ResDef { id = "medicine", name = "Medicine", icon = "medicine", tier = 2, capKind = "advanced", colour = "#ff8a80", desc = "Mostly plasters and optimism." },
            new ResDef { id = "ammo", name = "Ammunition", icon = "ammo", tier = 2, capKind = "advanced", colour = "#ffcc80", desc = "For when negotiations enter their louder phase." },
        };

        static Dictionary<string, double> C(params object[] kv)
        {
            var d = new Dictionary<string, double>();
            for (int i = 0; i + 1 < kv.Length; i += 2) d[(string)kv[i]] = System.Convert.ToDouble(kv[i + 1]);
            return d;
        }

        public static Dictionary<string, float> M(params object[] kv)
        {
            var d = new Dictionary<string, float>();
            for (int i = 0; i + 1 < kv.Length; i += 2) d[(string)kv[i]] = System.Convert.ToSingle(kv[i + 1]);
            return d;
        }

        static string[] T(params string[] s) { return s; }

        public static readonly List<RoomDef> Rooms = new List<RoomDef>
        {
            // ------------------------------------------------------------ essential infrastructure
            new RoomDef { id = "command", name = "Command Centre", cat = "infra", w = 3, max = 1, slots = 2, attr = Attr.Soc, prod = "vouchers", rate = 0.7, power = 2,
                cost = C("scrap", 0), buildSec = 5, tags = T("admin", "command"), likes = T("comms", "security"),
                mods = M("build.speed", 0.04f), func = "command",
                desc = "Where decisions are made, regretted and then blamed on DAVE. Its level gates the rest of the facility." },
            new RoomDef { id = "quarters", name = "Living Quarters", cat = "infra", w = 2, slots = 0, power = 1, pop = 4, max = 5,
                cost = C("scrap", 40, "materials", 20), buildSec = 45, tags = T("living"), likes = T("leisure", "canteen"), dislikes = T("contain", "reactor", "waste"),
                specs = T("bunks", "suites"),
                desc = "Beds, lockers and a strongly worded rota about the washing-up." },
            new RoomDef { id = "reactor", name = "Nuclear Reactor", cat = "infra", w = 2, slots = 2, attr = Attr.Tec, power = -24,
                cost = C("scrap", 60, "materials", 40), buildSec = 60, tags = T("reactor", "power", "hazard"), likes = T("water", "workshop"), dislikes = T("living", "leisure"),
                specs = T("safeish", "overclock"),
                desc = "A reassuring hum, occasionally punctuated by a less reassuring hum." },
            new RoomDef { id = "water", name = "Water Treatment Plant", cat = "infra", w = 2, slots = 2, attr = Attr.Tec, prod = "water", rate = 3.2, power = 3,
                cost = C("scrap", 45, "materials", 15), buildSec = 40, tags = T("water", "utility"), likes = T("reactor", "hydro"), dislikes = T("waste"),
                desc = "Turns things that are not water back into something that legally is." },
            new RoomDef { id = "hydro", name = "Hydroponics", cat = "infra", w = 2, slots = 2, attr = Attr.Sur, prod = "food", rate = 3.0, power = 3,
                cost = C("scrap", 45, "materials", 15), buildSec = 40, tags = T("hydro", "food", "bio"), likes = T("water", "foodproc"), dislikes = T("reactor"),
                specs = T("potatoes", "mushrooms"),
                desc = "Vegetables grown under purple lights by people who used to work in procurement." },
            new RoomDef { id = "foodproc", name = "Food Processing", cat = "infra", w = 2, slots = 2, attr = Attr.Dex, prod = "food", rate = 4.5, eat = "biomass", eatRate = 1.2, power = 4, cmd = 2,
                cost = C("scrap", 90, "materials", 60), buildSec = 180, tags = T("foodproc", "food"), likes = T("hydro", "canteen"), dislikes = T("waste"),
                desc = "Converts biomass into 'Nutrient Slab' in four flavours: Beige, Other Beige, Regret and Limited Edition." },
            new RoomDef { id = "warehouse", name = "Storage Warehouse", cat = "infra", w = 2, slots = 0, power = 1,
                cost = C("scrap", 50, "materials", 30), buildSec = 60, tags = T("storage"), likes = T("workshop"),
                caps = C("food", 250, "water", 250, "scrap", 350, "materials", 350, "data", 120, "dna", 120, "biomass", 120, "circuits", 80, "medicine", 80, "ammo", 80, "vouchers", 1500),
                desc = "Shelves as far as the eye can see, every one labelled 'MISC'." },
            new RoomDef { id = "medbay", name = "Medical Bay", cat = "infra", w = 2, slots = 2, attr = Attr.Int, prod = "medicine", rate = 0.5, eat = "biomass", eatRate = 0.4, power = 3, cmd = 2,
                cost = C("scrap", 80, "materials", 60), buildSec = 150, tags = T("medical"), likes = T("lab", "living"), dislikes = T("waste"),
                mods = M("heal.speed", 0.20f), func = "heal",
                desc = "Staffed by the most qualified person available, which is a worrying sentence." },
            new RoomDef { id = "workshop", name = "Maintenance Workshop", cat = "infra", w = 2, slots = 2, attr = Attr.Tec, prod = "materials", rate = 2.4, eat = "scrap", eatRate = 2.0, power = 3,
                cost = C("scrap", 60), buildSec = 45, tags = T("workshop", "utility"), likes = T("storage", "reactor"),
                mods = M("repair.speed", 0.15f), func = "craft",
                desc = "Everything here has been fixed at least twice and is held together by a positive attitude." },
            new RoomDef { id = "waste", name = "Waste Disposal", cat = "infra", w = 1, slots = 1, attr = Attr.Res, prod = "scrap", rate = 1.6, power = 2,
                cost = C("scrap", 35), buildSec = 30, tags = T("waste", "hazard"), dislikes = T("living", "canteen", "leisure"),
                specs = T("recycling", "compost"),
                desc = "The bins. In a sealed bunker, somebody has to think about the bins." },
            new RoomDef { id = "shelter", name = "Emergency Shelter", cat = "infra", w = 2, slots = 0, power = 1, cmd = 2,
                cost = C("scrap", 120, "materials", 100), buildSec = 300, tags = T("shelter", "security"), max = 3,
                mods = M("defence.cover", 0.12f, "raid.loss", -0.15f),
                desc = "A room within a bunker within a bunker. Reduces what you lose when an Extinction Event goes badly." },
            new RoomDef { id = "comms", name = "Communications Centre", cat = "infra", w = 2, slots = 2, attr = Attr.Soc, power = 4, cmd = 2, max = 1,
                cost = C("scrap", 100, "materials", 80, "vouchers", 150), buildSec = 240, tags = T("comms", "admin"), likes = T("command", "server"),
                mods = M("recruit.speed", 0.25f, "trade.rate", 0.05f), func = "comms",
                desc = "Broadcasts recruitment adverts to the wasteland and receives distress calls, sales calls and one persistent wrong number." },

            // ------------------------------------------------------------ scientific facilities
            new RoomDef { id = "genelab", name = "Genetics Laboratory", cat = "science", w = 2, slots = 2, attr = Attr.Int, power = 4, max = 3,
                cost = C("scrap", 70, "materials", 40), buildSec = 50, tags = T("lab", "genetics"), likes = T("contain", "mutation", "lab"),
                mods = M("mutate.speed", 0.08f, "slots.mutate", 1f), func = "mutate", specs = T("precision", "chaos"),
                desc = "Where specimens go in ordinary and come out with opinions and extra elbows." },
            new RoomDef { id = "mutation", name = "Mutation Chamber", cat = "science", w = 2, slots = 1, attr = Attr.Int, power = 6, cmd = 2, unlock = "gen_2",
                cost = C("scrap", 140, "materials", 120, "dna", 30), buildSec = 360, tags = T("mutation", "genetics", "hazard"), likes = T("lab", "radlab"), dislikes = T("living"),
                mods = M("mutate.rare", 0.03f, "slots.mutate", 1f), func = "mutate",
                desc = "A big green tank with a label reading 'DO NOT TAP THE GLASS', covered in fingerprints." },
            new RoomDef { id = "contain", name = "Alien Containment", cat = "science", w = 2, slots = 1, attr = Attr.Sur, prod = "dna", rate = 0.0, power = 3, alienCap = 3, security = 20,
                cost = C("scrap", 60, "materials", 40), buildSec = 45, tags = T("contain", "hazard"), likes = T("security", "lab"), dislikes = T("living", "canteen"),
                func = "contain", specs = T("spa", "supermax"),
                desc = "Secure accommodation for our guests. The minibar is not complimentary." },
            new RoomDef { id = "lab", name = "Research Laboratory", cat = "science", w = 2, slots = 2, attr = Attr.Int, prod = "data", rate = 1.4, power = 4,
                cost = C("scrap", 80, "materials", 50), buildSec = 90, tags = T("lab", "science"), likes = T("server", "lab", "edu"), dislikes = T("leisure"),
                mods = M("research.speed", 0.06f), func = "research",
                desc = "Whiteboards, beakers and a sign reading 'DAYS SINCE LAST INCIDENT: 0' that nobody bothers changing." },
            new RoomDef { id = "cloning", name = "Cloning Laboratory", cat = "science", w = 2, slots = 2, attr = Attr.Int, power = 8, cmd = 3, unlock = "gen_4", max = 1,
                cost = C("scrap", 260, "materials", 240, "dna", 80, "circuits", 30), buildSec = 1800, tags = T("lab", "cloning"), likes = T("medical", "lab"),
                func = "clone",
                desc = "Why recruit when you can photocopy? Results may vary. Results may also be Keith." },
            new RoomDef { id = "cyber", name = "Cybernetics Department", cat = "science", w = 2, slots = 2, attr = Attr.Tec, power = 6, cmd = 3, unlock = "cyb_1", max = 1,
                cost = C("scrap", 220, "materials", 180, "circuits", 40), buildSec = 1200, tags = T("lab", "cyber"), likes = T("robotics", "medical"),
                mods = M("craft.speed", 0.05f), func = "cyber",
                desc = "Upgrades people with machinery. Consent forms are available in the usual place, which is missing." },
            new RoomDef { id = "radlab", name = "Radiation Laboratory", cat = "science", w = 2, slots = 2, attr = Attr.Res, power = 5, cmd = 2, unlock = "phy_1", max = 1,
                cost = C("scrap", 150, "materials", 120), buildSec = 480, tags = T("radlab", "hazard", "lab"), likes = T("reactor", "mutation"), dislikes = T("living", "canteen"),
                mods = M("power.supply", 0.05f, "mutate.rare", 0.02f), func = "radlab",
                desc = "Produces glowing sludge on demand. Staff here never need a torch." },
            new RoomDef { id = "breeding", name = "Breeding Chamber", cat = "science", w = 2, slots = 1, attr = Attr.Sur, prod = "biomass", rate = 0.8, power = 4, cmd = 2, unlock = "gen_3", max = 2,
                cost = C("scrap", 160, "materials", 140, "dna", 40), buildSec = 600, tags = T("breeding", "bio"), likes = T("contain", "hydro"),
                func = "breed",
                desc = "Soft lighting, a small speaker playing smooth jazz, and two specimens pretending not to notice each other." },
            new RoomDef { id = "interro", name = "Alien Interrogation", cat = "science", w = 2, slots = 2, attr = Attr.Soc, prod = "data", rate = 1.0, power = 3, cmd = 3, unlock = "con_3", max = 1,
                cost = C("scrap", 200, "materials", 160, "vouchers", 300), buildSec = 900, tags = T("interro", "security"), likes = T("contain", "security"),
                mods = M("prod.dna", 0.10f, "rep.aliens", 0.0f), func = "interro",
                desc = "Two chairs, one lamp and a very small table. Mostly they ask the aliens where they parked." },
            new RoomDef { id = "airesearch", name = "AI Research Centre", cat = "science", w = 2, slots = 2, attr = Attr.Int, prod = "circuits", rate = 0.45, eat = "scrap", eatRate = 1.5, power = 6, cmd = 3, unlock = "ai_1",
                cost = C("scrap", 240, "materials", 200, "data", 120), buildSec = 1500, tags = T("ai", "lab"), likes = T("server", "robotics"),
                mods = M("dave.power", 0.05f), func = "ai",
                desc = "Studying the hostile AI, on the basis that the last time went so well." },
            new RoomDef { id = "server", name = "Server Farm", cat = "science", w = 2, slots = 1, attr = Attr.Tec, prod = "data", rate = 1.1, power = 9, cmd = 2, unlock = "ai_1",
                cost = C("scrap", 180, "materials", 140), buildSec = 600, tags = T("server", "ai"), likes = T("lab", "ai", "water"), dislikes = T("reactor"),
                caps = C("data", 300), mods = M("slots.research", 0.34f),
                desc = "Rows of blinking machines. DAVE calls it 'the lads'." },
            new RoomDef { id = "forbidden", name = "Forbidden Laboratory", cat = "science", w = 3, slots = 2, attr = Attr.Int, power = 10, cmd = 4, unlock = "gen_6", max = 1,
                cost = C("scrap", 500, "materials", 500, "dna", 200, "circuits", 80), buildSec = 7200, tags = T("forbidden", "hazard", "lab"), dislikes = T("living", "canteen", "leisure"),
                mods = M("mutate.rare", 0.06f, "mutate.side", -0.05f, "breed.rare", 0.05f), func = "forbidden",
                desc = "Everything done in here is forbidden, which is why the door has a doormat that says 'WELCOME'." },
            new RoomDef { id = "portal", name = "Portal Chamber", cat = "science", w = 3, slots = 3, attr = Attr.Int, power = 16, cmd = 5, unlock = "phy_5", max = 1,
                cost = C("scrap", 900, "materials", 900, "circuits", 200, "data", 600), buildSec = 21600, tags = T("portal", "hazard"), likes = T("radlab", "server"),
                mods = M("exp.speed", 0.15f), func = "portal",
                desc = "A shimmering gateway to anywhere in the universe. So far: Birmingham." },

            // ------------------------------------------------------------ military facilities
            new RoomDef { id = "security", name = "Security Office", cat = "military", w = 1, slots = 1, attr = Attr.Com, power = 2, security = 12,
                cost = C("scrap", 50, "materials", 30), buildSec = 60, tags = T("security"), likes = T("contain", "armoury"),
                mods = M("contain.security", 6f), func = "security", defence = "guardpost",
                desc = "One desk, nine monitors, eight of them showing the car park that no longer exists." },
            new RoomDef { id = "armoury", name = "Armoury", cat = "military", w = 2, slots = 1, attr = Attr.Com, power = 2, cmd = 2,
                cost = C("scrap", 110, "materials", 90), buildSec = 240, tags = T("armoury", "military"), likes = T("security", "weapons"),
                caps = C("ammo", 160), mods = M("combat.atk", 0.04f), func = "armoury",
                desc = "Weapons, armour and a sign-out sheet last completed by someone called 'Batman'." },
            new RoomDef { id = "weapons", name = "Weapons Workshop", cat = "military", w = 2, slots = 2, attr = Attr.Tec, prod = "ammo", rate = 0.9, eat = "scrap", eatRate = 1.2, power = 5, cmd = 2, unlock = "mil_1",
                cost = C("scrap", 150, "materials", 120), buildSec = 420, tags = T("weapons", "workshop", "military"), likes = T("armoury", "workshop"),
                mods = M("craft.speed", 0.08f), func = "weapons",
                desc = "If it goes bang, it was made here. If it went bang unexpectedly, it was also made here." },
            new RoomDef { id = "training", name = "Combat Training Centre", cat = "military", w = 2, slots = 0, power = 3, cmd = 1,
                cost = C("scrap", 80, "materials", 50), buildSec = 75, tags = T("training", "military"), likes = T("gym", "armoury"),
                mods = M("train.speed", 0.08f, "slots.train", 1f), func = "train",
                desc = "A crash mat, three traffic cones and a cardboard alien with 'HIT ME' written on it." },
            new RoomDef { id = "robotics", name = "Robotics Factory", cat = "military", w = 3, slots = 2, attr = Attr.Tec, power = 8, cmd = 3, unlock = "rob_1", robotCap = 2, max = 2,
                cost = C("scrap", 260, "materials", 220, "circuits", 30), buildSec = 1500, tags = T("robotics", "workshop"), likes = T("ai", "workshop", "hangar"),
                func = "robots",
                desc = "Builds new friends from the parts of old enemies. They only occasionally remember." },
            new RoomDef { id = "hangar", name = "Drone Hangar", cat = "military", w = 2, slots = 1, attr = Attr.Tec, power = 4, cmd = 3, unlock = "rob_2", robotCap = 3,
                cost = C("scrap", 200, "materials", 180, "circuits", 20), buildSec = 900, tags = T("hangar", "robotics"), likes = T("robotics", "defcon"),
                mods = M("exp.scout", 0.06f), defence = "dronebay",
                desc = "Charging docks and a tiny runway. The drones have named themselves, mostly after crisps." },
            new RoomDef { id = "defcon", name = "Defensive Control Centre", cat = "military", w = 2, slots = 2, attr = Attr.Tec, power = 6, cmd = 3, unlock = "mil_3", max = 1,
                cost = C("scrap", 280, "materials", 260, "circuits", 40), buildSec = 1800, tags = T("defcon", "security", "military"), likes = T("security", "command"),
                mods = M("defence.struct", 0.12f, "slots.defence", 1f), func = "defcon",
                desc = "One enormous red button, kept under a tea cosy for safety." },
            new RoomDef { id = "exphq", name = "Expedition Headquarters", cat = "military", w = 2, slots = 1, attr = Attr.Sur, power = 2, max = 1,
                cost = C("scrap", 70, "materials", 40), buildSec = 60, tags = T("exphq", "military"), likes = T("armoury", "garage"),
                mods = M("slots.exp", 0.5f, "exp.loot", 0.03f), func = "expedition",
                desc = "A wall map covered in pins, string and a note reading 'HERE BE PENSIONERS'." },
            new RoomDef { id = "garage", name = "Vehicle Workshop", cat = "military", w = 3, slots = 2, attr = Attr.Tec, power = 4, cmd = 3, unlock = "exp_2", max = 1,
                cost = C("scrap", 300, "materials", 240), buildSec = 1500, tags = T("garage", "workshop"), likes = T("exphq", "workshop"),
                mods = M("exp.speed", 0.08f, "exp.loot", 0.05f),
                desc = "Home of the expedition van, 'Susan'. Susan has seen things." },
            new RoomDef { id = "ufo", name = "UFO Hangar", cat = "military", w = 3, slots = 2, attr = Attr.Tec, power = 12, cmd = 5, unlock = "xt_3", max = 1,
                cost = C("scrap", 800, "materials", 800, "circuits", 160, "dna", 150), buildSec = 18000, tags = T("ufo", "hangar"), likes = T("portal", "garage"),
                mods = M("exp.speed", 0.20f, "exp.safety", 0.08f), func = "ufo",
                desc = "We have one. It's second-hand, the indicator doesn't work and it pulls to the left in hyperspace." },
            new RoomDef { id = "hacking", name = "Hacking Department", cat = "military", w = 2, slots = 2, attr = Attr.Int, prod = "circuits", rate = 0.3, power = 6, cmd = 3, unlock = "ai_2", max = 1,
                cost = C("scrap", 220, "materials", 180, "data", 150), buildSec = 1200, tags = T("hacking", "ai"), likes = T("server", "comms"),
                mods = M("combat.hack", 0.10f, "ai.sabotage", -0.12f), func = "hacking", defence = "ecm",
                desc = "Three people in hoodies typing extremely fast. One of them is just writing a novel." },
            new RoomDef { id = "checkpoint", name = "Defensive Checkpoint", cat = "military", w = 1, slots = 0, power = 1, cmd = 1,
                cost = C("scrap", 60, "materials", 40), buildSec = 60, tags = T("checkpoint", "security", "defence"), likes = T("security", "turret"),
                defence = "barricade",
                desc = "A reinforced door, a barrier arm and a clipboard. Enemies must sign in before attacking." },
            new RoomDef { id = "turret", name = "Turret Emplacement", cat = "military", w = 1, slots = 0, power = 4, cmd = 2, unlock = "mil_1",
                cost = C("scrap", 120, "materials", 90, "ammo", 30), buildSec = 300, tags = T("turret", "defence"), likes = T("checkpoint", "defcon", "armoury"),
                defence = "turret",
                desc = "Fully automated. Mostly accurate. Has been asked several times to stop tracking the tea trolley." },
            new RoomDef { id = "laser", name = "Laser Barrier", cat = "military", w = 1, slots = 0, power = 7, cmd = 3, unlock = "mil_4",
                cost = C("scrap", 200, "materials", 180, "circuits", 40), buildSec = 1200, tags = T("laser", "defence"), likes = T("reactor", "defcon"),
                defence = "laser",
                desc = "A lattice of beams that will slice anything. The cleaning staff have filed several objections." },
            new RoomDef { id = "shieldgen", name = "Shield Generator", cat = "military", w = 2, slots = 1, attr = Attr.Tec, power = 12, cmd = 4, unlock = "xt_2", max = 2,
                cost = C("scrap", 400, "materials", 380, "circuits", 100), buildSec = 5400, tags = T("shield", "defence"), likes = T("reactor", "defcon"),
                defence = "shield",
                desc = "Reverse-engineered from alien technology. It works; we simply could not tell you why." },
            new RoomDef { id = "traps", name = "Trap Corridor", cat = "military", w = 1, slots = 0, power = 1, cmd = 2, unlock = "mil_2",
                cost = C("scrap", 90, "materials", 60), buildSec = 180, tags = T("traps", "defence"), likes = T("checkpoint"),
                defence = "traps",
                desc = "Trapdoors, tripwires and one rake. The rake has the highest kill count." },

            // ------------------------------------------------------------ lifestyle and morale
            new RoomDef { id = "canteen", name = "Staff Canteen", cat = "life", w = 2, slots = 1, attr = Attr.Soc, prod = "vouchers", rate = 0.3, power = 2, morale = 5,
                cost = C("scrap", 60, "materials", 30), buildSec = 60, tags = T("canteen", "leisure"), likes = T("living", "foodproc", "hydro"), dislikes = T("waste", "contain"),
                mods = M("upkeep.food", -0.04f),
                desc = "Today's special is the same as yesterday's special. It is not special." },
            new RoomDef { id = "pub", name = "Bunker Pub", cat = "life", w = 2, slots = 1, attr = Attr.Soc, prod = "vouchers", rate = 0.45, power = 2, morale = 8, cmd = 2,
                cost = C("scrap", 120, "materials", 90), buildSec = 300, tags = T("pub", "leisure"), likes = T("living", "leisure"), max = 2,
                mods = M("rel.speed", 0.25f),
                desc = "'The Blast Radius'. Quiz night is on Thursdays; the answer is usually 'the apocalypse'." },
            new RoomDef { id = "gym", name = "Gym", cat = "life", w = 2, slots = 0, power = 2, morale = 3, cmd = 2,
                cost = C("scrap", 100, "materials", 70), buildSec = 240, tags = T("gym", "leisure"), likes = T("training", "living"), max = 1,
                mods = M("train.speed", 0.06f, "heal.speed", 0.05f), func = "gym",
                desc = "A treadmill, some weights and a motivational poster of a cat that did not survive." },
            new RoomDef { id = "cinema", name = "Entertainment Centre", cat = "life", w = 2, slots = 0, power = 3, morale = 7, cmd = 2,
                cost = C("scrap", 130, "materials", 100), buildSec = 360, tags = T("leisure", "cinema"), likes = T("living", "pub"), max = 1,
                mods = M("contain.calm", 0.10f),
                desc = "The only surviving film is a corporate fire-safety video. Everyone knows all the words." },
            new RoomDef { id = "arcade", name = "Arcade", cat = "life", w = 2, slots = 0, power = 4, morale = 5, cmd = 3,
                cost = C("scrap", 160, "materials", 120, "circuits", 10), buildSec = 600, tags = T("leisure", "arcade"), likes = T("living", "server"), max = 1,
                mods = M("xp.human", 0.03f),
                desc = "Four cabinets, one of which contains a small trapped AI that just wants to play Pong." },
            new RoomDef { id = "nightclub", name = "Alien Nightclub", cat = "life", w = 3, slots = 1, attr = Attr.Soc, prod = "vouchers", rate = 0.8, power = 6, morale = 6, cmd = 4, unlock = "con_4", max = 1,
                cost = C("scrap", 350, "materials", 300, "vouchers", 500), buildSec = 3600, tags = T("leisure", "nightclub"), likes = T("contain", "pub"),
                mods = M("contain.calm", 0.20f, "xp.alien", 0.05f),
                desc = "'Club Tentacle'. Strict door policy: no shoes, no shirt, no problem, you're an alien." },
            new RoomDef { id = "edu", name = "Education Centre", cat = "life", w = 2, slots = 1, attr = Attr.Int, prod = "data", rate = 0.5, power = 2, cmd = 2,
                cost = C("scrap", 120, "materials", 100), buildSec = 300, tags = T("edu", "science"), likes = T("lab", "living"), max = 1,
                mods = M("xp.human", 0.06f), func = "edu",
                desc = "Evening classes include 'Buttons: Which Ones Not To Press' and 'Keith: An Introduction'." },
            new RoomDef { id = "toilet", name = "Executive Toilet", cat = "life", w = 1, slots = 0, power = 1, morale = 4, cmd = 2, max = 1,
                cost = C("scrap", 90, "materials", 90, "vouchers", 400), buildSec = 300, tags = T("toilet", "admin"), likes = T("command"),
                mods = M("prod.vouchers", 0.06f),
                desc = "Gold taps, heated seat, three-ply. Access is by keycard and withering stare." },
            new RoomDef { id = "complaints", name = "Staff Complaints Department", cat = "life", w = 1, slots = 1, attr = Attr.Soc, power = 1, morale = 2, cmd = 2, max = 1,
                cost = C("scrap", 70, "materials", 50), buildSec = 180, tags = T("complaints", "admin"), likes = T("command"),
                mods = M("morale.floor", 6f, "rel.conflict", -0.25f),
                desc = "A hatch, a bell and a shredder. The shredder is directly connected to the hatch." },
            new RoomDef { id = "giftshop", name = "Gift Shop", cat = "life", w = 2, slots = 1, attr = Attr.Soc, prod = "vouchers", rate = 0.65, power = 2, cmd = 3, max = 1,
                cost = C("scrap", 180, "materials", 140), buildSec = 900, tags = T("giftshop", "leisure"), likes = T("contain", "comms"),
                mods = M("trade.rate", 0.08f),
                desc = "'I Survived The Apocalypse And All I Got Was Radiation Poisoning' mugs. Exit through here, legally." },
            new RoomDef { id = "corridor", name = "Corridor", cat = "infra", w = 1, slots = 0, power = 0,
                cost = C("scrap", 10), buildSec = 8, tags = T("corridor"),
                desc = "Connects rooms. Contains one flickering light and a pot plant that has outlived three directors." },
        };

        public static readonly List<RoomSpec> Specs = new List<RoomSpec>
        {
            new RoomSpec { id = "bunks", room = "quarters", name = "Triple Bunks", desc = "+2 beds per level. Snoring is now a team activity.", mods = M("pop.cap", 2f, "morale", -1f) },
            new RoomSpec { id = "suites", room = "quarters", name = "Private Suites", desc = "+4 morale. Each resident gets a door. A whole door.", mods = M("morale", 4f) },
            new RoomSpec { id = "safeish", room = "reactor", name = "Safe-ish Mode", desc = "+10% power, and faults in this reactor are far rarer.", prodMult = 1.10f, mods = M("reactor.fault", -0.5f) },
            new RoomSpec { id = "overclock", room = "reactor", name = "Overclocked", desc = "+45% power. The hum is now more of a scream.", prodMult = 1.45f, mods = M("reactor.fault", 0.6f, "morale", -2f) },
            new RoomSpec { id = "potatoes", room = "hydro", name = "Potato Monoculture", desc = "+30% food. Morale −1: it is always potatoes.", prodMult = 1.30f, mods = M("morale", -1f) },
            new RoomSpec { id = "mushrooms", room = "hydro", name = "Suspicious Mushrooms", desc = "−15% food but adds biomass and +3 morale. Nobody asks why.", prodMult = 0.85f, mods = M("morale", 3f, "flat.biomass", 0.6f) },
            new RoomSpec { id = "recycling", room = "waste", name = "Aggressive Recycling", desc = "+60% scrap from the bins.", prodMult = 1.6f },
            new RoomSpec { id = "compost", room = "waste", name = "Compost Heap", desc = "Scrap −30%, but the heap produces biomass.", prodMult = 0.7f, mods = M("flat.biomass", 0.8f) },
            new RoomSpec { id = "precision", room = "genelab", name = "Precision Genetics", desc = "Side effects are 35% less likely. Rare outcomes are too.", mods = M("mutate.side", -0.035f, "mutate.rare", -0.01f) },
            new RoomSpec { id = "chaos", room = "genelab", name = "Chaos Theory", desc = "Rare outcomes far more likely. So is everything else.", mods = M("mutate.rare", 0.04f, "mutate.side", 0.04f) },
            new RoomSpec { id = "spa", room = "contain", name = "Enrichment Spa", desc = "Specimens are calmer and gain XP while contained. −5 security.", mods = M("contain.calm", 0.15f, "xp.alien", 0.04f, "contain.security", -5f) },
            new RoomSpec { id = "supermax", room = "contain", name = "Supermax Wing", desc = "+15 security. Specimens are noticeably grumpier.", mods = M("contain.security", 15f, "contain.calm", -0.08f) },
        };

        static Dictionary<string, RoomDef> byId;
        static Dictionary<string, RoomSpec> specById;
        static Dictionary<string, ResDef> resById;

        public static RoomDef Get(string id)
        {
            if (byId == null)
            {
                var d = new Dictionary<string, RoomDef>();
                foreach (var r in Rooms) d[r.id] = r;
                byId = d;
            }
            RoomDef def;
            return id != null && byId.TryGetValue(id, out def) ? def : null;
        }

        public static RoomSpec Spec(string id)
        {
            if (specById == null)
            {
                var d = new Dictionary<string, RoomSpec>();
                foreach (var r in Specs) d[r.id] = r;
                specById = d;
            }
            RoomSpec s;
            return !string.IsNullOrEmpty(id) && specById.TryGetValue(id, out s) ? s : null;
        }

        public static ResDef Res(string id)
        {
            if (resById == null)
            {
                var d = new Dictionary<string, ResDef>();
                foreach (var r in Resources) d[r.id] = r;
                resById = d;
            }
            ResDef s;
            return id != null && resById.TryGetValue(id, out s) ? s : null;
        }

        /// <summary>Human-facing name of a resource OR stock item id.</summary>
        public static string ResName(string id)
        {
            var r = Res(id);
            if (r != null) return r.name;
            var c = GeneData.Catalyst(id);
            if (c != null) return c.name;
            var s = ItemData.Supply(id);
            return s != null ? s.name : id;
        }
    }
}
