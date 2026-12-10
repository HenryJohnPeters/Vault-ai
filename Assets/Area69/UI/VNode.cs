using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    // =====================================================================================
    //  The UI contract.
    //
    //  Screens are pure functions that build a tree of VNodes from the game state. A *host*
    //  turns that tree into something visible:
    //    * Area69.Unity  -> UI Toolkit VisualElements (keyed diff, inline styles, Painter2D art)
    //    * Area69.Preview (dotnet, headless) -> HTML/SVG, driven by Playwright for play-tests
    //  Because both hosts consume exactly the same tree and the same Style values, every
    //  screen can be exercised without the Unity Editor.
    //
    //  Layout model = the flexbox subset UI Toolkit (Yoga) implements. Host defaults for
    //  EVERY node (the HTML host must emulate these): display flex, flex-direction column,
    //  position relative, align-items stretch, flex-shrink 0, min-size 0, box-sizing
    //  border-box, overflow visible, text does not wrap unless Style.wrap is set.
    //  All lengths are logical pixels on a canvas that is always 720 units tall; the width
    //  follows the device aspect ratio (1280 at 16:9 up to about 1680 at 21:9).
    //  There is no "gap" property (UI Toolkit 2022.3 lacks it): use margins.
    // =====================================================================================

    public enum NodeKind
    {
        Box,        // container
        Text,       // label (node.text); supports <b>, <i>, <color=#rrggbb> rich text tags only
        Button,     // container that is pressable: host gives press feedback and plays the click sound
        Scroll,     // scrolling container (vertical unless style.dir == Row); remembers its offset by key
        Art,        // vector drawing: node.draw(painter, width, height, timeSeconds)
        Input       // single-line text field: node.text = current value, node.onChange(newValue)
    }

    public enum Dir { Column, Row }
    public enum Justify { Start, Center, End, Between, Around }
    public enum Align { Auto, Start, Center, End, Stretch }
    public enum TextAlign { Left, Center, Right }
    public enum FontId { Body, Bold, Display, Typewriter, Terminal }   // Chakra Petch, Chakra Petch Bold, Bangers, Special Elite, VT323

    /// <summary>
    /// Style values. null = not set (host default / inherited from an earlier class). Styles are
    /// merged left to right: theme classes in order, then the node's inline style.
    /// </summary>
    public sealed class Style
    {
        // layout
        public Dir? dir;
        public bool? wrapItems;
        public Justify? justify;
        public Align? align, alignSelf;
        public float? grow, shrink, basis;
        public float? w, h, minW, minH, maxW, maxH;
        public float? wPct, hPct;                 // percentages of the parent (0..100)
        public float? ml, mt, mr, mb, pl, pt, pr, pb;
        public bool? absolute;
        public float? left, top, right, bottom;
        public bool? clip;                        // overflow hidden
        public bool? hidden;                      // display none
        // box
        public Col? bg, borderCol;
        public Col? bg2;                          // with bg: a vertical gradient, bg at the top to bg2 at the bottom
        public float? border, radius;             // uniform border width / corner radius
        public float? borderB, borderT, borderL, borderR;  // per-side widths override 'border'
        public Col? borderColT, borderColB, borderColL, borderColR;   // per-side colours override 'borderCol' (bevels)
        public float? opacity;
        // text (inherited by descendants in both hosts)
        public Col? col;
        public float? size;
        public FontId? font;
        public TextAlign? textAlign;
        public bool? wrap;                        // allow text wrapping
        public bool? ellipsis;                    // single line, clipped with an ellipsis (needs a bounded width: grow/shrink or w/maxW)
        public float? spacing;                    // letter spacing
        // transform (about the centre)
        public float? rotate, scale, tx, ty;

        public Style Merge(Style o)
        {
            if (o == null) return this;
            dir = o.dir ?? dir; wrapItems = o.wrapItems ?? wrapItems; justify = o.justify ?? justify; align = o.align ?? align; alignSelf = o.alignSelf ?? alignSelf;
            grow = o.grow ?? grow; shrink = o.shrink ?? shrink; basis = o.basis ?? basis;
            w = o.w ?? w; h = o.h ?? h; minW = o.minW ?? minW; minH = o.minH ?? minH; maxW = o.maxW ?? maxW; maxH = o.maxH ?? maxH; wPct = o.wPct ?? wPct; hPct = o.hPct ?? hPct;
            ml = o.ml ?? ml; mt = o.mt ?? mt; mr = o.mr ?? mr; mb = o.mb ?? mb; pl = o.pl ?? pl; pt = o.pt ?? pt; pr = o.pr ?? pr; pb = o.pb ?? pb;
            absolute = o.absolute ?? absolute; left = o.left ?? left; top = o.top ?? top; right = o.right ?? right; bottom = o.bottom ?? bottom;
            clip = o.clip ?? clip; hidden = o.hidden ?? hidden;
            // a plain background set later wins over a gradient set earlier
            if (o.bg.HasValue && !o.bg2.HasValue) bg2 = null;
            bg = o.bg ?? bg; bg2 = o.bg2 ?? bg2; borderCol = o.borderCol ?? borderCol; border = o.border ?? border; radius = o.radius ?? radius;
            // likewise a uniform width set later (e.g. Border(0, ..) to remove a border) wins over per-side widths set earlier
            if (o.border.HasValue && !o.borderT.HasValue && !o.borderB.HasValue && !o.borderL.HasValue && !o.borderR.HasValue) { borderT = borderB = borderL = borderR = null; }
            borderB = o.borderB ?? borderB; borderT = o.borderT ?? borderT; borderL = o.borderL ?? borderL; borderR = o.borderR ?? borderR;
            // a plain border colour set later wins over bevel colours set earlier (a class or inline restyle of
            // "the border" must recolour every side); bevel colours set later win over everything
            if (o.borderCol.HasValue && !o.borderColT.HasValue && !o.borderColB.HasValue && !o.borderColL.HasValue && !o.borderColR.HasValue) { borderColT = borderColB = borderColL = borderColR = null; }
            borderColT = o.borderColT ?? borderColT; borderColB = o.borderColB ?? borderColB; borderColL = o.borderColL ?? borderColL; borderColR = o.borderColR ?? borderColR;
            opacity = o.opacity ?? opacity;
            col = o.col ?? col; size = o.size ?? size; font = o.font ?? font; textAlign = o.textAlign ?? textAlign; wrap = o.wrap ?? wrap; ellipsis = o.ellipsis ?? ellipsis; spacing = o.spacing ?? spacing;
            rotate = o.rotate ?? rotate; scale = o.scale ?? scale; tx = o.tx ?? tx; ty = o.ty ?? ty;
            return this;
        }
        public Style Clone() { return new Style().Merge(this); }

        // ---- fluent helpers (each returns this) ----
        public Style Row() { dir = Dir.Row; return this; }
        public Style Column() { dir = Dir.Column; return this; }
        public Style Wrap() { wrapItems = true; return this; }
        public Style Center() { justify = Justify.Center; align = Align.Center; return this; }
        public Style J(Justify j) { justify = j; return this; }
        public Style Al(Align a) { align = a; return this; }
        public Style Self(Align a) { alignSelf = a; return this; }
        public Style Grow(float g = 1) { grow = g; return this; }
        public Style Shrink(float s = 1) { shrink = s; return this; }
        public Style Basis(float b) { basis = b; return this; }
        public Style W(float v) { w = v; return this; }
        public Style H(float v) { h = v; return this; }
        public Style Size(float width, float height) { w = width; h = height; return this; }
        public Style WPct(float v) { wPct = v; return this; }
        public Style HPct(float v) { hPct = v; return this; }
        public Style Min(float? width, float? height) { minW = width ?? minW; minH = height ?? minH; return this; }
        public Style Max(float? width, float? height) { maxW = width ?? maxW; maxH = height ?? maxH; return this; }
        public Style Pad(float all) { pl = pt = pr = pb = all; return this; }
        public Style Pad(float x, float y) { pl = pr = x; pt = pb = y; return this; }
        public Style Pad(float l, float t, float r, float b) { pl = l; pt = t; pr = r; pb = b; return this; }
        public Style Margin(float all) { ml = mt = mr = mb = all; return this; }
        public Style Margin(float x, float y) { ml = mr = x; mt = mb = y; return this; }
        public Style Margin(float l, float t, float r, float b) { ml = l; mt = t; mr = r; mb = b; return this; }
        public Style Abs(float? l = null, float? t = null, float? r = null, float? b = null) { absolute = true; left = l; top = t; right = r; bottom = b; return this; }
        public Style Fill() { absolute = true; left = 0; top = 0; right = 0; bottom = 0; return this; }
        public Style Clip() { clip = true; return this; }
        public Style Hide(bool hide = true) { hidden = hide; return this; }
        public Style Bg(Col c) { bg = c; bg2 = null; return this; }
        /// <summary>A vertical gradient background: top at the top edge, bottom at the bottom edge (the panel / button material).</summary>
        public Style Grad(Col top, Col bottom) { bg = top; bg2 = bottom; return this; }
        public Style Border(float width, Col c) { border = width; borderCol = c; borderColT = borderColB = borderColL = borderColR = null; return this; }
        /// <summary>Bevel: a lit top edge, shaded bottom edge and side colour; bottom may be thicker (a pressable lip).</summary>
        public Style Bevel(Col top, Col sides, Col bottom, float width = 2, float bottomWidth = -1)
        {
            border = width; borderCol = sides; borderColT = top; borderColL = sides; borderColR = sides; borderColB = bottom;
            borderB = bottomWidth >= 0 ? bottomWidth : (float?)null;
            return this;
        }
        /// <summary>A single bottom rule (the other sides get no border).</summary>
        public Style BorderBottom(float width, Col c) { border = 0; borderB = width; borderCol = c; return this; }
        /// <summary>A single right-hand rule (the other sides get no border).</summary>
        public Style BorderRight(float width, Col c) { border = 0; borderR = width; borderCol = c; return this; }
        /// <summary>Every side's colour at once (t, r, b, l; null = the uniform border colour), e.g. a toast's tone edge.</summary>
        public Style EdgeCols(Col? t, Col? r, Col? b, Col? l) { borderColT = t; borderColR = r; borderColB = b; borderColL = l; return this; }
        /// <summary>The colour the host paints a side with.</summary>
        public Col SideCol(int side)
        {
            Col? c = side == 0 ? borderColT : side == 1 ? borderColR : side == 2 ? borderColB : borderColL;
            return c ?? borderCol ?? Col.Clear;
        }
        public Style Radius(float r) { radius = r; return this; }
        public Style Opacity(float o) { opacity = o; return this; }
        public Style Color(Col c) { col = c; return this; }
        public Style Font(FontId f, float? px = null) { font = f; size = px ?? size; return this; }
        public Style Px(float px) { size = px; return this; }
        public Style Text(TextAlign a) { textAlign = a; return this; }
        public Style WrapText() { wrap = true; return this; }
        /// <summary>One line, cut off with "…" when it does not fit. Makes the node shrinkable.</summary>
        public Style Ellipsis() { ellipsis = true; wrap = false; shrink = shrink ?? 1; return this; }
        public Style Spacing(float s) { spacing = s; return this; }
        public Style Rotate(float deg) { rotate = deg; return this; }
        public Style Scale(float s) { scale = s; return this; }
        public Style Move(float x, float y) { tx = x; ty = y; return this; }
    }

    public delegate void DrawFn(Painter p, float width, float height, float time);

    public sealed class VNode
    {
        public NodeKind kind;
        /// <summary>Stable identity among siblings (lists!). Also the scroll-position key for Scroll nodes.</summary>
        public string key;
        /// <summary>Stable test/tutorial id, unique on screen (e.g. "nav.lab", "room.12", "btn.build"). Hosts expose it
        /// (HTML: data-id) and the tutorial uses it to point at things.</summary>
        public string id;
        /// <summary>Space separated theme class names, resolved through <see cref="UiTheme"/>.</summary>
        public string cls;
        public Style style;
        public string text;
        public List<VNode> kids;

        /// <summary>Hosts deliver taps only to nodes that have an onClick (plus Scroll and Input): every other node is
        /// transparent to touch, so a tap on a plain panel reaches whatever is beneath it. Overlay bodies therefore
        /// carry a do-nothing handler (Kit.Swallow). Only NodeKind.Button gets press feedback and the default click sound.</summary>
        public Action onClick;
        /// <summary>When true the node is dimmed and does not play the click sound; onClick still fires so a
        /// screen can explain *why* something is unavailable.</summary>
        public bool disabled;
        public Action<string> onChange;           // Input
        public string placeholder;                // Input
        public int maxLength = 24;                // Input

        public DrawFn draw;                       // Art
        /// <summary>Art is repainted only when this string changes (or every frame when animated).</summary>
        public string drawKey;
        /// <summary>Repaint every frame with the running clock (use sparingly: one or two small elements).</summary>
        public bool animated;

        /// <summary>Host-driven looping animation, cheap (transform/opacity only): "" | "bob" | "pulse" | "spin" |
        /// "wobble" | "blink" | "shake" | "float". Ignored when reduced motion is on.</summary>
        public string anim;
        /// <summary>One-shot entrance animation when the node first appears: "" | "pop" | "fade" | "slideup" | "slidedown" | "slideleft" | "stamp".</summary>
        public string enter;
        /// <summary>Seconds to hold the entrance's start pose before it plays (cascades: reward chips, list rows). Clamped to 0..1.5.</summary>
        public float enterDelay;
        /// <summary>Click sound override ("" = silent, null = default ui_tap).</summary>
        public string sfx;

        public VNode Add(VNode child) { if (child != null) { if (kids == null) kids = new List<VNode>(); kids.Add(child); } return this; }
        public VNode Add(IEnumerable<VNode> children) { if (children != null) foreach (var c in children) Add(c); return this; }
        public VNode Key(string k) { key = k; return this; }
        public VNode Id(string i) { id = i; if (key == null) key = i; return this; }
        public VNode Cls(string c) { cls = string.IsNullOrEmpty(cls) ? c : cls + " " + c; return this; }
        public VNode St(Style s) { style = style == null ? s : style.Merge(s); return this; }
        public VNode On(Action click) { onClick = click; return this; }
        public VNode Off(bool isDisabled = true) { disabled = isDisabled; return this; }
        public VNode Anim(string a) { anim = a; return this; }
        public VNode Enter(string e, float delay = 0f) { enter = e; enterDelay = delay > 0f ? Math.Min(delay, 1.5f) : 0f; return this; }
        public VNode Sound(string s) { sfx = s; return this; }
    }

    /// <summary>Node factory. Screens write <c>V.Row("panel", child, child)</c>.</summary>
    public static class V
    {
        public static VNode Box(string cls = null, params VNode[] kids) { return new VNode { kind = NodeKind.Box, cls = cls }.Add(kids); }
        public static VNode Row(string cls = null, params VNode[] kids) { return new VNode { kind = NodeKind.Box, cls = cls, style = new Style().Row() }.Add(kids); }
        public static VNode Text(string text, string cls = null) { return new VNode { kind = NodeKind.Text, text = text ?? "", cls = cls }; }
        public static VNode Button(string cls, Action onClick, params VNode[] kids) { return new VNode { kind = NodeKind.Button, cls = cls, onClick = onClick }.Add(kids); }
        public static VNode Scroll(string cls = null, params VNode[] kids) { return new VNode { kind = NodeKind.Scroll, cls = cls }.Add(kids); }
        public static VNode Art(DrawFn draw, string drawKey, float w, float h) { return new VNode { kind = NodeKind.Art, draw = draw, drawKey = drawKey, style = new Style().Size(w, h) }; }
        public static VNode Input(string value, Action<string> onChange, string cls = null) { return new VNode { kind = NodeKind.Input, text = value ?? "", onChange = onChange, cls = cls }; }
        public static VNode Spacer(float grow = 1) { return new VNode { kind = NodeKind.Box, style = new Style().Grow(grow) }; }
        public static VNode Gap(float w, float h) { return new VNode { kind = NodeKind.Box, style = new Style().Size(w, h) }; }
    }

    /// <summary>The style sheet: class name -> Style. Filled by the UI layer (Theme.cs); read by hosts.</summary>
    public static class UiTheme
    {
        public static readonly Dictionary<string, Style> Classes = new Dictionary<string, Style>();
        /// <summary>Bumped whenever Classes changes (theme switch, large-text toggle) so hosts restyle everything.</summary>
        public static int Version;

        static readonly char[] space = { ' ' };

        /// <summary>The final style of a node: its classes in order, then its inline style. Never returns null.</summary>
        public static Style Resolve(VNode n)
        {
            var s = new Style();
            if (!string.IsNullOrEmpty(n.cls))
            {
                foreach (var c in n.cls.Split(space, StringSplitOptions.RemoveEmptyEntries))
                {
                    Style cs;
                    if (Classes.TryGetValue(c, out cs)) s.Merge(cs);
                }
            }
            if (n.style != null) s.Merge(n.style);
            return s;
        }
    }
}
