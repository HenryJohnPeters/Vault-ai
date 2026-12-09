using System;
using System.Collections.Generic;
using System.Globalization;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// The mutation laboratory. Left: the subject and the tanks (running experiments with their timers). Middle: the
    /// catalyst shelf. Right: the forecast for that subject and catalyst, straight from Game.PreviewMutation, and the
    /// button that commits. A running tank can be steadied once (the stabiliser mini-game, needle or checklist) and a
    /// finished one is opened with a reveal ceremony that takes over the screen.
    /// </summary>
    public sealed partial class UiApp
    {
        int genSel = -1;
        string genCat = "";

        /// <summary>Opens the laboratory with a specimen already on the table.</summary>
        public void OpenGenetics(int alienId)
        {
            if (G != null && G.AlienById(alienId) != null) genSel = alienId;
            Go("genetics");
        }

        bool GeneticsBack()
        {
            if (RevealBuilding) { revT0 = Time - RevealBuildUp - 1; return true; }   // first Back opens the tank; nobody should miss the result
            if (revRes != null) { CloseReveal(); return true; }
            return false;
        }

        // ------------------------------------------------------------------ the laboratory

        Alien GeneticsSubject()
        {
            var a = G.AlienById(genSel);
            if (a != null) return a;
            for (int i = 0; i < G.S.aliens.Count; i++) if (G.UnitReady(Game.Ref(G.S.aliens[i]))) { a = G.S.aliens[i]; break; }
            if (a == null && G.S.aliens.Count > 0) a = G.S.aliens[0];
            genSel = a != null ? a.id : -1;
            return a;
        }

        CatalystDef GeneticsCatalyst(Alien subject)
        {
            var c = GeneData.Catalyst(genCat);
            if (c != null && G.CatalystUnlocked(c)) return c;
            CatalystDef firstUnlocked = null;
            c = null;
            for (int i = 0; i < GeneData.Catalysts.Count; i++)
            {
                var k = GeneData.Catalysts[i];
                if (!G.CatalystUnlocked(k)) continue;
                if (firstUnlocked == null) firstUnlocked = k;
                if (c == null && k.instab > 0 && G.Stock(k.id) > 0) c = k;
            }
            c = c ?? firstUnlocked ?? GeneData.Catalysts[0];
            genCat = c.id;
            return c;
        }

        List<Job> MutationJobs()
        {
            var l = new List<Job>();
            for (int i = 0; i < G.S.jobs.Count; i++) if (G.S.jobs[i].kind == "mutate") l.Add(G.S.jobs[i]);
            return l;
        }

        static int OutcomeTotal()
        {
            int n = 0;
            for (int i = 0; i < GeneData.Catalysts.Count; i++) n += GeneData.Catalysts[i].targets.Count;
            return n;
        }

        int OutcomesKnown(CatalystDef c)
        {
            int n = 0;
            for (int i = 0; i < c.targets.Count; i++) if (G.S.codex.outcomes.ContainsKey(c.id + ">" + c.targets[i].gene)) n++;
            return n;
        }

        VNode GeneticsScreen()
        {
            if (revRes != null)
            {
                if (G.AlienById(revRes.alienId) == null) CloseReveal();
                else return RevealCeremony();
            }
            var S = G.S;
            var subject = GeneticsSubject();
            var cat = GeneticsCatalyst(subject);
            var jobs = MutationJobs();
            int slots = G.MutationSlots();
            int ready = 0;
            for (int i = 0; i < jobs.Count; i++) if (jobs[i].done) ready++;
            string sub = slots == 0 ? "No working laboratory" : "Tanks " + jobs.Count + " / " + slots + " in use" + (ready > 0 ? "  ·  " + ready + " ready to open" : "");

            bool wide = CanvasWidth >= 1480;
            float leftW = wide ? 360 : 330, rightW = wide ? 470 : 410;

            // During orientation the coach lives in the bottom-left corner: keep that corner clear of anything to press.
            float dock = G.TutorialDone ? 0 : Theme.Touch + 12;
            var body = V.Row(null,
                GeneticsLeft(subject, jobs, slots).St(new Style().W(leftW).Margin(0, 0, 0, dock)),
                GeneticsShelf(cat).St(new Style().Grow(1).Shrink(1).Basis(0).Margin(12, 0, 12, dock)),
                GeneticsForecast(subject, cat).St(new Style().W(rightW))).St(new Style().Grow(1).Shrink(1).Basis(0));

            return Kit.Screen("Genetics Laboratory", sub, body,
                ResStrip("dna"),
                Kit.IconBtn("btn.gen.codex", "codex", () => Go("codex", "genes"), 0, null, null, true).St(new Style().Margin(8, 0, 0, 0)));
        }

        // ---- left: subject + tanks

        VNode GeneticsLeft(Alien subject, List<Job> jobs, int slots)
        {
            var col = V.Box(null);
            var panel = V.Box("panel").St(new Style().Pad(12));
            panel.Add(Kit.Heading("Subject", subject != null ? "File " + FileNumber(subject) : null));
            if (subject == null)
            {
                panel.Add(Kit.Empty("aliens", "Nobody On The Table", "The lab is spotless, fully staffed and has nothing to experiment on. Morale among the scientists is dangerously high."));
            }
            else
            {
                var st = G.AlienStats(subject);
                int sid = subject.id;
                string tone; string state = Kit.SpecimenState(G, subject, out tone);
                panel.Add(V.Row(null,
                    Kit.Photo(Kit.AlienArt(G, subject, 104, 100, true), 116, 116, Kit.ElementColour(st.element)),
                    V.Box(null,
                        V.Text(subject.name, "t-bold t-wrap").St(new Style().Font(FontId.Bold, Theme.Fs(subject.name.Length > 11 ? 19 : 23))),
                        V.Text(G.SpeciesName(subject), "t-sm c-dim t-cut"),
                        V.Row("row", V.Row("badge badge-hazard", V.Text("L" + subject.level)).St(new Style().Margin(0, 0, 6, 0)), Kit.ElementTag(st.element).St(new Style().Self(Align.Center))).St(new Style().Margin(0, 6, 0, 0)),
                        V.Row("row", tone == "info" ? null : Kit.Icon(Theme.ToneIcon(tone), 16, Theme.Tone(tone)).St(new Style().Margin(0, 0, 4, 0)),
                            V.Text(state, "t-bold t-cut").St(new Style().Color(tone == "info" ? Theme.Good : Theme.Tone(tone)).Font(FontId.Bold, Theme.Fs(15)))).St(new Style().Margin(0, 6, 0, 0)))
                        .St(new Style().Grow(1).Shrink(1).Basis(0).Margin(12, 0, 0, 0))));
                panel.Add(Kit.Meter("Instability", subject.instability, Kit.InstabColour(subject.instability), subject.instability >= Game.InstabilityWobbleFrom ? "warn" : "dna", Math.Round(subject.instability) + "%").St(new Style().Margin(0, 8, 0, 0)));
                panel.Add(V.Row(null,
                    Kit.Grow(Kit.Secondary("btn.mutate.subject", "Change", PickGeneticsSubject, "swap")),
                    Kit.Gap(8),
                    Kit.IconBtn("btn.mutate.file", "report", () => OpenSpecimen(sid))).St(new Style().Margin(0, 8, 0, 0)));
            }

            // tanks (first while orientation is running, so the coach's panel never sits on the tank it is talking about)
            bool tanksFirst = !G.TutorialDone && jobs.Count > 0;
            var tanks = V.Box("panel").St(new Style().Pad(12).Grow(1).Shrink(1).Basis(0));
            tanks.Add(Kit.Heading("Tanks", slots == 0 ? "none" : jobs.Count + " / " + slots, jobs.Count >= slots ? Theme.Hazard : Theme.Good));
            var list = V.Box(null);
            for (int i = 0; i < jobs.Count; i++) list.Add(TankRow(jobs[i]));
            for (int i = jobs.Count; i < slots; i++)
                list.Add(V.Row("panel-inset",
                    V.Art((p, w, h, t) => GenDraw.Tank(p, w, h, Theme.Teal, 0, 0), "tank.empty", 34, 46),
                    V.Text("Tank " + (i + 1) + ": empty and humming", "t-sm c-faint t-wrap").St(new Style().Margin(10, 0, 0, 0).Grow(1).Shrink(1).Basis(0))).Key("empty" + i).St(new Style().Al(Align.Center).Margin(0, 3).Pad(10, 6)));
            if (slots == 0) list.Add(Kit.Blocker("No laboratory is running. Check its power, its staff and whether anybody built one."));
            else if (jobs.Count == 0) list.Add(Kit.Dim("Nothing cooking. Choose a catalyst and commit some science.").St(new Style().Margin(0, 6, 0, 0)));
            tanks.Add(V.Scroll(null, list).Key("gen.tanks").St(new Style().Grow(1).Shrink(1).Basis(0)));
            if (tanksFirst) { col.Add(tanks); col.Add(panel.St(new Style().Margin(0, 10, 0, 0))); }
            else { col.Add(panel); col.Add(tanks.St(new Style().Margin(0, 10, 0, 0))); }
            return col;
        }

        VNode TankRow(Job j)
        {
            var a = G.AlienRef(j.unit);
            var c = GeneData.Catalyst(j.def);
            int jid = j.id;
            Col liquid = c != null ? Kit.CatalystColour(c.kind) : Theme.Teal;
            var info = V.Box(null,
                V.Text(a != null ? a.name : "Somebody", "t-bold t-cut"),
                V.Text(c != null ? c.name : "Unknown catalyst", "t-cut c-dim").St(new Style().Font(FontId.Body, Theme.Fs(14))),
                Kit.JobBar(G, j, j.done ? Theme.Good : liquid, 18).St(new Style().Margin(0, 4, 0, 0))).St(new Style().Grow(1).Shrink(1).Basis(0).Margin(10, 0, 0, 0));
            var top = V.Row(null, Kit.SpecimenThumb(G, a, 52), info).St(new Style().Al(Align.Center));
            var row = V.Box("panel-inset", top).Key("job" + j.id).St(new Style().Margin(0, 3).Pad(10, 8));
            if (j.done) row.St(new Style().Border(2, Theme.Good));
            var buttons = V.Row(null).St(new Style().Margin(0, 8, 0, 0));
            if (!j.bonusUsed)
                buttons.Add(Kit.Grow(Kit.Btn("btn.stabilise." + j.id, "Steady It", () => OpenStabiliser(jid), j.done ? "ghost" : "secondary", "shield").St(new Style().Pad(10, 4))));
            else
                buttons.Add(V.Row("row", Kit.Icon("check", 18, Theme.Good).St(new Style().Margin(0, 0, 6, 0)),
                    V.Text("Steadied " + Fmt.Pct(j.bonus), "t-sm c-good")).St(new Style().Grow(1).Shrink(1).Basis(0).Min(null, j.done ? Theme.Touch : 30)));
            if (j.done)
            {
                var reveal = Kit.Primary("btn.reveal." + j.id, "Open Tank", () => RevealJob(jid), "dna").St(new Style().Pad(10, 4));
                if (!Theme.ReducedMotion) reveal.anim = "pulse";
                buttons.Add(Kit.Gap(8));
                buttons.Add(Kit.Grow(reveal));
            }
            row.Add(buttons);
            return row;
        }

        void PickGeneticsSubject()
        {
            PickSpecimen("Choose A Subject", "Volunteers only. DAVE has defined 'volunteer' quite broadly.",
                a => a.busy == "loose" ? a.name + " is loose. Catch it first." : G.UnitReady(Game.Ref(a)) ? null : a.name + " isn't available just now.",
                a => "Instability " + Math.Round(a.instability) + "%",
                a => { genSel = a.id; }, genSel);
        }

        // ---- middle: the catalyst shelf

        VNode GeneticsShelf(CatalystDef selected)
        {
            var col = V.Box("panel").St(new Style().Pad(12));
            int known = G.S.codex.outcomes.Count, total = OutcomeTotal();
            col.Add(Kit.Heading("Catalyst shelf", known + " / " + total + " outcomes known"));
            var list = V.Box(null);
            for (int i = 0; i < GeneData.Catalysts.Count; i++)
            {
                var c = GeneData.Catalysts[i];
                string cid = c.id;
                bool unlocked = G.CatalystUnlocked(c);
                int stock = G.Stock(c.id);
                Col kc = Kit.CatalystColour(c.kind);
                bool on = c.id == selected.id;
                string line = unlocked
                    ? Kit.CatalystKindName(c.kind) + "  ·  " + (c.instab > 0 ? "instability +" + Math.Round(c.instab) : "instability " + Math.Round(c.instab)) + "  ·  " + c.dna + " DNA"
                    : G.SynthBlocker(c);
                var icon = V.Box(null, Kit.Icon(unlocked ? Kit.CatalystIcon(c.kind) : "lock", 26, unlocked ? kc : Theme.Faint)).St(new Style().Size(46, 46).Center().Radius(10).Bg(Theme.Bg0).Border(2, unlocked ? kc : Theme.LineSoft));
                VNode trailing = !unlocked ? null
                    : stock > 0 ? (VNode)V.Text("×" + stock, "badge badge-hazard")
                    : V.Text("none", "t-sm c-faint");
                var text = V.Box(null,
                    V.Text(c.name, "t-bold t-cut"),
                    V.Text(line, "t-cut").St(new Style().Font(FontId.Body, Theme.Fs(14)).Color(unlocked ? Theme.Dim : Theme.Hazard)))
                    .St(new Style().Grow(1).Shrink(1).Basis(0).Margin(10, 0, 8, 0));
                var row = V.Button("btn-row" + (on ? " btn-row-on" : ""), null, icon, text, trailing).Id("cat." + c.id);
                row.St(new Style().Margin(0, 3).Pad(8, 6));
                Kit.Wire(row, () => { genCat = cid; }, unlocked ? null : line);
                list.Add(row);
            }
            col.Add(Kit.ScrollY("gen.shelf", list));

            // mixing another dose of the selected catalyst
            string synthWhy = G.SynthBlocker(selected);
            string sid = selected.id;
            var mix = V.Row("panel-inset",
                V.Box(null,
                    V.Text("MIX ONE DOSE", "t-cap"),
                    selected.craft.Count > 0 ? Kit.CostRow(G, selected.craft).St(new Style().Margin(0, 2, 0, 0)) : V.Text("Cannot be mixed here", "t-sm c-dim")).St(new Style().Grow(1).Shrink(1).Basis(0)),
                Kit.Secondary("btn.mutate.synth", "Synthesise", () => { if (G.Synthesise(sid)) Toast("One dose of " + GeneData.Catalyst(sid).name + ", freshly mixed. Do not lick the spoon.", "good"); }, "plus", synthWhy).St(new Style().Margin(8, 0, 0, 0).Pad(14, 4)))
                .St(new Style().Al(Align.Center).Margin(0, 8, 0, 0).Pad(10, 6));
            col.Add(mix);
            return col;
        }

        // ---- right: the forecast

        bool GeneNameKnown(GeneOdds o) { return o.known || G.S.codex.genes.ContainsKey(o.gene); }

        VNode GeneticsForecast(Alien subject, CatalystDef c)
        {
            var col = V.Box("panel").St(new Style().Pad(12));
            Col kc = Kit.CatalystColour(c.kind);
            col.Add(V.Row(null,
                V.Text(c.name, "t-h3 t-wrap").St(new Style().Grow(1).Shrink(1).Basis(0)),
                Kit.Tag(Kit.CatalystKindName(c.kind), kc, Kit.CatalystIcon(c.kind)).St(new Style().Self(Align.Start).Margin(8, 3, 0, 0))).St(new Style().Al(Align.Start)));
            // with large text on, the flavour line and the per-slot summary make way for the odds themselves
            bool roomy = Theme.TextScale <= 1f;
            if (roomy) col.Add(Kit.Para(c.desc, "t-type-sm c-dim").St(new Style().Margin(0, 2, 0, 6)));
            else col.Add(Kit.Gap(6));

            if (subject == null)
            {
                col.Add(V.Spacer());
                col.Add(Kit.Blocker("No subject. Acquire a specimen first: expeditions bring them back, more or less willingly."));
                col.Add(Kit.Primary("btn.mutate.start", "Start Mutation", null, "dna", "Choose a specimen and a catalyst.").St(new Style().Margin(0, 8, 0, 0)));
                return col;
            }

            var p = G.PreviewMutation(subject, c.id);
            int stock = G.Stock(c.id);
            string cid = c.id;
            int sid = subject.id;

            if (c.instab <= 0)
            {
                // serum: no gene changes, only calm
                float after = Math.Max(0, subject.instability + c.instab);
                col.Add(Kit.Heading("Effect on " + subject.name));
                col.Add(V.Box("panel-inset",
                    Kit.Para("No new gene. The genome is talked down from the ledge.", "t-sm c-dim"),
                    Kit.Meter("Now", subject.instability, Kit.InstabColour(subject.instability), "dna", Math.Round(subject.instability) + "%").St(new Style().Margin(0, 6, 0, 0)),
                    Kit.Meter("After", after, Kit.InstabColour(after), "check", Math.Round(after) + "%")));
                col.Add(V.Spacer());
            }
            else
            {
                // per-slot totals
                var bySlot = new Dictionary<string, float>();
                float max = 0.0001f;
                for (int i = 0; i < p.odds.Count; i++)
                {
                    float cur; bySlot.TryGetValue(p.odds[i].slot, out cur);
                    bySlot[p.odds[i].slot] = cur + p.odds[i].chance;
                    if (p.odds[i].chance > max) max = p.odds[i].chance;
                }
                col.Add(Kit.Heading("Forecast", Fmt.Plural(p.odds.Count, "possible outcome")));
                var chips = V.Row(null).St(new Style().Wrap());
                for (int i = 0; i < GeneData.Slots.Length; i++)
                {
                    float v;
                    if (!bySlot.TryGetValue(GeneData.Slots[i], out v) || v <= 0) continue;
                    chips.Add(V.Row("chip", V.Text(GeneData.SlotNames[GeneData.Slots[i]] + " ", "t-sm c-dim"), V.Text(Kit.Chance(v), "t-bold").St(new Style().Font(FontId.Bold, Theme.Fs(16)))).Key(GeneData.Slots[i]).St(new Style().Margin(0, 0, 6, 6).Pad(8, 2)));
                }
                if (roomy) col.Add(chips);
                var odds = V.Box(null);
                for (int i = 0; i < p.odds.Count; i++)
                {
                    var o = p.odds[i];
                    bool named = GeneNameKnown(o);
                    string note = o.known ? "seen from this catalyst" : named ? "never yet from this catalyst" : "nobody knows what this is";
                    odds.Add(Kit.OddsRow("o" + o.slot + "." + o.gene, GeneData.Get(o.gene), !named, GeneData.SlotNames[o.slot], o.chance, max, note));
                }
                if (p.odds.Count == 0) odds.Add(Kit.Dim("Nothing this catalyst does would change " + subject.name + ". Impressive, in a way."));
                col.Add(V.Scroll("panel-inset", odds).Key("gen.odds." + c.id).St(new Style().Grow(1).Shrink(1).Basis(0).Pad(10, 4)));

                float instAfter = Math.Min(100, subject.instability + p.instabGain);
                col.Add(V.Row(null,
                    Kit.StatBox("Side effect", Kit.Chance(p.sideChance), p.sideChance >= 0.3f ? Theme.Bad : (Col?)null),
                    Kit.StatBox("Rare gene", Kit.Chance(p.rareChance), Theme.Rarity(2)),
                    Kit.StatBox("Instability", "+" + Math.Round(p.instabGain), Kit.InstabColour(instAfter), "to " + Math.Round(instAfter) + "%").St(new Style().Margin(0, 0, 0, 6)))
                    .St(new Style().Margin(0, 8, 0, 0)));
            }

            // cost: one dose, some DNA, some time
            var cost = V.Row(null).St(new Style().Wrap().Al(Align.Center).Margin(0, 2, 0, 0));
            var dose = V.Row("chip", Kit.Icon(Kit.CatalystIcon(c.kind), 20, kc).St(new Style().Margin(0, 0, 6, 0))).Key("dose").St(new Style().Margin(0, 2, 6, 2).Border(2, stock > 0 ? Theme.LineSoft : Theme.Bad));
            dose.Add(V.Text(stock > 0 ? "1 dose (of " + stock + ")" : "0/1 dose", "t-num").St(new Style().Color(stock > 0 ? Theme.Text : Theme.Bad)));
            if (stock <= 0) dose.Add(Kit.Icon("cross", 16, Theme.Bad).St(new Style().Margin(4, 0, 0, 0)));
            cost.Add(dose);
            var dnaOnly = new Dictionary<string, double>();
            double dna; if (p.cost.TryGetValue("dna", out dna)) dnaOnly["dna"] = dna;
            cost.Add(Kit.CostRow(G, dnaOnly, null, p.seconds).Key("dna"));
            col.Add(cost);
            if (p.blocker != null) col.Add(Kit.Blocker(p.blocker));
            col.Add(Kit.Primary("btn.mutate.start", c.instab <= 0 ? "Administer Serum" : "Start Mutation", () =>
            {
                var a = G.AlienById(sid);
                if (a == null) return;
                var j = G.StartMutation(a, cid);
                if (j != null)
                {
                    Toast(a.name + " is in the tank. You can steady the process while it cooks.", "good");
                    Track("mutation_start", "catalyst", cid);
                }
            }, "dna", p.blocker).St(new Style().Margin(0, 8, 0, 0)));
            return col;
        }

        /// <summary>The node the coach points at for the "mutate" and "reveal" orientation steps.</summary>
        string GeneticsTutorialTarget()
        {
            if (G == null) return null;
            if (ModalOpen("stabilise"))
            {
                if (stabMode == "") return Theme.ReducedMotion ? "btn.stab.calm" : "btn.stab.needle";
                if (stabMode == "done") return "btn.stab.done";
                if (stabMode == "calm" && !calmReading && !calmRoundOver) return "btn.stab.v" + calmSeq[Math.Min(calmPos, calmSeq.Length - 1)];
                return "btn.stab.tap";
            }
            if (ModalCount > 0) return null;
            var jobs = MutationJobs();
            for (int i = 0; i < jobs.Count; i++) if (jobs[i].done) return "btn.reveal." + jobs[i].id;
            for (int i = 0; i < jobs.Count; i++) if (!jobs[i].bonusUsed) return "btn.stabilise." + jobs[i].id;   // something to do while it cooks
            if (jobs.Count > 0) return null;       // cooking: nothing to press until it is done
            var subject = G.AlienById(genSel);
            var c = GeneData.Catalyst(genCat);
            if (subject == null || c == null) return "btn.mutate.start";
            var p = G.PreviewMutation(subject, c.id);
            if (p.blocker != null && G.Stock(c.id) <= 0 && G.SynthBlocker(c) == null) return "btn.mutate.synth";
            return "btn.mutate.start";
        }

        // ------------------------------------------------------------------ the stabiliser

        const int StabRounds = 4, CalmRounds = 3;
        const float StabCore = 0.4f;                 // the bright middle of the band, as a fraction of its width
        static readonly float[] stabWidths = { 0.26f, 0.22f, 0.18f, 0.15f };
        static readonly float[] stabSpeeds = { 0.50f, 0.62f, 0.76f, 0.90f };   // sweeps per second
        static readonly string[] valveNames = { "Coolant", "Enzyme", "Buffer", "Vent" };
        static readonly string[] valveIcons = { "water", "biomass", "shield", "up" };

        int stabJob = -1;
        string stabMode = "";          // "" (briefing) | needle | calm | done
        int stabRound;
        readonly List<float> stabScores = new List<float>();
        double stabT0;
        float stabLocked = -1;         // where the needle was stopped this round (-1 = still moving)
        float stabCentre, stabWidth, stabSpeed;
        bool stabSubmitted;
        float stabFinal;
        int[] calmSeq = new int[0];
        int calmPos, calmHits;
        bool calmReading, calmRoundOver;
        readonly List<bool> calmMarks = new List<bool>();

        /// <summary>Where the needle is at a given app time (0..1 along the gauge): a steady back-and-forth sweep.</summary>
        public float StabiliserNeedleAt(double time)
        {
            double ph = (time - stabT0) * stabSpeed;
            ph -= Math.Floor(ph / 2.0) * 2.0;
            return (float)(ph < 1.0 ? ph : 2.0 - ph);
        }

        /// <summary>The middle of the green band this round (0..1 along the gauge).</summary>
        public float StabiliserZoneCentre { get { return stabCentre; } }
        public float StabiliserZoneWidth { get { return stabWidth; } }
        /// <summary>"" | needle | calm | done: which view of the stabiliser is showing.</summary>
        public string StabiliserMode { get { return ModalOpen("stabilise") ? stabMode : "none"; } }

        /// <summary>One round's mark: 1 inside the bright core, 0.7 to 1 across the rest of the band, falling to 0 a band-width outside.</summary>
        public static float StabiliserScore(float pos, float centre, float width)
        {
            float half = Math.Max(0.001f, width / 2f), d = Math.Abs(pos - centre);
            if (d <= half * StabCore) return 1f;
            if (d <= half) return 1f - 0.3f * (d - half * StabCore) / (half * (1f - StabCore));
            if (d <= half * 2f) return 0.7f * (1f - (d - half) / half);
            return 0f;
        }

        public void OpenStabiliser(int jobId)
        {
            var j = G.JobById(jobId);
            if (j == null || j.kind != "mutate") return;
            if (j.bonusUsed) { Toast("This experiment has already been steadied. One go each. Those are the rules, and DAVE wrote them.", "bad"); return; }
            stabJob = jobId; stabMode = ""; stabRound = 0; stabScores.Clear(); stabLocked = -1; stabSubmitted = false; stabFinal = 0;
            OpenDialog("stabilise", StabiliserDialog, false, StabiliserClosed);
        }

        /// <summary>Leaving part-way counts the rounds not played as misses: one attempt per experiment means one.</summary>
        void StabiliserClosed()
        {
            if (G == null || stabSubmitted || (stabMode != "needle" && stabMode != "calm")) return;
            SubmitStabiliser(stabMode == "needle" ? StabRounds : CalmRounds);
            Toast("Stabilisation abandoned part-way: " + Fmt.Pct(stabFinal) + " recorded.", "warn");
        }

        void SubmitStabiliser(int rounds)
        {
            float sum = 0;
            for (int i = 0; i < stabScores.Count; i++) sum += stabScores[i];
            stabFinal = rounds <= 0 ? 0 : Math.Max(0f, Math.Min(1f, sum / rounds));
            // a clean sheet is a clean sheet: do not let rounding rob a faultless run
            if (stabScores.Count == rounds && stabFinal > 0.995f) stabFinal = 1f;
            var j = G.JobById(stabJob);
            stabSubmitted = true;
            if (j != null && G.Stabilise(j, stabFinal))
            {
                P.Sfx(stabFinal >= Game.StabilisePerfect ? "skill" : "ui_stamp");
                if (Prefs.haptics) P.Haptic(stabFinal >= Game.StabilisePerfect ? "success" : "light");
                Track("stabilise", "score", Math.Round(stabFinal * 100).ToString(CultureInfo.InvariantCulture));
            }
        }

        void StartNeedleRound()
        {
            var j = G.JobById(stabJob);
            var rng = new Rng(Rng.Mix(j != null ? j.seed : 1u, (uint)(stabRound + 11)));
            stabWidth = stabWidths[Math.Min(stabRound, stabWidths.Length - 1)];
            stabSpeed = stabSpeeds[Math.Min(stabRound, stabSpeeds.Length - 1)];
            stabCentre = 0.22f + rng.Float() * 0.56f;
            stabLocked = -1;
            stabT0 = Time;
        }

        void StartCalmRound()
        {
            var j = G.JobById(stabJob);
            var rng = new Rng(Rng.Mix(j != null ? j.seed : 1u, (uint)(stabRound + 71)));
            calmSeq = new int[3 + stabRound];
            for (int i = 0; i < calmSeq.Length; i++)
            {
                int v = rng.Range(0, valveNames.Length);
                if (i > 0 && v == calmSeq[i - 1]) v = (v + 1 + rng.Range(0, valveNames.Length - 1)) % valveNames.Length;   // never the same valve twice running
                calmSeq[i] = v;
            }
            calmPos = 0; calmHits = 0; calmReading = true; calmRoundOver = false; calmMarks.Clear();
        }

        void StabiliserTap()
        {
            if (stabMode == "needle")
            {
                if (stabLocked < 0)
                {
                    stabLocked = StabiliserNeedleAt(Time);
                    float s = StabiliserScore(stabLocked, stabCentre, stabWidth);
                    stabScores.Add(s);
                    P.Sfx(s >= 1f ? "skill" : s > 0 ? "ui_tick" : "ui_error");
                    if (Prefs.haptics) P.Haptic(s >= 1f ? "medium" : "light");
                    if (stabScores.Count >= StabRounds) { SubmitStabiliser(StabRounds); stabMode = "done"; }
                }
                else { stabRound++; StartNeedleRound(); }
            }
            else if (stabMode == "calm")
            {
                if (calmReading) { calmReading = false; return; }
                if (!calmRoundOver) return;
                stabRound++;
                if (stabRound >= CalmRounds) { SubmitStabiliser(CalmRounds); stabMode = "done"; }
                else StartCalmRound();
            }
        }

        void CalmValve(int v)
        {
            if (stabMode != "calm" || calmReading || calmRoundOver || calmPos >= calmSeq.Length) return;
            bool ok = calmSeq[calmPos] == v;
            calmMarks.Add(ok);
            if (ok) calmHits++;
            P.Sfx(ok ? "ui_tick" : "ui_error");
            calmPos++;
            if (calmPos >= calmSeq.Length)
            {
                stabScores.Add(calmHits / (float)calmSeq.Length);
                calmRoundOver = true;
                if (stabRound + 1 >= CalmRounds) { stabRound++; SubmitStabiliser(CalmRounds); stabMode = "done"; }
            }
        }

        VNode RiskCompare(string label, string now, string best, bool better)
        {
            return V.Row("row",
                Kit.Cut(label, "t-sm c-dim"),
                V.Text(now, "t-bold t-right").St(new Style().W(Theme.Fs(96))),
                Kit.Icon("right", 16, Theme.Faint).St(new Style().Margin(8, 0, 8, 0)),
                V.Text(best, "t-bold t-right").St(new Style().W(Theme.Fs(96)).Color(better ? Theme.Good : Theme.Text))).St(new Style().Min(null, 32));
        }

        VNode StabiliserDialog()
        {
            if (G == null) return null;
            var j = G.JobById(stabJob);
            if (j == null) return Kit.Dialog("Tank Already Opened", Kit.Para("That experiment is over. The moment for steady hands has passed."), Kit.Primary("btn.stab.done", "Fair Enough", () => CloseModal("stabilise")));
            var a = G.AlienRef(j.unit);
            string name = a != null ? a.name : "the subject";
            float w = Math.Min(760, CanvasWidth - 80);
            VNode d;

            if (stabMode == "")
            {
                float s0, r0, g0, s1, r1, g1;
                G.MutationRisks(j, 0f, out s0, out r0, out g0);
                G.MutationRisks(j, 1f, out s1, out r1, out g1);
                var body = V.Box(null,
                    Kit.Para("While " + name + " cooks you may steady the process by hand, once. It is optional: the experiment finishes either way. Here is what a faultless run is worth.", "t-body c-dim"),
                    V.Box("panel-inset",
                        V.Row("row", V.Spacer(), V.Text("LEFT ALONE", "t-cap t-right").St(new Style().W(Theme.Fs(96))), Kit.Gap(32), V.Text("PERFECT RUN", "t-cap t-right").St(new Style().W(Theme.Fs(96)))),
                        RiskCompare("Instability gained", "+" + Kit.Signed1(g0).Substring(1), "+" + Kit.Signed1(g1).Substring(1), g1 < g0),
                        RiskCompare("Side-effect chance", Kit.Chance(s0), Kit.Chance(s1), s1 < s0),
                        RiskCompare("Rare gene chance", Kit.Chance(r0), Kit.Chance(r1), r1 > r0)).St(new Style().Margin(0, 10, 0, 10)),
                    Kit.Para(Theme.ReducedMotion
                        ? "Reduced motion is on, so the Checklist is offered first: no moving parts and no timer. The needle is still there if you want it."
                        : "The Needle is a timing game with moving parts. The Checklist is a calm memory version with no timer. Both can earn a perfect score.", "t-sm c-dim"),
                    Kit.Para("Leaving part-way counts the rounds you skipped as misses.", "t-sm c-faint").St(new Style().Margin(0, 4, 0, 0)));
                Action needle = () => { stabMode = "needle"; stabRound = 0; stabScores.Clear(); StartNeedleRound(); };
                Action calm = () => { stabMode = "calm"; stabRound = 0; stabScores.Clear(); StartCalmRound(); };
                d = Kit.Dialog("Steady The Tank", body,
                    Kit.Ghost("btn.stab.cancel", "Not Now", () => CloseModal("stabilise")),
                    Kit.Btn("btn.stab.calm", "Checklist (calm)", calm, Theme.ReducedMotion ? "primary" : "secondary", "report"),
                    Kit.Btn("btn.stab.needle", "Needle (timing)", needle, Theme.ReducedMotion ? "secondary" : "primary", "clock"));
            }
            else if (stabMode == "needle")
            {
                bool locked = stabLocked >= 0;
                float last = locked && stabScores.Count > 0 ? stabScores[stabScores.Count - 1] : 0;
                int tone = !locked ? 0 : last >= 1f ? 1 : last > 0 ? 2 : 3;
                float centre = stabCentre, width = stabWidth, lockedPos = stabLocked;
                Col good = Theme.Good, hazard = Theme.Hazard, bad = Theme.Bad;
                float gw = w - 48;
                var gauge = V.Art((p, ww, hh, t) => GenDraw.Gauge(p, ww, hh, lockedPos >= 0 ? lockedPos : StabiliserNeedleAt(t), centre, width, StabCore, tone, good, hazard, bad),
                    "gauge:" + stabRound + ":" + (locked ? stabLocked.ToString("0.000", CultureInfo.InvariantCulture) : "run"), gw, 150);
                gauge.animated = !locked;
                if (!locked) Live();
                string verdict = !locked ? "Stop the needle inside the hatched band. The bright core is a perfect mark."
                    : last >= 1f ? "Dead centre. " + name + " did not even notice."
                    : last >= 0.7f ? "Inside the band. A respectable " + Fmt.Pct(last) + "."
                    : last > 0 ? "Near enough to be embarrassing: " + Fmt.Pct(last) + "."
                    : "Wide. The tank made a noise like a kettle being insulted.";
                var body = V.Box(null,
                    V.Row("row", V.Text("ROUND " + (stabRound + 1) + " OF " + StabRounds, "t-cap c-hazard"), V.Spacer(), StabPips(StabRounds)),
                    gauge.St(new Style().Margin(0, 6, 0, 0)),
                    V.Text(verdict, "t-body t-wrap t-center").St(new Style().Margin(0, 2, 0, 10).Min(null, 48).Color(!locked ? Theme.Dim : last >= 0.7f ? Theme.Good : last > 0 ? Theme.Hazard : Theme.Bad)),
                    Kit.Btn("btn.stab.tap", locked ? "Next Round" : "LOCK", StabiliserTap, "primary", locked ? "right" : "check").St(new Style().Min(null, 84).Font(FontId.Display, Theme.Fs(34))));
                body.kids[body.kids.Count - 1].sfx = "";
                d = Kit.Dialog("Steady The Tank", body, Kit.Ghost("btn.stab.cancel", "Abandon", () => CloseModal("stabilise")));
            }
            else if (stabMode == "calm")
            {
                var body = V.Box(null,
                    V.Row("row", V.Text("CHECKLIST " + Math.Min(stabRound + 1, CalmRounds) + " OF " + CalmRounds, "t-cap c-hazard"), V.Spacer(), StabPips(CalmRounds)));
                if (calmReading)
                {
                    body.Add(Kit.Para("DAVE reads out the order. Memorise it, then open the valves in the same order. There is no timer. Take all the time you like.", "t-body c-dim").St(new Style().Margin(0, 8, 0, 10)));
                    var seq = V.Row(null).St(new Style().Wrap().J(Justify.Center));
                    for (int i = 0; i < calmSeq.Length; i++)
                        seq.Add(V.Row("chip",
                            V.Text((i + 1) + ".", "t-num c-hazard").St(new Style().Margin(0, 0, 8, 0)),
                            Kit.Icon(valveIcons[calmSeq[i]], 22, Theme.Text).St(new Style().Margin(0, 0, 6, 0)),
                            V.Text(valveNames[calmSeq[i]], "t-bold").Id("stab.seq." + i)).Key("q" + i).St(new Style().Margin(0, 0, 8, 8).Pad(12, 8)));
                    body.Add(seq);
                    body.Add(Kit.Primary("btn.stab.tap", "I Have It", StabiliserTap, "check").St(new Style().Margin(0, 8, 0, 0)));
                }
                else
                {
                    string prompt = calmRoundOver
                        ? (calmHits == calmSeq.Length ? "Every valve in order. The tank purrs." : calmHits + " of " + calmSeq.Length + " in the right order. The tank has opinions about the rest.")
                        : "Valve " + (calmPos + 1) + " of " + calmSeq.Length + ". Which was it?";
                    body.Add(V.Text(prompt, "t-body t-wrap t-center").St(new Style().Margin(0, 8, 0, 8).Color(calmRoundOver ? (calmHits == calmSeq.Length ? Theme.Good : Theme.Hazard) : Theme.Dim)));
                    var marks = V.Row(null).St(new Style().J(Justify.Center).Margin(0, 0, 0, 8).Min(null, 30));
                    for (int i = 0; i < calmSeq.Length; i++)
                    {
                        bool done = i < calmMarks.Count;
                        marks.Add(V.Box(null, done ? Kit.Icon(calmMarks[i] ? "check" : "cross", 18, calmMarks[i] ? Theme.Good : Theme.Bad) : null).Key("m" + i)
                            .St(new Style().Size(30, 30).Center().Radius(8).Margin(3, 0).Bg(Theme.Bg0).Border(2, done ? (calmMarks[i] ? Theme.Good : Theme.Bad) : Theme.Line)));
                    }
                    body.Add(marks);
                    var valves = V.Row(null);
                    for (int v = 0; v < valveNames.Length; v++)
                    {
                        int vv = v;
                        var b = Kit.Btn("btn.stab.v" + v, valveNames[v], () => CalmValve(vv), "secondary", valveIcons[v], calmRoundOver ? "This checklist is finished." : null);
                        b.sfx = "";
                        valves.Add(b.St(new Style().Grow(1).Shrink(1).Basis(0).Margin(v == 0 ? 0 : 8, 0, 0, 0).Min(null, 84).Pad(6, 6)));
                    }
                    body.Add(valves);
                    if (calmRoundOver) body.Add(Kit.Primary("btn.stab.tap", "Next Checklist", StabiliserTap, "right").St(new Style().Margin(0, 10, 0, 0)));
                }
                d = Kit.Dialog("Steady The Tank", body, Kit.Ghost("btn.stab.cancel", "Abandon", () => CloseModal("stabilise")));
            }
            else
            {
                float s, r, g, g0, s0, r0;
                G.MutationRisks(j, -1f, out s, out r, out g);
                G.MutationRisks(j, 0f, out s0, out r0, out g0);
                bool perfect = stabFinal >= Game.StabilisePerfect;
                string grade = perfect ? "Perfect" : stabFinal >= 0.6f ? "Steady" : stabFinal >= 0.3f ? "Wobbly" : "Shambolic";
                string quip = perfect ? "Flawless. I have updated your file from 'liability' to 'asset, provisionally'."
                    : stabFinal >= 0.6f ? "Competent. I had prepared a speech for the other outcome and shall save it."
                    : stabFinal >= 0.3f ? "It is steadier than it was. So, technically, are you."
                    : "I have seen steadier hands on a clock in an earthquake. The tank accepts your apology.";
                var body = V.Box(null,
                    V.Row("row",
                        V.Text(Fmt.Pct(stabFinal), "t-display").St(new Style().Color(perfect ? Theme.Good : stabFinal >= 0.6f ? Theme.Hazard : Theme.Bad).Margin(0, 0, 20, 0)),
                        Kit.Stamp(grade, perfect ? "good" : "bad", -6).St(perfect ? new Style().Color(Theme.Good).Border(4, Theme.Good).Self(Align.Center) : new Style().Self(Align.Center)),
                        V.Spacer(), StabPips(stabScores.Count)).St(new Style().Margin(0, 0, 0, 6)),
                    V.Box("panel-inset",
                        V.Row("row", V.Spacer(), V.Text("LEFT ALONE", "t-cap t-right").St(new Style().W(Theme.Fs(96))), Kit.Gap(32), V.Text("NOW", "t-cap t-right").St(new Style().W(Theme.Fs(96)))),
                        RiskCompare("Instability gained", "+" + Kit.Signed1(g0).Substring(1), "+" + Kit.Signed1(g).Substring(1), g < g0),
                        RiskCompare("Side-effect chance", Kit.Chance(s0), Kit.Chance(s), s < s0),
                        RiskCompare("Rare gene chance", Kit.Chance(r0), Kit.Chance(r), r > r0)).St(new Style().Margin(0, 6, 0, 10)),
                    Kit.DaveSays(quip, perfect ? "proud" : stabFinal >= 0.3f ? "smug" : "sad"));
                d = Kit.Dialog("Stabilisation Recorded", body, Kit.Primary("btn.stab.done", "Back To The Lab", () => CloseModal("stabilise"), "check"));
            }
            d.St(new Style().W(w));
            return d;
        }

        VNode StabPips(int rounds)
        {
            var row = V.Row("row");
            for (int i = 0; i < rounds; i++)
            {
                bool done = i < stabScores.Count;
                float s = done ? stabScores[i] : 0;
                Col c = !done ? Theme.Line : s >= 0.95f ? Theme.Good : s >= 0.5f ? Theme.Hazard : Theme.Bad;
                row.Add(V.Box(null, V.Text(done ? Math.Round(s * 100).ToString(CultureInfo.InvariantCulture) : "·", null).St(new Style().Font(FontId.Bold, Theme.Fs(14)).Color(done ? c : Theme.Faint)))
                    .Key("pip" + i).St(new Style().Size(44, 30).Center().Radius(8).Margin(4, 0, 0, 0).Bg(Theme.Bg0).Border(2, c)));
            }
            return row;
        }

        // ------------------------------------------------------------------ the reveal

        MutationResult revRes;
        double revT0;
        string revDave = "";
        bool revStung;
        const double RevealBuildUp = 2.2;

        /// <summary>True while the reveal ceremony has the screen (tests and the play-test read this).</summary>
        public bool RevealShowing { get { return revRes != null; } }
        /// <summary>The outcome being shown by the reveal ceremony, or null.</summary>
        public MutationResult RevealResult { get { return revRes; } }

        /// <summary>Takes the first line DAVE queued in this step so the ceremony can show it in place (still voiced).</summary>
        string TakeDaveLine()
        {
            for (int i = 0; i < G.Signals.Count; i++)
                if (G.Signals[i].kind == "dave" && !string.IsNullOrEmpty(G.Signals[i].text))
                {
                    string line = G.Signals[i].text;
                    G.Signals.RemoveAt(i);
                    P.Voice("dave", line, Rng.Hash(line));
                    return line;
                }
            return "";
        }

        public void RevealJob(int jobId)
        {
            var j = G.JobById(jobId);
            if (j == null || j.kind != "mutate") return;
            if (!j.done) { Toast("Still cooking. Opening it early voids the warranty and several by-laws.", "bad"); return; }
            var res = G.RevealMutation(j);
            if (res == null) { Toast("The tank was empty. DAVE is as surprised as you are.", "bad"); return; }
            revRes = res; revT0 = Time; revStung = false;
            revDave = TakeDaveLine();
            CloseModal("stabilise");
            if (Theme.ReducedMotion) RevealSting();
            Track("mutation_reveal", "rare", res.rare ? "1" : "0");
        }

        void RevealSting()
        {
            if (revStung || revRes == null) return;
            revStung = true;
            if (revRes.rare || revRes.isNewGene || revRes.newSynergies.Count > 0) P.Sfx("discovery");
        }

        void CloseReveal() { revRes = null; revDave = ""; }

        bool RevealBuilding { get { return revRes != null && !Theme.ReducedMotion && Time - revT0 < RevealBuildUp; } }

        VNode RevealCeremony()
        {
            var res = revRes;
            var a = G.AlienById(res.alienId);
            var cat = GeneData.Catalyst(res.catalyst);
            Col liquid = cat != null ? Kit.CatalystColour(cat.kind) : Theme.Teal;
            int aid = a.id;

            if (RevealBuilding)
            {
                // ---- build-up: something is in there
                Live();
                float f = (float)((Time - revT0) / RevealBuildUp);
                string[] beats = { "DRAINING THE TANK", "UNDOING THE CLAMPS", "STANDING WELL BACK" };
                string beat = beats[Math.Min(beats.Length - 1, (int)(f * beats.Length))];
                var tank = V.Art((p, w, h, t) => GenDraw.Tank(p, w, h, liquid, 1f - f, t), "rev.tank", 300, 380);
                tank.animated = true;
                var shadow = V.Box(null, Kit.Silhouette(a.species, 220, 250)).St(new Style().Abs(40, 86, null, null));
                shadow.anim = "shake";
                var stage = V.Box(null, tank, shadow).St(new Style().Size(300, 380).Self(Align.Center));
                var skip = Kit.Secondary("btn.reveal.skip", "Open It Now", () => { revT0 = Time - RevealBuildUp - 1; }, "right");
                var build = V.Box(null,
                    V.Spacer(),
                    stage,
                    V.Text(beat + "…", "t-term t-center").St(new Style().Margin(0, 12, 0, 6)).Anim("pulse"),
                    Kit.Bar(f, liquid, null, 12).St(new Style().W(360).Self(Align.Center)),
                    skip.St(new Style().Self(Align.Center).Margin(0, 16, 0, 0)),
                    V.Spacer()).St(new Style().Grow(1).Shrink(1).Basis(0));
                return Kit.Screen("Opening The Tank", a.name + "  ·  " + (cat != null ? cat.name : "unknown catalyst"), build);
            }
            RevealSting();

            // ---- the result
            var gene = GeneData.Get(res.newGene);
            var oldGene = GeneData.Get(res.oldGene);
            var st = G.AlienStats(a);
            bool wide = CanvasWidth >= 1480;
            float stageW = wide ? 560 : 470, stageH = 344;

            // stage: after (big, alive), before (inset)
            var after = Kit.Photo(Kit.AlienArt(G, a, stageW - 150, stageH - 40, true), stageW, stageH, liquid);
            if (!Theme.ReducedMotion) after.kids[1].enter = "pop";
            if (!res.calmed)
            {
                var before = V.Box(null,
                    Kit.Photo(Kit.Creature(res.before, a.species, 96, 92), 112, 104, Theme.Faint, false),
                    V.Text("BEFORE", "t-cap t-center").St(new Style().Margin(0, 2, 0, 0))).St(new Style().Abs(10, null, null, 8));
                after.Add(before);
            }
            after.Add(V.Text("AFTER", "t-cap").St(new Style().Abs(null, null, 12, 10)));
            // stamps go in the top corners, clear of the subject's head
            Col tierCol = Kit.TierColour(gene != null ? gene.tier : 2);
            var stampsR = V.Box(null).St(new Style().Abs(null, 12, 12, null).Al(Align.End));
            var stampsL = V.Box(null).St(new Style().Abs(12, 12, null, null).Al(Align.Start));
            if (res.isNewGene) stampsR.Add(Kit.SmallStamp("New Discovery", Theme.Good, 4).St(new Style().Self(Align.End).Margin(0, 0, 0, 8)));
            if (res.perfect) stampsR.Add(Kit.SmallStamp("Steady Hands", Theme.Hazard, -3).St(new Style().Self(Align.End)));
            if (res.rare) stampsL.Add(Kit.SmallStamp(gene != null && gene.tier >= 3 ? "Exotic" : "Rare", tierCol, -5).St(new Style().Self(Align.Start).Margin(0, 0, 0, 8)));
            if (res.newSynergies.Count > 0) stampsL.Add(Kit.SmallStamp("Synergy", Theme.Good, 3).St(new Style().Self(Align.Start)));
            if (stampsR.kids != null) after.Add(stampsR);
            if (stampsL.kids != null) after.Add(stampsL);

            string headline = string.IsNullOrEmpty(res.headline) ? a.name + " came out much the same. Science shrugs." : res.headline;
            string dave = !string.IsNullOrEmpty(revDave) ? revDave
                : res.calmed ? "Calmer. I would describe the mood in the tank as 'Sunday afternoon'."
                : "It is out, it is breathing and nothing is on fire. I am recording that as a success.";
            var left = V.Box(null,
                V.Text(headline, "t-h3 t-wrap").St(new Style().Margin(0, 0, 0, 8).Color(res.rare ? Kit.TierColour(gene != null ? gene.tier : 2) : Theme.Text)),
                after,
                Kit.DaveSays(dave, res.rare || res.isNewGene ? "proud" : res.sideEffects.Count > 0 ? "alarm" : "smug").St(new Style().Margin(0, 10, 0, 0))).St(new Style().W(stageW));

            // details
            var det = V.Box(null);
            if (gene != null)
            {
                det.Add(Kit.Heading("What changed", GeneData.SlotNames[res.slot]));
                var change = V.Row(null,
                    V.Box(null, V.Text("WAS", "t-cap c-faint"), Kit.GeneChip(oldGene).St(new Style().Margin(0, 4, 0, 0).Opacity(0.75f))).St(new Style().Shrink(1)),
                    Kit.Icon("right", 26, Theme.Hazard).St(new Style().Margin(12, 22, 12, 0)),
                    V.Box(null, V.Text("NOW", "t-cap c-hazard"), Kit.GeneChip(gene).St(new Style().Margin(0, 4, 0, 0))).St(new Style().Shrink(1))).St(new Style().Al(Align.Start));
                if (!Theme.ReducedMotion) change.kids[2].enter = "slideleft";
                var box = V.Box("panel-raised", change).St(new Style().Pad(14, 10));
                if (gene.pro != "") box.Add(V.Row(null, Kit.Icon("up", 16, Theme.Good).St(new Style().Margin(0, 3, 8, 0)), Kit.Para(gene.pro, "t-sm")).St(new Style().Margin(0, 8, 0, 0)));
                if (gene.con != "") box.Add(V.Row(null, Kit.Icon("down", 16, Theme.Bad).St(new Style().Margin(0, 3, 8, 0)), Kit.Para(gene.con, "t-sm c-dim")).St(new Style().Margin(0, 2, 0, 0)));
                if (oldGene != null) box.Add(Kit.Dim("The old " + oldGene.name + " gene is still carried and can be passed on.").St(new Style().Margin(0, 6, 0, 0)));
                det.Add(box);
            }
            else if (res.calmed)
            {
                det.Add(Kit.Heading("What changed", "Nothing visible"));
                det.Add(Kit.Para("No new gene. The serum has talked the genome down from the ledge.", "t-sm c-dim"));
            }
            else
            {
                det.Add(Kit.Heading("What changed", "Nothing"));
                det.Add(Kit.Para("The catalyst had nothing new to offer this particular genome. It has still left a mark on the colouring, and on the budget.", "t-sm c-dim"));
            }

            // stats
            det.Add(V.Row(null,
                DeltaBox("Health", res.hpBefore, res.hpAfter), DeltaBox("Attack", res.atkBefore, res.atkAfter),
                DeltaBox("Defence", res.defBefore, res.defAfter), DeltaBox("Speed", res.spdBefore, res.spdAfter)).St(new Style().Wrap().Margin(0, 10, -6, 0)));

            // instability
            det.Add(V.Box("panel-inset",
                Kit.Meter("Instability", res.instabAfter, Kit.InstabColour(res.instabAfter), res.instabAfter >= Game.InstabilityWobbleFrom ? "warn" : "dna",
                    Math.Round(res.instabBefore) + " to " + Math.Round(res.instabAfter) + "%", 110),
                res.instabAfter >= Game.InstabilityLockAt ? Kit.Blocker("Too unstable for another mutagen until it settles or is given Stabiliser Serum.")
                    : res.instabAfter >= Game.InstabilityWobbleFrom ? Kit.Blocker("Wobbling: its health, attack and defence are suffering until it calms down.") : null).St(new Style().Margin(0, 4, 0, 0).Pad(12, 8)));

            for (int i = 0; i < res.newSynergies.Count; i++)
            {
                var syn = Game.Synergy(res.newSynergies[i]);
                if (syn == null) continue;
                var row = V.Row("panel-raised",
                    Kit.Icon("star", 30, Theme.Good).St(new Style().Margin(0, 2, 12, 0)),
                    V.Box(null, V.Text("NEW SYNERGY", "t-cap c-good"), V.Text(syn.name, "t-h3 c-good t-wrap"), V.Text(syn.desc, "t-sm t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0))).Key("syn" + i)
                    .St(new Style().Margin(0, 8, 0, 0).Pad(14, 10).Border(2, Theme.Good));
                if (!Theme.ReducedMotion) row.enter = "slideup";
                det.Add(row);
            }
            var gained = AbilityData.Get(res.gainedAbility);
            if (gained != null)
                det.Add(V.Row(null, Kit.Icon("plus", 20, Theme.Good).St(new Style().Margin(0, 2, 8, 0)),
                    Kit.Para(Kit.Bold("New ability: " + gained.name + ".") + " " + gained.desc, "t-sm")).St(new Style().Margin(0, 8, 0, 0)));
            var lost = AbilityData.Get(res.lostAbility);
            if (lost != null)
                det.Add(V.Row(null, Kit.Icon("minus", 20, Theme.Bad).St(new Style().Margin(0, 2, 8, 0)),
                    Kit.Para(Kit.Bold("Lost ability: " + lost.name + ".") + " It went with the old gene.", "t-sm c-dim")).St(new Style().Margin(0, 8, 0, 0)));

            if (res.sideEffects.Count > 0)
            {
                det.Add(Kit.Section("Side effects"));
                for (int i = 0; i < res.sideEffects.Count; i++)
                    det.Add(V.Row(null, Kit.Icon("warn", 20, Theme.Hazard).St(new Style().Margin(0, 2, 8, 0)), Kit.Para(res.sideEffects[i], "t-sm")).Key("fx" + i).St(new Style().Margin(0, 3)));
            }

            // what the record books gained
            det.Add(Kit.Section("On record"));
            det.Add(Kit.Progress("Genes", CodexGenesSeen(), GeneData.Genes.Count, Theme.Cyan));
            det.Add(Kit.Progress("Outcomes", CodexOutcomesSeen(), OutcomeTotal(), Theme.Cyan));
            det.Add(Kit.Progress("Synergies", CodexSynergiesSeen(), GeneData.Synergies.Count, Theme.Cyan));
            det.Add(Kit.Gap(6));

            // buttons hug the right-hand edge: the bottom-left corner belongs to DAVE while orientation is running
            var buttons = V.Row(null,
                V.Spacer(),
                Kit.Ghost("btn.reveal.share", "Share", () => OpenShareCard("specimen", aid), "share"),
                Kit.Gap(8),
                Kit.Secondary("btn.reveal.file", "Open File", () => { CloseReveal(); OpenSpecimen(aid); }, "report"),
                Kit.Gap(8),
                Kit.Primary("btn.reveal.ok", "Splendid", CloseReveal, "check").St(new Style().Min(180, null))).St(new Style().Margin(0, 10, 0, 0));

            var right = V.Box(null, Kit.ScrollY("reveal.details", det), buttons).St(new Style().Grow(1).Shrink(1).Basis(0).Margin(16, 0, 0, 0));
            return Kit.Screen(res.calmed ? "Serum Administered" : "Mutation Complete", a.name + "  ·  " + (cat != null ? cat.name : "unknown catalyst"),
                V.Row(null, left, right).St(new Style().Grow(1).Shrink(1).Basis(0)));
        }

        VNode DeltaBox(string caption, float before, float after)
        {
            double d = Math.Round(after) - Math.Round(before);     // compare what the player is shown, not the fractions behind it
            bool same = d == 0;
            return Kit.StatBox(caption, Fmt.Num(Math.Round(after)), null, same ? "same" : (d > 0 ? "+" : "-") + Fmt.Num(Math.Abs(d)), same ? Theme.Faint : d > 0 ? Theme.Good : Theme.Bad);
        }
    }
}
