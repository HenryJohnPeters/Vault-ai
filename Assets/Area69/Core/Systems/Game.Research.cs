using System;
using System.Collections.Generic;

namespace Area69
{
    public sealed partial class Game
    {
        // ================================================================== research

        public int ResearchSlots() { return RoomWithFunc("research") == null ? 0 : 1 + (int)Mod("slots.research"); }

        public bool IsResearching(string id)
        {
            for (int i = 0; i < S.jobs.Count; i++) if (S.jobs[i].kind == "research" && S.jobs[i].def == id) return true;
            return false;
        }

        public Dictionary<string, double> ResearchCost(ResearchDef def)
        {
            var c = new Dictionary<string, double> { { "data", Math.Round(def.data * (def.tier >= 2 ? B.researchCostScale : 1f)) } };
            foreach (var kv in def.extra) c[kv.Key] = kv.Value;
            return c;
        }

        public double ResearchSeconds(ResearchDef def)
        {
            var lab = RoomWithFunc("research");
            float staff = lab != null ? StaffFactor(lab) : 0f;
            double sec = def.sec * B.researchTierTime[Math.Max(0, Math.Min(B.researchTierTime.Length - 1, def.tier - 1))] / (0.55 + 0.45 * Math.Min(1.6f, staff)) / (1.0 + (lab != null ? 0.12 * (lab.level - 1) : 0));
            return Duration(sec, "research.speed") / 1000.0;
        }

        public string ResearchBlocker(ResearchDef def)
        {
            if (def == null) return "Unknown project.";
            if (Researched(def.id)) return "Already researched.";
            if (IsResearching(def.id)) return "In progress.";
            if (RoomWithFunc("research") == null) return "Build a Research Laboratory.";
            if (def.cmd > CommandLevel) return "Needs Command Centre level " + def.cmd + ".";
            for (int i = 0; i < def.req.Length; i++)
                if (!Researched(def.req[i])) { var r = ResearchData.Get(def.req[i]); return "Requires: " + (r != null ? r.name : def.req[i]) + "."; }
            if (CountJobs("research") >= ResearchSlots()) return "The laboratory is busy.";
            if (!CanAfford(ResearchCost(def))) return "Not enough " + CostText(ResearchCost(def)) + ".";
            return null;
        }

        /// <summary>"done" | "active" | "available" | "locked" – for drawing the tree.</summary>
        public string ResearchState(ResearchDef def)
        {
            if (Researched(def.id)) return "done";
            if (IsResearching(def.id)) return "active";
            if (def.cmd > CommandLevel) return "locked";
            for (int i = 0; i < def.req.Length; i++) if (!Researched(def.req[i])) return "locked";
            return "available";
        }

        public bool StartResearch(string id)
        {
            var def = ResearchData.Get(id);
            string why = ResearchBlocker(def);
            if (why != null) { Toast(why, "bad"); return false; }
            Pay(ResearchCost(def));
            var lab = RoomWithFunc("research");
            S.jobs.Add(new Job { id = NewId(), kind = "research", room = lab.id, def = id, start = S.clock, end = S.clock + (long)(ResearchSeconds(def) * 1000), seed = R.NextU() });
            Sfx("research_start");
            return true;
        }

