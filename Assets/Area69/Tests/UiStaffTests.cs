using System;
using System.Collections.Generic;
using NUnit.Framework;
using Area69.Art;
using Area69.UI;

namespace Area69.Tests
{
    /// <summary>
    /// The staff departments (Staff, Robots, Workshop, Research), driven headless the way a host drives them: render
    /// the tree, find a node by id, call its onClick. Setup may reach into the save (rooms are conjured so the
    /// tests do not spend an hour digging); every flow under test goes through the screens only, and is then checked
    /// against what the Game says happened.
    /// </summary>
    [TestFixture]
    public class UiStaffTests
    {
        // ------------------------------------------------------------------ helpers

        static readonly string[] staffRooms = { "quarters", "quarters", "lab", "workshop", "training", "armoury", "medbay", "robotics" };

        static void Unlock(Game g, string research)
        {
            if (string.IsNullOrEmpty(research) || g.S.research.done.Contains(research)) return;
            var d = ResearchData.Get(research);
            if (d != null) for (int i = 0; i < d.req.Length; i++) Unlock(g, d.req[i]);
            g.S.research.done.Add(research);
        }

        static void Rich(Game g, double n = 20000)
        {
            foreach (var r in RoomData.Resources) g.S.res[r.id] = Math.Max(g.Res(r.id), n);
        }

        /// <summary>Setup only: builds a room through the Game and lets the job finish on the next tick.</summary>
        static void BuildNow(UiApp app, UiTests.Plat p, string defId)
        {
            var g = app.G;
            var def = RoomData.Get(defId);
            Assert.NotNull(def, defId);
            Unlock(g, def.unlock);
            var cmd = g.RoomOfDef("command");
            if (cmd != null && cmd.level < def.cmd) cmd.level = def.cmd;
            for (int guard = 0; guard < 6 && cmd != null && g.S.facility.rooms.Count >= g.RoomCap(); guard++) cmd.level++;
            Rich(g);
            var fac = g.S.facility;
            for (int pass = 0; pass < 3; pass++)
            {
                for (int y = 0; y < fac.dug.Count; y++)
                    for (int x = 0; x < fac.cols; x++)
                        if (g.BuildBlocker(def, x, y) == null)
                        {
                            var room = g.StartBuild(defId, x, y);
                            if (room == null) continue;
                            for (int i = 0; i < g.S.jobs.Count; i++) if (g.S.jobs[i].kind == "build" && g.S.jobs[i].room == room.id) g.S.jobs[i].end = g.S.clock;
                            p.Advance(1); UiTests.Step(app, p);
                            Assert.AreEqual("active", room.state, defId + " finished building");
                            return;
                        }
                fac.dug.Add((1 << fac.cols) - 1);
            }
            Assert.Fail("no room for a " + defId);
        }

        /// <summary>An open game (tutorial skipped) with the rooms the staff screens need, staffed, and plenty of everything.</summary>
        static UiApp Kitted(out UiTests.Plat p)
        {
            p = new UiTests.Plat();
            var app = UiTests.NewGame(p, true);
            var g = app.G;
            var have = new Dictionary<string, int>();
            for (int i = 0; i < staffRooms.Length; i++)
            {
                int n; have.TryGetValue(staffRooms[i], out n); have[staffRooms[i]] = n + 1;
                if (g.CountRooms(staffRooms[i]) < n + 1) BuildNow(app, p, staffRooms[i]);
            }
            var rng = new Rng(99);
            while (g.S.humans.Count < 6 && g.RecruitNow(rng) != null) { }
            g.AutoAssign();
            Rich(g);
            app.CloseAllModals();
            UiTests.Step(app, p);
            return app;
        }

        /// <summary>Foreground time in steps short enough that the game treats it as play, not absence.</summary>
        static void Pass(UiApp app, UiTests.Plat p, double seconds)
        {
            double left = seconds;
            while (left > 1e-6) { double d = Math.Min(120, left); p.Advance(d); UiTests.Step(app, p); left -= d; }
        }

        static void Go(UiApp app, UiTests.Plat p, string screen, string arg = null)
        {
            app.CloseAllModals();
            app.Reset(screen, arg);
            UiTests.Step(app, p);
        }

        static bool Tap(UiApp app, UiTests.Plat p, string id) { return UiTests.Tap(app, p, id); }

        /// <summary>The on-screen Back button. Back dismisses DAVE first when he is mid-sentence, so he is heard out beforehand.</summary>
        static void Back(UiApp app, UiTests.Plat p)
        {
            for (int guard = 0; guard < 40 && app.DaveLineOnScreen != ""; guard++) UiTests.Tap(app, p, "dave.bubble");
            Assert.AreEqual("", app.DaveLineOnScreen, "DAVE has finished");
            MustTap(app, p, "btn.back");
        }

        static void MustTap(UiApp app, UiTests.Plat p, string id)
        {
            Assert.IsTrue(UiTests.Tap(app, p, id), "nothing tappable with id '" + id + "' on " + app.CurrentScreen + " (modal '" + app.TopModal + "')");
        }

        static List<VNode> WithPrefix(UiApp app, string prefix)
        {
            var all = UiTests.Nodes(app);
            var l = new List<VNode>();
            for (int i = 0; i < all.Count; i++) if (all[i].id != null && all[i].id.StartsWith(prefix) && all[i].onClick != null) l.Add(all[i]);
            return l;
        }

        static bool ShowsText(UiApp app, string part)
        {
            var all = UiTests.Nodes(app);
            for (int i = 0; i < all.Count; i++) if (all[i].text != null && all[i].text.Contains(part)) return true;
            return false;
        }

        /// <summary>A switched-off control: drawn disabled, and a tap explains why with the Game's own reason and changes nothing.</summary>
        static void AssertRefuses(UiApp app, UiTests.Plat p, string id, string reason)
        {
            var n = UiTests.Find(app, id);
            Assert.NotNull(n, "no node '" + id + "'");
            Assert.IsTrue(n.disabled, id + " should be drawn disabled (" + reason + ")");
            Assert.NotNull(n.onClick, id + " must still take the tap so it can explain itself");
            for (int guard = 0; guard < 4 && app.ToastCount > 0; guard++) UiTests.Tap(app, p, "toast.0");   // a clean slate: toasts with the same words are merged
            n = UiTests.Find(app, id);
            n.onClick();
            UiTests.Step(app, p);
            Assert.AreEqual(reason, app.LastToast, "tapping the disabled " + id + " shows the Game's reason");
        }

        static Dictionary<string, double> Wallet(Game g)
        {
            var d = new Dictionary<string, double>();
            foreach (var r in RoomData.Resources) d[r.id] = g.Res(r.id);
            return d;
        }

