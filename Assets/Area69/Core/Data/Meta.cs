using System.Collections.Generic;

namespace Area69
{
    public sealed class DaveModuleDef
    {
        public string id, name, desc, feat = "";   // feat: research feat required ("" | dave2 | dave3)
        public string unlock = "";                 // research id shown in the tech tree (informational)
        public int cmd = 1;
        public Dictionary<string, double> cost = new Dictionary<string, double>();
        public Dictionary<string, float> mods = new Dictionary<string, float>();
    }

    public sealed class ObjectiveDef
    {
        public string id, text, stat, needs = "";  // needs: "" | "room:<id>" | "feat:<id>" | "day:<n>"
        public int target;
        public Dictionary<string, double> reward = new Dictionary<string, double>();
        public string stock = "";                  // optional stock item reward
    }

    public sealed class WeeklyDef
    {
        public string id, name, desc, stat, stock = "";
        public int target;
        public Dictionary<string, float> mods = new Dictionary<string, float>();
        public Dictionary<string, double> reward = new Dictionary<string, double>();
    }

    public sealed class CalendarDef
    {
        public Dictionary<string, double> res = new Dictionary<string, double>();
        public string stock = "";
        public int stockN = 1;
        public string special = "";                // "" | "item:<rarity>" | "specimen:<rarity>"
        public string line = "";                   // DAVE's comment
    }

    public sealed class AchievementDef
    {
        public string id, name, desc, stat;
        public double target;
        public int vouchers;
    }

    public sealed class ProductDef
    {
        public string id, storeId, name, desc, priceHint, kind;   // kind: supporter | theme | cosmetic
        public string[] grants = new string[0];                    // entitlement ids granted
    }

    public sealed class ThemeDef
    {
        public string id, name, product;           // product "" = free
        public string wall, wallDark, trim, floor, light, rock, accent;
    }

    public static class MetaData
    {
        static Dictionary<string, double> C(params object[] kv)
        {
            var d = new Dictionary<string, double>();
            for (int i = 0; i + 1 < kv.Length; i += 2) d[(string)kv[i]] = System.Convert.ToDouble(kv[i + 1]);
            return d;
        }

        public static readonly List<DaveModuleDef> DaveModules = new List<DaveModuleDef>
        {
            new DaveModuleDef { id = "autocollect", name = "Collection Subroutine", cmd = 2, cost = C("data", 60, "vouchers", 200),
                desc = "DAVE collects production crates for you. He will mention this." , mods = RoomData.M("auto.collect", 1f) },
            new DaveModuleDef { id = "forecast", name = "Threat Forecasting", cmd = 2, cost = C("data", 120),
                desc = "Reveals the exact composition and weaknesses of the next Extinction Event.", mods = RoomData.M("auto.forecast", 1f) },
            new DaveModuleDef { id = "hr", name = "Human Resources Module", cmd = 2, cost = C("data", 100, "vouchers", 300),
                desc = "Idle staff are assigned to the best free post automatically. Complaints are routed to a bin.", mods = RoomData.M("auto.assign", 1f) },
            new DaveModuleDef { id = "nightshift", name = "Night Shift Protocol", cmd = 2, cost = C("data", 200, "circuits", 10),
                desc = "+4 hours of offline production.", mods = RoomData.M("offline.hours", 4f) },
            new DaveModuleDef { id = "standing", name = "Standing Orders", cmd = 3, feat = "dave2", unlock = "ai_3", cost = C("data", 300, "circuits", 30),
                desc = "One-tap 'Send Again' for returning expeditions, and finished training repeats while resources last.", mods = RoomData.M("auto.repeat", 1f) },
            new DaveModuleDef { id = "autorepair", name = "Maintenance Scheduling", cmd = 3, feat = "dave2", unlock = "ai_3", cost = C("data", 300, "circuits", 30),
                desc = "Damaged rooms start their own repairs when materials allow.", mods = RoomData.M("auto.repair", 1f) },
            new DaveModuleDef { id = "overtime", name = "Unpaid Overtime Algorithm", cmd = 3, feat = "dave2", unlock = "ai_3", cost = C("data", 400, "circuits", 40),
                desc = "Unstaffed production rooms tick over at 25%. DAVE describes this as 'initiative'.", mods = RoomData.M("auto.floor", 0.25f) },
            new DaveModuleDef { id = "personality", name = "Personality Upgrade", cmd = 3, feat = "dave2", unlock = "ai_3", cost = C("data", 250, "vouchers", 800),
                desc = "+2 facility morale. DAVE now does impressions. They are all of himself.", mods = RoomData.M("morale", 2f) },
            new DaveModuleDef { id = "autopilot", name = "Research Autopilot", cmd = 4, feat = "dave3", unlock = "ai_4", cost = C("data", 700, "circuits", 80),
                desc = "When research finishes, DAVE starts the next affordable project in the same field.", mods = RoomData.M("auto.research", 1f) },
            new DaveModuleDef { id = "sentry", name = "Automated Sentry Logic", cmd = 4, feat = "dave3", unlock = "ai_4", cost = C("data", 700, "circuits", 100),
                desc = "Defence structures are 15% stronger.", mods = RoomData.M("defence.struct", 0.15f) },
            new DaveModuleDef { id = "deepsleep", name = "Deep Sleep Simulation", cmd = 4, feat = "dave3", unlock = "ai_4", cost = C("data", 900, "circuits", 120),
                desc = "+8 hours of offline production. Go on holiday. DAVE's got this. Probably.", mods = RoomData.M("offline.hours", 8f) },
        };

