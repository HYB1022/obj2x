using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Obj2x.UI;

// 개발용: 2초 기다린 뒤 3초 동안 프레임 간격을 재서 파일로 남긴다 (BusDepot --fps [--page about])
// step이 있으면 재는 동안 0.4초마다 불러서 페이지 전환 같은 애니메이션을 일으킨다 (--fps nav)
public static class FrameMeter {
    public static void Start(Window w, string path, Action step) {
        List<double> t = new(), steps = new();
        System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
        bool rec = false;
        void frame(TimeSpan ts) { if (!rec) return; t.Add(sw.Elapsed.TotalMilliseconds); w.RequestAnimationFrame(frame); }
        DispatcherTimer a = new() { Interval = TimeSpan.FromSeconds(2) }, b = new() { Interval = TimeSpan.FromSeconds(3) }, c = new() { Interval = TimeSpan.FromSeconds(0.4) };
        c.Tick += (s, e) => { steps.Add(sw.Elapsed.TotalMilliseconds); step(); };
        a.Tick += (s, e) => { a.Stop(); rec = true; w.RequestAnimationFrame(frame); b.Start(); if (step != null) c.Start(); };
        b.Tick += (s, e) => {
            b.Stop(); c.Stop(); rec = false;
            string r;
            if (step == null) {
                double max = 0; int slow = 0;
                for (int i = 1; i < t.Count; i++) { double g = t[i] - t[i - 1]; if (g > max) max = g; if (g > 20) slow++; }
                double span = t.Count > 1 ? t[t.Count - 1] - t[0] : 1;
                r = string.Format("frames={0} fps={1:0.0} maxGap={2:0.0}ms gaps>20ms={3}", t.Count, (t.Count - 1) / (span / 1000), max, slow);
            } else {
                // 전환마다: 누른 뒤 첫 프레임까지 걸린 시간, 그 뒤 0.26초 애니메이션 동안의 프레임 간격
                double firstMax = 0, firstSum = 0, gapMax = 0; int frames = 0, slow = 0, n = 0;
                foreach (double s0 in steps) {
                    int i = t.FindIndex(x => x > s0);
                    if (i < 0) continue;
                    n++; double first = t[i] - s0; firstSum += first; if (first > firstMax) firstMax = first;
                    for (int j = i + 1; j < t.Count && t[j] <= t[i] + 260; j++) { double g = t[j] - t[j - 1]; frames++; if (g > gapMax) gapMax = g; if (g > 20) slow++; }
                }
                r = string.Format("switches={0} firstFrame avg={1:0.0}ms max={2:0.0}ms | anim frames={3} maxGap={4:0.0}ms gaps>20ms={5}", n, n > 0 ? firstSum / n : 0, firstMax, frames, gapMax, slow);
            }
            File.WriteAllText(path, r + " active=" + w.IsActive);
        };
        a.Start();
    }
}

// 개발용: 화면을 PNG로 저장한다 (--shots, --readme-shots, --cafe-shots, --map-shot, --view-shot, --save-model, --welcome-frames)
// 화면을 복사하지 않고 창 내용을 직접 그려서 저장하므로, 다른 창에 가려져도 같은 결과가 나온다. 3D(OpenGL)는 따로 읽어 겹친다.
public static class Shots {
    public static double RenderScale;   // 0이면 1배 (README 움직이는 그림은 2배로 찍어 선명하게)

    public static void Save(MainWindow f, string path, int pump = 300) { Save(f.Host, path, pump); }
    public static void Save(Control c, string path, int pump = 300) {
        Pump.Run(pump);
        using Bitmap b = Capture(c, RenderScale > 0 ? RenderScale : 1);
        b?.Save(path);
    }
    // 컨트롤을 그 배율로 그린 그림. OpenGL 3D 화면은 RenderTargetBitmap에 그려지지 않으므로 따로 읽어서 같은 자리에 덮는다
    public static Bitmap Capture(Control c, double sc) {
        int w = (int)Math.Round(c.Bounds.Width * sc), h = (int)Math.Round(c.Bounds.Height * sc);
        if (w < 1 || h < 1) return null;
        RenderTargetBitmap b = new RenderTargetBitmap(new PixelSize(w, h), new Vector(96 * sc, 96 * sc));
        b.Render(c);
        List<(Bitmap, Rect)> gl = new();
        foreach (ModelView mv in c.GetVisualDescendants().OfType<ModelView>()) {
            if (!mv.IsEffectivelyVisible || mv.Bounds.Width < 2) continue;
            Point? o = mv.TranslatePoint(new Point(0, 0), c);
            if (o == null) continue;
            Bitmap snap = mv.Snapshot((int)Math.Round(mv.Bounds.Width * sc), (int)Math.Round(mv.Bounds.Height * sc));
            if (snap != null) gl.Add((snap, new Rect(o.Value, mv.Bounds.Size)));
        }
        if (gl.Count == 0) return b;
        RenderTargetBitmap all = new RenderTargetBitmap(new PixelSize(w, h), new Vector(96 * sc, 96 * sc));
        using (DrawingContext dc = all.CreateDrawingContext()) {
            dc.DrawImage(b, new Rect(0, 0, w / sc, h / sc));
            foreach ((Bitmap bm, Rect r) in gl) using (dc.PushGeometryClip(Art.RoundRect(r, 16))) dc.DrawImage(bm, r);
        }
        b.Dispose();
        foreach ((Bitmap bm, Rect r) in gl) bm.Dispose();
        return all;
    }

