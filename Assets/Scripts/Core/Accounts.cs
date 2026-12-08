using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>
    /// Tài khoản cục bộ trên máy (thay nút New Game trong Settings bằng Log in / Log out).
    /// Mỗi tài khoản có file save riêng (SaveSystem.Account); chưa đăng nhập = Khách (file save cũ).
    /// Mật khẩu chỉ lưu dạng băm SHA-256 + muối ngẫu nhiên trong accounts.json (persistentDataPath).
    /// Đây không phải tài khoản online: dữ liệu chỉ nằm trên máy này.
    /// </summary>
    public static class Accounts
    {
        [Serializable] class Entry { public string user = ""; public string salt = ""; public string hash = ""; }
        [Serializable] class Store { public List<Entry> accounts = new List<Entry>(); }

        const string FileName = "accounts.json";
        const string PrefKey = "sw_account";
        static Store store;

        static string FilePath { get { return Path.Combine(Application.persistentDataPath, FileName); } }

        /// <summary>Tên tài khoản đang đăng nhập ("" = Khách).</summary>
        public static string Current { get { return SaveSystem.Account; } }
        public static bool LoggedIn { get { return !string.IsNullOrEmpty(SaveSystem.Account); } }

        /// <summary>Gọi lúc khởi động (trước khi đọc save): khôi phục tài khoản đăng nhập lần trước.</summary>
        public static void Restore()
        {
            string u = PlayerPrefs.GetString(PrefKey, "");
            SaveSystem.Account = Find(u) != null ? u : "";
        }

        static Store Data
        {
            get
            {
                if (store != null) return store;
                try
                {
                    if (File.Exists(FilePath)) store = JsonUtility.FromJson<Store>(File.ReadAllText(FilePath));
                }
                catch (Exception e) { Debug.LogWarning("[ShadowWarrior] accounts.json lỗi: " + e.Message); }
                if (store == null) store = new Store();
                if (store.accounts == null) store.accounts = new List<Entry>();
                return store;
            }
        }

        static void Write()
        {
            try { File.WriteAllText(FilePath, JsonUtility.ToJson(Data, true)); }
            catch (Exception e) { Debug.LogError("[ShadowWarrior] Không lưu được accounts.json: " + e.Message); }
        }

        static Entry Find(string user)
        {
            if (string.IsNullOrEmpty(user)) return null;
            foreach (Entry e in Data.accounts) if (string.Equals(e.user, user, StringComparison.OrdinalIgnoreCase)) return e;
            return null;
        }

        static string Hash(string salt, string pass)
        {
            using (var sha = SHA256.Create())
            {
                byte[] b = sha.ComputeHash(Encoding.UTF8.GetBytes(salt + ":" + pass));
                var sb = new StringBuilder();
                foreach (byte x in b) sb.Append(x.ToString("x2"));
                return sb.ToString();
            }
        }

        static bool ValidName(string u, out string msg)
        {
            msg = "";
            if (string.IsNullOrEmpty(u) || u.Length < 3 || u.Length > 16) { msg = "Username: 3-16 characters."; return false; }
            foreach (char c in u)
                if (!(char.IsLetterOrDigit(c) && c < 128) && c != '_') { msg = "Username: letters, digits and _ only."; return false; }
            return true;
        }

        /// <summary>Tạo tài khoản mới (chỉ khi đang là Khách): tiến trình Khách hiện tại chuyển sang tài khoản, Khách bắt đầu lại từ đầu.</summary>
        public static bool Register(string user, string pass, out string msg)
        {
            user = (user ?? "").Trim();
            if (!ValidName(user, out msg)) return false;
            if (string.IsNullOrEmpty(pass) || pass.Length < 4) { msg = "Password: at least 4 characters."; return false; }
            if (Find(user) != null) { msg = "That username is taken."; return false; }
            var gm = GameManager.I;
            byte[] rnd = new byte[8];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(rnd);
            string salt = BitConverter.ToString(rnd).Replace("-", "").ToLowerInvariant();
            Data.accounts.Add(new Entry { user = user, salt = salt, hash = Hash(salt, pass) });
            Write();
            // chuyển tiến trình Khách vào tài khoản mới
            PlayerProgress guest = gm != null ? gm.Progress : null;
            SaveSystem.Account = user;
            if (guest != null) SaveSystem.Save(guest);
            SaveSystem.Account = "";
            SaveSystem.Delete();
            SetCurrent(user);
            msg = "Account created. Your progress now belongs to " + user + ".";
            return true;
        }

        public static bool Login(string user, string pass, out string msg)
        {
            user = (user ?? "").Trim();
            Entry e = Find(user);
            if (e == null || Hash(e.salt, pass ?? "") != e.hash) { msg = "Wrong username or password."; return false; }
            if (GameManager.I != null) GameManager.I.SaveNow();     // lưu Khách trước khi đổi
            SetCurrent(e.user);
            msg = "Welcome back, " + e.user + "!";
            return true;
        }

        public static void Logout()
        {
            if (!LoggedIn) return;
            if (GameManager.I != null) GameManager.I.SaveNow();
            SetCurrent("");
        }

        static void SetCurrent(string user)
        {
            SaveSystem.Account = user;
            PlayerPrefs.SetString(PrefKey, user);
            PlayerPrefs.Save();
            if (GameManager.I != null) GameManager.I.ReloadProgress();
        }
    }
}
