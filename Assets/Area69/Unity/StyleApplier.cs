using Area69.Art;
using Area69.UI;
using UnityEngine;
using UnityEngine.UIElements;
using Align = Area69.UI.Align;
using Justify = Area69.UI.Justify;
using UAlign = UnityEngine.UIElements.Align;
using UJustify = UnityEngine.UIElements.Justify;

namespace Area69.Unity
{
    /// <summary>
    /// Area69.UI.Style -> UI Toolkit inline styles, writing only what changed since the last apply.
    ///
    /// Every property is written explicitly on first apply, because the VNode contract's host
    /// defaults differ from UI Toolkit's own (flex-shrink 0 instead of 1, text that does not wrap,
    /// no theme margins/padding). The exceptions are the text properties, which UI Toolkit inherits
    /// natively (color, font, font size, -unity-text-align, white-space, letter-spacing): when a node
    /// does not set one, the inline value is cleared so the ancestor's value flows down, which is
    /// exactly the contract's "text style is inherited".
    ///
    /// Opacity, background colour and the transform are NOT written here: UiRenderer composes them
    /// with animation / press feedback and owns those four properties.
    ///
    /// The mapping deliberately mirrors the HTML preview host (dotnet/Area69.Preview/Html.cs), which is
    /// the implementation every screen was tuned against:
    ///   * a percentage size wins over a pixel size when both are set;
    ///   * left/top/right/bottom only apply to absolute nodes (a relative node ignores them);
    ///   * Style.clip is ignored on Scroll nodes (the scroll viewport does its own clipping);
    ///   * Text and Input nodes are leaves: the flex-container properties are not applied to them.
    /// </summary>
    internal static class StyleApplier
    {
        /// <param name="el">The node's element (box model, position, text properties).</param>
        /// <param name="box">The element whose children are the node's children (differs for Scroll): gets the
        /// flex-container properties and the padding.</param>
        /// <param name="s">New resolved style.</param>
        /// <param name="p">Previously applied style, or null to write everything.</param>
        /// <param name="defaultGrow">flex-grow used when the style sets none (1 for the root so it fills the canvas).</param>
        /// <param name="kind">The node kind: Input keeps the text field's own row layout, Scroll ignores clip.</param>
        public static void Apply(VisualElement el, VisualElement box, Style s, Style p, float defaultGrow, NodeKind kind = NodeKind.Box)
        {
            bool all = p == null;
            IStyle st = el.style, bx = box.style;

            // ---- container (a TextField lays out its own inner parts in a row: never restyle that)
            if (kind != NodeKind.Input)
            {
                if (all || s.dir != p.dir) bx.flexDirection = s.dir == Dir.Row ? FlexDirection.Row : FlexDirection.Column;
                if (all || s.wrapItems != p.wrapItems) bx.flexWrap = s.wrapItems == true ? UnityEngine.UIElements.Wrap.Wrap : UnityEngine.UIElements.Wrap.NoWrap;
                if (all || s.justify != p.justify) bx.justifyContent = MapJustify(s.justify);
                if (all || s.align != p.align) bx.alignItems = MapAlignItems(s.align);
            }
            if (all || s.pl != p.pl) bx.paddingLeft = s.pl ?? 0f;
            if (all || s.pt != p.pt) bx.paddingTop = s.pt ?? 0f;
            if (all || s.pr != p.pr) bx.paddingRight = s.pr ?? 0f;
            if (all || s.pb != p.pb) bx.paddingBottom = s.pb ?? 0f;

            // ---- item
            if (all || s.alignSelf != p.alignSelf) st.alignSelf = MapAlignSelf(s.alignSelf);
            if (all || s.grow != p.grow) st.flexGrow = s.grow ?? defaultGrow;
            if (all || s.shrink != p.shrink) st.flexShrink = s.shrink ?? 0f;
            if (all || s.basis != p.basis) st.flexBasis = s.basis.HasValue ? new StyleLength(s.basis.Value) : new StyleLength(StyleKeyword.Auto);
            if (all || s.w != p.w || s.wPct != p.wPct) st.width = Size(s.w, s.wPct);
            if (all || s.h != p.h || s.hPct != p.hPct) st.height = Size(s.h, s.hPct);
            if (all || s.minW != p.minW) st.minWidth = s.minW ?? 0f;
            if (all || s.minH != p.minH) st.minHeight = s.minH ?? 0f;
            if (all || s.maxW != p.maxW) st.maxWidth = s.maxW.HasValue ? new StyleLength(s.maxW.Value) : new StyleLength(StyleKeyword.None);
            if (all || s.maxH != p.maxH) st.maxHeight = s.maxH.HasValue ? new StyleLength(s.maxH.Value) : new StyleLength(StyleKeyword.None);
            if (all || s.ml != p.ml) st.marginLeft = s.ml ?? 0f;
            if (all || s.mt != p.mt) st.marginTop = s.mt ?? 0f;
            if (all || s.mr != p.mr) st.marginRight = s.mr ?? 0f;
            if (all || s.mb != p.mb) st.marginBottom = s.mb ?? 0f;

            // ---- position
            bool abs = s.absolute == true;
            bool absChanged = all || s.absolute != p.absolute;
            if (absChanged) st.position = abs ? Position.Absolute : Position.Relative;
            // insets position absolute nodes only; on a relative node they are ignored (they would otherwise nudge it)
            if (absChanged || s.left != p.left) st.left = Inset(abs ? s.left : null);
            if (absChanged || s.top != p.top) st.top = Inset(abs ? s.top : null);
            if (absChanged || s.right != p.right) st.right = Inset(abs ? s.right : null);
            if (absChanged || s.bottom != p.bottom) st.bottom = Inset(abs ? s.bottom : null);
            // an ellipsis needs overflow hidden + nowrap in UI Toolkit (as in CSS), so Style.ellipsis implies both
            bool ellipsis = s.ellipsis == true;
            bool clip = (s.clip == true && kind != NodeKind.Scroll) || ellipsis;
            if (all || s.clip != p.clip || s.ellipsis != p.ellipsis) st.overflow = clip ? Overflow.Hidden : Overflow.Visible;
            if (all || s.ellipsis != p.ellipsis) st.textOverflow = ellipsis ? TextOverflow.Ellipsis : TextOverflow.Clip;
            if (all || s.hidden != p.hidden) st.display = s.hidden == true ? DisplayStyle.None : DisplayStyle.Flex;

            // ---- box
            if (all || s.border != p.border || s.borderL != p.borderL || s.borderT != p.borderT || s.borderR != p.borderR || s.borderB != p.borderB)
            {
                float b = s.border ?? 0f;
                st.borderLeftWidth = s.borderL ?? b;
                st.borderTopWidth = s.borderT ?? b;
                st.borderRightWidth = s.borderR ?? b;
                st.borderBottomWidth = s.borderB ?? b;
            }
            if (all || !Same(s.borderCol, p.borderCol) || !Same(s.borderColT, p.borderColT) || !Same(s.borderColR, p.borderColR)
                || !Same(s.borderColB, p.borderColB) || !Same(s.borderColL, p.borderColL))
            {
                Color c = s.borderCol.HasValue ? UnityPainterBackend.ToColor(s.borderCol.Value) : Color.clear;
                // per-side colours (bevels, keycap skirts) override the uniform colour side by side, as in the HTML host
                st.borderLeftColor = s.borderColL.HasValue ? UnityPainterBackend.ToColor(s.borderColL.Value) : c;
                st.borderTopColor = s.borderColT.HasValue ? UnityPainterBackend.ToColor(s.borderColT.Value) : c;
                st.borderRightColor = s.borderColR.HasValue ? UnityPainterBackend.ToColor(s.borderColR.Value) : c;
                st.borderBottomColor = s.borderColB.HasValue ? UnityPainterBackend.ToColor(s.borderColB.Value) : c;
            }
            if (all || s.radius != p.radius)
            {
                float r = s.radius ?? 0f;
                st.borderTopLeftRadius = r; st.borderTopRightRadius = r; st.borderBottomLeftRadius = r; st.borderBottomRightRadius = r;
            }

            // ---- text (inherited: unset = clear the inline value)
            if (all || !Same(s.col, p.col)) st.color = s.col.HasValue ? new StyleColor(UnityPainterBackend.ToColor(s.col.Value)) : new StyleColor(StyleKeyword.Null);
            if (all || s.size != p.size) st.fontSize = s.size.HasValue ? new StyleLength(s.size.Value) : new StyleLength(StyleKeyword.Null);
            if (all || s.font != p.font) st.unityFontDefinition = s.font.HasValue ? HostFonts.Definition(s.font.Value) : new StyleFontDefinition(StyleKeyword.Null);
            if (all || s.textAlign != p.textAlign) st.unityTextAlign = s.textAlign.HasValue ? new StyleEnum<TextAnchor>(MapTextAlign(s.textAlign.Value)) : new StyleEnum<TextAnchor>(StyleKeyword.Null);
            if (all || s.wrap != p.wrap || s.ellipsis != p.ellipsis)
            {
                if (ellipsis) st.whiteSpace = WhiteSpace.NoWrap;
                else st.whiteSpace = s.wrap.HasValue ? new StyleEnum<WhiteSpace>(s.wrap.Value ? WhiteSpace.Normal : WhiteSpace.NoWrap) : new StyleEnum<WhiteSpace>(StyleKeyword.Null);
            }
            if (all || s.spacing != p.spacing) st.letterSpacing = s.spacing.HasValue ? new StyleLength(s.spacing.Value) : new StyleLength(StyleKeyword.Null);
        }