        static void AssertPaid(Game g, Dictionary<string, double> before, Dictionary<string, double> cost, string what)
        {
            foreach (var r in RoomData.Resources)
            {
                double c; cost.TryGetValue(r.id, out c);
                Assert.AreEqual(before[r.id] - c, g.Res(r.id), 0.001, what + ": " + r.id);
            }
        }

        /// <summary>Every item is in exactly one place, and both ends of every "who has what" link agree.</summary>
        static void AssertItemsConsistent(Game g, string where)
        {
            var seen = new HashSet<int>();
            for (int i = 0; i < g.S.items.Count; i++) Assert.IsTrue(seen.Add(g.S.items[i].id), "duplicate item id " + g.S.items[i].id + " " + where);
            var held = new HashSet<int>();
            for (int i = 0; i < g.S.humans.Count; i++)
            {
                var h = g.S.humans[i];
                int[] slots = { h.weapon, h.armour, h.gadget, h.cyber };
                for (int k = 0; k < slots.Length; k++)
                {
                    if (slots[k] < 0) continue;
                    var it = g.ItemById(slots[k]);
                    Assert.NotNull(it, h.name + " holds item " + slots[k] + " which does not exist " + where);
                    Assert.AreEqual(Game.Ref(h), it.owner, "item " + it.id + " owner " + where);
                    Assert.IsTrue(held.Add(it.id), "item " + it.id + " is in two slots " + where);
                }
            }
            for (int i = 0; i < g.S.aliens.Count; i++)
            {
                var a = g.S.aliens[i];
                if (a.gear < 0) continue;
                var it = g.ItemById(a.gear);
                Assert.NotNull(it, where);
                Assert.AreEqual(Game.Ref(a), it.owner, where);
                Assert.IsTrue(held.Add(it.id), where);
            }
            for (int i = 0; i < g.S.items.Count; i++)
                if (g.S.items[i].owner != "") Assert.IsTrue(held.Contains(g.S.items[i].id), "item " + g.S.items[i].id + " says " + g.S.items[i].owner + " has it, but they do not " + where);
        }

        // ------------------------------------------------------------------ every screen, tab and sheet renders

        static void TourStaff(UiApp app, UiTests.Plat p, string label)
        {
            var g = app.G;

            // ---- staff
            Go(app, p, "people");
            UiTests.Validate(app, label + " people");
            foreach (var f in new[] { "todo", "idle", "away", "hurt", "all" }) { MustTap(app, p, "tab.people." + f); UiTests.Validate(app, label + " people filter " + f); }
            for (int i = 0; i < 4; i++) { MustTap(app, p, "btn.people.sort"); UiTests.Validate(app, label + " people sort " + i); }
            for (int i = 0; i < g.S.applicants.Count; i++)
            {
                MustTap(app, p, "applicant." + g.S.applicants[i].id);
                Assert.AreEqual("applicant", app.TopModal);
                UiTests.Validate(app, label + " applicant sheet");
                app.CloseAllModals();
            }
            for (int i = 0; i < g.S.humans.Count && i < 10; i++)
            {
                var h = g.S.humans[(i * 3) % g.S.humans.Count];
                Go(app, p, "people", Game.Ref(h));
                foreach (var tab in new[] { "profile", "career", "kit", "training", "history" })
                {
                    MustTap(app, p, "tab.person." + tab);
                    UiTests.Validate(app, label + " file of " + h.name + " tab " + tab);
                }
                MustTap(app, p, "tab.person.kit");
                MustTap(app, p, "btn.kit.weapon"); UiTests.Validate(app, label + " item picker"); app.CloseAllModals();
                MustTap(app, p, "tab.person.profile");
                MustTap(app, p, "btn.person.post"); UiTests.Validate(app, label + " post picker"); app.CloseAllModals();
                MustTap(app, p, "btn.person.rename"); UiTests.Validate(app, label + " rename dialog"); app.CloseAllModals();
            }

            // ---- robots
            Go(app, p, "robots");
            UiTests.Validate(app, label + " robots");
            for (int i = 0; i < g.S.robots.Count && i < 6; i++)
            {
                var r = g.S.robots[i];
                Go(app, p, "robots", Game.Ref(r));
                foreach (var tab in new[] { "parts", "chip", "service", "history" })
                {
                    MustTap(app, p, "tab.robot." + tab);
                    UiTests.Validate(app, label + " robot " + r.name + " tab " + tab);
                }
                MustTap(app, p, "tab.robot.service");
                if (Tap(app, p, "btn.robot.post")) { UiTests.Validate(app, label + " robot post picker"); app.CloseAllModals(); }
                MustTap(app, p, "btn.robot.rename"); UiTests.Validate(app, label + " robot rename"); app.CloseAllModals();
            }

            // ---- workshop
            Go(app, p, "workshop");
            UiTests.Validate(app, label + " workshop");
            MustTap(app, p, "tab.work.craft");
            foreach (var cat in new[] { "weapon", "armour", "gadget", "cyber", "gear" })
            {
                MustTap(app, p, "tab.craft." + cat);
                var recipes = WithPrefix(app, "recipe.");
                Assert.Greater(recipes.Count, 0, "recipes in " + cat);
                for (int i = 0; i < recipes.Count; i++) { MustTap(app, p, recipes[i].id); UiTests.Validate(app, label + " " + recipes[i].id); }
            }
            MustTap(app, p, "tab.work.supplies");
            UiTests.Validate(app, label + " supplies");
            MustTap(app, p, "tab.work.inventory");
            foreach (var f in new[] { "weapon", "armour", "gadget", "cyber", "gear", "spare", "all" }) { MustTap(app, p, "tab.inv." + f); UiTests.Validate(app, label + " inventory filter " + f); }
            for (int i = 0; i < g.S.items.Count && i < 12; i++)
            {
                MustTap(app, p, "item." + g.S.items[i].id);
                UiTests.Validate(app, label + " item " + g.S.items[i].def);
                MustTap(app, p, "btn.item.equip"); UiTests.Validate(app, label + " wearer picker"); app.CloseAllModals();
                MustTap(app, p, "btn.item.salvage");
                if (app.TopModal != "") { UiTests.Validate(app, label + " salvage confirm"); app.CloseAllModals(); }
            }

            // ---- research: the tree, and every project's sheet
            Go(app, p, "research");
            UiTests.Validate(app, label + " research");
            for (int i = 0; i < ResearchData.All.Count; i++)
            {
                MustTap(app, p, "research." + ResearchData.All[i].id);
                Assert.IsTrue(app.ModalOpen("research"), "sheet for " + ResearchData.All[i].id);
                UiTests.Validate(app, label + " research sheet " + ResearchData.All[i].id);
            }
            app.CloseAllModals();
            app.Reset("facility");
            UiTests.Step(app, p);
        }

        [Test]
        public void StaffScreens_RenderOnAFreshSave_TutorialStillRunning()
        {
            var p = new UiTests.Plat();
            var app = UiTests.NewGame(p, false);
            TourStaff(app, p, "fresh");
        }

