using System;
using System.Collections.Generic;

namespace Area69
{
    public sealed class TutorialStep
    {
        public string id, title, text, goal;
        /// <summary>What the UI should point at: "ack" | "room:reactor" | "build:genelab" | "dig" | "build:contain" | "battle" | "mutate" | "reveal" | "build:exphq" | "expedition" | "claim".</summary>
        public string target = "ack";
        public Dictionary<string, double> reward = new Dictionary<string, double>();
    }

    public static class Tutorial
    {
        static Dictionary<string, double> C(params object[] kv)
        {
            var d = new Dictionary<string, double>();
            for (int i = 0; i + 1 < kv.Length; i += 2) d[(string)kv[i]] = Convert.ToDouble(kv[i + 1]);
            return d;
        }

        /// <summary>
        /// The opening ten minutes. Every step is something the player does in the real game – there
        /// are no fake buttons – and each one pays for the next so nobody can get stuck.
        /// </summary>
        public static readonly List<TutorialStep> Steps = new List<TutorialStep>
        {
            new TutorialStep { id = "intro", title = "Welcome, Director", target = "ack", goal = "Meet DAVE",
                text = "Good morning, Director. I am DAVE: Defence, Administration and Vault Entity. The world has ended, the aliens have landed, the other AI has gone over to them, and you are the most senior member of staff left. I checked twice." },
            new TutorialStep { id = "repair", title = "Lights Would Be Nice", target = "room:reactor", goal = "Repair the Nuclear Reactor", reward = C("scrap", 60, "materials", 40),
                text = "First things first. The reactor is making the bad hum. Tap it and order a repair before the good hum is only a memory." },
            new TutorialStep { id = "genelab", title = "Irresponsible Science", target = "build:genelab", goal = "Build a Genetics Laboratory", reward = C("scrap", 50, "materials", 30, "dna", 20),
                text = "Power restored. Now, the reason this facility exists: building things that should not exist. Open the build menu and put a Genetics Laboratory somewhere it can't hurt anyone important." },
            new TutorialStep { id = "dig", title = "Room To Grow", target = "dig", goal = "Excavate a new cell", reward = C("scrap", 40),
                text = "We are out of floor. Fortunately there is plenty more underneath and to the sides. Tap a patch of rubble next to the facility to excavate it." },
            new TutorialStep { id = "contain", title = "Guest Accommodation", target = "build:contain", goal = "Build Alien Containment", reward = C("scrap", 80, "materials", 50),
                text = "Lovely hole. Now build Alien Containment in it. I'd like the cell ready before we have someone to put in it, for once." },
            new TutorialStep { id = "capture", title = "Something In The Vents", target = "battle", goal = "Catch whatever is in the vents", reward = C("dna", 25, "biomass", 30),
                text = "Speaking of which: something has been eating the Wi-Fi. It is in the vents and it is giggling. Send the staff to catch it. Gently. We need it in one piece." },
            new TutorialStep { id = "mutate", title = "Playing God (Badly)", target = "mutate", goal = "Start a mutation in the Genetics Laboratory",
                text = "A Wi-Fi Goblin! Our first specimen. Take it to the Genetics Laboratory, pick a catalyst and start a mutation. I'll show you the odds first. I'm not a monster. That's its job." },
            new TutorialStep { id = "reveal", title = "The Big Reveal", target = "reveal", goal = "Stabilise and reveal the mutation", reward = C("dna", 30, "data", 30),
                text = "While it cooks, you can steady the process yourself. Then open the chamber and see what we've made. Whatever comes out, we tell the staff it was intentional." },
            new TutorialStep { id = "exphq", title = "The Great Outdoors", target = "build:exphq", goal = "Build Expedition Headquarters", reward = C("food", 60, "water", 60),
                text = "Magnificent. Horrible, but magnificent. We'll need more DNA, more catalysts and more specimens, and those are all outside. Build an Expedition Headquarters. You may need to dig first." },
            new TutorialStep { id = "expedition", title = "Volunteers, Step Forward", target = "expedition", goal = "Send a squad on an expedition",
                text = "Pick a squad and send them to the ValuBarn. They'll be back shortly, and you don't have to watch. Do bring the goblin. It needs the exercise." },
            new TutorialStep { id = "claim", title = "Welcome Back", target = "claim", goal = "Collect the expedition report", reward = C("vouchers", 200, "materials", 60, "scrap", 60),
                text = "They're back, and most of them are the same shape. Open the report and collect what they found." },
            new TutorialStep { id = "extinction", title = "One More Thing", target = "ack", goal = "Hear the bad news", reward = C("vouchers", 150),
                text = "You're a natural. One small item: every seventh day, something tries to wipe us out. I call them Extinction Events, because that's what they are. The first is due on Day 7. Build, breed, mutate and come back tomorrow. I'll keep the lights on." },
        };
    }

