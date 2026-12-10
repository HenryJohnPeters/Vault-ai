using System;
using System.Collections.Generic;
using Area69.Art;

namespace Area69.UI
{
    /// <summary>
    /// Staff. The roster (tiles, sort, filter, beds, the queue at the blast door) and, one level down, a personnel
    /// file per person: profile, career (specialisation and skills), equipment, training and history.
    /// Every cost, blocker and outcome is asked of the Game; this file only arranges the answers.
    /// </summary>
    public sealed partial class UiApp
    {
        string peopleSort = "level";        // level | name | morale | post
        string peopleFilter = "all";        // all | todo | idle | away | hurt
        string dossierTab = "profile";      // profile | career | kit | training | history
        string renameDraft = "";

        static Style Ps() { return new Style(); }

        static readonly string[] peopleFilters = { "all", "todo", "idle", "away", "hurt" };
        static readonly string[] peopleSorts = { "level", "name", "morale", "post" };
        static readonly string[] peopleSortNames = { "Level", "Name", "Morale", "Post" };

        // ------------------------------------------------------------------ navigation shared by the staff screens

        /// <summary>Puts a screen on the stack even when it is already showing (roster → file), so Back returns to the list.</summary>
        void PushScreen(string id, string arg)
        {
            string why = ScreenLocked(id);
            if (why != null) { Toast(why, "bad"); return; }
            stack.Add(new NavEntry { id = id, arg = arg });
            OnNavigated();
        }

        /// <summary>Opens somebody's personnel file ("h3") or a robot's unit record ("r7") from anywhere.</summary>
        public void OpenUnitFile(string unitRef)
        {
            if (G == null || unitRef == null) return;
            if (G.HumanRef(unitRef) != null) PushScreen("people", unitRef);
            else if (G.RobotRef(unitRef) != null) PushScreen("robots", unitRef);
            else if (G.AlienRef(unitRef) != null) OpenSpecimen(G.AlienRef(unitRef).id);   // the specimens screen takes a bare id, not "a5"
        }

        /// <summary>One running job as a card: what it is, how far along, and the optional advert trim when the Game allows it.</summary>
        VNode JobSlotCard(Job j, string title, VNode leading, Col colour)
        {
            string jid = j.id.ToString();
            var text = V.Box(null,
                Kit.Cut(title, "t-bold").St(Ps().Grow(0).Basis(Theme.Fs(24))),
                Kit.JobBar(G, j, colour, 20).St(Ps().Margin(0, 4, 0, 0))).St(Ps().Grow(1).Shrink(1).Basis(0));
            var row = V.Row("row").St(Ps().Grow(1).Shrink(1).Basis(0));
            if (leading != null) row.Add(leading.St(Ps().Margin(0, 0, 10, 0)));
            row.Add(text);
            var card = V.Row("panel-inset", row).Key("job." + j.id).St(Ps().Al(Align.Center).Pad(10, 8));
            if (RewardedOff("trim", jid) == null)
                card.Add(Kit.IconBtn("btn.trim." + j.id, "ad", () => OfferRewarded("trim", jid)).St(Ps().Margin(10, 0, 0, 0)));
            return card;
        }

        /// <summary>An unoccupied slot in a row of job cards.</summary>
        static VNode FreeSlotCard(string key, string text)
        {
            return V.Row("panel-inset",
                Kit.Icon("plus", 22, Theme.Faint).St(Ps().Margin(0, 0, 10, 0)),
                Kit.Cut(text, "t-sm c-faint")).Key(key).St(Ps().Al(Align.Center).Pad(10, 8).Min(null, 68));
        }

        static List<Job> JobsOfKind(Game g, string kind)
        {
            var l = new List<Job>();
            for (int i = 0; i < g.S.jobs.Count; i++) if (g.S.jobs[i].kind == kind) l.Add(g.S.jobs[i]);
            return l;
        }

        static VNode HeaderChip(string icon, string text, Col? colour = null)
        {
            return V.Row("chip",
                Kit.Icon(icon, 22, colour ?? Theme.Dim).St(Ps().Margin(0, 0, 6, 0)),
                V.Text(text, "t-num")).St(Ps().Margin(6, 0, 0, 0));
        }

        // ------------------------------------------------------------------ the roster

        VNode PeopleScreen()
        {
            var file = G.HumanRef(Arg);
            if (file != null) return DossierScreen(file);

            var S = G.S;
            int cap = G.PopCap();
            float rightW = CanvasWidth >= 1500 ? 400 : 364;
            float leftW = CanvasWidth - SafeLeft - SafeRight - Theme.Pad * 2 - rightW - 16;

            // ---- counts for the filter tabs
            int nTodo = 0, nIdle = 0, nAway = 0, nHurt = 0;
            for (int i = 0; i < S.humans.Count; i++)
            {
                var h = S.humans[i];
                if (StaffNeedsAttention(h)) nTodo++;
                if (h.injuredUntil > G.Now) nHurt++;
                else if (h.busy != "") nAway++;
                else if (h.room < 0) nIdle++;
            }
            string[] labels = { "All " + S.humans.Count, "To Do " + nTodo, "Idle " + nIdle, "Away " + nAway, "Hurt " + nHurt };

            // ---- who to show, in what order
            var list = new List<Human>();
            for (int i = 0; i < S.humans.Count; i++) if (StaffMatches(S.humans[i], peopleFilter)) list.Add(S.humans[i]);
            list.Sort(StaffCompare);

            int sortIdx = Math.Max(0, Array.IndexOf(peopleSorts, peopleSort));
            var toolbar = V.Row("row",
                Kit.Tabs("tab.people", peopleFilters, labels, peopleFilter, v => peopleFilter = v).St(Ps().Grow(1).Shrink(1).Basis(0)),
                Kit.Secondary("btn.people.sort", "Sort: " + peopleSortNames[sortIdx], () => { peopleSort = peopleSorts[(sortIdx + 1) % peopleSorts.Length]; }, "swap").St(Ps().Margin(10, 0, 0, 0).W(190).Pad(10, 4)))
                .St(Ps().Margin(0, 0, 0, 10));

            VNode content;
            if (list.Count == 0)
            {
                content = V.Box(null, V.Spacer(), StaffEmpty(peopleFilter, S.humans.Count), V.Spacer()).St(Ps().Grow(1).Shrink(1).Basis(0));
            }
            else
            {
                int cols = Math.Max(2, (int)Math.Floor((leftW + 8) / 276f));
                float tileW = (float)Math.Floor((leftW - 2) / cols) - 8;
                var grid = V.Row(null).St(Ps().Wrap());
                for (int i = 0; i < list.Count; i++) grid.Add(StaffTile(list[i], tileW));
                // room at the bottom so the last row clears DAVE and the orientation strip
                content = Kit.ScrollY("people.grid." + peopleFilter, grid, V.Gap(8, G.TutorialDone ? 8 : 84));
            }
            var left = V.Box(null, toolbar, content);

            // ---- right: the blast door
            var door = V.Box("panel").St(Ps().Pad(14, 10, 14, 12));
            door.Add(V.Row("row",
                Kit.Cut("AT THE BLAST DOOR", "t-cap c-hazard"),
                V.Text(S.applicants.Count + " / " + Game.MaxApplicants, "t-num")).St(Ps().Min(null, 28)));
            door.Add(V.Box(null).St(Ps().H(2).Bg(Theme.LineSoft).Margin(0, 6, 0, 8)));
            string bedWhy = G.AcceptBlocker();
            var doorList = V.Box(null);
            if (S.applicants.Count == 0)
            {
                doorList.Add(Kit.Empty("people", "Nobody Is Knocking",
                    G.TutorialDone ? "Word of the facilities has clearly got out. Survivors turn up in their own time, usually at lunch."
                                   : "DAVE is keeping the door shut until orientation is over. He says it is for your benefit."));
            }
            else
            {
                for (int i = 0; i < S.applicants.Count; i++) doorList.Add(ApplicantRow(S.applicants[i]));
                if (bedWhy != null) doorList.Add(Kit.Blocker(bedWhy));
                else if (S.applicants.Count >= Game.MaxApplicants) doorList.Add(Kit.Dim("The queue is full. Nobody else will knock until somebody is let in or sent away.").St(Ps().Margin(0, 6, 0, 0)));
            }
            door.Add(Kit.ScrollY("people.door", doorList));
            door.Add(V.Box(null).St(Ps().H(2).Bg(Theme.LineSoft).Margin(0, 8, 0, 8)));
            door.Add(Kit.WideBtn("btn.people.auto", "Post Idle Staff", () =>
            {
                int n = G.AutoAssign();
                Toast(n > 0 ? Fmt.Plural(n, "person", "people") + " sent to where they are least useless." : "Nobody idle to post. Everyone already looks busy.", n > 0 ? "good" : "info");
            }, "secondary", "people", nIdle == 0 ? "Nobody is idle. It will not last." : null));

            string mtone; string mood = Kit.MoodWord(G.FacilityMorale(), out mtone);
            return Kit.Screen("Staff", S.humans.Count + " on the payroll  ·  mood: " + mood.ToLowerInvariant(),
                Kit.Split(left, door, rightW),
                HeaderChip("heart", Fmt.Num(Math.Round(G.FacilityMorale())) + "%", Kit.MoraleColour(G.FacilityMorale())),
                HeaderChip("people", S.humans.Count + " / " + cap + " beds", S.humans.Count >= cap ? Theme.Hazard : Theme.Dim));
        }

