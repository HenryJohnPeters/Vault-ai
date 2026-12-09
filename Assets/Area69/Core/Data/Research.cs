using System.Collections.Generic;

namespace Area69
{
    public sealed class ResearchDef
    {
        public string id, branch, name, desc;
        public int tier;                // 1..6 within the branch
        public int data;                // Research Data cost
        public int sec;                 // base duration
        public int cmd = 1;             // Command Centre level required
        public string[] req = new string[0];
        public string[] feats = new string[0];
        public Dictionary<string, double> extra = new Dictionary<string, double>();
        public Dictionary<string, float> mods = new Dictionary<string, float>();

        public ResearchDef F(params string[] f) { feats = f; return this; }
        public ResearchDef X(string res, double amt) { extra[res] = amt; return this; }
        public ResearchDef Cmd(int c) { cmd = c; return this; }
    }

    public static class ResearchData
    {
        public static readonly string[][] Branches =
        {
            new[] { "inf", "Infrastructure", "Holding the ceiling up." },
            new[] { "res", "Resource Production", "More of everything, mostly potatoes." },
            new[] { "gen", "Genetics", "Irresponsible biology." },
            new[] { "con", "Alien Containment", "Keeping the guests in." },
            new[] { "cyb", "Cybernetics", "Bolting things to people." },
            new[] { "ai", "Artificial Intelligence", "Know your enemy. Upgrade your DAVE." },
            new[] { "rob", "Robotics", "Second-hand friends." },
            new[] { "mil", "Military Technology", "Louder negotiations." },
            new[] { "exp", "Exploration", "Out there. Regrettably." },
            new[] { "med", "Medicine", "Keeping the staff operational." },
            new[] { "phy", "Advanced Physics", "Please do not lick the apparatus." },
            new[] { "xt", "Extraterrestrial Technology", "Theirs, now ours." },
        };

        static ResearchDef R(string id, string name, int data, int sec, string req, string desc, params object[] mods)
        {
            int us = id.LastIndexOf('_');
            return new ResearchDef
            {
                id = id, branch = id.Substring(0, us), tier = int.Parse(id.Substring(us + 1)), name = name, data = data, sec = sec, desc = desc,
                req = string.IsNullOrEmpty(req) ? new string[0] : req.Split(','), mods = RoomData.M(mods),
            };
        }