    public sealed partial class Game
    {
        public bool TutorialDone { get { return S.tutorial >= Tutorial.Steps.Count; } }

        public TutorialStep TutorialStep { get { return TutorialDone ? null : Tutorial.Steps[Math.Max(0, S.tutorial)]; } }

        bool RoomReady(string def)
        {
            var r = RoomOfDef(def);
            return r != null && (r.state == "active" || r.state == "upgrading");
        }

        bool TutorialStepMet(string id)
        {
            switch (id)
            {
                case "repair": { var r = RoomOfDef("reactor"); return r == null || r.state != "damaged"; }
                case "genelab": return RoomReady("genelab");
                case "dig": return Stat("dug") >= 1 || RoomOfDef("contain") != null;
                case "contain": return RoomReady("contain");
                case "capture": return S.aliens.Count > 0;
                case "mutate": return CountJobs("mutate") > 0 || Stat("mutations") >= 1;
                case "reveal": return Stat("mutations") >= 1;
                case "exphq": return RoomReady("exphq");
                case "expedition": return Stat("exp.sent") >= 1;
                case "claim": return Stat("exp.claimed") >= 1;
                default: return false;      // "ack" steps wait for the player
            }
        }

        void UpdateTutorial()
        {
            int guard = 0;
            while (!TutorialDone && guard++ < 20)
            {
                var step = Tutorial.Steps[S.tutorial];
                if (step.target == "ack" || !TutorialStepMet(step.id)) break;
                CompleteTutorialStep(step);
            }
        }

        void CompleteTutorialStep(TutorialStep step)
        {
            Grant(step.reward, true);
            S.tutorial++;
            Touch();    // the time scale changes when the tutorial ends
            if (!quiet)
            {
                if (step.reward.Count > 0) Toast(step.goal + " — done. " + CostText(step.reward) + " received.", "good");
                Sfx("tutorial_step");
            }
            Emit("tutorial", TutorialDone ? "done" : Tutorial.Steps[S.tutorial].id);
            if (TutorialDone)
            {
                AddLog("dave", "Orientation complete. You are now fully qualified to be blamed for everything.");
                Emit("save", "tutorial");
            }
        }

        /// <summary>The player tapped "OK" on a step that only needs acknowledging.</summary>
        public void AckTutorial()
        {
            if (TutorialDone) return;
            var step = Tutorial.Steps[S.tutorial];
            if (step.target != "ack") return;
            CompleteTutorialStep(step);
            UpdateTutorial();
        }

        /// <summary>
        /// For returning players: jump straight to the open game, no worse off than somebody who sat through the
        /// orientation. Outstanding step rewards are paid, the reactor is repaired, and the starter Wi-Fi Goblin
        /// that the orientation would have had them catch is still owed: it is queued as a pending arrival
        /// (<see cref="GameState.arrivals"/>) and moves in by itself as soon as there is an Alien Containment cell
        /// for it. Nothing is built for the player and no room is placed where they might not want it.
        /// </summary>
        public void SkipTutorial()
        {
            int captureStep = Tutorial.Steps.FindIndex(s => s.id == "capture");
            // Skipped in the middle of the goblin fight: that fight still decides (FinishTutorialBattle), so the goblin
            // is not owed twice.
            bool fighting = S.battle != null && S.battle.kind == "tutorial";
            bool goblinOwed = !fighting && S.tutorial <= captureStep && S.aliens.Count == 0 && Stat("captures") < 1;
            while (!TutorialDone) { Grant(Tutorial.Steps[S.tutorial].reward, true); S.tutorial++; }
            var reactor = RoomOfDef("reactor");
            if (reactor != null && reactor.state == "damaged" && !JobInRoom(reactor.id, "repair")) FinishRepairRoom(reactor);
            if (goblinOwed) OweStarterGoblin();
            Touch();
            DeliverArrivals();
            Emit("tutorial", "done");
            Emit("save", "tutorial");
        }

