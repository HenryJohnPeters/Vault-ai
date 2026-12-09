using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// The Supporter Shop. It sells exactly two kinds of thing: the removal of interstitial adverts and cosmetics.
    /// What a product grants comes from ProductDef.grants, ownership from Game.Monet, prices from the store (or the
    /// hint, labelled "about"). Nothing is granted until the platform confirms the purchase; with no store there are
    /// no buy buttons at all. Optional rewarded adverts are listed with their Game-side limits, and the single
    /// doorway for interstitials (<see cref="MaybeInterstitial"/>) lives here too.
    /// </summary>
    public sealed partial class UiApp
    {
        string shopTab = "supporter";       // supporter | themes | adverts | promise
        bool buying;
        double buyingSince;

        // ------------------------------------------------------------------ interstitial pacing (the only caller of ShowInterstitial)

        /// <summary>
        /// Shows an interstitial advert if, and only if, the Game's pacing rules allow one right now and the device
        /// has one ready. Call it at natural pauses only (a report dismissed, a summary closed). Never fires during
        /// orientation, in or around a battle, or while any dialog or sheet is open. Returns true when one was shown.
        /// </summary>
        public bool MaybeInterstitial(string place)
        {
            if (G == null || ModalCount > 0) return false;
            if (!G.TutorialDone || G.S.battle != null || CurrentScreen == "battle" || CurrentScreen == "runover") return false;
            if (!G.CanShowInterstitial() || !P.InterstitialReady) return false;
            G.NoteInterstitialShown();
            dirty = true;
            Track("interstitial", "place", place ?? "");
            P.ShowInterstitial(() => { Version++; });
            return true;
        }

        // ------------------------------------------------------------------ products

        string PriceText(ProductDef p)
        {
            string live = P.StoreAvailable ? P.PriceOf(p.id) : null;
            return !string.IsNullOrEmpty(live) ? live : "about " + p.priceHint;
        }

        /// <summary>True when this build actually does something with the entitlement.</summary>
        static bool GrantHonoured(string grant)
        {
            return grant == "noads" || grant.StartsWith("theme:") || grant == "card:gold";
        }

        static bool ProductSellable(ProductDef p)
        {
            for (int i = 0; i < p.grants.Length; i++) if (GrantHonoured(p.grants[i])) return true;
            return false;
        }

        static void GrantLook(string grant, out string icon, out string text)
        {
            if (grant == "noads") { icon = "ad"; text = "No interstitial adverts, ever. (Rewarded adverts stay what they were: optional.)"; }
            else if (grant.StartsWith("theme:")) { icon = "home"; text = "Facility theme: " + MetaData.Theme(grant.Substring(6)).name + "."; }
            else if (grant == "card:gold") { icon = "share"; text = "Gold-foil frame for share cards."; }
            else if (grant == "slots:2") { icon = "save"; text = "Two extra facility save files."; }
            else if (grant == "badge:supporter") { icon = "star"; text = "The Supporter lanyard."; }
            else if (grant == "outfits:labcoats") { icon = "people"; text = "Six extra staff outfits."; }
            else if (grant == "accessories:specimen") { icon = "aliens"; text = "Hats, monocles and scarves for specimens."; }
            else { icon = "gift"; text = grant; }
        }

        /// <summary>Starts a purchase. The Game is told only after the platform reports success.</summary>
        void BuyProduct(string productId)
        {
            var p = MetaData.Product(productId);
            if (G == null || p == null) return;
            if (!P.StoreAvailable) { Toast("The store is not available on this device right now. Nothing can be bought, and nothing was charged.", "bad"); return; }
            if (!ProductSellable(p)) { Toast("That is not on sale in this build.", "info"); return; }
            if (G.ProductOwned(p.id)) { Toast("You already own that. DAVE admires the enthusiasm.", "info"); return; }
            if (buying && Time - buyingSince < 90) { Toast("One purchase at a time. The till is still thinking.", "info"); return; }
            buying = true; buyingSince = Time;
            var game = G;
            Track("purchase_start", "product", p.id);
            P.Purchase(p.id, (ok, error) =>
            {
                buying = false;
                Version++;
                if (!ok)
                {
                    bool cancelled = string.IsNullOrEmpty(error) || error.ToLowerInvariant().Contains("cancel");
                    Toast(cancelled ? "Purchase cancelled. Nothing was charged and nothing changed." : "The purchase did not go through (" + error + "). Nothing was charged by us and nothing was granted.", cancelled ? "info" : "bad");
                    return;
                }
                if (G == null || G != game)
                {
                    // the facility was closed while the store was busy: the purchase is the account's, so Restore picks it up
                    Toast("Purchase confirmed. Open a facility and use Restore Purchases to switch it on.", "good");
                    return;
                }
                bool added = G.GrantProduct(p.id);
                string thanks = TakeDaveSignal("shop_thanks");
                DrainSignals();
                SaveNow();
                Track("purchase_done", "product", p.id);
                if (added) ShowThanks(p, thanks);
                else Toast("The store confirms you own this. Nothing new to add.", "info");
            });
        }

        /// <summary>Removes DAVE's pending remark for a context from the signal queue and returns it (null if he was quiet).</summary>
        string TakeDaveSignal(string context)
        {
            if (G == null) return null;
            string line = null;
            for (int i = G.Signals.Count - 1; i >= 0; i--)
                if (G.Signals[i].kind == "dave" && (context == null || G.Signals[i].arg == context)) { line = G.Signals[i].text; G.Signals.RemoveAt(i); }
            return line;
        }

        void ShowThanks(ProductDef p, string daveLine)
        {
            string line = !string.IsNullOrEmpty(daveLine) ? daveLine : G.DaveLinePeek("shop_thanks", null, Rng.Hash(p.id));
            string themeId = null;
            for (int i = 0; i < p.grants.Length; i++) if (p.grants[i].StartsWith("theme:")) themeId = p.grants[i].Substring(6);
            P.Sfx("achievement");
            P.Voice("dave", line, Rng.Hash(line));
            OpenDialog("thanks", () =>
            {
                if (G == null) return null;
                var got = V.Box(null);
                for (int i = 0; i < p.grants.Length; i++)
                {
                    if (!GrantHonoured(p.grants[i])) continue;
                    string icon, text;
                    GrantLook(p.grants[i], out icon, out text);
                    got.Add(Kit.IconLine("check", text, Theme.Good, "t-body").Key("g" + i));
                }
                bool canEquip = themeId != null && G.S.monet.equippedTheme != themeId && G.ThemeOwned(themeId);
                var d = Kit.Dialog("Thank You",
                    V.Box(null,
                        Kit.DaveQuip(line, "proud"),
                        Kit.Gap(12),
                        V.Text(p.name.ToUpperInvariant() + "  ·  NOW YOURS", "t-cap c-hazard"),
                        got,
                        Kit.Para("It is tied to your store account, not to this save. Restore Purchases brings it back on any device.", "t-sm c-dim").St(new Style().Margin(0, 8, 0, 0))),
                    canEquip ? Kit.Secondary("btn.thanks.equip", "Redecorate Now", () => { G.EquipTheme(themeId); CloseModal("thanks"); }, "home") : null,
                    Kit.Primary("btn.thanks.ok", "You're Welcome", () => CloseModal("thanks"), "check"));
                d.St(new Style().W(Math.Min(620, CanvasWidth - 80)));
                return d;
            });
        }

        // ------------------------------------------------------------------ the screen

        VNode ShopScreen()
        {
            if (Arg != "")
            {
                if (Arg == "supporter" || Arg == "themes" || Arg == "adverts" || Arg == "promise") shopTab = Arg;
                stack[stack.Count - 1].arg = null;
            }
            var side = Kit.SideTabs("tab.shop", new[] { "supporter", "themes", "adverts", "promise" },
                new[] { "Supporter Edition", "Themes & Frames", "Optional Adverts", "The Small Print" },
                new[] { "star", "home", "ad", "shield" }, shopTab, v => { shopTab = v; }, null, 252);
            side.Add(V.Spacer());
            side.Add(Kit.Dim("Nothing in this shop makes the facility stronger. It only makes it prettier, or quieter."));
            VNode page;
            switch (shopTab)
            {
                case "themes": page = ShopThemes(); break;
                case "adverts": page = ShopAdverts(); break;
                case "promise": page = ShopPromise(); break;
                default: page = ShopSupporter(); break;
            }
            VNode closed = P.StoreAvailable ? null
                : Kit.Note("The store is not available on this device right now, so nothing can be bought. Everything you already own still works, and free themes can still be fitted.", "warn").St(new Style().Margin(0, 0, 0, 10));
            var right = V.Box(null, closed, page).St(new Style().Grow(1).Shrink(1).Basis(0));
            return Kit.Screen("Supporter Shop", "Cosmetics and a quieter bunker. No power for sale.", V.Row(null, side, right).St(new Style().Grow(1).Shrink(1).Basis(0)));
        }

        /// <summary>The buy button for a product, or the plain statement that replaces it.</summary>
        VNode BuyControl(ProductDef p, string id)
        {
            if (G.ProductOwned(p.id))
                return V.Row("row", Kit.Icon("check", 24, Theme.Good).St(new Style().Margin(0, 0, 8, 0)), V.Text("Owned. Thank you.", "t-bold c-good")).St(new Style().Min(null, Theme.Touch));
            if (!ProductSellable(p))
                return V.Row("row", Kit.Icon("clock", 22, Theme.Dim).St(new Style().Margin(0, 0, 8, 0)), V.Text("Not on sale in this build.", "t-sm c-dim t-wrap").St(new Style().Grow(1).Shrink(1).Basis(0))).St(new Style().Min(null, Theme.Touch));
            if (!P.StoreAvailable)
                return V.Row("row", Kit.Icon("lock", 22, Theme.Dim).St(new Style().Margin(0, 0, 8, 0)), V.Text("Store unavailable  ·  " + PriceText(p), "t-sm c-dim t-wrap").St(new Style().Grow(1).Shrink(1).Basis(0))).St(new Style().Min(null, Theme.Touch));
            return Kit.Btn(id, "Buy  ·  " + PriceText(p), () => BuyProduct(p.id), "primary", "shop",
                buying && Time - buyingSince < 90 ? "One purchase at a time. The till is still thinking." : null);
        }

        // ------------------------------------------------------------------ supporter edition

        VNode ShopSupporter()
        {
            var p = MetaData.Product("supporter");
            bool owned = G.ProductOwned(p.id);
            var now = V.Box(null);
            var later = V.Box(null);
            for (int i = 0; i < p.grants.Length; i++)
            {
                string icon, text;
                GrantLook(p.grants[i], out icon, out text);
                if (GrantHonoured(p.grants[i])) now.Add(Kit.IconLine(owned ? "check" : icon, text, owned ? Theme.Good : Theme.Text, "t-body", 24).Key("g" + i));
                else later.Add(Kit.IconLine(icon, text, Theme.Dim, "t-sm", 20).Key("g" + i));
            }
            var exec = MetaData.Theme("executive");

            var left = V.Box("panel",
                V.Row(null,
                    V.Box(null,
                        V.Text("ONE-OFF PURCHASE  ·  NOT A SUBSCRIPTION", "t-cap c-hazard"),
                        V.Text(p.name, "t-h2 t-wrap"),
                        V.Text("Funds more irresponsible science. Changes nothing about how strong the facility is.", "t-sm c-dim t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0).Margin(0, 0, 12, 0)),
                    owned ? Kit.Tag("Owned", Theme.Good, "check").St(new Style().Self(Align.Start)) : null).St(new Style().Al(Align.Start)),
                V.Box(null).St(new Style().H(2).Bg(Theme.LineSoft).Margin(0, 8, 0, 8)),
                Kit.ScrollY("shop.supporter",
                    V.Text("WHAT YOU GET TODAY", "t-cap"),
                    now,
                    later.kids == null ? null : V.Box(null,
                        V.Text("LISTED, BUT NOT SWITCHED ON IN THIS BUILD", "t-cap").St(new Style().Margin(0, 10, 0, 0)),
                        later,
                        Kit.Dim("We would rather say so than let you find out. The entitlement is recorded with the purchase.")),
                    Kit.Gap(8)),
                V.Row("row",
                    V.Box(null,
                        V.Text(PriceText(p), "t-h3"),
                        V.Text(P.StoreAvailable && !string.IsNullOrEmpty(P.PriceOf(p.id)) ? "Price from the store, taxes included where they apply." : "Estimate. The store shows the exact price before you confirm.", "t-sm c-dim t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0).Margin(0, 0, 12, 0)),
                    BuyControl(p, "btn.shop.buy.supporter")).St(new Style().Margin(0, 8, 0, 0))).St(new Style().Grow(1.3f).Shrink(1).Basis(0).Margin(0, 0, 16, 0));

            var right = V.Box("panel",
                Kit.ThemePreview(exec, 300, 150).St(new Style().Self(Align.Center)),
                V.Text(exec.name, "t-bold t-center t-wrap").St(new Style().Margin(0, 6, 0, 0)),
                V.Text("Included. Mahogany, brass and a decanter nobody is allowed to touch.", "t-sm c-dim t-center t-wrap"),
                Kit.Gap(10),
                Kit.ScrollY("shop.supporter.side",
                    Kit.DaveQuip(owned ? "A Supporter. I have upgraded you from 'occupant' to 'patron'. The duties are identical." : "I am required to say this is entirely optional. I am not required to say I would like a second biscuit for the developers. And yet.", owned ? "proud" : "smug", 48),
                    Kit.Gap(10),
                    Kit.IconLine("cross", "Does not add resources, staff, specimens or time.", Theme.Dim, "t-sm", 20),
                    Kit.IconLine("cross", "Does not touch mutation, breeding or capture odds.", Theme.Dim, "t-sm", 20),
                    Kit.IconLine("cross", "Does not change Hardcore, scores or records.", Theme.Dim, "t-sm", 20))).St(new Style().Grow(1).Shrink(1).Basis(0));
            return V.Row(null, left, right).St(new Style().Grow(1).Shrink(1).Basis(0));
        }

        // ------------------------------------------------------------------ themes and card frames

        VNode ShopThemes()
        {
            var grid = V.Row(null).St(new Style().Wrap());
            for (int i = 0; i < MetaData.Themes.Count; i++) grid.Add(ThemeCard(MetaData.Themes[i]));

            // share-card frames
            var frames = V.Row(null).St(new Style().Wrap());
            string[] cards = { "default", "gold" };
            string[] names = { "Standard frame", "Gold-foil frame" };
            for (int i = 0; i < cards.Length; i++)
            {
                string cid = cards[i];
                bool on = G.S.monet.equippedCard == cid;
                string why = G.CardBlocker(cid);
                var b = V.Button("btn-row" + (on ? " btn-row-on" : ""), null,
                    V.Art((pp, w, h, t) => BrandArt.DrawCardFrame(pp, w, h, cid), "cardframe:" + cid, 72, 48).St(new Style().Margin(0, 0, 12, 0)),
                    V.Box(null,
                        V.Text(names[i], "t-bold t-cut"),
                        V.Text(on ? "In use on share cards." : why ?? "Owned. Tap to use.", "t-sm c-dim t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0)),
                    on ? Kit.Icon("check", 24, Theme.Good) : why != null ? Kit.Icon("lock", 22, Theme.Hazard) : null).Id("btn.shop.card." + cid);
                b.St(new Style().Grow(1).Shrink(1).Basis(300).Margin(0, 0, 10, 8));
                Kit.Wire(b, () => { if (G.EquipCard(cid)) Toast(names[cid == "gold" ? 1 : 0] + " fitted.", "good"); }, on ? null : why);
                frames.Add(b);
            }

            // cosmetics that exist as products but do nothing yet: listed, never sold
            var extras = V.Box(null);
            for (int i = 0; i < MetaData.Products.Count; i++)
            {
                var p = MetaData.Products[i];
                if (p.kind != "cosmetic" || ProductSellable(p)) continue;
                extras.Add(V.Row("panel-inset",
                    Kit.Icon("clock", 26, Theme.Dim).St(new Style().Margin(0, 0, 12, 0)),
                    V.Box(null,
                        V.Text(p.name, "t-bold t-wrap"),
                        V.Text(p.desc, "t-sm c-dim t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0)),
                    Kit.Tag("Not on sale yet", Theme.Dim).St(new Style().Self(Align.Center).Margin(10, 0, 0, 0))).Key("extra." + p.id).St(new Style().Margin(0, 0, 10, 8).Al(Align.Center)));
            }

            return V.Box("panel",
                Kit.ScrollY("shop.themes",
                    V.Row("row", Kit.Cut("FACILITY THEMES  ·  WALLS, TRIM AND LIGHTING ONLY", "t-cap c-hazard"), V.Text(MetaData.Themes.Count + " designs", "t-sm c-dim")).St(new Style().Margin(0, 0, 0, 8)),
                    grid,
                    Kit.Section("Share-card frames"),
                    frames,
                    extras.kids == null ? null : V.Box(null,
                        Kit.Section("In the wardrobe, not in the shop"),
                        Kit.Dim("These are planned but this build does not dress anyone in them yet, so they are not for sale.").St(new Style().Margin(0, 0, 0, 8)),
                        extras))).St(new Style().Grow(1).Shrink(1).Basis(0).Pad(16, 12, 6, 8));
        }

        VNode ThemeCard(ThemeDef t)
        {
            bool owned = G.ThemeOwned(t.id);
            bool on = G.S.monet.equippedTheme == t.id;
            var p = t.product != "" ? MetaData.Product(t.product) : null;
            bool viaSupporter = p != null && p.kind == "supporter";
            string tid = t.id;

            VNode action;
            if (on)
                action = V.Row("row", Kit.Icon("check", 24, Theme.Good).St(new Style().Margin(0, 0, 8, 0)), V.Text("On the walls now", "t-bold c-good t-cut").St(new Style().Shrink(1))).St(new Style().Min(null, Theme.Touch).J(Justify.Center));
            else if (owned)
                action = Kit.Btn("btn.shop.equip." + t.id, "Redecorate", () => { if (G.EquipTheme(tid)) { P.Sfx("build_done"); Toast("Redecorated: " + MetaData.Theme(tid).name + ". The staff were not consulted.", "good"); } }, "good", "home");
            else if (viaSupporter)
                action = Kit.Secondary("btn.shop.viasupporter." + t.id, "In Supporter Edition", () => { shopTab = "supporter"; }, "star");
            else if (p != null)
                action = BuyControl(p, "btn.shop.buy." + p.id);
            else
                action = V.Text("Unavailable", "t-sm c-dim");

            string blurb = p != null && !viaSupporter ? p.desc : t.id == "default" ? "Regulation grey-green. Free, like the damp." : "Mahogany, brass and a decanter. Comes with the Supporter Edition.";
            var card = V.Box(on ? "card card-on" : "card",
                V.Button(null, () => PreviewTheme(tid), Kit.ThemePreview(t, 272, 128)).Id("btn.shop.preview." + t.id).St(new Style().Self(Align.Center)),
                V.Row("row",
                    V.Text(t.name, "t-bold t-wrap").St(new Style().Grow(1).Shrink(1).Basis(0)),
                    t.product == "" ? Kit.Tag("Free", Theme.Good).St(new Style().Self(Align.Center)) : owned ? Kit.Tag("Owned", Theme.Good, "check").St(new Style().Self(Align.Center)) : null).St(new Style().Margin(0, 8, 0, 2).Min(null, Theme.Fs(48)).Al(Align.Start)),
                V.Text(blurb, "t-sm c-dim t-wrap").St(new Style().Min(null, Theme.Fs(64))),
                V.Box(null, action).St(new Style().Margin(0, 8, 0, 0))).Key("theme." + t.id);
            card.St(new Style().W(298).Margin(0, 0, 10, 10));
            return card;
        }

        void PreviewTheme(string themeId)
        {
            var t = MetaData.Theme(themeId);
            OpenDialog("themeprev", () =>
            {
                if (G == null) return null;
                string[] rooms = { "reactor", "lab", "quarters" };
                var row = V.Row(null).St(new Style().J(Justify.Center));
                for (int i = 0; i < rooms.Length; i++)
                {
                    string rid = RoomData.Get(rooms[i]) != null ? rooms[i] : "lab";
                    int level = 1 + i;
                    row.Add(V.Box(null, V.Art((pp, w, h, time) => UiArt.Room(pp, w, h, rid, level, t, time, "ok"), "prevroom:" + rid + ":" + level + ":" + t.id, 196, 120)).Key("r" + i)
                        .St(new Style().Margin(4, 0).Border(2, Theme.Line).Radius(6).Clip()));
                }
                var strip = V.Row(null).St(new Style().H(18).Radius(6).Clip().Margin(4, 10, 4, 0));
                string[] cols = { t.wall, t.wallDark, t.trim, t.floor, t.light, t.rock, t.accent };
                for (int i = 0; i < cols.Length; i++) strip.Add(V.Box(null).Key("c" + i).St(new Style().Grow(1).Bg(Theme.Hex(cols[i], Theme.Bg3))));
                bool owned = G.ThemeOwned(t.id), on = G.S.monet.equippedTheme == t.id;
                var d = Kit.Dialog(t.name,
                    V.Box(null,
                        row, strip,
                        Kit.Para("A theme repaints walls, trim, floors and lighting. Rooms work exactly as before.", "t-sm c-dim").St(new Style().Margin(0, 10, 0, 0))),
                    Kit.Ghost("btn.themeprev.close", "Close", () => CloseModal("themeprev")),
                    owned && !on ? Kit.Btn("btn.themeprev.equip", "Redecorate", () => { G.EquipTheme(t.id); CloseModal("themeprev"); }, "good", "home") : null);
                d.St(new Style().W(Math.Min(700, CanvasWidth - 80)));
                return d;
            });
        }

        // ------------------------------------------------------------------ optional adverts

        static string JobWords(string kind)
        {
            switch (kind)
            {
                case "dig": return "Excavation";
                case "build": return "Construction";
                case "upgrade": return "Room upgrade";
                case "repair": return "Repairs";
                case "research": return "Research";
                case "mutate": return "Mutation";
                case "breed": return "Incubation";
                case "clone": return "Cloning";
                case "train": return "Training";
                case "heal": return "Treatment";
                case "craft": return "Crafting";
                case "robot": return "Robot assembly";
                case "salvage": return "Salvage";
                default: return "Work";
            }
        }

        VNode AdvertRow(string id, string icon, string title, string kind, string arg, VNode extra = null)
        {
            string why = RewardedOff(kind, arg);
            string what = G.RewardedDescription(kind, arg);
            return V.Row("panel-inset",
                V.Box(null, Kit.Icon(icon, 28, why == null ? Theme.Hazard : Theme.Dim)).St(new Style().Size(52, 52).Radius(10).Center().Border(2, why == null ? Theme.Hazard : Theme.LineSoft).Margin(0, 0, 12, 0)),
                V.Box(null,
                    V.Text(title, "t-bold t-wrap"),
                    V.Text(what, "t-sm c-dim t-wrap"),
                    extra,
                    why != null ? Kit.Blocker(why) : null).St(new Style().Grow(1).Shrink(1).Basis(0)),
                Kit.Btn(id, "Watch Advert", () => OfferRewarded(kind, arg), "secondary", "ad", why).St(new Style().Margin(12, 0, 0, 0).W(210))).Key(id).St(new Style().Margin(0, 0, 0, 8).Al(Align.Center).Pad(12, 10));
        }

        VNode ShopAdverts()
        {
            var S = G.S;
            if (G.Hardcore)
                return V.Box("panel", V.Spacer(),
                    Kit.Empty("skull", "No Adverts In Hardcore", "Hardcore runs accept no advert rewards at all, so there is nothing to offer here. That is what keeps Hardcore records comparable. DAVE approves, which is unusual."),
                    V.Spacer()).St(new Style().Grow(1).Shrink(1).Basis(0));

            var col = V.Box(null);
            col.Add(AdvertRow("btn.ad.crate", "gift", "Supply drop", "crate", ""));

            int jobs = 0;
            for (int i = 0; i < S.jobs.Count && jobs < 4; i++)
            {
                var j = S.jobs[i];
                if (j.done || G.RewardedBlocker("trim", j.id.ToString()) != null) continue;
                var room = j.room >= 0 ? G.RoomById(j.room) : null;
                col.Add(AdvertRow("btn.ad.trim." + j.id, "speed", JobWords(j.kind) + (room != null ? " in " + Game.RoomTitle(room) : ""), "trim", j.id.ToString(),
                    V.Box(null, Kit.JobBar(G, j, null, 16)).St(new Style().Margin(0, 4, 0, 0))));
                jobs++;
            }
            int hurt = 0;
            var refs = new List<string>();
            for (int i = 0; i < S.humans.Count; i++) refs.Add(Game.Ref(S.humans[i]));
            for (int i = 0; i < S.aliens.Count; i++) refs.Add(Game.Ref(S.aliens[i]));
            for (int i = 0; i < S.robots.Count; i++) refs.Add(Game.Ref(S.robots[i]));
            for (int i = 0; i < refs.Count && hurt < 3; i++)
            {
                if (G.UnitInjuredUntil(refs[i]) <= G.Now) continue;
                col.Add(AdvertRow("btn.ad.treat." + refs[i], "medicine", "Patch up " + G.UnitName(refs[i]), "treat", refs[i],
                    V.Row("row", V.Text("Back on duty in", "t-sm c-dim").St(new Style().Margin(0, 0, 8, 0)), Kit.Timer((G.UnitInjuredUntil(refs[i]) - G.Now) / 1000.0, "t-sm"))));
                hurt++;
            }
            int back = 0;
            for (int i = 0; i < S.expeditions.Count && back < 2; i++)
            {
                var e = S.expeditions[i];
                if (G.RewardedBlocker("double", e.id.ToString()) != null) continue;
                var loc = WorldData.Loc(e.loc);
                col.Add(AdvertRow("btn.ad.double." + e.id, "map", "Expedition back from " + (loc != null ? loc.name : "the wasteland"), "double", e.id.ToString()));
                back++;
            }
            if (jobs + hurt + back == 0)
                col.Add(Kit.Dim("Offers to shorten a timer, halve a recovery or double an expedition's basic haul appear here when there is something to apply them to. The same offers sit next to the thing itself.").St(new Style().Margin(0, 4, 0, 0)));

            int leftToday = G.RewardedLeftToday();
            return V.Box("panel",
                V.Row("row",
                    Kit.Cut("OPTIONAL ADVERTS  ·  YOU CHOOSE, EVERY TIME", "t-cap c-hazard"),
                    Kit.Tag(leftToday + " left today", leftToday > 0 ? Theme.Hazard : Theme.Dim, "ad").St(new Style().Self(Align.Center))).St(new Style().Margin(0, 0, 0, 6)),
                Kit.Note("An advert here only ever plays after you tap Watch Advert and confirm. The reward is exactly what the line says, it is paid only if the advert finishes, and using one marks the run as “assisted” in the records. There is a daily limit, and DAVE enforces it with enthusiasm.", "info", "ad").St(new Style().Margin(0, 0, 0, 10)),
                Kit.ScrollY("shop.adverts", col)).St(new Style().Grow(1).Shrink(1).Basis(0));
        }

        // ------------------------------------------------------------------ the small print

        VNode ShopPromise()
        {
            var S = G.S;
            var promise = V.Box(null,
                Kit.IconLine("check", "No loot boxes. Nothing random is ever sold, for money or for adverts.", Theme.Text, "t-body", 22, Theme.Good),
                Kit.IconLine("check", "No paid genetics. Mutation, breeding and capture rolls cannot be bought, skipped or nudged.", Theme.Text, "t-body", 22, Theme.Good),
                Kit.IconLine("check", "No pay-to-win. Purchases are cosmetic, or remove interstitial adverts. None adds power.", Theme.Text, "t-body", 22, Theme.Good),
                Kit.IconLine("check", "Everything that affects play is earned by playing. All of it. Even Keith.", Theme.Text, "t-body", 22, Theme.Good),
                Kit.IconLine("check", "Adverts for rewards are optional, limited per day, and switched off entirely in Hardcore.", Theme.Text, "t-body", 22, Theme.Good),
                Kit.IconLine("check", "No countdown offers, no fake discounts, no pop-ups asking twice. The prices are the prices.", Theme.Text, "t-body", 22, Theme.Good),
                Kit.IconLine("check", S.monet.owned.Contains("noads")
                    ? "Interstitial adverts are off for good on this account. Thank you."
                    : "Interstitial adverts are paced by the game: never in orientation, never in or around a battle, with a cooldown and a daily cap. The Supporter Edition removes them.", Theme.Text, "t-body", 22, Theme.Good));

            var owned = V.Box(null);
            int n = 0;
            for (int i = 0; i < MetaData.Products.Count; i++)
            {
                var p = MetaData.Products[i];
                if (!G.ProductOwned(p.id)) continue;
                owned.Add(Kit.IconLine("gift", p.name, Theme.Text, "t-sm", 20).Key("own." + p.id));
                n++;
            }
            if (n == 0) owned.Add(Kit.Dim("Nothing bought. The game is complete without any of it; that is rather the point."));

            string restoreOff = !P.StoreAvailable ? "The store is not available on this device right now." : null;
            var right = V.Box("panel",
                V.Row("row", Kit.Cut("YOUR PURCHASES", "t-cap c-hazard")),
                V.Box(null).St(new Style().H(2).Bg(Theme.LineSoft).Margin(0, 6, 0, 8)),
                Kit.ScrollY("shop.owned",
                    owned,
                    Kit.Gap(8),
                    Kit.Dim("Purchases belong to your store account. Restore asks the store what you own and switches it back on. It never charges anything.")),
                Kit.Secondary("btn.shop.restore", "Restore Purchases", RestorePurchases, "gift", restoreOff).Cls("btn-wide").St(new Style().Margin(0, 8, 0, 0)),
                Kit.Ghost("btn.shop.privacy", "Privacy Options", () => { P.ShowPrivacyOptions(); Toast("Privacy options opened. Analytics stay off unless you switch them on in Settings.", "info"); }, "shield").Cls("btn-wide").St(new Style().Margin(0, 8, 0, 0))).St(new Style().Grow(1).Shrink(1).Basis(0));

            var left = V.Box("panel",
                V.Row("row", Kit.Cut("THE DEAL, IN PLAIN WORDS", "t-cap c-hazard")),
                V.Box(null).St(new Style().H(2).Bg(Theme.LineSoft).Margin(0, 6, 0, 8)),
                Kit.ScrollY("shop.promise", promise)).St(new Style().Grow(1.5f).Shrink(1).Basis(0).Margin(0, 0, 16, 0));
            return V.Row(null, left, right).St(new Style().Grow(1).Shrink(1).Basis(0));
        }
    }
}
