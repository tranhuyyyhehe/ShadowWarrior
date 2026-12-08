using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>Âm lượng Music/Sound (0..1), lưu bằng PlayerPrefs, không bị New Game xoá. Âm thanh nằm ở Assets/Resources/Audio.</summary>
    public static class GameSettings
    {
        const string MusicKey = "sw_music";
        const string SoundKey = "sw_sound";

        public static float Music
        {
            get { return PlayerPrefs.GetFloat(MusicKey, 0.7f); }
            set { PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value)); }
        }

        public static float Sound
        {
            get { return PlayerPrefs.GetFloat(SoundKey, 0.8f); }
            set { PlayerPrefs.SetFloat(SoundKey, Mathf.Clamp01(value)); }
        }

        /// <summary>0 = biểu tượng + vùng nguy hiểm, 1 = chỉ biểu tượng, 2 = chỉ vùng nguy hiểm.</summary>
        public static int WarningMode
        {
            get { return PlayerPrefs.GetInt("sw_warn", 0); }
            set { PlayerPrefs.SetInt("sw_warn", Mathf.Clamp(value, 0, 2)); }
        }

        public static bool ColorBlind
        {
            get { return PlayerPrefs.GetInt("sw_cb", 0) == 1; }
            set { PlayerPrefs.SetInt("sw_cb", value ? 1 : 0); }
        }

        /// <summary>0 = Idle đầy đủ, 1 = Idle nhẹ (chuyển động giảm), 2 = Đứng yên (tắt).</summary>
        public static int HomeIdle
        {
            get { return PlayerPrefs.GetInt("sw_idle", 1); }
            set { PlayerPrefs.SetInt("sw_idle", Mathf.Clamp(value, 0, 2)); }
        }

        /// <summary>Nhịp độ trận đấu: 0 = Calm (75%), 1 = Normal (85%), 2 = Fast (100%, nhịp cũ). Áp bằng Time.timeScale trong trận.</summary>
        public static int GameSpeed
        {
            get { return PlayerPrefs.GetInt("sw_speed", 1); }
            set { PlayerPrefs.SetInt("sw_speed", Mathf.Clamp(value, 0, 2)); }
        }

        static readonly float[] Paces = { 0.75f, 0.85f, 1f };
        /// <summary>Time.timeScale bình thường trong trận (mọi đòn, tốc chạy, AI, hiệu ứng chậm lại đều nhau).</summary>
        public static float Pace { get { return Paces[GameSpeed]; } }

        public static void Save() { PlayerPrefs.Save(); }

        // ================================================================ Đồ họa
        public static readonly string[] QualityNames = { "Low", "Medium", "High" };
        public static readonly string[] EffectNames = { "Minimal", "Reduced", "Full" };
        public static readonly string[] ResolutionNames = { "Native", "1600 x 900", "1280 x 720" };
        public static readonly string[] FpsNames = { "30", "60", "120", "Unlimited" };
        static readonly int[] FpsValues = { 30, 60, 120, -1 };
        static readonly int[] QualityLevels = { 1, 2, 5 };            // ProjectSettings/QualitySettings: Low, Medium, Ultra
        static readonly float[] Densities = { 0.25f, 0.55f, 1f };

        /// <summary>Lần đầu chạy: đoán cấu hình máy (RAM, bộ nhớ đồ họa) để chọn sẵn mức hợp lý.</summary>
        static int DetectQuality()
        {
            int vram = SystemInfo.graphicsMemorySize, ram = SystemInfo.systemMemorySize;
            if ((vram > 0 && vram < 1500) || (ram > 0 && ram < 6000)) return 0;
            if ((vram > 0 && vram < 3000) || (ram > 0 && ram < 12000)) return 1;
            return 2;
        }

        /// <summary>0 = Low, 1 = Medium, 2 = High (mức chất lượng của Unity: khử răng cưa, đổ bóng...).</summary>
        public static int Quality
        {
            get { if (!PlayerPrefs.HasKey("sw_gq")) ApplyPreset(DetectQuality(), false); return PlayerPrefs.GetInt("sw_gq", 2); }
            set { PlayerPrefs.SetInt("sw_gq", Mathf.Clamp(value, 0, 2)); }
        }

        /// <summary>Mật độ hiệu ứng: 0 = Minimal, 1 = Reduced, 2 = Full (số hạt lửa / tia / bụi, lớp hào quang kéo dài).</summary>
        public static int Effects
        {
            get { if (!PlayerPrefs.HasKey("sw_gq")) ApplyPreset(DetectQuality(), false); return PlayerPrefs.GetInt("sw_fx", 2); }
            set { PlayerPrefs.SetInt("sw_fx", Mathf.Clamp(value, 0, 2)); }
        }

        /// <summary>0 = độ phân giải màn hình, 1 = 1600x900, 2 = 1280x720 (máy yếu: ít điểm ảnh phải vẽ hơn).</summary>
        public static int Resolution
        {
            get { return PlayerPrefs.GetInt("sw_res", 0); }
            set { PlayerPrefs.SetInt("sw_res", Mathf.Clamp(value, 0, 2)); }
        }

        public static bool Fullscreen
        {
            get { return PlayerPrefs.GetInt("sw_full", 1) == 1; }
            set { PlayerPrefs.SetInt("sw_full", value ? 1 : 0); }
        }

        /// <summary>Giới hạn khung hình: 0 = 30, 1 = 60, 2 = 120, 3 = không giới hạn.</summary>
        public static int FpsCap
        {
            get { return PlayerPrefs.GetInt("sw_fps", 1); }
            set { PlayerPrefs.SetInt("sw_fps", Mathf.Clamp(value, 0, 3)); }
        }

        public static bool VSync
        {
            get { return PlayerPrefs.GetInt("sw_vsync", 1) == 1; }
            set { PlayerPrefs.SetInt("sw_vsync", value ? 1 : 0); }
        }

        /// <summary>Nền chuyển động: ảnh nền trôi, sương, lá / tàn lửa / mưa bay. Tắt = nền tĩnh (nhẹ máy nhất).</summary>
        public static bool BgMotion
        {
            get { if (!PlayerPrefs.HasKey("sw_gq")) ApplyPreset(DetectQuality(), false); return PlayerPrefs.GetInt("sw_bgm", 1) == 1; }
            set { PlayerPrefs.SetInt("sw_bgm", value ? 1 : 0); }
        }

        public static bool ScreenShake
        {
            get { return PlayerPrefs.GetInt("sw_shake", 1) == 1; }
            set { PlayerPrefs.SetInt("sw_shake", value ? 1 : 0); }
        }

        /// <summary>Chớp trắng toàn màn hình (K.O., đòn kết liễu). Tắt cho người nhạy cảm ánh sáng.</summary>
        public static bool ScreenFlash
        {
            get { return PlayerPrefs.GetInt("sw_flash", 1) == 1; }
            set { PlayerPrefs.SetInt("sw_flash", value ? 1 : 0); }
        }

        /// <summary>Hệ số số lượng hạt hiệu ứng theo mức Effects.</summary>
        public static float EffectDensity { get { return Densities[Effects]; } }

        /// <summary>Số hạt thật sự sinh ra cho một hiệu ứng muốn `count` hạt (ít nhất 1 nếu count > 0).</summary>
        public static int Scale(int count) { return count <= 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(count * EffectDensity)); }

        /// <summary>Chọn mức chất lượng tổng và đặt sẵn các tuỳ chọn đi kèm (người chơi vẫn chỉnh riêng từng mục sau đó).</summary>
        public static void ApplyPreset(int q, bool apply = true)
        {
            q = Mathf.Clamp(q, 0, 2);
            PlayerPrefs.SetInt("sw_gq", q);
            PlayerPrefs.SetInt("sw_fx", q);
            PlayerPrefs.SetInt("sw_bgm", q > 0 ? 1 : 0);
            // Preset đổi luôn độ phân giải vẽ (Low 1280x720, Medium 1600x900, High = màn hình):
            // game 2D không có bóng đổ / LOD nên mức chất lượng của Unity gần như không đổi gì, số điểm ảnh phải vẽ mới là thứ nặng
            PlayerPrefs.SetInt("sw_res", 2 - q);
            if (apply) ApplyGraphics();
        }

        /// <summary>Áp các tuỳ chọn đồ họa vào Unity (gọi khi mở game và mỗi lần đổi trong Settings).</summary>
        public static void ApplyGraphics()
        {
            QualitySettings.SetQualityLevel(QualityLevels[Quality], true);
            QualitySettings.vSyncCount = VSync ? 1 : 0;          // SetQualityLevel đặt lại vSync theo mức, nên đặt sau
            // VSync bật thì Unity bỏ qua targetFrameRate (khung hình theo tần số màn hình) -> Frame limit chỉ có tác dụng khi tắt VSync
            Application.targetFrameRate = VSync ? -1 : FpsValues[FpsCap];
            if (Application.isEditor) return;                    // không đổi cửa sổ Editor
            int sw = Display.main.systemWidth, sh = Display.main.systemHeight;
            int w, h;
            switch (Resolution)
            {
                case 1: w = 1600; h = 900; break;
                case 2: w = 1280; h = 720; break;
                default: w = sw; h = sh; break;
            }
            if (sw > 0 && sh > 0 && (w > sw || h > sh)) { w = sw; h = sh; }   // màn hình nhỏ hơn mức chọn: dùng độ phân giải màn hình
            Screen.SetResolution(w, h, Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }
    }
}