        [Test]
        public void StaffScreens_RenderOnAKittedSave_InNormalAndLargeText()
        {
            UiTests.Plat p;
            var app = Kitted(out p);
            var g = app.G;
            var rng = new Rng(5);
            for (int i = 0; i < 9; i++) g.RandomItem(3, i % 4, rng);
            g.AddRobot(ItemData.Robots[0].id, rng);
            g.Injure(Game.Ref(g.S.humans[1]), 30);
            for (int i = 0; i < 2; i++) { var a = g.GenerateHuman(rng, null, null, 1); a.id = 800000 + i; g.S.applicants.Add(a); }
            for (int guard = 0; guard < 200 && g.S.humans[2].level < 3; guard++) g.GiveHumanXp(g.S.humans[2], 60, true);
            TourStaff(app, p, "kitted");
            app.Prefs.largeText = true; app.Prefs.reducedMotion = true; app.Prefs.colourAids = false;
            app.PrefsChanged();
            UiTests.Step(app, p);
            TourStaff(app, p, "kitted large text");
        }

        [Test]
        public void StaffScreens_RenderOnAMidGameBotSave()
        {
            var bot = new SimBot(77);
            for (int d = 0; d < 4; d++) bot.PlayDay(3, 12);
            UiTests.Plat p;
            var app = UiTests.AppOnBot(bot, out p);
            TourStaff(app, p, "mid");
        }

        [Test]
        public void StaffScreens_RenderOnALateGameBotSave()
        {
            var bot = new SimBot(4242);
            bot.skill = 2;
            for (int d = 0; d < 16; d++) bot.PlayDay(3, 15);
            UiTests.Plat p;
            var app = UiTests.AppOnBot(bot, out p);
            Assert.Greater(bot.g.S.research.done.Count, 5, "the late bot has done some research");
            TourStaff(app, p, "late");
        }

        // ------------------------------------------------------------------ staff

        [Test]
        public void BlastDoor_AcceptAndDecline_ThroughTheSheet()
        {
            UiTests.Plat p;
            var app = Kitted(out p);
            var g = app.G;
            var rng = new Rng(3);
            for (int i = 0; i < 2; i++) { var a = g.GenerateHuman(rng, null, null, 1); a.id = 800000 + i; g.S.applicants.Add(a); }
            Go(app, p, "people");
            int staff = g.S.humans.Count;
            var first = g.S.applicants[0]; var second = g.S.applicants[1];

            MustTap(app, p, "applicant." + first.id);
            Assert.IsNull(g.AcceptBlocker(), "there is a bed");
            MustTap(app, p, "btn.applicant.accept");
            Assert.AreEqual(staff + 1, g.S.humans.Count);
            Assert.AreEqual(first.name, g.S.humans[g.S.humans.Count - 1].name);
            Assert.AreEqual(1, g.S.applicants.Count);
            Assert.IsFalse(app.ModalOpen("applicant"), "the sheet closes once they are in");
            Assert.NotNull(UiTests.Find(app, "person." + g.S.humans[g.S.humans.Count - 1].id), "the newcomer has a tile on the roster");

            MustTap(app, p, "applicant." + second.id);
            MustTap(app, p, "btn.applicant.decline");
            Assert.AreEqual(staff + 1, g.S.humans.Count, "turning somebody away hires nobody");
            Assert.AreEqual(0, g.S.applicants.Count);
            UiTests.Validate(app, "roster with an empty blast door");

            // no beds: the sheet still opens, the button says why
            var third = g.GenerateHuman(rng, null, null, 1); third.id = 800009; g.S.applicants.Add(third);
            while (g.S.humans.Count < g.PopCap()) Assert.NotNull(g.RecruitNow(rng));
            UiTests.Step(app, p);
            MustTap(app, p, "applicant." + third.id);
            Assert.IsTrue(ShowsText(app, g.AcceptBlocker()), "the blocker is written on the sheet");
            int full = g.S.humans.Count;
            AssertRefuses(app, p, "btn.applicant.accept", g.AcceptBlocker());
            Assert.AreEqual(full, g.S.humans.Count);
        }

        [Test]
        public void Career_ChooseClassThenSpendSkillPoint_ThroughTheFile()
        {
            UiTests.Plat p;
            var app = Kitted(out p);
            var g = app.G;
            Human h = null;
            for (int i = 0; i < g.S.humans.Count; i++) if (!Game.IsKeith(g.S.humans[i])) { h = g.S.humans[i]; break; }
            Assert.NotNull(h);

            // too junior: the Career tab explains, and offers no appointment
            Go(app, p, "people", Game.Ref(h));
            MustTap(app, p, "tab.person.career");
            Assert.IsFalse(g.CanChooseClass(h));
            Assert.AreEqual(0, WithPrefix(app, "btn.class.").Count, "no class on offer below the class level");
            UiTests.Validate(app, "career, too junior");

            for (int guard = 0; guard < 400 && !g.CanChooseClass(h); guard++) g.GiveHumanXp(h, 60, true);
            UiTests.Step(app, p);
            var options = g.ClassOptions(h);
            Assert.Greater(options.Count, 1);
            Assert.AreEqual(options.Count, WithPrefix(app, "btn.class.").Count, "one Appoint button per class the Game offers");
            string pick = options[1].id;
            MustTap(app, p, "btn.class." + pick);
            Assert.AreEqual("", h.cls, "nothing happens until the confirmation is answered");
            MustTap(app, p, "btn.confirm.yes");
            Assert.AreEqual(pick, h.cls);
            UiTests.Validate(app, "career, classed");

            // skills: buttons mirror SkillBlocker exactly
            Assert.Greater(h.skillPts, 0, "a new specialist has a point to spend");
            var cls = HumanData.Class(h.cls);
            string learn = null, refused = null;
            var skillBtns = WithPrefix(app, "btn.skill.");
            Assert.Greater(skillBtns.Count, 0);
            for (int i = 0; i < skillBtns.Count; i++)
            {
                string sid = skillBtns[i].id.Substring("btn.skill.".Length);
                string why = g.SkillBlocker(h, sid);
                Assert.AreEqual(why != null, skillBtns[i].disabled, "skill " + sid + " enabled exactly when the Game allows it");
                if (why == null && learn == null) learn = sid;
                if (why != null && refused == null) refused = sid;
            }
            Assert.NotNull(learn, "something can be learned");
            if (refused != null)
            {
                int before = h.skills.Count;
                AssertRefuses(app, p, "btn.skill." + refused, g.SkillBlocker(h, refused));
                Assert.AreEqual(before, h.skills.Count);
            }
            int pts = h.skillPts, known = h.skills.Count;
            MustTap(app, p, "btn.skill." + learn);
            Assert.AreEqual(pts - 1, h.skillPts);
            Assert.AreEqual(known + 1, h.skills.Count);
            Assert.IsTrue(h.skills.Contains(learn));
            UiTests.Validate(app, "career, one skill learned");
            Assert.NotNull(cls);
        }