        static ObjectiveDef O(string id, string text, string stat, int target, string needs, string stock, params object[] reward)
        {
            return new ObjectiveDef { id = id, text = text, stat = stat, target = target, needs = needs, stock = stock, reward = C(reward) };
        }

        public static readonly List<ObjectiveDef> Objectives = new List<ObjectiveDef>
        {
            O("exp2", "Complete 2 expeditions", "exp.done", 2, "room:exphq", "", "vouchers", 150, "materials", 60),
            O("exp4", "Complete 4 expeditions", "exp.done", 4, "day:5", "net", "vouchers", 300, "dna", 30),
            O("mutate1", "Conduct a mutation", "mutations", 1, "room:genelab", "", "dna", 25, "vouchers", 100),
            O("mutate3", "Conduct 3 mutations", "mutations", 3, "day:4", "goo", "dna", 50),
            O("newgene", "Discover a new mutation", "newgenes", 1, "room:genelab", "", "data", 60, "dna", 20),
            O("train1", "Complete a training course", "train.done", 1, "room:training", "", "vouchers", 120, "food", 60),
            O("levelup", "Level up 2 members of staff", "levelups.human", 2, "", "", "vouchers", 150, "data", 30),
            O("alienlvl", "Level up a specimen", "levelups.alien", 1, "room:contain", "treat", "dna", 20),
            O("repair", "Repair damaged equipment", "repairs", 1, "day:3", "", "materials", 80, "scrap", 60),
            O("research", "Complete a research project", "research.done", 1, "room:lab", "", "data", 80, "vouchers", 100),
            O("capture", "Capture a specimen", "captures", 1, "room:contain", "", "dna", 40, "biomass", 40),
            O("food", "Produce 400 food", "produced.food", 400, "", "", "vouchers", 120, "water", 80),
            O("scrap", "Produce 300 materials", "produced.materials", 300, "", "", "vouchers", 140),
            O("patrol", "Defeat a hostile patrol", "patrols.won", 1, "room:security", "", "ammo", 20, "vouchers", 150, "scrap", 80),
            O("battles", "Win 3 battles", "battles.won", 3, "day:3", "", "vouchers", 250, "medicine", 15),
            O("crates", "Collect 10 production crates", "crates", 10, "", "", "vouchers", 100, "materials", 40),
            O("build", "Build or upgrade 2 rooms", "built", 2, "", "", "materials", 100, "vouchers", 100),
            O("dig", "Excavate 3 cells", "dug", 3, "", "", "scrap", 100, "materials", 50),
            O("craft", "Craft an item", "crafted", 1, "room:workshop", "", "scrap", 80, "vouchers", 100),
            O("breed", "Hatch an offspring", "bred", 1, "room:breeding", "stabiliser", "dna", 60),
            O("incident", "Resolve 2 incidents", "incidents.resolved", 2, "day:2", "", "vouchers", 150, "data", 40),
            O("trade", "Complete a trade", "trades", 1, "room:comms", "", "vouchers", 100, "food", 50),
        };

