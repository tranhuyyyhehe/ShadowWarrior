using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace ShadowWarrior
{
    /// <summary>
    /// Bản 3.19k: bộ tạo âm thanh chạy ngay trong Unity (menu Shadow Warrior > Audio).
    /// Tạo vào thư mục tạm rồi chỉ chép những file thật sự đổi, nên Unity không phải nhập lại hơn 100 file mỗi lần.
    /// </summary>
    public class AudioGenWindow : EditorWindow
    {
        public const string OutDir = "Assets/Resources/Audio";
        const string TempDir = "Temp/AudioGenOut";

        string filter = "", lastLog = "";
        Vector2 scroll;

        [MenuItem("Shadow Warrior/Audio/Sound Generator")]
        static void Open() { GetWindow<AudioGenWindow>("Sound Generator").minSize = new Vector2(420f, 360f); }

        [MenuItem("Shadow Warrior/Audio/Open Generator Code")]
        static void OpenCode() { AssetDatabase.OpenAsset(AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/Editor/Audio/AudioGen.cs")); }

        [MenuItem("Shadow Warrior/Audio/Check Mixer")]
        static void CheckMixer() { EditorUtility.DisplayDialog("Audio Mixer", MixerReport(), "OK"); }

        /// <summary>Tạo lại âm thanh. Trả về danh sách file đã đổi.</summary>
        public static List<string> Generate(bool withMusic)
        {
            if (Directory.Exists(TempDir)) Directory.Delete(TempDir, true);
            Directory.CreateDirectory(TempDir);
            AudioGen.Run(TempDir, withMusic);
            var changed = new List<string>();
            Directory.CreateDirectory(OutDir);
            foreach (string src in Directory.GetFiles(TempDir, "*.wav"))
            {
                string dst = OutDir + "/" + Path.GetFileName(src);
                if (File.Exists(dst) && SameSound(File.ReadAllBytes(src), File.ReadAllBytes(dst))) continue;
                File.Copy(src, dst, true);
                changed.Add(Path.GetFileNameWithoutExtension(src));
            }
            Directory.Delete(TempDir, true);
            AssetDatabase.Refresh();
            return changed;
        }

        /// <summary>Giống nhau về tai nghe: cùng độ dài, mỗi mẫu lệch không quá 2/32767 (Mono và .NET làm tròn khác nhau chừng đó).</summary>
        public static bool SameSound(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < 44 && i < a.Length; i++) if (a[i] != b[i]) return false;
            for (int i = 44; i + 1 < a.Length; i += 2)
                if (Mathf.Abs(System.BitConverter.ToInt16(a, i) - System.BitConverter.ToInt16(b, i)) > 2) return false;
            return true;
        }

        /// <summary>Kiểm tra mixer đã tạo đúng tên, đúng chỗ, đủ nhóm chưa.</summary>
        public static string MixerReport()
        {
            var m = Resources.Load<AudioMixer>(Sfx.MixerPath);
            if (m == null) return "No mixer at Assets/Resources/" + Sfx.MixerPath + ".mixer\n\nThe game still plays sound without it.";
            var have = m.FindMatchingGroups("").Select(g => g.name).ToList();
            var missing = Sfx.MixerGroups.Where(n => !have.Contains(n)).ToList();
            return missing.Count == 0 ? "Mixer OK. Groups: " + string.Join(", ", have)
                                      : "Mixer found, but these groups are missing: " + string.Join(", ", missing) + "\n\nFound: " + string.Join(", ", have);
        }

        void Run(bool music)
        {
            try
            {
                EditorUtility.DisplayProgressBar("Sound Generator", "Generating sounds...", 0.5f);
                List<string> c = Generate(music);
                lastLog = c.Count == 0 ? "Done. No file changed." : "Done. " + c.Count + " file(s) changed: " + string.Join(", ", c.Take(12)) + (c.Count > 12 ? "..." : "");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        void OnGUI()
        {
            EditorGUILayout.HelpBox("All sounds are made by AudioGen.cs. Edit the code, then press a button below.", MessageType.Info);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Generate all", GUILayout.Height(30f))) Run(true);
                if (GUILayout.Button("Sounds only (keep music)", GUILayout.Height(30f))) Run(false);
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Open generator code")) OpenCode();
                if (GUILayout.Button("Check mixer")) CheckMixer();
            }
            if (lastLog.Length > 0) EditorGUILayout.HelpBox(lastLog, MessageType.None);

            filter = EditorGUILayout.TextField("Find sound", filter);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            if (Directory.Exists(OutDir))
                foreach (string p in Directory.GetFiles(OutDir, "*.wav").OrderBy(x => x))
                {
                    string n = Path.GetFileNameWithoutExtension(p);
                    if (filter.Length > 0 && n.IndexOf(filter, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                    if (GUILayout.Button(n, EditorStyles.miniButton))      // chọn file: nghe thử bằng nút Play trong Inspector
                    {
                        Object o = AssetDatabase.LoadAssetAtPath<AudioClip>(OutDir + "/" + n + ".wav");
                        Selection.activeObject = o;
                        EditorGUIUtility.PingObject(o);
                    }
                }
            EditorGUILayout.EndScrollView();
        }
    }
}
