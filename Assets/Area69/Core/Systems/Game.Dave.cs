using System;
using System.Collections.Generic;

namespace Area69
{
    /// <summary>
    /// DAVE – the Defence, Administration and Vault Entity. Deterministic, template-driven commentary:
    /// every line comes from Data/Content/DaveLines.cs and is filled with live values. No network, no
    /// generative model. DAVE also sells upgrade modules that automate chores.
    /// </summary>
    public sealed partial class Game
    {
        const long DaveGapMs = 3500;

        static bool DavePriority(string context)
        {
            return context.StartsWith("extinction_") || context.StartsWith("hardcore_") || context == "mutation_rare" || context == "new_species"
                || context == "breach" || context == "achievement" || context == "weekly_start" || context == "day_advance";
        }

        /// <summary>DAVE comments on something. Pairs are placeholder name/value: Dave("build_done", "room", "Reactor").</summary>
        public void Dave(string context, params string[] kv)
        {
            if (quiet) return;
            bool priority = DavePriority(context);
            if (!priority && S.dave.lastLineAt > 0 && S.clock - S.dave.lastLineAt < DaveGapMs && S.clock >= S.dave.lastLineAt) return;
            var vars = new Dictionary<string, string>();
            if (kv != null) for (int i = 0; i + 1 < kv.Length; i += 2) vars[kv[i]] = kv[i + 1] ?? "";
            string line = DaveLine(context, vars);
            if (string.IsNullOrEmpty(line)) return;
            S.dave.lastLine = line;
            S.dave.lastLineAt = S.clock;
            if (priority) AddLog("dave", line);
            Emit("dave", line, context);
        }

        /// <summary>Picks and fills a line for a context without emitting it. Returns "" for unknown contexts.</summary>
        public string DaveLine(string context, Dictionary<string, string> vars)
        {
            string[] lines;
            if (context == null || !DaveLines.Lines.TryGetValue(context, out lines) || lines == null || lines.Length == 0) return "";
            // A cosmetic stream of its own, so chatter never disturbs gameplay randomness.
            var rng = new Rng(Rng.Mix(S.seed ^ 0xDA7Eu, (uint)S.dave.linesSaid));
            S.dave.linesSaid++;
            string line = lines[rng.Range(0, lines.Length)];
            if (lines.Length > 1 && S.dave.lastLine.Length > 0)
                for (int tries = 0; tries < 3 && Fmt.Fill(line, FillVars(vars)) == S.dave.lastLine; tries++) line = lines[rng.Range(0, lines.Length)];
            return Fmt.Fill(line, FillVars(vars));
        }

        /// <summary>
        /// Picks and fills a line WITHOUT touching saved state or any random stream: the choice depends only on
        /// the save's seed, the context and the caller's salt, so asking twice gives the same answer. Used for
        /// things that are planned rather than said (local notifications). Returns "" for unknown contexts.
        /// </summary>
        public string DaveLinePeek(string context, Dictionary<string, string> vars, uint salt = 0)
        {
            string[] lines;
            if (context == null || !DaveLines.Lines.TryGetValue(context, out lines) || lines == null || lines.Length == 0) return "";
            var rng = new Rng(Rng.Mix(Rng.Mix(S.seed ^ 0xDA7Eu, Rng.Hash(context)), salt));
            return Fmt.Fill(lines[rng.Range(0, lines.Length)], FillVars(vars));
        }

        Dictionary<string, string> FillVars(Dictionary<string, string> vars)
        {
            var v = vars != null ? new Dictionary<string, string>(vars) : new Dictionary<string, string>();
            if (!v.ContainsKey("facility")) v["facility"] = S.facilityName;
            if (!v.ContainsKey("day")) v["day"] = S.day.survivalDay.ToString();
            if (!v.ContainsKey("dave")) v["dave"] = "DAVE";
            if (!v.ContainsKey("director")) v["director"] = "Director";
            return v;
        }

        /// <summary>Greeting for the title bar when the game opens.</summary>
        public string DaveGreeting(DateTime localNow)
        {
            int h = localNow.Hour;
            string part = h < 5 ? "night" : h < 12 ? "morning" : h < 18 ? "afternoon" : h < 22 ? "evening" : "night";
            return DaveLine("greet_" + part, null);
        }