        /// <summary>The inherited text defaults every panel root needs so un-styled text matches the contract.</summary>
        public static void ApplyRootTextDefaults(VisualElement mount)
        {
            IStyle st = mount.style;
            st.flexDirection = FlexDirection.Column;
            st.alignItems = UAlign.Stretch;
            st.whiteSpace = WhiteSpace.NoWrap;
            st.color = Color.white;
            st.fontSize = 18f;
            st.letterSpacing = 0f;
            st.unityTextAlign = TextAnchor.UpperLeft;
            st.unityFontStyleAndWeight = FontStyle.Normal;
            st.unityFontDefinition = HostFonts.Definition(FontId.Body);
        }

        public static bool Same(Col? a, Col? b)
        {
            if (a.HasValue != b.HasValue) return false;
            if (!a.HasValue) return true;
            Col x = a.Value, y = b.Value;
            return x.r == y.r && x.g == y.g && x.b == y.b && x.a == y.a;
        }

        static StyleLength Size(float? px, float? pct)
        {
            // percentage first: the preview host emits "width: N%" whenever wPct is set, even next to a pixel width
            if (pct.HasValue) return new StyleLength(new Length(pct.Value, LengthUnit.Percent));
            if (px.HasValue) return new StyleLength(px.Value);
            return new StyleLength(StyleKeyword.Auto);
        }

