using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Menu Shadow Warrior > Play Test: cho bot chơi game trên một BẢN SAO của project, trong một Unity chạy nền.
/// Project đang mở và save thật không bị đụng tới. Lần chạy đầu lâu hơn vì bản sao phải nhập lại toàn bộ ảnh.
/// </summary>
public class PlayTestWindow : EditorWindow
{
    const string K = "SW_PlayTest_";
    static readonly string[] Modes = { "campaign", "modes", "anim", "ui", "ui2", "portraits", "bosses", "bench", "ultimates", "legends", "bossrush", "combos", "weapons", "forge", "spells", "homecheck", "survdiag", "enemyatk", "sets319", "audio319", "perf", "title", "training", "mastery", "audiogen" };
    static readonly string[] EnvKeys = { "SW_PROFILE", "SW_WEAPON", "SW_FROM", "SW_TO", "SW_SPEED", "SW_ATTEMPTS", "SW_KEEPSAVE", "SW_ARG", "SW_ARG2", "SW_REPLAY", "SW_DIFF", "SW_BASE" };
    static readonly string[] EnvLabels = { "Bot skill (novice / average / good)", "Weapon", "From level", "To level", "Speed", "Tries per level", "Keep save (0 / 1)", "Extra 1", "Extra 2", "Replay", "Difficulty (0-2)", "Shot before casting (0 / 1)" };

    int mode;
    bool graphics;
    int minutes = 9;
    string[] values = new string[EnvKeys.Length];
    string queue = "", log = "", coverDir = "";
    bool showQueue;
    Vector2 scroll;
    double nextPoll;

    static string CopyDir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ShadowWarriorPlayTest", "copy"); } }
    static string Report { get { return Path.Combine(CopyDir, "smoke_report.txt"); } }
    static string Captures { get { return Path.Combine(CopyDir, "captures"); } }
    static string LogFile { get { return Path.Combine(CopyDir, "smoke.log"); } }
    static string Results { get { return Path.Combine(Directory.GetCurrentDirectory(), "Tools", "PlayTest", "results"); } }

    [MenuItem("Shadow Warrior/Play Test")]
    static void Open() { GetWindow<PlayTestWindow>("Play Test").minSize = new Vector2(480f, 460f); }

    void OnEnable() { EditorApplication.update += Poll; }
    void OnDisable() { EditorApplication.update -= Poll; }

    // ---- bản sao
    static void Mirror(string from, string to)
    {
        var p = Process.Start(new ProcessStartInfo("robocopy", "\"" + from + "\" \"" + to + "\" /MIR /NJH /NJS /NFL /NDL /NP") { UseShellExecute = false, CreateNoWindow = true });
        p.WaitForExit();
        if (p.ExitCode >= 8) throw new Exception("Copy failed: " + from);
    }

    static void Sync()
    {
        string root = Directory.GetCurrentDirectory();
        Directory.CreateDirectory(CopyDir);
        File.WriteAllText(Path.Combine(CopyDir, SmokeRunner.Marker), "Play-test copy. Safe to delete.");
        foreach (string d in new[] { "Assets", "Packages", "ProjectSettings" }) Mirror(Path.Combine(root, d), Path.Combine(CopyDir, d));
    }

    // ---- tiến trình Unity chạy nền: nhớ pid + giờ mở qua SessionState để biên dịch lại code không làm mất dấu
    static Process Child()
    {
        int pid = SessionState.GetInt(K + "pid", 0);
        if (pid == 0) return null;
        try
        {
            Process p = Process.GetProcessById(pid);
            return !p.HasExited && p.StartTime.Ticks.ToString() == SessionState.GetString(K + "start", "") ? p : null;
        }
        catch (Exception) { return null; }
    }

    static void StopChild()
    {
        Process p = Child();
        if (p != null) { p.Kill(); p.WaitForExit(5000); }
        SessionState.SetInt(K + "pid", 0);
    }

