using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Input;

namespace Obj2x.UI {

// 모델 보기: 버스 model.cfg / 오브젝트 .sco를 3D로 보고, 고른 부품을 .blend(또는 .obj)로 저장
public partial class MainViewModel {
    public ObservableCollection<PartItem> Parts { get; private set; }
    public ICommand BrowseCfgCmd { get; private set; }
    public ICommand SaveBlendCmd { get; private set; }
    public ICommand SaveObjCmd { get; private set; }
    public ICommand PickBlendExeCmd { get; private set; }
    public ICommand AutoBlendExeCmd { get; private set; }
    List<Omsi.BlenderExe> blenders;      // 찾은 Blender (가장 새 것이 앞). null이면 아직 안 찾음
    bool blenderSearching;
    ModelCfg viewCfg;
    int viewScene, viewShow, loadGen;
    bool viewBusy;
    string viewPath = "", viewStatus = "";
    List<string> viewMissing = new List<string>();

    void InitViewer() {
        Parts = new ObservableCollection<PartItem>();
        InitBus();
        BrowseCfgCmd = new Cmd(delegate {
            string start = viewPath.Length > 0 ? viewPath : (OmsiOk ? Path.Combine(Path.Combine(S.OmsiDir, "Vehicles"), "x") : "");
            ui.PickFile(L.T("view_file"), "OMSI (*.bus;*.ovh;*.cfg;*.sco)|*.bus;*.ovh;*.cfg;*.sco", start, delegate(string f) { if (f != null) LoadModel(f); });
        });
        SaveBlendCmd = new Cmd(delegate { Export(true); }, delegate(object p) { return viewCfg != null && !viewBusy; });
        SaveObjCmd = new Cmd(delegate { Export(false); }, delegate(object p) { return viewCfg != null && !viewBusy; });
        PickBlendExeCmd = new Cmd(delegate {
            ui.PickFile("Blender", Omsi.IsWindows ? "Blender (blender.exe)|blender.exe" : "Blender|*", S.BlendExe.Length > 0 ? S.BlendExe : S.Blender, delegate(string f) {
                if (f == null) return;
                S.BlendExe = Omsi.BlenderPath(f); S.Save(); blenders = null; FindBlendersAsync();
            });
        });
        AutoBlendExeCmd = new Cmd(delegate { S.BlendExe = ""; S.Save(); Raise("BlendExeText"); });
        PageChanged += delegate(string p) { if (p == "bus") FindBlendersAsync(); };
    }

    // .blend 저장에 쓸 Blender: 직접 고른 것, 아니면 찾은 것 중 가장 새 버전 (2.79는 2.8 이상에서 텍스처가 안 보여서 마지막 수단)
    Omsi.BlenderExe BlendExe {
        get {
            if (blenders == null) return null;
            if (S.BlendExe.Length > 0) { Omsi.BlenderExe m = blenders.Find(delegate(Omsi.BlenderExe b) { return string.Equals(b.Path, System.IO.Path.GetFullPath(S.BlendExe), StringComparison.OrdinalIgnoreCase); }); if (m != null) return m; }
            return blenders.Count > 0 ? blenders[0] : null;
        }
    }
    public string BlendExeText {
        get {
            if (blenders == null) return L.T("view_blender_finding");
            Omsi.BlenderExe b = BlendExe;
            if (b == null) return L.T("view_blender_none");
            return L.T(S.BlendExe.Length > 0 ? "view_blender_custom" : "view_blender_auto", b.ToString(), b.Path);
        }
    }
    void FindBlendersAsync() {
        if (blenders != null || blenderSearching) return;
        blenderSearching = true; Raise("BlendExeText");
        string extra = S.BlendExe.Length > 0 ? S.BlendExe : Conversion.Clean(S.Blender);
        Thread th = new Thread(delegate() {
            List<Omsi.BlenderExe> r = Omsi.FindBlenders(extra);
            ui.Post(delegate { blenders = r; blenderSearching = false; Raise("BlendExeText"); });
        });
        th.IsBackground = true; th.Start();
    }

