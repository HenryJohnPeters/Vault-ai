using System;
using System.Collections.Generic;
using System.Globalization;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// The specimen roster and the classified dossier of each one. The roster is a sortable, filterable grid with the
    /// containment rooms down the side; a dossier is a manila file on the left (photograph, name, state) and tabbed
    /// records on the right (file, genome, role and gear, housing, history). Every figure and refusal comes from Game.
    /// </summary>
    public sealed partial class UiApp
    {
        string specSort = "level";
        string specFilter = "all";
        string specTab = "file";
        int specSel = -1;
        string specArgSeen = "";
        bool specRenaming;
        string specNameDraft = "";

        static readonly string[] specSortIds = { "level", "rarity", "name", "mood", "instab", "newest" };
        static readonly string[] specSortNames = { "Level", "Rarity", "Name", "Mood (worst first)", "Instability (worst first)", "Newest arrival" };

        /// <summary>Opens a specimen's dossier (from any screen).</summary>
        public void OpenSpecimen(int alienId)
        {
            if (G == null || G.AlienById(alienId) == null) { Toast("That specimen is no longer on file.", "bad"); return; }
            specSel = alienId; specTab = "file"; specRenaming = false;
            specArgSeen = alienId.ToString(CultureInfo.InvariantCulture);
            Go("specimens", specArgSeen);
        }

        bool SpecimensBack()
        {
            if (specRenaming) { specRenaming = false; return true; }
            if (specSel >= 0) { specSel = -1; return true; }
            return false;
        }

        VNode SpecimensScreen()
        {
            // a fresh visit without a specimen id means the roster; coming Back to a dossier keeps it open
            if (Arg != specArgSeen) { specArgSeen = Arg; specRenaming = false; if (ArgInt >= 0) { specSel = ArgInt; specTab = "file"; } else specSel = -1; }
            var sel = specSel >= 0 ? G.AlienById(specSel) : null;
            if (sel == null) { specSel = -1; specRenaming = false; }
            return sel != null ? SpecimenDossier(sel) : SpecimenRoster();
        }

        // ------------------------------------------------------------------ roster

        bool SpecimenPasses(Alien a, string filter)
        {
            switch (filter)
            {
                case "free": return G.UnitReady(Game.Ref(a));
                case "busy": return !G.UnitReady(Game.Ref(a));
                case "trouble": return a.busy == "loose" || a.injuredUntil > G.Now || a.mood < 30 || a.instability >= Game.InstabilityWobbleFrom;
                case "fav": return a.favourite;
                default: return true;
            }
        }

        List<Alien> SortedSpecimens(string filter)
        {
            var list = new List<Alien>();
            for (int i = 0; i < G.S.aliens.Count; i++) if (SpecimenPasses(G.S.aliens[i], filter)) list.Add(G.S.aliens[i]);
            Comparison<Alien> byName = (x, y) => string.Compare(x.name, y.name, StringComparison.OrdinalIgnoreCase);
            switch (specSort)
            {
                case "rarity": list.Sort((x, y) => { int c = G.AlienRarity(y).CompareTo(G.AlienRarity(x)); return c != 0 ? c : y.level.CompareTo(x.level); }); break;
                case "name": list.Sort(byName); break;
                case "mood": list.Sort((x, y) => x.mood.CompareTo(y.mood)); break;
                case "instab": list.Sort((x, y) => y.instability.CompareTo(x.instability)); break;
                case "newest": list.Sort((x, y) => y.id.CompareTo(x.id)); break;
                default: list.Sort((x, y) => { int c = y.level.CompareTo(x.level); return c != 0 ? c : byName(x, y); }); break;
            }
            return list;
        }

        int SpecimenCount(string filter)
        {
            int n = 0;
            for (int i = 0; i < G.S.aliens.Count; i++) if (SpecimenPasses(G.S.aliens[i], filter)) n++;
            return n;
        }

        VNode SpecimenRoster()
        {
            var S = G.S;
            int cap = G.AlienCap(), have = S.aliens.Count, loose = G.LooseAliens().Count;
            string sub = have + " of " + cap + " cells occupied" + (loose > 0 ? "  ·  " + loose + " loose" : "");

            // ---- toolbar: filter tabs + sort
            string[] fIds = { "all", "free", "busy", "trouble", "fav" };
            string[] fNames = { "All " + have, "Free " + SpecimenCount("free"), "Busy " + SpecimenCount("busy"), "Trouble " + SpecimenCount("trouble"), "Favourites" };
            int sortIdx = Math.Max(0, Array.IndexOf(specSortIds, specSort));
            var toolbar = V.Row("row",
                Kit.Tabs("tab.specfilter", fIds, fNames, specFilter, v => { specFilter = v; }).St(new Style().Grow(1).Shrink(1).Basis(0)),
                Kit.Secondary("btn.spec.sort", "Sort: " + specSortNames[sortIdx].Split(' ')[0], PickSpecimenSort, "swap").St(new Style().Margin(10, 0, 0, 0)))
                .St(new Style().Margin(0, 0, 0, 10));

            // ---- grid
            var list = SortedSpecimens(specFilter);
            VNode gridArea;
            if (have == 0)
                gridArea = V.Box(null, V.Spacer(), Kit.Empty("aliens", "No Specimens On File",
                    "The cells are empty, the paperwork is immaculate and the handlers are playing cards. Send an expedition, or check the vents.",
                    Kit.Secondary("btn.spec.tofacility", "Back To The Bunker", () => Home(), "home")), V.Spacer()).St(new Style().Grow(1).Shrink(1).Basis(0));
            else if (list.Count == 0)
                gridArea = V.Box(null, V.Spacer(), Kit.Empty("info", "Nothing Under That Heading",
                    specFilter == "trouble" ? "Nobody is loose, injured, sulking or unstable. DAVE finds this suspicious." :
                    specFilter == "fav" ? "No favourites marked. Officially the Director has none. Officially." :
                    specFilter == "free" ? "Everybody is busy. This has never happened before and will be minuted." : "Nobody is busy. They are all just sitting there, looking at you.",
                    Kit.Ghost("btn.spec.showall", "Show Everyone", () => { specFilter = "all"; })), V.Spacer()).St(new Style().Grow(1).Shrink(1).Basis(0));
            else
            {
                var grid = V.Row(null).St(new Style().Wrap());
                float gridW = CanvasWidth - SafeLeft - SafeRight - Theme.Pad * 2 - RosterSideW - 12;
                int cols = Math.Max(3, (int)Math.Floor(gridW / 176f));
                float tileW = (float)Math.Floor((gridW - cols * 8) / cols);
                for (int i = 0; i < list.Count; i++)
                {
                    var a = list[i];
                    int id = a.id;
                    grid.Add(Kit.SpecimenTile(G, a, "spec." + id, () => OpenSpecimen(id), false, null, tileW).Key("s" + id));
                }
                gridArea = Kit.ScrollY("spec.grid", grid);
            }

            // ---- containment column
            var side = V.Box("panel").St(new Style().W(RosterSideW).Margin(12, 0, 0, 0).Pad(14));
            side.Add(Kit.Heading("Containment", have + " / " + cap, have > cap ? Theme.Bad : have == cap ? Theme.Hazard : Theme.Good));
            side.Add(Kit.Bar(cap <= 0 ? 0 : have / (float)cap, have > cap ? Theme.Bad : have == cap ? Theme.Hazard : Theme.Good, null, 12));
            if (have > cap)
                side.Add(Kit.Blocker("Over capacity. Everyone is sharing, and nobody likes sharing: moods are sinking."));
            else if (have == cap)
                side.Add(Kit.Dim("Full. New arrivals, hatchlings included, will have to wait outside.").St(new Style().Margin(0, 6, 0, 0)));
            var rooms = V.Box(null);
            int nRooms = 0;
            for (int i = 0; i < S.facility.rooms.Count; i++)
            {
                var room = S.facility.rooms[i];
                var def = RoomData.Get(room.def);
                if (def == null || def.func != "contain") continue;
                nRooms++;
                rooms.Add(ContainmentCard(room, def, nRooms));
            }
            if (nRooms == 0) rooms.Add(Kit.Dim("No containment rooms yet. Specimens do not keep in a drawer. We tried."));
            side.Add(V.Scroll(null, rooms).Key("spec.rooms").St(new Style().Grow(1).Shrink(1).Basis(0).Margin(0, 10, 0, 0)));
            if (loose > 0)
                side.Add(Kit.Btn("btn.spec.loose", loose == 1 ? "1 specimen is loose" : loose + " specimens are loose", () => { specFilter = "trouble"; }, "danger", "warn").St(new Style().Margin(0, 8, 0, 0)));

            var body = V.Row(null,
                V.Box(null, toolbar, gridArea).St(new Style().Grow(1).Shrink(1).Basis(0)),
                side).St(new Style().Grow(1).Shrink(1).Basis(0));

            return Kit.Screen("Specimens", sub, body,
                ResStrip("dna", "biomass"),
                Kit.IconBtn("btn.spec.codex", "codex", () => Go("codex"), 0, null, null, true).St(new Style().Margin(8, 0, 0, 0)));
        }

        /// <summary>The containment column is wider with large text so room names and security figures stay whole.</summary>
        float RosterSideW { get { return Theme.TextScale > 1f ? 356 : 308; } }

        VNode ContainmentCard(Room room, RoomDef def, int ordinal)
        {
            string status = room.state == "building" ? "Building" : G.ContainStatus(room);
            Col c = status == "Secure" ? Theme.Good : status == "Restless" ? Theme.Hazard : status == "Building" ? Theme.Dim : Theme.Bad;
            string icon = status == "Secure" ? "check" : status == "Building" ? "build" : "warn";
            int n = G.ContainCountOf(room), cap = G.ContainCapOf(room);
            float sec = G.ContainSecurity(room), load = G.ContainLoad(room);
            int rid = room.id;
            Col pc = room.breach >= 70 ? Theme.Bad : room.breach >= 35 ? Theme.Hazard : Theme.Teal;
            var card = V.Button("btn-row", () => { Home(); OpenRoom(rid); },
                V.Box(null,
                    V.Row("row", Kit.Cut(def.name + " " + ordinal, "t-bold"), V.Text(n + " / " + cap, "t-bold").St(new Style().Color(n >= cap ? Theme.Hazard : Theme.Dim).Margin(8, 0, 0, 0))),
                    V.Row("row",
                        Kit.Tag(status, c, icon).St(new Style().Self(Align.Center)),
                        V.Text("security " + Math.Round(sec) + " vs " + Math.Round(load), "t-cut t-right").St(new Style().Grow(1).Shrink(1).Basis(0).Margin(6, 0, 0, 0).Font(FontId.Body, Theme.Fs(14)).Color(sec >= load ? Theme.Dim : Theme.Hazard))).St(new Style().Margin(0, 4, 0, 6)),
                    V.Row("row",
                        V.Text("ESCAPE PRESSURE", null).St(new Style().Font(FontId.Bold, 12).Spacing(1f).Color(Theme.Faint).Margin(0, 0, 8, 0)),
                        Kit.Bar(room.breach / 100f, pc, null, 10).St(new Style().Grow(1).Shrink(1).Basis(0)),
                        V.Text(Math.Round(room.breach) + "%", null).St(new Style().Font(FontId.Bold, Theme.Fs(14)).Color(room.breach >= 1 ? pc : Theme.Faint).Margin(8, 0, 0, 0).Min(Theme.Fs(34), null))).St(new Style().Margin(0, 2, 0, 0)))
                    .St(new Style().Grow(1).Shrink(1).Basis(0)))
                .Id("spec.room." + room.id);
            card.St(new Style().Margin(0, 3).Pad(10, 8));
            return card;
        }

        void PickSpecimenSort()
        {
            var items = new List<PickItem>();
            for (int i = 0; i < specSortIds.Length; i++) items.Add(new PickItem { id = specSortIds[i], title = specSortNames[i], icon = "swap", selected = specSortIds[i] == specSort });
            PickOption("Sort The Roster", "The specimens have no say in this. They have noticed.", items, id => { specSort = id; });
        }

        // ------------------------------------------------------------------ pickers shared with genetics and breeding

        /// <summary>
        /// Choose a specimen. blocker(a) = why it cannot be picked (it stays listed, dimmed, and says so); footer(a) =
        /// the line under its picture. Free specimens come first.
        /// </summary>
        public void PickSpecimen(string title, string hint, Func<Alien, string> blocker, Func<Alien, string> footer, Action<Alien> onPick, int selectedId = -1, int excludeId = -1)
        {
            OpenDialog("pick", () =>
            {
                if (G == null) return null;
                var list = new List<Alien>();
                for (int i = 0; i < G.S.aliens.Count; i++) if (G.S.aliens[i].id != excludeId) list.Add(G.S.aliens[i]);
                list.Sort((x, y) =>
                {
                    bool bx = blocker != null && blocker(x) != null, by = blocker != null && blocker(y) != null;
                    if (bx != by) return bx ? 1 : -1;
                    int c = y.level.CompareTo(x.level);
                    return c != 0 ? c : string.Compare(x.name, y.name, StringComparison.OrdinalIgnoreCase);
                });
                var grid = V.Row(null).St(new Style().Wrap());
                for (int i = 0; i < list.Count; i++)
                {
                    var a = list[i];
                    string why = blocker != null ? blocker(a) : null;
                    grid.Add(Kit.SpecimenTile(G, a, "pick.a" + a.id, () => { CloseModal("pick"); onPick(a); }, a.id == selectedId, why, 164, footer != null ? footer(a) : null).Key("p" + a.id));
                }
                VNode body = list.Count == 0
                    ? Kit.Empty("aliens", "Nobody To Choose", "The roster is empty. The clipboard, for once, is not to blame.")
                    : V.Scroll(null, grid).Key("pick.scroll").St(new Style().Max(null, 440));
                var d = Kit.Dialog(title, V.Box(null, string.IsNullOrEmpty(hint) ? null : Kit.Para(hint, "t-sm c-dim").St(new Style().Margin(0, 0, 0, 10)), body),
                    Kit.Ghost("btn.pick.cancel", "Cancel", () => CloseModal("pick")));
                d.St(new Style().W(Math.Min(920, CanvasWidth - 80)).Max(920, 670));
                return d;
            });
        }

        // ------------------------------------------------------------------ dossier

        static string FileNumber(Alien a) { return "A-" + a.id.ToString("000", CultureInfo.InvariantCulture); }

        VNode SpecimenDossier(Alien a)
        {
            var S = G.S;
            var st = G.AlienStats(a);
            var sp = SpeciesData.Get(a.species);
            int rarity = G.AlienRarity(a);
            string aref = Game.Ref(a);
            int aid = a.id;
            string tone;
            string state = Kit.SpecimenState(G, a, out tone);

            // ---- left: the manila file
            const float leftW = 372, photoW = 328, photoH = 214;
            var photo = Kit.Photo(Kit.AlienArt(G, a, photoW - 40, photoH - 22, true), photoW, photoH, Kit.ElementColour(st.element));
            if (a.busy == "loose") photo.Add(Kit.Stamp("At Large", "bad", -9).St(new Style().Abs(10, 10, null, null)));
            else if (a.species2 != "") photo.Add(Kit.Stamp("Hybrid", "good", -8).St(new Style().Abs(10, 10, null, null).Color(Theme.Good).Border(4, Theme.Good)));
            else if (rarity >= 2) photo.Add(Kit.Stamp(SpeciesData.RarityNames[rarity], "bad", -8).St(new Style().Abs(10, 10, null, null).Color(Theme.Rarity(rarity)).Border(4, Theme.Rarity(rarity))));
            photo.Add(V.Row("badge badge-hazard", V.Text("LEVEL " + a.level)).St(new Style().Abs(null, null, 8, 8)));

            VNode nameRow;
            if (specRenaming)
            {
                var input = V.Input(specNameDraft, v => { specNameDraft = v; }, "input").Id("input.spec.name");
                input.maxLength = 18; input.placeholder = a.name;
                input.St(new Style().Grow(1).Shrink(1).Basis(0).Min(null, 56).Font(FontId.Typewriter, Theme.Fs(20)));
                nameRow = V.Row("row", input,
                    Kit.IconBtn("btn.spec.rename.ok", "check", () =>
                    {
                        string n = (specNameDraft ?? "").Trim();
                        if (n.Length == 0) { Toast("A specimen needs a name. 'Oi, you' is already taken by Keith.", "bad"); return; }
                        G.RenameAlien(a, n); G.Touch(); specRenaming = false;
                        Toast("Re-labelled: " + a.name + ". The specimen has not been informed.", "good");
                    }).St(new Style().Margin(6, 0, 0, 0)));
            }
            else
            {
                nameRow = V.Row("row",
                    V.Text(a.name, "t-cut c-ink").St(new Style().Font(FontId.Typewriter, Theme.Fs(a.name.Length > 14 ? 18 : a.name.Length > 10 ? 22 : 26)).Grow(1).Shrink(1).Basis(0)),
                    Kit.IconBtn("btn.spec.rename", "edit", () => { specRenaming = true; specNameDraft = a.name; }, 0, null, null, true, Theme.Ink),
                    Kit.IconBtn("btn.spec.fav", "star", () => { G.SetFavourite(aref, !a.favourite); Toast(a.favourite ? a.name + " marked as a favourite. It cannot be released by accident." : a.name + " is no longer a favourite. It took it well.", "info"); },
                        0, null, null, true, a.favourite ? Theme.HazardDark : Theme.PaperLine));
            }

            float xpFrac = a.level >= G.B.alienMaxLevel ? 1f : a.xp / (float)Math.Max(1, G.XpToNext(a.level));
            var paper = Kit.Paper("Specimen File " + FileNumber(a),
                photo.St(new Style().Self(Align.Center)),
                nameRow.St(new Style().Margin(0, 6, 0, 0).Min(null, Theme.Touch)),
                V.Text(G.SpeciesName(a) + (a.species2 != "" ? "  (hybrid)" : ""), "t-type c-inkdim t-cut"),
                V.Row(null,
                    Kit.Tag(SpeciesData.RarityNames[Math.Max(0, Math.Min(4, rarity))] + (rarity > 0 ? " " + new string('*', rarity) : ""), Theme.Ink).St(new Style().Margin(0, 0, 6, 0)),
                    Kit.Tag(Kit.ElementName(st.element), Theme.Ink, st.element).St(new Style().Margin(0, 0, 6, 0)),
                    Kit.Tag(state, tone == "bad" ? Theme.Bad : Theme.Ink, tone == "info" ? "check" : Theme.ToneIcon(tone))).St(new Style().Wrap().Margin(0, 6, 0, 0)),
                V.Row("row",
                    V.Text(a.level >= G.B.alienMaxLevel ? "MAX LEVEL" : "XP " + a.xp + " / " + G.XpToNext(a.level), "t-type-sm c-inkdim").St(new Style().Margin(0, 0, 8, 0)),
                    Kit.Bar(xpFrac, Theme.HazardDark, null, 10).St(new Style().Grow(1).Shrink(1).Basis(0).Bg(Theme.PaperDark).Border(2, Theme.PaperLine))).St(new Style().Margin(0, 8, 0, 0)));
            paper.kids[paper.kids.Count - 1].St(new Style().Pad(18, 16, 18, 14));

            string mutateOff = ScreenLocked("genetics");
            string breedOff = ScreenLocked("breeding");
            var actions = V.Row(null,
                Kit.Grow(Kit.Primary("btn.spec.mutate", "Mutate", () => OpenGenetics(aid), "dna", mutateOff).St(new Style().Pad(6, 4))),
                Kit.Gap(8),
                Kit.Grow(Kit.Secondary("btn.spec.breed", "Breed", () => OpenBreeding(aid), "egg", breedOff).St(new Style().Pad(6, 4))),
                Kit.Gap(8),
                Kit.IconBtn("btn.spec.share", "share", () => OpenShareCard("specimen", aid))).St(new Style().Margin(0, 10, 0, 0));

            VNode status = null;
            if (a.injuredUntil > G.Now)
                status = V.Row("row", Kit.Icon("cross", 20, Theme.Bad).St(new Style().Margin(0, 0, 8, 0)), Kit.Cut("Recovering in the medical bay", "t-sm"), Kit.Timer((a.injuredUntil - G.Now) / 1000.0));
            else if (a.busy == "loose")
                status = V.Row("row", Kit.Icon("warn", 20, Theme.Bad).St(new Style().Margin(0, 0, 8, 0)), Kit.Cut("Loose. Wanders home in", "t-sm"), Kit.Timer(Math.Max(0, (a.looseUntil - G.Now) / 1000.0)));
            else
            {
                var job = G.LabJobOf(a);
                if (job != null)
                    status = V.Row("row", Kit.Cut(job.kind == "mutate" ? "In the mutation tank" : "In the Breeding Chamber", "t-sm").St(new Style().Margin(0, 0, 8, 0)), Kit.JobBar(G, job, Theme.Hazard, 20).St(new Style().W(150)));
            }
            var left = V.Box(null, paper, actions).St(new Style().W(leftW));
            if (status != null) left.Add(status.St(new Style().Margin(0, 8, 0, 0).Min(null, 30)));

            // ---- right: tabbed records
            string[] tabs = { "file", "genome", "role", "care", "history" };
            string[] tabNames = { "File", "Genome", "Role & Gear" + (a.skillPts > 0 ? " (" + a.skillPts + ")" : ""), "Housing", "History" };
            if (Array.IndexOf(tabs, specTab) < 0) specTab = "file";
            VNode content;
            switch (specTab)
            {
                case "genome": content = DossierGenome(a); break;
                case "role": content = DossierRole(a); break;
                case "care": content = DossierCare(a); break;
                case "history": content = DossierHistory(a); break;
                default: content = DossierFile(a, st, sp); break;
            }
            var right = V.Box(null,
                Kit.Tabs("tab.spec", tabs, tabNames, specTab, v => { specTab = v; }),
                Kit.ScrollY("spec.tab." + specTab, content).St(new Style().Margin(0, 10, 0, 0)))
                .St(new Style().Grow(1).Shrink(1).Basis(0).Margin(14, 0, 0, 0));

            return Kit.Screen(a.name, "Specimen file " + FileNumber(a) + "  ·  " + G.SpeciesName(a), V.Row(null, left, right).St(new Style().Grow(1).Shrink(1).Basis(0)),
                ResStrip("dna"));
        }

        // ---- FILE

        VNode DossierFile(Alien a, UnitStats st, SpeciesDef sp)
        {
            var body = V.Box(null);
            body.Add(V.Row(null,
                Kit.StatBox("Health", Fmt.Num(st.hp)), Kit.StatBox("Attack", Fmt.Num(st.atk)), Kit.StatBox("Defence", Fmt.Num(st.def)),
                Kit.StatBox("Speed", Fmt.Num(st.spd)), Kit.StatBox("Wits", Fmt.Num(st.wits)), Kit.StatBox("Power", Fmt.Num(st.Power), Theme.Hazard)).St(new Style().Wrap().Margin(0, 0, -6, 0)));

            // temperament and stability, with what they actually do
            var persona = SpeciesData.Persona(a.persona);
            float pen = G.InstabilityPenalty(a);
            string moodNote = a.mood < 30 ? "Sulking. It leans on the door harder and is plotting something."
                : a.mood < 55 ? "Below par. An unhappy specimen pushes harder on the door."
                : "Fine. A contented specimen is easier to keep in a box.";
            string instNote = a.instability >= Game.InstabilityLockAt ? "Critical. No more mutagens until it settles or is given Stabiliser Serum. Stats are down " + Kit.Chance(pen) + "."
                : a.instability >= Game.InstabilityWobbleFrom ? "Wobbling. Health, attack and defence are down " + Kit.Chance(pen) + ". Rare outcomes and side effects are both likelier."
                : a.instability >= 1 ? "Stable enough. Higher instability means more rare outcomes, more side effects and a livelier containment cell."
                : "Perfectly calm. Nothing is twitching that should not be.";
            var temper = V.Box("panel",
                Kit.MeterStacked("Mood", a.mood, Kit.MoodColour(a.mood), a.mood < 30 ? "warn" : "heart", Kit.MoodWord(a.mood)),
                Kit.Dim(moodNote).St(new Style().Margin(0, 4, 0, 10)),
                Kit.MeterStacked("Instability", a.instability, Kit.InstabColour(a.instability), a.instability >= Game.InstabilityWobbleFrom ? "warn" : "dna", Math.Round(a.instability) + "%  " + Kit.InstabWord(a.instability)),
                Kit.Dim(instNote).St(new Style().Margin(0, 4, 0, 6)),
                Kit.KeyVal("Containment difficulty", Math.Round(G.ContainDifficulty(a)).ToString(CultureInfo.InvariantCulture)))
                .St(new Style().Grow(1).Shrink(1).Basis(0).Margin(0, 0, 10, 0).Pad(14, 12));
            var character = V.Box("panel",
                Kit.Heading("Temperament", persona != null ? persona.name : "Unassessed"),
                persona != null ? Kit.Dim(persona.desc) : null,
                Kit.Quote(G.BehaviourNote(a), "handler's note").St(new Style().Margin(0, 8, 0, 0)))
                .St(new Style().Grow(1).Shrink(1).Basis(0).Pad(14, 12));
            body.Add(V.Row(null, temper, character).St(new Style().Margin(0, 4, 0, 0).Al(Align.Stretch)));

            // abilities
            body.Add(Kit.Section("Abilities  ·  " + Kit.ElementName(st.element) + (st.row == 1 ? "  ·  back row" : "  ·  front row")));
            string[] strong = AbilityData.StrongAgainst(st.element);
            if (strong.Length > 0)
            {
                var names = new List<string>();
                for (int i = 0; i < strong.Length; i++) names.Add(Kit.ElementName(strong[i]));
                body.Add(Kit.Dim("Its element hits harder against: " + string.Join(", ", names.ToArray()) + "."));
            }
            for (int i = 0; i < st.abilities.Count; i++)
            {
                var ab = AbilityData.Get(st.abilities[i]);
                if (ab == null) continue;
                body.Add(V.Row(null,
                    Kit.Icon(ab.type == "heal" ? "heart" : ab.type == "shield" ? "shield" : ab.type == "attack" ? "battle" : "star", 24, Theme.Hazard).St(new Style().Margin(0, 2, 10, 0)),
                    V.Box(null,
                        V.Text(ab.name, "t-bold t-wrap"),
                        V.Text(ab.desc, "t-sm c-dim t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0)),
                    ab.cd > 0 ? V.Text("every " + ab.cd + " turns", "t-sm c-faint").St(new Style().Margin(8, 0, 0, 0)) : null).Key("ab" + i).St(new Style().Margin(0, 4)));
            }
            if (sp != null && sp.ability2 != "" && a.level < 8)
            {
                var ab2 = AbilityData.Get(sp.ability2);
                if (ab2 != null) body.Add(Kit.Blocker("Learns " + ab2.name + " at level 8."));
            }

            // synergies
            body.Add(Kit.Section("Gene synergies"));
            if (a.synergies.Count == 0)
                body.Add(Kit.Dim("None active. Certain genes do something extra together. The Codex keeps hints; the lab keeps trying."));
            for (int i = 0; i < a.synergies.Count; i++)
            {
                var syn = Game.Synergy(a.synergies[i]);
                if (syn == null) continue;
                body.Add(V.Row(null,
                    Kit.Icon("star", 24, Theme.Good).St(new Style().Margin(0, 2, 10, 0)),
                    V.Box(null, V.Text(syn.name, "t-bold c-good t-wrap"), V.Text(syn.desc, "t-sm c-dim t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0))).Key("syn" + i).St(new Style().Margin(0, 4)));
            }
            if (sp != null)
            {
                body.Add(Kit.Section("Species notes"));
                body.Add(Kit.Para(sp.desc, "t-type-sm c-dim"));
                body.Add(Kit.KeyVal("Known weakness", sp.weakness));
                body.Add(Kit.KeyVal("Threat level", sp.threat));
            }
            body.Add(Kit.Gap(8));
            return body;
        }

        // ---- GENOME

        /// <summary>"+30% health", "-12% speed", "+6 containment difficulty": a gene modifier in plain words.</summary>
        public static string ModText(string key, float v)
        {
            string name; bool pct = false;
            switch (key)
            {
                case "hp": name = "health"; pct = true; break;
                case "atk": name = "attack"; pct = true; break;
                case "def": name = "defence"; pct = true; break;
                case "spd": name = "speed"; pct = true; break;
                case "int": name = "wits"; pct = true; break;
                case "evade": name = "dodge chance"; pct = true; break;
                case "crit": name = "critical chance"; pct = true; break;
                case "food": name = "biomass upkeep"; pct = true; break;
                case "radres": name = "radiation resistance"; pct = true; break;
                case "toxres": name = "toxin resistance"; pct = true; break;
                case "aires": name = "AI-zone resistance"; pct = true; break;
                case "darkres": name = "darkness resistance"; pct = true; break;
                case "gather": name = "gathering"; break;
                case "research": name = "research"; break;
                case "detect": name = "detection"; break;
                case "stealth": name = "stealth"; break;
                case "dig": name = "digging"; break;
                case "heal": name = "healing"; break;
                case "contain": name = "containment difficulty"; break;
                case "power": name = "power output"; break;
                case "cute": name = "staff morale"; break;
                case "instab": return v > 0 ? "slowly destabilises itself" : "slowly calms itself";
                case "fly": return "can fly";
                default: name = key; break;
            }
            string num = pct ? (v >= 0 ? "+" : "-") + Math.Round(Math.Abs(v) * 100).ToString(CultureInfo.InvariantCulture) + "%"
                             : (v >= 0 ? "+" : "-") + Math.Abs(v).ToString("0.#", CultureInfo.InvariantCulture);
            return num + " " + name;
        }

        VNode DossierGenome(Alien a)
        {
            var body = V.Box(null);
            body.Add(Kit.Dim("Ten slots. Each shows the gene it expresses and, beneath, the one it carries quietly and may pass to its offspring. Tap a slot for the small print."));
            var grid = V.Row(null).St(new Style().Wrap().Margin(0, 8, -8, 0));
            int id = a.id;
            for (int i = 0; i < GeneData.Slots.Length; i++)
            {
                string slot = GeneData.Slots[i];
                var ex = GeneData.Get(Game.Expressed(a.genome, slot));
                var ca = GeneData.Get(Game.Carried(a.genome, slot));
                bool same = ex != null && ca != null && ex.id == ca.id;
                var text = V.Box(null,
                    V.Row("row", V.Text(GeneData.SlotNames[slot].ToUpperInvariant(), "t-cap").St(new Style().W(Theme.Fs(118))), Kit.GeneChip(ex)),
                    V.Row("row",
                        V.Text("CARRIES", "t-cap c-faint").St(new Style().W(Theme.Fs(118))),
                        same || ca == null ? V.Text(ca == null ? "nothing" : "the same again", "t-sm c-faint") : Kit.GeneChip(ca, false, true)).St(new Style().Margin(0, 4, 0, 0)))
                    .St(new Style().Grow(1).Shrink(1).Basis(0));
                if (ex != null && ex.pro != "")
                    text.Add(V.Row(null, Kit.Icon("up", 14, Theme.Good).St(new Style().Margin(0, 3, 6, 0)), Kit.Para(ex.pro, "t-sm")).St(new Style().Margin(0, 4, 0, 0)));
                if (ex != null && ex.con != "")
                    text.Add(V.Row(null, Kit.Icon("down", 14, Theme.Bad).St(new Style().Margin(0, 3, 6, 0)), Kit.Para(ex.con, "t-sm c-dim")));
                string gid = ex != null ? ex.id : "";
                var row = V.Button("btn-row", () => { if (gid != "") OpenGeneInfo(gid, id); }, text).Id("gene." + slot);
                row.St(new Style().Basis(Theme.TextScale > 1f ? 410 : 360).Grow(1).Shrink(1).Margin(0, 0, 8, 8).Pad(12, 10).Al(Align.Start));
                grid.Add(row);
            }
            body.Add(grid);
            return body;
        }

        /// <summary>Everything on record about a gene. forAlien = whose genome it was opened from (-1 = the codex).</summary>
        public void OpenGeneInfo(string geneId, int forAlien = -1)
        {
            var g = GeneData.Get(geneId);
            if (g == null || G == null) return;
            OpenDialog("gene", () =>
            {
                var body = V.Box(null);
                body.Add(V.Row("row", Kit.GeneChip(g), V.Spacer(), V.Text(GeneData.SlotNames[g.slot].ToUpperInvariant() + " SLOT", "t-cap")).St(new Style().Margin(0, 0, 0, 8)));
                if (g.pro != "") body.Add(V.Row(null, Kit.Icon("up", 18, Theme.Good).St(new Style().Margin(0, 3, 8, 0)), Kit.Para(g.pro)).St(new Style().Margin(0, 2)));
                if (g.con != "") body.Add(V.Row(null, Kit.Icon("down", 18, Theme.Bad).St(new Style().Margin(0, 3, 8, 0)), Kit.Para(g.con, "t-body c-dim")).St(new Style().Margin(0, 2)));
                var effects = V.Row(null).St(new Style().Wrap().Margin(0, 8, 0, 0));
                foreach (var kv in g.mods)
                {
                    bool good = (kv.Value > 0) != (kv.Key == "food" || kv.Key == "contain" || kv.Key == "instab");
                    effects.Add(Kit.Tag(ModText(kv.Key, kv.Value), good ? Theme.Good : Theme.Bad, good ? "up" : "down").Key(kv.Key).St(new Style().Margin(0, 0, 6, 6)));
                }
                if (effects.kids != null) body.Add(effects);
                var ab = AbilityData.Get(g.ability);
                if (ab != null) body.Add(Kit.Blocker("Grants the ability " + ab.name + ": " + ab.desc).St(new Style().Margin(0, 6, 0, 0)));
                body.Add(Kit.Divider());
                body.Add(Kit.KeyVal("Dominance", g.dom >= 3 ? "Strong: usually the one that shows" : g.dom == 2 ? "Middling" : "Recessive: hides behind stronger genes"));
                int seen; G.S.codex.genes.TryGetValue(g.id, out seen);
                body.Add(Kit.KeyVal("Times recorded", seen.ToString(CultureInfo.InvariantCulture)));
                body.Add(Kit.KeyVal("In the facility now", G.GeneOwned(g.id) ? "Yes" : "No"));
                // catalysts already seen to produce it
                var sources = new List<string>();
                for (int i = 0; i < GeneData.Catalysts.Count; i++)
                    if (G.S.codex.outcomes.ContainsKey(GeneData.Catalysts[i].id + ">" + g.id)) sources.Add(GeneData.Catalysts[i].name);
                body.Add(Kit.KeyVal("Known to come from", sources.Count > 0 ? string.Join(", ", sources.ToArray()) : "nothing on record"));
                // synergies it belongs to that have been found
                for (int i = 0; i < GeneData.Synergies.Count; i++)
                {
                    var syn = GeneData.Synergies[i];
                    if (Array.IndexOf(syn.genes, g.id) < 0) continue;
                    bool found = G.S.codex.synergies.ContainsKey(syn.id);
                    body.Add(Kit.Blocker(found ? "Part of the " + syn.name + " synergy." : "Part of a synergy nobody has found yet."));
                }
                var d = Kit.Dialog(g.name, body, Kit.Primary("btn.gene.ok", "Filed", () => CloseModal("gene")));
                d.St(new Style().W(Math.Min(600, CanvasWidth - 80)));
                return d;
            });
        }

        // ---- ROLE & GEAR

        VNode DossierRole(Alien a)
        {
            var body = V.Box(null);
            string aref = Game.Ref(a);
            int aid = a.id;
            var role = SpeciesData.Role(a.role);
            body.Add(Kit.Section("Role", V.Text(a.skillPts > 0 ? Fmt.Plural(a.skillPts, "skill point") + " to spend" : "No skill points", "t-bold").St(new Style().Color(a.skillPts > 0 ? Theme.Hazard : Theme.Dim))));
            body.Add(V.Row("row",
                V.Box(null,
                    V.Text(role != null ? role.name : "No role", "t-h3 t-wrap"),
                    V.Text(role != null ? role.desc : "It has not been told what it is for.", "t-sm c-dim t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0).Margin(0, 0, 10, 0)),
                Kit.Secondary("btn.spec.role", "Retrain", () => PickRole(aid), "swap", a.busy != "" ? a.name + " is busy." : null)));
            if (role != null)
                for (int i = 0; i < role.skills.Count; i++)
                {
                    var sk = role.skills[i];
                    string sid = sk.id;
                    bool learnt = a.skills.Contains(sk.id);
                    string why = learnt ? null : G.AlienSkillBlocker(a, sk.id);
                    VNode trailing = learnt
                        ? Kit.Tag("Learnt", Theme.Good, "check").St(new Style().Self(Align.Center))
                        : Kit.Btn("btn.spec.skill." + sk.id, "Learn", () => { if (G.LearnAlienSkill(a, sid)) Toast(a.name + " has learnt " + sk.name + ".", "good"); }, "primary", null, why).St(new Style().Min(96, 52).Pad(14, 4));
                    body.Add(V.Row("btn-row",
                        V.Box(null, V.Text(i + 1 + "", "t-h3 c-hazard")).St(new Style().Size(40, 40).Center().Radius(20).Bg(Theme.Bg0).Border(2, learnt ? Theme.Good : Theme.Line)),
                        V.Box(null, V.Text(sk.name, "t-bold t-wrap"), V.Text(sk.desc, "t-sm c-dim t-wrap")).St(new Style().Grow(1).Shrink(1).Basis(0).Margin(12, 0, 10, 0)),
                        trailing).Key("sk" + sk.id).St(new Style().Margin(0, 3)));
                }
            body.Add(Kit.Dim("Retraining refunds spent points and costs " + Game.CostText(G.RoleChangeCost(a)) + "."));

            // gear
            body.Add(Kit.Section("Specimen gear"));
            var gear = G.ItemById(a.gear);
            var gdef = gear != null ? ItemData.Get(gear.def) : null;
            if (gear != null && gdef != null)
            {
                int gid = gear.id;
                body.Add(V.Row("btn-row",
                    Kit.Icon("shield", 34, Theme.Rarity(gear.rarity)).St(new Style().Margin(4, 0, 12, 0)),
                    V.Box(null,
                        V.Text(G.ItemName(gear), "t-bold t-wrap"),
                        V.Text(gdef.desc, "t-sm c-dim t-wrap"),
                        Kit.RarityTag(gear.rarity, true).St(new Style().Margin(0, 4, 0, 0))).St(new Style().Grow(1).Shrink(1).Basis(0).Margin(0, 0, 10, 0)),
                    Kit.IconBtn("btn.spec.gear.off", "close", () => { G.Unequip(gid); Toast("Removed. " + a.name + " looks relieved.", "info"); }, 0, null, a.busy.StartsWith("exp") ? "It is out in the wasteland, wearing it." : null, true, Theme.Dim)).St(new Style().Margin(0, 3)));
            }
            else body.Add(Kit.Dim("Nothing fitted. The Workshop makes collars, harnesses and other things specimens resent."));
            body.Add(Kit.Secondary("btn.spec.gear", gear != null ? "Swap Gear" : "Fit Gear", () => PickGear(aid), "shield").St(new Style().Margin(0, 8, 0, 0).Self(Align.Start)));

            // manuals
            body.Add(Kit.Section("Training"));
            string mWhy = G.ManualBlocker(aref);
            body.Add(V.Row("row",
                Kit.Grow(Kit.Para("A Training Manual is worth " + G.ManualXp(a.level) + " XP to " + a.name + ". " + G.Stock("manual") + " in stock.", "t-sm c-dim")),
                Kit.Secondary("btn.spec.manual", "Read It A Manual", () => { G.UseManual(aref); }, "report", mWhy).St(new Style().Margin(10, 0, 0, 0))));
            body.Add(Kit.Gap(8));
            return body;
        }

        void PickRole(int alienId)
        {
            var a = G.AlienById(alienId);
            if (a == null) return;
            var items = new List<PickItem>();
            for (int i = 0; i < SpeciesData.Roles.Count; i++)
            {
                var r = SpeciesData.Roles[i];
                items.Add(new PickItem { id = r.id, title = r.name, subtitle = r.desc, icon = "star", selected = r.id == a.role, off = r.id == a.role ? null : G.RoleChangeBlocker(a, r.id) });
            }
            PickOption("Retrain " + a.name, "Costs " + Game.CostText(G.RoleChangeCost(a)) + ". Learnt skills are forgotten and their points handed back.", items, id =>
            {
                var al = G.AlienById(alienId);
                if (al == null || id == al.role) return;
                var role = SpeciesData.Role(id);
                Confirm("Retrain As " + role.name + "?", al.name + " will forget its current skills (points refunded) and take up a new career. Cost: " + Game.CostText(G.RoleChangeCost(al)) + ".", "Retrain",
                    () => { if (G.ChangeRole(al, id)) Toast(al.name + " is now a " + role.name + ". It has asked about the pension.", "good"); });
            });
        }

        void PickGear(int alienId)
        {
            var a = G.AlienById(alienId);
            if (a == null) return;
            string aref = Game.Ref(a);
            var items = new List<PickItem>();
            for (int i = 0; i < G.S.items.Count; i++)
            {
                var it = G.S.items[i];
                var def = ItemData.Get(it.def);
                if (def == null || def.slot != "gear" || it.id == a.gear) continue;
                string owner = it.owner != "" ? "Worn by " + G.UnitName(it.owner) + ". " : "";
                items.Add(new PickItem
                {
                    id = it.id.ToString(CultureInfo.InvariantCulture), title = G.ItemName(it), subtitle = owner + def.desc,
                    leading = Kit.Icon("shield", 40, Theme.Rarity(it.rarity)), trailing = Kit.RarityTag(it.rarity, true).St(new Style().Self(Align.Center)),
                    off = G.EquipBlocker(aref, it)
                });
            }
            PickOption("Fit Gear To " + a.name, "Specimens wear specimen gear. One piece each; they will not share.", items, id =>
            {
                int iid;
                if (int.TryParse(id, out iid) && G.Equip(aref, iid)) Toast("Fitted. " + a.name + " is tolerating it.", "good");
            }, "No Spare Gear", "The cupboard marked SPECIMEN GEAR contains one sock. Craft something in the Workshop.");
        }

        // ---- HOUSING

        VNode DossierCare(Alien a)
        {
            var S = G.S;
            var body = V.Box(null);
            string aref = Game.Ref(a);
            int aid = a.id;

            body.Add(Kit.Section("Home cell"));
            body.Add(Kit.Dim("Where it sleeps. A room holds when its security beats the combined difficulty of everything inside; " + a.name + " counts for " + Math.Round(G.ContainDifficulty(a)) + "."));
            int n = 0;
            for (int i = 0; i < S.facility.rooms.Count; i++)
            {
                var room = S.facility.rooms[i];
                var def = RoomData.Get(room.def);
                if (def == null || def.func != "contain") continue;
                n++;
                bool here = a.room == room.id;
                string why = here ? null : G.MoveAlienBlocker(a, room);
                string status = room.state == "building" ? "Building" : G.ContainStatus(room);
                Col c = status == "Secure" ? Theme.Good : status == "Restless" ? Theme.Hazard : status == "Building" ? Theme.Dim : Theme.Bad;
                int count = G.ContainCountOf(room), cap = G.ContainCapOf(room);
                var rr = room;
                body.Add(Kit.ListRow("spec.home." + room.id, Kit.Icon(here ? "check" : "home", 32, here ? Theme.Hazard : Theme.Dim),
                    def.name + " " + n + (here ? "  (current)" : ""),
                    count + "/" + cap + " housed  ·  security " + Math.Round(G.ContainSecurity(room)) + " against a load of " + Math.Round(G.ContainLoad(room)) + (count >= cap && !here ? "  ·  full: moving in will crowd it" : ""),
                    Kit.Tag(status, c, status == "Secure" ? "check" : "warn").St(new Style().Self(Align.Center)),
                    () => { if (!here && G.MoveAlien(a, rr.id)) Toast(a.name + " has been rehoused. It took the good pillow.", "good"); }, here, why));
            }
            if (n == 0) body.Add(Kit.Blocker("No containment room exists. It is currently living in a corridor and judging everyone."));

            body.Add(Kit.Section("Work posting"));
            var work = a.work >= 0 ? G.RoomById(a.work) : null;
            body.Add(V.Row("row",
                Kit.Grow(Kit.Para(work != null ? "Helping in " + Game.RoomTitle(work) + ". A posted specimen adds to the room's staffing and earns a trickle of experience."
                    : "Not posted. A specimen can lend a claw in any staffed room: it adds to the staffing and earns a trickle of experience.", "t-sm c-dim")),
                work != null ? Kit.Ghost("btn.spec.unpost", "Stand Down", () => { G.PostAlien(aid, -1); Toast(a.name + " is off duty.", "info"); }).St(new Style().Margin(10, 0, 0, 0)) : null,
                Kit.Secondary("btn.spec.post", work != null ? "Repost" : "Post To A Room", () => PickPosting(aid), "home").St(new Style().Margin(10, 0, 0, 0))));

            body.Add(Kit.Section("Care"));
            string treatWhy = G.TreatSnackBlocker(a);
            body.Add(V.Row("row",
                Kit.Grow(Kit.Para("A Suspicious Treat lifts its mood a great deal and lures a loose specimen straight home. " + G.Stock("treat") + " in stock.", "t-sm c-dim")),
                Kit.Secondary("btn.spec.treat", "Give Treat", () => { if (G.GiveTreat(a)) Toast(a.name + " ate it, the wrapper and the hand's sleeve.", "good"); }, "heart", treatWhy).St(new Style().Margin(10, 0, 0, 0))).St(new Style().Margin(0, 0, 0, 8)));
            if (a.injuredUntil > G.Now)
            {
                string healWhy = G.TreatBlocker(aref);
                body.Add(V.Row("row",
                    V.Box(null,
                        V.Row("row", V.Text("Injured. Back on its feet in ", "t-sm c-dim"), Kit.Timer((a.injuredUntil - G.Now) / 1000.0)),
                        Kit.CostRow(G, G.TreatCost(aref)).St(new Style().Margin(0, 4, 0, 0))).St(new Style().Grow(1).Shrink(1).Basis(0)),
                    Kit.Secondary("btn.spec.heal", "Treat: Halve The Wait", () => { G.Treat(aref); }, "medicine", healWhy).St(new Style().Margin(10, 0, 0, 0))));
            }

            body.Add(Kit.Section("Release"));
            string relWhy = G.ReleaseBlocker(a);
            body.Add(V.Row("row",
                Kit.Grow(Kit.Para("Returns it to the wasteland with a packed lunch. The facility keeps a sample: " + G.ReleaseDna(a) + " Alien DNA. This cannot be undone.", "t-sm c-dim")),
                Kit.Danger("btn.spec.release", "Release", () =>
                    Confirm("Release " + a.name + "?", a.name + " leaves for good, with its genes, its gear left behind and a packed lunch. You receive " + G.ReleaseDna(a) + " Alien DNA.", "Release It", () =>
                    {
                        string name = a.name; int dna = G.ReleaseDna(a);
                        if (G.ReleaseAlien(a)) { specSel = -1; Toast(name + " has been released. +" + dna + " Alien DNA. It did not look back.", "info"); }
                    }, true), "trash", relWhy).St(new Style().Margin(10, 0, 0, 0))));
            body.Add(Kit.Gap(8));
            return body;
        }

        void PickPosting(int alienId)
        {
            var a = G.AlienById(alienId);
            if (a == null) return;
            var items = new List<PickItem>();
            for (int i = 0; i < G.S.facility.rooms.Count; i++)
            {
                var room = G.S.facility.rooms[i];
                var def = RoomData.Get(room.def);
                if (def == null || G.SlotsOf(room) <= 0 || room.id == a.work) continue;
                items.Add(new PickItem
                {
                    id = room.id.ToString(CultureInfo.InvariantCulture), title = Game.RoomTitle(room),
                    subtitle = room.staff.Count + "/" + G.SlotsOf(room) + " staff  ·  " + room.guests.Count + "/2 helpers", icon = "home", off = G.PostAlienBlocker(a, room)
                });
            }
            PickOption("Post " + a.name, "It will help wherever it is put. Enthusiasm varies.", items, id =>
            {
                int rid;
                if (!int.TryParse(id, out rid)) return;
                bool ok = G.PostAlien(alienId, rid);
                Toast(ok ? a.name + " now helps in " + Game.RoomTitle(G.RoomById(rid)) + "." : "That did not take. The room may be full.", ok ? "good" : "bad");
            }, "Nowhere To Post It", "No room has posts to help with. Build something that needs staff.");
        }

        // ---- HISTORY

        VNode DossierHistory(Alien a)
        {
            var body = V.Box(null);
            body.Add(Kit.Section("Lineage"));
            string origin = a.origin == "bred" ? "Hatched in the Breeding Chamber" : a.origin == "" ? "Origin not recorded" : "Acquired from " + a.origin;
            var facts = V.Box("panel-inset",
                Kit.KeyVal("Origin", origin),
                Kit.KeyVal("On file since", "Day " + a.foundDay),
                Kit.KeyVal("Generation", a.generation.ToString(CultureInfo.InvariantCulture)),
                Kit.KeyVal("Mutations undergone", a.mutations.ToString(CultureInfo.InvariantCulture)));
            body.Add(facts);
            if (a.parentA >= 0 || a.parentB >= 0)
            {
                var parents = V.Row(null).St(new Style().Margin(0, 8, 0, 0).Wrap());
                int[] ids = { a.parentA, a.parentB };
                for (int i = 0; i < 2; i++)
                {
                    var par = G.AlienById(ids[i]);
                    int pid = ids[i];
                    if (par != null) parents.Add(Kit.SpecimenTile(G, par, "spec.parent." + i, () => OpenSpecimen(pid), false, null, 164, "Parent").Key("par" + i));
                    else parents.Add(V.Box("card", Kit.Icon("aliens", 56, Theme.Faint).St(new Style().Self(Align.Center)), V.Text("Parent no longer on file", "t-sm c-dim t-center t-wrap")).Key("par" + i).St(new Style().W(164).Margin(0, 0, 8, 8).J(Justify.Center).Min(null, 150)));
                }
                body.Add(parents);
            }
            body.Add(Kit.Section("Service record"));
            body.Add(V.Row(null,
                Kit.StatBox("Battles", a.battles.ToString(CultureInfo.InvariantCulture)), Kit.StatBox("Knock-outs", a.kills.ToString(CultureInfo.InvariantCulture)),
                Kit.StatBox("Expeditions", a.expeditions.ToString(CultureInfo.InvariantCulture)), Kit.StatBox("Escapes", a.escapes.ToString(CultureInfo.InvariantCulture), a.escapes > 0 ? Theme.Bad : (Col?)null)).St(new Style().Wrap().Margin(0, 0, -6, 0)));
            body.Add(Kit.Section("Memories"));
            if (a.memories.Count == 0)
                body.Add(Kit.Dim("Nothing of note has happened to it yet. It is working on that."));
            else
            {
                var page = V.Box("paper").St(new Style().Pad(16, 12));
                for (int i = a.memories.Count - 1; i >= 0; i--)
                    page.Add(V.Text(a.memories[i], "t-type-sm c-ink t-wrap").Key("m" + i).St(new Style().Margin(0, 2)));
                body.Add(page);
            }
            body.Add(Kit.Gap(8));
            return body;
        }
    }
}
