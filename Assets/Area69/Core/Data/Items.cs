using System.Collections.Generic;

namespace Area69
{
    public sealed class ItemDef
    {
        public string id, name, desc;
        public string slot;             // weapon | armour | gadget | cyber | gear (alien)
        public int tier = 1;            // 1..4, drives drop tables and base power
        public string ability = "";
        public string reach = "";       // weapons may force "melee"/"ranged"
        public string unlock = "";      // research id needed to craft
        public int craftSec = 120;
        public Dictionary<string, double> cost = new Dictionary<string, double>();
        public Dictionary<string, float> mods = new Dictionary<string, float>();
    }

    public sealed class AffixDef
    {
        public string id, name, desc;
        public Dictionary<string, float> mods = new Dictionary<string, float>();
    }

    public sealed class SupplyDef
    {
        public string id, name, desc;
        public Dictionary<string, double> cost = new Dictionary<string, double>();
        public string unlock = "";
    }

    public sealed class RobotDef
    {
        public string id, name, desc, element = "STEEL";
        public int hp, atk, def, spd;
        public string[] abilities;
        public string role;             // security | combat | repair | medical | scav | construction | recon | domestic
        public string unlock = "";
        public int buildSec = 600;
        public float power = 2f;
        public Dictionary<string, double> cost = new Dictionary<string, double>();
        public Dictionary<string, float> mods = new Dictionary<string, float>();   // passive facility/expedition effects
        public string sig;
    }

    public sealed class ChipDef
    {
        public string id, name, desc, quirk;
        public Dictionary<string, float> mods = new Dictionary<string, float>();
    }

    public static class ItemData
    {
        static Dictionary<string, double> C(params object[] kv)
        {
            var d = new Dictionary<string, double>();
            for (int i = 0; i + 1 < kv.Length; i += 2) d[(string)kv[i]] = System.Convert.ToDouble(kv[i + 1]);
            return d;
        }

        static ItemDef I(string id, string name, string slot, int tier, string unlock, int sec, Dictionary<string, double> cost, string desc, params object[] mods)
        {
            return new ItemDef { id = id, name = name, slot = slot, tier = tier, unlock = unlock, craftSec = sec, cost = cost, desc = desc, mods = RoomData.M(mods) };
        }

