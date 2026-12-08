using System.IO;
using System.Linq;
using UnityEditor;

/// <summary>
/// Bản 3.19d: giữ Resources/Preload/fx_list.txt (danh sách ảnh hiệu ứng để màn loading nạp sẵn) luôn khớp thư mục Resources/FxArt.
/// Tự chạy khi thêm / xoá / đổi tên ảnh trong FxArt; chạy tay: menu Shadow Warrior > Rebuild Preload List.
/// </summary>
public class PreloadManifest : AssetPostprocessor
{
    const string FxDir = "Assets/Resources/FxArt";
    const string ListPath = "Assets/Resources/Preload/fx_list.txt";

    static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
    {
        if (imported.Concat(deleted).Concat(moved).Concat(movedFrom).Any(p => p.StartsWith(FxDir + "/"))) Write();
    }

    [MenuItem("Shadow Warrior/Rebuild Preload List")]
    public static void Write()
    {
        if (!Directory.Exists(FxDir)) return;
        string text = string.Join("\n", Directory.GetFiles(FxDir, "*.png").Select(Path.GetFileNameWithoutExtension).OrderBy(n => n, System.StringComparer.Ordinal).ToArray());
        if (File.Exists(ListPath) && File.ReadAllText(ListPath) == text) return;
        Directory.CreateDirectory(Path.GetDirectoryName(ListPath));
        File.WriteAllText(ListPath, text, new System.Text.UTF8Encoding(false));
        AssetDatabase.ImportAsset(ListPath);
    }
}