    public string ViewPath { get { return viewPath.Length > 0 ? viewPath : L.T("view_none"); } }
    public int ViewScene { get { return viewScene; } }
    public int ViewShow { get { return viewShow; } }
    public bool ViewEmpty { get { return viewCfg == null && !viewBusy; } }
    public bool ViewBusy { get { return viewBusy; } }
    public string ViewStatus { get { return viewStatus; } }

    // 부품을 다른 스레드에서 읽고(텍스처 포함) 다 되면 한꺼번에 화면에 넘긴다
    public void LoadModel(string path) { LoadModel(path, null); }

    // 도색 목록 (맨 앞은 '기본 텍스처'). 고르면 그 도색의 텍스처와 [setvar] 값으로 다시 읽는다
    public System.Collections.ObjectModel.ObservableCollection<TrItem> Paints { get; private set; }
    string viewPaint = "";
    bool paintsFilling;   // 목록을 다시 채우는 동안 드롭다운이 SelectedValue를 비우며 되돌려 쓰는 값은 무시 (안 그러면 두 번 불러 목록이 두 번 채워진다)
    public string ViewPaint {
        get { return viewPaint; }
        set {
            if (paintsFilling || (value ?? "") == viewPaint || viewBusy) return;
            viewPaint = value ?? ""; Raise("ViewPaint");
            // 드롭다운이 선택을 마친 다음에 다시 읽는다 (선택 처리 도중에 목록을 건드리지 않게)
            string path = viewPath, paint = viewPaint;
            if (path.Length > 0) ui.Post(delegate { if (path == viewPath && paint == viewPaint) LoadModel(path, paint); });
        }
    }
    public bool PaintsVisible { get { return Paints != null && Paints.Count > 1; } }
    bool viewBoth;
    public bool ViewBothSides { get { return viewBoth; } set { viewBoth = value; Raise("ViewBothSides"); if (viewPath.Length > 0 && !viewBusy) LoadModel(viewPath, viewPaint); } }