        bool StaffCanLearn(Human h)
        {
            var cls = HumanData.Class(h.cls);
            if (cls == null || h.skillPts <= 0) return false;
            for (int i = 0; i < cls.skills.Count; i++) if (G.SkillBlocker(h, cls.skills[i].id) == null) return true;
            return false;
        }

        bool StaffNeedsAttention(Human h) { return G.CanChooseClass(h) || StaffCanLearn(h); }

        bool StaffMatches(Human h, string filter)
        {
            switch (filter)
            {
                case "todo": return StaffNeedsAttention(h);
                case "hurt": return h.injuredUntil > G.Now;
                case "away": return h.injuredUntil <= G.Now && h.busy != "";
                case "idle": return h.injuredUntil <= G.Now && h.busy == "" && h.room < 0;
                default: return true;
            }
        }

        int StaffCompare(Human a, Human b)
        {
            if (a.favourite != b.favourite) return a.favourite ? -1 : 1;
            int c = 0;
            switch (peopleSort)
            {
                case "name": c = string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase); break;
                case "morale": c = a.morale.CompareTo(b.morale); break;
                case "post":
                {
                    string ta, tb;
                    string sa = Kit.UnitStatus(G, Game.Ref(a), out ta), sb = Kit.UnitStatus(G, Game.Ref(b), out tb);
                    c = string.Compare(sa, sb, StringComparison.OrdinalIgnoreCase);
                    break;
                }
                default: c = b.level.CompareTo(a.level); if (c == 0) c = b.xp.CompareTo(a.xp); break;
            }
            return c != 0 ? c : a.id.CompareTo(b.id);
        }

        static VNode StaffEmpty(string filter, int total)
        {
            switch (filter)
            {
                case "todo": return Kit.Empty("check", "No Paperwork Outstanding", "Nobody is waiting on a promotion or a skill point. Enjoy it. It is statistically brief.");
                case "idle": return Kit.Empty("people", "Nobody Is Idle", "Every member of staff is at a post, away, or hiding convincingly.");
                case "away": return Kit.Empty("map", "Everyone Is Home", "No expeditions, no courses, no surgery. The canteen queue is terrible.");
                case "hurt": return Kit.Empty("heart", "No Injuries", "The accident book is blank. Somebody has clearly lost the accident book.");
                default: return Kit.Empty("people", "No Staff", total == 0 ? "The facility is empty. DAVE describes this as 'peak efficiency'." : "Nobody matches that filter.");
            }
        }

        VNode StaffTile(Human h, float w)
        {
            string r = Game.Ref(h);
            string tone; string status = Kit.UnitStatus(G, r, out tone);
            bool todo = StaffNeedsAttention(h);
            var cls = HumanData.Class(h.cls);
            Col mc = Kit.MoraleColour(h.morale);
            var pic = V.Box(null,
                Kit.Portrait(G, r, 84, 92).St(Ps().Self(Align.Center)),
                V.Row("badge badge-hazard", V.Text("L" + h.level)).Key("lv" + h.level).St(Ps().Abs(0, 0, null, null)),
                Game.IsKeith(h) ? V.Text("KEITH", "t-cap t-center").St(Ps().Abs(0, null, 0, 0).Bg(Theme.Bad).Color(Col.White).Pad(4, 1).Font(FontId.Bold, Theme.Fs(12))) : null)
                .St(Ps().Size(84, 92).Bg(Theme.Bg0).Radius(8).Clip());
            var text = V.Box(null,
                V.Row(null,
                    Kit.Cut(h.name, "t-bold"),
                    h.favourite ? Kit.Icon("star", 18, Theme.Hazard).St(Ps().Margin(4, 0, 0, 0)) : null).St(Ps().Al(Align.Center)),
                Kit.Cut(cls != null ? cls.name : "No job title yet", "t-sm").St(Ps().Grow(0).Basis(Theme.Fs(22)).Color(cls != null ? Theme.Cyan : Theme.Faint)),
                V.Row(null,
                    tone == "info" ? null : Kit.Icon(Theme.ToneIcon(tone), 14, Theme.Tone(tone)).St(Ps().Margin(0, 0, 4, 0)),
                    Kit.Cut(status, "t-sm").St(Ps().Color(tone == "info" ? Theme.Dim : Theme.Tone(tone)))).St(Ps().Al(Align.Center).Min(null, Theme.Fs(22))),
                V.Spacer(),
                V.Row("row",
                    Kit.Icon("heart", 14, mc).St(Ps().Margin(0, 0, 5, 0)),
                    Kit.Bar(h.morale / 100f, mc, null, 8).St(Ps().Grow(1).Shrink(1).Basis(0)),
                    todo ? V.Row(null,
                        Kit.Icon("up", 14, Theme.HazardInk).St(Ps().Margin(0, 0, 3, 0)),
                        V.Text(G.CanChooseClass(h) ? "PROMOTE" : "SKILL", "t-cap").St(Ps().Color(Theme.HazardInk).Font(FontId.Bold, Theme.Fs(12))))
                        .St(Ps().Bg(Theme.Hazard).Pad(6, 1).Radius(4).Al(Align.Center).Margin(8, 0, 0, 0)) : null))
                .St(Ps().Grow(1).Shrink(1).Basis(0).Margin(10, 0, 0, 0));
            var tile = V.Button("card", () => PushScreen("people", r), V.Row(null, pic, text).St(Ps().Al(Align.Stretch))).Id("person." + h.id);
            tile.St(Ps().W(w).Pad(8).Margin(0, 0, 8, 8));
            return tile;
        }

        // ------------------------------------------------------------------ applicants

        VNode ApplicantRow(Human a)
        {
            int best = 0;
            for (int i = 1; i < 8; i++) if (a.attrs[i] > a.attrs[best]) best = i;
            int id = a.id;
            var row = Kit.ListRow("applicant." + a.id,
                V.Box(null, Kit.HumanPic(a, 56, 56)).St(Ps().Size(56, 56).Bg(Theme.Bg0).Radius(8).Clip()),
                a.name, "Former " + a.job,
                V.Row("row",
                    V.Text(HumanData.AttrShort[best] + " " + a.attrs[best], "t-cap c-cyan").St(Ps().Margin(0, 0, 6, 0)),
                    Kit.Icon("right", 22, Theme.Dim)),
                () => OpenSheet("applicant", () => ApplicantSheet(id)));
            return row;
        }

        Human ApplicantById(int id)
        {
            for (int i = 0; i < G.S.applicants.Count; i++) if (G.S.applicants[i].id == id) return G.S.applicants[i];
            return null;
        }

