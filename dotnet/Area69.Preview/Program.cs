using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Text.Json;
using Area69.Art;
using Area69.UI;

namespace Area69.Preview
{
    /// <summary>
    /// AREA 69 headless preview host.
    ///   dotnet run --project Area69.Preview -- --port 5069 [--width 1280] [--seed N] [--fresh] [--dir path]
    ///   dotnet run --project Area69.Preview -- --shot facility --out file.html [--width 1280] [--skiptutorial]
    /// One UiApp, one fake platform, one thread: every request is handled in order on the "main thread".
    /// </summary>
    static class Program
    {
        static UiApp app;
        static FakePlatform plat;
        static Rendered last = new Rendered();
        static int renderedVersion = -1;
        static readonly List<string> errors = new List<string>();
        static readonly List<string> artErrors = new List<string>();
        static DateTime lastFrame = DateTime.UtcNow;
        static uint seed;
        static string dir;
        static float width = 1280;
        static DateTime? clockBase;

        static string Arg(string[] a, string name, string fallback)
        {
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return fallback;
        }
        static bool Flag(string[] a, string name) { return Array.IndexOf(a, name) >= 0; }

        static string FindRepoFile(string relative)
        {
            string d = AppContext.BaseDirectory;
            for (int i = 0; i < 8 && d != null; i++)
            {
                string p = Path.Combine(d, relative);
                if (Directory.Exists(p) || File.Exists(p)) return p;
                d = Path.GetDirectoryName(d.TrimEnd(Path.DirectorySeparatorChar));
            }
            d = Directory.GetCurrentDirectory();
            for (int i = 0; i < 8 && d != null; i++)
            {
                string p = Path.Combine(d, relative);
                if (Directory.Exists(p) || File.Exists(p)) return p;
                d = Path.GetDirectoryName(d);
            }
            return relative;
        }

        static int Main(string[] args)
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
            Html.FontDir = FindRepoFile(Path.Combine("Assets", "Area69", "Resources", "Fonts"));
            string dotnetDir = Path.GetDirectoryName(FindRepoFile(Path.Combine("dotnet", "Directory.Build.props"))) ?? ".";
            dir = Arg(args, "--dir", Path.Combine(dotnetDir, "out", "preview"));
            width = float.Parse(Arg(args, "--width", "1280"), CultureInfo.InvariantCulture);
            seed = uint.Parse(Arg(args, "--seed", "0"), CultureInfo.InvariantCulture);
            if (Flag(args, "--fresh") && Directory.Exists(dir)) Directory.Delete(dir, true);

            string shot = Arg(args, "--shot", null);
            if (shot != null) return Shot(shot, Arg(args, "--out", shot + ".html"), Flag(args, "--skiptutorial"));

            NewApp();
            int port = int.Parse(Arg(args, "--port", "5069"), CultureInfo.InvariantCulture);
            var listener = new HttpListener();
            listener.Prefixes.Add("http://127.0.0.1:" + port + "/");
            listener.Prefixes.Add("http://localhost:" + port + "/");
            listener.Start();
            Console.WriteLine("AREA 69 preview on http://localhost:" + port + "/  (saves in " + dir + ")");
            while (true)
            {
                HttpListenerContext ctx;
                try { ctx = listener.GetContext(); } catch (Exception) { break; }
                try { Handle(ctx); }
                catch (Exception e)
                {
                    Fail("request " + ctx.Request.Url.PathAndQuery, e);
                    try { Send(ctx, 500, "text/plain", e.ToString()); } catch (Exception) { }
                }
                if (plat.Quitted && Flag(args, "--exit-on-quit")) break;
            }
            return 0;
        }

        static void NewApp()
        {
            plat = new FakePlatform(dir);
            plat.FixedStart = clockBase;
            app = new UiApp(plat);
            app.CanvasWidth = width;
            app.SeedOverride = seed;
            app.Start();
            renderedVersion = -1;
            lastFrame = DateTime.UtcNow;
        }

        static int Shot(string screen, string outFile, bool skipTutorial)
        {
            dir = Path.Combine(Path.GetTempPath(), "a69shot-" + Guid.NewGuid().ToString("N"));
            NewApp();
            if (screen != "title")
            {
                app.StartNewGame(UiApp.Slots[0], "AREA 69", "standard");
                if (skipTutorial && app.G != null) app.G.SkipTutorial();
                if (screen != "facility") app.Go(screen);
            }
            app.Frame(0.05);
            var tree = app.Render();
            File.WriteAllText(outFile, Html.Standalone(tree, app.CanvasWidth, UiApp.CanvasHeight, "AREA 69: " + screen));
            Console.WriteLine("wrote " + outFile);
            try { Directory.Delete(dir, true); } catch (Exception) { }
            return 0;
        }

