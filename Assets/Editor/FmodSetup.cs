using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace ShadowWarrior.EditorTools
{
    /// <summary>
    /// Bản 3.19q: nối FMOD for Unity với bank build từ FMODProject (FMODProject/Build/Desktop),
    /// chép bank vào StreamingAssets và bật cờ SW_FMOD. Chạy lại sau mỗi lần build bank trong FMOD Studio.
    /// Chạy nền: Unity.exe -batchmode -projectPath . -executeMethod ShadowWarrior.EditorTools.FmodSetup.Run -quit
    /// </summary>
    public static class FmodSetup
    {
        const string Define = "SW_FMOD";
        const string BankPath = "FMODProject/Build";

        [MenuItem("Shadow Warrior/Âm thanh/Nối FMOD (bank + SW_FMOD)")]
        public static void Run()
        {
            var s = FMODUnity.Settings.Instance;
            if (s == null) { Debug.LogError("[FmodSetup] Không tạo được FMODStudioSettings"); return; }
            // gói mới cài để thư viện lõi (fmodstudioL) trong staging/: chuyển sang platforms/ (việc của trình hướng dẫn cài FMOD)
            var step = FMODUnity.StagingSystem.Startup();
            if (step != null) Debug.LogWarning("[FmodSetup] FMOD cần làm tiếp trong Editor: " + step.Name);
            s.HasSourceProject = false;
            s.HasPlatforms = true;
            s.SourceBankPath = BankPath;
            s.ImportType = FMODUnity.ImportType.StreamingAssets;
            s.TargetBankFolder = "";
            s.AutomaticEventLoading = false;
            s.HideSetupWizard = true;
            EditorUtility.SetDirty(s);
            AssetDatabase.SaveAssets();

            FMODUnity.EventManager.RefreshBanks();
            // chép bank sang StreamingAssets ngay (EventManager chỉ chép khi cache sự kiện đã dựng xong)
            System.IO.Directory.CreateDirectory("Assets/StreamingAssets");
            foreach (var f in System.IO.Directory.GetFiles(BankPath + "/Desktop", "*.bank"))
                System.IO.File.Copy(f, "Assets/StreamingAssets/" + System.IO.Path.GetFileName(f), true);
            AssetDatabase.Refresh();

            foreach (var t in new[] { NamedBuildTarget.Standalone, NamedBuildTarget.Android, NamedBuildTarget.WebGL })
            {
                var defs = PlayerSettings.GetScriptingDefineSymbols(t).Split(';').Where(x => x.Length > 0).ToList();
                if (!defs.Contains(Define)) { defs.Add(Define); PlayerSettings.SetScriptingDefineSymbols(t, string.Join(";", defs)); }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[FmodSetup] DONE bank=" + BankPath + " define=" + Define);
        }
    }
}
