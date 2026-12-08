// Tiếng phép trúng người theo hệ (imp_<hệ>.wav). Mỗi tiếng ghép 3 dải theo cách làm tiếng phép trong game:
// trầm (cú "thịch" cho cảm giác nặng) + thân tiếng (chất liệu của hệ: lửa phụt, băng vỡ, sét nổ...) + lớp cao (lách tách / rít),
// cộng đuôi vang ngắn để tiếng không tắt cụt. Chạy cùng Sound Generator, hoặc riêng: AudioGen.BatchImpacts (dòng lệnh -executeMethod).
#pragma warning disable 1717
using System;
using System.IO;

public static partial class AudioGen
{
    public static readonly string[] ImpactNames = { "fire", "ice", "lightning", "shadow", "holy", "water", "earth", "wind", "poison", "steel" };

    static void ImpSave(string id, float[] b, float wet, float size) { Save("imp_" + id, Reverb(Pad(b, 0.2f, SR), SR, wet, size, false), SR, 0.9f); }

    static float[] Clicks(float sec, int n, float f0, float f1, float len, float gain)
    {
        var b = Buf(sec, SR);
        for (int i = 0; i < n; i++)
            Mix(b, Env(Svf(Noise(len, SR), SR, 1, f0 + (f1 - f0) * R01(), f0 + (f1 - f0) * R01(), 1.5f), SR, 0.0003f, len * 0.6f), sec * 0.85f * R01(), gain * (0.5f + 0.5f * R01()), SR, false);
        return b;
    }