        public static readonly List<ItemDef> All = new List<ItemDef>
        {
            // ---------------------------------------------------------------- weapons (humans)
            I("w_bat", "Regulation Cricket Bat", "weapon", 1, "", 60, C("scrap", 25), "Linseed-oiled. Has seen two apocalypses and a village fête.", "atk", 0.12f).With("", "melee"),
            I("w_stapler", "Tactical Stapler", "weapon", 1, "", 60, C("scrap", 30), "Rapid-fire. Jams if you look at it.", "atk", 0.10f, "crit", 0.05f),
            I("w_pistol", "Service Pistol (Mostly Serviced)", "weapon", 1, "", 120, C("scrap", 45, "materials", 15), "Rattles slightly. That's the safety. Probably.", "atk", 0.17f),
            I("w_nailgun", "Nail Gun of Diminishing Returns", "weapon", 2, "", 240, C("scrap", 70, "materials", 40), "Causes bleeding, tetanus and DIY flashbacks.", "atk", 0.20f).With("slash", ""),
            I("w_rifle", "Assault Rifle, One Careful Owner", "weapon", 2, "mil_1", 480, C("scrap", 110, "materials", 80, "ammo", 30), "The careful owner is no longer with us.", "atk", 0.27f, "crit", 0.03f),
            I("w_mortar", "Potato Mortar", "weapon", 2, "mil_2", 600, C("scrap", 120, "materials", 90, "food", 60), "Fires King Edwards at the speed of sound.", "atk", 0.18f).With("grenade", ""),
            I("w_tesla", "Tesla Kettle", "weapon", 3, "phy_2", 1200, C("scrap", 160, "materials", 120, "circuits", 25), "Boils water and enemies. Not at the same time, for hygiene reasons.", "atk", 0.28f).With("zap", ""),
            I("w_cutter", "Plasma Cutter", "weapon", 3, "mil_3", 1200, C("scrap", 180, "materials", 140, "circuits", 30), "Goes through armour like a hot knife through a hostile robot.", "atk", 0.30f, "pen", 0.25f).With("", "melee"),
            I("w_laser", "Borrowed Laser Rifle", "weapon", 3, "xt_1", 1800, C("scrap", 200, "materials", 160, "circuits", 40, "dna", 20), "Borrowed from an alien who wasn't using it any more.", "atk", 0.34f, "pen", 0.15f).With("eyebeam", ""),
            I("w_ray", "Honest-To-God Death Ray", "weapon", 4, "xt_4", 5400, C("scrap", 500, "materials", 400, "circuits", 120, "data", 300), "Chunky. Chrome. Makes a noise like 'PYOOOM'.", "atk", 0.50f, "pen", 0.30f, "crit", 0.06f).With("deathray", ""),

            // ---------------------------------------------------------------- armour (humans)
            I("a_hivis", "Hi-Vis Vest", "armour", 1, "", 60, C("scrap", 20), "Enemies can see you coming, but they know you take safety seriously.", "def", 0.08f, "safety", 0.06f),
            I("a_cardigan", "Reinforced Cardigan", "armour", 1, "", 120, C("scrap", 35, "materials", 15), "Knitted with love and steel wool.", "def", 0.13f, "hp", 0.05f),
            I("a_riot", "Riot Gear", "armour", 2, "mil_1", 480, C("scrap", 100, "materials", 90), "Previously owned by a man who lost an argument with a goose.", "def", 0.24f, "hp", 0.08f, "spd", -0.03f),
            I("a_hazmat", "Hazmat Suit", "armour", 2, "med_1", 480, C("scrap", 80, "materials", 80, "medicine", 10), "Smells of the previous occupant. Protects against everything else.", "def", 0.10f, "radres", 0.7f, "toxres", 0.7f),
            I("a_weave", "Alien Weave Onesie", "armour", 3, "xt_1", 1800, C("materials", 200, "dna", 60, "circuits", 20), "Light as air, tough as a tank, and it has feet.", "def", 0.28f, "evade", 0.07f),
            I("a_power", "Power Armour (Left Half)", "armour", 4, "mil_5", 5400, C("scrap", 500, "materials", 450, "circuits", 140), "We never found the right half. Lean into it.", "def", 0.40f, "atk", 0.10f, "hp", 0.15f, "spd", -0.05f),

            // ---------------------------------------------------------------- gadgets (humans)
            I("g_thermos", "Thermos of Courage", "gadget", 1, "", 60, C("scrap", 20, "water", 30), "Tea. It was always tea.", "hp", 0.10f, "moraleSelf", 5f),
            I("g_clipboard", "Clipboard of Authority", "gadget", 1, "", 60, C("scrap", 20), "Nobody questions a person with a clipboard.", "research", 0.10f, "work.admin", 0.10f),
            I("g_torch", "Wind-Up Torch", "gadget", 1, "", 90, C("scrap", 30), "Thirty seconds of winding for nine seconds of light.", "darkres", 0.8f, "detect", 1f),
            I("g_medkit", "Field Medkit", "gadget", 2, "med_1", 300, C("scrap", 40, "medicine", 15), "Plasters, bandages and a leaflet about feelings.", "heal", 0.25f, "safety", 0.06f),
            I("g_geiger", "Geiger Counter", "gadget", 2, "phy_1", 300, C("scrap", 60, "circuits", 8), "Clicks reassuringly. Then less reassuringly.", "radres", 0.4f, "detect", 2f),
            I("g_pants", "Lucky Pants", "gadget", 2, "", 300, C("materials", 60, "vouchers", 150), "Unwashed since the before-times. That's where the luck lives.", "safety", 0.10f, "crit", 0.04f, "loot", 0.06f),
            I("g_multitool", "Multi-Tool", "gadget", 2, "inf_2", 300, C("scrap", 70, "materials", 40), "47 functions, of which 3 are a corkscrew.", "repair", 0.20f, "craft", 0.10f, "work.workshop", 0.08f),
            I("g_binoc", "Binoculars", "gadget", 2, "exp_1", 300, C("scrap", 60, "materials", 30), "One lens is cracked. Everything has a twin.", "detect", 4f),
            I("g_phrasebook", "Alien Phrasebook", "gadget", 3, "con_2", 900, C("data", 120, "dna", 30), "'Where is the toilet?', 'We surrender', and 'Please stop licking the ambassador'.", "handler", 0.20f, "capture", 0.12f),
            I("g_jammer", "Signal Jammer", "gadget", 3, "ai_2", 900, C("scrap", 120, "circuits", 35), "Blocks hostile AI. Also the radio, the lifts and the microwave.", "aires", 0.6f, "antirobot", 0.10f),

            // ---------------------------------------------------------------- cybernetics (humans, need the Cybernetics Department)
            I("c_eye", "Bionic Eye", "cyber", 2, "cyb_1", 900, C("circuits", 30, "medicine", 15), "Zooms, records and occasionally plays adverts.", "crit", 0.08f, "detect", 3f),
            I("c_arm", "Hydraulic Arm", "cyber", 2, "cyb_2", 1200, C("circuits", 40, "scrap", 100), "Opens jars. Opens doors. Opens robots.", "atk", 0.16f, "repair", 0.10f),
            I("c_legs", "Spring Heels", "cyber", 3, "cyb_2", 1200, C("circuits", 45, "scrap", 100), "Boing.", "spd", 0.16f, "evade", 0.05f),
            I("c_brain", "Cortex Coprocessor", "cyber", 3, "cyb_3", 2400, C("circuits", 70, "data", 200), "Does the sums so you don't have to. Runs warm.", "research", 0.18f, "xp", 0.08f),
            I("c_heart", "Backup Heart", "cyber", 3, "cyb_3", 2400, C("circuits", 60, "medicine", 40), "For when the first one has had enough.", "hp", 0.28f, "healing", 0.2f),

            // ---------------------------------------------------------------- alien gear
            I("x_collar", "Reassuring Collar", "gear", 1, "", 90, C("scrap", 25), "Has a little bell and a tag that says 'IF FOUND, RUN'.", "contain", -8f, "def", 0.05f),
            I("x_helmet", "Tiny Helmet", "gear", 1, "", 120, C("scrap", 35, "materials", 10), "Adorable. Structurally meaningful.", "def", 0.15f, "cute", 1f),
            I("x_spikes", "Bolt-On Spikes", "gear", 2, "", 300, C("scrap", 70, "materials", 40), "For the specimen that isn't quite pointy enough.", "atk", 0.16f, "thorns", 0.10f),
            I("x_snack", "Snack Harness", "gear", 2, "", 300, C("materials", 50, "biomass", 40), "Hands-free biomass. Hugely popular.", "hp", 0.16f, "food", 0.10f),
            I("x_goggles", "Flight Goggles", "gear", 2, "exp_1", 300, C("scrap", 50, "materials", 40), "Entirely decorative, the specimen insists, while going 10% faster.", "spd", 0.10f, "detect", 2f),
            I("x_booster", "Booster Pack", "gear", 3, "phy_2", 900, C("circuits", 25, "scrap", 80), "A car battery and a dream.", "power", 3f, "spd", 0.06f, "atk", 0.06f),
            I("x_bowtie", "Formal Bow Tie", "gear", 3, "con_2", 900, C("materials", 80, "vouchers", 200), "Raises the tone and, somehow, the IQ.", "int", 0.15f, "research", 3f, "contain", -4f),
            I("x_crown", "Cardboard Crown", "gear", 3, "con_3", 900, C("materials", 60, "vouchers", 300), "It thinks it's in charge now. Performance has improved, so nobody has corrected it.", "atk", 0.10f, "def", 0.10f, "hp", 0.10f),
        };