    // 언어 드롭다운을 펼친 모습 (팝업은 따로 그린다)
    static void SaveDrop(MainWindow f, string path) {
        ComboBox cb = Visible<ComboBox>(f);
        if (cb == null) return;
        cb.IsDropDownOpen = true; Pump.Run(400);
        Popup pp = cb.GetVisualDescendants().OfType<Popup>().FirstOrDefault(p => p.Name == "PART_Popup");
        if (pp?.Child != null) Save(pp.Child, path);
        cb.IsDropDownOpen = false; Pump.Run(100);
    }

    public static MainWindow Open(Settings s, string dir) {
        Loc.SetLang(s.Lang); Look.Apply(s.Theme, s.Accent, s.Font);
        // 화면 밖에 띄운다 (마우스가 올라가 있던 줄이 칠해진 채로 찍히지 않게)
        MainWindow f = new MainWindow(s, dir, false) { ShowInTaskbar = false, ShowActivated = false, WindowStartupLocation = WindowStartupLocation.Manual, Position = new PixelPoint(-6000, 0) };
        f.Show();
        f.FixClientSize(1040, 686);
        Pump.Run(300);
        return f;
    }

    static T Visible<T>(MainWindow f) where T : Visual { return f.Host.GetVisualDescendants().OfType<T>().FirstOrDefault(x => x.IsEffectivelyVisible); }
    public static ScrollViewer PageScroll(MainWindow f) {
        foreach (ScrollViewer x in f.Host.GetVisualDescendants().OfType<ScrollViewer>()) if (x.IsEffectivelyVisible && x.Bounds.Width > 500) return x;
        return null;
    }
    public static void PageBottom(MainWindow f) {
        ScrollViewer sv = PageScroll(f); if (sv == null) return;
        sv.Offset = new Vector(0, Math.Max(0, sv.Extent.Height - sv.Viewport.Height)); Pump.Run(80);
    }
    static void PageTop(MainWindow f) { ScrollViewer sv = PageScroll(f); if (sv != null) { sv.Offset = new Vector(0, 0); Pump.Run(50); } }
    // el이 페이지 위쪽에서 pad만큼 떨어지게 스크롤
    static void ScrollTo(MainWindow f, Visual el, double pad) {
        ScrollViewer sv = PageScroll(f); if (sv == null || el == null) return;
        Point? p = el.TranslatePoint(new Point(0, 0), sv);
        if (p == null) return;
        sv.Offset = new Vector(0, Math.Max(0, p.Value.Y + sv.Offset.Y - pad - 10)); Pump.Run(200);
    }
    static void ScrollBy(MainWindow f, double dy) {
        ScrollViewer sv = PageScroll(f); if (sv == null) return;
        sv.Offset = new Vector(0, Math.Max(0, Math.Min(sv.Extent.Height - sv.Viewport.Height, sv.Offset.Y + dy))); Pump.Run(200);
    }
    static Settings NewSettings(string dir, string theme, string lang, string accent = "indigo") {
        return new Settings { Path = Path.Combine(dir, "shot.ini"), Theme = theme, Lang = lang, Accent = accent, UpdCheck = false, Agreed = true, AgreedVer = AppInfo.Version };
    }