        public static readonly List<ResearchDef> All = new List<ResearchDef>
        {
            // infrastructure
            R("inf_1", "Load-Bearing Optimism", 20, 60, "", "Construction is 10% faster. The walls believe in themselves now.", "build.speed", 0.10f),
            R("inf_2", "Proper Tools", 70, 300, "inf_1", "Repairs are 25% faster. Unlocks the Multi-Tool and Emergency Repair Kits.", "repair.speed", 0.25f),
            R("inf_3", "Deep Excavation", 180, 1500, "inf_2", "Dig below level 5, where the rock starts being odd. Excavation 15% faster.", "dig.speed", 0.15f).F("deepdig1").Cmd(2),
            R("inf_4", "Modular Everything", 450, 7200, "inf_3", "Upgrades cost 10% less and a second construction crew becomes available.", "upgrade.cost", -0.10f, "slots.build", 1f).Cmd(3),
            R("inf_5", "Abyssal Engineering", 1000, 28800, "inf_4,phy_3", "Dig below level 9, into whatever that is. +20% storage everywhere.", "cap.all", 0.20f).F("deepdig2").Cmd(4),
            // resources
            R("res_1", "Slightly Better Potatoes", 25, 90, "", "+15% food.", "prod.food", 0.15f),
            R("res_2", "Water From Unlikely Places", 60, 300, "res_1", "+15% water. Do not ask which places.", "prod.water", 0.15f),
            R("res_3", "Recycling With Menaces", 160, 1500, "res_2", "+20% scrap and +15% materials.", "prod.scrap", 0.20f, "prod.materials", 0.15f).Cmd(2),
            R("res_4", "Voucher Fraud (Light)", 380, 7200, "res_3", "+25% vouchers. Technically it's what the government would have wanted.", "prod.vouchers", 0.25f).Cmd(3),
            R("res_5", "Post-Scarcity (Local Area Only)", 950, 28800, "res_4", "+10% to all production and staff eat 15% less.", "prod.all", 0.10f, "upkeep.food", -0.15f).Cmd(4),
            // genetics
            R("gen_1", "Introductory Tampering", 30, 120, "", "Unlocks Essence of Pigeon, Industrial Moisturiser and Stabiliser Serum. Mutations 10% faster.", "mutate.speed", 0.10f),
            R("gen_2", "Applied Tampering", 110, 900, "gen_1", "Unlocks the Mutation Chamber, Brain Juice and Fungal Culture.").Cmd(2),
            R("gen_3", "Chaperoned Breeding", 200, 1800, "gen_2", "Unlocks the Breeding Chamber. Compatible specimens can produce offspring.").F("breeding").Cmd(2),
            R("gen_4", "Photocopying People", 480, 10800, "gen_3,med_2", "Unlocks the Cloning Laboratory.").F("cloning").Cmd(3),
            R("gen_5", "Xeno-Compatibility", 650, 14400, "gen_3,con_2", "Any two species can now be crossbred into hybrids. Rare traits pass on more often.", "breed.rare", 0.03f).F("hybrids").Cmd(3),
            R("gen_6", "Things Man Was Not Meant To Know", 1400, 43200, "gen_5,phy_3", "Unlocks the Forbidden Laboratory. Rare mutation outcomes +4%.", "mutate.rare", 0.04f).Cmd(4),
            // containment
            R("con_1", "Stronger Doors", 35, 120, "", "+8 containment security everywhere. The doors are also heavier.", "contain.security", 8f),
            R("con_2", "Understanding The Specimen", 130, 1200, "con_1", "Specimens are calmer. Unlocks Form 27B/6, the Alien Phrasebook and the Formal Bow Tie.", "contain.calm", 0.10f).Cmd(2),
            R("con_3", "Enhanced Interviews", 360, 7200, "con_2", "Unlocks Alien Interrogation. +15% Alien DNA.", "prod.dna", 0.15f).Cmd(3),
            R("con_4", "Cultural Exchange", 800, 21600, "con_3", "Unlocks the Alien Nightclub. +2 specimen capacity.", "alien.cap", 2f).Cmd(4),
            // cybernetics
            R("cyb_1", "Bolting Things To People", 220, 2400, "gen_1,rob_1", "Unlocks the Cybernetics Department, the Cyber Graft Kit and the Bionic Eye.").Cmd(3),
            R("cyb_2", "Limb Replacement Therapy", 420, 7200, "cyb_1", "Unlocks the Hydraulic Arm and Spring Heels.").Cmd(3),
            R("cyb_3", "Wetware", 850, 21600, "cyb_2,ai_2", "Unlocks the Cortex Coprocessor, the Backup Heart and the Cybernetic Operative specialisation.").F("cyberop").Cmd(4),
            // AI
            R("ai_1", "Know Your Enemy", 150, 1500, "", "Unlocks the AI Research Centre and the Server Farm.").Cmd(2),
            R("ai_2", "Counter-Intrusion", 380, 7200, "ai_1", "Unlocks the Hacking Department and Signal Jammer. Hostile AI sabotage is 15% weaker.", "ai.sabotage", -0.15f).Cmd(3),
            R("ai_3", "DAVE 2.0", 600, 14400, "ai_2", "Unlocks advanced DAVE modules. Offline production cap +2 hours.", "offline.hours", 2f).F("dave2").Cmd(3),
            R("ai_4", "Benevolent Subroutines", 1000, 28800, "ai_3", "Unlocks expert DAVE modules. +15% research data.", "prod.data", 0.15f).F("dave3").Cmd(4),
            R("ai_5", "Turing Test (Failed Deliberately)", 1800, 43200, "ai_4,xt_2", "DAVE can pass as the enemy. Offline cap +4 hours; hacks land more often.", "offline.hours", 4f, "combat.hack", 0.15f).Cmd(5),
            // robotics
            R("rob_1", "Reverse Engineering", 170, 1800, "", "Unlocks the Robotics Factory, Security Drones and Repair Robots.").F("robots").Cmd(3),
            R("rob_2", "Drone Logistics", 340, 5400, "rob_1", "Unlocks the Drone Hangar, Medical Robots and Scavenging Drones.").Cmd(3),
            R("rob_3", "Heavy Chassis", 700, 14400, "rob_2,mil_1", "Unlocks Combat Robots and Heavy Construction Machines.").Cmd(4),
            R("rob_4", "Optics", 800, 14400, "rob_2", "Unlocks Reconnaissance Units. +1 robot capacity.", "robot.cap", 1f).Cmd(4),
            R("rob_5", "Friendship Protocol", 1500, 36000, "rob_3,ai_3", "Robots are 10% stronger and glitch far less.", "robot.power", 0.10f, "robot.glitch", -0.30f).Cmd(5),
            // military
            R("mil_1", "Basic Armaments", 120, 900, "", "Unlocks the Weapons Workshop, Turret Emplacements, the Assault Rifle and Riot Gear.").Cmd(2),
            R("mil_2", "Dirty Tricks", 240, 3600, "mil_1", "Unlocks Trap Corridors and the Potato Mortar.").Cmd(2),
            R("mil_3", "Coordinated Defence", 520, 10800, "mil_2", "Unlocks the Defensive Control Centre and Plasma Cutter. Defences +10%.", "defence.struct", 0.10f).Cmd(3),
            R("mil_4", "Directed Energy", 900, 21600, "mil_3,phy_2", "Unlocks Laser Barriers.").Cmd(3),
            R("mil_5", "Overwhelming Force", 1600, 43200, "mil_4", "Unlocks Power Armour (Left Half). All squads deal 8% more damage.", "combat.atk", 0.08f).Cmd(4),
            // exploration
            R("exp_1", "Map Reading", 45, 240, "", "Reveals the next ring of the wasteland. Unlocks Binoculars and Flight Goggles. Expeditions 5% safer.", "exp.safety", 0.05f).F("maptier2"),
            R("exp_2", "Motor Pool", 260, 3600, "exp_1", "Unlocks the Vehicle Workshop. Expeditions 5% faster.", "exp.speed", 0.05f).Cmd(3),
            R("exp_3", "Long Range Patrols", 420, 9000, "exp_1", "Reveals distant regions and adds a third expedition slot.", "slots.exp", 1f).F("maptier3").Cmd(3),
            R("exp_4", "Forbidden Zone Passes", 900, 21600, "exp_3", "Opens the forbidden regions. +8% expedition loot.", "exp.loot", 0.08f).F("maptier4").Cmd(4),
            R("exp_5", "Orbital Logistics", 1800, 43200, "exp_4,xt_3", "Opens the crashed mothership and beyond.").F("maptier5").Cmd(5),
            // medicine
            R("med_1", "First Aid (Second Attempt)", 60, 300, "", "Injuries heal 15% faster. Unlocks the Field Medkit and Hazmat Suit.", "heal.speed", 0.15f),
            R("med_2", "Occupational Therapy", 150, 1500, "med_1", "Humans gain 8% more experience. Unlocks Training Manuals.", "xp.human", 0.08f).Cmd(2),
            R("med_3", "Trauma Unit", 380, 7200, "med_2", "Injuries heal a further 25% faster.", "heal.speed", 0.25f).Cmd(3),
            R("med_4", "Radiation Medicine", 700, 14400, "med_3,phy_1", "Radiation and toxin hazards hurt squads 30% less. +2 morale.", "hazard.resist", 0.30f, "morale", 2f).Cmd(3),
            R("med_5", "Regrowth Vats", 1400, 36000, "med_4", "Injuries heal a further 40% faster. Nobody stays down for long.", "heal.speed", 0.40f).Cmd(4),
            // physics
            R("phy_1", "Applied Glowing", 140, 1200, "", "Unlocks the Radiation Laboratory and Geiger Counter.").Cmd(2),
            R("phy_2", "Tame Lightning", 340, 5400, "phy_1", "+10% power. Unlocks the Tesla Kettle and Booster Pack.", "power.supply", 0.10f).Cmd(3),
            R("phy_3", "Cold Fusion (Lukewarm)", 750, 14400, "phy_2", "+20% power.", "power.supply", 0.20f).Cmd(3),
            R("phy_4", "Spatial Bodging", 1200, 28800, "phy_3", "Rooms are bigger on the inside. +25% storage, construction 10% faster.", "cap.all", 0.25f, "build.speed", 0.10f).Cmd(4),
            R("phy_5", "Hole In Reality", 2400, 64800, "phy_4,xt_2", "Unlocks the Portal Chamber.").Cmd(5),
            // extraterrestrial
            R("xt_1", "Alien Salvage", 400, 7200, "exp_1,con_2", "Unlocks the Borrowed Laser Rifle, Alien Weave Onesie and Void Shards.").X("dna", 60).Cmd(3),
            R("xt_2", "Borrowed Shielding", 850, 18000, "xt_1,phy_2", "Unlocks the Shield Generator.").X("dna", 120).Cmd(4),
            R("xt_3", "Flight School", 1500, 36000, "xt_2", "Unlocks the UFO Hangar.").X("dna", 200).Cmd(5),
            R("xt_4", "Their Own Medicine", 2200, 57600, "xt_3,mil_5", "Unlocks the Honest-To-God Death Ray. +10% damage against aliens.", "combat.vsalien", 0.10f).X("dna", 300).Cmd(5),
        };