    void Launch(string m, bool gfx, int timeoutSec, Dictionary<string, string> vars, string saveAs)
    {
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayProgressBar("Play Test", "Copying the project...", 0.4f);
        try { Sync(); }
        finally { EditorUtility.ClearProgressBar(); }
        if (File.Exists(Report)) File.Delete(Report);
        if (Directory.Exists(Captures)) Directory.Delete(Captures, true);
        var si = new ProcessStartInfo(EditorApplication.applicationPath, "-batchmode " + (gfx ? "" : "-nographics ") + "-projectPath \"" + CopyDir + "\" -executeMethod SmokeRunner.Run -logFile \"" + LogFile + "\"") { UseShellExecute = false };
        foreach (string k in EnvKeys) si.EnvironmentVariables.Remove(k);
        foreach (var kv in vars) if (!string.IsNullOrEmpty(kv.Value)) si.EnvironmentVariables[kv.Key] = kv.Value;
        si.EnvironmentVariables["SW_MODE"] = m;
        si.EnvironmentVariables["SW_REPORT"] = Report;
        si.EnvironmentVariables["SW_PRODUCT"] = "SW_PlayTestWindow";
        si.EnvironmentVariables["SW_DEADLINE"] = (timeoutSec + 60).ToString();
        Process p = Process.Start(si);
        SessionState.SetInt(K + "pid", p.Id);
        SessionState.SetString(K + "start", p.StartTime.Ticks.ToString());
        SessionState.SetFloat(K + "limit", (float)(EditorApplication.timeSinceStartup + timeoutSec + 120));
        SessionState.SetFloat(K + "done", 0f);
        SessionState.SetString(K + "save", saveAs ?? "");
        SessionState.SetBool(K + "running", true);
        log = "Running " + m + "...";
    }

    static bool ReportDone()
    {
        if (!File.Exists(Report)) return false;
        return ReadShared(Report).Split('\n').Any(l => l.StartsWith("DONE"));
    }

