using System;
using System.Collections.Generic;
using System.Globalization;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// Kit widgets for the specimen side of the facility: creature pictures drawn from a genome, gene chips, odds
    /// rows, meters, the specimen tile, and the vector bits the laboratory draws itself (the stabiliser gauge, tank
    /// glass, card frame stand-in). Used by the specimens, genetics, breeding, codex and share-card screens.
    /// </summary>
    public static partial class Kit
    {
        // ------------------------------------------------------------------ numbers

        /// <summary>An honest percentage: "0%", "&lt;1%", "7.5%", "42%". Small chances keep a decimal so they never round to nothing.</summary>
        public static string Chance(float f)
        {
            if (float.IsNaN(f) || f <= 0) return "0%";
            float pct = f * 100f;
            if (pct < 0.95f) return "<1%";
            if (pct < 9.95f) return pct.ToString("0.#", CultureInfo.InvariantCulture) + "%";
            return Math.Round(pct).ToString(CultureInfo.InvariantCulture) + "%";
        }

        public static string Signed1(float v)
        {
            return (v >= 0 ? "+" : "-") + Math.Abs(v).ToString("0.#", CultureInfo.InvariantCulture);
        }

        // ------------------------------------------------------------------ colours

        public static Col TierColour(int tier) { return Theme.Rarity(tier >= 3 ? 4 : Math.Max(0, tier)); }

        public static Col ElementColour(string element)
        {
            string css;
            return element != null && AbilityData.ElementColours.TryGetValue(element, out css) ? Theme.Hex(css, Theme.Dim) : Theme.Dim;
        }

        public static string ElementName(string element)
        {
            string n;
            return element != null && AbilityData.ElementNames.TryGetValue(element, out n) ? n : "Unclassified";
        }

        public static Col CatalystColour(string kind)
        {
            switch (kind)
            {
                case "radioactive": return ElementColour("RAD");
                case "biological": return ElementColour("FLESH");
                case "cybernetic": return Theme.Cyan;
                case "environmental": return ElementColour("MOIST");
                case "rare": return ElementColour("VOID");
                case "admin": return ElementColour("ADMIN");
                case "serum": return Theme.Good;
                default: return Theme.Dim;
            }
        }

        public static string CatalystIcon(string kind)
        {
            if (IconArt.Has(kind)) return kind;
            switch (kind)
            {
                case "radioactive": return "RAD";
                case "biological": return "biomass";
                case "cybernetic": return "circuits";
                case "environmental": return "water";
                case "rare": return "VOID";
                case "admin": return "ADMIN";
                case "serum": return "medicine";
                default: return "dna";
            }
        }

        public static string CatalystKindName(string kind)
        {
            switch (kind)
            {
                case "radioactive": return "Radioactive";
                case "biological": return "Biological";
                case "cybernetic": return "Cybernetic";
                case "environmental": return "Environmental";
                case "rare": return "Unexplained";
                case "admin": return "Administrative";
                case "serum": return "Serum";
                default: return "Miscellaneous";
            }
        }

        // ------------------------------------------------------------------ creature art

        /// <summary>A creature drawn from any genome (a living specimen's, a "before" snapshot, a species default).</summary>
        public static VNode Creature(Genome genome, string speciesId, float w, float h, string mood = "idle", bool animated = false)
        {
            var g = genome; string sp = speciesId ?? ""; string m = mood ?? "idle";
            var art = V.Art((p, ww, hh, t) => CreatureArt.Draw(p, ww, hh, g, sp, t, m), "cr:" + sp + ":" + m + ":" + GenomeKey(g), w, h);
            art.animated = animated && !Theme.ReducedMotion;
            return art;
        }

        /// <summary>The picture of a living specimen with its current mood (hurt, loose, angry, happy).</summary>
        public static VNode AlienArt(Game g, Alien a, float w, float h, bool animated = false)
        {
            string mood = a.injuredUntil > g.Now ? "hurt" : a.busy == "loose" ? "loose" : a.mood < 30 ? "angry" : a.mood > 80 ? "happy" : "idle";
            return Creature(a.genome, a.species, w, h, mood, animated);
        }

        static readonly Dictionary<string, Genome> typical = new Dictionary<string, Genome>();

        /// <summary>The textbook example of a species: its default genes and colours (codex plates, hatchling previews).</summary>
        public static Genome TypicalGenome(SpeciesDef sp)
        {
            Genome g;
            if (sp == null) return new Genome();
            if (typical.TryGetValue(sp.id, out g)) return g;
            g = new Genome { hue = sp.hue, hue2 = sp.hue2, size = sp.size, pattern = 0, lookSeed = 69u + (uint)sp.id.Length * 7919u };
            for (int i = 0; i < GeneData.Slots.Length; i++)
            {
                string gene = sp.genes != null && i < sp.genes.Length ? sp.genes[i] : "";
                g.slots[GeneData.Slots[i]] = new GenePair { a = gene, b = gene };
            }
            typical[sp.id] = g;
            return g;
        }

        public static VNode Silhouette(string speciesId, float w, float h)
        {
            string sp = speciesId ?? "";
            return V.Art((p, ww, hh, t) => CreatureArt.DrawSilhouette(p, ww, hh, sp), "sil:" + sp, w, h);
        }

        public static VNode Egg(int hue, int hue2, float w, float h, bool animated = false)
        {
            var art = V.Art((p, ww, hh, t) => CreatureArt.DrawEgg(p, ww, hh, hue, hue2, t), "egg:" + hue + ":" + hue2, w, h);
            art.animated = animated && !Theme.ReducedMotion;
            return art;
        }

        public static VNode EnemyPortrait(EnemyDef def, float w, float h)
        {
            var d = def;
            return V.Art((p, ww, hh, t) => EnemyArt.Draw(p, ww, hh, d, t), "en:" + (d != null ? d.id : "-"), w, h);
        }

        /// <summary>A dark, bracketed "evidence photograph" box around a picture. The art sits on the floor line.</summary>
        public static VNode Photo(VNode art, float w, float h, Col? tint = null, bool brackets = true)
        {
            Col c = tint ?? Theme.Teal;
            Col glow = c;
            var box = V.Box(null).St(S().Size(w, h).Bg(Theme.Bg0).Radius(10).Clip().Border(2, Theme.LineSoft));
            box.Add(V.Art((p, ww, hh, t) => GenDraw.Backdrop(p, ww, hh, glow), "photo.bg:" + glow.Css(), w - 4, h - 4).St(S().Abs(0, 0, null, null)));
            if (art != null) box.Add(V.Box(null, art).St(S().Fill().J(Justify.End).Al(Align.Center).Pad(0, 0, 0, 6)));
            if (brackets)
            {
                Col b = Theme.Faint;
                box.Add(V.Art((p, ww, hh, t) => UiDraw.Corners(p, ww, hh, b, 6, 14, 2.5f), "photo.corners:" + b.Css(), w - 4, h - 4).St(S().Abs(0, 0, null, null)));
            }
            return box;
        }

        // ------------------------------------------------------------------ tags and chips

        public static VNode ElementTag(string element)
        {
            Col c = ElementColour(element);
            return Tag(ElementName(element), c, element);
        }

        /// <summary>Short status tag for a specimen (state is never colour alone: it always carries the words).</summary>
        public static VNode StateTag(Game g, Alien a)
        {
            string tone;
            string s = SpecimenState(g, a, out tone);
            return Tag(s, Theme.Tone(tone == "info" ? "good" : tone), tone == "info" ? "check" : Theme.ToneIcon(tone));
        }

        /// <summary>contained | working | on expedition | loose | injured | in the lab, in the facility's own words.</summary>
        public static string SpecimenState(Game g, Alien a, out string tone)
        {
            tone = "info";
            if (a.busy == "loose") { tone = "bad"; return "Loose"; }
            if (a.injuredUntil > g.Now) { tone = "bad"; return "Injured"; }
            if (a.busy.StartsWith("exp")) { tone = "warn"; return "On expedition"; }
            if (a.busy.StartsWith("job"))
            {
                tone = "warn";
                var j = g.JobOfUnit(Game.Ref(a));
                string kind = j != null ? j.kind : "";
                return kind == "mutate" ? "In the lab" : kind == "breed" ? "Breeding" : kind == "train" ? "Training" : "Busy";
            }
            if (a.busy != "") { tone = "warn"; return "Busy"; }
            if (a.work >= 0) { tone = "dave"; return "Working"; }
            return "Contained";
        }

        /// <summary>A gene as a chip: tier-coloured edge, the name, and the tier in words. hidden = not yet discovered.</summary>
        public static VNode GeneChip(GeneDef gene, bool hidden = false, bool compact = false)
        {
            if (gene == null)
                return V.Row("chip", V.Text("None", "t-sm c-faint")).St(S().Self(Align.Start));
            Col c = TierColour(gene.tier);
            var chip = V.Row("chip").St(S().Border(2, c).Pad(compact ? 6 : 8, compact ? 1 : 3).Shrink(1));
            chip.Add(V.Box(null).St(S().Size(8, 8).Radius(gene.tier >= 2 ? 0 : 4).Bg(c).Margin(0, 0, 6, 0).Rotate(gene.tier >= 2 ? 45 : 0)));
            chip.Add(V.Text(hidden ? "Unrecorded" : gene.name, (compact ? "t-sm" : "t-bold") + " t-cut").St(hidden ? S().Color(Theme.Dim) : S()));
            chip.Add(V.Text(GeneData.TierNames[Math.Max(0, Math.Min(GeneData.TierNames.Length - 1, gene.tier))].ToUpperInvariant(), null)
                .St(S().Font(FontId.Bold, Theme.Fs(12)).Color(c).Margin(8, 0, 0, 0).Spacing(0.8f)));
            return chip;
        }

        /// <summary>Label, a bar from 0 to 100 and the number, with an icon so the meaning never rests on colour.</summary>
        public static VNode Meter(string label, float value, Col colour, string icon, string valueText = null, float valueW = 52)
        {
            return V.Row("row",
                Icon(icon, 20, colour).St(S().Margin(0, 0, 6, 0)),
                V.Text(label.ToUpperInvariant(), "t-cap").St(S().W(Theme.Fs(118))),
                Bar(value / 100f, colour, null, 14).St(S().Grow(1).Shrink(1).Basis(0)),
                V.Text(valueText ?? Math.Round(value).ToString(CultureInfo.InvariantCulture), "t-bold t-right").St(S().W(Theme.Fs(valueW)).Margin(6, 0, 0, 0))).St(S().Min(null, 30));
        }

        /// <summary>A meter with room to talk: icon, label and a worded value on one line, the bar underneath at full width.</summary>
        public static VNode MeterStacked(string label, float value, Col colour, string icon, string valueText)
        {
            return V.Box(null,
                V.Row("row",
                    Icon(icon, 20, colour).St(S().Margin(0, 0, 6, 0)),
                    Cut(label.ToUpperInvariant(), "t-cap"),
                    V.Text(valueText ?? "", "t-bold").St(S().Margin(8, 0, 0, 0))),
                Bar(value / 100f, colour, null, 12).St(S().Margin(0, 4, 0, 0)));
        }

        public static Col MoodColour(float mood) { return mood < 30 ? Theme.Bad : mood > 70 ? Theme.Good : Theme.Hazard; }
        public static string MoodWord(float mood) { return mood < 15 ? "Mutinous" : mood < 30 ? "Sulking" : mood < 50 ? "Unimpressed" : mood < 70 ? "Tolerating it" : mood < 85 ? "Content" : "Delighted"; }
        public static Col InstabColour(float v) { return v >= Game.InstabilityLockAt ? Theme.Bad : v >= Game.InstabilityWobbleFrom ? Theme.Hazard : v >= 30 ? Theme.Cyan : Theme.Good; }
        public static string InstabWord(float v) { return v >= Game.InstabilityLockAt ? "Critical" : v >= Game.InstabilityWobbleFrom ? "Wobbling" : v >= 30 ? "Twitchy" : v >= 1 ? "Settled" : "Rock solid"; }

        /// <summary>One boxed number: caption above, value below (stat grids).</summary>
        public static VNode StatBox(string caption, string value, Col? colour = null, string delta = null, Col? deltaColour = null)
        {
            var val = V.Row("row", V.Text(value, "t-h3").St(colour.HasValue ? S().Color(colour.Value) : S()));
            if (!string.IsNullOrEmpty(delta)) val.Add(V.Text(delta, "t-sm").St(S().Color(deltaColour ?? Theme.Dim).Margin(6, 0, 0, 0)));
            val.St(S().J(Justify.Center));
            // captions keep their size with large text on: three of these share a 380-wide column and the value is the point
            return V.Box("panel-inset", V.Text(caption.ToUpperInvariant(), "t-cap t-center").St(S().Font(FontId.Bold, 14).Spacing(caption.Length > 9 ? 0.4f : 1.2f)), val).St(S().Pad(6, 6).Grow(1).Shrink(1).Basis(0).Margin(0, 0, 6, 6).Min(84, null));
        }

        /// <summary>One line of a forecast: what, where, how likely, and a bar the same length as the likelihood.</summary>
        public static VNode OddsRow(string key, GeneDef gene, bool hidden, string slotName, float chance, float scaleMax, string note = null)
        {
            Col c = gene != null ? TierColour(gene.tier) : Theme.Dim;
            float frac = scaleMax <= 0 ? 0 : Math.Max(0.02f, Math.Min(1f, chance / scaleMax));
            var left = V.Box(null,
                V.Row("row", GeneChip(gene, hidden, true)),
                V.Text(slotName + (string.IsNullOrEmpty(note) ? "" : "  ·  " + note), "t-cut c-faint").St(S().Font(FontId.Body, Theme.Fs(14)).Margin(2, 2, 0, 0)))
                .St(S().Grow(1).Shrink(1).Basis(0));
            var right = V.Box(null,
                V.Text(Chance(chance), "t-num t-right"),
                Bar(frac, c, null, 8).St(S().Margin(0, 2, 0, 0))).St(S().W(Theme.Fs(86)).Margin(8, 0, 0, 0));
            return V.Row("row", left, right).Key(key).St(S().Min(null, 46).Pad(0, 2));
        }

        // ------------------------------------------------------------------ the specimen tile

        /// <summary>
        /// Roster tile: picture from the genome, level, element, favourite star, name, species, rarity and state.
        /// off = why it cannot be chosen (pickers): the tile stays visible, dimmed, and explains itself when tapped.
        /// </summary>
        public static VNode SpecimenTile(Game g, Alien a, string id, Action onClick, bool selected = false, string off = null, float width = 172, string footer = null)
        {
            string tone;
            string state = SpecimenState(g, a, out tone);
            var st = g.AlienStats(a);
            int rarity = g.AlienRarity(a);
            Col rc = Theme.Rarity(rarity);
            float pw = width - 20;
            var pic = V.Box(null,
                V.Box(null, AlienArt(g, a, pw - 8, 96)).St(S().Fill().J(Justify.End).Al(Align.Center)),
                V.Row("badge badge-hazard", V.Text("L" + a.level)).St(S().Abs(4, 4, null, null)),
                V.Box(null, Icon(st.element, 18, ElementColour(st.element))).St(S().Abs(null, 4, 4, null).Size(26, 26).Center().Radius(13).Bg(Theme.Bg1)),
                a.favourite ? Icon("star", 18, Theme.Hazard).St(S().Abs(null, null, 6, 6)) : null,
                V.Box(null).St(S().Abs(0, null, 0, 0).H(4).Bg(rc)))
                .St(S().H(104).Bg(Theme.Bg0).Radius(8).Clip());
            Col toneCol = tone == "info" ? Theme.Dim : Theme.Tone(tone);
            var tile = V.Button("card" + (selected ? " card-on" : ""), null,
                pic,
                V.Text(a.name, "t-bold t-cut t-center").St(S().Margin(0, 6, 0, 0).Font(FontId.Bold, Theme.Fs(16))),
                V.Text(g.SpeciesName(a), "t-cut t-center c-dim").St(S().Font(FontId.Body, Theme.Fs(14))),
                V.Row(null,
                    tone == "info" ? null : Icon(Theme.ToneIcon(tone), 14, toneCol).St(S().Margin(0, 2, 4, 0)),
                    V.Text(footer ?? state, "t-cut").St(S().Font(FontId.Bold, Theme.Fs(14)).Color(footer != null ? Theme.Text : toneCol).Shrink(1)))
                    .St(S().J(Justify.Center).Margin(0, 3, 0, 0).Min(null, 20)))
                .Id(id);
            tile.St(S().W(width).Pad(selected ? 9 : 10).Margin(0, 0, 8, 8));
            Wire(tile, onClick, off);
            return tile;
        }

        /// <summary>A small square portrait for list rows.</summary>
        public static VNode SpecimenThumb(Game g, Alien a, float size = 56)
        {
            if (a == null) return V.Box(null, Icon("aliens", size * 0.6f, Theme.Faint)).St(S().Size(size, size).Center().Bg(Theme.Bg0).Radius(8));
            return V.Box(null, V.Box(null, AlienArt(g, a, size - 6, size - 6)).St(S().Fill().J(Justify.End).Al(Align.Center)))
                .St(S().Size(size, size).Bg(Theme.Bg0).Radius(8).Clip());
        }

        /// <summary>A caption with a count on the right, e.g. "TANKS" … "1 / 2".</summary>
        public static VNode Heading(string title, string right = null, Col? rightColour = null)
        {
            var r = V.Row("row", Cut(title.ToUpperInvariant(), "t-cap c-hazard")).St(S().Min(null, 26).Margin(0, 0, 0, 6));
            if (!string.IsNullOrEmpty(right)) r.Add(V.Text(right, "t-bold").St(S().Color(rightColour ?? Theme.Dim).Margin(8, 0, 0, 0)));
            return r;
        }

        /// <summary>Completion line: caption, "12 / 82", bar and percentage.</summary>
        public static VNode Progress(string caption, int have, int total, Col? colour = null)
        {
            float f = total <= 0 ? 0 : have / (float)total;
            return V.Row("row",
                V.Text(caption.ToUpperInvariant(), "t-cap").St(S().W(Theme.Fs(108))),
                Bar(f, colour ?? Theme.Good, null, 12).St(S().Grow(1).Shrink(1).Basis(0)),
                V.Text(have + " / " + total, "t-bold t-right").St(S().W(Theme.Fs(86))),
                V.Text(Fmt.Pct(f), "t-sm c-dim t-right").St(S().W(Theme.Fs(52)))).St(S().Min(null, 26));
        }

        /// <summary>A quotation on paper: behaviour notes, DAVE's verdicts.</summary>
        public static VNode Quote(string text, string attribution = null)
        {
            var box = V.Box(null, V.Text("“" + text + "”", "t-type t-wrap c-ink")).St(S().Bg(Theme.Paper).Border(2, Theme.PaperLine).Radius(4).Pad(12, 8));
            if (!string.IsNullOrEmpty(attribution)) box.Add(V.Text("— " + attribution, "t-type-sm c-inkdim t-right").St(S().Margin(0, 4, 0, 0)));
            return box;
        }

        /// <summary>DAVE's opinion, inline: his face and a terminal line.</summary>
        public static VNode DaveSays(string line, string mood = "smug")
        {
            return V.Row(null,
                Dave(48, mood, true).St(S().Margin(0, 0, 10, 0)),
                V.Box(null,
                    V.Text("D.A.V.E.", "t-cap c-cyan"),
                    V.Text(line ?? "", "t-term-sm t-wrap")).St(S().Grow(1).Shrink(1).Basis(0)))
                .St(S().Bg(Area69.Art.Col.Hex(0x061c20)).Border(2, Theme.CyanDark).Radius(10).Pad(10, 8).Al(Align.Center));
        }

        /// <summary>A smaller rubber stamp in any colour, for stacking on photographs without burying the subject.</summary>
        public static VNode SmallStamp(string word, Col c, float rotate)
        {
            var n = V.Text((word ?? "").ToUpperInvariant(), "stamp").St(S().Font(FontId.Display, Theme.Fs(20)).Border(3, c).Color(c).Rotate(rotate).Pad(9, 1).Spacing(1.5f).Bg(Theme.Bg0.A(0.72f)));
            if (!Theme.ReducedMotion) n.enter = "stamp";
            return n;
        }

        /// <summary>One typed line on a paper page: a label column wide enough for "IN CONTAINMENT", then the value.</summary>
        public static VNode PaperLine(string label, string value, float labelW = 150)
        {
            return V.Row(null,
                V.Text(label.ToUpperInvariant(), "t-type-sm c-inkdim").St(S().W(Theme.Fs(labelW)).Shrink(0).Font(FontId.Typewriter, Theme.Fs(14)).Margin(0, 3, 0, 0)),
                V.Text(value ?? "", "t-type-sm c-ink t-wrap").St(S().Grow(1).Shrink(1).Basis(0))).St(S().Margin(0, 3));
        }

        /// <summary>Scales a fixed-size node (a 1200×630 share card) into a smaller box without re-laying it out.</summary>
        public static VNode Scaled(VNode node, float nativeW, float nativeH, float scale)
        {
            float w = (float)Math.Round(nativeW * scale), h = (float)Math.Round(nativeH * scale);
            node.St(S().Abs((w - nativeW) / 2f, (h - nativeH) / 2f, null, null).Size(nativeW, nativeH).Scale(scale));
            return V.Box(null, node).St(S().Size(w, h).Clip());
        }
    }

    /// <summary>Vector drawing owned by the laboratory screens (no game art here: gauges, glass, frames).</summary>
    public static class GenDraw
    {
        /// <summary>Soft floor glow behind a specimen picture.</summary>
        public static void Backdrop(Painter p, float w, float h, Col glow)
        {
            p.Rect(0, 0, w, h, Theme.Bg0);
            p.Ellipse(w * 0.5f, h * 0.94f, w * 0.46f, h * 0.16f, glow.A(0.16f));
            p.Ellipse(w * 0.5f, h * 0.94f, w * 0.30f, h * 0.09f, glow.A(0.20f));
            for (float y = 6; y < h; y += 8) p.Rect(0, y, w, 1, Col.White.A(0.018f));
        }

        /// <summary>
        /// The stabiliser gauge: a track, the green band (with its bright core), earlier rounds' marks and the needle.
        /// pos 0..1 is where the needle is. All geometry is in fractions of the track so scoring and drawing agree.
        /// </summary>
        public static void Gauge(Painter p, float w, float h, float pos, float zoneCentre, float zoneWidth, float coreFrac, int lockedTone, Col good, Col hazard, Col bad)
        {
            float padX = 16, top = h * 0.30f, th = h * 0.40f, tw = w - padX * 2;
            Col ink = Col.Hex(0x05090b);
            p.Rect(padX - 6, top - 6, tw + 12, th + 12, Col.Hex(0x1b292e), Col.Hex(0x3a545b), 2, 10);
            p.Rect(padX, top, tw, th, ink, 6);
            // ticks
            for (int i = 0; i <= 20; i++)
            {
                float x = padX + tw * i / 20f;
                p.Line(x, top + th + 8, x, top + th + (i % 5 == 0 ? 20 : 14), Col.Hex(0x748b8c).A(i % 5 == 0 ? 0.9f : 0.5f), i % 5 == 0 ? 2f : 1.2f);
            }
            // the band and its core
            float z0 = Math.Max(0, zoneCentre - zoneWidth / 2), z1 = Math.Min(1, zoneCentre + zoneWidth / 2);
            p.Rect(padX + tw * z0, top, tw * (z1 - z0), th, good.A(0.38f));
            float c0 = Math.Max(0, zoneCentre - zoneWidth * coreFrac / 2), c1 = Math.Min(1, zoneCentre + zoneWidth * coreFrac / 2);
            p.Rect(padX + tw * c0, top, tw * (c1 - c0), th, good);
            // hatch the band so it reads without colour
            for (float x = padX + tw * z0 + 4; x < padX + tw * z1 - 2; x += 9) p.Line(x, top + th - 3, x + 5, top + 3, ink.A(0.35f), 1.5f);
            p.Line(padX + tw * zoneCentre, top - 12, padX + tw * zoneCentre, top - 4, good, 3);
            // needle
            float nx = padX + tw * Math.Max(0f, Math.Min(1f, pos));
            Col nc = lockedTone == 0 ? hazard : lockedTone == 1 ? good : lockedTone == 2 ? hazard : bad;
            p.Rect(nx - 3, top - 10, 6, th + 20, nc, ink, 1.5f, 3);
            p.Poly(nc, ink, 1.5f, nx - 11, top - 22, nx + 11, top - 22, nx, top - 6);
            p.Poly(nc, ink, 1.5f, nx - 11, top + th + 22, nx + 11, top + th + 22, nx, top + th + 6);
        }

        /// <summary>A specimen tank: glass cylinder with liquid, a cap and bubbles. fill 0..1 = how far the job has got.</summary>
        public static void Tank(Painter p, float w, float h, Col liquid, float fill, float t)
        {
            Col ink = Col.Hex(0x05090b), steel = Col.Hex(0x3a545b), steelDark = Col.Hex(0x1b292e);
            float cx = w / 2, gw = w * 0.78f, gx = cx - gw / 2, gy = h * 0.10f, gh = h * 0.80f;
            p.Rect(gx, gy, gw, gh, liquid.Dark(0.75f).A(0.9f), ink, 2, gw * 0.18f);
            float lh = gh * (0.25f + 0.65f * Math.Max(0f, Math.Min(1f, fill)));
            p.Rect(gx + 3, gy + gh - lh, gw - 6, lh - 3, liquid.A(0.35f), gw * 0.14f);
            p.Rect(gx + 3, gy + gh - lh, gw - 6, 3, liquid.A(0.8f));
            for (int i = 0; i < 6; i++)
            {
                float ph = (t * (0.22f + i * 0.05f) + i * 0.37f) % 1f;
                float bx = gx + gw * (0.2f + 0.12f * i) + (float)Math.Sin(t * 2 + i) * 3;
                float by = gy + gh - 6 - ph * (lh - 12);
                if (lh > 18) p.Circle(bx, by, 2 + (i % 3), liquid.Light(0.5f).A(0.55f));
            }
            p.Rect(gx + gw * 0.12f, gy + 8, gw * 0.10f, gh - 16, Col.White.A(0.10f), gw * 0.05f);
            p.Rect(gx - 4, gy - 6, gw + 8, 12, steel, ink, 2, 4);
            p.Rect(gx - 6, gy + gh - 6, gw + 12, 14, steelDark, ink, 2, 4);
        }

        sealed class Probe : IPainterBackend
        {
            public int paints;
            public void BeginPath() { }
            public void MoveTo(float x, float y) { }
            public void LineTo(float x, float y) { }
            public void CubicTo(float c1x, float c1y, float c2x, float c2y, float x, float y) { }
            public void ClosePath() { }
            public void Fill(Col colour) { paints++; }
            public void Stroke(Col colour, float width, bool roundCaps) { paints++; }
        }

        static int frameProbe = -1;

        /// <summary>True once BrandArt.DrawCardFrame paints more than its placeholder rectangle.</summary>
        public static bool CardFrameIsReal
        {
            get
            {
                if (frameProbe < 0)
                {
                    var probe = new Probe();
                    try { BrandArt.DrawCardFrame(new Painter(probe), 1200, 630, "default"); } catch (Exception) { probe.paints = 0; }
                    frameProbe = probe.paints > 2 ? 1 : 0;
                }
                return frameProbe == 1;
            }
        }

        /// <summary>
        /// Share-card backdrop and frame. Uses the brand art when it exists; until then a manila folder (default) or a
        /// black-and-gold-foil folder (gold) drawn here, so cards are presentable from day one.
        /// </summary>
        public static void CardFrame(Painter p, float w, float h, string style)
        {
            if (CardFrameIsReal) { BrandArt.DrawCardFrame(p, w, h, style); return; }
            bool gold = style == "gold";
            Col paper = gold ? Col.Hex(0x17130a) : Col.Hex(0xe9d7a8);
            Col edge = gold ? Col.Hex(0xe8c36a) : Col.Hex(0xb39b63);
            Col dark = gold ? Col.Hex(0x0c0a05) : Col.Hex(0xd4bd84);
            Col stripeA = gold ? Col.Hex(0xe8c36a) : Col.Hex(0xf7c325), stripeB = gold ? Col.Hex(0x17130a) : Col.Hex(0x1d1702);
            p.Rect(0, 0, w, h, dark);
            // folder tab and sheet
            p.Rect(36, 14, 300, 44, paper, edge, 3, 8);
            p.Rect(18, 46, w - 36, h - 64, paper, edge, 3, 10);
            // faint ruled lines
            for (float y = 110; y < h - 40; y += 34) p.Rect(40, y, w - 80, 1.5f, edge.A(gold ? 0.10f : 0.22f));
            // coffee ring, because of course
            p.CirclePath(w - 150, h - 130, 62); p.Stroke((gold ? edge : Col.Hex(0x7a5a2c)).A(gold ? 0.10f : 0.13f), 7);
            p.CirclePath(w - 146, h - 127, 56); p.Stroke((gold ? edge : Col.Hex(0x7a5a2c)).A(0.06f), 3);
            // hazard strip along the bottom
            p.Save(); p.Translate(18, h - 34);
            UiDraw.Stripes(p, w - 36, 16, stripeA, stripeB);
            p.Restore();
            UiDraw.Corners(p, w, h, edge, 8, 34, 4);
        }
    }
}
