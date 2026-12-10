using System;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// Chrome primitives shared by every screen, beside the painted chrome in Kit.cs (hazard edge, wall backdrop,
    /// console strip, rail panel): rivets for plates that are bolted on (dialogs, consoles) and the house panel heading.
    /// </summary>
    public static partial class Kit
    {
        /// <summary>One rivet: a domed bolt head with a lit top-left. Pure boxes (no art) so it is free to draw.</summary>
        public static VNode Rivet(float size = 9f)
        {
            return V.Box(null).St(S().Size(size, size).Radius(size / 2f).Bg(Theme.LineSoft).Bevel(Theme.Hi, Theme.Lo, Theme.Lo, 1, 2));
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