        void FinishResearch(Job j)
        {
            var def = ResearchData.Get(j.def);
            if (def == null || Researched(def.id)) return;
            S.research.done.Add(def.id);
            Touch();
            AddStat("research.done");
            var rng = new Rng(j.seed);
            float breakthrough = 0.06f;
            var lab = RoomById(j.room);
            if (lab != null)
                for (int i = 0; i < lab.staff.Count; i++) { var h = HumanById(lab.staff[i]); if (h != null) { breakthrough += HumanMods(h).Get("breakthrough"); GiveHumanXp(h, 20 + def.tier * 12, true); } }
            for (int i = 0; i < S.aliens.Count; i++) if (lab != null && S.aliens[i].work == lab.id) breakthrough += AlienStats(S.aliens[i]).Get("breakthrough");
            string extra = "";
            if (rng.Chance(Math.Min(0.5f, breakthrough)))
            {
                double refund = Math.Round(ResearchCost(def)["data"] * 0.35);
                Gain("data", refund, true);
                S.research.breakthroughs++;
                extra = " A breakthrough! " + Fmt.Num(refund) + " Research Data recovered.";
            }
            var unlocks = ResearchData.UnlockNames(def.id);
            AddLog("discovery", "Research complete: " + def.name + "." + extra + (unlocks.Count > 0 ? " Unlocked: " + string.Join(", ", unlocks.ToArray()) + "." : ""));
            Dave("research_done", "tech", def.name);
            if (!quiet) { Toast("Research complete: " + def.name, "good"); Sfx("research_done"); Emit("haptic", "medium"); }
            Emit("notifydone", "research", def.id);
            if (Mod("auto.research") > 0)
            {
                // Research Autopilot: carry on with the next affordable project in the same field.
                for (int i = 0; i < ResearchData.All.Count; i++)
                {
                    var next = ResearchData.All[i];
                    if (next.branch == def.branch && ResearchBlocker(next) == null) { StartResearch(next.id); break; }
                }
            }
        }

        // ================================================================== crafting

        public int CraftSlots()
        {
            if (RoomWithFunc("craft") == null) return 0;
            int n = 1;
            var w = RoomWithFunc("weapons"); if (w != null) n += 1 + w.level / 3;
            return n;
        }

        public Dictionary<string, double> CraftCost(Dictionary<string, double> baseCost)
        {
            return Scale(baseCost, Math.Max(0.5, 1.0 + Mod("craft.cost")));
        }

        float BestCraftSkill()
        {
            float best = 0;
            for (int i = 0; i < S.humans.Count; i++) if (IsHumanAvailable(S.humans[i])) best = Math.Max(best, HumanMods(S.humans[i]).Get("craft"));
            return best;
        }

        public double CraftSeconds(double baseSec) { return Duration(baseSec / (1.0 + BestCraftSkill()), "craft.speed") / 1000.0; }

        public string CraftBlocker(ItemDef def)
        {
            if (def == null) return "Unknown item.";
            if (RoomWithFunc("craft") == null) return "Build a Maintenance Workshop.";
            if (!Researched(def.unlock)) { var r = ResearchData.Get(def.unlock); return "Needs research: " + (r != null ? r.name : def.unlock) + "."; }
            if (def.slot == "cyber" && !HasRoom("cyber")) return "Needs the Cybernetics Department.";
            if (def.tier >= 3 && RoomWithFunc("weapons") == null && (def.slot == "weapon" || def.slot == "armour")) return "Needs a Weapons Workshop.";
            if (CountJobs("craft") >= CraftSlots()) return "The workbenches are all in use.";
            if (!CanAfford(CraftCost(def.cost))) return "Not enough " + CostText(CraftCost(def.cost)) + ".";
            return null;
        }

        public bool StartCraft(string itemId)
        {
            var def = ItemData.Get(itemId);
            string why = CraftBlocker(def);
            if (why != null) { Toast(why, "bad"); return false; }
            Pay(CraftCost(def.cost));
            var room = RoomWithFunc("craft");
            S.jobs.Add(new Job { id = NewId(), kind = "craft", room = room.id, def = itemId, start = S.clock, end = S.clock + (long)(CraftSeconds(def.craftSec) * 1000), seed = R.NextU() });
            Sfx("craft_start");
            return true;
        }

        public string SupplyBlocker(SupplyDef def)
        {
            if (def == null) return "Unknown supply.";
            if (RoomWithFunc("craft") == null) return "Build a Maintenance Workshop.";
            if (!Researched(def.unlock)) { var r = ResearchData.Get(def.unlock); return "Needs research: " + (r != null ? r.name : def.unlock) + "."; }
            if (CountJobs("craft") >= CraftSlots()) return "The workbenches are all in use.";
            if (!CanAfford(CraftCost(def.cost))) return "Not enough " + CostText(CraftCost(def.cost)) + ".";
            return null;
        }