        [Test]
        public void Training_EnrolBlocksASecondCourse_AndPaysOutWhenTheTimerEnds()
        {
            UiTests.Plat p;
            var app = Kitted(out p);
            var g = app.G;
            var h = g.S.humans[1];
            string r = Game.Ref(h);
            Go(app, p, "people", r);
            MustTap(app, p, "tab.person.training");

            // every course row mirrors the Game's own list: same blocker, same on/off
            var courses = g.Courses(r);
            Assert.Greater(courses.Count, 0);
            TrainingCourse drill = null;
            for (int i = 0; i < courses.Count; i++)
            {
                string id = "btn.train." + courses[i].id.Replace(':', '.');
                var n = UiTests.Find(app, id);
                Assert.NotNull(n, "a button for course " + courses[i].id);
                Assert.AreEqual(courses[i].blocker != null, n.disabled, "course " + courses[i].id);
                if (courses[i].id == "xp") drill = courses[i];
            }
            Assert.NotNull(drill);
            Assert.IsNull(drill.blocker, "basic drills are open: " + drill.blocker);

            var wallet = Wallet(g);
            int xp = h.xp, level = h.level;
            MustTap(app, p, "btn.train.xp");
            Assert.IsTrue(h.busy.StartsWith("job:"), "the trainee is off duty");
            AssertPaid(g, wallet, drill.cost, "drill fee");
            var job = g.JobOfUnit(r);
            Assert.NotNull(job);
            Assert.AreEqual("train", job.kind);
            double courseSec = drill.sec;
            Assert.AreEqual(courseSec, g.Remaining(job), 1.0, "the course lasts as long as the Game's own sum says");
            UiTests.Validate(app, "training in flight");

            // already on a course: every other course says so
            var again = g.Courses(r);
            for (int i = 0; i < again.Count; i++) Assert.NotNull(again[i].blocker, "no second course while on one");
            AssertRefuses(app, p, "btn.train.xp2", again.Find(c => c.id == "xp2").blocker);
            Assert.AreEqual(1, g.CountJobs("train"));

            Pass(app, p, courseSec + 5);
            Assert.AreEqual("", h.busy);
            Assert.AreEqual(0, g.CountJobs("train"));
            Assert.IsTrue(h.level > level || h.xp > xp, "the course paid out experience");
            UiTests.Validate(app, "training finished");
        }

        [Test]
        public void File_Rename_Favourite_Treat_AndPost_ThroughTheFile()
        {
            UiTests.Plat p;
            var app = Kitted(out p);
            var g = app.G;
            Human h = null, keith = null;
            for (int i = 0; i < g.S.humans.Count; i++) { if (Game.IsKeith(g.S.humans[i])) keith = g.S.humans[i]; else if (h == null) h = g.S.humans[i]; }
            string r = Game.Ref(h);
            Go(app, p, "people", r);

            // rename
            MustTap(app, p, "btn.person.rename");
            UiTests.Find(app, "input.person.name").onChange("Persephone Wolstenholme");
            UiTests.Step(app, p);
            MustTap(app, p, "btn.rename.ok");
            Assert.AreEqual("Persephone Wolstenholme", h.name);
            Assert.IsFalse(app.ModalOpen("rename"));

            // favourite on and off
            MustTap(app, p, "btn.person.fav"); Assert.IsTrue(h.favourite);
            MustTap(app, p, "btn.person.fav"); Assert.IsFalse(h.favourite);

            // post: stand down, then pick a room from the picker; disabled rooms say why
            MustTap(app, p, "tab.person.profile");
            if (h.room >= 0) { MustTap(app, p, "btn.person.unpost"); Assert.AreEqual(-1, h.room); }
            MustTap(app, p, "btn.person.post");
            var rooms = WithPrefix(app, "pick.");
            Assert.Greater(rooms.Count, 0);
            VNode open = null;
            for (int i = 0; i < rooms.Count; i++)
            {
                int roomId = int.Parse(rooms[i].id.Substring(5));
                Assert.AreEqual(g.AssignBlocker(h, g.RoomById(roomId)) != null, rooms[i].disabled, "post picker row " + rooms[i].id);
                if (!rooms[i].disabled && open == null) open = rooms[i];
            }
            Assert.NotNull(open, "somewhere has a vacancy");
            int want = int.Parse(open.id.Substring(5));
            MustTap(app, p, open.id);
            Assert.AreEqual(want, h.room);
            Assert.IsTrue(g.RoomById(want).staff.Contains(h.id));

            // injury: Treat charges TreatCost and shortens the timer as the Game does
            g.Injure(r, 40);
            UiTests.Step(app, p);
            Assert.IsNull(g.TreatBlocker(r), g.TreatBlocker(r));
            long until = h.injuredUntil;
            var wallet = Wallet(g);
            var fee = g.TreatCost(r);
            MustTap(app, p, "btn.person.treat");
            Assert.Less(h.injuredUntil, until);
            AssertPaid(g, wallet, fee, "treatment");
            g.S.res["medicine"] = 0;
            UiTests.Step(app, p);
            Assert.NotNull(g.TreatBlocker(r));
            long still = h.injuredUntil;
            AssertRefuses(app, p, "btn.person.treat", g.TreatBlocker(r));
            Assert.AreEqual(still, h.injuredUntil);

            // dismissal asks first, a "Keep" changes nothing, and the button follows the Game's blocker; Keith is not renamed, ever
            MustTap(app, p, "tab.person.history");
            int staff = g.S.humans.Count;
            Assert.AreEqual(g.DismissBlocker(h) != null, UiTests.Find(app, "btn.person.dismiss").disabled);
            MustTap(app, p, "btn.person.dismiss");
            if (g.DismissBlocker(h) == null) MustTap(app, p, "btn.confirm.no");
            Assert.AreEqual(staff, g.S.humans.Count);
            if (keith != null)
            {
                Go(app, p, "people", Game.Ref(keith));
                MustTap(app, p, "btn.person.rename");
                UiTests.Find(app, "input.person.name").onChange("Sir Keith");
                UiTests.Step(app, p);
                AssertRefuses(app, p, "btn.rename.ok", g.RenameHumanBlocker(keith, "Sir Keith"));
                Assert.IsTrue(Game.IsKeith(keith));
            }
        }

        // ------------------------------------------------------------------ workshop