        static StyleLength Inset(float? v) { return v.HasValue ? new StyleLength(v.Value) : new StyleLength(StyleKeyword.Auto); }

        static UJustify MapJustify(Justify? j)
        {
            switch (j ?? Justify.Start)
            {
                case Justify.Center: return UJustify.Center;
                case Justify.End: return UJustify.FlexEnd;
                case Justify.Between: return UJustify.SpaceBetween;
                case Justify.Around: return UJustify.SpaceAround;
                default: return UJustify.FlexStart;
            }
        }

        static UAlign MapAlignItems(Align? a)
        {
            switch (a ?? Align.Stretch)
            {
                case Align.Start: return UAlign.FlexStart;
                case Align.Center: return UAlign.Center;
                case Align.End: return UAlign.FlexEnd;
                default: return UAlign.Stretch;       // Auto on a container means the default: stretch
            }
        }

        static UAlign MapAlignSelf(Align? a)
        {
            switch (a ?? Align.Auto)
            {
                case Align.Start: return UAlign.FlexStart;
                case Align.Center: return UAlign.Center;
                case Align.End: return UAlign.FlexEnd;
                case Align.Stretch: return UAlign.Stretch;
                default: return UAlign.Auto;
            }
        }

        static TextAnchor MapTextAlign(Area69.UI.TextAlign a)
        {
            switch (a)
            {
                case Area69.UI.TextAlign.Center: return TextAnchor.UpperCenter;
                case Area69.UI.TextAlign.Right: return TextAnchor.UpperRight;
                default: return TextAnchor.UpperLeft;
            }
        }
    }
}