        public static readonly List<AffixDef> Affixes = new List<AffixDef>
        {
            new AffixDef { id = "lucky", name = "of Unlikely Fortune", desc = "+6% crit, +6% loot.", mods = RoomData.M("crit", 0.06f, "loot", 0.06f) },
            new AffixDef { id = "sturdy", name = "of Stubbornness", desc = "+12% health.", mods = RoomData.M("hp", 0.12f) },
            new AffixDef { id = "swift", name = "of Leaving Early", desc = "+10% speed.", mods = RoomData.M("spd", 0.10f) },
            new AffixDef { id = "vicious", name = "of Mild Peril", desc = "+10% attack.", mods = RoomData.M("atk", 0.10f) },
            new AffixDef { id = "warded", name = "of Health & Safety", desc = "+12% defence, fewer injuries.", mods = RoomData.M("def", 0.12f, "safety", 0.08f) },
            new AffixDef { id = "learned", name = "of Further Reading", desc = "+12% experience.", mods = RoomData.M("xp", 0.12f) },
            new AffixDef { id = "glowing", name = "of Gentle Glowing", desc = "Radiation resistance.", mods = RoomData.M("radres", 0.5f) },
            new AffixDef { id = "piercing", name = "of Pointed Remarks", desc = "Ignores 15% of armour.", mods = RoomData.M("pen", 0.15f) },
            new AffixDef { id = "soothing", name = "of Calm Blue Oceans", desc = "+15% healing done.", mods = RoomData.M("heal", 0.15f) },
            new AffixDef { id = "haunted", name = "(Haunted)", desc = "+16% attack, −6% defence. Whispers.", mods = RoomData.M("atk", 0.16f, "def", -0.06f) },
        };