        /// <summary>
        /// Something for DAVE to say when nothing else is happening. Looks at the state of the facility
        /// and picks the most useful grumble; falls back to idle chatter. Call every 30–60 seconds.
        /// </summary>
        public void DaveAmbient()
        {
            if (quiet || S.runOver || !TutorialDone) return;
            if (S.clock - S.dave.lastLineAt < 20000 && S.dave.lastLineAt > 0) return;
            var options = new List<string>();
            if (NetRate("food") < 0 && Res("food") < Cap("food") * 0.25) options.Add("low_food");
            if (NetRate("water") < 0 && Res("water") < Cap("water") * 0.25) options.Add("low_water");
            if (PowerFactor() < 0.85f) options.Add("low_power");
            if (FacilityMorale() < 40) options.Add("low_morale");
            if (options.Count > 0) { Dave(options[(int)(S.dave.linesSaid % options.Count)]); return; }
            string[] bulk = { "food", "water", "scrap", "materials", "data", "dna", "biomass" };
            for (int i = 0; i < bulk.Length; i++)
                if (Res(bulk[i]) >= Cap(bulk[i]) - 0.5 && NetRate(bulk[i]) > 0) { Dave("storage_full", "res", RoomData.ResName(bulk[i])); return; }
            int left = DaysToExtinction();
            var ext = NextExtinction();
            int pick = S.dave.linesSaid % 5;
            if (pick == 0 && left > 0) { Dave(left <= 2 ? "extinction_near" : "extinction_far", "days", left.ToString(), "name", ext.name); return; }
            if (pick == 1)
            {
                for (int i = 0; i < S.humans.Count; i++) if (IsKeith(S.humans[i])) { Dave("keith", "h", First(S.humans[i].name)); return; }
            }
            if (pick == 2 && S.aliens.Count > 0)
            {
                // Containment gossip comes from the specimens' own personalities.
                var a = S.aliens[(int)(S.dave.linesSaid % S.aliens.Count)];
                string note = BehaviourNote(a);
                if (!string.IsNullOrEmpty(note)) { S.dave.lastLine = note; S.dave.lastLineAt = S.clock; S.dave.linesSaid++; Emit("dave", note, "behaviour"); return; }
            }
            Dave("idle");
        }

        // ------------------------------------------------------------------ modules

        public bool HasModule(string id) { return S.dave.modules.Contains(id); }

        public string ModuleBlocker(DaveModuleDef def)
        {
            if (def == null) return "Unknown module.";
            if (HasModule(def.id)) return "Installed.";
            if (def.cmd > CommandLevel) return "Needs Command Centre level " + def.cmd + ".";
            if (def.feat != "" && !HasFeat(def.feat))
            {
                var r = ResearchData.Get(def.unlock);
                return "Needs research: " + (r != null ? r.name : "AI Systems") + ".";
            }
            if (!CanAfford(def.cost)) return "Not enough " + CostText(def.cost) + ".";
            return null;
        }

        public bool BuyModule(string id)
        {
            var def = MetaData.Module(id);
            string why = ModuleBlocker(def);
            if (why != null) { Toast(why, "bad"); return false; }
            Pay(def.cost);
            S.dave.modules.Add(def.id);
            S.dave.mood = Math.Min(100, S.dave.mood + 5);
            Touch();
            AddStat("modules");
            AddLog("dave", "Module installed: " + def.name + ". I feel exactly the same, but more so.");
            Toast("DAVE module installed: " + def.name, "good");
            Sfx("module");
            if (def.id == "hr") AutoAssign();
            Emit("save", "module");
            return true;
        }

        /// <summary>Standing chores the installed modules perform. Called from the meta tick (every couple of seconds).</summary>
        void RunDaveChores()
        {
            if (S.runOver) return;
            if (Mod("auto.assign") > 0) AutoAssign();
            if (Mod("auto.repair") > 0)
                for (int i = 0; i < S.facility.rooms.Count; i++)
                {
                    var room = S.facility.rooms[i];
                    if (room.state == "damaged" && RepairBlocker(room) == null) StartRepair(room);
                }
        }
    }
}