    // paint: 도색 이름 ("" = 기본 텍스처, null = 처음 여는 것: 첫 번째 도색)
    public void LoadModel(string path, string paint) {
        ModelCfg cfg;
        string modelPath = BusModelPath(path);
        if (modelPath == null) return;
        if (!File.Exists(modelPath)) { ui.Msg(L.T("bus_err_model", modelPath)); return; }
        try { cfg = ModelCfg.Load(modelPath); } catch (Exception ex) { ui.Msg(ex.Message); return; }
        if (cfg.Meshes.Count == 0) { ui.Msg(L.T("view_err_nomesh")); return; }
        List<Repaint> paints = cfg.Repaints();
        if (paint == null || !string.Equals(path, viewPath, StringComparison.OrdinalIgnoreCase) && paint.Length > 0 && !paints.Exists(delegate(Repaint p) { return p.Id == paint; }))
            paint = paints.Count > 0 ? paints[0].Id : "";
        cfg.Paint = paints.Find(delegate(Repaint p) { return p.Id == paint; });
        if (Paints == null) Paints = new System.Collections.ObjectModel.ObservableCollection<TrItem>();
        paintsFilling = true;
        // 같은 도색 목록이면 다시 채우지 않는다: 드롭다운에서 고르는 도중에 목록을 비우면 다시 채우다 끊겨 목록이 비었다
        bool same = Paints.Count == paints.Count + 1 && Paints.Count > 0 && Paints[0].Code == "";
        for (int i = 0; same && i < paints.Count; i++) if (Paints[i + 1].Code != paints[i].Id) same = false;
        if (!same) {
            Paints.Clear();
            Paints.Add(new TrItem("", delegate { return L.T("view_paint_none"); }));
            foreach (Repaint p in paints) { string label = p.Label; Paints.Add(new TrItem(p.Id, delegate { return label; })); }
        }
        viewPaint = cfg.Paint != null ? cfg.Paint.Id : "";
        Raise("Paints", "ViewPaint", "PaintsVisible");
        paintsFilling = false;
        bool both = viewBoth;
        int gen = ++loadGen;
        viewPath = path; viewCfg = null; viewBusy = true;
        Parts.Clear(); viewScene++;
        viewStatus = L.T("view_loading", 0, cfg.Meshes.Count);
        Raise("ViewPath", "ViewScene", "ViewEmpty", "ViewBusy", "ViewStatus");
        Cmd.Requery();
        Thread th = new Thread(delegate() {
            List<string> missing = new List<string>();
            Dictionary<string, Material> cache = new Dictionary<string, Material>();
            // 부품을 여러 코어로 함께 읽는다 (o3d 읽기·텍스처 풀기가 대부분). 순서는 cfg 순서 그대로
            PartItem[] arr = new PartItem[cfg.Meshes.Count];
            int done = 0; long lastPost = 0;
            System.Threading.Tasks.Parallel.For(0, arr.Length, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount) }, (i, st) => {
                if (gen != loadGen) { st.Stop(); return; }
                arr[i] = ModelScene.Build(cfg, cfg.Meshes[i], cache, missing, both);
                int n = Interlocked.Increment(ref done);
                // 진행 표시는 0.1초에 한 번만 (화면 스레드를 깨우는 횟수를 줄인다)
                long now = Environment.TickCount64, prev = Interlocked.Read(ref lastPost);
                if (now - prev >= 100 && Interlocked.CompareExchange(ref lastPost, now, prev) == prev)
                    ui.Post(delegate { if (gen == loadGen) { viewStatus = L.T("view_loading", n, cfg.Meshes.Count); Raise("ViewStatus"); } });
            });
            if (gen != loadGen) return;
            List<PartItem> items = new List<PartItem>(arr);
            for (int i = 0; i < items.Count; i++) items[i].Checked = items[i].Model != null && cfg.DefaultOn(cfg.Meshes[i]);
            ModelScene.LoadTextures(cache.Values, delegate { return gen != loadGen; });
            HideStrays(items);
            ui.Post(delegate {
                if (gen != loadGen) return;
                viewCfg = cfg; viewBusy = false; viewMissing = missing;
                foreach (PartItem it in items) { it.PropertyChanged += delegate { viewShow++; Raise("ViewShow"); ViewStat(); }; Parts.Add(it); }
                BusLoaded();
                viewScene++; viewPreset = "ext";
                Raise("ViewScene", "ViewEmpty", "ViewBusy", "ViewPreset");
                ViewStat();
                int loaded = 0, encrypted = 0;
                foreach (PartItem it in items) { if (it.Model != null) loaded++; else if (it.Sub == L.T("o3d_err_encrypted")) encrypted++; }
                if (loaded == 0) ui.Msg(encrypted > 0 ? L.T("view_err_encrypted_all") : L.T("view_err_noparts", items.Count, cfg.VehicleDir));
                Cmd.Requery();
            });
        });
        th.IsBackground = true;
        th.Start();
    }

    // 애니메이션으로 제자리에 옮겨지는 부품(꽂는 표지판 등)은 파일 속 위치가 차체 밖이라 처음에는 끈다.
    // 차체 = 켜진 부품 중 삼각형의 95%를 차지하는 큰 부품들의 상자. 중심이 그 상자에서 1 m 넘게 벗어난 부품을 끈다
    static void HideStrays(List<PartItem> items) {
        List<PartItem> on = items.FindAll(delegate(PartItem p) { return p.Checked && p.Model != null; });
        int total = 0; foreach (PartItem p in on) total += p.Tris;
        on.Sort(delegate(PartItem a, PartItem b) { return b.Tris.CompareTo(a.Tris); });
        Rect3D box = Rect3D.Empty;
        int acc = 0;
        foreach (PartItem p in on) { if (acc >= total * 0.95 && !box.IsEmpty) break; box.Union(p.Bounds); acc += p.Tris; }
        if (box.IsEmpty) return;
        box = new Rect3D(box.X - 1, box.Y - 1, box.Z - 1, box.SizeX + 2, box.SizeY + 2, box.SizeZ + 2);
        foreach (PartItem p in on) {
            Rect3D b = p.Bounds;
            Point3D c = new Point3D(b.X + b.SizeX / 2, b.Y + b.SizeY / 2, b.Z + b.SizeZ / 2);
            if (!box.Contains(c)) { p.Checked = false; p.Sub += L.T("view_part_stray"); }
        }
    }

    void ViewStat() {
        int on = 0, tris = 0;
        foreach (PartItem p in Parts) if (p.Checked) { on++; tris += p.Tris; }
        viewStatus = L.T("view_stat", on, Parts.Count, tris.ToString("N0")) + (viewMissing.Count > 0 ? L.T("view_stat_miss", viewMissing.Count) : "");
        Raise("ViewStatus");
    }

    // 보기 묶음: 밖(외부에서 보이는 것), 안(실내), 전체(가장 자세한 LOD의 모든 부품, 조건부 포함)
    string viewPreset = "ext";
    public string ViewPreset {
        get { return viewPreset; }
        set {
            viewPreset = value ?? "ext"; Raise("ViewPreset");
            if (viewCfg == null) return;
            foreach (PartItem p in Parts) {
                CfgMesh m = p.Mesh;
                bool lod = m.Lod == 0 || m.Lod == viewCfg.BestLod;
                bool on = viewPreset == "all" ? lod : viewPreset == "int" ? lod && viewCfg.VisOn(m) && (m.ViewPoint == 0 || (m.ViewPoint & 2) != 0) : viewCfg.DefaultOn(m);
                p.Checked = on && p.Model != null;
            }
        }
    }

    // ------------------------------------------------------------ 저장: 켜 둔 부품만. .blend는 obj + mtl을 만든 뒤 Blender로 불러와 텍스처를 넣고 저장
    void Export(bool blend) {
        if (viewCfg == null || viewBusy) return;
        List<CfgMesh> sel = new List<CfgMesh>();
        foreach (PartItem p in Parts) if (p.Checked && p.Model != null) sel.Add(p.Mesh);
        if (sel.Count == 0) { ui.Msg(L.T("view_err_none")); return; }
        if (blend && blenders == null) { FindBlendersAsync(); ui.Toast(L.T("view_blender_finding")); return; }
        if (blend && BlendExe == null) { ui.Msg(L.T("view_blender_none")); return; }
        if (blend && !File.Exists(PyPath)) { ui.Msg(L.T("msg_err_py")); return; }
        string name = Path.GetFileNameWithoutExtension(viewCfg.CfgPath);
        ui.SaveFile(name + (blend ? ".blend" : ".obj"), blend ? "Blender (*.blend)|*.blend" : "Wavefront OBJ (*.obj)|*.obj", delegate(string f) {
            if (f == null) return;
            // 이미 있는 .blend: 사용자가 더한 것을 살리고 내보낸 부품만 바꿀지 묻는다 (취소하면 저장하지 않음)
            if (blend && File.Exists(f))
                ui.Confirm(L.T("view_merge_title"), L.T("view_merge_body", Path.GetFileName(f), BackupName(f)), L.T("view_merge_ok"), delegate(bool ok) { if (ok) ExportTo(true, f, sel, true); });
            else ExportTo(blend, f, sel);
        });
    }
    static string BackupName(string f) { return Path.GetFileNameWithoutExtension(f) + "_before_update.blend"; }

    public string LastExportError, LastMergeText;   // 개발용(--save-model)
    // merge: 이미 있는 .blend에 반영 (원래 파일은 <이름>_before_update.blend로 남긴다)
    public void ExportTo(bool blend, string f, List<CfgMesh> sel, bool merge = false) {
        if (sel == null) { sel = new List<CfgMesh>(); foreach (PartItem p in Parts) if (p.Checked && p.Model != null) sel.Add(p.Mesh); }
        ModelCfg cfg = viewCfg;
        if (blend && blenders == null) blenders = Omsi.FindBlenders(S.BlendExe.Length > 0 ? S.BlendExe : Conversion.Clean(S.Blender));
        Omsi.BlenderExe be = blend ? BlendExe : null;
        if (blend && be == null) { LastExportError = L.T("view_blender_none"); ui.Msg(LastExportError); return; }
        string blender = be != null ? be.Path : "", py = PyPath;
        viewBusy = true; Raise("ViewBusy"); Cmd.Requery();
        ui.Toast(L.T(blend ? "view_saving_blend" : "view_saving_obj"));
        Thread th = new Thread(delegate() {
            string err = null, mergeText = null; List<string> errors = new List<string>(), missing = null;
            try {
                string obj = f;
                if (blend) {
                    string tmp = Path.Combine(Path.GetTempPath(), "BusDepot_blend");
                    Directory.CreateDirectory(tmp);
                    obj = Path.Combine(tmp, "model.obj");
                }
                missing = ObjExport.Write(cfg, sel, obj, errors);
                if (blend) {
                    string bak = null;
                    if (merge && File.Exists(f)) { bak = Path.Combine(Path.GetDirectoryName(f), BackupName(f)); File.Copy(f, bak, true); }
                    try { if (File.Exists(f)) File.Delete(f); } catch (Exception) { }
                    StringBuilder log = new StringBuilder();
                    ProcessStartInfo psi = new ProcessStartInfo(blender, "-b -P \"" + py + "\" -- --blend \"" + obj + "\" \"" + f + "\"" + (bak != null ? " \"" + bak + "\"" : ""));
                    psi.UseShellExecute = false; psi.CreateNoWindow = true; psi.RedirectStandardOutput = true; psi.RedirectStandardError = true;
                    using (Process p = new Process()) {
                        p.StartInfo = psi;
                        p.OutputDataReceived += delegate(object s, DataReceivedEventArgs e) { if (e.Data != null) lock (log) log.AppendLine(e.Data); };
                        p.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e) { if (e.Data != null) lock (log) log.AppendLine(e.Data); };
                        p.Start(); p.BeginOutputReadLine(); p.BeginErrorReadLine();
                        if (!p.WaitForExit(600000)) { try { p.Kill(); } catch (Exception) { } }
                        p.WaitForExit(2000);
                    }
                    if (!File.Exists(f)) {
                        string l = log.ToString();
                        int i = l.IndexOf("Error", StringComparison.Ordinal);
                        err = L.T("view_err_blend") + (i >= 0 ? "\n\n" + l.Substring(i, Math.Min(300, l.Length - i)) : "");
                        // 반영하다 실패하면 원래 파일을 되돌려 놓는다
                        if (bak != null) try { File.Copy(bak, f, true); } catch (Exception) { }
                    } else if (bak != null) {
                        // "MERGE replaced=.. added=.. kept_edited=.. kept_user=.. stale=.. source=.."
                        System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(log.ToString(), @"MERGE replaced=(\d+) added=(\d+) kept_edited=(\d+) kept_user=(\d+) stale=(\d+)(?: source=(\d+))?");
                        if (m.Success) {
                            mergeText = L.T("view_merge_done", m.Groups[1].Value, m.Groups[2].Value, m.Groups[3].Value, m.Groups[4].Value, m.Groups[5].Value, Path.GetFileName(bak));
                            // 사용자가 Blender에서 만든 원본과 겹치는 o3d 부품은 넣지 않았다
                            if (m.Groups[6].Success && m.Groups[6].Value != "0") mergeText += "\n" + L.T("view_merge_source", m.Groups[6].Value);
                        }
                    }
                }
            } catch (Exception ex) { err = ex.Message; }
            ui.Post(delegate {
                viewBusy = false; Raise("ViewBusy"); Cmd.Requery();
                LastExportError = err;
                if (err != null) { ui.Msg(err); return; }
                string body = L.T("view_saved_body", sel.Count, f);
                if (mergeText != null) body += "\n\n" + mergeText;
                LastMergeText = mergeText;
                if (be != null) body += "\n" + L.T("view_saved_with", be.ToString()) + (be.Ver != null && be.Ver.Major < 3 && be.Ver.Minor < 80 && be.Ver.Major == 2 ? "\n\n" + L.T("view_blender_old") : "");
                if (missing != null && missing.Count > 0) body += "\n\n" + L.T("view_saved_missing", missing.Count) + "\n" + string.Join(", ", missing.GetRange(0, Math.Min(8, missing.Count)).ToArray());
                if (errors.Count > 0) body += "\n\n" + string.Join("\n", errors.GetRange(0, Math.Min(5, errors.Count)).ToArray());
                ui.Confirm(L.T("view_saved_title"), body, L.T("btn_open_folder"), delegate(bool ok) { if (ok) ui.OpenFolder(Path.GetDirectoryName(f)); });
            });
        });
        th.IsBackground = true;
        th.Start();
    }
}
}