        static void Fail(string where, Exception e)
        {
            string msg = where + ": " + e;
            errors.Add(msg);
            if (errors.Count > 100) errors.RemoveAt(0);
            Console.Error.WriteLine(msg);
        }

        static void Send(HttpListenerContext ctx, int status, string type, string body)
        {
            byte[] data = Encoding.UTF8.GetBytes(body ?? "");
            ctx.Response.StatusCode = status;
            ctx.Response.ContentType = type + "; charset=utf-8";
            ctx.Response.Headers["Cache-Control"] = "no-store";
            ctx.Response.ContentLength64 = data.Length;
            ctx.Response.OutputStream.Write(data, 0, data.Length);
            ctx.Response.OutputStream.Close();
        }

        static void Frame(double dt)
        {
            plat.RunDeferred();
            app.Frame(dt);
        }

        static void RealFrame()
        {
            var now = DateTime.UtcNow;
            double dt = Math.Min(1.0, Math.Max(0, (now - lastFrame).TotalSeconds));
            lastFrame = now;
            Frame(dt);
        }

        static void EnsureRendered()
        {
            if (app.Version == renderedVersion) return;
            // A render may itself bump Version (theme change); loop until it is stable, but never forever.
            for (int i = 0; i < 4; i++)
            {
                int v = app.Version;
                var tree = app.Render();
                last = Html.Render(tree, app.Time);
                renderedVersion = v;
                for (int k = 0; k < last.artErrors.Count; k++) if (!artErrors.Contains(last.artErrors[k])) { artErrors.Add(last.artErrors[k]); Console.Error.WriteLine("art: " + last.artErrors[k]); }
                if (app.Version == v) break;
            }
        }

        /// <summary>The standard reply: the version, and the HTML when the client does not have it yet.</summary>
        static void Reply(HttpListenerContext ctx, int clientVersion)
        {
            EnsureRendered();
            var sb = new StringBuilder(last.html.Length + 256);
            sb.Append("{\"version\":").Append(renderedVersion).Append(",\"width\":").Append(((int)app.CanvasWidth).ToString(CultureInfo.InvariantCulture));
            if (plat.PendingPurchase != null) sb.Append(",\"purchase\":").Append(JsonSerializer.Serialize(plat.PendingPurchase));
            if (plat.Quitted) sb.Append(",\"quit\":true");
            if (clientVersion != renderedVersion) sb.Append(",\"html\":").Append(JsonSerializer.Serialize(last.html));
            sb.Append('}');
            Send(ctx, 200, "application/json", sb.ToString());
        }

        static int EventSize(EventDef e)
        {
            int n = (e.text ?? "").Length + (e.title ?? "").Length;
            for (int i = 0; i < e.choices.Count; i++) n += 60 + (e.choices[i].label ?? "").Length + (e.choices[i].cost.Count > 0 ? 30 : 0) + (e.choices[i].checkRole != "" ? 60 : 0);
            return n;
        }

        static int Int(string s, int fallback) { int v; return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : fallback; }

        static VNode FindById(string id)
        {
            for (int i = 0; i < last.ids.Count; i++)
                if (last.ids[i][0] == id)
                {
                    string c = last.ids[i][3];
                    if (c.StartsWith("i")) return last.inputs[Int(c.Substring(1), 0)];
                    int idx = Int(c, -1);
                    return idx >= 0 ? last.clickable[idx] : null;
                }
            return null;
        }

