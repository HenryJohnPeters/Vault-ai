using System;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// Chrome primitives shared by every screen: the hazard-striped edge under headers, rivets for plates that are
    /// bolted on (dialogs, consoles), and the painted bunker wall behind screen bodies. All art here has a static
    /// draw key per size, so hosts paint it once and reuse it.
    /// </summary>
    public static partial class Kit
    {
        /// <summary>Height of the hazard band under the HUD and every screen header.</summary>
        public const float EdgeH = 6f;

        /// <summary>The hazard-striped band that closes off the HUD and every screen header.</summary>
        public static VNode HazardEdge(float width, float height = EdgeH)
        {
            Col a = Theme.Hazard, b = Theme.HazardInk;
            var n = V.Art((p, w, h, t) => UiDraw.HazardBand(p, w, h, a, b, 22f), "hzedge:" + a.Css() + ":" + Math.Round(width), width, height);
            return n.Key("hazard-edge");
        }

        /// <summary>Hazard plate of any size (logo plates, warning panels): stripes of the same pitch as the edge.</summary>
        public static VNode HazardPlate(float width, float height, float pitch = 22f)
        {
            Col a = Theme.Hazard, b = Theme.HazardInk;
            return V.Art((p, w, h, t) => UiDraw.HazardBand(p, w, h, a, b, pitch, false), "hzplate:" + a.Css() + ":" + Math.Round(width) + "x" + Math.Round(height) + ":" + pitch, width, height);
        }

        /// <summary>One rivet: a domed bolt head with a lit top-left. Pure boxes (no art) so it is free to draw.</summary>
        public static VNode Rivet(float size = 9f)
        {
            return V.Box(null).St(S().Size(size, size).Radius(size / 2f).Bg(Theme.LineSoft).Border(1, Theme.Shade).Bevel(Theme.Lit, Theme.Shade, 1, 2));
        }

        /// <summary>Four rivets in the corners of a plate (add as the plate's last children; they ignore layout).</summary>
        public static VNode[] Rivets(float inset = 8f, float size = 9f)
        {
            return new[]
            {
                Rivet(size).Key("rv.tl").St(S().Abs(inset, inset, null, null)),
                Rivet(size).Key("rv.tr").St(S().Abs(null, inset, inset, null)),
                Rivet(size).Key("rv.bl").St(S().Abs(inset, null, null, inset)),
                Rivet(size).Key("rv.br").St(S().Abs(null, null, inset, inset)),
            };
        }

        /// <summary>The painted bunker wall that sits behind a screen's panels (static, one per size).</summary>
        public static VNode Backdrop(float width, float height)
        {
            Col b = Theme.Bg1, s = Theme.Shade, l = Theme.Lit;
            return V.Art((p, w, h, t) => UiDraw.BunkerWall(p, w, h, b, s, l), "wall:" + b.Css() + ":" + Math.Round(width) + "x" + Math.Round(height), width, height)
                .Key("backdrop").St(S().Abs(0, 0, null, null));
        }

        /// <summary>
        /// The house panel heading: a hazard tick and stencilled capitals. Every panel, sheet and console section
        /// opens with one, so the eye always knows where a block starts. cut = take the remaining width of a row and
        /// end in an ellipsis (for headings with a counter on the right).
        /// </summary>
        public static VNode Label(string text, bool cut = false, Col? colour = null)
        {
            Col c = colour ?? Theme.Hazard;
            string t = (text ?? "").ToUpperInvariant();
            var row = V.Row("row",
                V.Box(null).St(S().Size(4, 14).Radius(1).Bg(c).Margin(0, 0, 8, 0)),
                cut ? Cut(t, "t-cap").St(S().Color(c)) : V.Text(t, "t-cap").St(S().Color(c)));
            if (cut) row.St(S().Grow(1).Shrink(1).Basis(0));
            return row;
        }
    }
}