        static Dictionary<string, ResearchDef> byId;

        public static ResearchDef Get(string id)
        {
            if (byId == null) { var d = new Dictionary<string, ResearchDef>(); foreach (var r in All) d[r.id] = r; byId = d; }
            ResearchDef def;
            return id != null && byId.TryGetValue(id, out def) ? def : null;
        }

        public static string BranchName(string branch)
        {
            for (int i = 0; i < Branches.Length; i++) if (Branches[i][0] == branch) return Branches[i][1];
            return branch;
        }

        /// <summary>Everything in the game whose "unlock" field names this research id (for the UI's "Unlocks:" list).</summary>
        public static List<string> UnlockNames(string id)
        {
            var l = new List<string>();
            foreach (var r in RoomData.Rooms) if (r.unlock == id) l.Add(r.name);
            foreach (var c in GeneData.Catalysts) if (c.unlock == id) l.Add(c.name);
            foreach (var i in ItemData.All) if (i.unlock == id) l.Add(i.name);
            foreach (var s in ItemData.Supplies) if (s.unlock == id) l.Add(s.name);
            foreach (var b in ItemData.Robots) if (b.unlock == id) l.Add(b.name);
            foreach (var m in MetaData.DaveModules) if (m.unlock == id) l.Add("DAVE: " + m.name);
            return l;
        }
    }
}