        public static readonly List<WeeklyDef> Weeklies = new List<WeeklyDef>
        {
            new WeeklyDef { id = "migration", name = "Unusual Alien Migration", stat = "captures", target = 8, stock = "goo", reward = C("dna", 150, "vouchers", 500),
                desc = "Herds of specimens are crossing the wasteland. Sightings on expeditions are far more common.", mods = RoomData.M("exp.specimen", 0.5f) },
            new WeeklyDef { id = "incursion", name = "AI Incursion", stat = "battles.won", target = 20, stock = "cyberkit", reward = C("circuits", 60, "vouchers", 500),
                desc = "OPTIMA patrols are everywhere. Fights are harder; machines drop 50% more circuitry.", mods = RoomData.M("exp.circuits", 0.5f, "enemy.level", 1f) },
            new WeeklyDef { id = "outbreak", name = "Rare Specimen Outbreak", stat = "exp.done", target = 25, stock = "net", reward = C("dna", 120, "biomass", 150),
                desc = "Something has disturbed the rarer species. Uncommon and rare specimens appear twice as often.", mods = RoomData.M("exp.rare", 1f) },
            new WeeklyDef { id = "radstorm", name = "Radioactive Storm", stat = "mutations", target = 20, stock = "sludge", reward = C("dna", 100, "data", 150),
                desc = "A glowing storm sits over the county. Reactors run 15% hot, radiation hazards are worse, and mutations get… creative.", mods = RoomData.M("power.supply", 0.15f, "mutate.rare", 0.04f, "hazard.rad", 0.4f) },
            new WeeklyDef { id = "debris", name = "Mothership Debris Shower", stat = "exp.done", target = 22, stock = "voidshard", reward = C("circuits", 50, "dna", 100),
                desc = "Bits of mothership are falling off. Every expedition brings back extra DNA and circuitry.", mods = RoomData.M("exp.dna", 0.4f, "exp.circuits", 0.3f) },
            new WeeklyDef { id = "instability", name = "Genetic Instability Week", stat = "newgenes", target = 10, stock = "stabiliser", reward = C("dna", 150, "data", 100),
                desc = "Every genome in the building is twitchy. Rare outcomes and side effects are both more likely.", mods = RoomData.M("mutate.rare", 0.05f, "mutate.side", 0.05f) },
            new WeeklyDef { id = "rebellion", name = "Robot Rebellion", stat = "patrols.won", target = 12, stock = "repairkit", reward = C("circuits", 70, "scrap", 400),
                desc = "The appliances are restless again. Your robots glitch more, but hostile machines are everywhere and full of parts.", mods = RoomData.M("robot.glitch", 0.5f, "exp.circuits", 0.3f) },
            new WeeklyDef { id = "rivalry", name = "Rival Facility Competition", stat = "produced.data", target = 9000, stock = "manual", reward = C("vouchers", 1000, "materials", 300),
                desc = "Government Bunker 12 has challenged us to a research-off. Losing is not an option. They have a pool.", mods = RoomData.M("prod.data", 0.15f) },
            new WeeklyDef { id = "science", name = "National Science Week", stat = "research.done", target = 8, stock = "brainjuice", reward = C("data", 300, "vouchers", 400),
                desc = "Nobody cancelled this either. Research is 20% faster all week.", mods = RoomData.M("research.speed", 0.20f) },
        };

        static CalendarDef Cal(string line, string stock, int stockN, string special, params object[] res)
        {
            return new CalendarDef { line = line, stock = stock, stockN = stockN, special = special, res = C(res) };
        }