    // ---------------------------------------------------------------- --shots <폴더>: 모든 화면을 테마/언어 몇 가지로
    public static int Run(string dir) {
        Directory.CreateDirectory(dir);
        Motion.Off = true;
        string sample = Path.Combine(dir, "sample_obj"); Directory.CreateDirectory(sample);
        File.WriteAllText(Path.Combine(sample, "x.obj"), "v 0 0 0\nv 1 0 0\nv 1 1 0\nf 1 2 3\n");
        // 오브젝트 만들기 화면용 o3d 모델
        string models = Path.Combine(dir, "Bushaltestelle"); Directory.CreateDirectory(models);
        foreach (string mn in new[] { "dach", "glas", "sitzbank" }) {
            File.WriteAllText(Path.Combine(models, mn + ".obj"), "mtllib " + mn + ".mtl\nv 0 0 0\nv 1 0 0\nv 1 1 0\nvt 0 0\nvt 1 0\nvt 1 1\nvn 0 0 1\nusemtl m\nf 1/1/1 2/2/1 3/3/1\n");
            File.WriteAllText(Path.Combine(models, mn + ".mtl"), "newmtl m\nmap_Kd " + mn + (mn == "glas" ? ".tga" : ".bmp") + "\n");
            FastO3D.ConvertEx(Path.Combine(models, mn + ".obj"), Path.Combine(models, mn + ".o3d"), out _, out _, out _, out _);
        }
        byte[] tga = new byte[18]; tga[2] = 2; tga[16] = 32; tga[17] = 8;
        File.WriteAllBytes(Path.Combine(models, "glas.tga"), tga); File.WriteAllBytes(Path.Combine(models, "dach.bmp"), new byte[] { 0x42, 0x4D });
        foreach (string[] v in new[] { new[] { "light", "ko", "indigo" }, new[] { "dark", "en", "teal" }, new[] { "light", "de", "rose" }, new[] { "dark", "zh", "indigo" }, new[] { "light", "ja", "teal" } }) {
            Settings s = NewSettings(dir, v[0], v[1], v[2]);
            s.Inp = sample; s.ObjModels = models; s.ObjFolder = "Bushaltestelle";
            s.AddRecent(sample); s.AddRecent(@"C:\Models\Bus\ELE19"); s.AddRecent(@"D:\OMSI\Vehicles\Regs_SD77"); s.AddRecent(@"E:\gone\folder");
            MainWindow f = Open(s, dir);
            string tag = v[0] + "_" + v[1];
            string P(string n) => Path.Combine(dir, tag + "_" + n + ".png");
            f.VM.Page = "dashboard"; Save(f, P("dash"));
            f.VM.Page = "wizard"; Save(f, P("wiz1"));
            for (int i = 2; i <= 4; i++) { f.VM.WizStep = i; Save(f, P("wiz" + i)); }
            f.VM.Page = "object"; Save(f, P("obj"));
            PageBottom(f); Save(f, P("obj2"));
            f.VM.Page = "spline"; Save(f, P("spl"));
            PageBottom(f); Save(f, P("spl2"));
            f.VM.Page = "bus"; Save(f, P("bus"));
            f.VM.Page = "map"; Save(f, P("map"));
            f.VM.Page = "advanced"; Save(f, P("adv"));
            f.VM.Page = "settings"; Save(f, P("set"));
            SaveDrop(f, P("set_lang"));
            f.VM.Page = "about"; Save(f, P("about"));
            if (tag == "light_ko") {                 // 업데이트 버튼이 올라오는 중간 모습 (애니메이션 0.6초 중 약 0.25초)
                Motion.Off = false; f.VM.FakeUpdate("9.9");
                Save(f.Host, P("about_upd_mid"), 250);
                Motion.Off = true;
            }
            f.VM.FakeUpdate("9.9"); Save(f, P("about_upd"));
            f.VM.DevMode = true; f.VM.Page = "dev"; Save(f, P("dev"));
            PageBottom(f); Save(f, P("dev2"));
            if (tag == "light_ko" || tag == "dark_en") {   // 누름 효과: 위로 올려서 '버그 신고' 줄 오른쪽을 누른 모습
                PageTop(f);
                Button row = f.Host.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.IsEffectivelyVisible && b.Command == f.VM.BugReportCmd);
                Ripple rp = row?.GetVisualDescendants().OfType<Ripple>().FirstOrDefault();
                if (rp != null) {
                    Motion.Off = false;
                    foreach (double sc in new double[] { 4, 1 }) {
                        Motion.Scale = sc; rp.Press(new Point(rp.Bounds.Width * 0.7, rp.Bounds.Height * 0.5));
                        Save(f, P("ripple" + sc));
                        rp.Release(); Pump.Run(1500);
                    }
                    Motion.Scale = 1; Motion.Off = true;
                }
            }
            f.VM.DevMode = false;
            f.VM.Page = "dashboard"; f.Disclaimer(false, null); Save(f, P("disc"));
            f.LastDialog.Close(1); Pump.Run(50);   // 0은 "종료"라 창이 닫힌다
            // 큰 창: 배율이 커져야 한다
            f.FixClientSize(1248, 824);
            f.VM.Page = "dashboard"; Save(f, P("z_dash"));
            f.VM.Page = "settings"; Save(f, P("z_set"));
            f.VM.Page = "dashboard"; f.Msg(L.T("m_log_saved")); Save(f, P("z_msg"));
            f.Close();
            WelcomeWindow w = new WelcomeWindow(s) { WindowStartupLocation = WindowStartupLocation.Manual, Position = new PixelPoint(-6000, 0), Width = 1000, Height = 700, ShowInTaskbar = false, ShowActivated = false };
            w.Show(); Pump.Run(1500);   // 인사말이 나타날 때까지
            Save(w.Host, P("welcome"));
            w.Close();
        }
        return 0;
    }

    // ---------------------------------------------------------------- --cafe-shots <폴더> <OMSI 폴더>: 배포글(네이버 카페 등)에 넣을 화면
    // 남의 모드 대신 데모 버스, OMSI 기본 맵(Grundorf)과 그 맵에 쓰인 기본 오브젝트/스플라인을 쓴다. 작업 폴더는 드라이브 바로 아래(사용자 이름이 안 보이게)
    public static int Cafe(string dir, string omsi) {
        Motion.Off = true;
        Directory.CreateDirectory(dir);
        string work = Path.Combine(Path.GetPathRoot(Path.GetFullPath(dir)), "BusDepot_demo");
        for (int k = 2; Directory.Exists(work) && !File.Exists(Path.Combine(work, ".busdepot_video")); k++) work = Path.Combine(Path.GetPathRoot(work), "BusDepot_demo" + k);
        try { if (Directory.Exists(work)) Directory.Delete(work, true); } catch (Exception) { }
        Directory.CreateDirectory(work);
        File.WriteAllText(Path.Combine(work, ".busdepot_video"), "");
        string models = Path.Combine(work, "ELE19"); Directory.CreateDirectory(models);
        SampleModels(models);
        string bl = Path.Combine(work, "blender.exe"), cv = Path.Combine(work, "OmsiXConv.exe");
        File.WriteAllText(bl, ""); File.WriteAllText(cv, "");
        string bus = Video.CafeBus(Path.Combine(work, "Demo Bus"));

        Settings s = NewSettings(work, "light", "ko");
        s.Inp = models; s.Blender = bl; s.Conv = cv; s.SameDir = true; s.OmsiDir = omsi;
        MainWindow f = Open(s, work);
        string P(string n) => Path.Combine(dir, n + ".png");

        f.VM.Page = "wizard"; Save(f, P("02_wizard"));
        f.VM.ShotRun("fast");
        DateTime t0 = DateTime.Now;
        while (f.VM.Running && (DateTime.Now - t0).TotalSeconds < 30) Pump.Run(50);
        f.VM.Page = "dashboard"; Save(f, P("01_dashboard"));

        // 버스: 앞문을 연 모습, 애니메이션 칸, 길·좌석 편집
        f.VM.Page = "bus"; Pump.Run(100);
        f.VM.LoadModel(bus);
        for (int i = 0; i < 400 && (f.VM.ViewBusy || ModelScene.Pending > 0); i++) Pump.Run(50);
        foreach (VarItem v in f.VM.Vars) v.Value = v.Max;
        Pump.Run(200);
        ModelView mv = Visible<ModelView>(f);
        ScrollTo(f, mv, 12);
        mv?.Orbit(140, 12, 0.8);
        Pump.Run(150); Save(f, P("03_bus"));
        ScrollBy(f, 560); Save(f, P("04_bus_anim"));
        f.VM.BusHideModel = true;
        f.VM.GizmoMove(new GizmoDrag { Handle = "s:3", Start = true });
        Pump.Run(200);
        mv?.Orbit(-140, 40, 0.8);
        ScrollTo(f, mv, 12); Save(f, P("05_bus_paths"));
        ScrollBy(f, 1500); Save(f, P("06_bus_cabin"));
        f.VM.BusHideModel = false;

        // 맵: 기본 맵 Grundorf
        string map = Path.Combine(omsi, "maps", "Grundorf");
        if (Directory.Exists(map)) {
            f.VM.Page = "map"; Pump.Run(100);
            f.VM.LoadMap(map);
            for (int i = 0; i < 2400 && f.VM.MapBusy; i++) Pump.Run(50);
            Pump.Run(300);
            Save(f, P("07_map"));
            ScrollTo(f, Visible<MapCanvas>(f), 12); Save(f, P("08_map_view"));
            ScrollBy(f, 560); Save(f, P("09_map_missing"));
        }
        // 오브젝트 / 스플라인 열어 보기
        string sco = Video.CafeShelter(Path.Combine(work, "Shelter"));
        if (File.Exists(sco)) {
            f.VM.DropPath(sco);
            for (int i = 0; i < 400 && (f.VM.ScoBusy || ModelScene.Pending > 0); i++) Pump.Run(50);
            Pump.Run(300);
            Save(f, P("10_object"));
        }
        string sli = Path.Combine(omsi, "Splines", "Marcel", "str_2spur_11m_SeeburgerStr1.sli");
        if (File.Exists(sli)) {
            f.VM.DropPath(sli); Pump.Run(400);
            Save(f, P("11_spline"));
            ScrollBy(f, 560); Save(f, P("12_spline_make"));
        }
        f.VM.FakeUpdate(NextVersion());
        f.VM.Page = "about"; Pump.Run(200); Save(f, P("13_about"));
        f.Close();
        // 다크 테마 한 장 (버스)
        s.Theme = "dark";
        MainWindow g = Open(s, work);
        g.VM.Page = "bus"; Pump.Run(100);
        g.VM.LoadModel(bus);
        for (int i = 0; i < 400 && (g.VM.ViewBusy || ModelScene.Pending > 0); i++) Pump.Run(50);
        foreach (VarItem v in g.VM.Vars) v.Value = v.Max * 0.6;
        Pump.Run(200);
        ModelView gm = Visible<ModelView>(g); gm?.Orbit(125, 10, 0.75);
        ScrollTo(g, gm, 12); Save(g, P("14_bus_dark"));
        g.Close();
        try { Directory.Delete(work, true); } catch (Exception) { }
        return 0;
    }

    // ---------------------------------------------------------------- --map-shot <맵 폴더> <png> [hof]: 맵 탭을 열어 맵을 읽고(hof를 주면 그것도) 위에서부터 몇 장 찍는다
    public static int MapShot(string map, string png, string hofPath) {
        Motion.Off = true;
        string dir = Path.GetDirectoryName(Path.GetFullPath(png));
        Settings s = NewSettings(dir, "light", "ko");
        s.OmsiDir = Path.GetDirectoryName(Path.GetDirectoryName(Path.GetFullPath(map).TrimEnd('\\', '/')));
        MainWindow f = Open(s, dir);
        f.VM.Page = "map"; Pump.Run(100);
        // UI 스레드가 얼마나 오래 막혔는지(가장 긴 틈)를 함께 남긴다
        System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
        double lastTick = 0, maxGap = 0;
        DispatcherTimer tm = new DispatcherTimer(DispatcherPriority.Normal) { Interval = TimeSpan.FromMilliseconds(15) };
        tm.Tick += (o, e) => { double now = sw.Elapsed.TotalMilliseconds; maxGap = Math.Max(maxGap, now - lastTick); lastTick = now; };
        tm.Start();
        f.VM.LoadMap(map);
        for (int i = 0; i < 2400 && f.VM.MapBusy; i++) Pump.Run(50);
        double loaded = sw.Elapsed.TotalSeconds;
        if (hofPath != null) f.VM.LoadHof(hofPath);
        Pump.Run(400);
        tm.Stop();
        string timing = string.Format("load {0:0.0}s, UI max gap {1:0}ms", loaded, maxGap);
        double t0 = sw.Elapsed.TotalMilliseconds;
        Save(f, png);
        timing += string.Format(", render {0:0}ms", sw.Elapsed.TotalMilliseconds - t0);
        ScrollViewer sv = PageScroll(f);
        if (sv != null) for (int k = 1; k <= 5; k++) { sv.Offset = new Vector(0, k * 640); Pump.Run(100); Save(f, Path.Combine(dir, Path.GetFileNameWithoutExtension(png) + "_" + k + ".png")); }
        MapCanvas mc = f.Host.GetVisualDescendants().OfType<MapCanvas>().FirstOrDefault();
        if (mc != null) {   // 끌어서 옮길 때 한 번 그리는 데 드는 시간 (전체 보기 / 8배 확대)
            timing += string.Format(", frame full {0:0.0}ms", mc.BenchRender(20));
            mc.ZoomBy(8); timing += string.Format(", frame zoom8 {0:0.0}ms", mc.BenchRender(20));
        }
        File.WriteAllText(Path.ChangeExtension(png, ".txt"), f.VM.MapStats + "\r\n" + f.VM.MissingText + "\r\n" + timing, new UTF8Encoding(true));
        f.Close();
        return 0;
    }

    // ---------------------------------------------------------------- --view-shot <model.cfg|.bus|.sco|.sli> <png> [light|dark] [ext|int|all|pose|around|paths|obj]
    public static int ViewShot(string cfg, string png, string theme, string preset) {
        Motion.Off = true;
        string dir = Path.GetDirectoryName(Path.GetFullPath(png));
        Settings s = NewSettings(dir, theme, "ko");
        MainWindow f = Open(s, dir);
        // .sli → 스플라인 탭, preset이 obj인 .sco → 오브젝트 탭의 '열어 보기'
        string ext = Path.GetExtension(cfg).ToLowerInvariant();
        if (ext == ".sli" || ext == ".sco" && preset == "obj") {
            f.VM.DropPath(cfg);
            for (int i = 0; i < 600 && (f.VM.ScoBusy || ModelScene.Pending > 0); i++) Pump.Run(50);
            Pump.Run(400);
            ScrollTo(f, Visible<ModelView>(f), 12);
            Save(f, png);
            File.WriteAllText(Path.ChangeExtension(png, ".txt"), f.VM.ScoStatus + "\r\n" + f.VM.SliInfo, new UTF8Encoding(true));
            f.Close();
            return 0;
        }
        f.VM.Page = "bus"; Pump.Run(100);
        System.Diagnostics.Stopwatch lsw = System.Diagnostics.Stopwatch.StartNew();
        f.VM.LoadModel(cfg);
        for (int i = 0; i < 6000 && f.VM.ViewBusy; i++) Pump.Run(5);
        double modelSec = lsw.Elapsed.TotalSeconds;            // 모델이 화면에 나온 때
        for (int i = 0; i < 6000 && ModelScene.Pending > 0; i++) Pump.Run(5);
        double loadSec = lsw.Elapsed.TotalSeconds;             // 텍스처까지 다 풀린 때
        ModelView mv = Visible<ModelView>(f);
        lsw.Restart(); mv?.Snapshot(64, 64); double firstFrame = lsw.Elapsed.TotalSeconds;   // 처음 그릴 때 GPU로 올리는 시간
        // pose: 변수를 85%로 놓고 첫 번째 움직이는 부품을 골라 피벗까지 보이게 + 아래 카드들도 찍는다
        if (preset == "pose") {
            foreach (VarItem v in f.VM.Vars) v.Value = v.Min + (v.Max - v.Min) * 0.85;
            foreach (PartItem p in f.VM.Parts) if (p.Checked && p.Mesh.Animated) { f.VM.PickPartCmd.Execute(p); break; }
        } else if (preset == "around") {
            // 여러 각도에서 가까이 (_a1.._a4)
            Pump.Run(300); ScrollTo(f, mv, 12);
            double[] yaws = { -150, -35, 35, 150 };
            if (mv != null) for (int k = 0; k < yaws.Length; k++) { mv.Orbit(yaws[k], 4, 0.55); Pump.Run(150); Save(f, Path.Combine(dir, Path.GetFileNameWithoutExtension(png) + "_a" + (k + 1) + ".png")); }
        } else if (preset == "paint2") {
            // 도색 바꾸기: 처음 연 뒤 두 번째 도색으로 (도색을 바꾸면 화면이 비던 문제 확인용)
            // 화면의 도색 드롭다운에서 고른 것처럼 (VM이 아니라 ComboBox를 바꾼다)
            string before = f.VM.ViewPaint + " / " + (f.VM.Paints?.Count ?? 0);
            ComboBox pc = f.GetVisualDescendants().OfType<ComboBox>().FirstOrDefault(c => c.ItemsSource == f.VM.Paints);
            if (pc != null && pc.ItemCount > 2) pc.SelectedIndex = 2;
            Pump.Run(200);      // 다시 읽기는 드롭다운 선택이 끝난 뒤에 시작한다
            for (int i = 0; i < 6000 && f.VM.ViewBusy; i++) Pump.Run(5);
            for (int i = 0; i < 6000 && ModelScene.Pending > 0; i++) Pump.Run(5);
            Pump.Run(200);
            File.WriteAllText(Path.ChangeExtension(png, ".paint.txt"), "before " + before + "\r\nafter " + f.VM.ViewPaint + " / " + (f.VM.Paints?.Count ?? 0)
                + "\r\ncombo " + (pc == null ? "none" : pc.SelectedIndex + " " + (pc.SelectedItem as TrItem)?.Name)
                + "\r\nparts " + f.VM.Parts.Count + " on " + f.VM.Parts.Count(p => p.Checked) + "\r\nstatus " + f.VM.ViewStatus, new UTF8Encoding(true));
        } else if (preset == "paths" || preset == "pathsext") {
            // paths: 모델 숨기기 + 첫 좌석을 골라 축 손잡이까지. pathsext: 모델은 보인 채로 (창유리 너머로 사람 길·좌석이 보이는지)
            f.VM.BusHideModel = preset == "paths";
            f.VM.GizmoMove(new GizmoDrag { Handle = "s:0", Start = true });
        } else if (preset != "ext") f.VM.ViewPreset = preset;
        Pump.Run(300);
        ScrollTo(f, mv, 12);
        Save(f, png);
        if (preset == "pose") {
            ScrollViewer sv = PageScroll(f);
            if (sv != null) for (int k = 1; k <= 4; k++) { sv.Offset = new Vector(0, k * 640); Pump.Run(100); Save(f, Path.Combine(dir, Path.GetFileNameWithoutExtension(png) + "_" + k + ".png")); }
        }
        List<string> pn = new(); if (f.VM.Paints != null) foreach (TrItem p in f.VM.Paints) pn.Add(p.Name);
        StringBuilder parts = new StringBuilder();
        foreach (PartItem p in f.VM.Parts) parts.Append(p.Checked ? "[on]  " : "[off] ").Append(p.Name).Append("  ").Append(p.Sub).Append("\r\n");
        File.WriteAllText(Path.ChangeExtension(png, ".txt"), f.VM.ViewStatus + "\r\n" + string.Join(", ", pn) + "\r\n" + "gl: " + (mv?.RendererInfo ?? "-") + "\r\n"
            + string.Format(CultureInfo.InvariantCulture, "model shown {2:0.00}s, textures done {0:0.00}s, first frame {1:0.00}s", loadSec, firstFrame, modelSec) + "\r\n" + Prof.Text() + "\r\n" + parts, new UTF8Encoding(true));
        f.Close();
        return 0;
    }

    // ---------------------------------------------------------------- --save-model <model.cfg|.sco> <출력 .blend|.obj> [blender]: 모델 보기에서 저장하기를 대화 상자 없이
    // blender 자리에 merge를 주면 이미 있는 .blend에 반영 (사용자가 더한 것 유지)
    public static int SaveModel(string cfg, string outFile, string blender) {
        Motion.Off = true;
        bool merge = blender == "merge";
        if (merge) blender = null;
        string dir = Path.GetDirectoryName(Path.GetFullPath(outFile));
        Settings s = NewSettings(dir, "light", "ko");
        if (blender != null) s.BlendExe = blender;
        MainWindow f = Open(s, AppContext.BaseDirectory);
        f.VM.Page = "bus"; f.VM.LoadModel(cfg);
        for (int i = 0; i < 1200 && (f.VM.ViewBusy || ModelScene.Pending > 0); i++) Pump.Run(50);
        f.VM.ExportTo(outFile.EndsWith(".blend", StringComparison.OrdinalIgnoreCase), Path.GetFullPath(outFile), null, merge && File.Exists(outFile));
        for (int i = 0; i < 12000 && (f.VM.ViewBusy || ModelScene.Pending > 0); i++) Pump.Run(50);
        File.WriteAllText(outFile + ".txt", (f.VM.LastExportError ?? "OK") + "\r\n" + f.VM.ViewStatus + (f.VM.LastMergeText != null ? "\r\n" + f.VM.LastMergeText : ""), new UTF8Encoding(true));
        f.Close();
        return f.VM.LastExportError == null ? 0 : 1;
    }

    // ---------------------------------------------------------------- --welcome-frames <폴더> [light|dark] [언어]: README 맨 위 움직이는 그림용 환영 화면 프레임
    // 인사말 한 바퀴(Period초)를 초당 Fps장으로, 앞에 Blend초를 더 찍는다. 이음매 없이 반복되게 섞는 것은 바깥 스크립트가 한다.
    public static int WelcomeFrames(string dir, string theme, string lang) {
        const int Fps = 25; const double Blend = 1.6;   // Blend × Fps가 정수여야 한다
        Directory.CreateDirectory(dir);
        Settings s = new Settings { Path = Path.Combine(dir, "wf.ini"), Lang = lang, Theme = theme == "dark" ? "dark" : "light", Accent = "indigo" };
        Loc.SetLang(s.Lang); Look.Apply(s.Theme, s.Accent, s.Font);
        WelcomeWindow w = new WelcomeWindow(s) { WindowStartupLocation = WindowStartupLocation.Manual, Position = new PixelPoint(-6000, 0), Width = 1000, Height = 640, ShowInTaskbar = false, ShowActivated = false };
        w.Host.IsHitTestVisible = false;   // 마우스가 어디 있든 호버 상태가 생기지 않게
        w.Show(); Pump.Run(800);
        int n = (int)Math.Round((w.Period + Blend) * Fps);
        RenderScale = 2;
        for (int i = 0; i < n; i++) {
            w.Seek(-Blend + i / (double)Fps);
            Save(w.Host, Path.Combine(dir, "f_" + i.ToString("0000") + ".png"), 15);
        }
        File.WriteAllText(Path.Combine(dir, "times.txt"), n + " " + Fps + " " + w.Period.ToString(CultureInfo.InvariantCulture) + " " + Blend.ToString(CultureInfo.InvariantCulture));
        w.Close();
        return 0;
    }

    // ---------------------------------------------------------------- --readme-shots <폴더> [언어]: README에 넣을 화면
    // 가짜 blender.exe/OmsiXConv.exe로 경로 경고를 없애고, 샘플 obj를 빠른 변환으로 실제 변환해 결과 표를 채운다.
    // 사용자 경로가 보이는 화면(마법사 경로 단계, 고급의 프로그램 경로, 설정의 백업 폴더)은 찍지 않는다.
    public static int Readme(string dir, string lang) {
        Directory.CreateDirectory(dir);
        Motion.Off = true;
        string work = Path.Combine(Path.GetTempPath(), "BusDepot_readme");
        string models = Path.Combine(work, "ELE19");
        try { if (Directory.Exists(work)) Directory.Delete(work, true); } catch (Exception) { }
        Directory.CreateDirectory(models);
        string bl = Path.Combine(work, "blender.exe"), cv = Path.Combine(work, "OmsiXConv.exe");
        File.WriteAllText(bl, ""); File.WriteAllText(cv, "");
        SampleModels(models);
        foreach (string th in new[] { "light", "dark" }) {
            Settings s = NewSettings(work, th, lang);
            s.Inp = models; s.Blender = bl; s.Conv = cv; s.SameDir = true;
            MainWindow f = Open(s, work);
            if (th == "light") {
                using RenderTargetBitmap logo = Art.Render(256, 256, dc => Art.Logo(dc, 28, 28, 200));
                logo.Save(Path.Combine(dir, "logo.png"));
            }
            f.VM.Page = "wizard"; Save(f, Path.Combine(dir, th + "_wizard.png"));
            f.VM.ShotRun("fast");
            DateTime t0 = DateTime.Now;
            while (f.VM.Running && (DateTime.Now - t0).TotalSeconds < 30) Pump.Run(50);
            f.VM.Page = "dashboard"; Save(f, Path.Combine(dir, th + "_dashboard.png"));
            f.VM.FakeUpdate(NextVersion());
            f.VM.Page = "about"; Save(f, Path.Combine(dir, th + "_about.png"));
            f.Close();
        }
        try { Directory.Delete(work, true); } catch (Exception) { }
        return 0;
    }

    static string NextVersion() {
        try { Version v = new Version(AppInfo.Version); return v.Major + "." + (v.Minor + 1); } catch (Exception) { return AppInfo.Version; }
    }

    // ---- 샘플 모델 (버스 부품 흉내: 상자/원통)
    public static void SampleModelsPublic(string dir) { SampleModels(dir); }
    static void SampleModels(string dir) {
        File.WriteAllText(Path.Combine(dir, "parts.mtl"),
            "newmtl body\nKd 0.85 0.85 0.88\nnewmtl glass\nKd 0.2 0.3 0.35\nd 0.4\nnewmtl tyre\nKd 0.08 0.08 0.08\nnewmtl rim\nKd 0.7 0.7 0.72\nnewmtl seat\nKd 0.2 0.25 0.6\n");
        Box(dir, "body", "body", 2.55f, 3.1f, 12f, 1, 8);
        Box(dir, "windows", "glass", 2.6f, 1.1f, 11.2f, 1, 6);
        Box(dir, "door_front", "glass", 0.06f, 2.3f, 1.25f, 2, 4);
        Box(dir, "door_middle", "glass", 0.06f, 2.3f, 1.25f, 2, 4);
        Cyl(dir, "wheel_front", "tyre", 0.5f, 0.3f, 48);
        Cyl(dir, "wheel_rear", "tyre", 0.5f, 0.6f, 48);
        Cyl(dir, "steering_wheel", "rim", 0.25f, 0.04f, 36);
        Box(dir, "seats", "seat", 0.45f, 1f, 0.5f, 3, 3);
        // mtl에 없는 재질 → 결과 표에 '주의'
        Box(dir, "mirror_left", "chrome", 0.08f, 0.35f, 0.25f, 1, 1);
    }

    static void Box(string dir, string name, string mat, float w, float h, float d, int sx, int sz) {
        StringBuilder sb = new StringBuilder();
        sb.Append("mtllib parts.mtl\no ").Append(name).Append("\n");
        CultureInfo ic = CultureInfo.InvariantCulture;
        int vi = 1;
        // 면마다 sx x sz 격자로 나눠서 정점/삼각형 수가 그럴듯하게
        float[][] n = { new float[] { 1, 0, 0 }, new float[] { -1, 0, 0 }, new float[] { 0, 1, 0 }, new float[] { 0, -1, 0 }, new float[] { 0, 0, 1 }, new float[] { 0, 0, -1 } };
        sb.Append("usemtl ").Append(mat).Append("\n");
        foreach (float[] nn in n) sb.AppendFormat(ic, "vn {0} {1} {2}\n", nn[0], nn[1], nn[2]);
        for (int fi = 0; fi < 6; fi++) {
            float[] nn = n[fi];
            for (int i = 0; i <= sx; i++) for (int j = 0; j <= sz; j++) {
                float u = i / (float)sx - 0.5f, v = j / (float)sz - 0.5f;
                float x, y, z;
                if (nn[0] != 0) { x = nn[0] * w / 2; y = u * h; z = v * d; }
                else if (nn[1] != 0) { y = nn[1] * h / 2; x = u * w; z = v * d; }
                else { z = nn[2] * d / 2; x = u * w; y = v * h; }
                sb.AppendFormat(ic, "v {0} {1} {2}\nvt {3} {4}\n", x, y, z, u + 0.5f, v + 0.5f);
            }
            for (int i = 0; i < sx; i++) for (int j = 0; j < sz; j++) {
                int a = vi + i * (sz + 1) + j, b = a + sz + 1;
                sb.AppendFormat("f {0}/{0}/{4} {1}/{1}/{4} {2}/{2}/{4}\nf {0}/{0}/{4} {2}/{2}/{4} {3}/{3}/{4}\n", a, b, b + 1, a + 1, fi + 1);
            }
            vi += (sx + 1) * (sz + 1);
        }
        File.WriteAllText(Path.Combine(dir, name + ".obj"), sb.ToString());
    }

    static void Cyl(string dir, string name, string mat, float r, float len, int seg) {
        StringBuilder sb = new StringBuilder();
        CultureInfo ic = CultureInfo.InvariantCulture;
        sb.Append("mtllib parts.mtl\no ").Append(name).Append("\nusemtl ").Append(mat).Append("\n");
        for (int i = 0; i < seg; i++) {
            double a = i * 2 * Math.PI / seg;
            float y = (float)(Math.Sin(a) * r), z = (float)(Math.Cos(a) * r);
            sb.AppendFormat(ic, "v {0} {1} {2}\nv {3} {1} {2}\nvn 0 {4} {5}\nvt {6} 0\nvt {6} 1\n", -len / 2, y, z, len / 2, (float)Math.Sin(a), (float)Math.Cos(a), i / (float)seg);
        }
        for (int i = 0; i < seg; i++) {
            int j = (i + 1) % seg;
            int a = 2 * i + 1, b = 2 * i + 2, c = 2 * j + 1, d = 2 * j + 2;
            sb.AppendFormat("f {0}/{0}/{4} {2}/{2}/{5} {3}/{3}/{5}\nf {0}/{0}/{4} {3}/{3}/{5} {1}/{1}/{4}\n", a, b, c, d, i + 1, j + 1);
        }
        File.WriteAllText(Path.Combine(dir, name + ".obj"), sb.ToString());
    }
}