        public static readonly List<SupplyDef> Supplies = new List<SupplyDef>
        {
            new SupplyDef { id = "net", name = "Containment Net", desc = "Greatly improves one capture attempt.", cost = C("scrap", 30, "materials", 15) },
            new SupplyDef { id = "repairkit", name = "Emergency Repair Kit", desc = "Instantly finishes one repair.", cost = C("materials", 60, "scrap", 40), unlock = "inf_2" },
            new SupplyDef { id = "manual", name = "Training Manual", desc = "Grants a chunk of experience to any unit.", cost = C("data", 80), unlock = "med_2" },
            new SupplyDef { id = "treat", name = "Suspicious Treat", desc = "Calms a specimen and restores its mood.", cost = C("biomass", 30, "food", 20) },
        };

        public static readonly List<RobotDef> Robots = new List<RobotDef>
        {
            new RobotDef { id = "secdrone", name = "Security Drone", role = "security", hp = 80, atk = 13, def = 9, spd = 14, abilities = new[] { "taser", "scan" }, sig = "drone",
                unlock = "rob_1", buildSec = 600, power = 2, cost = C("scrap", 120, "materials", 80, "circuits", 15),
                mods = RoomData.M("contain.security", 8f), desc = "Hovers, watches, tases. Has started greeting staff by their browsing history." },
            new RobotDef { id = "combat", name = "Combat Robot", role = "combat", hp = 150, atk = 20, def = 16, spd = 8, abilities = new[] { "autocannon", "missiles" }, sig = "mech",
                unlock = "rob_3", buildSec = 2400, power = 5, cost = C("scrap", 300, "materials", 240, "circuits", 60, "ammo", 40),
                mods = RoomData.M("combat.atk", 0.02f), desc = "Rebuilt from a machine that tried to kill us. We've told it we're friends now. It is thinking about it." },
            new RobotDef { id = "repair", name = "Repair Robot", role = "repair", hp = 90, atk = 8, def = 11, spd = 10, abilities = new[] { "fieldrepair", "wrench" }, sig = "fixer",
                unlock = "rob_1", buildSec = 600, power = 2, cost = C("scrap", 110, "materials", 90, "circuits", 12),
                mods = RoomData.M("repair.speed", 0.25f, "build.speed", 0.04f), desc = "Fixes anything. Tuts while doing it." },
            new RobotDef { id = "medic", name = "Medical Robot", role = "medical", hp = 85, atk = 7, def = 10, spd = 11, abilities = new[] { "injection", "taser" }, sig = "nurse",
                unlock = "rob_2", buildSec = 900, power = 3, cost = C("scrap", 140, "materials", 110, "circuits", 25, "medicine", 20),
                mods = RoomData.M("heal.speed", 0.20f), desc = "Excellent clinician. Bedside manner based entirely on a 1970s sitcom." },
            new RobotDef { id = "scav", name = "Scavenging Drone", role = "scav", hp = 70, atk = 9, def = 8, spd = 16, abilities = new[] { "magnet", "dronestrike" }, sig = "scavdrone",
                unlock = "rob_2", buildSec = 900, power = 2, cost = C("scrap", 130, "materials", 90, "circuits", 20),
                mods = RoomData.M("exp.loot", 0.03f), desc = "Brings back treasure, rubbish and, once, a very confused postman." },
            new RobotDef { id = "builder", name = "Heavy Construction Machine", role = "construction", hp = 180, atk = 16, def = 18, spd = 5, abilities = new[] { "wreckingball", "selfrepair" }, sig = "digger",
                unlock = "rob_3", buildSec = 2400, power = 5, cost = C("scrap", 320, "materials", 280, "circuits", 50),
                mods = RoomData.M("build.speed", 0.12f, "dig.speed", 0.20f), desc = "Digs, lifts, flattens. Reverses with a beep that haunts the night shift." },
            new RobotDef { id = "recon", name = "Reconnaissance Unit", role = "recon", hp = 65, atk = 10, def = 7, spd = 18, abilities = new[] { "scan", "dronestrike" }, sig = "eye",
                unlock = "rob_4", buildSec = 1800, power = 2, cost = C("scrap", 180, "materials", 130, "circuits", 45),
                mods = RoomData.M("exp.safety", 0.04f, "exp.scout", 0.06f), desc = "A flying eyeball with opinions about everyone's posture." },
            new RobotDef { id = "toaster", name = "Domestic Appliance (Questionable)", role = "domestic", element = "SPARK", hp = 75, atk = 12, def = 9, spd = 12, abilities = new[] { "toastpop", "spincycle" }, sig = "toaster",
                unlock = "", buildSec = 300, power = 1, cost = C("scrap", 60, "materials", 30),
                mods = RoomData.M("morale", 1f), desc = "A captured toaster with a grudge. Says it's reformed. Makes excellent toast, which is suspicious." },
        };