    static string ReadShared(string f)
    {
        using (var s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        using (var r = new StreamReader(s)) return r.ReadToEnd();
    }

    void Poll()
    {
        if (!SessionState.GetBool(K + "running", false) || EditorApplication.timeSinceStartup < nextPoll) return;
        nextPoll = EditorApplication.timeSinceStartup + 3.0;
        bool alive = Child() != null, done = ReportDone();
        double now = EditorApplication.timeSinceStartup;
        if (alive)
        {
            // Unity nền đôi khi chạy xong mà không tự thoát, hoặc ghi log hàng GB -> chỉ dừng đúng tiến trình do cửa sổ này mở
            if (done && SessionState.GetFloat(K + "done", 0f) <= 0f) SessionState.SetFloat(K + "done", (float)now);
            bool stuck = done && now - SessionState.GetFloat(K + "done", 0f) > 30.0;
            bool huge = File.Exists(LogFile) && new FileInfo(LogFile).Length > 300L * 1024 * 1024;
            if (stuck || huge || now > SessionState.GetFloat(K + "limit", float.MaxValue)) StopChild();
            if (File.Exists(Report)) log = Tail(ReadShared(Report), 60);
            Repaint();
            return;
        }
        SessionState.SetBool(K + "running", false);
        SessionState.SetInt(K + "pid", 0);
        log = File.Exists(Report) ? Tail(ReadShared(Report), 60) : "No report was written.";
        if (!done && File.Exists(LogFile))
            log += "\n--- errors in the Unity log:\n" + string.Join("\n", ReadShared(LogFile).Split('\n').Where(l => Regex.IsMatch(l, "error CS|Exception|SMOKE: ")).Take(12));
        string save = SessionState.GetString(K + "save", "");
        if (save.Length > 0 && File.Exists(Report)) { Directory.CreateDirectory(Results); File.Copy(Report, Path.Combine(Results, save + ".txt"), true); }
        NextInQueue();
        Repaint();
    }

    // ---- hàng đợi Campaign: mỗi dòng  tên | trình độ bot | vũ khí | độ khó | giữ save
    void NextInQueue()
    {
        string rest = SessionState.GetString(K + "queue", "");
        string[] lines = rest.Split('\n').Select(x => x.Trim()).Where(x => x.Length > 0).ToArray();
        if (lines.Length == 0) return;
        SessionState.SetString(K + "queue", string.Join("\n", lines.Skip(1)));
        string[] a = lines[0].Split('|').Select(x => x.Trim()).ToArray();
        Func<int, string> at = i => i < a.Length ? a[i] : "";
        Launch("campaign", false, 4200, new Dictionary<string, string> { { "SW_PROFILE", at(1) }, { "SW_WEAPON", at(2) }, { "SW_DIFF", at(3) }, { "SW_KEEPSAVE", at(4) }, { "SW_TO", "50" }, { "SW_SPEED", "8" } }, at(0));
    }

    static string Tail(string s, int n)
    {
        string[] l = s.Split('\n');
        return string.Join("\n", l.Skip(Math.Max(0, l.Length - n)));
    }

    void OnGUI()
    {
        EditorGUILayout.HelpBox("A bot plays a copy of the game in the background. Your project and your save are not touched. The first run takes several minutes longer.", MessageType.Info);
        bool running = SessionState.GetBool(K + "running", false);
        float lw = EditorGUIUtility.labelWidth;
        EditorGUIUtility.labelWidth = 220f;
        using (new EditorGUI.DisabledScope(running))
        {
            mode = EditorGUILayout.Popup("Test", mode, Modes);
            graphics = EditorGUILayout.Toggle("Take pictures", graphics);
            minutes = Mathf.Max(1, EditorGUILayout.IntField("Time limit (minutes)", minutes));
            for (int i = 0; i < EnvKeys.Length; i++) values[i] = EditorGUILayout.TextField(EnvLabels[i], values[i] ?? "");
            if (GUILayout.Button("Run", GUILayout.Height(28f)))
                Try(() => Launch(Modes[mode], graphics, minutes * 60, EnvKeys.Select((k, i) => new KeyValuePair<string, string>(k, values[i])).ToDictionary(x => x.Key, x => x.Value), null));
        }
        EditorGUIUtility.labelWidth = lw;
        using (new EditorGUI.DisabledScope(!running))
            if (GUILayout.Button("Stop")) { SessionState.SetString(K + "queue", ""); StopChild(); }
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Open report") && File.Exists(Report)) EditorUtility.OpenWithDefaultApp(Report);
            if (GUILayout.Button("Open pictures") && Directory.Exists(Captures)) EditorUtility.RevealInFinder(Captures);
            if (GUILayout.Button("Summary")) Try(() => log = PlayTestReport.Summarize(Report, true));
            if (GUILayout.Button("All results")) Try(() => log = PlayTestReport.Aggregate(Results));
        }
        showQueue = EditorGUILayout.Foldout(showQueue, "More");
        if (showQueue)
        {
            EditorGUILayout.LabelField("Campaign runs, one per line: name | bot skill | weapon | difficulty | keep save");
            queue = EditorGUILayout.TextArea(queue, GUILayout.MinHeight(50f));
            using (new EditorGUI.DisabledScope(running))
                if (GUILayout.Button("Run the list")) { SessionState.SetString(K + "queue", queue); Try(NextInQueue); }
            coverDir = EditorGUILayout.TextField("Pictures folder (empty = last run)", coverDir);
            if (GUILayout.Button("Measure how much spells cover")) Try(() => log = PlayTestReport.EffectCover(coverDir.Length > 0 ? coverDir : Captures, "sp_"));
        }
        scroll = EditorGUILayout.BeginScrollView(scroll);
        if (log.Length > 0) EditorGUILayout.HelpBox(log, MessageType.None);
        EditorGUILayout.EndScrollView();
    }

    void Try(Action a)
    {
        try { a(); }
        catch (Exception e) { log = "Failed: " + e.Message; UnityEngine.Debug.LogException(e); }
    }
}