    static void MakeImpacts()
    {
        rng = new Random(3200);
        float[] b;
        // lửa: thịch ấm + phụt lửa (nhiễu dải 300 -> 1500 Hz) + tàn lửa lách tách
        b = Buf(0.7f, SR); Mix(b, Thud(110f, 45f, 0.18f), 0f, 1f, SR, false);
        Mix(b, Env(Svf(Noise(0.5f, SR), SR, 1, 300f, 1500f, 0.8f, 600f), SR, 0.01f, 0.3f), 0f, 0.9f, SR, false);
        Mix(b, Clicks(0.6f, 26, 2500f, 6000f, 0.008f, 0.35f), 0.03f, 1f, SR, false);
        ImpSave("fire", b, 0.2f, 0.9f);
        // băng: thịch nhẹ + vỡ pha lê (nhiều tiếng kim loại cao, tắt nhanh, lệch nhịp) + rít trắng ngắn
        b = Buf(0.7f, SR); Mix(b, Thud(150f, 70f, 0.1f), 0f, 0.7f, SR, false);
        for (int i = 0; i < 11; i++) Mix(b, Metal(0.3f, SR, 2400f + 3600f * R01(), new[] { 1f, 2.76f, 5.4f }, 0.12f + 0.1f * R01()), 0.18f * R01(), 0.32f, SR, false);
        Mix(b, Env(Svf(Noise(0.12f, SR), SR, 2, 4500f, 7000f, 1f), SR, 0.001f, 0.07f), 0f, 0.6f, SR, false);
        ImpSave("ice", b, 0.3f, 1f);
        // sét: tiếng nổ "tách" cực ngắn + chuỗi xẹt điện + thịch + sấm rền thấp phía sau
        b = Buf(0.9f, SR); Mix(b, Env(Svf(Noise(0.04f, SR), SR, 2, 2500f, 2500f, 0.8f), SR, 0.0002f, 0.02f), 0f, 1.2f, SR, false);
        Mix(b, Zaps(0.4f, 12, 210f), 0.01f, 0.8f, SR, false); Mix(b, Thud(90f, 40f, 0.2f), 0f, 0.8f, SR, false);
        Mix(b, Bell(Svf(Noise(0.7f, SR), SR, 0, 300f, 120f, 0.8f), 0.25f, 1.2f), 0.08f, 0.5f, SR, false);
        ImpSave("lightning", b, 0.25f, 1.1f);
        // bóng tối: hút ngược vào (whoosh đảo chiều) rồi thịch trầm + rung FM ma quái
        b = Buf(0.8f, SR); Mix(b, Reverse(Whoosh(0.22f, 400f, 2000f, 700f, 1.8f, 0.7f)), 0f, 0.7f, SR, false);
        Mix(b, Thud(70f, 30f, 0.3f), 0.2f, 1.1f, SR, false); Mix(b, Bell(Fm(0.5f, 180f, 90f, 0.5f, 3f, 0.03f), 0.2f, 1.3f), 0.2f, 0.35f, SR, false);
        ImpSave("shadow", b, 0.35f, 1.2f);
        // ánh sáng: chuông sáng (hợp âm cao) + thịch nhẹ + lớp gió sáng
        b = Buf(0.9f, SR); Mix(b, Chime(0.8f, new[] { 1318.5f, 1760f, 2637f }, 0.02f, 0.4f), 0f, 0.6f, SR, false);
        Mix(b, Thud(130f, 60f, 0.12f), 0f, 0.8f, SR, false); Mix(b, Bell(Svf(Noise(0.5f, SR), SR, 2, 3000f, 6000f, 1f), 0.2f, 1.5f), 0f, 0.35f, SR, false);
        ImpSave("holy", b, 0.4f, 1.2f);
        // nước: thịch + toé (nhiễu dải 800 -> 3000) + bọt nước
        b = Buf(0.7f, SR); Mix(b, Thud(100f, 50f, 0.12f), 0f, 0.8f, SR, false);
        Mix(b, Env(Svf(Noise(0.35f, SR), SR, 1, 800f, 3000f, 1f, 1500f), SR, 0.003f, 0.22f), 0f, 1f, SR, false);
        for (int i = 0; i < 9; i++) Mix(b, Bubble(600f + 1400f * R01(), 0.03f + 0.03f * R01()), 0.05f + 0.35f * R01(), 0.3f, SR, false);
        ImpSave("water", b, 0.2f, 0.9f);
        // đất: thịch nặng + rạn trầm + sỏi lạo xạo
        b = Buf(0.8f, SR); Mix(b, Thud(70f, 28f, 0.4f), 0f, 1.3f, SR, false);
        Mix(b, Env(Svf(Noise(0.3f, SR), SR, 0, 900f, 300f, 0.9f), SR, 0.002f, 0.2f), 0f, 0.8f, SR, false);
        Mix(b, Clicks(0.5f, 14, 1500f, 3200f, 0.012f, 0.4f), 0.05f, 1f, SR, false);
        ImpSave("earth", b, 0.15f, 1f);
        // gió: vút qua + thịch nhẹ + rít đuôi
        b = Buf(0.6f, SR); Mix(b, Whoosh(0.3f, 600f, 3500f, 1200f, 2f, 0.4f), 0f, 0.9f, SR, false);
        Mix(b, Thud(120f, 60f, 0.08f), 0.1f, 0.6f, SR, false); Mix(b, Env(Svf(Noise(0.35f, SR), SR, 2, 5000f, 3000f, 1f), SR, 0.02f, 0.2f), 0.12f, 0.3f, SR, false);
        ImpSave("wind", b, 0.2f, 0.9f);
        // độc: tiếng "bẹt" ướt + bọt sủi + xèo xèo kéo dài
        b = Buf(0.8f, SR); Mix(b, Env(Svf(Noise(0.2f, SR), SR, 1, 400f, 1200f, 1.2f), SR, 0.002f, 0.12f), 0f, 1f, SR, false);
        for (int i = 0; i < 12; i++) Mix(b, Bubble(300f + 700f * R01(), 0.04f + 0.04f * R01()), 0.05f + 0.5f * R01(), 0.3f, SR, false);
        Mix(b, Env(Svf(Noise(0.6f, SR), SR, 2, 4000f, 6000f, 1f), SR, 0.05f, 0.4f), 0.05f, 0.18f, SR, false);
        ImpSave("poison", b, 0.2f, 0.9f);
        // thép (xích, phản đòn, sức mạnh thuần): keng kim loại + thịch + tiếng chát
        b = Buf(0.7f, SR); Mix(b, Metal(0.6f, SR, 900f, Clang, 0.35f, 0.006f), 0f, 0.6f, SR, false);
        Mix(b, Thud(140f, 60f, 0.1f), 0f, 0.8f, SR, false); Mix(b, Env(Svf(Noise(0.03f, SR), SR, 2, 3000f, 3000f, 1f), SR, 0.0003f, 0.015f), 0f, 0.8f, SR, false);
        ImpSave("steel", b, 0.25f, 1f);
    }

    /// <summary>Cân âm lượng các tiếng trúng: cùng một mức, nhỏ hơn tiếng niệm (lớp phụ, không lấn tiếng chính).</summary>
    static void PostImpacts(string dir)
    {
        int sr, ch;
        foreach (string n in ImpactNames)
        {
            string path = Path.Combine(dir, "imp_" + n + ".wav");
            if (!File.Exists(path)) continue;
            var x = ReadMono(path, out sr, out ch);
            float l = Loud(x, sr);
            if (l < 1e-5f) continue;
            GainLimit(x, 0.19f / l, 0.95f);
            WriteMono(path, x, sr);
        }
    }

    /// <summary>Chỉ tạo các tiếng trúng (không đụng tới tiếng / nhạc khác). Dùng từ dòng lệnh: -executeMethod AudioGen.BatchImpacts</summary>
    public static void BatchImpacts()
    {
        string dir = Path.Combine(UnityEngine.Application.dataPath, "Resources/Audio");
        outDir = dir;
        log.Clear();
        MakeImpacts();
        PostImpacts(dir);
        UnityEngine.Debug.Log("[AudioGen] impacts\n" + string.Join("\n", log.ToArray()));
        UnityEditor.AssetDatabase.Refresh();
        if (UnityEngine.Application.isBatchMode) UnityEditor.EditorApplication.Exit(0);
    }
}