        VNode ApplicantSheet(int id)
        {
            var a = G != null ? ApplicantById(id) : null;
            if (a == null) return null;
            var page = V.Box(null);
            page.Add(V.Row(null,
                V.Box(null, Kit.HumanPic(a, 124, 140)).St(Ps().Size(124, 140).Bg(Theme.PaperDark).Border(2, Theme.PaperLine).Clip()),
                V.Box(null,
                    V.Text(a.name, "t-type t-wrap").St(Ps().Font(FontId.Typewriter, Theme.Fs(22))),
                    Kit.PaperFact("Formerly", a.job),
                    Kit.PaperFact("Age", a.age.ToString()),
                    Kit.PaperFact("Wants to", AmbitionText(a)),
                    Kit.PaperFact("Fears", FearText(a))).St(Ps().Grow(1).Shrink(1).Basis(0).Margin(14, 0, 0, 0))));
            page.Add(Kit.PaperRule());
            page.Add(V.Text("ATTRIBUTES", "t-type-sm c-inkdim"));
            var grid = V.Row(null).St(Ps().Wrap().Margin(0, 4, 0, 0));
            for (int i = 0; i < 8; i++)
                grid.Add(V.Row("row",
                    V.Text(HumanData.AttrShort[i], "t-type-sm c-inkdim").St(Ps().W(44)),
                    Kit.Bar(a.attrs[i] / 12f, Theme.Ink, null, 10).St(Ps().Grow(1).Shrink(1).Basis(0).Bg(Theme.PaperDark).Border(2, Theme.PaperLine)),
                    V.Text(a.attrs[i].ToString(), "t-type c-ink t-right").St(Ps().W(30))).Key("at" + i).St(Ps().WPct(50).Pad(0, 2, 10, 2)));
            page.Add(grid);
            page.Add(Kit.PaperRule());
            page.Add(V.Text("DISTINGUISHING FEATURES", "t-type-sm c-inkdim"));
            for (int i = 0; i < a.traits.Count; i++)
            {
                var t = HumanData.Trait(a.traits[i]);
                if (t == null) continue;
                page.Add(V.Box(null,
                    V.Text(t.name, "t-type c-ink t-wrap"),
                    V.Text(t.desc, "t-type-sm c-inkdim t-wrap")).Key("tr" + t.id).St(Ps().Margin(0, 5, 0, 0)));
            }
            if (a.traits.Count == 0) page.Add(V.Text("None observed. The interviewer found this unsettling.", "t-type-sm c-inkdim t-wrap"));
            var paper = Kit.Paper("Application Form 7-B", page);
            string why = G.AcceptBlocker();
            var body = V.Box(null, paper,
                Kit.Para("DAVE has run a background check. The background no longer exists, so the check came back clean.", "t-sm c-dim").St(Ps().Margin(0, 10, 0, 0)));
            var footer = V.Box(null);
            if (why != null) footer.Add(Kit.Blocker(why).St(Ps().Margin(0, 0, 0, 8)));
            footer.Add(V.Row(null,
                Kit.Grow(Kit.Ghost("btn.applicant.decline", "Turn Away", () =>
                {
                    string name = a.name;
                    G.DeclineApplicant(id);
                    CloseModal("applicant");
                    Toast(Game.First(name) + " has been pointed towards Bunker 12.", "info");
                }, "close")),
                Kit.Gap(10),
                Kit.Grow(Kit.Primary("btn.applicant.accept", "Let Them In", () =>
                {
                    if (G.AcceptApplicant(id)) CloseModal("applicant");
                }, "check", why))));
            return Kit.Sheet(a.name, "Waiting at the blast door", body, footer);
        }

        static string FearText(Human h)
        {
            var f = HumanData.Fear(h.fear);
            return f != null ? f.name : "Nothing on record";
        }

        static string AmbitionText(Human h)
        {
            var a = HumanData.Ambition(h.ambition);
            return a != null ? a.text : "Get through the week";
        }

        // ------------------------------------------------------------------ the personnel file

        VNode DossierScreen(Human h)
        {
            string r = Game.Ref(h);
            var cls = HumanData.Class(h.cls);
            string tone; string status = Kit.UnitStatus(G, r, out tone);
            bool todo = StaffNeedsAttention(h);

            // ---- left: the manila file
            var page = V.Box(null);
            var stamps = V.Box(null).St(Ps().Abs(null, -2, -8, null).Scale(0.82f));
            float nameSize = h.name.Length <= 16 ? 22 : h.name.Length <= 26 ? 19 : 16;
            if (Game.IsKeith(h)) stamps.Add(Kit.Stamp("Keith", "bad", -9).Key("st.keith"));
            else if (h.cloneOf >= 0) stamps.Add(Kit.Stamp("Copy", "ink", -9).Key("st.clone"));
            else if (cls != null) stamps.Add(Kit.Stamp("Qualified", "good", -9).Key("st.cls." + cls.id));
            page.Add(V.Row(null,
                V.Box(null, Kit.Portrait(G, r, 128, 150)).St(Ps().Size(128, 150).Bg(Theme.PaperDark).Border(2, Theme.PaperLine).Clip()),
                V.Box(null,
                    V.Text(h.name, "t-type c-ink t-wrap").St(Ps().Font(FontId.Typewriter, nameSize <= 16 ? nameSize : Theme.Fs(nameSize))),
                    V.Text(cls != null ? cls.name : "Unassigned recruit", "t-type-sm c-inkdim t-wrap").St(Ps().Margin(0, 2, 0, 6)),
                    V.Row("row",
                        V.Text("LEVEL " + h.level, "t-bold").Key("lv" + h.level).Enter(Theme.ReducedMotion ? null : "pop").St(Ps().Bg(Theme.Ink).Color(Theme.Paper).Pad(8, 2).Radius(4).Font(FontId.Bold, Theme.Fs(16))),
                        h.favourite ? Kit.Icon("star", 22, Theme.Ink).St(Ps().Margin(8, 0, 0, 0)) : null))
                    .St(Ps().Grow(1).Shrink(1).Basis(0).Margin(12, 0, 0, 0))));
            page.Add(Kit.XpBar(G, h.level, h.xp, G.B.humanMaxLevel, 20).St(Ps().Margin(0, 10, 0, 6)));
            // the stamp lands across the two short lines (age, joined), where there is nothing to obscure
            page.Add(V.Box(null,
                Kit.PaperFact("Age", h.cloneOf >= 0 ? "Vat-fresh" : h.age.ToString()),
                Kit.PaperFact("Joined", "Day " + h.joinedDay),
                stamps));
            page.Add(Kit.PaperFact("Formerly", h.job));
            page.Add(Kit.PaperFact("Status", status));
            string mtone; string mood = Kit.MoodWord(h.morale, out mtone);
            page.Add(Kit.PaperFact("Mood", mood + " (" + Math.Round(h.morale) + "%)"));
            if (Game.IsKeith(h)) page.Add(Kit.PaperFact("Note", "A constant of the universe. Intelligence will not improve; we have stopped trying."));
            page.Add(Kit.PaperRule());
            page.Add(V.Text("OBSERVATIONS", "t-type-sm c-inkdim"));
            for (int i = 0; i < h.traits.Count; i++)
            {
                var t = HumanData.Trait(h.traits[i]);
                if (t != null) page.Add(V.Text("- " + t.name, "t-type c-ink t-wrap").Key("tr" + t.id).St(Ps().Margin(0, 2, 0, 0)));
            }
            if (h.traits.Count == 0) page.Add(V.Text("- Nothing of note. Suspicious in itself.", "t-type c-ink t-wrap").St(Ps().Margin(0, 2, 0, 0)));
            page.Add(Kit.PaperFact("Fears", FearText(h)).St(Ps().Margin(0, 6, 0, 0)));
            page.Add(Kit.PaperFact("Wants to", AmbitionText(h) + (h.ambitionDone ? " (done)" : "")));
            var file = Kit.Paper("Personnel File No. " + h.id.ToString("0000"), Kit.ScrollY("dossier.file", page));
            bool fav = h.favourite;
            var fileActions = V.Row(null,
                Kit.Grow(Kit.Btn("btn.person.rename", "Rename", () => OpenRenamePerson(h.id), "secondary", "edit").St(Ps().Pad(10, 8))),
                Kit.Gap(8),
                Kit.Grow(Kit.Btn("btn.person.fav", fav ? "Unstar" : Theme.TextScale > 1.05f ? "Star" : "Favourite", () => { G.SetFavourite(r, !fav); }, fav ? "primary" : "secondary", "star").St(Ps().Pad(10, 8)))).St(Ps().Margin(0, 10, 0, 0));
            var left = V.Box(null, file.St(Ps().Grow(1).Shrink(1).Basis(0)), fileActions).St(Ps().W(CanvasWidth >= 1500 ? 380 : 348).Shrink(0).Margin(0, 0, 16, 0));

            // ---- right: tabs
            string[] tabs = { "profile", "career", "kit", "training", "history" };
            int pending = G.CanChooseClass(h) ? 1 : (cls != null ? h.skillPts : 0);
            string[] names = { "Profile", "Career", "Equipment", "Training", "History" };
            string[] flags = { null, todo && pending > 0 ? pending.ToString() : null, null, null, null };
            string[] icons = { "people", "star", "shield", "up", "report" };
            if (Array.IndexOf(tabs, dossierTab) < 0) dossierTab = "profile";
            VNode content;
            switch (dossierTab)
            {
                case "career": content = DossierCareer(h); break;
                case "kit": content = DossierKit(h); break;
                case "training": content = DossierTraining(h); break;
                case "history": content = DossierHistory(h); break;
                default: content = DossierProfile(h); break;
            }
            var right = V.Box(null,
                Kit.FlagTabs("tab.person", tabs, names, dossierTab, v => dossierTab = v, icons, flags),
                V.Box("panel", Kit.ScrollY("dossier." + dossierTab, content, V.Gap(8, G.TutorialDone ? 4 : 80))).St(Ps().Grow(1).Shrink(1).Basis(0).Margin(0, 10, 0, 0).Pad(16, 4, 12, 8)))
                .St(Ps().Grow(1).Shrink(1).Basis(0));

            // ---- previous / next in roster order
            var order = new List<Human>(G.S.humans);
            order.Sort(StaffCompare);
            int at = order.IndexOf(h);
            string prev = order.Count > 1 ? Game.Ref(order[(at - 1 + order.Count) % order.Count]) : null;
            string next = order.Count > 1 ? Game.Ref(order[(at + 1) % order.Count]) : null;
            string alone = order.Count > 1 ? null : "There is nobody else to look at.";
            return Kit.Screen(h.name, G.HumanTitle(h) + "  ·  level " + h.level,
                V.Row(null, left, right).St(Ps().Grow(1).Shrink(1).Basis(0)),
                Kit.IconBtn("btn.person.prev", "left", () => Go("people", prev), 0, null, alone),
                Kit.IconBtn("btn.person.next", "right", () => Go("people", next), 0, null, alone).St(Ps().Margin(8, 0, 0, 0)));
        }

