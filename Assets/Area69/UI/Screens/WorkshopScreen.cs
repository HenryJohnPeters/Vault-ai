using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// The Maintenance Workshop: recipes (Craft), consumables (Supplies) and everything already made (Inventory:
    /// issue, take back, upgrade, salvage). The workbenches and what is on them stay visible above all three tabs.
    /// Costs, times, blockers and yields are the Game's; nothing is worked out here.
    /// </summary>
    public sealed partial class UiApp
    {
        string workTab = "craft";           // craft | supplies | inventory
        string craftCat = "weapon";         // weapon | armour | gadget | cyber | gear
        string craftSel;                    // item def id
        string invFilter = "all";           // all | weapon | armour | gadget | cyber | gear | spare
        int invSel = -1;                    // item id

        static readonly string[] workTabs = { "craft", "supplies", "inventory" };
        static readonly string[] workTabIcons = { "craft", "gift", "shield" };
        static readonly string[] craftCats = { "weapon", "armour", "gadget", "cyber", "gear" };
        static readonly string[] craftCatNames = { "Weapons", "Armour", "Gadgets", "Cybernetics", "Specimen Gear" };
        static readonly string[] invFilters = { "all", "weapon", "armour", "gadget", "cyber", "gear", "spare" };

        VNode WorkshopScreen()
        {
            var S = G.S;
            int spare = 0;
            for (int i = 0; i < S.items.Count; i++) if (S.items[i].owner == "") spare++;
            string[] names = { "Craft", "Supplies", "Inventory  " + G.ItemCount() + "/" + G.ItemCap() };
            if (Array.IndexOf(workTabs, workTab) < 0) workTab = "craft";

            VNode page;
            switch (workTab)
            {
                case "supplies": page = WorkshopSupplies(); break;
                case "inventory": page = WorkshopInventory(); break;
                default: page = WorkshopCraft(); break;
            }
            var top = V.Row(null,
                Kit.Tabs("tab.work", workTabs, names, workTab, v => workTab = v, workTabIcons).St(Ps().W((CanvasWidth >= 1500 ? 520 : 452) * (Theme.TextScale > 1.05f ? 1.13f : 1f)).Shrink(0)),
                WorkbenchStrip().St(Ps().Grow(1).Shrink(1).Basis(0).Margin(16, 0, 0, 0))).St(Ps().Margin(0, 0, 0, 12).Al(Align.Stretch));
            var body = V.Box(null, top, page.St(Ps().Grow(1).Shrink(1).Basis(0))).St(Ps().Grow(1).Shrink(1).Basis(0));
            return Kit.Screen("Workshop", S.items.Count == 0 ? "A bench, a vice and a strongly worded sign" : G.ItemCount() + " / " + G.ItemCap() + " items on the books  ·  " + spare + " spare",
                body, ResStrip("scrap", "materials", "circuits"));
        }

        string CraftJobName(Job j)
        {
            if (j.def.StartsWith("supply:")) { var s = ItemData.Supply(j.def.Substring(7)); return s != null ? s.name : "Supplies"; }
            var d = ItemData.Get(j.def);
            return d != null ? d.name : "Something";
        }

        /// <summary>The workbenches: one compact cell per bench, busy or free.</summary>
        VNode WorkbenchStrip()
        {
            int slots = G.CraftSlots();
            var jobs = JobsOfKind(G, "craft");
            var row = V.Row(null).St(Ps().Al(Align.Stretch));
            row.Add(V.Box(null,
                V.Text("BENCHES", "t-cap c-hazard"),
                V.Text(jobs.Count + " / " + slots, "t-num")).St(Ps().J(Justify.Center).Margin(0, 0, 12, 0)));
            int cells = Math.Max(slots, jobs.Count);
            for (int i = 0; i < cells; i++)
            {
                VNode cell;
                if (i < jobs.Count)
                {
                    var j = jobs[i];
                    string defId = j.def.StartsWith("supply:") ? j.def.Substring(7) : j.def;
                    cell = JobSlotCard(j, CraftJobName(j), Kit.ItemPic(defId, 0, 40), Theme.Hazard);
                    cell.St(Ps().Pad(8, 4));
                }
                else cell = FreeSlotCard("free" + i, i == 0 && jobs.Count == 0 ? "Bench free. It is judging you." : "Bench free");
                row.Add(cell.St(Ps().Grow(1).Shrink(1).Basis(0).Margin(i == 0 ? 0 : 8, 0, 0, 0).Min(null, 64)));
            }
            if (cells == 0) row.Add(FreeSlotCard("none", "No benches. Build a Maintenance Workshop.").St(Ps().Grow(1).Shrink(1).Basis(0)));
            return row;
        }

        // ------------------------------------------------------------------ craft

        VNode WorkshopCraft()
        {
            if (Array.IndexOf(craftCats, craftCat) < 0) craftCat = "weapon";
            var recipes = new List<ItemDef>();
            for (int i = 0; i < ItemData.All.Count; i++) if (ItemData.All[i].slot == craftCat) recipes.Add(ItemData.All[i]);
            ItemDef sel = ItemData.Get(craftSel);
            if (sel == null || sel.slot != craftCat) { sel = recipes.Count > 0 ? recipes[0] : null; craftSel = sel != null ? sel.id : null; }

            var list = V.Box(null);
            for (int i = 0; i < recipes.Count; i++)
            {
                var d = recipes[i];
                string id = d.id;
                string why = G.CraftBlocker(d);
                bool locked = !G.Researched(d.unlock);
                var lines = Kit.ModLines(d.mods);
                string sub = "Tier " + d.tier + (lines.Count > 0 ? "  ·  " + string.Join(", ", lines.ToArray()) : "");
                VNode trail = why == null ? Kit.Icon("check", 22, Theme.Good) : Kit.Icon(locked ? "lock" : "clock", 22, locked ? Theme.Faint : Theme.Hazard);
                var row = Kit.ListRow("recipe." + d.id, Kit.ItemPic(d.id, 0, 56).St(Ps().Opacity(locked ? 0.5f : 1f)), d.name, sub, trail, () => { craftSel = id; }, sel == d);
                row.sfx = "ui_tick";
                list.Add(row);
            }
            var left = V.Box(null,
                Kit.Tabs("tab.craft", craftCats, craftCatNames, craftCat, v => { craftCat = v; craftSel = null; }).St(Ps().Margin(0, 0, 0, 8)),
                Kit.ScrollY("craft.list." + craftCat, list, V.Gap(8, G.TutorialDone ? 4 : 84)));
            return Kit.Split(left, sel != null ? RecipePanel(sel) : V.Box("panel", Kit.Empty("craft", "No Recipes", "Nothing in this drawer. Not even the drawer liner.")), CanvasWidth >= 1500 ? 480 : 428);
        }

        VNode RecipePanel(ItemDef d)
        {
            string why = G.CraftBlocker(d);
            string id = d.id;
            int owned = 0;
            for (int i = 0; i < G.S.items.Count; i++) if (G.S.items[i].def == d.id) owned++;
            var ab = string.IsNullOrEmpty(d.ability) ? null : AbilityData.Get(d.ability);
            var info = V.Box(null);
            info.Add(V.Row(null,
                Kit.ItemPic(d.id, 0, 96),
                V.Box(null,
                    V.Text(d.name, "t-h3 t-wrap"),
                    V.Row("row",
                        Kit.Tag(Kit.SlotName(d.slot), Theme.Cyan, Kit.SlotIcon(d.slot)).St(Ps().Self(Align.Center).Margin(0, 0, 6, 0)),
                        Kit.Tag("Tier " + d.tier, Theme.Dim).St(Ps().Self(Align.Center))).St(Ps().Margin(0, 6, 0, 4).Wrap()),
                    V.Text(owned > 0 ? "You have " + owned + "." : "You have none.", "t-sm c-faint")).St(Ps().Grow(1).Shrink(1).Basis(0).Margin(14, 0, 0, 0))));
            info.Add(Kit.Para(d.desc, "t-type-sm c-dim").St(Ps().Margin(0, 10, 0, 0)));
            info.Add(Kit.Section("What it does"));
            info.Add(Kit.ModList(d.mods, "Nothing measurable. It may be decorative."));
            if (ab != null) info.Add(V.Row(null,
                Kit.Icon("battle", 16, Theme.Cyan).St(Ps().Margin(0, 4, 8, 0)),
                V.Text("Grants " + Kit.Bold(ab.name) + ": " + ab.desc, "t-sm t-wrap").St(Ps().Grow(1).Shrink(1).Basis(0))).St(Ps().Margin(0, 1)));
            if (d.reach == "melee") info.Add(Kit.Dim("A hand-to-hand weapon: whoever carries it fights from the front row."));
            info.Add(Kit.Dim("Quality is settled when it comes off the bench. Better grades do more of the above; the rare ones arrive with an extra property.").St(Ps().Margin(0, 6, 0, 0)));
            info.Add(Kit.Section("Bill of materials"));
            info.Add(Kit.CostRow(G, G.CraftCost(d.cost), why, G.CraftSeconds(d.craftSec)));
            var panel = V.Box("panel",
                Kit.ScrollY("craft.detail." + d.id, info),
                Kit.WideBtn("btn.craft", "Make It", () =>
                {
                    if (G.StartCraft(id)) Toast("On the bench: " + d.name + ".", "good");
                }, "primary", "craft", why).St(Ps().Margin(0, 10, 0, 0)));
            panel.St(Ps().Pad(16, 12, 14, 14));
            return panel;
        }

        // ------------------------------------------------------------------ supplies

        VNode WorkshopSupplies()
        {
            var col = V.Box(null);
            col.Add(Kit.Section("Consumables", V.Text("made one batch at a time on a free bench", "t-sm c-faint")));
            var grid = V.Row(null).St(Ps().Wrap().Margin(0, 0, -10, 0));
            for (int i = 0; i < ItemData.Supplies.Count; i++)
            {
                var d = ItemData.Supplies[i];
                string id = d.id;
                string why = G.SupplyBlocker(d);
                int have = G.Stock(d.id);
                var card = V.Box("card",
                    V.Row(null,
                        Kit.ItemPic(d.id, 0, 72),
                        V.Box(null,
                            V.Text(d.name, "t-bold t-wrap"),
                            V.Text(d.desc, "t-sm c-dim t-wrap"),
                            V.Row("row",
                                V.Text("IN STOCK", "t-cap").St(Ps().Margin(0, 0, 8, 0)),
                                V.Text(have.ToString(), "t-num").St(Ps().Color(have > 0 ? Theme.Good : Theme.Faint)).Key("n" + have).Enter(Theme.ReducedMotion ? null : "pop")).St(Ps().Margin(0, 6, 0, 0))).St(Ps().Grow(1).Shrink(1).Basis(0).Margin(12, 0, 0, 0))),
                    V.Spacer(),
                    V.Row(null,
                        Kit.Grow(Kit.CostRow(G, G.CraftCost(d.cost), why, G.SupplySeconds())),
                        Kit.Btn("btn.supply." + d.id, "Make", () =>
                        {
                            if (G.StartSupply(id)) Toast("On the bench: " + d.name + ".", "good");
                        }, why == null ? "primary" : "secondary", "craft", why).St(Ps().Margin(10, 0, 0, 0).Self(Align.End))).St(Ps().Margin(0, 10, 0, 0).Al(Align.End)));
                card.St(Ps().Grow(1));
                grid.Add(V.Box(null, card).Key("supply." + d.id).St(Ps().WPct(50).Pad(0, 0, 10, 10)));
            }
            col.Add(grid);

            // what the laboratory keeps in the same cupboard
            col.Add(Kit.Section("Also in the cupboard"));
            var chips = V.Row(null).St(Ps().Wrap().Al(Align.Center));
            foreach (var kv in G.S.stock)
            {
                if (kv.Value <= 0 || ItemData.Supply(kv.Key) != null) continue;
                var cat = GeneData.Catalyst(kv.Key);
                chips.Add(V.Row("chip",
                    Kit.Icon(cat != null ? "dna" : "gift", 20, Theme.Good).St(Ps().Margin(0, 0, 6, 0)),
                    V.Text((cat != null ? cat.name : kv.Key) + "  ×" + kv.Value, "t-sm")).Key("st." + kv.Key).St(Ps().Margin(0, 2, 6, 2)));
            }
            if (chips.kids == null) col.Add(Kit.Dim("No catalysts in stock. The shelf has a faint ring where a jar used to be."));
            else col.Add(chips);
            col.Add(V.Row("row",
                Kit.Grow(Kit.Dim("Catalysts are mixed in the Genetics Laboratory, not here. The Workshop was asked once and is still cleaning up.")),
                Kit.Ghost("btn.work.genetics", "Open Genetics", () => Go("genetics"), "dna", ScreenLocked("genetics")).St(Ps().Margin(10, 0, 0, 0))).St(Ps().Margin(0, 8, 0, 0)));
            return V.Box("panel", Kit.ScrollY("work.supplies", col, V.Gap(8, G.TutorialDone ? 4 : 84))).St(Ps().Pad(16, 4, 12, 8));
        }

        // ------------------------------------------------------------------ inventory

        bool InvMatches(Item it)
        {
            if (invFilter == "all") return true;
            if (invFilter == "spare") return it.owner == "";
            var d = ItemData.Get(it.def);
            return d != null && d.slot == invFilter;
        }

        VNode WorkshopInventory()
        {
            var S = G.S;
            if (Array.IndexOf(invFilters, invFilter) < 0) invFilter = "all";
            float rightW = CanvasWidth >= 1500 ? 480 : 428;
            float leftW = CanvasWidth - SafeLeft - SafeRight - Theme.Pad * 2 - rightW - 16;
            var list = new List<Item>();
            for (int i = 0; i < S.items.Count; i++) if (InvMatches(S.items[i])) list.Add(S.items[i]);
            list.Sort((a, b) =>
            {
                int c = b.rarity.CompareTo(a.rarity); if (c != 0) return c;
                var da = ItemData.Get(a.def); var db = ItemData.Get(b.def);
                c = (db != null ? db.tier : 0).CompareTo(da != null ? da.tier : 0); if (c != 0) return c;
                c = b.level.CompareTo(a.level); return c != 0 ? c : a.id.CompareTo(b.id);
            });
            Item sel = G.ItemById(invSel);
            if (sel == null || !list.Contains(sel)) { sel = list.Count > 0 ? list[0] : null; invSel = sel != null ? sel.id : -1; }

            string[] labels = { "All", "Weapons", "Armour", "Gadgets", "Cyber", "Gear", "Spare" };
            VNode content;
            if (list.Count == 0)
            {
                content = V.Box(null, V.Spacer(),
                    S.items.Count == 0
                        ? Kit.Empty("craft", "The Shelves Are Bare", "Nothing has been made, found or confiscated yet. The Craft tab is one polite tap to the left.",
                            Kit.Secondary("btn.inv.tocraft", "Go And Make Something", () => { workTab = "craft"; }, "craft"))
                        : Kit.Empty("craft", "Nothing Of That Sort", "The shelf for this category holds a single dead moth. It is not for issue."),
                    V.Spacer()).St(Ps().Grow(1).Shrink(1).Basis(0));
            }
            else
            {
                int cols = Math.Max(3, (int)Math.Floor((leftW + 8) / 158f));
                float tileW = (float)Math.Floor((leftW - 2) / cols) - 8;
                var grid = V.Row(null).St(Ps().Wrap());
                for (int i = 0; i < list.Count; i++) grid.Add(ItemTile(list[i], tileW, list[i] == sel));
                content = Kit.ScrollY("inv.grid." + invFilter, grid, V.Gap(8, G.TutorialDone ? 4 : 84));
            }
            var left = V.Box(null,
                Kit.Tabs("tab.inv", invFilters, labels, invFilter, v => { invFilter = v; }).St(Ps().Margin(0, 0, 0, 8)),
                content);
            VNode right = sel != null ? ItemPanel(sel)
                : V.Box("panel", V.Spacer(), Kit.Empty("info", "Nothing Selected", "Pick something off the shelf and its particulars appear here."), V.Spacer());
            return Kit.Split(left, right, rightW);
        }

        VNode ItemTile(Item it, float w, bool selected)
        {
            int id = it.id;
            var def = ItemData.Get(it.def);
            var pic = V.Box(null,
                Kit.ItemPic(it.def, it.rarity, 72).St(Ps().Self(Align.Center)),
                it.level > 0 ? V.Text("+" + it.level, "badge badge-hazard").Key("l" + it.level).St(Ps().Abs(0, 0, null, null)) : null,
                it.isNew ? V.Text("NEW", "badge badge-good").St(Ps().Abs(null, 0, 0, null)) : null);
            // looking at an item is what makes it not new any more (otherwise only issuing it cleared the badge)
            var tile = V.Button("card" + (selected ? " card-on" : ""), () => { invSel = id; var seen = G.ItemById(id); if (seen != null) seen.isNew = false; },
                pic,
                V.Text(def != null ? def.name : "Unidentified Object", "t-cut t-center").St(Ps().Font(FontId.Bold, Theme.Fs(16)).Margin(0, 6, 0, 2)),
                Kit.RarityTag(it.rarity, true).St(Ps().Self(Align.Center)),
                V.Row(null,
                    Kit.Icon(it.owner == "" ? "minus" : Kit.UnitKindIcon(it.owner), 14, it.owner == "" ? Theme.Faint : Theme.Dim).St(Ps().Margin(0, 3, 4, 0)),
                    V.Text(it.owner == "" ? "Spare" : Game.First(G.UnitName(it.owner)), "t-sm t-cut").St(Ps().Color(it.owner == "" ? Theme.Faint : Theme.Dim).Shrink(1))).St(Ps().J(Justify.Center).Margin(0, 4, 0, 0)))
                .Id("item." + it.id);
            tile.St(Ps().W(w).Pad(selected ? 9 : 10).Margin(0, 0, 8, 8));
            tile.sfx = "ui_tick";
            return tile;
        }

        VNode ItemPanel(Item it)
        {
            int id = it.id;
            var def = ItemData.Get(it.def);
            var affix = ItemData.Affix(it.affix);
            var ab = def == null || string.IsNullOrEmpty(def.ability) ? null : AbilityData.Get(def.ability);
            string slot = def != null ? def.slot : "";
            var info = V.Box(null);
            info.Add(V.Row(null,
                Kit.ItemPic(it.def, it.rarity, 96),
                V.Box(null,
                    V.Text(G.ItemName(it), "t-h3 t-wrap"),
                    V.Row(null,
                        Kit.RarityTag(it.rarity, true).St(Ps().Margin(0, 0, 6, 4)),
                        Kit.Tag(Kit.SlotName(slot), Theme.Cyan, Kit.SlotIcon(slot)).St(Ps().Margin(0, 0, 6, 4)),
                        Kit.Tag("Tier " + (def != null ? def.tier : 1), Theme.Dim).St(Ps().Margin(0, 0, 0, 4))).St(Ps().Margin(0, 6, 0, 0).Wrap())).St(Ps().Grow(1).Shrink(1).Basis(0).Margin(14, 0, 0, 0))));
            if (def != null) info.Add(Kit.Para(def.desc, "t-type-sm c-dim").St(Ps().Margin(0, 10, 0, 0)));

            info.Add(Kit.Section("What it does"));
            info.Add(Kit.ModList(G.ItemModsOf(it), "Nothing measurable. Possibly sentimental."));
            if (affix != null) info.Add(V.Row(null,
                Kit.Icon("star", 16, Theme.Rarity(it.rarity)).St(Ps().Margin(0, 4, 8, 0)),
                V.Text(Kit.Bold(affix.name) + ": " + affix.desc, "t-sm t-wrap").St(Ps().Grow(1).Shrink(1).Basis(0))).St(Ps().Margin(0, 1)));
            if (ab != null) info.Add(V.Row(null,
                Kit.Icon("battle", 16, Theme.Cyan).St(Ps().Margin(0, 4, 8, 0)),
                V.Text("Grants " + Kit.Bold(ab.name) + ": " + ab.desc, "t-sm t-wrap").St(Ps().Grow(1).Shrink(1).Basis(0))).St(Ps().Margin(0, 1)));

            // who has it
            info.Add(Kit.Section("Issued to"));
            string owner = it.owner;
            if (owner != "" && G.UnitExists(owner))
            {
                info.Add(V.Row("row",
                    V.Box(null, Kit.Portrait(G, owner, 48, 48)).St(Ps().Size(48, 48).Bg(Theme.Bg0).Radius(8).Clip()),
                    V.Box(null,
                        Kit.Cut(G.UnitName(owner), "t-bold").St(Ps().Grow(0).Basis(Theme.Fs(24))),
                        V.Text("Level " + G.UnitLevel(owner), "t-sm c-dim")).St(Ps().Grow(1).Shrink(1).Basis(0).Margin(10, 0, 8, 0)),
                    Kit.IconBtn("btn.item.owner", "right", () => OpenUnitFile(owner), 0, null, null, true, Theme.Dim)));
            }
            else info.Add(Kit.Dim("Nobody. It is on the shelf, gathering the facility's distinctive dust."));
            info.Add(V.Row(null,
                Kit.Grow(Kit.Btn("btn.item.equip", owner == "" ? "Issue To…" : "Reissue", () => PickWearerFor(id), "secondary", "people")),
                owner != "" ? Kit.Gap(8) : null,
                owner != "" ? Kit.Grow(Kit.Ghost("btn.item.unequip", "Take Back", () => { G.Unequip(id); Toast("Returned to the shelf.", "info"); }, "close")) : null).St(Ps().Margin(0, 8, 0, 0)));

            // upgrade
            string uwhy = G.ItemUpgradeBlocker(it);
            bool maxed = it.level >= Game.MaxItemLevel;
            info.Add(Kit.Section("Upgrade", Kit.Steps(it.level, Game.MaxItemLevel, maxed ? Theme.Good : Theme.Hazard, 18, 12).Key("lv" + it.level)));
            if (maxed) info.Add(V.Row("row", Kit.Icon("check", 16, Theme.Good).St(Ps().Margin(0, 0, 6, 0)), V.Text("Fully upgraded. The Armoury has run out of places to add rivets.", "t-sm c-good t-wrap").St(Ps().Grow(1).Shrink(1).Basis(0))));
            else
            {
                info.Add(Kit.Dim("Each level strengthens every bonus it gives. Done in the Armoury; instant."));
                info.Add(V.Row(null,
                    Kit.Grow(Kit.CostRow(G, G.ItemUpgradeCost(it), uwhy)),
                    Kit.Btn("btn.item.upgrade", "To +" + (it.level + 1), () =>
                    {
                        if (G.UpgradeItem(it)) Toast(G.ItemName(it) + ". Shinier.", "good");
                    }, uwhy == null ? "primary" : "secondary", "up", uwhy).St(Ps().Margin(10, 0, 0, 0).Self(Align.End))).St(Ps().Margin(0, 6, 0, 0).Al(Align.End)));
            }

            // keepers are never salvaged, and never recycled when the stores run over their limit
            info.Add(V.Row("row",
                Kit.Grow(Kit.Dim(it.favourite ? "Marked as a keeper: never salvaged or recycled." : "When the stores are full (" + G.ItemCap() + "), the least valuable spare item is recycled.")),
                Kit.Btn("btn.item.keep", it.favourite ? "Unmark" : "Keep", () => G.SetItemFavourite(it, !it.favourite), it.favourite ? "primary" : "secondary", "star").St(Ps().Margin(10, 0, 0, 0))).St(Ps().Margin(0, 10, 0, 0)));

            // salvage
            string swhy = G.SalvageBlocker(it);
            var yield = G.SalvageYield(it);
            info.Add(Kit.Section("Salvage"));
            info.Add(V.Row(null,
                V.Box(null,
                    Kit.Dim("Broken up for parts. Gone for good. You get:"),
                    Kit.ResRow(yield, "+").St(Ps().Margin(0, 4, 0, 0)),
                    swhy != null ? Kit.Blocker(swhy) : null).St(Ps().Grow(1).Shrink(1).Basis(0)),
                Kit.Btn("btn.item.salvage", "Salvage", () => Confirm("Salvage " + G.ItemName(it) + "?",
                    "It goes into the crusher and does not come out, upgrades included. The crusher has no undo. The crusher has no anything.",
                    "Salvage It", () =>
                    {
                        string name = G.ItemName(it);
                        if (G.SalvageItem(it)) { invSel = -1; Toast(name + " salvaged.", "info"); }
                    }, true, "Keep It", Kit.ResRow(yield, "+").St(Ps().Margin(0, 10, 0, 0))), "ghost", "trash", swhy).St(Ps().Margin(10, 0, 0, 0).Self(Align.End))).St(Ps().Al(Align.End)));

            var panel = V.Box("panel", Kit.ScrollY("inv.detail." + it.id, info, V.Gap(8, 4)));
            panel.St(Ps().Pad(16, 12, 12, 8));
            return panel;
        }

        /// <summary>Who could carry this item: every human (or specimen, for specimen gear), with what they hold in that slot now.</summary>
        void PickWearerFor(int itemId)
        {
            var it = G.ItemById(itemId);
            var def = it != null ? ItemData.Get(it.def) : null;
            if (def == null) return;
            bool gear = def.slot == "gear";
            var refs = new List<string>();
            if (gear) for (int i = 0; i < G.S.aliens.Count; i++) refs.Add(Game.Ref(G.S.aliens[i]));
            else
            {
                var people = new List<Human>(G.S.humans);
                people.Sort((a, b) => { int c = b.level.CompareTo(a.level); return c != 0 ? c : a.id.CompareTo(b.id); });
                for (int i = 0; i < people.Count; i++) refs.Add(Game.Ref(people[i]));
            }
            string slot = def.slot;
            PickUnit("Issue " + G.ItemName(it),
                gear ? "Specimen gear goes on specimens. Whatever they are wearing now comes back to the shelf." : "Whatever they hold in that slot now comes back to the shelf.",
                refs,
                r =>
                {
                    var h = G.HumanRef(r); var a = G.AlienRef(r);
                    var cur = G.ItemById(h != null ? SlotItemId(h, slot) : a != null ? a.gear : -1);
                    var cd = cur != null ? ItemData.Get(cur.def) : null;
                    return cur == null ? "Slot empty" : "Has: " + (cd != null ? cd.name : "something");
                },
                r =>
                {
                    var item = G.ItemById(itemId);
                    if (item == null) return "That item has gone.";
                    if (item.owner == r) return "Already has it.";
                    return G.EquipBlocker(r, item);
                },
                r =>
                {
                    var item = G.ItemById(itemId);
                    if (item != null && G.Equip(r, itemId)) Toast(G.UnitName(r) + " now has the " + G.ItemName(item) + ".", "good");
                },
                gear ? "There are no specimens to dress. The helmet remains tiny and unworn." : "There is nobody to give it to.");
        }
    }
}
