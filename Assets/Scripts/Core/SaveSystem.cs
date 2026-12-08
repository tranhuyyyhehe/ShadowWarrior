using System;
using System.IO;
using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>Lưu JSON trong persistentDataPath; ghi file tạm rồi thay thế để không hỏng dữ liệu.</summary>
    public static class SaveSystem
    {
        const string FileName = "shadow_warrior_save.json";

        /// <summary>Tài khoản đang dùng ("" = Khách -> file save cũ). Mỗi tài khoản một file riêng.</summary>
        public static string Account = "";

        static string FilePath
        {
            get
            {
                string f = string.IsNullOrEmpty(Account) ? FileName : "shadow_warrior_save_" + Account.ToLowerInvariant() + ".json";
                return Path.Combine(Application.persistentDataPath, f);
            }
        }

        public static PlayerProgress Load()
        {
            try
            {
                string path = FilePath;
                if (!File.Exists(path)) return null;
                string json = File.ReadAllText(path);
                if (string.IsNullOrEmpty(json)) return null;
                return JsonUtility.FromJson<PlayerProgress>(json);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[ShadowWarrior] Không đọc được file lưu, dùng dữ liệu mới. " + e.Message);
                return null;
            }
        }

        public static void Save(PlayerProgress p)
        {
            if (p == null) return;
            try
            {
                string path = FilePath;
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(p, true));
                // File.Replace đôi khi thất bại khi file đang bị chương trình khác giữ tạm (diệt virus, đồng bộ đám mây, lưu dồn dập):
                // thử lại vài lần, cuối cùng chép đè để không mất lần lưu này.
                Exception lastErr = null;
                for (int attempt = 0; attempt < 4; attempt++)
                {
                    try
                    {
                        if (File.Exists(path)) File.Replace(tmp, path, null);
                        else File.Move(tmp, path);
                        lastErr = null;
                        break;
                    }
                    catch (IOException e) { lastErr = e; System.Threading.Thread.Sleep(15); }
                    catch (UnauthorizedAccessException e) { lastErr = e; System.Threading.Thread.Sleep(15); }
                }
                if (lastErr != null)
                {
                    File.Copy(tmp, path, true);
                    File.Delete(tmp);
                }
            }
            catch (Exception e)
            {
                Debug.LogError("[ShadowWarrior] Lưu dữ liệu thất bại: " + e.Message);
            }
        }

        public static void Delete()
        {
            try
            {
                if (File.Exists(FilePath)) File.Delete(FilePath);
                if (File.Exists(FilePath + ".tmp")) File.Delete(FilePath + ".tmp");
            }
            catch (Exception e) { Debug.LogWarning("[ShadowWarrior] Xoá file lưu thất bại: " + e.Message); }
        }
    }
}