        public static readonly string[] RobotParts = { "processor", "armour", "weapon", "software", "sensors", "battery" };
        public static readonly Dictionary<string, string> RobotPartNames = new Dictionary<string, string>
        {
            { "processor", "Processor" }, { "armour", "Armour Plating" }, { "weapon", "Weapon Mount" }, { "software", "Software Module" }, { "sensors", "Sensor Suite" }, { "battery", "Battery" },
        };
        public static readonly Dictionary<string, string> RobotPartDesc = new Dictionary<string, string>
        {
            { "processor", "+6% XP and +3% crit per tier." }, { "armour", "+12% defence and +8% health per tier." }, { "weapon", "+12% attack per tier." },
            { "software", "+8% speed per tier; glitches build up more slowly." }, { "sensors", "+2 detection and +3% crit per tier." }, { "battery", "−15% power draw and +4% speed per tier." },
        };

        public static readonly List<ChipDef> Chips = new List<ChipDef>
        {
            new ChipDef { id = "", name = "Factory Default", desc = "No personality. Honestly a relief.", quirk = "{r} reports that all systems are nominal." },
            new ChipDef { id = "butler", name = "Butler", desc = "+2 morale. Announces everybody.", quirk = "{r} has announced the arrival of 'The Director, and guest' to an empty room.", mods = RoomData.M("morale", 2f) },
            new ChipDef { id = "sergeant", name = "Drill Sergeant", desc = "+10% attack. Shouts at the furniture.", quirk = "{r} has ordered the vending machine to drop and give it twenty.", mods = RoomData.M("atk", 0.10f) },
            new ChipDef { id = "poet", name = "Poet", desc = "+10% XP. Glitches more. Writes haiku about corridors.", quirk = "{r} has composed an ode to a fire extinguisher and is seeking feedback.", mods = RoomData.M("xp", 0.10f, "glitch", 0.3f) },
            new ChipDef { id = "gremlinchip", name = "Chaos Gremlin", desc = "+10% crit. Glitches a lot more.", quirk = "{r} has swapped all the door signs. Again.", mods = RoomData.M("crit", 0.10f, "glitch", 0.6f) },
            new ChipDef { id = "bookkeeper", name = "Bookkeeper", desc = "+8% work efficiency in its room. Audits you.", quirk = "{r} has flagged the director's biscuit expenditure as 'structurally unsustainable'.", mods = RoomData.M("work", 0.08f) },
            new ChipDef { id = "paranoidchip", name = "Worrier", desc = "+15% defence. Sighs.", quirk = "{r} has filed a risk assessment for the act of filing risk assessments.", mods = RoomData.M("def", 0.15f, "morale", -1f) },
        };