        void OpenRenamePerson(int humanId)
        {
            var who = G.HumanById(humanId);
            if (who == null) return;
            renameDraft = who.name;
            OpenDialog("rename", () =>
            {
                var h = G != null ? G.HumanById(humanId) : null;
                if (h == null) return null;
                string why = G.RenameHumanBlocker(h, renameDraft);
                if (why == null && renameDraft.Trim() == h.name) why = "Type a different name first.";
                return Kit.Dialog("Amend The Record",
                    V.Box(null,
                        Kit.Para("Form 12-C: Change Of Name. The old name is kept on file in case it is needed for blame.", "t-body c-dim").St(Ps().Margin(0, 0, 0, 12)),
                        Input("input.person.name", renameDraft, v => renameDraft = v, h.name, 24),
                        why != null && renameDraft.Trim() != h.name ? Kit.Blocker(why) : null),
                    Kit.Ghost("btn.rename.cancel", "Cancel", () => CloseModal("rename")),
                    Kit.Primary("btn.rename.ok", "File It", () =>
                    {
                        if (G.RenameHuman(h, renameDraft)) { CloseModal("rename"); P.Sfx("ui_stamp"); Toast("The record now says “" + h.name + "”.", "good"); }
                    }, "check", why));
            });
        }

        // ------------------------------------------------------------------ file: profile

