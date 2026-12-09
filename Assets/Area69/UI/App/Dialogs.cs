using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>One entry of <see cref="UiApp.PickOption"/>.</summary>
    public sealed class PickItem
    {
        public string id, title, subtitle, icon;
        public VNode leading;       // overrides icon
        public VNode trailing;
        public string off;          // reason it cannot be chosen (still listed, dimmed)
        public bool selected;
    }

    /// <summary>Stock dialogs every screen can use: confirm, info, unit picker, option picker, rewarded advert.</summary>
    public sealed partial class UiApp
    {
        /// <summary>Yes/no question. danger = the confirm button is red (demolish, delete, abandon).</summary>
        public void Confirm(string title, string body, string yesLabel, Action onYes, bool danger = false, string noLabel = "Cancel", VNode extra = null)
        {
            OpenDialog("confirm", () => Kit.Dialog(title,
                V.Box(null, Kit.Para(body, "t-body c-dim"), extra),
                Kit.Ghost("btn.confirm.no", noLabel, () => CloseModal("confirm")),
                Kit.Btn("btn.confirm.yes", yesLabel, () => { CloseModal("confirm"); if (onYes != null) onYes(); }, danger ? "danger" : "primary")));
        }

        /// <summary>A small explanation with one OK button.</summary>
        public void Info(string title, string body, VNode extra = null)
        {
            OpenDialog("info", () => Kit.Dialog(title,
                V.Box(null, Kit.Para(body, "t-body c-dim"), extra),
                Kit.Primary("btn.info.ok", "Understood", () => CloseModal("info"))));
        }

        /// <summary>
        /// Choose a unit from a list. footer(ref) = the line under each portrait (e.g. "INT 7 · Hydroponics");
        /// blocker(ref) = why that unit cannot be picked (it stays visible, dimmed, and explains itself).
        /// </summary>
        public void PickUnit(string title, string hint, List<string> refs, Func<string, string> footer, Func<string, string> blocker, Action<string> onPick, string emptyJoke = null)
        {
            var list = new List<string>(refs ?? new List<string>());
            OpenDialog("pick", () =>
            {
                if (G == null) return null;
                var grid = V.Row(null).St(new Style().Wrap());
                for (int i = 0; i < list.Count; i++)
                {
                    string r = list[i];
                    if (!G.UnitExists(r)) continue;
                    string why = blocker != null ? blocker(r) : null;
                    grid.Add(Kit.UnitTile(G, r, "pick." + r, () => { CloseModal("pick"); onPick(r); }, false, footer != null ? footer(r) : null, why));
                }
                VNode body = grid.kids == null || grid.kids.Count == 0
                    ? Kit.Empty("people", "Nobody Available", emptyJoke ?? "Everyone is either busy, injured or hiding. Possibly all three.")
                    : V.Scroll(null, grid).Key("pick.scroll").St(new Style().Max(null, 430));
                var d = Kit.Dialog(title, V.Box(null, string.IsNullOrEmpty(hint) ? null : Kit.Para(hint, "t-sm c-dim").St(new Style().Margin(0, 0, 0, 10)), body),
                    Kit.Ghost("btn.pick.cancel", "Cancel", () => CloseModal("pick")));
                d.St(new Style().W(Math.Min(860, CanvasWidth - 80)).Max(860, 660));
                return d;
            });
        }

        /// <summary>Choose one of a list of options (rooms, items, catalysts…).</summary>
        public void PickOption(string title, string hint, List<PickItem> items, Action<string> onPick, string emptyTitle = "Nothing Here", string emptyJoke = "The cupboard is bare. The cupboard has always been bare.")
        {
            var list = new List<PickItem>(items ?? new List<PickItem>());
            OpenDialog("pick", () =>
            {
                var col = V.Box(null);
                for (int i = 0; i < list.Count; i++)
                {
                    var it = list[i];
                    VNode lead = it.leading ?? (it.icon != null ? Kit.Icon(it.icon, 40, Theme.Text) : null);
                    col.Add(Kit.ListRow("pick." + it.id, lead, it.title, it.subtitle, it.trailing, () => { CloseModal("pick"); onPick(it.id); }, it.selected, it.off));
                }
                VNode body = list.Count == 0 ? Kit.Empty("info", emptyTitle, emptyJoke) : V.Scroll(null, col).Key("pick.scroll").St(new Style().Max(null, 430));
                var d = Kit.Dialog(title, V.Box(null, string.IsNullOrEmpty(hint) ? null : Kit.Para(hint, "t-sm c-dim").St(new Style().Margin(0, 0, 0, 10)), body),
                    Kit.Ghost("btn.pick.cancel", "Cancel", () => CloseModal("pick")));
                d.St(new Style().W(Math.Min(640, CanvasWidth - 80)));
                return d;
            });
        }

        // ------------------------------------------------------------------ rewarded adverts

        int adSerial;

        /// <summary>Why a rewarded offer cannot be shown right now (Game rules + whether the device has an advert), or null.</summary>
        public string RewardedOff(string kind, string arg)
        {
            if (G == null) return "No game running.";
            string why = G.RewardedBlocker(kind, arg);
            if (why != null) return why;
            if (!P.RewardedReady) return "No advert is available just now. Try again shortly.";
            return null;
        }

        /// <summary>
        /// Offers a rewarded advert: explains exactly what it gives, shows it only after a deliberate tap, and grants
        /// through the Game (idempotent token) only when the advert genuinely completed.
        /// </summary>
        public void OfferRewarded(string kind, string arg)
        {
            if (G == null) return;
            string why = RewardedOff(kind, arg);
            if (why != null) { Toast(why, "bad"); return; }
            string what = G.RewardedDescription(kind, arg);
            OpenDialog("rewarded", () => Kit.Dialog("Optional Advert",
                V.Box(null,
                    Kit.Para(what, "t-body"),
                    Kit.Para("Entirely optional. " + G.RewardedLeftToday() + " left today. DAVE receives no commission and is bitter about it.", "t-sm c-dim").St(new Style().Margin(0, 8, 0, 0))),
                Kit.Ghost("btn.ad.no", "No Thanks", () => CloseModal("rewarded")),
                Kit.Primary("btn.ad.yes", "Watch Advert", () =>
                {
                    CloseModal("rewarded");
                    string token = "ad-" + Wall() + "-" + (adSerial++);
                    var game = G;
                    P.ShowRewarded(ok =>
                    {
                        if (G != game || G == null) return;
                        if (ok) { G.GrantRewarded(token, kind, arg); Track("rewarded", "kind", kind); }
                        else Toast("The advert did not finish, so no reward. Rules are rules.", "warn");
                        DrainSignals();
                        Version++;
                    });
                }, "ad")));
        }
    }
}
