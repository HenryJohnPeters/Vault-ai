using System;
using System.Collections.Generic;
using System.Globalization;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// The breeding chamber. Left: the couple (two parent slots, the verdict on whether they are compatible and what
    /// the child would be called) and the incubator (eggs with their timers). Right: the offspring forecast per gene
    /// slot, straight from Game.PreviewBreeding, the bill and the button. Hatching takes over the screen.
    /// </summary>
    public sealed partial class UiApp
    {
        int breedA = -1, breedB = -1;
        int hatchId = -1;
        double hatchT0;
        string hatchDave = "";
        int hatchHue, hatchHue2;
        const double HatchBuildUp = 2.0;

        /// <summary>Opens the breeding chamber with one parent already chosen.</summary>
        public void OpenBreeding(int alienId)
        {
            if (G != null && G.AlienById(alienId) != null) { if (breedB == alienId) breedB = -1; breedA = alienId; }
            Go("breeding");
        }

        /// <summary>True while the hatching ceremony has the screen (tests and the play-test read this).</summary>
        public bool HatchShowing { get { return hatchId >= 0; } }

        bool HatchBuilding { get { return hatchId >= 0 && !Theme.ReducedMotion && Time - hatchT0 < HatchBuildUp; } }

        bool BreedingBack()
        {
            if (HatchBuilding) { hatchT0 = Time - HatchBuildUp - 1; return true; }
            if (hatchId >= 0) { hatchId = -1; return true; }
            return false;
        }

        List<Job> BreedJobs()
        {
            var l = new List<Job>();
            for (int i = 0; i < G.S.jobs.Count; i++) if (G.S.jobs[i].kind == "breed") l.Add(G.S.jobs[i]);
            return l;
        }

        VNode BreedingScreen()
        {
            if (hatchId >= 0)
            {
                var kid = G.AlienById(hatchId);
                if (kid == null) hatchId = -1; else return HatchCeremony(kid);
            }
            var a = G.AlienById(breedA); var b = G.AlienById(breedB);
            if (a == null) breedA = -1;
            if (b == null) breedB = -1;
            var jobs = BreedJobs();
            int slots = G.BreedingSlots();
            int ready = 0;
            for (int i = 0; i < jobs.Count; i++) if (jobs[i].done) ready++;
            string sub = slots == 0 ? "No working chamber" : "Chambers " + jobs.Count + " / " + slots + " occupied" + (ready > 0 ? "  ·  " + ready + " ready to hatch" : "");
            bool wide = CanvasWidth >= 1480;

            var left = V.Box(null, BreedPair(a, b), BreedIncubator(jobs, slots)).St(new Style().Grow(1).Shrink(1).Basis(0).Margin(0, 0, 12, 0));
            var right = BreedForecast(a, b).St(new Style().W(wide ? 520 : 440));
            return Kit.Screen("Breeding Chamber", sub, V.Row(null, left, right).St(new Style().Grow(1).Shrink(1).Basis(0)),
                ResStrip("biomass", "dna"),
                Kit.IconBtn("btn.breed.codex", "codex", () => Go("codex", "species"), 0, null, null, true).St(new Style().Margin(8, 0, 0, 0)));
        }

        // ---- the couple

        VNode ParentSlot(string id, string label, Alien a, bool first)
        {
            VNode card;
            if (a == null)
            {
                card = V.Button("card", null,
                    V.Box(null, Kit.Icon("plus", 40, Theme.Hazard)).St(new Style().H(112).Center().Bg(Theme.Bg0).Radius(8).Border(2, Theme.LineSoft)),
                    V.Text(label, "t-bold t-center").St(new Style().Margin(0, 8, 0, 0)),
                    V.Text("Tap to consult the roster", "t-sm c-dim t-center")).Id(id);
            }
            else
            {
                var st = G.AlienStats(a);
                string tone; string state = Kit.SpecimenState(G, a, out tone);
                double rest = G.BreedRest(a);
                VNode status = rest > 0
                    ? (VNode)V.Row("row", Kit.Icon("clock", 16, Theme.Hazard).St(new Style().Margin(0, 0, 4, 0)), V.Text("Resting " + Fmt.Time(rest), "t-cut").St(new Style().Font(FontId.Bold, Theme.Fs(14)).Color(Theme.Hazard)))
                    : V.Row("row", tone == "info" ? Kit.Icon("check", 16, Theme.Good).St(new Style().Margin(0, 0, 4, 0)) : Kit.Icon(Theme.ToneIcon(tone), 16, Theme.Tone(tone)).St(new Style().Margin(0, 0, 4, 0)),
                        V.Text(tone == "info" ? "At home" : state, "t-cut").St(new Style().Font(FontId.Bold, Theme.Fs(14)).Color(tone == "info" ? Theme.Good : Theme.Tone(tone))));
                if (rest > 0) Live();
                card = V.Button("card card-on", null,
                    V.Row(null,
                        Kit.Photo(Kit.AlienArt(G, a, 100, 100, true), 112, 112, Kit.ElementColour(st.element)),
                        V.Box(null,
                            Kit.Label(label),
                            V.Text(a.name, "t-h3 t-cut"),
                            V.Text(G.SpeciesName(a), "t-sm c-dim t-cut"),
                            V.Row("row", V.Row("badge badge-hazard", V.Text("L" + a.level)).St(new Style().Margin(0, 0, 6, 0)), Kit.RarityTag(G.AlienRarity(a)).St(new Style().Self(Align.Center))).St(new Style().Margin(0, 4, 0, 2)),
                            status.St(new Style().J(Justify.Start))).St(new Style().Grow(1).Shrink(1).Basis(0).Margin(10, 0, 0, 0)),
                        Kit.Icon("swap", 20, Theme.Dim).St(new Style().Abs(null, 0, 0, null)))).Id(id);
            }
            card.St(new Style().Grow(1).Shrink(1).Basis(0).Pad(10).Margin(0));
            Kit.Wire(card, () => PickBreedParent(first), null);
            return card;
        }

        void PickBreedParent(bool first)
        {
            var other = G.AlienById(first ? breedB : breedA);
            PickSpecimen(first ? "Choose The First Parent" : "Choose The Second Parent",
                other != null ? "A partner for " + other.name + ". DAVE has prepared a seating plan and a fire blanket." : "Anyone you like. The forecast will say whether it can work.",
                a => null,
                a =>
                {
                    if (G.BreedRest(a) > 0) return "Resting";
                    if (other == null) return null;
                    bool ok; G.BreedCompatibilityNote(a, other, out ok);
                    return ok ? "Compatible" : "Not compatible";
                },
                a => { if (first) breedA = a.id; else breedB = a.id; },
                first ? breedA : breedB, other != null ? other.id : -1);
        }

        VNode BreedPair(Alien a, Alien b)
        {
            var panel = V.Box("panel").St(new Style().Pad(12));
            panel.Add(Kit.Heading("The couple", a != null && b != null ? null : "choose two"));
            panel.Add(V.Row(null,
                ParentSlot("btn.breed.a", "First parent", a, true),
                V.Box(null, Kit.Icon("heart", 30, a != null && b != null ? Theme.Bad : Theme.Faint)).St(new Style().W(46).Center()),
                ParentSlot("btn.breed.b", "Second parent", b, false)).St(new Style().Al(Align.Stretch)));

            if (a != null && b != null)
            {
                bool ok;
                string note = G.BreedCompatibilityNote(a, b, out ok);
                var p = G.PreviewBreeding(a, b);
                var verdict = V.Row("panel-inset",
                    Kit.Icon(ok ? "check" : "cross", 28, ok ? Theme.Good : Theme.Bad).St(new Style().Margin(0, 0, 12, 0)),
                    V.Box(null,
                        V.Text(ok ? "COMPATIBLE" : "NOT COMPATIBLE", "t-cap").St(new Style().Color(ok ? Theme.Good : Theme.Bad)),
                        V.Text(note, "t-sm t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0)),
                    ok ? V.Box(null,
                        V.Text("OFFSPRING", "t-cap t-right"),
                        V.Text(p.childSpecies, "t-bold t-right t-wrap").St(new Style().Color(p.hybrid ? Theme.Rarity(2) : Theme.Text)),
                        V.Text(p.hybrid ? "HYBRID" : "PURE-BRED", "t-right").St(new Style().Font(FontId.Bold, Theme.Fs(12)).Color(p.hybrid ? Theme.Rarity(2) : Theme.Dim).Spacing(0.8f)))
                        .St(new Style().W(wideBreed ? 240 : 200).Margin(10, 0, 0, 0)) : null)
                    .St(new Style().Al(Align.Center).Margin(0, 10, 0, 0).Pad(12, 8).Border(2, ok ? Theme.Good.A(0.55f) : Theme.Bad.A(0.55f)));
                panel.Add(verdict);
            }
            else
            {
                panel.Add(Kit.Dim("Two specimens, one chamber, a tasteful amount of biomass. DAVE will look away. DAVE has four hundred cameras, but he will look away.").St(new Style().Margin(0, 10, 0, 0)));
            }
            return panel;
        }

        bool wideBreed { get { return CanvasWidth >= 1480; } }

        // ---- the incubator

        VNode BreedIncubator(List<Job> jobs, int slots)
        {
            var panel = V.Box("panel").St(new Style().Pad(12).Margin(0, 10, 0, 0).Grow(1).Shrink(1).Basis(0));
            panel.Add(Kit.Heading("Incubator", slots == 0 ? "none" : jobs.Count + " / " + slots, jobs.Count >= slots ? Theme.Hazard : Theme.Good));
            var list = V.Box(null);
            for (int i = 0; i < jobs.Count; i++) list.Add(EggRow(jobs[i]));
            if (slots == 0) list.Add(Kit.Blocker("No Breeding Chamber is running. Check its power and its staff."));
            else if (jobs.Count == 0)
            {
                // empty: the cradles themselves, waiting, centred in the panel
                var cradles = V.Row(null).St(new Style().J(Justify.Center));
                int shown = Math.Min(slots, 4);
                for (int i = 0; i < shown; i++)
                    cradles.Add(V.Box("panel-inset",
                        Kit.Egg(150, 40, 58, 70).St(new Style().Opacity(0.22f)),
                        V.Text("CRADLE " + (i + 1), "t-cap c-faint").St(new Style().Margin(0, 8, 0, 0)))
                        .Key("cradle" + i).St(new Style().W(132).Center().Pad(12, 14).Margin(i > 0 ? 10 : 0, 0, 0, 0)));
                panel.Add(V.Box(null, V.Spacer(), cradles,
                    V.Text("The incubator is warm, empty and playing whale song to nobody. Choose a couple and press the button.", "t-sm c-dim t-wrap t-center")
                        .St(new Style().Max(460, null).Margin(0, 12, 0, 0)),
                    V.Spacer()).Key("breed.empty").St(new Style().Grow(1).Shrink(1).Basis(0).Al(Align.Center)));
                return panel;
            }
            panel.Add(V.Scroll(null, list).Key("breed.eggs").St(new Style().Grow(1).Shrink(1).Basis(0)));
            return panel;
        }

        void EggHues(Job j, out int hue, out int hue2)
        {
            var a = G.AlienRef(j.unit); var b = G.AlienRef(j.unit2);
            hue = a != null ? a.genome.hue : 150;
            hue2 = b != null ? b.genome.hue : (a != null ? a.genome.hue2 : 40);
        }

        VNode EggRow(Job j)
        {
            var a = G.AlienRef(j.unit); var b = G.AlienRef(j.unit2);
            int jid = j.id;
            int hue, hue2; EggHues(j, out hue, out hue2);
            string why = j.done ? G.HatchBlocker(j) : null;
            var egg = V.Box(null, Kit.Egg(hue, hue2, 64, 76, true)).St(new Style().Size(76, 84).Center().Bg(Theme.Bg0).Radius(10));
            if (j.done && why == null && !Theme.ReducedMotion) egg.anim = "wobble";
            var info = V.Box(null,
                V.Text((a != null ? a.name : "Somebody") + " & " + (b != null ? b.name : "somebody else"), "t-bold t-cut"),
                V.Text(j.done ? "Something inside is tapping on the shell." : "Incubating. Do not shake.", "t-cut c-dim").St(new Style().Font(FontId.Body, Theme.Fs(14))),
                Kit.JobBar(G, j, j.done ? Theme.Good : Theme.Rarity(2), 18).St(new Style().Margin(0, 4, 0, 0))).St(new Style().Grow(1).Shrink(1).Basis(0).Margin(12, 0, 12, 0));
            var row = V.Row("panel-inset", egg, info).Key("egg" + j.id).St(new Style().Al(Align.Center).Margin(0, 3).Pad(10, 8));
            if (j.done)
            {
                row.St(new Style().Border(2, Theme.Good));
                var hatch = Kit.Primary("btn.hatch." + j.id, "Hatch", () => HatchJob(jid), "egg", why).St(new Style().Pad(18, 4));
                if (why == null && !Theme.ReducedMotion) hatch.anim = "pulse";
                row.Add(hatch);
            }
            return row;
        }

        public void HatchJob(int jobId)
        {
            var j = G.JobById(jobId);
            if (j == null || j.kind != "breed") return;
            int hue, hue2; EggHues(j, out hue, out hue2);
            var child = G.Hatch(j);
            if (child == null) return;
            hatchId = child.id; hatchT0 = Time; hatchHue = hue; hatchHue2 = hue2;
            hatchDave = TakeDaveLine();
            if (child.species2 != "" || G.AlienRarity(child) >= 2) P.Sfx("discovery");
            Track("hatch", "hybrid", child.species2 != "" ? "1" : "0");
        }

        // ---- the forecast

        VNode BreedForecast(Alien a, Alien b)
        {
            var col = V.Box("panel").St(new Style().Pad(12));
            if (a == null || b == null)
            {
                col.Add(Kit.Heading("Offspring forecast"));
                col.Add(V.Spacer());
                col.Add(Kit.Empty("egg", "No Couple, No Forecast", "Choose two parents and DAVE will calculate the odds for every gene, then pretend it was difficult."));
                col.Add(V.Spacer());
                col.Add(Kit.Primary("btn.breed.start", "Begin Breeding", null, "heart", "Choose two parents first."));
                return col;
            }
            var p = G.PreviewBreeding(a, b);
            int ida = a.id, idb = b.id;
            col.Add(Kit.Heading("Offspring forecast", "per gene slot"));

            // group the exact odds by slot
            var bySlot = new Dictionary<string, List<GeneOdds>>();
            for (int i = 0; i < p.odds.Count; i++)
            {
                List<GeneOdds> l;
                if (!bySlot.TryGetValue(p.odds[i].slot, out l)) bySlot[p.odds[i].slot] = l = new List<GeneOdds>();
                l.Add(p.odds[i]);
            }
            var rows = V.Box(null);
            for (int s = 0; s < GeneData.Slots.Length; s++)
            {
                string slot = GeneData.Slots[s];
                List<GeneOdds> l;
                if (!bySlot.TryGetValue(slot, out l)) continue;
                l.Sort((x, y) => y.chance.CompareTo(x.chance));
                var genesCol = V.Box(null).St(new Style().Grow(1).Shrink(1).Basis(0));
                for (int i = 0; i < l.Count; i++)
                {
                    var gene = GeneData.Get(l[i].gene);
                    string gid = l[i].gene;
                    genesCol.Add(V.Row("row",
                        V.Row(null, Kit.GeneChip(gene, false, true)).St(new Style().Grow(1).Shrink(1).Basis(0)),
                        V.Text(Kit.Chance(l[i].chance), "t-num t-right").St(new Style().W(Theme.Fs(64)))).Key(gid).St(new Style().Min(null, 32)));
                }
                if (rows.kids != null && rows.kids.Count > 0) rows.Add(V.Box(null).St(new Style().H(1).Bg(Theme.LineSoft).Margin(0, 3)));
                rows.Add(V.Row(null,
                    V.Text(GeneData.SlotNames[slot].ToUpperInvariant(), "t-cap t-cut").St(new Style().W(Theme.Fs(100)).Margin(0, 7, 0, 0)),
                    genesCol).Key("slot." + slot).St(new Style().Al(Align.Start)));
            }
            col.Add(V.Scroll("panel-inset", rows).Key("breed.odds").St(new Style().Grow(1).Shrink(1).Basis(0).Pad(10, 2)));

            col.Add(V.Row(null,
                Kit.StatBox("Fresh mutation", Kit.Chance(p.mutationChance), Theme.Rarity(2), "per slot"),
                Kit.StatBox("Child", p.hybrid ? "Hybrid" : "Pure", p.hybrid ? Theme.Rarity(2) : (Col?)null).St(new Style().Margin(0, 0, 0, 6)))
                .St(new Style().Margin(0, 8, 0, 0)));
            col.Add(Kit.CostRow(G, p.cost, null, p.seconds).St(new Style().Margin(0, 2, 0, 0)));
            if (p.blocker != null) col.Add(Kit.Blocker(p.blocker));
            col.Add(Kit.Primary("btn.breed.start", "Begin Breeding", () =>
            {
                var x = G.AlienById(ida); var y = G.AlienById(idb);
                if (x == null || y == null) return;
                var j = G.StartBreeding(x, y);
                if (j != null)
                {
                    Toast(x.name + " and " + y.name + " have been introduced. The door is closed. The egg is expected in due course.", "good");
                    breedA = -1; breedB = -1;
                    Track("breed_start");
                }
            }, "heart", p.blocker).St(new Style().Margin(0, 8, 0, 0)));
            return col;
        }

        // ---- hatching

        VNode HatchCeremony(Alien kid)
        {
            int kidId = kid.id;
            var st = G.AlienStats(kid);
            if (HatchBuilding)
            {
                Live();
                float f = (float)((Time - hatchT0) / HatchBuildUp);
                var egg = V.Box(null, Kit.Egg(hatchHue, hatchHue2, 220, 260, true)).St(new Style().Self(Align.Center));
                egg.anim = "shake";
                string[] beats = { "TAPPING FROM INSIDE", "A CRACK APPEARS", "STAND BACK A BIT" };
                var build = V.Box(null,
                    V.Spacer(),
                    egg,
                    V.Text(beats[Math.Min(beats.Length - 1, (int)(f * beats.Length))] + "…", "t-term t-center").St(new Style().Margin(0, 12, 0, 6)).Anim("pulse"),
                    Kit.Bar(f, Theme.Rarity(2), null, 12).St(new Style().W(360).Self(Align.Center)),
                    Kit.Secondary("btn.hatch.skip", "Peek Now", () => { hatchT0 = Time - HatchBuildUp - 1; }, "right").St(new Style().Self(Align.Center).Margin(0, 16, 0, 0)),
                    V.Spacer()).St(new Style().Grow(1).Shrink(1).Basis(0));
                return Kit.Screen("Hatching", "Somebody new is on the way", build);
            }

            bool wide = CanvasWidth >= 1480;
            float stageW = wide ? 520 : 440;
            var pa = G.AlienById(kid.parentA); var pb = G.AlienById(kid.parentB);
            bool hybrid = kid.species2 != "";
            var photo = Kit.Photo(Kit.AlienArt(G, kid, stageW - 140, 270, true), stageW, 310, Kit.ElementColour(st.element));
            if (!Theme.ReducedMotion) photo.kids[1].enter = "pop";
            if (hybrid) photo.Add(V.Box(null, Kit.SmallStamp("Hybrid", Theme.Rarity(2), -5)).St(new Style().Abs(12, 12, null, null)));
            photo.Add(V.Box(null, Kit.SmallStamp("Generation " + kid.generation, Theme.Hazard, 4)).St(new Style().Abs(null, 12, 12, null)));
            string dave = !string.IsNullOrEmpty(hatchDave) ? hatchDave : "It has hatched, it has looked at me and it has already formed an opinion. Congratulations, I suppose.";
            var left = V.Box(null,
                photo,
                V.Text(kid.name, "t-h1 t-cut").St(new Style().Margin(0, 8, 0, 0)),
                V.Text(G.SpeciesName(kid), "t-body c-dim t-cut"),
                V.Row("row", Kit.RarityTag(G.AlienRarity(kid)), Kit.ElementTag(st.element).St(new Style().Margin(6, 0, 0, 0))).St(new Style().Margin(0, 4, 0, 8)),
                Kit.DaveSays(dave, hybrid ? "proud" : "smug")).St(new Style().W(stageW));

            var det = V.Box(null);
            det.Add(Kit.Heading("Parents"));
            det.Add(V.Row(null,
                HatchParent(pa), Kit.Gap(8), HatchParent(pb)));
            det.Add(Kit.Heading("What it inherited", "expressed  ·  carried").St(new Style().Margin(0, 12, 0, 6)));
            var genes = V.Box("panel-inset").St(new Style().Pad(10, 4));
            for (int s = 0; s < GeneData.Slots.Length; s++)
            {
                string slot = GeneData.Slots[s];
                var gene = GeneData.Get(Game.Expressed(kid.genome, slot));
                var carried = GeneData.Get(Game.Carried(kid.genome, slot));
                bool fromA = pa != null && gene != null && (Game.Expressed(pa.genome, slot) == gene.id || Game.Carried(pa.genome, slot) == gene.id);
                bool fromB = pb != null && gene != null && (Game.Expressed(pb.genome, slot) == gene.id || Game.Carried(pb.genome, slot) == gene.id);
                string from = gene == null ? "" : fromA && fromB ? "both" : fromA ? pa.name : fromB ? pb.name : "new!";
                var what = V.Box(null, V.Row(null, Kit.GeneChip(gene, false, true))).St(new Style().Grow(1).Shrink(1).Basis(0));
                if (carried != null && gene != null && carried.id != gene.id)
                    what.Add(V.Text("carries " + carried.name, "t-cut c-faint").St(new Style().Font(FontId.Body, Theme.Fs(13)).Margin(4, 1, 0, 0)));
                genes.Add(V.Row(null,
                    V.Text(GeneData.SlotNames[slot].ToUpperInvariant(), "t-cap t-cut").St(new Style().W(Theme.Fs(100)).Margin(0, 6, 0, 0)),
                    what,
                    V.Text(from, "t-cut t-right").St(new Style().Font(FontId.Bold, Theme.Fs(14)).Color(from == "new!" ? Theme.Good : Theme.Dim).W(Theme.Fs(wide ? 170 : 150)).Margin(6, 6, 0, 0)))
                    .Key(slot).St(new Style().Al(Align.Start).Margin(0, 3)));
            }
            det.Add(genes);
            if (kid.synergies.Count > 0)
            {
                det.Add(Kit.Section("Synergies"));
                for (int i = 0; i < kid.synergies.Count; i++)
                {
                    var syn = Game.Synergy(kid.synergies[i]);
                    if (syn != null) det.Add(V.Row(null, Kit.Icon("star", 20, Theme.Good).St(new Style().Margin(0, 2, 8, 0)), Kit.Para(Kit.Bold(syn.name + ".") + " " + syn.desc, "t-sm")).Key("syn" + i).St(new Style().Margin(0, 3)));
                }
            }
            det.Add(Kit.Gap(6));

            var buttons = V.Row(null,
                Kit.Ghost("btn.hatch.share", "Share", () => OpenShareCard("specimen", kidId), "share"),
                Kit.Gap(8),
                Kit.Secondary("btn.hatch.file", "Open File", () => { hatchId = -1; OpenSpecimen(kidId); }, "report"),
                V.Spacer(),
                Kit.Primary("btn.hatch.ok", "Welcome Aboard", () => { hatchId = -1; }, "check").St(new Style().Min(200, null))).St(new Style().Margin(0, 10, 0, 0));
            var right = V.Box(null, Kit.ScrollY("hatch.details", det), buttons).St(new Style().Grow(1).Shrink(1).Basis(0).Margin(16, 0, 0, 0));
            return Kit.Screen("It Has Hatched", "Generation " + kid.generation + (hybrid ? "  ·  hybrid" : ""), V.Row(null, left, right).St(new Style().Grow(1).Shrink(1).Basis(0)));
        }

        VNode HatchParent(Alien p)
        {
            if (p == null)
                return V.Row("panel-inset", Kit.SpecimenThumb(G, null, 52), V.Text("No longer on file", "t-sm c-faint").St(new Style().Margin(10, 0, 0, 0))).St(new Style().Al(Align.Center).Grow(1).Shrink(1).Basis(0).Pad(8, 6));
            return V.Row("panel-inset",
                Kit.SpecimenThumb(G, p, 52),
                V.Box(null, V.Text(p.name, "t-bold t-cut"), V.Text(G.SpeciesName(p), "t-cut c-dim").St(new Style().Font(FontId.Body, Theme.Fs(14)))).St(new Style().Grow(1).Shrink(1).Basis(0).Margin(10, 0, 0, 0)))
                .St(new Style().Al(Align.Center).Grow(1).Shrink(1).Basis(0).Pad(8, 6));
        }
    }
}