        VNode DossierProfile(Human h)
        {
            string r = Game.Ref(h);
            var cls = HumanData.Class(h.cls);
            var stats = G.HumanMods(h);

            // attributes
            var attrs = V.Box(null);
            for (int i = 0; i < 8; i++)
            {
                bool key = cls != null && ((int)cls.a1 == i || (int)cls.a2 == i);
                attrs.Add(V.Row(null,
                    V.Box(null,
                        V.Text(HumanData.AttrShort[i], "t-cap").St(Ps().Color(key ? Theme.Hazard : Theme.Dim)),
                        key ? Kit.Icon("star", 14, Theme.Hazard).St(Ps().Margin(0, 2, 0, 0)) : null).St(Ps().W(46).Al(Align.Start).Margin(0, 3, 0, 0)),
                    V.Box(null,
                        V.Row("row",
                            Kit.Cut(HumanData.AttrNames[i], "t-bold"),
                            V.Text(h.attrs[i].ToString(), "t-num").Key("v" + h.attrs[i]).Enter(Theme.ReducedMotion ? null : "pop").St(Ps().Margin(8, 0, 0, 0))),
                        Kit.Bar(h.attrs[i] / 12f, key ? Theme.Hazard : Theme.Cyan, null, 10).St(Ps().Margin(0, 2, 0, 3)),
                        V.Text(HumanData.AttrDesc[i], "t-wrap c-dim").St(Ps().Font(FontId.Body, Theme.Fs(15)))).St(Ps().Grow(1).Shrink(1).Basis(0)))
                    .Key("attr" + i).St(Ps().Margin(0, 0, 0, 10)));
            }
            var colA = V.Box(null,
                Kit.Section("Attributes", V.Text("max 12", "t-sm c-faint")),
                Kit.Dim("One point arrives by itself every other level. Training courses add more. Nobody gets to choose; this is a bunker."),
                Kit.Gap(8),
                attrs);
            if (h.mentor >= 0 && G.HumanById(h.mentor) != null)
                colA.Add(Kit.Dim("Being mentored by " + G.HumanById(h.mentor).name + ": every attribute counts as half a point higher at work."));

            // condition
            var colB = V.Box(null);
            colB.Add(Kit.Section("Condition"));
            colB.Add(Kit.Meter("heart", "Health", h.hp / 100f, h.hp < 35 ? Theme.Bad : Theme.Good, Math.Round(h.hp) + "%"));
            string mtone; string mood = Kit.MoodWord(h.morale, out mtone);
            colB.Add(Kit.Meter("people", "Morale", h.morale / 100f, Kit.MoraleColour(h.morale), Math.Round(h.morale) + "%"));
            float target = G.MoraleTarget(h);
            colB.Add(Kit.Dim(mood + ". " + (Math.Abs(target - h.morale) < 1.5f ? "Steady." : target > h.morale ? "Improving towards " + Math.Round(target) + "%." : "Sinking towards " + Math.Round(target) + "%.")));
            if (h.injuredUntil > G.Now)
            {
                string why = G.TreatBlocker(r);
                var box = V.Box("panel-inset").St(Ps().Margin(0, 8, 0, 0));
                box.Add(V.Row("row",
                    Kit.StateTag("Injured", "bad").St(Ps().Self(Align.Center)),
                    V.Spacer(),
                    Kit.Timer((h.injuredUntil - G.Now) / 1000.0)));
                box.Add(Kit.Dim("Off duty until the timer runs out. Treatment halves what is left.").St(Ps().Margin(0, 6, 0, 6)));
                box.Add(Kit.CostRow(G, G.TreatCost(r), why));
                box.Add(Kit.WideBtn("btn.person.treat", "Treat", () => { if (G.Treat(r)) Toast(Game.First(h.name) + " has been patched up. Mostly.", "good"); }, "good", "medicine", why).St(Ps().Margin(0, 8, 0, 0)));
                if (RewardedOff("treat", r) == null)
                    box.Add(Kit.WideBtn("btn.person.treat.ad", "Halve It (optional advert)", () => OfferRewarded("treat", r), "secondary", "ad").St(Ps().Margin(0, 8, 0, 0)));
                colB.Add(box);
            }

            // post
            colB.Add(Kit.Section("Post"));
            var room = h.room >= 0 ? G.RoomById(h.room) : null;
            var rdef = room != null ? RoomData.Get(room.def) : null;
            colB.Add(V.Row("row",
                Kit.Icon(rdef != null ? rdef.cat : "people", 28, rdef != null ? Theme.Text : Theme.Faint).St(Ps().Margin(0, 0, 10, 0)),
                V.Box(null,
                    Kit.Cut(room != null ? Game.RoomTitle(room) : "No post", "t-bold").St(Ps().Grow(0).Basis(Theme.Fs(24))),
                    V.Text(rdef != null ? "Runs on " + HumanData.AttrNames[(int)rdef.attr] + " (" + h.attrs[(int)rdef.attr] + ")" : "Standing in a corridor, looking purposeful.", "t-sm c-dim t-wrap"))
                    .St(Ps().Grow(1).Shrink(1).Basis(0))).St(Ps().Margin(0, 0, 0, 8)));
            colB.Add(V.Row(null,
                Kit.Grow(Kit.Btn("btn.person.post", room != null ? "Reassign" : "Assign A Post", () => PickPostFor(h.id), "secondary", "swap", h.busy != "" ? h.name + " is busy." : null).St(Ps().Pad(10, 8))),
                room != null ? Kit.Gap(8) : null,
                room != null ? Kit.Grow(Kit.Ghost("btn.person.unpost", "Stand Down", () => { G.Unassign(h.id); Toast(Game.First(h.name) + " has been stood down.", "info"); }, "close").St(Ps().Pad(10, 8))) : null));

            // character
            colB.Add(Kit.Section("Character"));
            for (int i = 0; i < h.traits.Count; i++)
            {
                var t = HumanData.Trait(h.traits[i]);
                if (t == null) continue;
                colB.Add(V.Box(null,
                    V.Text(t.name, "t-bold t-wrap"),
                    V.Text(t.desc, "t-sm c-dim t-wrap")).Key("trait." + t.id).St(Ps().Margin(0, 0, 0, 8)));
            }
            var fear = HumanData.Fear(h.fear);
            colB.Add(V.Row(null,
                Kit.Icon("warn", 20, Theme.Hazard).St(Ps().Margin(0, 2, 8, 0)),
                V.Box(null,
                    V.Text("Afraid of: " + FearText(h), "t-bold t-wrap"),
                    V.Text(fear != null && fear.trigger != "" ? "Meeting it in a fight rattles them." : "The psychologist has asked to be reassigned.", "t-sm c-dim t-wrap")).St(Ps().Grow(1).Shrink(1).Basis(0))).St(Ps().Margin(0, 0, 0, 8)));
            var amb = HumanData.Ambition(h.ambition);
            if (amb != null)
            {
                int prog = Math.Min(amb.target, G.AmbitionProgress(h));
                colB.Add(V.Row(null,
                    Kit.Icon(h.ambitionDone ? "check" : "star", 20, h.ambitionDone ? Theme.Good : Theme.Cyan).St(Ps().Margin(0, 2, 8, 0)),
                    V.Box(null,
                        V.Text("Ambition: " + amb.text, "t-bold t-wrap"),
                        Kit.Bar(h.ambitionDone ? 1 : prog / (float)Math.Max(1, amb.target), h.ambitionDone ? Theme.Good : Theme.Cyan, h.ambitionDone ? "ACHIEVED" : prog + " / " + amb.target, 18).St(Ps().Margin(0, 4, 0, 4)),
                        V.Text(h.ambitionDone ? "Done. Morale and ability improved; a new ambition has not been issued." : "Achieving it lifts morale and sharpens a key attribute.", "t-sm c-dim t-wrap")).St(Ps().Grow(1).Shrink(1).Basis(0))));
            }

            // relationships
            colB.Add(Kit.Section("Colleagues"));
            var rels = new List<KeyValuePair<int, int>>(h.rel);
            rels.Sort((a, b) => Math.Abs(b.Value).CompareTo(Math.Abs(a.Value)));
            int shown = 0;
            for (int i = 0; i < rels.Count && shown < 6; i++)
            {
                var o = G.HumanById(rels[i].Key);
                if (o == null) continue;
                int v = rels[i].Value;
                string word; string rtone;
                if (h.partner == o.id) { word = "Partner"; rtone = "good"; }
                else if (h.mentor == o.id) { word = "Mentor"; rtone = "dave"; }
                else if (o.mentor == h.id) { word = "Protégé"; rtone = "dave"; }
                else if (v >= 40) { word = "Friend"; rtone = "good"; }
                else if (v <= -40) { word = "Not speaking"; rtone = "bad"; }
                else if (v > 0) { word = "Gets on with"; rtone = "info"; }
                else if (v < 0) { word = "Avoids"; rtone = "warn"; }
                else continue;
                string oref = Game.Ref(o);
                colB.Add(Kit.ListRow("rel." + o.id,
                    V.Box(null, Kit.Portrait(G, oref, 44, 44)).St(Ps().Size(44, 44).Bg(Theme.Bg0).Radius(8).Clip()),
                    o.name, word + "  ·  " + Fmt.Signed(v),
                    Kit.Icon(h.partner == o.id ? "heart" : Theme.ToneIcon(rtone), 22, Theme.Tone(rtone)),
                    () => Go("people", oref)));
                shown++;
            }
            if (shown == 0) colB.Add(Kit.Dim("No opinions about anybody yet. Put them in a room with someone and wait."));

            // combat summary
            colA.Add(Kit.Section("In a fight"));
            colA.Add(V.Row(null,
                Kit.Stat("Power", Fmt.Num(stats.Power), Theme.Hazard),
                Kit.Stat("Health", Fmt.Num(Math.Round(stats.hp))),
                Kit.Stat("Attack", Fmt.Num(Math.Round(stats.atk))),
                Kit.Stat("Defence", Fmt.Num(Math.Round(stats.def))),
                Kit.Stat("Speed", Fmt.Num(Math.Round(stats.spd)))).St(Ps().Margin(0, 0, -6, 6)));
            var abil = new List<string>();
            for (int i = 0; i < stats.abilities.Count; i++) { var ab = AbilityData.Get(stats.abilities[i]); if (ab != null) abil.Add(ab.name); }
            colA.Add(Kit.Dim((stats.row == 0 ? "Front row. " : "Back row. ") + (abil.Count > 0 ? "Knows: " + string.Join(", ", abil.ToArray()) + "." : "")));

            return V.Row(null,
                colA.St(Ps().Grow(1).Shrink(1).Basis(0).Margin(0, 0, 20, 0)),
                colB.St(Ps().Grow(1).Shrink(1).Basis(0))).St(Ps().Al(Align.Start));
        }

