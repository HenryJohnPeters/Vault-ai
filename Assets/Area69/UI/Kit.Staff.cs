using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// Kit widgets shared by the staff, robot, workshop and research screens: item pictures, plain-English modifier
    /// lines, meters, stepped tier tracks, dossier furniture and running-job slots.
    /// </summary>
    public static partial class Kit
    {
        // ------------------------------------------------------------------ item pictures

        sealed class PaintCounter : IPainterBackend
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

        static int itemArtProbe = -1;       // -1 unknown, 0 placeholder, 1 painted

        /// <summary>True once ItemArt.Draw paints more than its one-box placeholder (probed once, like UiArt does).</summary>
        static bool ItemArtIsReal()
        {
            if (itemArtProbe >= 0) return itemArtProbe == 1;
            var probe = new PaintCounter();
            try { ItemArt.Draw(new Painter(probe), 64, 64, "w_pistol", 0); } catch (Exception) { probe.paints = 0; }
            itemArtProbe = probe.paints > 2 ? 1 : 0;
            return itemArtProbe == 1;
        }

        /// <summary>Glyph used for an item, supply or catalyst while its picture is unpainted (and as a slot icon).</summary>
        public static string SlotIcon(string slotOrDef)
        {
            var def = ItemData.Get(slotOrDef);
            string slot = def != null ? def.slot : slotOrDef;
            switch (slot)
            {
                case "weapon": return "battle";
                case "armour": return "shield";
                case "gadget": return "craft";
                case "cyber": return "circuits";
                case "gear": return "aliens";
                case "net": return "aliens";
                case "repairkit": return "build";
                case "manual": return "codex";
                case "treat": return "gift";
                default: return GeneData.Catalyst(slotOrDef) != null ? "dna" : "gift";
            }
        }

        public static string SlotName(string slot)
        {
            switch (slot)
            {
                case "weapon": return "Weapon";
                case "armour": return "Armour";
                case "gadget": return "Gadget";
                case "cyber": return "Cybernetic";
                case "gear": return "Specimen gear";
                default: return "Item";
            }
        }

        /// <summary>Framed picture of an item / supply / catalyst definition. The frame carries the rarity colour;
        /// screens add a RarityTag wherever rarity matters, so colour is never the only signal.</summary>
        public static VNode ItemPic(string defId, int rarity, float size)
        {
            string id = defId ?? "";
            int r = Math.Max(0, Math.Min(4, rarity));
            Col rc = Theme.Rarity(r);
            bool real = ItemArtIsReal();
            string glyph = SlotIcon(id);
            float inner = size - 8;
            var art = V.Art((p, w, h, t) =>
            {
                if (real) { ItemArt.Draw(p, w, h, id, r); return; }
                p.Save();
                p.Translate(w * 0.17f, h * 0.17f);
                UiArt.Glyph(p, w * 0.66f, h * 0.66f, glyph, rc);
                p.Restore();
            }, "item:" + id + ":" + r + ":" + (real ? "a" : "g") + ":" + rc.Css(), inner, inner);
            return V.Box(null, art).St(S().Size(size, size).Center().Bg(Theme.Bg0).Radius(10).Border(2, rc.A(r == 0 ? 0.45f : 1f)).Clip());
        }

        /// <summary>A staff picture for somebody who is not on the payroll yet (applicants have no unit ref).</summary>
        public static VNode HumanPic(Human h, float w, float hgt, bool bust = true, string mood = "idle")
        {
            var look = h.look; string cls = h.cls; string m = mood ?? "idle";
            return V.Art((p, ww, hh, t) => UiArt.Human(p, ww, hh, look, cls, t, bust, m),
                "hp:" + h.id + ":" + cls + ":" + m + ":" + (bust ? "b" : "f") + ":" + look.skin + "." + look.hair + "." + look.hairCol + "." + look.face + "." + look.eyes + "." + look.mouth + "." + look.extra + "." + look.outfit + "." + look.body, w, hgt);
        }

        // ------------------------------------------------------------------ modifiers in plain English

        static readonly Dictionary<string, string> pctMods = new Dictionary<string, string>
        {
            { "atk", "attack" }, { "def", "defence" }, { "hp", "health" }, { "spd", "speed" }, { "crit", "critical chance" }, { "critdmg", "critical damage" },
            { "evade", "dodge" }, { "pen", "armour ignored" }, { "research", "research" }, { "work", "all work" }, { "xp", "experience" }, { "heal", "healing done" },
            { "healing", "recovery speed" }, { "loot", "loot" }, { "safety", "expedition safety" }, { "craft", "crafting speed" }, { "craftrare", "chance of a rarer craft" },
            { "repair", "repairs" }, { "handler", "specimen handling" }, { "trade", "trade terms" }, { "capture", "capture chance" }, { "radres", "radiation resistance" },
            { "toxres", "toxin resistance" }, { "darkres", "resistance to the dark" }, { "aires", "resistance to hostile AI" }, { "antirobot", "damage to machines" },
            { "thorns", "damage returned" }, { "incident", "incident risk" }, { "recruit", "recruitment" }, { "rel", "relationship speed" }, { "glitch", "glitch build-up" },
            { "eat", "food eaten" }, { "food", "food eaten" }, { "int", "wits" }, { "area", "area damage" }, { "backrow", "damage to the back row" }, { "bossdmg", "damage to bosses" },
            { "breakthrough", "breakthrough chance" }, { "stunres", "resistance to stuns" }, { "regen", "health regained each turn" }, { "alienbuff", "to specimens in the squad" },
            { "robotbuff", "to robots in the squad" }, { "markbonus", "damage to marked enemies" }, { "machineheal", "machine repairs" }, { "supplies", "supplies needed" },
            { "exp.speed", "expedition speed" }, { "exp.loot", "expedition loot" }, { "exp.safety", "expedition safety" }, { "exp.scout", "scouting" },
            { "repair.speed", "repair speed" }, { "build.speed", "construction speed" }, { "dig.speed", "excavation speed" }, { "heal.speed", "healing speed" },
            { "combat.atk", "squad damage" }, { "research.speed", "research speed" }, { "robot.speed", "robot assembly speed" }, { "robot.power", "robot strength" },
            { "robot.glitch", "robot glitches" }, { "xp.robot", "robot experience" }, { "xp.alien", "specimen experience" }, { "craft.cost", "crafting cost" },
            { "breed.speed", "breeding speed" }, { "breed.rare", "rare traits passed on" }, { "mutate.rare", "rare mutation chance" }, { "mutate.side", "mutation side effects" },
            { "contain.calm", "specimen calm" }, { "ai.sabotage", "AI sabotage" }, { "defence.struct", "defence structures" },
        };

        static readonly Dictionary<string, string> flatMods = new Dictionary<string, string>
        {
            { "detect", "detection" }, { "moraleSelf", "own morale" }, { "aura", "facility morale" }, { "morale", "facility morale" }, { "security", "containment security" },
            { "contain.security", "containment security" }, { "contain", "containment pressure" }, { "stealth", "stealth" }, { "power", "power" }, { "gather", "gathering" },
            { "moralefloor", "morale floor" },
        };

        static readonly Dictionary<string, string> flagMods = new Dictionary<string, string>
        {
            { "fearless", "Immune to fear" }, { "teapowered", "Runs on tea" }, { "laststand", "Survives one fatal blow per battle" }, { "reviveally", "Revives one ally per battle" },
            { "firststrike", "Acts first in round one" }, { "freeaction", "Sic 'Em costs no turn" }, { "hazardproof", "Ignores one hazard per expedition" },
            { "ismachine", "Is a machine" }, { "cute", "Adorable" }, { "turretdouble", "Turrets act twice a round" },
        };

        static string TagWord(string tag)
        {
            switch (tag)
            {
                case "lab": return "laboratory"; case "exphq": return "expedition"; case "ai": return "AI"; case "bio": return "biomass"; case "contain": return "containment";
                case "hydro": return "hydroponics"; case "cyber": return "cybernetics"; case "admin": return "admin"; default: return tag;
            }
        }

        /// <summary>One modifier as a phrase: ("atk", 0.12) → "+12% attack". Presentation only.</summary>
        public static string ModText(string key, float v)
        {
            string k = key ?? "";
            bool wide = k.StartsWith("g.");
            if (wide) k = k.Substring(2);
            string label;
            if (flagMods.TryGetValue(k, out label)) return label;
            string sign = v >= 0 ? "+" : "−";
            float a = Math.Abs(v);
            string tail = wide ? " (facility-wide)" : "";
            if (k.StartsWith("work.")) return sign + Fmt.Pct(a) + " work in " + TagWord(k.Substring(5)) + " rooms";
            if (flatMods.TryGetValue(k, out label)) return sign + Fmt.Num(a) + " " + label + tail;
            if (pctMods.TryGetValue(k, out label)) return sign + Fmt.Pct(a) + " " + label + tail;
            if (k.StartsWith("prod.")) return sign + Fmt.Pct(a) + " " + RoomData.ResName(k.Substring(5)) + tail;
            return sign + (a < 1.5f ? Fmt.Pct(a) : Fmt.Num(a)) + " " + k.Replace('.', ' ') + tail;
        }

        /// <summary>Whether more of this modifier is bad news for the player (so "+30% glitch build-up" is not painted green).</summary>
        static bool ModIsCost(string key)
        {
            string k = key != null && key.StartsWith("g.") ? key.Substring(2) : key;
            return k == "incident" || k == "glitch" || k == "eat" || k == "contain" || k == "supplies" || k == "craft.cost" || k == "mutate.side" || k == "ai.sabotage" || k == "robot.glitch";
        }

        /// <summary>All modifiers of a definition as phrases, best news first.</summary>
        public static List<string> ModLines(Dictionary<string, float> mods)
        {
            var good = new List<string>(); var bad = new List<string>();
            if (mods != null)
                foreach (var kv in mods)
                {
                    if (Math.Abs(kv.Value) < 0.0005f) continue;
                    bool isGood = (kv.Value > 0) != ModIsCost(kv.Key);
                    (isGood ? good : bad).Add(ModText(kv.Key, kv.Value));
                }
            good.AddRange(bad);
            return good;
        }

        /// <summary>Modifier lines as rows with an up/down mark (shape as well as colour).</summary>
        public static VNode ModList(Dictionary<string, float> mods, string emptyText = null, bool onPaper = false)
        {
            var box = V.Box(null);
            if (mods != null)
                foreach (var kv in mods)
                {
                    if (Math.Abs(kv.Value) < 0.0005f) continue;
                    bool isGood = (kv.Value > 0) != ModIsCost(kv.Key);
                    Col c = isGood ? (onPaper ? Theme.GoodDark : Theme.Good) : Theme.Bad;
                    box.Add(V.Row(null,
                        Icon(isGood ? "up" : "down", 16, c).St(S().Margin(0, 4, 8, 0)),
                        V.Text(ModText(kv.Key, kv.Value), (onPaper ? "t-type-sm c-ink" : "t-sm") + " t-wrap").St(S().Grow(1).Shrink(1).Basis(0))).Key("m." + kv.Key).St(S().Margin(0, 1)));
                }
            if (box.kids == null && emptyText != null) box.Add(V.Text(emptyText, (onPaper ? "t-type-sm c-inkdim" : "t-sm c-dim") + " t-wrap"));
            return box;
        }

        // ------------------------------------------------------------------ meters, tracks, small furniture

        /// <summary>Icon, label, bar and value on one line (morale, glitch, condition).</summary>
        public static VNode Meter(string icon, string label, float frac, Col colour, string valueText, float labelW = 110)
        {
            return V.Row("row",
                Icon(icon, 20, colour).St(S().Margin(0, 0, 8, 0)),
                V.Text(label, "t-sm c-dim t-cut").St(S().W(labelW).Shrink(0)),
                Bar(frac, colour, null, 14).St(S().Grow(1).Shrink(1).Basis(0)),
                V.Text(valueText ?? Fmt.Pct(frac), "t-bold t-right").St(S().W(72).Margin(8, 0, 0, 0))).St(S().Min(null, 30));
        }

        /// <summary>A stepped track for tiers and upgrade levels: filled blocks, then empty ones.</summary>
        public static VNode Steps(int on, int max, Col? colour = null, float w = 22, float h = 12)
        {
            Col c = colour ?? Theme.Hazard;
            var row = V.Row("row");
            for (int i = 0; i < max; i++)
                row.Add(V.Box(null).St(S().Size(w, h).Radius(3).Margin(0, 0, 4, 0).Bg(i < on ? c : Theme.Bg0).Border(2, i < on ? c : Theme.Line)));
            return row;
        }

        /// <summary>Experience towards the next level, or a full bar at the cap.</summary>
        public static VNode XpBar(Game g, int level, int xp, int maxLevel, float height = 20)
        {
            if (level >= maxLevel) return Bar(1, Theme.Cyan, "MAXIMUM LEVEL", height);
            int next = Math.Max(1, g.XpToNext(level));
            return Bar(xp / (float)next, Theme.Cyan, "XP " + Fmt.Num(xp) + " / " + Fmt.Num(next), height);
        }

        /// <summary>How a morale figure reads to a human being.</summary>
        public static string MoodWord(float morale, out string tone)
        {
            if (morale >= 85) { tone = "good"; return "Suspiciously cheerful"; }
            if (morale >= 65) { tone = "good"; return "Content"; }
            if (morale >= 45) { tone = "info"; return "Getting on with it"; }
            if (morale >= 30) { tone = "warn"; return "Fed up"; }
            tone = "bad"; return "Composing a letter";
        }

        public static Col MoraleColour(float morale) { return morale >= 65 ? Theme.Good : morale >= 30 ? Theme.Hazard : Theme.Bad; }

        /// <summary>A small labelled state marker with an icon: tone good | bad | warn | info | dave.</summary>
        public static VNode StateTag(string text, string tone)
        {
            return Tag(text, Theme.Tone(tone), Theme.ToneIcon(tone));
        }

        /// <summary>A typed fact on a paper page: label column, value wraps.</summary>
        public static VNode PaperFact(string label, string value)
        {
            return V.Row(null,
                V.Text(label.ToUpperInvariant(), "t-type-sm c-inkdim").St(S().W(96).Shrink(0).Font(FontId.Typewriter, Theme.Fs(14)).Margin(0, 3, 0, 0)),
                V.Text(value ?? "", "t-type-sm c-ink t-wrap").St(S().Grow(1).Shrink(1).Basis(0))).St(S().Margin(0, 2));
        }

        /// <summary>A headed block inside a scrolling page: caption, rule, content.</summary>
        public static VNode Block(string title, VNode right, params VNode[] kids)
        {
            var b = V.Box(null, Section(title, right));
            b.Add(kids);
            return b;
        }

        /// <summary>Number over caption, for stat strips ("27 / BATTLES").</summary>
        public static VNode Stat(string caption, string value, Col? colour = null)
        {
            return V.Box("panel-inset",
                V.Text(value, "t-h3 t-center").St(colour.HasValue ? S().Color(colour.Value) : S()),
                V.Text(caption.ToUpperInvariant(), "t-cap t-center t-cut").St(S().Font(FontId.Bold, Theme.Fs(13)))).St(S().Pad(6, 6).Grow(1).Shrink(1).Basis(0).Margin(0, 0, 6, 0).Min(64, null));
        }

        /// <summary>The standard two-pane split: the left pane takes what is left, the right pane has a fixed width.</summary>
        public static VNode Split(VNode left, VNode right, float rightW)
        {
            return V.Row(null,
                left.St(S().Grow(1).Shrink(1).Basis(0).Margin(0, 0, 16, 0)),
                right.St(S().W(rightW).Shrink(0))).St(S().Grow(1).Shrink(1).Basis(0));
        }

        /// <summary>A full-width action button for side panels.</summary>
        public static VNode WideBtn(string id, string label, Action onClick, string kind = "primary", string icon = null, string off = null)
        {
            return Btn(id, label, onClick, kind, icon, off).Cls("btn-wide");
        }

        /// <summary>Kit.Tabs with an optional badge per tab ("1", "!") for tabs that want the player's attention.</summary>
        public static VNode FlagTabs(string idPrefix, string[] values, string[] labels, string current, Action<string> onPick, string[] icons, string[] flags)
        {
            var strip = V.Box("tabs").St(S().Row());
            for (int i = 0; i < values.Length; i++)
            {
                string v = values[i];
                bool on = v == current;
                var t = V.Button("tab" + (on ? " tab-on" : ""), () => onPick(v)).Id(idPrefix + "." + v);
                if (icons != null && i < icons.Length && icons[i] != null) t.Add(Icon(icons[i], 24, on ? Theme.HazardInk : Theme.Dim).St(S().Margin(0, 0, 6, 0)));
                t.Add(V.Text(labels[i], "t-cut").St(S().Shrink(1)));
                if (flags != null && i < flags.Length && flags[i] != null) t.Add(Badge(flags[i], "bad").St(S().Margin(8, 0, 0, 0)));
                t.sfx = "ui_tab";
                strip.Add(t);
            }
            return strip;
        }
    }
}