        [Test]
        public void Workshop_CraftAndSupplies_CostTimeAndBlockersAreTheGames()
        {
            UiTests.Plat p;
            var app = Kitted(out p);
            var g = app.G;
            Go(app, p, "workshop");
            MustTap(app, p, "tab.work.craft");

            // every recipe's Make button mirrors CraftBlocker
            ItemDef can = null, cannot = null;
            foreach (var cat in new[] { "weapon", "armour", "gadget", "cyber", "gear" })
            {
                MustTap(app, p, "tab.craft." + cat);
                for (int i = 0; i < ItemData.All.Count; i++)
                {
                    var d = ItemData.All[i];
                    if (d.slot != cat) continue;
                    MustTap(app, p, "recipe." + d.id);
                    string why = g.CraftBlocker(d);
                    var make = UiTests.Find(app, "btn.craft");
                    Assert.AreEqual(why != null, make.disabled, "Make It for " + d.id);
                    if (why != null) Assert.IsTrue(ShowsText(app, why), "the blocker for " + d.id + " is written on the panel: " + why);
                    if (why == null && can == null) can = d;
                    if (why != null && cannot == null) cannot = d;
                }
            }
            Assert.NotNull(can, "something can be made");
            Assert.NotNull(cannot, "something is still locked");

            MustTap(app, p, "tab.craft." + cannot.slot);
            MustTap(app, p, "recipe." + cannot.id);
            AssertRefuses(app, p, "btn.craft", g.CraftBlocker(cannot));
            Assert.AreEqual(0, g.CountJobs("craft"));

            MustTap(app, p, "tab.craft." + can.slot);
            MustTap(app, p, "recipe." + can.id);
            var wallet = Wallet(g);
            var cost = g.CraftCost(can.cost);
            double sec = g.CraftSeconds(can.craftSec);
            int items = g.S.items.Count;
            MustTap(app, p, "btn.craft");
            Assert.AreEqual(1, g.CountJobs("craft"));
            AssertPaid(g, wallet, cost, "crafting " + can.id);
            Job job = null;
            for (int i = 0; i < g.S.jobs.Count; i++) if (g.S.jobs[i].kind == "craft") job = g.S.jobs[i];
            Assert.AreEqual(sec, g.Remaining(job), 1.0);
            UiTests.Validate(app, "bench busy");

            // unaffordable: the reason is the Game's
            if (g.CraftSlots() > 1)
            {
                foreach (var r in RoomData.Resources) g.S.res[r.id] = 0;
                UiTests.Step(app, p);
                Assert.NotNull(g.CraftBlocker(can));
                AssertRefuses(app, p, "btn.craft", g.CraftBlocker(can));
                Rich(g);
            }
            else AssertRefuses(app, p, "btn.craft", g.CraftBlocker(can));
            Assert.AreEqual(1, g.CountJobs("craft"));

            Pass(app, p, sec + 3);
            Assert.AreEqual(items + 1, g.S.items.Count, "one item, no more");
            Assert.AreEqual(can.id, g.S.items[g.S.items.Count - 1].def);
            Assert.AreEqual(0, g.CountJobs("craft"));

            // supplies
            MustTap(app, p, "tab.work.supplies");
            SupplyDef made = null;
            for (int i = 0; i < ItemData.Supplies.Count; i++)
            {
                var d = ItemData.Supplies[i];
                string why = g.SupplyBlocker(d);
                var b = UiTests.Find(app, "btn.supply." + d.id);
                Assert.NotNull(b, d.id);
                Assert.AreEqual(why != null, b.disabled, "supply " + d.id);
                if (why == null && made == null) made = d;
                else if (why != null) Assert.IsTrue(ShowsText(app, why), why);
            }
            Assert.NotNull(made);
            int stock = g.Stock(made.id);
            wallet = Wallet(g);
            MustTap(app, p, "btn.supply." + made.id);
            AssertPaid(g, wallet, g.CraftCost(made.cost), "supply " + made.id);
            Assert.AreEqual(1, g.CountJobs("craft"));
            Pass(app, p, g.SupplySeconds() + 3);
            Assert.AreEqual(stock + 1, g.Stock(made.id));
        }