        static void Handle(HttpListenerContext ctx)
        {
            var req = ctx.Request;
            string path = req.Url.AbsolutePath;
            var q = req.QueryString;
            int cv = Int(q["v"], -2);

            if (path == "/") { Send(ctx, 200, "text/html", Html.Page()); return; }
            if (path.StartsWith("/fonts/"))
            {
                string file = Path.Combine(Html.FontDir, Path.GetFileName(path));
                if (!File.Exists(file)) { Send(ctx, 404, "text/plain", "no such font"); return; }
                byte[] data = File.ReadAllBytes(file);
                ctx.Response.ContentType = "font/ttf";
                ctx.Response.Headers["Cache-Control"] = "max-age=3600";
                ctx.Response.ContentLength64 = data.Length;
                ctx.Response.OutputStream.Write(data, 0, data.Length);
                ctx.Response.OutputStream.Close();
                return;
            }
            if (path == "/favicon.ico") { Send(ctx, 204, "text/plain", ""); return; }

            string body = "";
            if (req.HasEntityBody) using (var r = new StreamReader(req.InputStream, Encoding.UTF8)) body = r.ReadToEnd();

            switch (path)
            {
                case "/api/frame": RealFrame(); Reply(ctx, cv); return;
                case "/api/size":
                {
                    float w = float.Parse(q["w"] ?? "1280", CultureInfo.InvariantCulture);
                    app.CanvasWidth = Math.Max(1280, Math.Min(1680, w));
                    if (q["sl"] != null) app.SafeLeft = float.Parse(q["sl"], CultureInfo.InvariantCulture);
                    if (q["sr"] != null) app.SafeRight = float.Parse(q["sr"], CultureInfo.InvariantCulture);
                    if (q["st"] != null) app.SafeTop = float.Parse(q["st"], CultureInfo.InvariantCulture);
                    if (q["sb"] != null) app.SafeBottom = float.Parse(q["sb"], CultureInfo.InvariantCulture);
                    RealFrame(); Reply(ctx, cv); return;
                }
                case "/api/click":
                {
                    EnsureRendered();
                    VNode n = null;
                    if (q["id"] != null) n = FindById(q["id"]);
                    else if (cv == renderedVersion) { int idx = Int(q["c"], -1); if (idx >= 0 && idx < last.clickable.Count) n = last.clickable[idx]; }
                    if (q["id"] != null && n == null) { Send(ctx, 404, "text/plain", "no clickable node with id " + q["id"]); return; }
                    if (n != null && n.onClick != null)
                    {
                        // as on device: only Buttons make the default click sound; a Box with onClick is silent
                        if (!n.disabled && n.kind == NodeKind.Button && n.sfx != "") plat.Sfx(n.sfx ?? "ui_tap");
                        else if (!n.disabled && !string.IsNullOrEmpty(n.sfx)) plat.Sfx(n.sfx);
                        n.onClick();
                    }
                    RealFrame(); Reply(ctx, cv); return;
                }
                case "/api/input":
                {
                    EnsureRendered();
                    VNode n = null;
                    if (q["id"] != null) n = FindById(q["id"]);
                    else if (cv == renderedVersion) { int idx = Int(q["c"], -1); if (idx >= 0 && idx < last.inputs.Count) n = last.inputs[idx]; }
                    if (n != null && n.onChange != null) n.onChange(body.Length > n.maxLength ? body.Substring(0, n.maxLength) : body);
                    RealFrame(); Reply(ctx, cv); return;
                }
                case "/api/back": { bool handled = app.OnBack(); if (!handled) plat.Quit(); RealFrame(); Reply(ctx, cv); return; }
                case "/api/pause": { app.OnPause(q["p"] == "1"); RealFrame(); Reply(ctx, cv); return; }
                case "/api/purchase": { plat.ResolvePurchase(q["ok"] == "1"); RealFrame(); RealFrame(); Reply(ctx, cv); return; }
                case "/api/skip":
                {
                    // Advance the fake clock. Default: in steps under five minutes so the game treats it as "playing"
                    // (timers finish, signals fire). away=1: one jump, as if the app had been closed (offline catch-up).
                    double seconds = double.Parse(q["seconds"] ?? "60", CultureInfo.InvariantCulture);
                    if (q["away"] == "1") { app.OnPause(true); plat.SkipMs += (long)(seconds * 1000); app.OnPause(false); Frame(0.05); }
                    else
                    {
                        double step = Math.Max(1, Math.Min(240, seconds / 400.0 < 30 ? 30 : seconds / 400.0));
                        double left = seconds;
                        while (left > 0.0001) { double d = Math.Min(step, left); plat.SkipMs += (long)(d * 1000); left -= d; Frame(Math.Min(d, 0.6)); }
                    }
                    lastFrame = DateTime.UtcNow;
                    Reply(ctx, cv); return;
                }
                case "/api/give":
                {
                    if (app.G == null) { Send(ctx, 409, "text/plain", "no game running"); return; }
                    string res = q["res"] ?? "scrap"; double n = double.Parse(q["n"] ?? "100", CultureInfo.InvariantCulture);
                    if (res == "all") foreach (var r in RoomData.Resources) app.G.Gain(r.id, n, true);
                    else if (RoomData.Res(res) != null) app.G.Gain(res, n, true);
                    else app.G.AddStock(res, (int)n);
                    app.G.Touch();
                    Frame(0.02); Reply(ctx, cv); return;
                }
                case "/api/cheat":
                {
                    if (app.G == null) { Send(ctx, 409, "text/plain", "no game running"); return; }
                    switch (q["do"])
                    {
                        case "skiptutorial": app.G.SkipTutorial(); break;
                        case "save": app.SaveNow(); break;
                        case "go": app.Go(q["screen"] ?? "facility", q["arg"]); break;
                        case "home": app.Home(); break;
                        case "say": app.Say(q["text"] ?? "Testing.", q["ctx"] ?? ""); break;
                        case "toast": app.Toast(q["text"] ?? "Testing.", q["tone"] ?? "info"); break;
                        case "damage": { var room = app.G.RoomOfDef(q["room"] ?? "hydro"); if (room != null) app.G.DamageRoom(room, Int(q["n"], 40)); break; }
                        case "recruit": app.G.RecruitNow(app.G.R); break;
                        case "alien": { var a = app.G.NewAlien(q["species"] ?? "goblin", app.G.R, "the preview", 1); if (a != null) app.G.AddAlien(a, true); break; }
                        case "event": app.G.FireEvent(q["id"] ?? ""); break;
                        case "staffkit": CheatsStaff.Kit(app, q["kit"] ?? "mid", ms => { plat.SkipMs += ms; Frame(0.05); }); break;
                        case "labkit": CheatsGenetics.Kit(app, q["kit"] ?? "mid", () => { plat.SkipMs += 1000; Frame(0.05); }); break;
                        case "missionkit": CheatsMissions.Kit(app, q["kit"] ?? "rooms", q, ms => { plat.SkipMs += ms; Frame(0.05); }); break;
                        case "pref": CheatsGenetics.Pref(app, q["k"], q["v"]); break;
                        case "sharefails": plat.ShareFails = q["v"] == "1"; break;
                        // ---- bureau screens (incidents, shop, run-over)
                        case "runover":
                        {
                            var end = typeof(Game).GetMethod("EndRun", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                            if (end != null) end.Invoke(app.G, new object[] { q["reason"] ?? "The preview host pulled the plug." });
                            break;
                        }
                        case "eventbig":    // fires the n-th wordiest event (0 = longest) if its cast can be bound right now
                        {
                            var evs = new List<EventDef>(ContentRegistry.Events);
                            evs.Sort((x, y) => EventSize(y).CompareTo(EventSize(x)));
                            int n = Int(q["n"], 0);
                            if (n >= 0 && n < evs.Count) app.G.FireEvent(evs[n].id);
                            break;
                        }
                        case "store": plat.StoreOff = q["on"] == "0"; app.Version++; break;
                        case "roomlevel":   // sets a room's level outright (the Command Centre gates half the game)
                        {
                            var room = app.G.RoomOfDef(q["room"] ?? "command");
                            if (room != null) { room.level = Math.Max(1, Int(q["n"], 2)); app.G.Touch(); }
                            break;
                        }
                        default: Send(ctx, 400, "text/plain", "unknown cheat"); return;
                    }
                    Frame(0.02); Reply(ctx, cv); return;
                }
                case "/api/reset":
                {
                    if (q["wipe"] == "1" && Directory.Exists(dir)) Directory.Delete(dir, true);
                    if (q["seed"] != null) seed = uint.Parse(q["seed"], CultureInfo.InvariantCulture);
                    // clock=2026-03-02T08:30:00 pins the fake device clock for this and later resets; clock=real unpins it
                    if (q["clock"] != null) clockBase = q["clock"] == "real" ? (DateTime?)null : DateTime.Parse(q["clock"], CultureInfo.InvariantCulture);
                    errors.Clear(); artErrors.Clear();
                    NewApp();
                    if (q["boot"] != "1") app.SkipBoot();      // scripted resets go straight to the title; boot=1 keeps the boot card
                    Reply(ctx, -2); return;
                }
                case "/api/staffstate": Send(ctx, 200, "application/json", CheatsStaff.StateJson(app)); return;
                case "/api/state": EnsureRendered(); Send(ctx, 200, "application/json", StateJson()); return;
                case "/api/log":
                    Send(ctx, 200, "application/json", JsonSerializer.Serialize(new Dictionary<string, object> { { "errors", errors }, { "artErrors", artErrors }, { "platform", plat.Log }, { "music", plat.MusicNow }, { "notifications", plat.Scheduled.Count } }));
                    return;
                case "/api/tree":
                {
                    EnsureRendered();
                    var list = new List<Dictionary<string, object>>();
                    for (int i = 0; i < last.ids.Count; i++)
                        list.Add(new Dictionary<string, object> { { "id", last.ids[i][0] }, { "kind", last.ids[i][1] }, { "disabled", last.ids[i][2] == "1" }, { "clickable", last.ids[i][3] != "-1" } });
                    Send(ctx, 200, "application/json", JsonSerializer.Serialize(list));
                    return;
                }
                case "/api/html": EnsureRendered(); Send(ctx, 200, "text/html", last.html); return;
                default: Send(ctx, 404, "text/plain", "not found"); return;
            }
        }

        static string StateJson()
        {
            var d = new Dictionary<string, object>();
            d["version"] = app.Version;
            d["screen"] = app.CurrentScreen;
            d["arg"] = app.Arg;
            d["stack"] = app.StackDepth;
            d["modal"] = app.TopModal;
            d["modals"] = app.ModalCount;
            d["toasts"] = app.ToastCount;
            d["lastToast"] = app.LastToast;
            d["dave"] = app.DaveLineOnScreen;
            d["daveWaiting"] = app.DaveWaiting;
            d["daveDropped"] = app.DaveDropped;
            d["ceremony"] = app.CeremonyNow;
            d["toastsSuppressed"] = app.ToastsSuppressed;
            d["interstitials"] = plat.Interstitials;
            d["time"] = app.Time;
            d["width"] = app.CanvasWidth;
            d["nodes"] = last.nodes;
            d["music"] = plat.MusicNow;
            d["slot"] = app.Slot;
            d["saves"] = app.SaveCount;
            d["errors"] = errors.Count;
            d["artErrors"] = artErrors.Count;
            d["tutorialHighlight"] = app.TutorialHighlight;
            var g = app.G;
            d["inGame"] = g != null;
            if (g != null)
            {
                var S = g.S;
                d["facility"] = S.facilityName; d["mode"] = S.mode; d["day"] = S.day.survivalDay; d["runOver"] = S.runOver;
                d["tutorial"] = g.TutorialStep != null ? g.TutorialStep.id : "done";
                d["tutorialTarget"] = g.TutorialStep != null ? g.TutorialStep.target : "";
                d["tutorialIndex"] = S.tutorial;
                var res = new Dictionary<string, double>();
                foreach (var r in RoomData.Resources) res[r.id] = Math.Floor(g.Res(r.id));
                d["res"] = res;
                d["stock"] = S.stock;
                var rooms = new List<object>();
                foreach (var r in S.facility.rooms) rooms.Add(new Dictionary<string, object> { { "id", r.id }, { "def", r.def }, { "x", r.x }, { "y", r.y }, { "level", r.level }, { "state", r.state }, { "staff", r.staff.Count }, { "damage", r.damage } });
                d["rooms"] = rooms;
                var jobs = new List<object>();
                foreach (var j in S.jobs) jobs.Add(new Dictionary<string, object> { { "id", j.id }, { "kind", j.kind }, { "room", j.room }, { "x", j.x }, { "y", j.y }, { "left", g.Remaining(j) }, { "done", j.done } });
                d["jobs"] = jobs;
                d["dug"] = S.facility.dug;
                d["depth"] = g.Depth; d["maxDepth"] = g.MaxDepth;
                d["humans"] = S.humans.Count; d["aliens"] = S.aliens.Count; d["robots"] = S.robots.Count; d["applicants"] = S.applicants.Count;
                d["crews"] = g.BuildCrews; d["busyCrews"] = g.BusyCrews;
                d["battle"] = S.battle != null ? S.battle.kind : "";
                d["expeditions"] = S.expeditions.Count;
                d["incidents"] = g.PendingIncidentCount();
                d["away"] = S.away != null;
                d["extinctionIn"] = g.DaysToExtinction();
                d["extinctionsSurvived"] = S.day.extinctionsSurvived;
                d["score"] = g.Score();
                d["sessions"] = S.monet.sessions;
                d["owned"] = S.monet.owned;
                d["dailySeen"] = S.daily.reportSeen;
                d["logCount"] = S.log.Count;
                var roster = new List<string>();
                foreach (var h in S.humans) roster.Add("h" + h.id + ":" + h.name + ":L" + h.level + ":" + h.cls + ":" + h.room);
                foreach (var a in S.aliens) roster.Add("a" + a.id + ":" + a.name + ":" + a.species + ":L" + a.level + ":" + Kit.GenomeKey(a.genome));
                foreach (var r in S.robots) roster.Add("r" + r.id + ":" + r.name + ":" + r.model + ":L" + r.level);
                d["roster"] = roster;
                var research = new List<string>(S.research.done); research.Sort();
                d["research"] = research;
                d["items"] = S.items.Count;
            }
            return JsonSerializer.Serialize(d);
        }
    }
}