        void PickPostFor(int humanId)
        {
            var h = G.HumanById(humanId);
            if (h == null) return;
            var rooms = new List<Room>();
            for (int i = 0; i < G.S.facility.rooms.Count; i++)
            {
                var room = G.S.facility.rooms[i];
                if (RoomData.Get(room.def) != null && G.SlotsOf(room) > 0) rooms.Add(room);
            }
            rooms.Sort((a, b) =>
            {
                int c = G.WorkerValue(h, RoomData.Get(b.def), b).CompareTo(G.WorkerValue(h, RoomData.Get(a.def), a));
                return c != 0 ? c : a.id.CompareTo(b.id);
            });
            var items = new List<PickItem>();
            for (int i = 0; i < rooms.Count; i++)
            {
                var room = rooms[i];
                var def = RoomData.Get(room.def);
                items.Add(new PickItem
                {
                    id = room.id.ToString(),
                    title = Game.RoomTitle(room),
                    subtitle = HumanData.AttrNames[(int)def.attr] + " " + h.attrs[(int)def.attr] + "  ·  " + room.staff.Count + "/" + G.SlotsOf(room) + " posts filled" + (i == 0 ? "  ·  best fit" : ""),
                    icon = def.cat,
                    off = G.AssignBlocker(h, room),
                    selected = h.room == room.id,
                });
            }
            PickOption("Post " + Game.First(h.name), "Best fit first. A post that is full, unfinished or already theirs explains itself when tapped.", items, id =>
            {
                int rid; if (!int.TryParse(id, out rid)) return;
                var who = G.HumanById(humanId); var room = G.RoomById(rid);
                if (who != null && room != null && G.Assign(humanId, rid)) Toast(Game.First(who.name) + " now works in " + Game.RoomTitle(room) + ".", "good");
            }, "No Posts", "There is nowhere to put anybody. Build something with a chair in it.");
        }

        // ------------------------------------------------------------------ file: career

        VNode DossierCareer(Human h)
        {
            var cls = HumanData.Class(h.cls);
            var col = V.Box(null);
            if (cls == null && !G.CanChooseClass(h))
            {
                col.Add(Kit.Section("Specialisation"));
                col.Add(V.Box(null,
                    Kit.Empty("lock", "Not Yet Eligible",
                        "Specialisations are handed out at level " + G.B.classLevel + ". Until then " + Game.First(h.name) + " is officially 'general purpose', which is the politest thing on the form."),
                    Kit.XpBar(G, h.level, h.xp, G.B.humanMaxLevel, 22).St(Ps().Margin(40, 0, 40, 0)),
                    Kit.Dim("Level " + h.level + " of " + G.B.classLevel + ". Posts, expeditions, battles and training all count.").St(Ps().Margin(40, 8, 40, 0))));
                return col;
            }
            if (cls == null)
            {
                var opts = G.ClassOptions(h);
                col.Add(Kit.Section("Choose a specialisation", V.Text(opts.Count + " on offer", "t-sm c-faint")));
                col.Add(Kit.Dim(Game.First(h.name) + " has reached level " + h.level + " and may now be given a proper job title. Best fit first. Changing it later costs vouchers and a great deal of sighing."));
                var grid = V.Row(null).St(Ps().Wrap().Margin(0, 10, -10, 0));
                for (int i = 0; i < opts.Count; i++) grid.Add(ClassCard(h, opts[i], i == 0));
                col.Add(grid);
                return col;
            }

            // ---- specialised: header, points, the two paths
            var ab = AbilityData.Get(cls.ability);
            col.Add(Kit.Section(cls.name, V.Row("row",
                V.Text("SKILL POINTS", "t-cap").St(Ps().Margin(0, 0, 8, 0)),
                Kit.Badge(h.skillPts.ToString(), h.skillPts > 0 ? "hazard" : "cyan").Key("sp" + h.skillPts))));
            col.Add(Kit.Para(cls.desc, "t-type-sm c-dim"));
            if (ab != null) col.Add(V.Row(null,
                Kit.Icon("battle", 18, Theme.Cyan).St(Ps().Margin(0, 3, 8, 0)),
                V.Text(Kit.Bold(ab.name) + ": " + ab.desc, "t-sm t-wrap").St(Ps().Grow(1).Shrink(1).Basis(0))).St(Ps().Margin(0, 6, 0, 0)));
            var paths = V.Row(null).St(Ps().Margin(0, 6, 0, 0).Al(Align.Start));
            for (int b = 0; b < 2; b++)
            {
                var path = V.Box(null, Kit.Section(b == 0 ? "Path A" : "Path B"));
                for (int t = 0; t < 3; t++)
                {
                    int idx = b * 3 + t;
                    if (idx >= cls.skills.Count) continue;
                    path.Add(SkillCard(h, cls.skills[idx], t));
                }
                paths.Add(path.St(Ps().Grow(1).Shrink(1).Basis(0).Margin(b == 0 ? 0 : 16, 0, 0, 0)));
            }
            col.Add(paths);
            col.Add(Kit.Dim("One skill point per level from level " + G.B.classLevel + ". Each path is learnt in order."));

            // ---- retraining
            col.Add(Kit.Section("Retraining"));
            string why = G.RespecBlocker(h);
            col.Add(Kit.Dim("Wipes the specialisation and every skill, and hands the points back. The paperwork is charged in vouchers."));
            col.Add(V.Row("row",
                Kit.Grow(Kit.CostRow(G, G.RespecCost(h), why)),
                Kit.Btn("btn.person.respec", "Retrain", () => Confirm("Retrain " + Game.First(h.name) + "?",
                    cls.name + " and " + Fmt.Plural(h.skills.Count, "skill") + " will be struck from the record. The skill points come back; the vouchers do not.",
                    "Retrain", () => { if (G.Respec(h)) { Toast(Game.First(h.name) + " is general purpose again.", "info"); } }, true), "ghost", "swap", why).St(Ps().Margin(10, 0, 0, 0))).St(Ps().Margin(0, 6, 0, 0)));
            return col;
        }

        /// <summary>Names of the rooms carrying any of these tags (a class works better there), longest list cut short.</summary>
        static List<string> RoomsWithTags(string[] tags)
        {
            var names = new List<string>();
            int more = 0;
            for (int i = 0; i < RoomData.Rooms.Count; i++)
            {
                var d = RoomData.Rooms[i];
                bool hit = false;
                for (int k = 0; k < tags.Length && !hit; k++) hit = d.tags != null && Array.IndexOf(d.tags, tags[k]) >= 0;
                if (!hit) continue;
                if (names.Count < 3) names.Add(d.name); else more++;
            }
            if (more > 0) names.Add(more + " more");
            return names;
        }

        VNode ClassCard(Human h, ClassDef c, bool best)
        {
            var ab = AbilityData.Get(c.ability);
            string id = c.id;
            var tags = RoomsWithTags(c.roomTags);
            var card = V.Box("card",
                V.Row("row",
                    Kit.Cut(c.name, "t-h3"),
                    best ? Kit.Tag("Best fit", Theme.Good, "check").St(Ps().Self(Align.Center)) : null),
                V.Text(HumanData.AttrShort[(int)c.a1] + " " + h.attrs[(int)c.a1] + "  ·  " + HumanData.AttrShort[(int)c.a2] + " " + h.attrs[(int)c.a2] + "   " + (c.reach == "melee" ? "front row" : "back row"), "t-cap").St(Ps().Margin(0, 2, 0, 4)),
                V.Text(c.desc, "t-type-sm c-dim t-wrap"),
                ab != null ? V.Row(null,
                    Kit.Icon("battle", 16, Theme.Cyan).St(Ps().Margin(0, 4, 8, 0)),
                    V.Text(Kit.Bold(ab.name) + ": " + ab.desc, "t-sm t-wrap").St(Ps().Grow(1).Shrink(1).Basis(0))).St(Ps().Margin(0, 6, 0, 2)) : null,
                Kit.ModList(c.mods),
                tags.Count > 0 ? V.Row(null,
                    Kit.Icon("up", 16, Theme.Good).St(Ps().Margin(0, 4, 8, 0)),
                    V.Text("At home in: " + string.Join(", ", tags.ToArray()), "t-sm t-wrap").St(Ps().Grow(1).Shrink(1).Basis(0))).St(Ps().Margin(0, 1)) : null,
                V.Spacer(),
                Kit.WideBtn("btn.class." + c.id, "Appoint", () => Confirm("Appoint " + Game.First(h.name) + " as " + c.name + "?",
                    c.desc + " Undoing it later means retraining, which costs vouchers.",
                    "Appoint", () => { if (G.ChooseClass(h, id)) Toast(h.name + " is now a " + c.name + ".", "good"); }), best ? "primary" : "secondary", "check").St(Ps().Margin(0, 10, 0, 0)));
            card.St(Ps().Grow(1));
            // the half-width share is taken by a transparent wrapper so the visible card keeps its own padding
            return V.Box(null, card).Key("cls." + c.id).St(Ps().WPct(50).Pad(0, 0, 10, 10));
        }