        [Test]
        public void Inventory_IssueTakeBackUpgradeSalvage_ConservesItems()
        {
            UiTests.Plat p;
            var app = Kitted(out p);
            var g = app.G;
            var rng = new Rng(11);
            Item weapon = null, armour = null, weapon2 = null;
            for (int i = 0; i < ItemData.All.Count; i++)
            {
                var d = ItemData.All[i];
                if (d.slot == "weapon" && weapon == null) weapon = g.AddItem(d.id, 1, rng);
                else if (d.slot == "weapon" && weapon2 == null) weapon2 = g.AddItem(d.id, 3, rng);
                else if (d.slot == "armour" && armour == null) armour = g.AddItem(d.id, 0, rng);
            }
            Assert.NotNull(weapon); Assert.NotNull(weapon2); Assert.NotNull(armour);
            int count = g.S.items.Count;
            AssertItemsConsistent(g, "at the start");
            Go(app, p, "workshop");
            MustTap(app, p, "tab.work.inventory");
            MustTap(app, p, "tab.inv.all");

            // issue from the inventory: the picker mirrors EquipBlocker
            MustTap(app, p, "item." + weapon.id);
            MustTap(app, p, "btn.item.equip");
            var rows = WithPrefix(app, "pick.h");
            Assert.AreEqual(g.S.humans.Count, rows.Count, "every member of staff is listed");
            string wearer = null;
            for (int i = 0; i < rows.Count; i++)
            {
                string r = rows[i].id.Substring(5);
                Assert.AreEqual(g.EquipBlocker(r, weapon) != null, rows[i].disabled, "wearer row " + r);
                if (!rows[i].disabled && wearer == null) wearer = r;
            }
            Assert.NotNull(wearer);
            MustTap(app, p, "pick." + wearer);
            var h = g.HumanRef(wearer);
            Assert.AreEqual(weapon.id, h.weapon);
            Assert.AreEqual(wearer, weapon.owner);
            Assert.AreEqual(count, g.S.items.Count);
            AssertItemsConsistent(g, "after issuing from the inventory");

            // a second weapon for the same person, from their file: the first comes back to the shelf
            Go(app, p, "people", wearer);
            MustTap(app, p, "tab.person.kit");
            MustTap(app, p, "btn.kit.weapon");
            Assert.NotNull(UiTests.Find(app, "pick.i" + weapon2.id), "the spare weapon is offered");
            Assert.IsNull(UiTests.Find(app, "pick.i" + armour.id), "armour is not offered for the weapon slot");
            MustTap(app, p, "pick.i" + weapon2.id);
            Assert.AreEqual(weapon2.id, h.weapon);
            Assert.AreEqual("", weapon.owner, "the old weapon went back on the shelf");
            Assert.AreEqual(count, g.S.items.Count);
            AssertItemsConsistent(g, "after swapping from the file");
            MustTap(app, p, "btn.kit.armour");
            MustTap(app, p, "pick.i" + armour.id);
            Assert.AreEqual(armour.id, h.armour);
            AssertItemsConsistent(g, "after issuing armour");
            MustTap(app, p, "btn.kit.weapon.off");
            Assert.AreEqual(-1, h.weapon);
            Assert.AreEqual("", weapon2.owner);
            AssertItemsConsistent(g, "after handing the weapon back");

            // take back from the inventory
            Go(app, p, "workshop");
            MustTap(app, p, "tab.work.inventory");
            MustTap(app, p, "item." + armour.id);
            MustTap(app, p, "btn.item.unequip");
            Assert.AreEqual(-1, h.armour);
            Assert.AreEqual("", armour.owner);
            Assert.AreEqual(count, g.S.items.Count);
            AssertItemsConsistent(g, "after Take Back");

            // upgrade to the limit: one level and one ItemUpgradeCost per tap, then the button goes
            MustTap(app, p, "item." + weapon.id);
            var armouryRoom = g.RoomOfDef("armoury");
            Assert.NotNull(armouryRoom);
            for (int lv = 0; lv < Game.MaxItemLevel; lv++)
            {
                Rich(g);
                UiTests.Step(app, p);
                if (g.ItemUpgradeBlocker(weapon) != null)
                {
                    // the Armoury is the limit: the button says so, and nothing is spent
                    var held = Wallet(g);
                    AssertRefuses(app, p, "btn.item.upgrade", g.ItemUpgradeBlocker(weapon));
                    Assert.AreEqual(lv, weapon.level);
                    AssertPaid(g, held, new Dictionary<string, double>(), "a refused upgrade");
                    armouryRoom.level++;                                  // setup: a better Armoury
                    UiTests.Step(app, p);
                }
                Assert.IsNull(g.ItemUpgradeBlocker(weapon), g.ItemUpgradeBlocker(weapon));
                var wallet = Wallet(g);
                var cost = g.ItemUpgradeCost(weapon);
                MustTap(app, p, "btn.item.upgrade");
                Assert.AreEqual(lv + 1, weapon.level);
                AssertPaid(g, wallet, cost, "upgrade to +" + (lv + 1));
            }
            Assert.IsNull(UiTests.Find(app, "btn.item.upgrade"), "no upgrade button at the maximum level");
            Assert.NotNull(g.ItemUpgradeBlocker(weapon));
            UiTests.Validate(app, "item at max level");

            // an upgrade the player cannot pay for says so and does nothing
            MustTap(app, p, "item." + weapon2.id);
            foreach (var r in RoomData.Resources) g.S.res[r.id] = 0;
            UiTests.Step(app, p);
            Assert.NotNull(g.ItemUpgradeBlocker(weapon2));
            AssertRefuses(app, p, "btn.item.upgrade", g.ItemUpgradeBlocker(weapon2));
            Assert.AreEqual(0, weapon2.level);

            // salvage: confirm first, then exactly one item fewer and exactly SalvageYield more
            Assert.IsNull(g.SalvageBlocker(weapon2), g.SalvageBlocker(weapon2));
            var yield = g.SalvageYield(weapon2);
            var before = Wallet(g);
            MustTap(app, p, "btn.item.salvage");
            Assert.AreEqual(count, g.S.items.Count, "nothing is crushed before the confirmation");
            MustTap(app, p, "btn.confirm.no");
            Assert.AreEqual(count, g.S.items.Count);
            MustTap(app, p, "btn.item.salvage");
            MustTap(app, p, "btn.confirm.yes");
            Assert.AreEqual(count - 1, g.S.items.Count);
            Assert.IsNull(g.ItemById(weapon2.id));
            foreach (var kv in yield) Assert.AreEqual(Math.Min(g.Cap(kv.Key), before[kv.Key] + kv.Value), g.Res(kv.Key), 0.001, "salvage yield of " + kv.Key);
            AssertItemsConsistent(g, "after salvage");
            UiTests.Validate(app, "inventory after salvage");
        }

        // ------------------------------------------------------------------ robots

        [Test]
        public void Robots_BuildUpgradeChipPostAndScrap_ThroughTheScreens()
        {
            UiTests.Plat p;
            var app = Kitted(out p);
            var g = app.G;
            Go(app, p, "robots");
            UiTests.Validate(app, "empty bay");

            // every model card mirrors RobotBuildBlocker
            RobotDef can = null, cannot = null;
            for (int i = 0; i < ItemData.Robots.Count; i++)
            {
                var d = ItemData.Robots[i];
                string why = g.RobotBuildBlocker(d);
                var b = UiTests.Find(app, "btn.robot.build." + d.id);
                Assert.NotNull(b, d.id);
                Assert.AreEqual(why != null, b.disabled, "build " + d.id);
                if (why == null && can == null) can = d;
                if (why != null && cannot == null) cannot = d;
            }
            Assert.NotNull(can, "a model can be built");
            if (cannot != null)
            {
                AssertRefuses(app, p, "btn.robot.build." + cannot.id, g.RobotBuildBlocker(cannot));
                Assert.AreEqual(0, g.CountJobs("robot"));
            }
            var wallet = Wallet(g);
            MustTap(app, p, "btn.robot.build." + can.id);
            Assert.AreEqual(1, g.CountJobs("robot"));
            AssertPaid(g, wallet, can.cost, "building a " + can.id);
            UiTests.Validate(app, "assembly line busy");
            Job job = null;
            for (int i = 0; i < g.S.jobs.Count; i++) if (g.S.jobs[i].kind == "robot") job = g.S.jobs[i];
            Pass(app, p, g.Remaining(job) + 3);
            Assert.AreEqual(1, g.S.robots.Count);
            var bot = g.S.robots[0];
            Assert.AreEqual(can.id, bot.model);

            // the unit record
            MustTap(app, p, "robot." + bot.id);
            Assert.AreEqual(Game.Ref(bot), app.Arg);
            MustTap(app, p, "tab.robot.parts");
            Rich(g);
            UiTests.Step(app, p);
            var parts = WithPrefix(app, "btn.part.");
            Assert.Greater(parts.Count, 0);
            string part = parts[0].id.Substring("btn.part.".Length);
            Assert.IsNull(g.PartBlocker(bot, part), g.PartBlocker(bot, part));
            wallet = Wallet(g);
            var pcost = g.PartCost(bot, part);
            int tier = Game.Part(bot, part);
            MustTap(app, p, "btn.part." + part);
            Assert.AreEqual(tier + 1, Game.Part(bot, part));
            AssertPaid(g, wallet, pcost, "part upgrade");
            foreach (var r in RoomData.Resources) g.S.res[r.id] = 0;
            UiTests.Step(app, p);
            AssertRefuses(app, p, "btn.part." + part, g.PartBlocker(bot, part));
            Assert.AreEqual(tier + 1, Game.Part(bot, part));
            Rich(g);

            // personality
            MustTap(app, p, "tab.robot.chip");
            string chip = null;
            var chips = WithPrefix(app, "btn.chip.");
            for (int i = 0; i < chips.Count; i++)
            {
                string cid = chips[i].id.Substring("btn.chip.".Length);
                string real = cid == "default" ? "" : cid;
                Assert.AreEqual(g.ChipBlocker(bot, real) != null, chips[i].disabled, "chip " + cid);
                if (!chips[i].disabled && chip == null && real != "") chip = real;
            }
            Assert.NotNull(chip, "a chip can be installed");
            MustTap(app, p, "btn.chip." + chip);
            Tap(app, p, "btn.confirm.yes");
            Assert.AreEqual(chip, bot.chip);
            UiTests.Validate(app, "chip installed");

            // posting and recall
            MustTap(app, p, "tab.robot.service");
            MustTap(app, p, "btn.robot.post");
            var rooms = WithPrefix(app, "pick.");
            VNode open = null;
            for (int i = 0; i < rooms.Count; i++) if (!rooms[i].disabled) { open = rooms[i]; break; }
            Assert.NotNull(open, "somewhere will take a robot");
            int roomId = int.Parse(open.id.Substring(5));
            MustTap(app, p, open.id);
            Assert.AreEqual(roomId, bot.room);
            MustTap(app, p, "btn.robot.recall");
            Assert.AreEqual(-1, bot.room);

            // debugging: only offered when there is something to debug, at ServiceCost
            Assert.AreEqual(g.ServiceBlocker(bot) != null, UiTests.Find(app, "btn.robot.service").disabled);
            bot.glitch = 60;
            UiTests.Step(app, p);
            Assert.IsNull(g.ServiceBlocker(bot), g.ServiceBlocker(bot));
            wallet = Wallet(g);
            var scost = g.ServiceCost(bot);
            MustTap(app, p, "btn.robot.service");
            Assert.Less(bot.glitch, 60f);
            AssertPaid(g, wallet, scost, "debugging");

            // rename, then the scrapheap (confirmed), which returns to the bay
            MustTap(app, p, "btn.robot.rename");
            UiTests.Find(app, "input.robot.name").onChange("Kevin");
            UiTests.Step(app, p);
            MustTap(app, p, "btn.rename.ok");
            Assert.AreEqual("Kevin", bot.name);
            Assert.IsNull(g.ScrapBlocker(bot), g.ScrapBlocker(bot));
            MustTap(app, p, "btn.robot.scrap");
            Assert.AreEqual(1, g.S.robots.Count, "nothing is scrapped before the confirmation");
            MustTap(app, p, "btn.confirm.yes");
            Assert.AreEqual(0, g.S.robots.Count);
            Assert.AreEqual("robots", app.CurrentScreen);
            Assert.IsNull(g.RobotRef(app.Arg), "the record of a scrapped robot is not left on screen");
            UiTests.Validate(app, "bay after scrapping");
        }