        void OweStarterGoblin()
        {
            // Its own seed, so being owed a goblin does not disturb the facility's random stream.
            S.arrivals.Add(new PendingArrival { species = "goblin", level = 1, origin = "the vents", seed = Rng.Mix(S.seed, 0x60B11Eu), note = "tutorial" });
            AddLog("dave", "Orientation skipped. One item you missed: something in the vents is eating the Wi-Fi. Build Alien Containment and it will move in by itself.");
        }

        /// <summary>Specimens owed to the facility that are waiting for a containment cell (see <see cref="SkipTutorial"/>).</summary>
        public int ArrivalsWaiting { get { return S.arrivals.Count; } }

        /// <summary>One line on what is waiting to move in and what it is waiting for ("" when nothing is).</summary>
        public string ArrivalsNote()
        {
            if (S.arrivals.Count == 0) return "";
            var sp = SpeciesData.Get(S.arrivals[0].species);
            string what = S.arrivals.Count == 1 ? "A " + (sp != null ? sp.name : "specimen") + " is" : Fmt.Plural(S.arrivals.Count, "specimen") + " are";
            return what + " waiting to move in. " + (RoomWithFunc("contain") == null ? "Build Alien Containment." : "Containment is full: make room.");
        }

        /// <summary>
        /// Hands over every owed specimen there is now a cell for, oldest first. Called whenever timed work completes
        /// (so a finished Alien Containment is noticed at once) and costs nothing while nothing is owed.
        /// </summary>
        void DeliverArrivals()
        {
            while (S.arrivals.Count > 0)
            {
                if (EmptiestContainment() < 0 || !HasAlienSpace()) return;
                var owed = S.arrivals[0];
                S.arrivals.RemoveAt(0);
                var a = NewAlien(owed.species, new Rng(owed.seed), owed.origin, owed.level);
                if (a == null || !AddAlien(a, false)) continue;
                var sp = SpeciesData.Get(a.species);
                string species = sp != null ? sp.name : "specimen";
                if (owed.note == "tutorial")
                {
                    AddStat("captures");
                    AddLog("discovery", "The thing that was eating the Wi-Fi has moved into the new containment cell of its own accord. The staff have named it " + a.name + ". It is " + Fmt.WithA(species) + ".");
                    if (!quiet) { Toast(a.name + " " + Fmt.WithThe(species) + " has moved into containment.", "good"); Sfx("capture"); }
                    Dave("capture_success", "a", a.name, "species", species);
                }
                else
                {
                    AddLog("discovery", a.name + " (" + species + ") has been admitted to containment.");
                    if (!quiet) Toast(a.name + " " + Fmt.WithThe(species) + " has arrived.", "good");
                }
                Emit("save", "arrival");
            }
        }

        void FinishTutorialBattle(Battle b, BattleOutcome o)
        {
            if (!o.won)
            {
                // No penalty and no injuries: the goblin simply laughs at everyone and the player can try again.
                for (int i = 0; i < S.battle.squad.Count; i++) HealUnit(S.battle.squad[i]);
                o.headline = "It Got Away";
                if (TutorialDone)
                {
                    // The orientation was skipped during this fight, so there is no rematch: the goblin is owed, as
                    // SkipTutorial would have owed it, and moves in by itself.
                    if (S.aliens.Count == 0 && Stat("captures") < 1) { OweStarterGoblin(); DeliverArrivals(); }
                    o.lines.Add("The goblin escaped back into the vents, giggling. It will come back by itself and move into Alien Containment once there is a cell for it.");
                    return;
                }
                o.lines.Add("The goblin escaped back into the vents, giggling. Nobody was hurt except professionally. Try again.");
                return;
            }
            var rng = new Rng(Rng.Mix(S.battle.seed, 7));
            var a = NewAlien("goblin", rng, "the vents", 1);
            if (a != null && AddAlien(a, true))
            {
                o.capturedAlienId = a.id;
                AddStat("captures");
                o.headline = "Specimen Captured";
                o.lines.Add("Captured! The staff have named it " + a.name + ". It's a Wi-Fi Goblin, and it's already tried to eat the router.");
                Dave("capture_success", "a", a.name, "species", "Wi-Fi Goblin");
                Sfx("capture");
            }
            UpdateTutorial();
        }
    }
}