        VNode SkillCard(Human h, SkillDef s, int tier)
        {
            bool learnt = h.skills.Contains(s.id);
            string why = learnt ? null : G.SkillBlocker(h, s.id);
            string sid = s.id;
            var ab = string.IsNullOrEmpty(s.ability) ? null : AbilityData.Get(s.ability);
            var card = V.Box(learnt ? "card card-on" : "card").Key("skill." + s.id).St(Ps().Margin(0, 0, 0, 8));
            card.Add(V.Row("row",
                Kit.Steps(tier + 1, 3, learnt ? Theme.Good : Theme.Line, 10, 10).St(Ps().Margin(0, 0, 6, 0)),
                Kit.Cut(s.name, "t-bold"),
                learnt ? Kit.Tag("Learnt", Theme.Good, "check").Key("learnt").Enter(Theme.ReducedMotion ? null : "pop").St(Ps().Self(Align.Center)) : null));
            card.Add(V.Text(s.desc, "t-sm c-dim t-wrap").St(Ps().Margin(0, 2, 0, 0)));
            if (ab != null && !learnt) card.Add(V.Text(ab.desc, "t-sm c-faint t-wrap"));
            if (!learnt)
            {
                if (why != null) card.Add(Kit.Blocker(why));
                card.Add(Kit.WideBtn("btn.skill." + s.id, "Learn", () => { if (G.LearnSkill(h, sid)) Toast(Game.First(h.name) + " has learnt " + s.name + ".", "good"); }, why == null ? "primary" : "secondary", "plus", why).St(Ps().Margin(0, 8, 0, 0)));
            }
            return card;
        }

        // ------------------------------------------------------------------ file: equipment

        static readonly string[] humanSlots = { "weapon", "armour", "gadget", "cyber" };

        static int SlotItemId(Human h, string slot)
        {
            switch (slot) { case "weapon": return h.weapon; case "armour": return h.armour; case "gadget": return h.gadget; default: return h.cyber; }
        }

        VNode DossierKit(Human h)
        {
            string r = Game.Ref(h);
            var col = V.Box(null);
            col.Add(Kit.Section("Issued equipment"));
            for (int i = 0; i < humanSlots.Length; i++)
            {
                string slot = humanSlots[i];
                var it = G.ItemById(SlotItemId(h, slot));
                var def = it != null ? ItemData.Get(it.def) : null;
                int spare = 0;
                for (int k = 0; k < G.S.items.Count; k++) { var d = ItemData.Get(G.S.items[k].def); if (d != null && d.slot == slot && G.S.items[k].owner == "") spare++; }
                var text = V.Box(null,
                    V.Text(Kit.SlotName(slot).ToUpperInvariant(), "t-cap"),
                    V.Text(it != null ? G.ItemName(it) : "Nothing issued", "t-bold t-wrap").St(Ps().Color(it != null ? Theme.Text : Theme.Faint)),
                    it != null ? V.Text(string.Join("  ·  ", Kit.ModLines(G.ItemModsOf(it)).ToArray()), "t-sm c-dim t-wrap")
                               : V.Text(spare > 0 ? Fmt.Plural(spare, "spare") + " on the shelf." : "Nothing spare. The workshop can make some.", "t-sm t-wrap").St(Ps().Color(spare > 0 ? Theme.Cyan : Theme.Dim)))
                    .St(Ps().Grow(1).Shrink(1).Basis(0).Margin(12, 0, 10, 0));
                int itemId = it != null ? it.id : -1;
                var row = V.Row("panel-inset",
                    it != null ? Kit.ItemPic(it.def, it.rarity, 72) : V.Box(null, Kit.Icon(Kit.SlotIcon(slot), 34, Theme.Faint)).St(Ps().Size(72, 72).Center().Radius(10).Border(2, Theme.LineSoft)),
                    text,
                    it != null ? Kit.RarityTag(it.rarity, true).St(Ps().Self(Align.Center).Margin(0, 0, 10, 0)) : null,
                    Kit.Btn("btn.kit." + slot, it != null ? "Change" : "Issue", () => PickItemFor(r, slot), "secondary", "swap"),
                    it != null ? Kit.IconBtn("btn.kit." + slot + ".off", "close", () => { G.Unequip(itemId); Toast("Returned to the shelf.", "info"); }, 0, null, null, true, Theme.Dim).St(Ps().Margin(6, 0, 0, 0)) : null)
                    .Key("slot." + slot).St(Ps().Al(Align.Center).Margin(0, 0, 0, 8).Pad(10));
                col.Add(row);
            }
            var stats = G.HumanMods(h);
            col.Add(Kit.Section("With all that on"));
            col.Add(V.Row(null,
                Kit.Stat("Power", Fmt.Num(stats.Power), Theme.Hazard),
                Kit.Stat("Health", Fmt.Num(Math.Round(stats.hp))),
                Kit.Stat("Attack", Fmt.Num(Math.Round(stats.atk))),
                Kit.Stat("Defence", Fmt.Num(Math.Round(stats.def))),
                Kit.Stat("Speed", Fmt.Num(Math.Round(stats.spd)))).St(Ps().Margin(0, 0, -6, 0)));
            col.Add(Kit.Ghost("btn.kit.workshop", "Open The Workshop", () => Go("workshop"), "craft", ScreenLocked("workshop")).St(Ps().Margin(0, 12, 0, 0).Self(Align.Start)));
            return col;
        }

        /// <summary>"+8% attack, −3% speed" between two items (b may be null = an empty slot).</summary>
        string ItemDelta(Item a, Item b)
        {
            var ma = G.ItemModsOf(a);
            var mb = b != null ? G.ItemModsOf(b) : new Dictionary<string, float>();
            var keys = new List<string>(ma.Keys);
            foreach (var k in mb.Keys) if (!ma.ContainsKey(k)) keys.Add(k);
            var parts = new List<string>();
            for (int i = 0; i < keys.Count; i++)
            {
                float va, vb; ma.TryGetValue(keys[i], out va); mb.TryGetValue(keys[i], out vb);
                if (Math.Abs(va - vb) < 0.004f) continue;
                parts.Add(Kit.ModText(keys[i], va - vb));
            }
            return parts.Count == 0 ? "no difference" : string.Join(", ", parts.ToArray());
        }

        /// <summary>Item picker for one slot of one unit: every item that fits, what it does and how it compares.</summary>
        void PickItemFor(string unitRef, string slot)
        {
            var h = G.HumanRef(unitRef);
            var al = G.AlienRef(unitRef);
            int curId = h != null ? SlotItemId(h, slot) : al != null ? al.gear : -1;
            var cur = G.ItemById(curId);
            var pool = new List<Item>();
            for (int i = 0; i < G.S.items.Count; i++)
            {
                var it = G.S.items[i];
                var d = ItemData.Get(it.def);
                if (d == null || d.slot != slot || it.id == curId) continue;
                pool.Add(it);
            }
            pool.Sort((a, b) =>
            {
                if ((a.owner == "") != (b.owner == "")) return a.owner == "" ? -1 : 1;
                int c = b.rarity.CompareTo(a.rarity); if (c != 0) return c;
                c = b.level.CompareTo(a.level); return c != 0 ? c : a.id.CompareTo(b.id);
            });
            var items = new List<PickItem>();
            for (int i = 0; i < pool.Count; i++)
            {
                var it = pool[i];
                string sub = string.Join("  ·  ", Kit.ModLines(G.ItemModsOf(it)).ToArray());
                sub += "\n" + (cur != null ? "Against " + G.ItemName(cur) + ": " : "Against an empty slot: ") + ItemDelta(it, cur);
                if (it.owner != "") sub += "\nCurrently with " + G.UnitName(it.owner) + ", who will be told it is a reallocation.";
                items.Add(new PickItem
                {
                    id = "i" + it.id,
                    title = G.ItemName(it),
                    subtitle = sub,
                    leading = Kit.ItemPic(it.def, it.rarity, 56),
                    trailing = Kit.RarityTag(it.rarity, true).St(Ps().Self(Align.Center)),
                    off = G.EquipBlocker(unitRef, it),
                });
            }
            PickOption(Kit.SlotName(slot) + " for " + Game.First(G.UnitName(unitRef)),
                cur != null ? "Wearing: " + G.ItemName(cur) + ". Spares first, best first." : "The slot is empty. Spares first, best first.",
                items, id =>
                {
                    int iid; if (id.Length < 2 || !int.TryParse(id.Substring(1), out iid)) return;
                    var it = G.ItemById(iid);
                    if (it != null && G.Equip(unitRef, iid)) Toast(G.UnitName(unitRef) + " now has the " + G.ItemName(it) + ".", "good");
                }, "Nothing That Fits", "No " + Kit.SlotName(slot).ToLowerInvariant() + " on the shelves. The Workshop will make one if asked nicely and paid in scrap.");
        }

