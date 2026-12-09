using System;
using System.Collections.Generic;

namespace Area69
{
    public sealed partial class Game
    {
        /// <summary>
        /// Every modifier key that some system actually reads, whether facility-wide (Game.Mod) or per unit
        /// (UnitStats.Get). Content may only use keys from this list (or the families in IsKnownModKey):
        /// a key that is not here does nothing, and the content tests fail on it. When you teach a system
        /// to read a new key, add it here.
        /// </summary>
        public static readonly HashSet<string> KnownModKeys = new HashSet<string>
        {
            // ---- facility-wide (Game.Mod)
            "ai.sabotage", "alien.cap", "auto.assign", "auto.collect", "auto.floor", "auto.forecast", "auto.repair", "auto.repeat", "auto.research",
            "breed.rare", "breed.speed", "build.speed", "cap.all", "combat.atk", "combat.hack", "combat.vsalien", "contain.calm", "contain.security",
            "craft.cost", "craft.speed", "defence.cover", "defence.struct", "dig.speed", "enemy.level",
            "exp.item", "exp.loot", "exp.rare", "exp.safety", "exp.scout", "exp.specimen", "exp.speed",
            "hazard.rad", "hazard.resist", "heal.speed", "morale", "morale.floor", "mutate.rare", "mutate.side", "mutate.speed", "offline.hours",
            "pop.cap", "power.demand", "power.supply", "prod.all", "raid.loss", "reactor.fault", "recruit.speed", "rel.conflict", "rel.speed",
            "repair.speed", "research.speed", "robot.cap", "robot.glitch", "robot.power", "robot.speed", "rooms.cap",
            "slots.build", "slots.defence", "slots.exp", "slots.mutate", "slots.research", "slots.train",
            "trade.rate", "train.speed", "turretdouble", "upgrade.cost", "upkeep.food", "xp.alien", "xp.human", "xp.robot",

            // ---- per unit (UnitStats.Get): combat
            "atk", "def", "hp", "spd", "int", "crit", "critdmg", "evade", "pen", "regen", "regenpassive", "thorns", "stunres", "strike", "area", "areastun",
            "backrow", "bossdmg", "antirobot", "vsalien", "firststrike", "freeaction", "laststand", "reviveally", "machineheal", "cleanse", "summon",
            "hack", "hackturn", "ghost", "fly", "ismachine", "alienbuff", "robotbuff", "squadbuff", "markbonus", "trapbonus", "fearless",
            // ---- per unit: work, people and upkeep
            "work", "research", "breakthrough", "craft", "craftrare", "repair", "heal", "healing", "handler", "recruit", "trade", "incident",
            "xp", "aura", "rel", "moraleSelf", "moralefloor", "teapowered", "eat", "food", "power", "cute", "glitch",
            // ---- per unit: containment and genetics
            "contain", "security", "instab", "selfside",
            // ---- per unit: expeditions
            "detect", "stealth", "gather", "dig", "dig.find", "loot", "safety", "capture", "supplies", "ambushproof", "hazardproof",
            "radres", "toxres", "darkres", "aires", "exp.data",
        };

        /// <summary>
        /// True for a key in KnownModKeys or in one of the open families: "g.KEY" (a skill effect that applies
        /// facility-wide), "prod.RESOURCE", "cap.RESOURCE", "exp.RESOURCE", "flat.biomass" and "work.ROOMTAG".
        /// </summary>
        public static bool IsKnownModKey(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            if (key.StartsWith("g.")) key = key.Substring(2);
            if (KnownModKeys.Contains(key)) return true;
            if (key == "flat.biomass") return true;
            if (key.StartsWith("prod.") || key.StartsWith("cap.") || key.StartsWith("exp.")) return RoomData.Res(key.Substring(key.IndexOf('.') + 1)) != null;
            if (key.StartsWith("work."))
            {
                string tag = key.Substring(5);
                for (int i = 0; i < RoomData.Rooms.Count; i++) if (Array.IndexOf(RoomData.Rooms[i].tags, tag) >= 0) return true;
            }
            return false;
        }
    }
}