        // ------------------------------------------------------------------ research

        [Test]
        public void Research_TreeStatesAndBlockers_AreTheGames()
        {
            UiTests.Plat p;
            var app = Kitted(out p);
            var g = app.G;
            Go(app, p, "research");
            // every project has a card; its sheet's button is live exactly when ResearchBlocker is null
            for (int i = 0; i < ResearchData.All.Count; i++)
            {
                var d = ResearchData.All[i];
                MustTap(app, p, "research." + d.id);
                string state = g.ResearchState(d);
                var start = UiTests.Find(app, "btn.research.start");
                if (state == "done" || state == "active") { Assert.IsNull(start, d.id + " is " + state + ": nothing to start"); continue; }
                Assert.NotNull(start, d.id);
                string why = g.ResearchBlocker(d);
                Assert.AreEqual(why != null, start.disabled, "Begin Research for " + d.id + " (" + why + ")");
                if (why != null) Assert.IsTrue(ShowsText(app, why), "the blocker for " + d.id + " is written on the sheet: " + why);
            }
            // locked: refuses with the Game's words
            var locked = ResearchData.Get("inf_3");
            Assert.AreEqual("locked", g.ResearchState(locked));
            MustTap(app, p, "research.inf_3");
            AssertRefuses(app, p, "btn.research.start", g.ResearchBlocker(locked));
            // cannot afford
            var first = ResearchData.Get("res_1");
            g.S.res["data"] = 0;
            MustTap(app, p, "research.res_1");
            Assert.NotNull(g.ResearchBlocker(first));
            AssertRefuses(app, p, "btn.research.start", g.ResearchBlocker(first));
            Assert.AreEqual(0, g.CountJobs("research"));
        }

        [Test]
        public void Research_StartFinishCelebrate_AndTheUnlockAppearsInTheWorkshop()
        {
            UiTests.Plat p;
            var app = Kitted(out p);
            var g = app.G;
            // what Proper Tools gates, according to the data
            SupplyDef gated = null;
            for (int i = 0; i < ItemData.Supplies.Count; i++) if (ItemData.Supplies[i].unlock == "inf_2") gated = ItemData.Supplies[i];
            Assert.NotNull(gated, "a supply is gated by inf_2");
            Assert.IsFalse(g.Researched("inf_2"));
            Go(app, p, "workshop");
            MustTap(app, p, "tab.work.supplies");
            Assert.IsTrue(UiTests.Find(app, "btn.supply." + gated.id).disabled, "locked before the research");

            Go(app, p, "research");
            foreach (var id in new[] { "inf_1", "inf_2" })
            {
                if (g.Researched(id)) continue;
                var d = ResearchData.Get(id);
                Rich(g);
                MustTap(app, p, "research." + id);
                Assert.IsTrue(app.ModalOpen("research"));
                Assert.IsNull(g.ResearchBlocker(d), g.ResearchBlocker(d));
                var wallet = Wallet(g);
                var cost = g.ResearchCost(d);
                double sec = g.ResearchSeconds(d);
                MustTap(app, p, "btn.research.start");
                Assert.IsTrue(g.IsResearching(id));
                AssertPaid(g, wallet, cost, "research " + id);
                Job job = null;
                for (int i = 0; i < g.S.jobs.Count; i++) if (g.S.jobs[i].kind == "research") job = g.S.jobs[i];
                Assert.AreEqual(sec, g.Remaining(job), 1.0, "the project takes as long as the sheet said");
                Assert.IsNull(UiTests.Find(app, "btn.research.start"), "an active project cannot be started twice");
                UiTests.Validate(app, "research in progress " + id);
                if (g.ResearchSlots() == 1)
                {
                    MustTap(app, p, "research.res_1");
                    AssertRefuses(app, p, "btn.research.start", g.ResearchBlocker(ResearchData.Get("res_1")));
                }
                app.CloseAllModals();
                Pass(app, p, sec + 3);
                Assert.IsTrue(g.Researched(id), id + " finished");
                app.Render(); UiTests.Step(app, p);                       // the screen notices on its next draw
                Assert.IsTrue(app.ModalOpen("research.done"), "the screen announces the finished project");
                Assert.IsTrue(ShowsText(app, d.name));
                UiTests.Validate(app, "research celebration " + id);
                MustTap(app, p, "btn.research.ok");
                Assert.IsFalse(app.ModalOpen("research.done"));
                UiTests.Step(app, p);
                Assert.IsFalse(app.ModalOpen("research.done"), "announced once");
            }

            // the sheet now lists what it unlocked, and the Workshop will make it
            MustTap(app, p, "research.inf_2");
            Assert.IsTrue(ShowsText(app, gated.name), "the sheet names " + gated.name);
            Go(app, p, "workshop");
            MustTap(app, p, "tab.work.supplies");
            Rich(g);
            UiTests.Step(app, p);
            Assert.AreEqual(g.SupplyBlocker(gated) != null, UiTests.Find(app, "btn.supply." + gated.id).disabled);
            Assert.IsNull(g.SupplyBlocker(gated), "Proper Tools unlocked " + gated.name + ": " + g.SupplyBlocker(gated));
        }