        /// <summary>Cumulative 28-step reward track. It never resets; after step 28 it loops with bigger numbers.</summary>
        public static readonly List<CalendarDef> Calendar = new List<CalendarDef>
        {
            Cal("Welcome back. I've taken the liberty of finding some scrap. It was in your office.", "", 0, "", "scrap", 80, "materials", 50),
            Cal("Research data. I've removed the doodles.", "", 0, "", "data", 60),
            Cal("Alien DNA. Collected politely.", "", 0, "", "dna", 40),
            Cal("Expedition supplies. Mostly sandwiches.", "net", 1, "", "food", 120, "water", 120),
            Cal("A catalyst. Do not drink it. That's not a joke, that's an instruction.", "limbs", 1, "", "dna", 20),
            Cal("Vouchers! The government remains unaware it no longer exists.", "", 0, "", "vouchers", 400),
            Cal("One week. Here is something from the cupboard we don't talk about.", "goo", 1, "item:1", "dna", 60),
            Cal("Construction materials, fresh from the bit of the facility we weren't using.", "", 0, "", "materials", 150, "scrap", 100),
            Cal("Biomass. Still warm.", "treat", 1, "", "biomass", 100),
            Cal("Research data. Peer reviewed by me. Excellent work, me.", "", 0, "", "data", 120),
            Cal("Medicine. Plasters, mainly. Some of them unused.", "", 0, "", "medicine", 30, "water", 100),
            Cal("A serum. It calms unstable genomes and, I have found, unstable directors.", "stabiliser", 1, "", "dna", 40),
            Cal("Circuitry. A toaster gave its life for this.", "", 0, "", "circuits", 20, "scrap", 120),
            Cal("Two weeks! I've arranged a small surprise in containment.", "eyedrops", 1, "specimen:1", "dna", 80),
            Cal("Vouchers. Please stop spending them on the Executive Toilet.", "", 0, "", "vouchers", 600),
            Cal("Expedition supplies. I've packed spare socks.", "net", 2, "", "food", 200, "medicine", 20),
            Cal("Catalyst day. I've stopped asking where these come from.", "protein", 1, "", "biomass", 80),
            Cal("Research data, and a training manual. It has pictures.", "manual", 1, "", "data", 150),
            Cal("Ammunition. For negotiations.", "", 0, "", "ammo", 40, "materials", 120),
            Cal("Alien DNA, in bulk. Do not ask how bulk.", "", 0, "", "dna", 120),
            Cal("Three weeks. I've requisitioned something good from the Armoury.", "goo", 1, "item:2", "vouchers", 500),
            Cal("Materials. The east wing wasn't load-bearing. I checked afterwards.", "", 0, "", "materials", 250, "scrap", 200),
            Cal("A repair kit, in anticipation of your next decision.", "repairkit", 1, "", "materials", 100),
            Cal("Circuitry. The smart fridge had it coming.", "", 0, "", "circuits", 35),
            Cal("Research data. Some of it is even correct.", "brainjuice", 1, "", "data", 200),
            Cal("Biomass and treats. The specimens send their regards. And a list of demands.", "treat", 2, "", "biomass", 200),
            Cal("Vouchers. An obscene number of vouchers.", "", 0, "", "vouchers", 1000),
            Cal("Four weeks. I'm almost proud. Here's something rare — I've named it, sorry.", "voidshard", 1, "specimen:2", "dna", 150, "circuits", 30),
        };

        static AchievementDef Ac(string id, string name, string stat, double target, int vouchers, string desc)
        {
            return new AchievementDef { id = id, name = name, stat = stat, target = target, vouchers = vouchers, desc = desc };
        }

        public static readonly List<AchievementDef> Achievements = new List<AchievementDef>
        {
            Ac("first_mut", "Playing God (Badly)", "mutations", 1, 100, "Conduct your first mutation."),
            Ac("mut_25", "Mad Scientist", "mutations", 25, 500, "Conduct 25 mutations."),
            Ac("mut_100", "Ethics Committee Dissolved", "mutations", 100, 2000, "Conduct 100 mutations."),
            Ac("genes_20", "Gene Collector", "genes.known", 20, 500, "Discover 20 different gene variants."),
            Ac("genes_60", "The Whole Genome", "genes.known", 60, 3000, "Discover 60 different gene variants."),
            Ac("species_5", "Small Zoo", "species.known", 5, 300, "Obtain 5 different species."),
            Ac("species_15", "Unlicensed Safari Park", "species.known", 15, 1500, "Obtain 15 different species."),
            Ac("species_all", "Full House", "species.known", 26, 6000, "Obtain every species."),
            Ac("hybrid_1", "It's Got Your Eyes", "hybrids.known", 1, 400, "Breed your first hybrid."),
            Ac("hybrid_10", "Unholy Menagerie", "hybrids.known", 10, 2500, "Breed 10 different hybrids."),
            Ac("synergy_5", "Greater Than The Sum", "synergies.known", 5, 1000, "Discover 5 genetic synergies."),
            Ac("exp_10", "Day Tripper", "exp.done", 10, 300, "Complete 10 expeditions."),
            Ac("exp_100", "Seasoned Wanderer", "exp.done", 100, 3000, "Complete 100 expeditions."),
            Ac("ext_1", "Still Here", "extinctions.won", 1, 500, "Survive an Extinction Event."),
            Ac("ext_5", "Hard To Kill", "extinctions.won", 5, 3000, "Survive 5 Extinction Events."),
            Ac("ext_15", "Extinction Proof", "extinctions.won", 15, 10000, "Survive 15 Extinction Events."),
            Ac("day_30", "A Month Underground", "day", 30, 1500, "Reach survival day 30."),
            Ac("day_100", "Centurion", "day", 100, 10000, "Reach survival day 100."),
            Ac("rooms_15", "Expanding Operation", "rooms", 15, 500, "Have 15 rooms."),
            Ac("rooms_40", "Sprawling Complex", "rooms", 40, 4000, "Have 40 rooms."),
            Ac("depth_8", "Deep Thinker", "depth", 8, 1000, "Excavate down to level 8."),
            Ac("depth_14", "Hello Down There", "depth", 14, 5000, "Excavate down to level 14."),
            Ac("pop_12", "Skeleton Crew No More", "population", 12, 500, "House 12 survivors."),
            Ac("pop_30", "A Small Town", "population", 30, 4000, "House 30 survivors."),
            Ac("robots_5", "Second-Hand Army", "robots", 5, 1500, "Own 5 robots."),
            Ac("research_20", "Well Read", "research.done", 20, 1500, "Complete 20 research projects."),
            Ac("research_all", "Know-It-All", "research.done", ResearchData.All.Count, 10000, "Complete every research project."),   // target follows the tree
            Ac("kills_200", "Pest Control", "kills", 200, 2000, "Defeat 200 enemies."),
            Ac("incidents_25", "Incident Prone", "incidents.resolved", 25, 800, "Resolve 25 incidents."),
            Ac("love", "Office Romance", "romances", 1, 300, "Two members of staff fall in love. HR has been informed."),
            Ac("keith", "Keith Did A Thing", "keith.level", 10, 1000, "Get Keith to level 10. Intelligence remains unchanged."),
        };