        // ------------------------------------------------------------------ file: training

        static string CourseId(string courseId) { return courseId.Replace(':', '.'); }

        VNode DossierTraining(Human h)
        {
            string r = Game.Ref(h);
            var col = V.Box(null);
            int slots = G.TrainingSlots(), used = G.CountJobs("train");
            var job = G.JobOfUnit(r);
            var courses = G.Courses(r);

            col.Add(Kit.Section("Training centre", V.Text(slots > 0 ? used + " / " + slots + " slots in use" : "not built", "t-sm c-faint")));
            if (job != null && job.kind == "train")
            {
                string title = "Course in progress";
                for (int i = 0; i < courses.Count; i++) if (courses[i].id == job.def) title = courses[i].name;
                col.Add(JobSlotCard(job, title, Kit.Icon("up", 28, Theme.Hazard), Theme.Hazard));
                col.Add(Kit.Dim(Game.First(h.name) + " comes back when the whistle goes. The post is kept warm.").St(Ps().Margin(0, 6, 0, 0)));
            }
            else if (slots == 0)
                col.Add(Kit.Dim("There is no Combat Training Centre yet. Courses are listed below so you know what you are missing."));
            else
                col.Add(Kit.Dim("Pick a course. " + Game.First(h.name) + " is off duty until it ends, and comes back improved or at least tired."));

            // experience courses
            col.Add(Kit.Section("Experience"));
            for (int i = 0; i < courses.Count; i++) if (!courses[i].id.StartsWith("attr:")) col.Add(CourseRow(h, courses[i]));
            string mwhy = G.ManualBlocker(r);
            col.Add(V.Row("panel-inset",
                Kit.ItemPic("manual", 0, 56),
                V.Box(null,
                    V.Text("Training Manual", "t-bold t-wrap"),
                    V.Text("Read on the spot: +" + G.ManualXp(h.level) + " XP. " + G.Stock("manual") + " in stock.", "t-sm c-dim t-wrap"),
                    mwhy != null ? Kit.Blocker(mwhy) : null).St(Ps().Grow(1).Shrink(1).Basis(0).Margin(12, 0, 10, 0)),
                Kit.Btn("btn.train.manual", "Read", () => { G.UseManual(r); }, "secondary", "codex", mwhy)).Key("manual").St(Ps().Al(Align.Center).Margin(0, 0, 0, 8).Pad(10)));

            // attribute courses
            col.Add(Kit.Section("Attributes", V.Text(slots > 0 ? h.trained + " / " + G.AttrTrainCap() + " courses taken" : "", "t-sm c-faint")));
            for (int i = 0; i < courses.Count; i++) if (courses[i].id.StartsWith("attr:")) col.Add(CourseRow(h, courses[i]));
            return col;
        }

        VNode CourseRow(Human h, TrainingCourse c)
        {
            string r = Game.Ref(h);
            string cid = c.id;
            int xp = G.CourseXp(r, c.id);
            string desc = c.desc + (xp > 0 ? " +" + xp + " XP." : "");
            if (c.id.StartsWith("attr:"))
            {
                int k; if (int.TryParse(c.id.Substring(5), out k) && k >= 0 && k < 8) desc = HumanData.AttrShort[k] + " " + h.attrs[k] + " → " + Math.Min(12, h.attrs[k] + 1) + ". " + HumanData.AttrDesc[k];
            }
            return V.Row("panel-inset",
                Kit.Icon(c.id.StartsWith("attr:") ? "plus" : c.id == "xp2" ? "speed" : "up", 30, c.blocker == null ? Theme.Hazard : Theme.Faint),
                V.Box(null,
                    V.Text(c.name, "t-bold t-wrap"),
                    V.Text(desc, "t-sm c-dim t-wrap"),
                    Kit.CostRow(G, c.cost, c.blocker, c.sec).St(Ps().Margin(0, 4, 0, 0))).St(Ps().Grow(1).Shrink(1).Basis(0).Margin(12, 0, 10, 0)),
                Kit.Btn("btn.train." + CourseId(c.id), "Enrol", () =>
                {
                    if (G.StartTraining(r, cid)) Toast(Game.First(h.name) + " has been enrolled: " + c.name + ".", "good");
                }, c.blocker == null ? "primary" : "secondary", "check", c.blocker)).Key("course." + c.id).St(Ps().Al(Align.Center).Margin(0, 0, 0, 8).Pad(10));
        }

        // ------------------------------------------------------------------ file: history

        VNode DossierHistory(Human h)
        {
            var col = V.Box(null);
            col.Add(Kit.Section("Service record"));
            col.Add(V.Row(null,
                Kit.Stat("Days here", Math.Max(0, G.S.day.survivalDay - h.joinedDay).ToString()),
                Kit.Stat("Battles", h.battles.ToString()),
                Kit.Stat("Defeated", h.kills.ToString()),
                Kit.Stat("Expeditions", h.expeditions.ToString()),
                Kit.Stat("Repairs", h.repairs.ToString())).St(Ps().Margin(0, 0, -6, 0)));
            if (h.cloneOf >= 0)
            {
                var src = G.HumanById(h.cloneOf);
                col.Add(Kit.Dim("A clone of " + (src != null ? src.name : "somebody no longer on file") + ". Do not bring it up at lunch.").St(Ps().Margin(0, 8, 0, 0)));
            }
            col.Add(Kit.Section("Memories", V.Text(h.memories.Count > 0 ? "newest first" : "", "t-sm c-faint")));
            if (h.memories.Count == 0)
                col.Add(Kit.Empty("report", "Nothing On File", "Nothing memorable has happened to " + Game.First(h.name) + " yet. Give it a week."));
            else
            {
                var page = V.Box(null);
                for (int i = h.memories.Count - 1; i >= 0; i--)
                    page.Add(V.Text(h.memories[i], "t-type-sm c-ink t-wrap").Key("m" + i).St(Ps().Margin(0, 3)));
                col.Add(Kit.Paper(null, page));
            }
            col.Add(Kit.Section("Personnel actions"));
            // The Game decides who may go and says what it costs; the screen only asks twice.
            string noDismiss = G.DismissBlocker(h);
            col.Add(V.Row("row",
                Kit.Grow(Kit.Dim(noDismiss ?? "Dismissal is permanent. Equipment is handed back at the door.")),
                Kit.Btn("btn.person.dismiss", "Dismiss", () => Confirm("Dismiss " + Game.First(h.name) + "?", G.DismissNote(h), "Dismiss",
                    () =>
                    {
                        string name = h.name;
                        if (!G.DismissHuman(h)) return;
                        Toast(name + " has left the building.", "info");
                        // back to the roster the file was opened from, rather than a second copy of it on the stack
                        if (stack.Count > 1 && stack[stack.Count - 2].id == "people") { stack.RemoveAt(stack.Count - 1); OnNavigated(); }
                        else Go("people");
                    }, true, "Keep"),
                    "ghost", "trash", noDismiss).St(Ps().Margin(10, 0, 0, 0))));
            return col;
        }
    }
}
