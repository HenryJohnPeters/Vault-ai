using System;
using System.Collections.Generic;
using System.Globalization;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// The codex: everything the facility has seen and written down. Species (plates and dossiers, silhouettes for the
    /// ones not met), genes by slot, synergies (hinted until found), catalysts with their recorded outcomes, and
    /// hostiles encountered. Every count comes from the save's codex.
    /// </summary>
    public sealed partial class UiApp
    {
        string codexTab = "species";
        string codexArgSeen;
        float codexTileW = 164;
        static readonly string[] codexTabs = { "species", "genes", "synergies", "catalysts", "hostiles" };
        static readonly string[] codexIcons = { "aliens", "dna", "star", "medicine", "battle" };

        int CodexSpeciesSeen()
        {
            int n = 0;
            for (int i = 0; i < SpeciesData.All.Count; i++) if (G.S.codex.species.ContainsKey(SpeciesData.All[i].id)) n++;
            return n;
        }

        int CodexGenesSeen()
        {
            int n = 0;
            for (int i = 0; i < GeneData.Genes.Count; i++) if (G.S.codex.genes.ContainsKey(GeneData.Genes[i].id)) n++;
            return n;
        }

        int CodexSynergiesSeen()
        {
            int n = 0;
            for (int i = 0; i < GeneData.Synergies.Count; i++) if (G.S.codex.synergies.ContainsKey(GeneData.Synergies[i].id)) n++;
            return n;
        }

        int CodexOutcomesSeen()
        {
            int n = 0;
            for (int i = 0; i < GeneData.Catalysts.Count; i++) n += OutcomesKnown(GeneData.Catalysts[i]);
            return n;
        }

        int CodexHostilesSeen()
        {
            int n = 0;
            for (int i = 0; i < WorldData.Enemies.Count; i++) if (G.S.codex.seenEnemies.Contains(WorldData.Enemies[i].id)) n++;
            return n;
        }

        VNode CodexScreen()
        {
            if (codexArgSeen != Arg)
            {
                codexArgSeen = Arg;
                if (Array.IndexOf(codexTabs, Arg) >= 0) codexTab = Arg;
            }
            int sp = CodexSpeciesSeen(), spT = SpeciesData.All.Count;
            int ge = CodexGenesSeen(), geT = GeneData.Genes.Count;
            int sy = CodexSynergiesSeen(), syT = GeneData.Synergies.Count;
            int ou = CodexOutcomesSeen(), ouT = OutcomeTotal();
            int ho = CodexHostilesSeen(), hoT = WorldData.Enemies.Count;
            int have = sp + ge + sy + ou + ho, total = spT + geT + syT + ouT + hoT;
            float frac = total > 0 ? have / (float)total : 0;

            string verdict = frac >= 0.999f ? "Complete. There is nothing left to know. I checked, then I checked the checking."
                : frac >= 0.75f ? "Nearly everything, catalogued. The filing cabinet has asked for a second filing cabinet."
                : frac >= 0.4f ? "A respectable body of forbidden knowledge. Head office would be furious, if there were still a head office."
                : frac >= 0.1f ? "Early days. Most of this book is still me drawing question marks in the margins."
                : "Almost entirely blank. I have seen more thorough records on the back of a hand.";

            bool wide = CanvasWidth >= 1480;
            var side = V.Box("panel",
                V.Text("ON RECORD", "t-cap c-hazard"),
                V.Row("row", V.Text(Fmt.Pct(frac), "t-h1").Id("codex.total"), V.Text(have + " of " + total + " entries", "t-sm c-dim").St(new Style().Margin(10, 8, 0, 0))),
                Kit.Bar(frac, Theme.Good, null, 14).St(new Style().Margin(0, 2, 0, 10)),
                CodexLine("species", "Species", sp, spT),
                CodexLine("genes", "Genes", ge, geT),
                CodexLine("synergies", "Synergies", sy, syT),
                CodexLine("catalysts", "Outcomes", ou, ouT),
                CodexLine("hostiles", "Hostiles", ho, hoT),
                Kit.KeyVal("Hybrid crosses made", G.S.codex.hybrids.Count.ToString(CultureInfo.InvariantCulture)).St(new Style().Margin(0, 6, 0, 0)),
                V.Spacer(),
                Kit.DaveSays(verdict, frac >= 0.4f ? "proud" : "smug")).St(new Style().W(wide ? 360 : 318).Pad(12).Margin(0, 0, 12, 0));

            var labels = new[] { "Species", "Genes", "Synergies", "Catalysts", "Hostiles" };
            VNode content = codexTab == "genes" ? CodexGenes()
                : codexTab == "synergies" ? CodexSynergies()
                : codexTab == "catalysts" ? CodexCatalysts()
                : codexTab == "hostiles" ? CodexHostiles()
                : CodexSpecies();
            float sideW = wide ? 360 : 318;
            float mainW = CanvasWidth - SafeLeft - SafeRight - Theme.Pad * 2 - sideW - 12;
            int cols = Math.Max(3, (int)Math.Floor(mainW / 170f));
            codexTileW = (float)Math.Floor((mainW - cols * 8) / cols);
            var main = V.Box(null,
                Kit.Tabs("tab.codex", codexTabs, labels, codexTab, t => { codexTab = t; }, codexIcons),
                V.Scroll(null, content).Key("codex." + codexTab).St(new Style().Grow(1).Shrink(1).Basis(0).Margin(0, 10, 0, 0))).St(new Style().Grow(1).Shrink(1).Basis(0));

            return Kit.Screen("Codex", "Everything we were not supposed to write down", V.Row(null, side, main).St(new Style().Grow(1).Shrink(1).Basis(0)));
        }

        VNode CodexLine(string tab, string caption, int have, int total)
        {
            float f = total <= 0 ? 0 : have / (float)total;
            return V.Row("row",
                V.Text(caption.ToUpperInvariant(), "t-cap").St(new Style().W(Theme.Fs(104)).Color(codexTab == tab ? Theme.Hazard : Theme.Dim)),
                Kit.Bar(f, f >= 0.999f ? Theme.Good : Theme.Cyan, null, 10).St(new Style().Grow(1).Shrink(1).Basis(0)),
                V.Text(have + "/" + total, "t-bold t-right").St(new Style().W(Theme.Fs(64)).Font(FontId.Bold, Theme.Fs(15))),
                V.Text(Fmt.Pct(f), "t-right c-dim").St(new Style().W(Theme.Fs(48)).Font(FontId.Body, Theme.Fs(14)))).Id("codex.pct." + tab).St(new Style().Min(null, 30));
        }

        // ---- species

        VNode CodexSpecies()
        {
            var col = V.Box(null);
            var grid = V.Row(null).St(new Style().Wrap());
            for (int i = 0; i < SpeciesData.All.Count; i++)
            {
                var sp = SpeciesData.All[i];
                string sid = sp.id;
                int n; bool seen = G.S.codex.species.TryGetValue(sp.id, out n);
                VNode card;
                if (seen)
                {
                    Col rc = Theme.Rarity(sp.rarity);
                    card = V.Button("card", null,
                        V.Box(null,
                            V.Box(null, Kit.Creature(Kit.TypicalGenome(sp), sp.id, 132, 96)).St(new Style().Fill().J(Justify.End).Al(Align.Center)),
                            V.Box(null, Kit.Icon(sp.element, 18, Kit.ElementColour(sp.element))).St(new Style().Abs(null, 4, 4, null).Size(26, 26).Center().Radius(13).Bg(Theme.Bg1)),
                            V.Box(null).St(new Style().Abs(0, null, 0, 0).H(4).Bg(rc))).St(new Style().H(104).Bg(Theme.Bg0).Radius(8).Clip()),
                        V.Text(sp.name, "t-bold t-cut t-center").St(new Style().Margin(0, 6, 0, 0).Font(FontId.Bold, Theme.Fs(16))),
                        V.Text(SpeciesData.RarityNames[Math.Max(0, Math.Min(4, sp.rarity))] + "  ·  met ×" + n, "t-cut t-center").St(new Style().Font(FontId.Body, Theme.Fs(14)).Color(rc))).Id("codex.sp." + sp.id);
                    Kit.Wire(card, () => OpenSpeciesFile(sid), null);
                }
                else
                {
                    card = V.Button("card", null,
                        V.Box(null,
                            V.Box(null, Kit.Silhouette(sp.id, 132, 96)).St(new Style().Fill().J(Justify.End).Al(Align.Center).Opacity(0.55f)),
                            V.Box(null, V.Text("REDACTED", null).St(new Style().Font(FontId.Display, Theme.Fs(20)).Color(Theme.Bad).Border(3, Theme.Bad).Radius(5).Pad(8, 0).Rotate(-8).Spacing(2))).St(new Style().Fill().Center())).St(new Style().H(104).Bg(Theme.Bg0).Radius(8).Clip()),
                        V.Text("████████", "t-bold t-cut t-center c-faint").St(new Style().Margin(0, 6, 0, 0)),
                        V.Text("Not yet met", "t-cut t-center c-faint").St(new Style().Font(FontId.Body, Theme.Fs(14)))).Id("codex.sp." + sp.id);
                    Kit.Wire(card, () => Info("File Redacted", "Nobody here has met one of these, so the file is mostly black ink and a worrying outline. Expeditions bring back new species, more or less willingly."), null);
                }
                card.St(new Style().W(codexTileW).Pad(10).Margin(0, 0, 8, 8));
                grid.Add(card);
            }
            col.Add(grid);

            col.Add(Kit.Section("Hybrid crosses on record"));
            if (G.S.codex.hybrids.Count == 0)
                col.Add(Kit.Dim("None yet. The Breeding Chamber is where two perfectly good species become one questionable one."));
            else
            {
                var hy = V.Row(null).St(new Style().Wrap());
                foreach (var kv in G.S.codex.hybrids)
                {
                    string[] ids = kv.Key.Split('+');
                    var a = SpeciesData.Get(ids[0]); var b = ids.Length > 1 ? SpeciesData.Get(ids[1]) : null;
                    string name = a != null && b != null ? Game.HybridName(a, b) : "Hybrid";
                    hy.Add(V.Row("chip",
                        Kit.Icon("egg", 20, Theme.Rarity(2)).St(new Style().Margin(0, 0, 8, 0)),
                        V.Box(null,
                            V.Text(name, "t-bold"),
                            V.Text((a != null ? a.name : "?") + " × " + (b != null ? b.name : "?") + "  ·  hatched ×" + kv.Value, null).St(new Style().Font(FontId.Body, Theme.Fs(14)).Color(Theme.Dim)))).Key(kv.Key)
                        .St(new Style().Margin(0, 0, 8, 8).Pad(12, 6)));
                }
                col.Add(hy);
            }
            return col;
        }

        void OpenSpeciesFile(string speciesId)
        {
            var sp = SpeciesData.Get(speciesId);
            if (sp == null) return;
            OpenDialog("species", () =>
            {
                if (G == null) return null;
                int n; G.S.codex.species.TryGetValue(sp.id, out n);
                int held = 0;
                for (int i = 0; i < G.S.aliens.Count; i++) if (G.S.aliens[i].species == sp.id || G.S.aliens[i].species2 == sp.id) held++;
                var ab = AbilityData.Get(sp.ability); var ab2 = AbilityData.Get(sp.ability2);
                RoleDef role = null;
                for (int i = 0; i < SpeciesData.Roles.Count; i++) if (SpeciesData.Roles[i].id == sp.role) role = SpeciesData.Roles[i];
                float w = Math.Min(940, CanvasWidth - 60);
                var left = V.Box(null,
                    Kit.Photo(Kit.Creature(Kit.TypicalGenome(sp), sp.id, 220, 190, "idle", true), 260, 220, Kit.ElementColour(sp.element)),
                    V.Row(null, Kit.RarityTag(sp.rarity), Kit.ElementTag(sp.element).St(new Style().Margin(6, 0, 0, 0))).St(new Style().Margin(0, 8, 0, 6)),
                    V.Row(null,
                        Kit.StatBox("Health", sp.hp.ToString(CultureInfo.InvariantCulture)), Kit.StatBox("Attack", sp.atk.ToString(CultureInfo.InvariantCulture))),
                    V.Row(null,
                        Kit.StatBox("Defence", sp.def.ToString(CultureInfo.InvariantCulture)), Kit.StatBox("Speed", sp.spd.ToString(CultureInfo.InvariantCulture))),
                    V.Text("Met " + n + (n == 1 ? " time" : " times") + ". " + held + " on the premises now.", "t-sm c-dim t-wrap t-center").St(new Style().Margin(0, 2, 0, 0))).St(new Style().W(260));
                var page = Kit.Paper("Species file",
                    V.Text(sp.name, "t-h2 c-ink t-wrap"),
                    string.IsNullOrEmpty(sp.tagline) ? null : V.Text(sp.tagline, "t-type c-inkdim t-wrap"),
                    Kit.PaperRule(),
                    V.Text(sp.desc ?? "", "t-type-sm c-ink t-wrap"),
                    Kit.PaperRule(),
                    Kit.PaperLine("Threat", string.IsNullOrEmpty(sp.threat) ? "Unassessed" : sp.threat),
                    Kit.PaperLine("Weakness", string.IsNullOrEmpty(sp.weakness) ? "None admitted" : sp.weakness),
                    Kit.PaperLine("In containment", string.IsNullOrEmpty(sp.quirk) ? "Unremarkable" : sp.quirk.Replace("{a}", "One of them")),
                    Kit.PaperLine("Natural role", role != null ? role.name : "None"),
                    ab != null ? Kit.PaperLine("Signature", ab.name + ": " + ab.desc) : null,
                    ab2 != null ? Kit.PaperLine("Learns later", ab2.name) : null);
                var body = V.Row(null, left, V.Scroll(null, page).Key("species.page").St(new Style().Grow(1).Shrink(1).Basis(0).Margin(14, 0, 0, 0).Max(null, 470))).St(new Style().Al(Align.Start));
                var d = Kit.Dialog(null, body, Kit.Primary("btn.species.ok", "Filed", () => CloseModal("species")));
                d.St(new Style().W(w));
                return d;
            });
        }

        // ---- genes

        VNode CodexGenes()
        {
            var col = V.Box(null);
            col.Add(Kit.Dim("A gene is recorded the first time anything in the facility expresses it. A tick means something here has it right now. Tap one for the full entry."));
            for (int s = 0; s < GeneData.Slots.Length; s++)
            {
                string slot = GeneData.Slots[s];
                int seen = 0, total = 0;
                var chips = V.Row(null).St(new Style().Wrap());
                for (int i = 0; i < GeneData.Genes.Count; i++)
                {
                    var g = GeneData.Genes[i];
                    if (g.slot != slot) continue;
                    total++;
                    bool known = G.S.codex.genes.ContainsKey(g.id);
                    if (known) seen++;
                    string gid = g.id;
                    Col c = Kit.TierColour(g.tier);
                    var b = V.Button("chip", null).Id("codex.gene." + g.id);
                    b.Add(V.Box(null).St(new Style().Size(8, 8).Radius(g.tier >= 2 ? 0 : 4).Bg(known ? c : Theme.Faint).Margin(0, 0, 6, 0).Rotate(g.tier >= 2 ? 45 : 0)));
                    b.Add(V.Text(known ? g.name : "Unrecorded", "t-bold").St(new Style().Color(known ? Theme.Text : Theme.Faint)));
                    b.Add(V.Text(GeneData.TierNames[Math.Max(0, Math.Min(GeneData.TierNames.Length - 1, g.tier))].ToUpperInvariant(), null).St(new Style().Font(FontId.Bold, Theme.Fs(12)).Color(known ? c : Theme.Faint).Margin(8, 0, 0, 0).Spacing(0.8f)));
                    if (known && G.GeneOwned(g.id)) b.Add(Kit.Icon("check", 16, Theme.Good).St(new Style().Margin(6, 0, 0, 0)));
                    b.St(new Style().Border(2, known ? c : Theme.LineSoft).Pad(12, 4).Min(null, Theme.Touch - 12).Margin(0, 0, 8, 8));
                    if (known) Kit.Wire(b, () => OpenGeneInfo(gid), null);
                    else Kit.Wire(b, () => Info("Unrecorded Gene", "There is a gene of this grade for this slot and nobody here has seen it. Catalysts, expeditions and ill-advised breeding are the usual ways to find out."), null);
                    chips.Add(b);
                }
                col.Add(Kit.Section(GeneData.SlotNames[slot], V.Text(seen + " / " + total, "t-bold").St(new Style().Color(seen == total ? Theme.Good : Theme.Dim))));
                col.Add(chips);
            }
            return col;
        }

        // ---- synergies

        VNode CodexSynergies()
        {
            var col = V.Box(null);
            col.Add(Kit.Dim("A synergy wakes up when one specimen expresses every gene in the set. Until one is found, the file admits only how many genes it needs and which of them you have already recorded."));
            for (int i = 0; i < GeneData.Synergies.Count; i++)
            {
                var syn = GeneData.Synergies[i];
                bool found = G.S.codex.synergies.ContainsKey(syn.id);
                var genes = V.Row(null).St(new Style().Wrap().Margin(0, 6, 0, 0));
                int known = 0;
                for (int k = 0; k < syn.genes.Length; k++)
                {
                    var g = GeneData.Get(syn.genes[k]);
                    bool gk = g != null && G.S.codex.genes.ContainsKey(g.id);
                    if (gk) known++;
                    genes.Add(V.Box(null, Kit.GeneChip(g, !(found || gk), true)).Key("g" + k).St(new Style().Margin(0, 0, 6, 6)));
                }
                var ab = AbilityData.Get(syn.ability);
                var card = V.Box("panel", null).Key("syn." + syn.id).St(new Style().Pad(12, 10).Margin(0, 8, 0, 0));
                if (found)
                {
                    card.St(new Style().Border(2, Theme.Good.A(0.6f)));
                    card.Add(V.Row("row", Kit.Icon("star", 24, Theme.Good).St(new Style().Margin(0, 0, 10, 0)), Kit.Cut(syn.name, "t-h3"), Kit.Tag("Found", Theme.Good, "check").St(new Style().Self(Align.Center))));
                    card.Add(Kit.Para(syn.desc, "t-sm").St(new Style().Margin(0, 4, 0, 0)));
                    if (ab != null) card.Add(Kit.Para("Grants " + ab.name + ": " + ab.desc, "t-sm c-dim"));
                }
                else
                {
                    card.Add(V.Row("row", Kit.Icon("lock", 24, Theme.Faint).St(new Style().Margin(0, 0, 10, 0)), Kit.Cut("Unconfirmed synergy", "t-h3 c-dim"),
                        V.Text(known + " of " + syn.genes.Length + " genes recorded", "t-sm c-dim")));
                    card.Add(Kit.Para("Something happens when these " + syn.genes.Length + " genes share one body. Nobody has managed it yet.", "t-sm c-faint").St(new Style().Margin(0, 4, 0, 0)));
                }
                card.Add(genes);
                col.Add(card);
            }
            return col;
        }

        // ---- catalysts

        VNode CodexCatalysts()
        {
            var col = V.Box(null);
            col.Add(Kit.Dim("An outcome is recorded when a catalyst is seen to produce a gene. Recorded outcomes are named in the laboratory's forecast; the rest appear as 'Unrecorded' with honest odds."));
            for (int i = 0; i < GeneData.Catalysts.Count; i++)
            {
                var c = GeneData.Catalysts[i];
                bool unlocked = G.CatalystUnlocked(c);
                Col kc = Kit.CatalystColour(c.kind);
                int known = OutcomesKnown(c);
                var card = V.Box("panel", null).Key("cat." + c.id).St(new Style().Pad(12, 10).Margin(0, 8, 0, 0));
                card.Add(V.Row("row",
                    V.Box(null, Kit.Icon(unlocked ? Kit.CatalystIcon(c.kind) : "lock", 24, unlocked ? kc : Theme.Faint)).St(new Style().Size(42, 42).Center().Radius(10).Bg(Theme.Bg0).Border(2, unlocked ? kc : Theme.LineSoft).Margin(0, 0, 10, 0)),
                    V.Box(null,
                        V.Text(c.name, "t-h3 t-cut"),
                        V.Text(Kit.CatalystKindName(c.kind) + (unlocked ? "  ·  in stock ×" + G.Stock(c.id) : "  ·  " + G.SynthBlocker(c)), "t-cut").St(new Style().Font(FontId.Body, Theme.Fs(14)).Color(unlocked ? Theme.Dim : Theme.Hazard))).St(new Style().Grow(1).Shrink(1).Basis(0)),
                    c.targets.Count > 0 ? V.Text(known + " / " + c.targets.Count, "t-bold").St(new Style().Color(known == c.targets.Count ? Theme.Good : Theme.Dim).Margin(8, 0, 0, 0)) : null));
                card.Add(Kit.Para(c.desc, "t-type-sm c-dim").St(new Style().Margin(0, 4, 0, 0)));
                if (c.targets.Count > 0)
                {
                    var chips = V.Row(null).St(new Style().Wrap().Margin(0, 6, 0, 0));
                    for (int k = 0; k < c.targets.Count; k++)
                    {
                        var g = GeneData.Get(c.targets[k].gene);
                        bool seen = G.S.codex.outcomes.ContainsKey(c.id + ">" + c.targets[k].gene);
                        chips.Add(V.Box(null, Kit.GeneChip(g, !seen, true)).Key("t" + k).St(new Style().Margin(0, 0, 6, 6)));
                    }
                    card.Add(chips);
                }
                else if (c.instab <= 0) card.Add(Kit.Dim("Changes no genes. Lowers instability."));
                else card.Add(Kit.Dim("No fixed outcomes: it can turn any slot into anything of its grade. The laboratory lists the odds."));
                col.Add(card);
            }
            return col;
        }

        // ---- hostiles

        VNode CodexHostiles()
        {
            var col = V.Box(null);
            if (G.S.codex.seenEnemies.Count == 0)
            {
                col.Add(Kit.Empty("battle", "Nothing Has Attacked You Yet", "A clean sheet. DAVE describes this as 'statistically temporary' and has pre-printed the forms."));
                return col;
            }
            var grid = V.Row(null).St(new Style().Wrap());
            for (int i = 0; i < WorldData.Enemies.Count; i++)
            {
                var e = WorldData.Enemies[i];
                bool seen = G.S.codex.seenEnemies.Contains(e.id);
                string eid = e.id;
                VNode card;
                if (seen)
                {
                    card = V.Button("card", null,
                        V.Box(null, V.Box(null, Kit.EnemyPortrait(e, 132, 96)).St(new Style().Fill().J(Justify.End).Al(Align.Center)),
                            V.Box(null, Kit.Icon(e.element, 18, Kit.ElementColour(e.element))).St(new Style().Abs(null, 4, 4, null).Size(26, 26).Center().Radius(13).Bg(Theme.Bg1)),
                            e.boss ? V.Text("BOSS", "badge badge-bad").St(new Style().Abs(4, 4, null, null)) : null).St(new Style().H(104).Bg(Theme.Bg0).Radius(8).Clip()),
                        V.Text(e.name, "t-bold t-cut t-center").St(new Style().Margin(0, 6, 0, 0).Font(FontId.Bold, Theme.Fs(16))),
                        V.Text(Fmt.Cap(e.kind) + "  ·  " + Kit.ElementName(e.element), "t-cut t-center c-dim").St(new Style().Font(FontId.Body, Theme.Fs(14)))).Id("codex.en." + e.id);
                    Kit.Wire(card, () => OpenHostileFile(eid), null);
                }
                else
                {
                    card = V.Button("card", null,
                        V.Box(null, Kit.Icon("lock", 40, Theme.Faint)).St(new Style().H(104).Center().Bg(Theme.Bg0).Radius(8)),
                        V.Text("████████", "t-bold t-cut t-center c-faint").St(new Style().Margin(0, 6, 0, 0)),
                        V.Text("Not yet encountered", "t-cut t-center c-faint").St(new Style().Font(FontId.Body, Theme.Fs(14)))).Id("codex.en." + e.id);
                    Kit.Wire(card, () => Info("Unknown Hostile", "Something out there has not tried to kill you yet. It is only a matter of scheduling."), null);
                }
                card.St(new Style().W(codexTileW).Pad(10).Margin(0, 0, 8, 8));
                grid.Add(card);
            }
            col.Add(grid);
            return col;
        }

        void OpenHostileFile(string enemyId)
        {
            var e = WorldData.Enemy(enemyId);
            if (e == null) return;
            OpenDialog("hostile", () =>
            {
                var strong = AbilityData.StrongAgainst(e.element);
                var weakTo = new List<string>();
                foreach (var kv in AbilityData.ElementNames)
                    if (Array.IndexOf(AbilityData.StrongAgainst(kv.Key), e.element) >= 0) weakTo.Add(Kit.ElementName(kv.Key));
                var strongNames = new List<string>();
                for (int i = 0; i < strong.Length; i++) strongNames.Add(Kit.ElementName(strong[i]));
                var abil = V.Box(null);
                for (int i = 0; i < e.abilities.Length; i++)
                {
                    var ab = AbilityData.Get(e.abilities[i]);
                    if (ab != null) abil.Add(Kit.Para(Kit.Bold(ab.name + ".") + " " + ab.desc, "t-sm").Key("ab" + i).St(new Style().Margin(0, 2)));
                }
                var body = V.Row(null,
                    V.Box(null,
                        Kit.Photo(Kit.EnemyPortrait(e, 200, 170), 230, 200, Kit.ElementColour(e.element)),
                        V.Row(null, Kit.ElementTag(e.element), e.boss ? Kit.Tag("Boss", Theme.Bad, "warn").St(new Style().Margin(6, 0, 0, 0)) : null, e.flying ? Kit.Tag("Flying", Theme.Cyan, "up").St(new Style().Margin(6, 0, 0, 0)) : null).St(new Style().Margin(0, 8, 0, 0))).St(new Style().W(230)),
                    V.Box(null,
                        Kit.Para(e.desc ?? "", "t-body c-dim"),
                        V.Row(null,
                            Kit.StatBox("Health", e.hp.ToString(CultureInfo.InvariantCulture)), Kit.StatBox("Attack", e.atk.ToString(CultureInfo.InvariantCulture)),
                            Kit.StatBox("Defence", e.def.ToString(CultureInfo.InvariantCulture)), Kit.StatBox("Speed", e.spd.ToString(CultureInfo.InvariantCulture))).St(new Style().Margin(0, 8, -6, 0)),
                        Kit.KeyVal("Weak to", weakTo.Count > 0 ? string.Join(", ", weakTo.ToArray()) : "nothing in particular", Theme.Good),
                        Kit.KeyVal("Strong against", strongNames.Count > 0 ? string.Join(", ", strongNames.ToArray()) : "nothing in particular", Theme.Bad),
                        Kit.KeyVal("Usually stands", e.row == 0 ? "In the front row" : "In the back row"),
                        abil.kids != null ? Kit.Section("Known tricks") : null,
                        abil.kids != null ? abil : null).St(new Style().Grow(1).Shrink(1).Basis(0).Margin(14, 0, 0, 0))).St(new Style().Al(Align.Start));
                var d = Kit.Dialog(e.name, body, Kit.Primary("btn.hostile.ok", "Noted", () => CloseModal("hostile")));
                d.St(new Style().W(Math.Min(820, CanvasWidth - 60)));
                return d;
            });
        }
    }
}