        public static readonly List<ProductDef> Products = new List<ProductDef>
        {
            new ProductDef { id = "supporter", storeId = "area69_supporter", name = "AREA 69 Supporter Edition", priceHint = "£5.99", kind = "supporter",
                desc = "Removes all interstitial adverts, forever. Unlocks the Luxury Executive Bunker theme, gold-foil share cards, the Supporter lanyard and two extra facility save slots. Funds more irresponsible science.",
                grants = new[] { "noads", "theme:executive", "card:gold", "slots:2", "badge:supporter" } },
            new ProductDef { id = "theme_retro", storeId = "area69_theme_retro", name = "Retro Government Laboratory", priceHint = "£1.99", kind = "theme", desc = "Avocado walls, teak trim, beige terminals. 1974 never ended down here.", grants = new[] { "theme:retro" } },
            new ProductDef { id = "theme_disco", storeId = "area69_theme_disco", name = "Alien Disco", priceHint = "£1.99", kind = "theme", desc = "Purple, pink and far too many lights.", grants = new[] { "theme:disco" } },
            new ProductDef { id = "theme_military", storeId = "area69_theme_military", name = "Military Installation", priceHint = "£1.99", kind = "theme", desc = "Olive drab, stencilled lettering, everything at right angles.", grants = new[] { "theme:military" } },
            new ProductDef { id = "theme_nuclear", storeId = "area69_theme_nuclear", name = "Abandoned Nuclear Facility", priceHint = "£1.99", kind = "theme", desc = "Rust, hazard stripes and a gentle green glow.", grants = new[] { "theme:nuclear" } },
            new ProductDef { id = "theme_corporate", storeId = "area69_theme_corporate", name = "Corporate Apocalypse", priceHint = "£1.99", kind = "theme", desc = "Grey carpet tiles, motivational posters, a ping-pong table nobody uses.", grants = new[] { "theme:corporate" } },
            new ProductDef { id = "theme_circus", storeId = "area69_theme_circus", name = "Mutant Circus", priceHint = "£1.99", kind = "theme", desc = "Red and yellow stripes. Step right up.", grants = new[] { "theme:circus" } },
            new ProductDef { id = "theme_cyber", storeId = "area69_theme_cyber", name = "Cybernetic Nightmare", priceHint = "£1.99", kind = "theme", desc = "Black chrome and neon. Everything hums.", grants = new[] { "theme:cyber" } },
            new ProductDef { id = "cos_labcoats", storeId = "area69_cos_labcoats", name = "Lab Coat Collection", priceHint = "£0.99", kind = "cosmetic", desc = "Six extra staff outfits, including 'Tweed' and 'Suspiciously Clean'.", grants = new[] { "outfits:labcoats" } },
            new ProductDef { id = "cos_specimen", storeId = "area69_cos_specimen", name = "Specimen Accessories", priceHint = "£0.99", kind = "cosmetic", desc = "Party hats, monocles and tiny scarves for your specimens. Purely cosmetic. Entirely necessary.", grants = new[] { "accessories:specimen" } },
        };