        // ------------------------------------------------------------------ navigation

        [Test]
        public void Files_AreTheirOwnPages_AndBackReturnsToTheList()
        {
            UiTests.Plat p;
            var app = Kitted(out p);
            var g = app.G;
            g.AddRobot(ItemData.Robots[0].id, new Rng(1));
            Go(app, p, "people");
            int depth = app.StackDepth;
            var h = g.S.humans[0];
            MustTap(app, p, "person." + h.id);
            Assert.AreEqual("people", app.CurrentScreen);
            Assert.AreEqual(Game.Ref(h), app.Arg);
            Assert.AreEqual(depth + 1, app.StackDepth);
            MustTap(app, p, "btn.person.next");
            Assert.AreNotEqual(Game.Ref(h), app.Arg);
            Assert.AreEqual(depth + 1, app.StackDepth, "paging through files does not pile them up");
            Back(app, p);
            Assert.AreEqual(depth, app.StackDepth);
            Assert.NotNull(UiTests.Find(app, "btn.people.sort"), "back on the roster");

            Go(app, p, "robots");
            depth = app.StackDepth;
            MustTap(app, p, "robot." + g.S.robots[0].id);
            Assert.AreEqual(depth + 1, app.StackDepth);
            Back(app, p);
            Assert.AreEqual(depth, app.StackDepth);
            Assert.NotNull(UiTests.Find(app, "robot." + g.S.robots[0].id));

            // the owner shortcut in the inventory opens that person's file, and Back returns to the Workshop
            var it = g.AddItem(ItemData.All[0].id, 0, new Rng(2));
            string who = null;
            for (int i = 0; i < g.S.humans.Count && who == null; i++) if (g.EquipBlocker(Game.Ref(g.S.humans[i]), it) == null) who = Game.Ref(g.S.humans[i]);
            Assert.NotNull(who);
            Assert.IsTrue(g.Equip(who, it.id));
            Go(app, p, "workshop");
            MustTap(app, p, "tab.work.inventory");
            MustTap(app, p, "tab.inv.all");
            MustTap(app, p, "item." + it.id);
            MustTap(app, p, "btn.item.owner");
            Assert.AreEqual("people", app.CurrentScreen);
            Assert.AreEqual(who, app.Arg);
            Back(app, p);
            Assert.AreEqual("workshop", app.CurrentScreen);
        }

        [Test]
        public void DismissingFromAFile_ReturnsToTheRosterItCameFrom()
        {
            UiTests.Plat p;
            var app = Kitted(out p);
            var g = app.G;
            app.Reset("facility"); UiTests.Step(app, p);
            Assert.IsTrue(app.Go("people")); UiTests.Step(app, p);
            Human h = null;
            for (int i = 0; i < g.S.humans.Count && h == null; i++) if (g.DismissBlocker(g.S.humans[i]) == null) h = g.S.humans[i];
            Assert.NotNull(h, "somebody who may be dismissed");
            MustTap(app, p, "person." + h.id);
            Assert.AreEqual(3, app.StackDepth);
            MustTap(app, p, "tab.person.history");
            MustTap(app, p, "btn.person.dismiss");
            MustTap(app, p, "btn.confirm.yes");
            Assert.IsFalse(g.S.humans.Contains(h));
            Assert.AreEqual("people", app.CurrentScreen);
            Assert.AreEqual("", app.Arg);
            Assert.AreEqual(2, app.StackDepth, "no second copy of the roster to Back through");
            Back(app, p);
            Assert.AreEqual("facility", app.CurrentScreen);
        }

        static bool SaysNew(VNode n)
        {
            var all = new List<VNode>();
            UiTests.Flatten(n, all);
            for (int i = 0; i < all.Count; i++) if (all[i].text == "NEW") return true;
            return false;
        }

        [Test]
        public void Workshop_TappingAnItemClearsNew_AndTheOwnerShortcutOpensASpecimensDossier()
        {
            UiTests.Plat p;
            var app = Kitted(out p);
            var g = app.G;
            var a = TestKit.AddAlien(g, SpeciesData.All[0].id, 41);
            ItemDef gear = null;
            for (int i = 0; i < ItemData.All.Count && gear == null; i++) if (ItemData.All[i].slot == "gear") gear = ItemData.All[i];
            Assert.NotNull(gear);
            var it = g.AddItem(gear.id, 0, new Rng(3));
            Assert.NotNull(it);
            Assert.IsTrue(it.isNew);

            // the NEW badge goes once the item has been looked at, even when it was already the selected tile
            Go(app, p, "workshop");
            MustTap(app, p, "tab.work.inventory");
            MustTap(app, p, "tab.inv.all");
            Assert.IsTrue(SaysNew(UiTests.Find(app, "item." + it.id)), "fresh off the bench");
            MustTap(app, p, "item." + it.id);
            Assert.IsFalse(it.isNew);
            Assert.IsFalse(SaysNew(UiTests.Find(app, "item." + it.id)), "seen");

            // specimen gear: the owner shortcut opens that specimen's dossier, not the roster
            Assert.IsNull(g.EquipBlocker(Game.Ref(a), it));
            Assert.IsTrue(g.Equip(Game.Ref(a), it.id));
            UiTests.Step(app, p);
            MustTap(app, p, "item." + it.id);
            MustTap(app, p, "btn.item.owner");
            Assert.AreEqual("specimens", app.CurrentScreen);
            Assert.NotNull(UiTests.Find(app, "btn.spec.rename"), "the dossier, not the roster");
            Assert.AreEqual(a.id.ToString(), app.Arg);
            // the label holds what RenameAlien keeps, and no more
            MustTap(app, p, "btn.spec.rename");
            var input = UiTests.Find(app, "input.spec.name");
            Assert.NotNull(input);
            Assert.AreEqual(18, input.maxLength);
        }
    }
}
