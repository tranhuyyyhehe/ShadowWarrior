using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Điểm vào khi chạy bot bằng dòng lệnh (-executeMethod SmokeRunner.Run). CHỈ chạy trong bản sao của project
/// (có file playtest_copy.txt ở gốc): hàm này đổi tên công ty / tên game để save của bot nằm riêng, không đụng save thật.
/// </summary>
public static class SmokeRunner
{
    public const string Marker = "playtest_copy.txt";
    static double deadline;

    static string Env(string k, string def) { string v = Environment.GetEnvironmentVariable(k); return string.IsNullOrEmpty(v) ? def : v; }

    public static void Run()
    {
        if (!Application.isBatchMode || !File.Exists(Marker))
        {
            Debug.LogError("SMOKE: refused. This is not a play-test copy.");
            if (Application.isBatchMode) EditorApplication.Exit(4);
            return;
        }
        PlayerSettings.productName = Env("SW_PRODUCT", "SW_SmokeTest");
        PlayerSettings.companyName = "SmokeCo";
        EditorSettings.enterPlayModeOptionsEnabled = false;
        Environment.SetEnvironmentVariable("SW_SMOKE", "1");
        EditorSceneManager.OpenScene("Assets/Scenes/Home.unity");
        double secs;
        if (!double.TryParse(Env("SW_DEADLINE", "900"), out secs)) secs = 900;
        deadline = EditorApplication.timeSinceStartup + secs;
        EditorApplication.update += Watchdog;
        EditorApplication.EnterPlaymode();
    }

    static void Watchdog()
    {
        if (EditorApplication.timeSinceStartup > deadline)
        {
            Debug.Log("SMOKE: watchdog timeout");
            EditorApplication.Exit(3);
        }
    }
}