        static Dictionary<string, ItemDef> byId;
        static Dictionary<string, AffixDef> affixById;
        static Dictionary<string, SupplyDef> supplyById;
        static Dictionary<string, RobotDef> robotById;
        static Dictionary<string, ChipDef> chipById;

        public static ItemDef Get(string id)
        {
            if (byId == null) { var d = new Dictionary<string, ItemDef>(); foreach (var t in All) d[t.id] = t; byId = d; }
            ItemDef def;
            return id != null && byId.TryGetValue(id, out def) ? def : null;
        }

        public static AffixDef Affix(string id)
        {
            if (affixById == null) { var d = new Dictionary<string, AffixDef>(); foreach (var t in Affixes) d[t.id] = t; affixById = d; }
            AffixDef def;
            return !string.IsNullOrEmpty(id) && affixById.TryGetValue(id, out def) ? def : null;
        }

        public static SupplyDef Supply(string id)
        {
            if (supplyById == null) { var d = new Dictionary<string, SupplyDef>(); foreach (var t in Supplies) d[t.id] = t; supplyById = d; }
            SupplyDef def;
            return id != null && supplyById.TryGetValue(id, out def) ? def : null;
        }

        public static RobotDef Robot(string id)
        {
            if (robotById == null) { var d = new Dictionary<string, RobotDef>(); foreach (var t in Robots) d[t.id] = t; robotById = d; }
            RobotDef def;
            return id != null && robotById.TryGetValue(id, out def) ? def : null;
        }

        public static ChipDef Chip(string id)
        {
            if (chipById == null) { var d = new Dictionary<string, ChipDef>(); foreach (var t in Chips) d[t.id] = t; chipById = d; }
            ChipDef def;
            return chipById.TryGetValue(id ?? "", out def) ? def : null;
        }

        public static readonly string[] RarityNames = { "Standard Issue", "Decent", "Rare", "Experimental", "Legendary" };
        public static readonly string[] RarityColours = { "#b0bec5", "#69f0ae", "#40c4ff", "#e040fb", "#ffd740" };
    }

    public static class ItemDefExt
    {
        /// <summary>Fluent helper used by the item table: sets the granted ability and forced reach.</summary>
        public static ItemDef With(this ItemDef d, string ability, string reach) { d.ability = ability; d.reach = reach; return d; }
    }
}