        public static readonly List<ThemeDef> Themes = new List<ThemeDef>
        {
            new ThemeDef { id = "default", name = "Standard Issue", product = "", wall = "#3b4a54", wallDark = "#26323a", trim = "#e9b44c", floor = "#1c2429", light = "#c8ffb0", rock = "#3a2f2a", accent = "#9be564" },
            new ThemeDef { id = "executive", name = "Luxury Executive Bunker", product = "supporter", wall = "#4a2c2a", wallDark = "#2e1a19", trim = "#e8c36a", floor = "#1f1413", light = "#ffe9b0", rock = "#33241f", accent = "#e8c36a" },
            new ThemeDef { id = "retro", name = "Retro Government Laboratory", product = "theme_retro", wall = "#7a8450", wallDark = "#4f5732", trim = "#d98e3f", floor = "#3a3423", light = "#fff2c2", rock = "#3b3126", accent = "#e2b65b" },
            new ThemeDef { id = "disco", name = "Alien Disco", product = "theme_disco", wall = "#4b2a6b", wallDark = "#2c1742", trim = "#ff5fd2", floor = "#190d27", light = "#8bf9ff", rock = "#2a1b33", accent = "#ff5fd2" },
            new ThemeDef { id = "military", name = "Military Installation", product = "theme_military", wall = "#4d5a3c", wallDark = "#313a26", trim = "#c9c48a", floor = "#1f2417", light = "#eaf0c0", rock = "#332e22", accent = "#c9c48a" },
            new ThemeDef { id = "nuclear", name = "Abandoned Nuclear Facility", product = "theme_nuclear", wall = "#5a4632", wallDark = "#38291c", trim = "#f2c11d", floor = "#1e1710", light = "#b6ff3b", rock = "#2e251c", accent = "#b6ff3b" },
            new ThemeDef { id = "corporate", name = "Corporate Apocalypse", product = "theme_corporate", wall = "#59626b", wallDark = "#3a4148", trim = "#5aa9e6", floor = "#22272c", light = "#f1f6ff", rock = "#33312f", accent = "#5aa9e6" },
            new ThemeDef { id = "circus", name = "Mutant Circus", product = "theme_circus", wall = "#8a2d2d", wallDark = "#571a1a", trim = "#ffd23f", floor = "#2a1010", light = "#fff3c4", rock = "#35221f", accent = "#ffd23f" },
            new ThemeDef { id = "cyber", name = "Cybernetic Nightmare", product = "theme_cyber", wall = "#1c2233", wallDark = "#0f1320", trim = "#00f0ff", floor = "#070a12", light = "#ff3df2", rock = "#191a24", accent = "#00f0ff" },
        };

        static Dictionary<string, DaveModuleDef> moduleById;
        static Dictionary<string, ObjectiveDef> objById;
        static Dictionary<string, WeeklyDef> weeklyById;
        static Dictionary<string, ProductDef> productById;
        static Dictionary<string, ThemeDef> themeById;

        public static DaveModuleDef Module(string id)
        {
            if (moduleById == null) { var d = new Dictionary<string, DaveModuleDef>(); foreach (var t in DaveModules) d[t.id] = t; moduleById = d; }
            DaveModuleDef def;
            return id != null && moduleById.TryGetValue(id, out def) ? def : null;
        }

        public static ObjectiveDef Objective(string id)
        {
            if (objById == null) { var d = new Dictionary<string, ObjectiveDef>(); foreach (var t in Objectives) d[t.id] = t; objById = d; }
            ObjectiveDef def;
            return id != null && objById.TryGetValue(id, out def) ? def : null;
        }

        public static WeeklyDef Weekly(string id)
        {
            if (weeklyById == null) { var d = new Dictionary<string, WeeklyDef>(); foreach (var t in Weeklies) d[t.id] = t; weeklyById = d; }
            WeeklyDef def;
            return !string.IsNullOrEmpty(id) && weeklyById.TryGetValue(id, out def) ? def : null;
        }

        public static ProductDef Product(string id)
        {
            if (productById == null) { var d = new Dictionary<string, ProductDef>(); foreach (var t in Products) d[t.id] = t; productById = d; }
            ProductDef def;
            return id != null && productById.TryGetValue(id, out def) ? def : null;
        }

        public static ThemeDef Theme(string id)
        {
            if (themeById == null) { var d = new Dictionary<string, ThemeDef>(); foreach (var t in Themes) d[t.id] = t; themeById = d; }
            ThemeDef def;
            return themeById.TryGetValue(id ?? "default", out def) ? def : themeById["default"];
        }
    }
}