        public bool StartSupply(string supplyId)
        {
            var def = ItemData.Supply(supplyId);
            string why = SupplyBlocker(def);
            if (why != null) { Toast(why, "bad"); return false; }
            Pay(CraftCost(def.cost));
            var room = RoomWithFunc("craft");
            S.jobs.Add(new Job { id = NewId(), kind = "craft", room = room.id, def = "supply:" + supplyId, start = S.clock, end = S.clock + (long)(CraftSeconds(45) * 1000), seed = R.NextU() });
            Sfx("craft_start");
            return true;
        }

        void FinishCraft(Job j)
        {
            AddStat("crafted");
            if (j.def.StartsWith("supply:"))
            {
                string sid = j.def.Substring(7);
                var sdef = ItemData.Supply(sid);
                AddStock(sid, 1);
                if (sdef != null) { AddLog("good", "The workshop has produced: " + sdef.name + "."); if (!quiet) { Toast(sdef.name + " ready.", "good"); Sfx("craft_done"); } }
                return;
            }
            var def = ItemData.Get(j.def);
            if (def == null) return;
            var rng = new Rng(j.seed);
            float rareBonus = 0;
            for (int i = 0; i < S.humans.Count; i++) rareBonus = Math.Max(rareBonus, HumanMods(S.humans[i]).Get("craftrare"));
            int rarity = 0;
            while (rarity < 4 && rng.Chance(0.2f + rareBonus)) rarity++;
            var it = AddItem(def.id, rarity, rng);
            // Whoever is best with their hands gets the credit and the experience.
            Human best = null; float bv = -1;
            for (int i = 0; i < S.humans.Count; i++) { var h = S.humans[i]; if (!IsHumanAvailable(h)) continue; float v = EffectiveAttr(h, Attr.Tec) + HumanMods(h).Get("craft") * 10; if (v > bv) { bv = v; best = h; } }
            if (best != null) GiveHumanXp(best, 15 + def.tier * 10, true);
            AddLog("good", "The workshop has finished: " + ItemName(it) + " (" + ItemData.RarityNames[it.rarity] + ").");
            if (!quiet) { Toast("Crafted: " + ItemName(it), "good"); Sfx(rarity >= 2 ? "reveal_rare" : "craft_done"); }
        }

        public const int MaxItemLevel = 5;

        public Dictionary<string, double> ItemUpgradeCost(Item it)
        {
            var def = ItemData.Get(it.def);
            int t = def != null ? def.tier : 1;
            double f = (it.level + 1) * t;
            var c = new Dictionary<string, double> { { "scrap", 40 * f }, { "materials", 30 * f } };
            if (t >= 3 || it.level >= 2) c["circuits"] = Math.Ceiling(3 * f);
            return c;
        }

        public string ItemUpgradeBlocker(Item it)
        {
            if (it == null) return "Unknown item.";
            var arm = RoomWithFunc("armoury");
            if (arm == null) return "Build an Armoury.";
            if (it.level >= MaxItemLevel) return "Fully upgraded.";
            if (it.level >= arm.level + 1) return "Upgrade the Armoury first.";
            if (!CanAfford(ItemUpgradeCost(it))) return "Not enough " + CostText(ItemUpgradeCost(it)) + ".";
            return null;
        }

        public bool UpgradeItem(Item it)
        {
            string why = ItemUpgradeBlocker(it);
            if (why != null) { Toast(why, "bad"); return false; }
            Pay(ItemUpgradeCost(it));
            it.level++;
            Sfx("upgrade_done");
            Touch();
            return true;
        }

        /// <summary>
        /// Breaks a spare item up for parts and pays exactly <see cref="SalvageYield"/>. Refuses (false) whenever
        /// <see cref="SalvageBlocker"/> objects: an item in use, a keeper, or one that is already gone.
        /// </summary>
        public bool SalvageItem(Item it)
        {
            if (SalvageBlocker(it) != null) return false;  // includes a stale reference: no second pay-out
            var yield = SalvageYield(it);
            S.items.Remove(it);
            foreach (var kv in yield) Gain(kv.Key, kv.Value, true);
            Sfx("salvage");
            Touch();
            return true;
        }
    }
}
