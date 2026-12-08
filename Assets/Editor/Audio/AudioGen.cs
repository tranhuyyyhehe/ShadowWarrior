// Tổng hợp toàn bộ âm thanh của game bằng code (không dùng file thu âm của ai): hiệu ứng + nhạc nền.
// Chạy trong Unity: menu Shadow Warrior > Audio > Sound Generator. Nhạc trong trận: AudioBattleMusic.cs.
// (int)(float)(...) là cố ý: Mono trong Unity tính số lẻ ở độ chính xác cao hơn, không ép về float thì độ dài lệch 1 mẫu và mọi số ngẫu nhiên phía sau lệch theo.
// Ghi WAV vào Assets/Resources/Audio. File nằm trong thư mục Editor nên không vào bản build.
#pragma warning disable 1717   // x = (float)x: cố ý ép về float, xem dòng trên
using System;
using System.IO;
using System.Collections.Generic;

public static partial class AudioGen
{
    const int SR = 44100;      // hiệu ứng
    const int MR = 32000;      // nhạc nền (file dài nên dùng tần số lấy mẫu thấp hơn)
    static Random rng = new Random(7);
    static string outDir;
    static readonly List<string> log = new List<string>();

    static float Rnd() { return (float)(rng.NextDouble() * 2.0 - 1.0); }
    static float R01() { return (float)rng.NextDouble(); }

    // ------------------------------------------------------------------ khối cơ bản
    static float[] Buf(float sec, int sr) { sec = (float)sec; return new float[(int)(float)(sec * sr)]; }

    /// <summary>Cộng src vào dst tại thời điểm t (giây). wrap = cuộn vòng về đầu (dùng cho nhạc lặp).</summary>
    static void Mix(float[] dst, float[] src, float t, float gain, int sr, bool wrap)
    {
        t = (float)t;
        int o = (int)(float)(t * sr);
        for (int i = 0; i < src.Length; i++)
        {
            int k = o + i;
            if (k >= dst.Length) { if (!wrap) break; k %= dst.Length; }
            if (k < 0) { if (!wrap) continue; k += dst.Length; if (k < 0) continue; }
            dst[k] += src[i] * gain;
        }
    }

    static float[] Noise(float sec, int sr)
    {
        var b = Buf(sec, sr);
        for (int i = 0; i < b.Length; i++) b[i] = Rnd();
        return b;
    }

    /// <summary>Lọc 2 cực (state variable): mode 0 = thông thấp, 1 = thông dải, 2 = thông cao. Tần số cắt đổi dần f0 -> f1 (-> f2 nếu có).</summary>
    static float[] Svf(float[] x, int sr, int mode, float f0, float f1, float q, float f2 = -1f)
    {
        var y = new float[x.Length];
        double lp = 0, bp = 0;
        for (int i = 0; i < x.Length; i++)
        {
            float t = i / (float)Math.Max(1, x.Length - 1);
            float f = f2 < 0f ? f0 * (float)Math.Pow(f1 / f0, t) : (t < 0.5f ? f0 * (float)Math.Pow(f1 / f0, t * 2f) : f1 * (float)Math.Pow(f2 / f1, (t - 0.5f) * 2f));
            double g = 2.0 * Math.Sin(Math.PI * Math.Min(f, sr * 0.15f) / sr);
            double hp = x[i] - lp - bp / q;
            bp += g * hp;
            lp += g * bp;
            y[i] = (float)(mode == 0 ? lp : (mode == 1 ? bp : hp));
        }
        return y;
    }

    /// <summary>Sóng sin có cao độ trượt f0 -> f1 theo hàm mũ. shape: 0 = sin, 1 = răng cưa mềm, 2 = vuông mềm.</summary>
    static float[] Tone(float sec, int sr, float f0, float f1, int shape = 0)
    {
        var b = Buf(sec, sr);
        double ph = 0;
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)Math.Max(1, b.Length - 1);
            double f = f0 * Math.Pow(f1 / f0, t);
            ph += f / sr;
            double p = ph - Math.Floor(ph);
            double v;
            if (shape == 1) { v = 0; for (int h = 1; h <= 8; h++) v += Math.Sin(2 * Math.PI * p * h) / h; v *= 0.6; }
            else if (shape == 2) { v = 0; for (int h = 1; h <= 9; h += 2) v += Math.Sin(2 * Math.PI * p * h) / h; v *= 0.8; }
            else v = Math.Sin(2 * Math.PI * p);
            b[i] = (float)v;
        }
        return b;
    }

    /// <summary>Đường bao: lên trong a giây rồi tắt dần theo hàm mũ (decay = thời gian còn ~5%).</summary>
    static float[] Env(float[] x, int sr, float a, float decay)
    {
        for (int i = 0; i < x.Length; i++)
        {
            float t = i / (float)sr;
            float e = t < a ? t / Math.Max(1e-5f, a) : (float)Math.Exp(-3.0 * (t - a) / Math.Max(1e-4f, decay));
            x[i] *= e;
        }
        return x;
    }

    /// <summary>Đường bao hình chuông: lên tới đỉnh ở 'peak' (0..1 độ dài) rồi xuống, mượt hai đầu.</summary>
    static float[] Bell(float[] x, float peak, float sharp = 1f)
    {
        for (int i = 0; i < x.Length; i++)
        {
            float t = i / (float)Math.Max(1, x.Length - 1);
            float e = t < peak ? t / peak : 1f - (t - peak) / (1f - peak);
            x[i] *= (float)Math.Pow(Math.Max(0f, e), sharp);
        }
        return x;
    }

    static float[] Gain(float[] x, float g) { for (int i = 0; i < x.Length; i++) x[i] *= g; return x; }

    static float[] Am(float[] x, int sr, float hz, float depth)
    {
        for (int i = 0; i < x.Length; i++) x[i] *= 1f - depth * 0.5f * (1f + (float)Math.Sin(2 * Math.PI * hz * i / sr));
        return x;
    }

    /// <summary>Dây gảy (Karplus-Strong). bright 0..1: âm sáng / gắt; decay: độ ngân.</summary>
    static float[] Pluck(float sec, int sr, float freq, float bright, float decay)
    {
        freq = (float)freq;
        int n = Math.Max(2, (int)(float)(sr / freq));
        var d = new float[n];
        float prev = 0f;
        for (int i = 0; i < n; i++) { float w = Rnd(); prev = prev + (w - prev) * (0.25f + 0.75f * bright); d[i] = prev; }
        var b = Buf(sec, sr);
        int p = 0;
        float damp = 0.5f - 0.12f * (1f - bright) * 0f;
        for (int i = 0; i < b.Length; i++)
        {
            int q = (p + 1) % n;
            float v = (d[p] * damp + d[q] * (1f - damp)) * decay;
            b[i] = d[p];
            d[p] = v;
            p = q;
        }
        // chặn đuôi để không bị cắt cụt
        int fade = Math.Min(b.Length, (int)(float)(0.03f * sr));
        for (int i = 0; i < fade; i++) b[b.Length - 1 - i] *= i / (float)fade;
        return b;
    }

    /// <summary>Tiếng kim loại / chuông: tổng các âm bội không điều hoà, mỗi âm tắt nhanh dần theo tần số.</summary>
    static float[] Metal(float sec, int sr, float baseF, float[] ratios, float decay, float detune = 0f)
    {
        var b = Buf(sec, sr);
        for (int k = 0; k < ratios.Length; k++)
        {
            float f = baseF * ratios[k] * (1f + detune * Rnd());
            float dk = decay / (1f + k * 0.55f);
            float amp = 1f / (1f + k * 0.6f);
            double ph = R01() * 6.28;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)sr;
                b[i] += amp * (float)(Math.Sin(ph + 2 * Math.PI * f * t) * Math.Exp(-3.0 * t / dk));
            }
        }
        return b;
    }

    /// <summary>Trống: thân trống trượt cao độ + tiếng dùi chạm mặt.</summary>
    static float[] Drum(int sr, float f0, float f1, float decay, float click)
    {
        float sec = decay * 1.6f + 0.05f;
        var body = Buf(sec, sr);
        double ph = 0;
        for (int i = 0; i < body.Length; i++)
        {
            float t = i / (float)sr;
            double f = f1 + (f0 - f1) * Math.Exp(-t / 0.035);
            ph += f / sr;
            body[i] = (float)(Math.Sin(2 * Math.PI * ph) * Math.Exp(-3.0 * t / decay));
        }
        if (click > 0f)
        {
            var c = Env(Svf(Noise(0.05f, sr), sr, 0, 2500f, 600f, 0.8f), sr, 0.001f, 0.03f);
            Mix(body, c, 0f, click, sr, false);
        }
        int fade = Math.Min(body.Length, (int)(float)(0.02f * sr));
        for (int i = 0; i < fade; i++) body[body.Length - 1 - i] *= i / (float)fade;
        return body;
    }

    /// <summary>Vang phòng đơn giản (4 comb + 2 allpass). loop = true: chạy 2 vòng, lấy vòng sau để đuôi vang nối liền đầu.</summary>
    static float[] Reverb(float[] x, int sr, float wet, float size, bool loop)
    {
        float[] cd = { 0.0297f, 0.0371f, 0.0411f, 0.0437f };
        float[] ad = { 0.005f, 0.0017f };
        int n = x.Length;
        var combs = new float[4][]; var ci = new int[4];
        for (int k = 0; k < 4; k++) combs[k] = new float[Math.Max(1, (int)(float)(cd[k] * size * sr))];
        var aps = new float[2][]; var ai = new int[2];
        for (int k = 0; k < 2; k++) aps[k] = new float[Math.Max(1, (int)(float)(ad[k] * sr))];
        float fb = 0.80f;
        var y = new float[n];
        int passes = loop ? 2 : 1;
        var lpState = new float[4];
        for (int ps = 0; ps < passes; ps++)
            for (int i = 0; i < n; i++)
            {
                float inp = x[i], acc = 0f;
                for (int k = 0; k < 4; k++)
                {
                    float o = combs[k][ci[k]];
                    lpState[k] = o + (lpState[k] - o) * 0.35f;
                    combs[k][ci[k]] = inp + lpState[k] * fb;
                    ci[k] = (ci[k] + 1) % combs[k].Length;
                    acc += o;
                }
                acc *= 0.25f;
                for (int k = 0; k < 2; k++)
                {
                    float bo = aps[k][ai[k]];
                    float v = acc + bo * 0.6f;
                    aps[k][ai[k]] = v;
                    ai[k] = (ai[k] + 1) % aps[k].Length;
                    acc = bo - v * 0.6f;
                }
                if (ps == passes - 1) y[i] = x[i] + acc * wet;
            }
        return y;
    }

    /// <summary>Thêm khoảng lặng ở cuối để đuôi vang có chỗ tắt.</summary>
    static float[] Pad(float[] x, float sec, int sr)
    {
        var y = new float[x.Length + (int)(float)(sec * sr)];
        Array.Copy(x, y, x.Length);
        return y;
    }

    static void Save(string name, float[] x, int sr, float peak = 0.9f, bool fadeEnds = true)
    {
        float m = 0f; double sq = 0;
        for (int i = 0; i < x.Length; i++) { float a = Math.Abs(x[i]); if (a > m) m = a; }
        float g = m > 1e-6f ? peak / m : 1f;
        if (fadeEnds)
        {
            int f = Math.Min(x.Length / 2, (int)(float)(0.004f * sr));
            for (int i = 0; i < f; i++) { x[i] *= i / (float)f; x[x.Length - 1 - i] *= i / (float)f; }
        }
        string path = Path.Combine(outDir, name + ".wav");
        using (var bw = new BinaryWriter(File.Create(path)))
        {
            int bytes = x.Length * 2;
            bw.Write(new[] { 'R', 'I', 'F', 'F' }); bw.Write(36 + bytes); bw.Write(new[] { 'W', 'A', 'V', 'E' });
            bw.Write(new[] { 'f', 'm', 't', ' ' }); bw.Write(16); bw.Write((short)1); bw.Write((short)1);
            bw.Write(sr); bw.Write(sr * 2); bw.Write((short)2); bw.Write((short)16);
            bw.Write(new[] { 'd', 'a', 't', 'a' }); bw.Write(bytes);
            for (int i = 0; i < x.Length; i++)
            {
                double v = Math.Tanh(x[i] * g * 1.05) / Math.Tanh(1.05);       // bão hoà mềm, không bao giờ vỡ tiếng
                sq += v * v;
                bw.Write((short)Math.Max(-32767, Math.Min(32767, (int)Math.Round(v * 32767.0))));
            }
        }
        log.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0,-18} {1,6:0.00}s  rms {2:0.000}", name, x.Length / (float)sr, Math.Sqrt(sq / Math.Max(1, x.Length))));
    }

    // ------------------------------------------------------------------ mảnh ghép dùng lại
    static float[] Whoosh(float sec, float f0, float f1, float f2, float q, float peak)
    {
        return Bell(Svf(Noise(sec, SR), SR, 1, f0, f1, q, f2), peak, 1.6f);
    }

    static float[] Thud(float f0, float f1, float decay)
    {
        return Drum(SR, f0, f1, decay, 0.5f);
    }

    static readonly float[] Clang = { 1f, 2.39f, 4.22f, 6.65f, 9.3f };
    static readonly float[] BellR = { 1f, 2f, 3.01f, 4.17f, 5.43f };
    static readonly float[] GongR = { 1f, 1.48f, 2.11f, 2.76f, 3.52f, 4.6f, 5.9f };

    // ================================================================== hiệu ứng
    static void MakeSfx()
    {
        // ---------- giao diện ----------
        {   // gõ mõ gỗ
            var b = Buf(0.07f, SR);
            Mix(b, Env(Tone(0.06f, SR, 980f, 880f), SR, 0.001f, 0.035f), 0f, 0.9f, SR, false);
            Mix(b, Env(Svf(Noise(0.02f, SR), SR, 2, 3000f, 3000f, 0.8f), SR, 0.0005f, 0.008f), 0f, 0.4f, SR, false);
            Save("ui_click", b, SR, 0.7f);
        }
        {
            var b = Buf(0.05f, SR);
            Mix(b, Env(Tone(0.05f, SR, 660f, 600f), SR, 0.001f, 0.025f), 0f, 0.8f, SR, false);
            Save("ui_tab", b, SR, 0.5f);
        }
        {   // mở bảng: giấy trượt + nốt ngắn đi lên
            var b = Buf(0.22f, SR);
            Mix(b, Whoosh(0.2f, 1200f, 4200f, 2600f, 1.2f, 0.4f), 0f, 0.6f, SR, false);
            Mix(b, Env(Pluck(0.2f, SR, 440f, 0.5f, 0.992f), SR, 0.001f, 0.15f), 0.02f, 0.6f, SR, false);
            Save("ui_open", b, SR, 0.6f);
        }
        {
            var b = Buf(0.2f, SR);
            Mix(b, Whoosh(0.18f, 3600f, 1500f, 700f, 1.2f, 0.3f), 0f, 0.6f, SR, false);
            Mix(b, Env(Pluck(0.18f, SR, 330f, 0.4f, 0.99f), SR, 0.001f, 0.12f), 0.02f, 0.5f, SR, false);
            Save("ui_close", b, SR, 0.55f);
        }
        {   // mua đồ: 3 đồng xu chạm nhau
            var b = Buf(0.5f, SR);
            float[] t = { 0f, 0.07f, 0.16f }; float[] f = { 2700f, 3400f, 3050f };
            for (int i = 0; i < 3; i++) Mix(b, Metal(0.3f, SR, f[i], new[] { 1f, 1.52f, 2.31f, 3.4f }, 0.22f, 0.01f), t[i], 0.6f, SR, false);
            Save("ui_buy", Reverb(b, SR, 0.25f, 0.6f, false), SR, 0.7f);
        }
        {   // mặc đồ: khoá kim loại cài lại
            var b = Buf(0.35f, SR);
            Mix(b, Env(Svf(Noise(0.04f, SR), SR, 1, 1800f, 900f, 2f), SR, 0.001f, 0.02f), 0f, 0.9f, SR, false);
            Mix(b, Metal(0.3f, SR, 620f, Clang, 0.18f), 0.03f, 0.55f, SR, false);
            Mix(b, Thud(180f, 90f, 0.06f), 0.03f, 0.5f, SR, false);
            Save("ui_equip", b, SR, 0.7f);
        }
        {   // không đủ điều kiện: 2 tiếng trầm cụt
            var b = Buf(0.3f, SR);
            for (int i = 0; i < 2; i++) Mix(b, Env(Svf(Tone(0.1f, SR, 150f, 130f, 2), SR, 0, 900f, 700f, 1f), SR, 0.003f, 0.07f), i * 0.13f, 0.8f, SR, false);
            Save("ui_error", b, SR, 0.6f);
        }
        {   // lên cấp: 4 nốt chuông đi lên
            var b = Buf(1.3f, SR);
            float[] f = { 587.3f, 784f, 880f, 1174.7f };
            for (int i = 0; i < 4; i++) Mix(b, Metal(0.9f, SR, f[i], BellR, 0.6f), i * 0.11f, 0.5f, SR, false);
            Mix(b, Whoosh(0.5f, 2000f, 7000f, 9000f, 1f, 0.7f), 0f, 0.25f, SR, false);
            Save("ui_levelup", Reverb(b, SR, 0.35f, 1f, false), SR, 0.8f);
        }

        // ---------- vung vũ khí ----------
        Save("swing_blade", Whoosh(0.2f, 1400f, 4200f, 1300f, 2.2f, 0.45f), SR, 0.75f);
        Save("swing_light", Whoosh(0.12f, 3000f, 6500f, 3200f, 2.5f, 0.4f), SR, 0.6f);
        {
            var b = Buf(0.38f, SR);
            Mix(b, Whoosh(0.36f, 350f, 1500f, 280f, 1.6f, 0.5f), 0f, 1f, SR, false);
            Mix(b, Whoosh(0.3f, 90f, 220f, 70f, 1.2f, 0.5f), 0.03f, 0.9f, SR, false);
            Save("swing_heavy", b, SR, 0.85f);
        }
        {   // gậy xoay: tiếng vù có nhịp
            var b = Am(Whoosh(0.26f, 700f, 2000f, 800f, 2f, 0.5f), SR, 22f, 0.7f);
            Save("swing_staff", b, SR, 0.7f);
        }
        {   // xích liềm: vù dài + mắt xích lách cách
            var b = Buf(0.42f, SR);
            Mix(b, Whoosh(0.36f, 900f, 3200f, 1500f, 2f, 0.55f), 0f, 0.8f, SR, false);
            for (int i = 0; i < 9; i++)
                Mix(b, Metal(0.06f, SR, 2600f + 2400f * R01(), new[] { 1f, 1.7f, 2.9f }, 0.035f), 0.02f + i * 0.036f + 0.01f * R01(), 0.22f + 0.2f * R01(), SR, false);
            Save("swing_chain", b, SR, 0.75f);
        }
        Save("swing_fist", Whoosh(0.1f, 500f, 1500f, 600f, 1.4f, 0.35f), SR, 0.6f);

        // ---------- trúng đòn ----------
        {   // lưỡi kiếm chém trúng: xé + ngân kim loại ngắn + thân trầm
            var b = Buf(0.22f, SR);
            Mix(b, Env(Svf(Noise(0.09f, SR), SR, 2, 2200f, 5200f, 0.9f), SR, 0.0008f, 0.05f), 0f, 0.9f, SR, false);
            Mix(b, Metal(0.18f, SR, 1900f, new[] { 1f, 1.61f, 2.47f }, 0.09f), 0f, 0.3f, SR, false);
            Mix(b, Thud(170f, 70f, 0.07f), 0f, 0.7f, SR, false);
            Save("hit", b, SR, 0.85f);
        }
        {   // đấm / gậy: bịch đục
            var b = Buf(0.2f, SR);
            Mix(b, Thud(150f, 55f, 0.11f), 0f, 1f, SR, false);
            Mix(b, Env(Svf(Noise(0.06f, SR), SR, 0, 1400f, 400f, 0.9f), SR, 0.001f, 0.035f), 0f, 0.7f, SR, false);
            Save("hit_blunt", b, SR, 0.85f);
        }
        {   // đòn nặng: nổ trầm + xé + rung
            var b = Buf(0.5f, SR);
            Mix(b, Thud(120f, 38f, 0.28f), 0f, 1f, SR, false);
            Mix(b, Env(Svf(Noise(0.16f, SR), SR, 1, 2600f, 500f, 0.8f), SR, 0.001f, 0.09f), 0f, 0.8f, SR, false);
            Mix(b, Metal(0.3f, SR, 820f, Clang, 0.14f), 0.005f, 0.25f, SR, false);
            Save("hit_heavy", Reverb(b, SR, 0.15f, 0.7f, false), SR, 0.95f);
        }
        {   // đỡ đòn: thép chạm thép
            var b = Buf(0.4f, SR);
            Mix(b, Metal(0.38f, SR, 760f, Clang, 0.3f, 0.01f), 0f, 0.8f, SR, false);
            Mix(b, Env(Svf(Noise(0.03f, SR), SR, 2, 4000f, 6000f, 0.9f), SR, 0.0005f, 0.012f), 0f, 0.7f, SR, false);
            Save("block", b, SR, 0.8f);
        }
        {   // đỡ hoàn hảo: thép chạm + chuông sáng ngân
            var b = Buf(0.9f, SR);
            Mix(b, Metal(0.4f, SR, 900f, Clang, 0.25f), 0f, 0.6f, SR, false);
            Mix(b, Metal(0.85f, SR, 1568f, BellR, 0.7f), 0.02f, 0.5f, SR, false);
            Mix(b, Metal(0.8f, SR, 2349f, BellR, 0.6f), 0.07f, 0.35f, SR, false);
            Save("perfect", Reverb(b, SR, 0.4f, 1f, false), SR, 0.85f);
        }
        {   // bị đánh: hự + va
            var b = Buf(0.28f, SR);
            Mix(b, Env(Svf(Tone(0.24f, SR, 170f, 95f, 1), SR, 1, 700f, 420f, 2.5f), SR, 0.01f, 0.14f), 0f, 1f, SR, false);
            Mix(b, Thud(140f, 60f, 0.08f), 0f, 0.7f, SR, false);
            Mix(b, Env(Svf(Noise(0.05f, SR), SR, 0, 1800f, 500f, 0.8f), SR, 0.001f, 0.03f), 0f, 0.5f, SR, false);
            Save("hurt", b, SR, 0.8f);
        }
        {   // đối thủ gục: trầm xuống + tan thành bụi
            var b = Buf(0.9f, SR);
            Mix(b, Env(Svf(Tone(0.5f, SR, 260f, 55f, 1), SR, 0, 1200f, 250f, 1.2f), SR, 0.005f, 0.3f), 0f, 0.9f, SR, false);
            Mix(b, Bell(Svf(Noise(0.8f, SR), SR, 2, 2500f, 7000f, 0.8f), 0.15f, 2f), 0.05f, 0.35f, SR, false);
            Mix(b, Thud(100f, 40f, 0.2f), 0f, 0.8f, SR, false);
            Save("enemy_die", Reverb(b, SR, 0.25f, 1f, false), SR, 0.85f);
        }

        // ---------- di chuyển ----------
        Save("dodge", Whoosh(0.22f, 2600f, 1200f, 500f, 1.2f, 0.25f), SR, 0.6f);
        {
            var b = Buf(0.16f, SR);
            Mix(b, Env(Tone(0.14f, SR, 190f, 430f), SR, 0.005f, 0.08f), 0f, 0.5f, SR, false);
            Mix(b, Whoosh(0.14f, 800f, 2400f, 1600f, 1.2f, 0.3f), 0f, 0.7f, SR, false);
            Save("jump", b, SR, 0.55f);
        }
        {
            var b = Buf(0.22f, SR);
            Mix(b, Thud(130f, 60f, 0.09f), 0f, 0.9f, SR, false);
            Mix(b, Env(Svf(Noise(0.18f, SR), SR, 0, 1500f, 500f, 0.8f), SR, 0.002f, 0.1f), 0f, 0.4f, SR, false);
            Save("land", b, SR, 0.55f);
        }

        // ---------- báo trước đòn ----------
        {   // gồng đòn cận chiến: rít căng dần
            var b = Buf(0.42f, SR);
            Mix(b, Bell(Am(Tone(0.4f, SR, 210f, 520f, 1), SR, 28f, 0.5f), 0.85f, 1.5f), 0f, 0.5f, SR, false);
            Mix(b, Bell(Svf(Noise(0.4f, SR), SR, 1, 600f, 3200f, 2f), 0.9f, 2f), 0f, 0.7f, SR, false);
            Save("windup", b, SR, 0.6f);
        }
        {   // kéo dây cung
            var b = Buf(0.42f, SR);
            Mix(b, Bell(Am(Svf(Tone(0.4f, SR, 300f, 760f, 2), SR, 0, 1800f, 2600f, 1.5f), SR, 45f, 0.8f), 0.9f, 1.3f), 0f, 0.7f, SR, false);
            Save("windup_ranged", b, SR, 0.5f);
        }
        {   // bắn tên: dây bật + tên rít
            var b = Buf(0.36f, SR);
            Mix(b, Env(Pluck(0.2f, SR, 185f, 0.7f, 0.985f), SR, 0.001f, 0.1f), 0f, 0.9f, SR, false);
            Mix(b, Whoosh(0.3f, 2500f, 5200f, 1800f, 3f, 0.2f), 0.02f, 0.7f, SR, false);
            Save("arrow", b, SR, 0.7f);
        }

        // ---------- phép ----------
        {   // hồi máu: hợp âm chuông mềm đi lên
            var b = Buf(1.1f, SR);
            float[] f = { 523.3f, 659.3f, 784f, 1046.5f };
            for (int i = 0; i < 4; i++) Mix(b, Env(Tone(0.8f, SR, f[i], f[i]), SR, 0.02f, 0.5f), i * 0.09f, 0.4f, SR, false);
            Mix(b, Bell(Svf(Noise(0.7f, SR), SR, 2, 5000f, 9000f, 0.8f), 0.5f, 2f), 0.05f, 0.12f, SR, false);
            Save("heal", Reverb(b, SR, 0.45f, 1.1f, false), SR, 0.75f);
        }
        {   // buff: năng lượng dâng lên
            var b = Buf(0.8f, SR);
            Mix(b, Bell(Svf(Tone(0.7f, SR, 110f, 330f, 1), SR, 0, 500f, 3500f, 1.5f), 0.8f, 1.2f), 0f, 0.7f, SR, false);
            Mix(b, Bell(Tone(0.7f, SR, 220f, 660f), 0.8f, 1.2f), 0f, 0.4f, SR, false);
            Mix(b, Metal(0.4f, SR, 1318f, BellR, 0.3f), 0.5f, 0.35f, SR, false);
            Save("buff", Reverb(b, SR, 0.3f, 0.9f, false), SR, 0.75f);
        }
        {   // khiên: thuỷ tinh ngân
            var b = Buf(0.8f, SR);
            Mix(b, Env(Am(Tone(0.75f, SR, 440f, 440f), SR, 7f, 0.4f), SR, 0.08f, 0.5f), 0f, 0.5f, SR, false);
            Mix(b, Env(Tone(0.75f, SR, 660f, 662f), SR, 0.1f, 0.5f), 0f, 0.4f, SR, false);
            Mix(b, Metal(0.5f, SR, 2093f, BellR, 0.35f), 0.02f, 0.3f, SR, false);
            Save("shield", Reverb(b, SR, 0.4f, 1f, false), SR, 0.7f);
        }
        {   // lửa: bùng + lách tách
            var b = Buf(0.8f, SR);
            Mix(b, Bell(Svf(Noise(0.75f, SR), SR, 0, 300f, 2600f, 0.9f, 500f), 0.3f, 1.3f), 0f, 1f, SR, false);
            for (int i = 0; i < 22; i++) Mix(b, Env(Svf(Noise(0.012f, SR), SR, 2, 3000f, 3000f, 0.8f), SR, 0.0005f, 0.006f), 0.05f + 0.65f * R01(), 0.5f * R01(), SR, false);
            Mix(b, Thud(110f, 45f, 0.2f), 0.02f, 0.6f, SR, false);
            Save("spell_fire", b, SR, 0.85f);
        }
        {   // băng: leng keng + hơi lạnh
            var b = Buf(0.7f, SR);
            for (int i = 0; i < 9; i++) Mix(b, Metal(0.3f, SR, 3000f + 4000f * R01(), new[] { 1f, 1.41f, 2.23f }, 0.16f), 0.03f * i + 0.02f * R01(), 0.35f, SR, false);
            Mix(b, Whoosh(0.5f, 6000f, 3500f, 2200f, 1.5f, 0.2f), 0f, 0.5f, SR, false);
            Save("spell_ice", Reverb(b, SR, 0.3f, 0.8f, false), SR, 0.75f);
        }
        {   // sét: nổ xé + rè điện
            var b = Buf(0.55f, SR);
            Mix(b, Env(Svf(Noise(0.2f, SR), SR, 2, 1500f, 4000f, 0.8f), SR, 0.0005f, 0.07f), 0f, 1f, SR, false);
            var z = Tone(0.4f, SR, 95f, 60f, 2);
            for (int i = 0; i < z.Length; i++) z[i] *= (R01() < 0.55f ? 1f : 0f);
            Mix(b, Env(Svf(z, SR, 2, 1200f, 2500f, 0.9f), SR, 0.001f, 0.25f), 0.01f, 0.7f, SR, false);
            Mix(b, Thud(90f, 35f, 0.25f), 0.01f, 0.8f, SR, false);
            Save("spell_lightning", Reverb(b, SR, 0.25f, 1.2f, false), SR, 0.9f);
        }
        {   // bóng tối: trầm rền + hút ngược
            var b = Buf(0.8f, SR);
            Mix(b, Bell(Am(Tone(0.75f, SR, 74f, 58f, 1), SR, 13f, 0.5f), 0.7f, 1.2f), 0f, 0.9f, SR, false);
            Mix(b, Bell(Svf(Noise(0.7f, SR), SR, 1, 300f, 1800f, 3f), 0.92f, 2.5f), 0f, 0.7f, SR, false);
            Save("spell_dark", Reverb(b, SR, 0.3f, 1.2f, false), SR, 0.8f);
        }
        {   // gió / sóng kiếm: vệt rít dài
            var b = Buf(0.5f, SR);
            Mix(b, Whoosh(0.46f, 900f, 5200f, 2500f, 2.5f, 0.3f), 0f, 1f, SR, false);
            Mix(b, Metal(0.25f, SR, 2400f, new[] { 1f, 1.5f }, 0.12f), 0.02f, 0.15f, SR, false);
            Save("spell_wind", b, SR, 0.75f);
        }
        {   // đất: rền + đá vỡ
            var b = Buf(0.95f, SR);
            Mix(b, Bell(Svf(Noise(0.9f, SR), SR, 0, 160f, 90f, 1.2f), 0.15f, 1.2f), 0f, 1.6f, SR, false);
            Mix(b, Thud(95f, 32f, 0.4f), 0f, 1f, SR, false);
            for (int i = 0; i < 7; i++) Mix(b, Env(Svf(Noise(0.05f, SR), SR, 1, 900f + 900f * R01(), 500f, 1.5f), SR, 0.001f, 0.03f), 0.05f + 0.5f * R01(), 0.5f, SR, false);
            Save("spell_earth", b, SR, 0.95f);
        }
        {   // dịch chuyển
            var b = Buf(0.4f, SR);
            Mix(b, Bell(Tone(0.3f, SR, 300f, 1800f), 0.8f, 1.5f), 0f, 0.4f, SR, false);
            Mix(b, Whoosh(0.3f, 1500f, 7000f, 3000f, 2f, 0.7f), 0f, 0.7f, SR, false);
            Mix(b, Metal(0.25f, SR, 1760f, BellR, 0.15f), 0.22f, 0.3f, SR, false);
            Save("teleport", Reverb(b, SR, 0.3f, 0.8f, false), SR, 0.7f);
        }
        {   // bom khói
            var b = Buf(0.45f, SR);
            Mix(b, Env(Svf(Noise(0.42f, SR), SR, 0, 2200f, 350f, 0.8f), SR, 0.004f, 0.28f), 0f, 1f, SR, false);
            Mix(b, Thud(120f, 60f, 0.07f), 0f, 0.6f, SR, false);
            Save("smoke", b, SR, 0.65f);
        }

        // ---------- boss ----------
        {   // gầm
            var b = Buf(1.1f, SR);
            var g = Am(Tone(1.0f, SR, 82f, 58f, 1), SR, 31f, 0.75f);
            Mix(b, Bell(Svf(g, SR, 1, 380f, 620f, 1.8f, 300f), 0.25f, 1f), 0f, 1.2f, SR, false);
            Mix(b, Bell(Svf(Noise(1.0f, SR), SR, 1, 500f, 900f, 2.5f, 350f), 0.25f, 1.2f), 0f, 0.6f, SR, false);
            Save("boss_roar", Reverb(b, SR, 0.3f, 1.3f, false), SR, 0.95f);
        }
        {   // nện đất
            var b = Buf(1.0f, SR);
            Mix(b, Thud(105f, 28f, 0.55f), 0f, 1.2f, SR, false);
            Mix(b, Bell(Svf(Noise(0.9f, SR), SR, 0, 220f, 80f, 1.1f), 0.06f, 1.5f), 0f, 1.5f, SR, false);
            Mix(b, Env(Svf(Noise(0.2f, SR), SR, 1, 2200f, 400f, 0.8f), SR, 0.001f, 0.1f), 0f, 0.7f, SR, false);
            Save("boss_slam", Reverb(b, SR, 0.2f, 1.2f, false), SR, 0.98f);
        }
        {   // thiên thạch rơi: rít xuống
            var b = Buf(1.1f, SR);
            Mix(b, Bell(Tone(1.05f, SR, 1700f, 180f), 0.85f, 1.4f), 0f, 0.35f, SR, false);
            Mix(b, Bell(Svf(Noise(1.05f, SR), SR, 1, 3500f, 500f, 3f), 0.9f, 1.6f), 0f, 0.8f, SR, false);
            Save("boss_meteor", b, SR, 0.7f);
        }
        {   // đổi giai đoạn: cồng trầm + dâng
            var b = Buf(1.8f, SR);
            Mix(b, Metal(1.7f, SR, 98f, GongR, 1.5f, 0.004f), 0f, 0.9f, SR, false);
            Mix(b, Bell(Svf(Noise(0.9f, SR), SR, 1, 300f, 3000f, 2f), 0.85f, 2f), 0f, 0.5f, SR, false);
            Mix(b, Thud(90f, 30f, 0.5f), 0.85f, 1f, SR, false);
            Save("boss_phase", Reverb(b, SR, 0.35f, 1.4f, false), SR, 0.95f);
        }

        // ---------- trận đấu ----------
        {   // cồng mở hiệp
            var b = Buf(2.2f, SR);
            Mix(b, Metal(2.1f, SR, 146.8f, GongR, 1.9f, 0.003f), 0f, 1f, SR, false);
            Mix(b, Env(Svf(Noise(0.06f, SR), SR, 0, 1500f, 500f, 0.8f), SR, 0.001f, 0.03f), 0f, 0.5f, SR, false);
            Save("gong", Reverb(b, SR, 0.35f, 1.4f, false), SR, 0.85f);
        }
        {   // K.O.
            var b = Buf(1.4f, SR);
            Mix(b, Thud(130f, 30f, 0.7f), 0f, 1.2f, SR, false);
            Mix(b, Env(Svf(Noise(0.25f, SR), SR, 1, 3000f, 400f, 0.8f), SR, 0.001f, 0.12f), 0f, 0.9f, SR, false);
            Mix(b, Metal(1.2f, SR, 220f, GongR, 1.0f), 0.01f, 0.4f, SR, false);
            Save("ko", Reverb(b, SR, 0.4f, 1.5f, false), SR, 0.98f);
        }
        {   // tim đập: 2 nhịp trầm "thịch thịch"
            var b = Buf(0.5f, SR);
            Mix(b, Drum(SR, 70f, 42f, 0.16f, 0.05f), 0f, 1f, SR, false);
            Mix(b, Drum(SR, 62f, 38f, 0.14f, 0.03f), 0.2f, 0.7f, SR, false);
            Save("heartbeat", Svf(b, SR, 0, 400f, 400f, 0.7f), SR, 0.8f);
        }
        {   // đếm nhịp sắp hết giờ
            var b = Buf(0.09f, SR);
            Mix(b, Env(Tone(0.08f, SR, 1320f, 1320f), SR, 0.001f, 0.05f), 0f, 0.8f, SR, false);
            Save("tick", b, SR, 0.5f);
        }
        {   // thắng: koto đi lên + trống
            var b = Buf(2.8f, SR);
            float[] f = { 293.7f, 392f, 440f, 587.3f, 784f, 880f, 1174.7f };
            float[] t = { 0f, 0.12f, 0.24f, 0.36f, 0.6f, 0.72f, 0.96f };
            for (int i = 0; i < f.Length; i++) Mix(b, PluckT(1.6f, SR, f[i], 0.6f, 0.997f), t[i], 0.6f, SR, false);     // bản 3.19n: đúng cao độ (Pluck cũ lệch tới 17 cent)
            Mix(b, Drum(SR, 120f, 62f, 0.4f, 0.6f), 0f, 0.9f, SR, false);
            Mix(b, Drum(SR, 120f, 62f, 0.4f, 0.6f), 0.6f, 0.8f, SR, false);
            Mix(b, Drum(SR, 110f, 55f, 0.6f, 0.7f), 0.96f, 1f, SR, false);
            Mix(b, Metal(1.6f, SR, 1174.7f, BellR, 1.2f), 0.96f, 0.3f, SR, false);
            Save("win", Reverb(b, SR, 0.35f, 1.3f, false), SR, 0.85f);
        }
        {   // thua: koto đi xuống + trầm rền
            var b = Buf(3.0f, SR);
            float[] f = { 440f, 349.2f, 311.1f, 233.1f, 220f, 146.8f };
            float[] t = { 0f, 0.28f, 0.56f, 0.9f, 1.25f, 1.7f };
            for (int i = 0; i < f.Length; i++) Mix(b, PluckT(1.8f, SR, f[i], 0.35f, 0.997f), t[i], 0.6f, SR, false);
            Mix(b, Env(Tone(2.6f, SR, 73.4f, 70f, 1), SR, 0.4f, 1.6f), 0.2f, 0.25f, SR, false);
            Mix(b, Drum(SR, 95f, 45f, 0.8f, 0.4f), 1.7f, 0.9f, SR, false);
            Save("lose", Reverb(b, SR, 0.4f, 1.5f, false), SR, 0.8f);
        }
    }

    // ================================================================== nhạc nền
    // Thang âm "In" kiểu Nhật trên nốt Rê: D, Eb, G, A, Bb
    static readonly float[] ScaleSemis = { 0f, 1f, 5f, 7f, 8f };

    static float Deg(int degree, float rootHz)
    {
        int oct = (int)Math.Floor(degree / 5.0);
        int d = ((degree % 5) + 5) % 5;
        return (float)(rootHz * (float)Math.Pow(2.0, oct + ScaleSemis[d] / 12.0));
    }

    static float[] Flute(float sec, float f)
    {
        // sáo trúc: sin + hoạ âm nhẹ, rung chậm, có hơi thở
        var b = Buf(sec, MR);
        double ph = 0;
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)MR;
            float vib = 1f + 0.006f * (float)Math.Sin(2 * Math.PI * 5.2 * t) * Math.Min(1f, t / 0.4f);
            ph += f * vib / MR;
            b[i] = (float)(Math.Sin(2 * Math.PI * ph) + 0.22 * Math.Sin(4 * Math.PI * ph) + 0.08 * Math.Sin(6 * Math.PI * ph));
        }
        var breath = Svf(Noise(sec, MR), MR, 1, f * 2f, f * 2f, 3f);
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)b.Length;
            float e = Math.Min(1f, t / 0.12f) * Math.Min(1f, (1f - t) / 0.25f);
            b[i] = (b[i] * 0.8f + breath[i] * 0.5f) * e;
        }
        return b;
    }

    static float[] PadNote(float sec, float f, float cutoff)
    {
        // dàn dây nền: 3 răng cưa lệch tông, lọc thấp, lên xuống chậm
        var b = Buf(sec, MR);
        float[] det = { 0.996f, 1f, 1.005f };
        for (int k = 0; k < 3; k++) { var s = Tone(sec, MR, f * det[k], f * det[k], 1); for (int i = 0; i < b.Length; i++) b[i] += s[i] / 3f; }
        b = Svf(b, MR, 0, cutoff, cutoff, 0.8f);
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)b.Length;
            b[i] *= Math.Min(1f, t / 0.3f) * Math.Min(1f, (1f - t) / 0.3f);
        }
        return b;
    }

    static float[] Stab(float sec, float f)
    {
        // kèn đồng trầm: vuông mềm + răng cưa, lọc mở rồi khép
        var s = Tone(sec, MR, f, f, 1);
        var q = Tone(sec, MR, f * 0.5f, f * 0.5f, 2);
        for (int i = 0; i < s.Length; i++) s[i] = s[i] * 0.7f + q[i] * 0.5f;
        return Env(Svf(s, MR, 0, 1800f, 500f, 1.2f), MR, 0.01f, sec * 0.7f);
    }

    // ------------------------------------------------------------------ bản 3.19c: nhạc / tiếng nền stereo
    sealed class St { public float[] L, R, Send; public int sr; public bool wrap; }
    static St NewSt(float sec, int sr, bool wrap) { var s = new St(); s.sr = sr; s.wrap = wrap; s.L = Buf(sec, sr); s.R = Buf(sec, sr); s.Send = Buf(sec, sr); return s; }

    /// <summary>Trộn vào 2 kênh: pan -1 (trái) .. 1 (phải), giữ công suất (giữa = to như mono); send = lượng gửi vào vang.</summary>
    static void MixP(St s, float[] src, float t, float gain, float pan, float send)
    {
        double a = (Math.Max(-1f, Math.Min(1f, pan)) + 1.0) * 0.25 * Math.PI;
        float gl = (float)(Math.Cos(a) * 1.41421), gr = (float)(Math.Sin(a) * 1.41421);
        Mix(s.L, src, t, gain * gl, s.sr, s.wrap);
        Mix(s.R, src, t, gain * gr, s.sr, s.wrap);
        if (send > 0f) Mix(s.Send, src, t, gain * send, s.sr, s.wrap);
    }

    /// <summary>Vang stereo: 2 bộ vang kích thước lệch nhau cho 2 kênh -> đuôi vang lan rộng thay vì nằm giữa.</summary>
    static void FinishSt(St s, float wet, float size, bool loop)
    {
        var rl = Reverb(s.Send, s.sr, 1f, size, loop);
        var rr = Reverb(s.Send, s.sr, 1f, size * 1.13f, loop);
        for (int i = 0; i < s.L.Length; i++) { s.L[i] += (rl[i] - s.Send[i]) * wet; s.R[i] += (rr[i] - s.Send[i]) * wet; }
    }

    static void SaveSt(string name, float[] l, float[] r, int sr, float peak, bool fadeEnds)
    {
        float m = 0f;
        for (int i = 0; i < l.Length; i++) m = Math.Max(m, Math.Max(Math.Abs(l[i]), Math.Abs(r[i])));
        float g = m > 1e-6f ? peak / m : 1f;
        if (fadeEnds)
        {
            int f = Math.Min(l.Length / 2, (int)(float)(0.004f * sr));
            for (int i = 0; i < f; i++) { float k = i / (float)f; l[i] *= k; r[i] *= k; l[l.Length - 1 - i] *= k; r[r.Length - 1 - i] *= k; }
        }
        string path = Path.Combine(outDir, name + ".wav");
        double sq = 0;
        using (var bw = new BinaryWriter(File.Create(path)))
        {
            int bytes = l.Length * 4;
            bw.Write(new[] { 'R', 'I', 'F', 'F' }); bw.Write(36 + bytes); bw.Write(new[] { 'W', 'A', 'V', 'E' });
            bw.Write(new[] { 'f', 'm', 't', ' ' }); bw.Write(16); bw.Write((short)1); bw.Write((short)2);
            bw.Write(sr); bw.Write(sr * 4); bw.Write((short)4); bw.Write((short)16);
            bw.Write(new[] { 'd', 'a', 't', 'a' }); bw.Write(bytes);
            for (int i = 0; i < l.Length; i++)
            {
                double vl = Math.Tanh(l[i] * g * 1.05) / Math.Tanh(1.05), vr = Math.Tanh(r[i] * g * 1.05) / Math.Tanh(1.05);
                sq += 0.5 * (vl * vl + vr * vr);
                bw.Write((short)Math.Max(-32767, Math.Min(32767, (int)Math.Round(vl * 32767.0))));
                bw.Write((short)Math.Max(-32767, Math.Min(32767, (int)Math.Round(vr * 32767.0))));
            }
        }
        log.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0,-18} {1,6:0.00}s  rms {2:0.000}  stereo", name, l.Length / (float)sr, Math.Sqrt(sq / Math.Max(1, l.Length))));
    }

    /// <summary>Tiếng lắc (shaker): nhiễu thông cao rất ngắn.</summary>
    static float[] Shaker(int sr, float len) { return Env(Svf(Noise(len, sr), sr, 2, 6500f, 7500f, 0.9f), sr, 0.002f, len * 0.6f); }

    static void Menu()
    {
        // 66 bpm, 16 ô nhịp 4/4: nền dây (2 lớp tách trái / phải) + koto thưa đổi vị trí từng nốt + sáo trúc lệch phải + trống trầm giữa
        float beat = (float)(60f / 66f); int bars = 16; float len = bars * 4 * beat;
        var m = NewSt(len, MR, true);
        float root = 146.83f;       // D3
        int[] padRoots = { -5, -5, -3, -5, -5, -4, -3, -5 };     // theo bậc thang âm, mỗi 2 ô nhịp
        for (int i = 0; i < 8; i++)
        {
            float t = i * 8 * beat;
            MixP(m, PadNote(8 * beat + 1.5f, Deg(padRoots[i], root), 900f), t - 0.4f, 0.22f, -0.4f, 0.7f);
            MixP(m, PadNote(8 * beat + 1.5f, Deg(padRoots[i] + 3, root), 1100f), t - 0.4f, 0.14f, 0.6f, 0.7f);
        }
        int[] koto =
        {
            0, 99, 3, 99, 4, 99, 3, 99,   2, 99, 99, 99, 0, 99, 99, 99,
            5, 99, 4, 99, 3, 99, 2, 99,   3, 99, 99, 4, 99, 99, 99, 99,
            0, 99, 3, 99, 4, 99, 5, 99,   7, 99, 99, 99, 5, 99, 4, 99,
            3, 99, 2, 99, 1, 99, 0, 99,   0, 99, 99, 99, 99, 99, 99, 99,
            5, 99, 7, 99, 8, 99, 7, 99,   5, 99, 99, 99, 4, 99, 99, 99,
            3, 99, 4, 99, 5, 99, 3, 99,   2, 99, 99, 3, 99, 99, 99, 99,
            0, 99, 2, 99, 3, 99, 4, 99,   5, 99, 4, 99, 3, 99, 2, 99,
            1, 99, 99, 0, 99, 99, 99, 99, -2, 99, 99, 99, 0, 99, 99, 99
        };
        for (int i = 0; i < koto.Length; i++)
        {
            if (koto[i] == 99) continue;
            float t = (float)((float)((float)(i * beat) * 0.5f) + (float)(0.012f * Rnd()));
            float pan = 0.35f * (float)Math.Sin(i * 0.37f) + 0.1f;          // dây đàn cao nằm hơi phải, trôi nhẹ qua lại
            // bản 3.19n: PluckT (đúng cao độ) thay Pluck cũ - koto menu trước phô 24-60 cent so với nền dây, nghe như đàn lệch dây
            MixP(m, PluckT(2.6f, Deg(koto[i], root * 2f), 0.45f, 0.9975f), t, 0.5f + 0.1f * Rnd(), pan, 0.55f);
            if (i % 16 == 0) MixP(m, PluckT(3f, Deg(koto[i] - 5, root), 0.3f, 0.998f), t, 0.45f, -0.25f, 0.5f);
        }
        int[] fl = { 5, 7, 8, 7, 5, 4, 3, 5 }; float[] fd = { 3f, 3f, 4f, 2f, 3f, 3f, 4f, 6f };
        float ft = (float)(32 * beat);
        for (int i = 0; i < fl.Length; i++) { MixP(m, Flute(fd[i] * beat * 0.95f, Deg(fl[i], root * 2f)), ft, 0.16f, 0.3f, 0.8f); ft = (float)(ft + (float)(fd[i] * beat)); }
        for (int i = 0; i < 8; i++) MixP(m, Drum(MR, 95f, 48f, 0.7f, 0.2f), i * 8 * beat, 0.5f, 0f, 0.3f);
        FinishSt(m, 0.6f, 1.5f, true);
        SaveSt("music_menu", m.L, m.R, MR, 0.8f, false);
    }

    // ================================================================== tiếng nền khung cảnh (lặp, 16 giây, stereo)
    static float[] LoopNoise(float sec, int sr, int mode, float f0, float q)
    {
        // nhiễu lọc, chạy 2 vòng để bộ lọc ổn định rồi lấy vòng sau -> lặp không bị khựng
        var n = Noise(sec, sr);
        var twice = new float[n.Length * 2];
        Array.Copy(n, twice, n.Length); Array.Copy(n, 0, twice, n.Length, n.Length);
        var f = Svf(twice, sr, mode, f0, f0, q);
        var o = new float[n.Length];
        Array.Copy(f, n.Length, o, 0, n.Length);
        return o;
    }

    /// <summary>Nhân với đường cong lặp chậm (nhiều sóng sin có chu kỳ chia hết độ dài) -> gió thổi từng cơn.</summary>
    static float[] Gusts(float[] x, int sr, float depth, int seed)
    {
        var r = new Random(seed);
        double len = x.Length / (double)sr;
        int[] k = { 1, 2, 3, 5 };
        var ph = new double[k.Length];
        for (int j = 0; j < k.Length; j++) ph[j] = r.NextDouble() * 6.28;
        for (int i = 0; i < x.Length; i++)
        {
            double t = i / (double)sr, v = 0;
            for (int j = 0; j < k.Length; j++) v += Math.Sin(2 * Math.PI * k[j] * t / len + ph[j]) / (j + 1);
            x[i] *= (float)(1.0 - depth * 0.5 * (1.0 + v / 1.6));
        }
        return x;
    }

    /// <summary>Một kênh tiếng nền. seed khác nhau cho 2 kênh -> nền ào không trùng pha (rộng), tiếng lẻ (dế, giọt, tách) rơi về từng bên.</summary>
    static float[] AmbOne(int kind, int seed, float L, int sr)
    {
        rng = new Random(seed);
        var r = new Random(seed * 31 + 7);
        float[] b;
        if (kind == 0)
        {   // rừng trúc: gió nhẹ + dế + tiếng trúc gõ thưa
            b = Gain(Gusts(LoopNoise(L, sr, 0, 600f, 0.7f), sr, 0.7f, 1), 0.5f);
            for (int c = 0; c < 22; c++)
            {
                float t = (float)(r.NextDouble() * L), f = 4200f + (float)r.NextDouble() * 900f;
                Mix(b, Am(Env(Tone(0.18f, sr, f, f), sr, 0.005f, 0.15f), sr, 55f, 1f), t, 0.07f, sr, true);
            }
            for (int c = 0; c < 4; c++)
                Mix(b, Env(Tone(0.12f, sr, 520f + 120f * (float)r.NextDouble(), 480f), sr, 0.001f, 0.08f), (float)(r.NextDouble() * L), 0.2f, sr, true);
        }
        else if (kind == 1)
        {   // thác nước xa: ào đều + rung trầm
            b = LoopNoise(L, sr, 1, 900f, 0.5f);
            var lo = LoopNoise(L, sr, 0, 160f, 0.7f);
            for (int i = 0; i < b.Length; i++) b[i] = b[i] * 0.6f + lo[i] * 0.9f;
            Gusts(b, sr, 0.2f, 2);
            for (int c = 0; c < 10; c++) Mix(b, Bubble(1000f + 1400f * (float)r.NextDouble(), 0.025f), (float)(r.NextDouble() * L), 0.06f, sr, true);      // Bubble tạo ở 44.1k, phát ở 22.05k -> cao độ / độ dài x2
        }
        else if (kind == 2)
        {   // mưa phùn: hạt lách tách dày + ào nền
            b = Gain(LoopNoise(L, sr, 2, 3000f, 0.6f), 0.35f);
            var drop = Env(Svf(Noise(0.01f, sr), sr, 1, 3500f, 3500f, 1.5f), sr, 0.0005f, 0.005f);
            for (int c = 0; c < 800; c++) Mix(b, drop, (float)(r.NextDouble() * L), 0.15f + 0.25f * (float)r.NextDouble(), sr, true);
        }
        else if (kind == 3)
        {   // gió ma quái: gió hú + chuông gió xa
            b = Gusts(LoopNoise(L, sr, 1, 420f, 4f), sr, 0.85f, 4);
            var b2 = Gusts(LoopNoise(L, sr, 1, 640f, 5f), sr, 0.85f, 9);
            for (int i = 0; i < b.Length; i++) b[i] = b[i] + b2[i] * 0.7f;
            for (int c = 0; c < 3; c++) Mix(b, Metal(3f, sr, 1046f + 300f * (float)r.NextDouble(), BellR, 2.5f), (float)(r.NextDouble() * L), 0.06f, sr, true);
        }
        else
        {   // lửa cháy lách tách + rền trầm
            b = Gusts(LoopNoise(L, sr, 0, 260f, 0.8f), sr, 0.5f, 7);
            var rumble = Gusts(LoopNoise(L, sr, 0, 55f, 1.2f), sr, 0.4f, 8);
            for (int i = 0; i < b.Length; i++) b[i] = b[i] * 0.6f + rumble[i] * 1.6f;
            // tiếng tách mềm hơn bản cũ (lọc thông dải thay vì thông cao, ngân dài hơn 1 chút) -> bớt chói tai khi nghe lâu
            var crack = Env(Svf(Noise(0.02f, sr), sr, 1, 2200f, 1600f, 1.1f), sr, 0.0008f, 0.012f);
            for (int c = 0; c < 140; c++) Mix(b, crack, (float)(r.NextDouble() * L), 0.25f + 0.55f * (float)r.NextDouble(), sr, true);
        }
        return b;
    }

    static void Ambience()
    {
        const float L = 16f; int sr = 22050;
        string[] names = { "amb_forest", "amb_water", "amb_rain", "amb_wind", "amb_fire" };
        float[] peaks = { 0.55f, 0.55f, 0.5f, 0.55f, 0.6f };
        for (int k = 0; k < names.Length; k++)
        {
            var a = AmbOne(k, 101 + k * 17, L, sr);
            var b = AmbOne(k, 503 + k * 17, L, sr);
            var l = new float[a.Length]; var rr = new float[a.Length];
            for (int i = 0; i < a.Length; i++) { l[i] = a[i] + 0.3f * b[i]; rr[i] = b[i] + 0.3f * a[i]; }
            SaveSt(names[k], l, rr, sr, peaks[k], false);
        }
    }


    // ================================================================== bản 3.18: thêm tiếng chém / trúng / nước / tối thượng
    /// <summary>Bọt nước: sin trượt cao độ lên nhanh rồi tắt (tiếng "bloop").</summary>
    static float[] Bubble(float f0, float len)
    {
        var b = Buf(len, SR);
        double ph = 0;
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)SR;
            double f = f0 * (1.0 + 1.6 * t / len);
            ph += f / SR;
            b[i] = (float)(Math.Sin(2 * Math.PI * ph) * Math.Exp(-4.0 * t / len) * Math.Min(1.0, t / 0.002));
        }
        return b;
    }

    /// <summary>Vệt "xoẹt" của lưỡi thép: tiếng gió dải hẹp + vệt kim loại mảnh trượt cao độ.</summary>
    static float[] BladeSwish(float sec, float f0, float f1, float f2, float ring, float peak)
    {
        var b = Buf(sec + 0.05f, SR);
        Mix(b, Whoosh(sec, f0, f1, f2, 2.6f, peak), 0f, 1f, SR, false);
        Mix(b, Bell(Svf(Noise(sec * 0.8f, SR), SR, 1, f1 * 1.4f, f1 * 2.1f, 9f), peak + 0.05f, 2.2f), sec * 0.1f, ring, SR, false);
        return b;
    }

    static void MakeSfx2()
    {
        rng = new Random(1718);
        // ---------- chém: thêm 2 biến thể lưỡi kiếm (chọn ngẫu nhiên) ----------
        Save("swing_blade2", BladeSwish(0.22f, 1100f, 3600f, 1200f, 0.35f, 0.4f), SR, 0.78f);
        Save("swing_blade3", BladeSwish(0.18f, 1700f, 5000f, 1600f, 0.3f, 0.5f), SR, 0.75f);
        {   // đối thủ vung đòn: vù trầm, dày hơn tiếng của Player để phân biệt
            var b = Buf(0.34f, SR);
            Mix(b, Whoosh(0.3f, 450f, 1800f, 380f, 1.8f, 0.55f), 0f, 1f, SR, false);
            Mix(b, Whoosh(0.26f, 140f, 380f, 110f, 1.3f, 0.55f), 0.02f, 0.6f, SR, false);
            Save("swing_enemy", b, SR, 0.8f);
        }

        // ---------- trúng đòn ----------
        {   // chém trúng biến thể 2: xé ngắn hơn, thân trầm hơn
            var b = Buf(0.24f, SR);
            Mix(b, Env(Svf(Noise(0.08f, SR), SR, 2, 1800f, 4400f, 1f), SR, 0.0006f, 0.045f), 0f, 0.95f, SR, false);
            Mix(b, Thud(150f, 60f, 0.09f), 0f, 0.8f, SR, false);
            Mix(b, Env(Svf(Noise(0.05f, SR), SR, 0, 900f, 300f, 0.9f), SR, 0.001f, 0.04f), 0.004f, 0.5f, SR, false);
            Save("hit2", b, SR, 0.85f);
        }
        {   // chém trúng biến thể 3: xé dài, ngân thép rõ hơn
            var b = Buf(0.26f, SR);
            Mix(b, Env(Svf(Noise(0.11f, SR), SR, 2, 2600f, 6000f, 0.9f), SR, 0.0008f, 0.06f), 0f, 0.85f, SR, false);
            Mix(b, Metal(0.2f, SR, 2300f, new[] { 1f, 1.55f, 2.6f }, 0.1f), 0f, 0.35f, SR, false);
            Mix(b, Thud(185f, 75f, 0.06f), 0f, 0.65f, SR, false);
            Save("hit3", b, SR, 0.85f);
        }
        {   // chí mạng: xé sắc + chớp kim loại sáng + nổ trầm, có vang
            var b = Buf(0.6f, SR);
            Mix(b, Env(Svf(Noise(0.12f, SR), SR, 2, 3000f, 7500f, 0.8f), SR, 0.0005f, 0.07f), 0f, 1f, SR, false);
            Mix(b, Metal(0.5f, SR, 1760f, Clang, 0.3f, 0.005f), 0.005f, 0.45f, SR, false);
            Mix(b, Metal(0.45f, SR, 3520f, BellR, 0.25f), 0.01f, 0.25f, SR, false);
            Mix(b, Thud(110f, 40f, 0.22f), 0f, 1f, SR, false);
            Save("hit_crit", Reverb(b, SR, 0.25f, 0.9f, false), SR, 0.95f);
        }
        {   // Player bị đánh trúng: va đập + vải / giáp sột (đi kèm tiếng "hự")
            var b = Buf(0.26f, SR);
            Mix(b, Thud(125f, 50f, 0.12f), 0f, 1f, SR, false);
            Mix(b, Env(Svf(Noise(0.1f, SR), SR, 1, 2400f, 700f, 0.9f), SR, 0.0008f, 0.05f), 0f, 0.75f, SR, false);
            Mix(b, Metal(0.15f, SR, 640f, Clang, 0.07f), 0.002f, 0.18f, SR, false);
            Save("hit_taken", b, SR, 0.85f);
        }

        // ---------- hết mana: xì hơi rỗng ----------
        {
            var b = Buf(0.32f, SR);
            Mix(b, Env(Svf(Tone(0.28f, SR, 520f, 210f, 1), SR, 0, 1400f, 400f, 1.2f), SR, 0.004f, 0.16f), 0f, 0.7f, SR, false);
            Mix(b, Bell(Svf(Noise(0.28f, SR), SR, 1, 3000f, 900f, 2f), 0.2f, 1.5f), 0f, 0.45f, SR, false);
            Save("mana_empty", b, SR, 0.6f);
        }

        // ---------- tối thượng: dâng năng lượng + nổ trầm + ngân ----------
        {
            var b = Buf(1.5f, SR);
            Mix(b, Bell(Svf(Noise(0.55f, SR), SR, 1, 250f, 4200f, 2.2f), 0.95f, 2f), 0f, 0.8f, SR, false);
            Mix(b, Bell(Tone(0.55f, SR, 90f, 260f, 1), 0.95f, 1.6f), 0f, 0.45f, SR, false);
            Mix(b, Thud(95f, 30f, 0.6f), 0.52f, 1.3f, SR, false);
            Mix(b, Env(Svf(Noise(0.3f, SR), SR, 1, 3500f, 500f, 0.8f), SR, 0.001f, 0.15f), 0.52f, 0.8f, SR, false);
            Mix(b, Metal(0.9f, SR, 293.7f, GongR, 0.8f, 0.003f), 0.52f, 0.45f, SR, false);
            Mix(b, Metal(0.8f, SR, 1174.7f, BellR, 0.6f), 0.56f, 0.2f, SR, false);
            Save("ult_cast", Reverb(b, SR, 0.4f, 1.4f, false), SR, 0.95f);
        }

        // ---------- nước ----------
        {   // niệm phép nước: gió ướt + chuỗi bọt
            var b = Buf(0.6f, SR);
            Mix(b, Whoosh(0.5f, 600f, 2600f, 900f, 1.6f, 0.4f), 0f, 0.7f, SR, false);
            for (int i = 0; i < 10; i++) Mix(b, Bubble(500f + 900f * R01(), 0.04f + 0.04f * R01()), 0.05f + 0.4f * R01(), 0.25f + 0.25f * R01(), SR, false);
            Save("water_cast", Reverb(b, SR, 0.25f, 0.8f, false), SR, 0.75f);
        }
        {   // vỡ tung / bắn nước: ào ngắn + nhiều giọt
            var b = Buf(0.6f, SR);
            Mix(b, Env(Svf(Noise(0.35f, SR), SR, 1, 2600f, 700f, 0.7f), SR, 0.002f, 0.18f), 0f, 1f, SR, false);
            Mix(b, Thud(140f, 70f, 0.08f), 0f, 0.5f, SR, false);
            for (int i = 0; i < 16; i++) Mix(b, Bubble(700f + 1600f * R01(), 0.025f + 0.04f * R01()), 0.03f + 0.4f * R01(), 0.18f + 0.3f * R01(), SR, false);
            Save("water_splash", b, SR, 0.85f);
        }
        {   // sóng thần: ào dâng dài rồi đổ ập
            var b = Buf(2.0f, SR);
            Mix(b, Bell(Svf(Noise(1.6f, SR), SR, 0, 300f, 1600f, 0.8f, 500f), 0.7f, 1.3f), 0f, 1.4f, SR, false);
            Mix(b, Bell(Svf(Noise(1.4f, SR), SR, 2, 3000f, 5000f, 0.7f), 0.75f, 2f), 0.15f, 0.35f, SR, false);
            Mix(b, Thud(85f, 30f, 0.5f), 1.05f, 1f, SR, false);
            Mix(b, Env(Svf(Noise(0.7f, SR), SR, 1, 2200f, 500f, 0.7f), SR, 0.003f, 0.4f), 1.05f, 0.9f, SR, false);
            for (int i = 0; i < 24; i++) Mix(b, Bubble(500f + 1500f * R01(), 0.03f + 0.05f * R01()), 1.1f + 0.7f * R01(), 0.15f + 0.2f * R01(), SR, false);
            Save("water_wave", Reverb(b, SR, 0.3f, 1.3f, false), SR, 0.95f);
        }
        {   // nước dâng ngập sân: róc rách + ùng ục
            var b = Buf(1.4f, SR);
            Mix(b, Bell(Am(Svf(Noise(1.35f, SR), SR, 0, 500f, 900f, 0.9f, 600f), SR, 3f, 0.5f), 0.3f, 1.2f), 0f, 1f, SR, false);
            for (int i = 0; i < 30; i++) Mix(b, Bubble(250f + 900f * R01(), 0.04f + 0.08f * R01()), 1.2f * R01(), 0.2f + 0.3f * R01(), SR, false);
            Save("water_flow", Reverb(b, SR, 0.3f, 1.1f, false), SR, 0.8f);
        }
    }

    // ================================================================== bản 3.19: mỗi phép một tiếng niệm riêng (sp_<tên phép>)
    static float[] Reverse(float[] x) { var y = (float[])x.Clone(); Array.Reverse(y); return y; }

    /// <summary>FM: sóng mang f0 -> f1, điều chế tỉ lệ ratio, chỉ số index (gầm / tiếng chim / ma quái).</summary>
    static float[] Fm(float sec, float f0, float f1, float ratio, float index, float vib = 0f)
    {
        var b = Buf(sec, SR);
        double pc = 0, pm = 0;
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)Math.Max(1, b.Length - 1);
            double f = f0 * Math.Pow(f1 / f0, t) * (1.0 + vib * Math.Sin(2 * Math.PI * 6.0 * i / SR));
            pm += f * ratio / SR; pc += f / SR;
            b[i] = (float)Math.Sin(2 * Math.PI * pc + index * Math.Sin(2 * Math.PI * pm));
        }
        return b;
    }

    /// <summary>Hợp âm chuông: các nốt (Hz) cùng ngân, lệch nhịp vào nhẹ.</summary>
    static float[] Chime(float sec, float[] notes, float stagger, float decay)
    {
        var b = Buf(sec, SR);
        for (int k = 0; k < notes.Length; k++) Mix(b, Metal(sec - k * stagger, SR, notes[k], BellR, decay), k * stagger, 1f / (1f + 0.25f * k), SR, false);
        return b;
    }

    /// <summary>Chuỗi tia điện: các cú "xẹt" ngắn ngẫu nhiên (nhiễu thông cao + vo ve vuông).</summary>
    static float[] Zaps(float sec, int n, float f)
    {
        var b = Buf(sec, SR);
        for (int i = 0; i < n; i++)
        {
            float t = sec * 0.8f * R01(), len = 0.03f + 0.05f * R01();
            Mix(b, Env(Svf(Noise(len, SR), SR, 2, 2500f, 6000f, 1.2f), SR, 0.0005f, len * 0.6f), t, 0.6f + 0.4f * R01(), SR, false);
            Mix(b, Env(Tone(len, SR, f * (0.8f + 0.4f * R01()), f * 0.6f, 2), SR, 0.0005f, len * 0.5f), t, 0.35f, SR, false);
        }
        return b;
    }

    static void SpellSave(string id, float[] b, float wet, float size, float peak = 0.85f)
    {
        Save("sp_" + id, wet > 0f ? Reverb(Pad(b, 0.25f, SR), SR, wet, size, false) : b, SR, peak);
    }

    static void MakeSfx3()
    {
        rng = new Random(319);
        float[] b;
        // ---------- Tấn công ----------
        b = Buf(0.6f, SR); Mix(b, BladeSwish(0.38f, 700f, 4200f, 1500f, 0.5f, 0.45f), 0f, 1f, SR, false); Mix(b, Whoosh(0.3f, 300f, 1200f, 500f, 1.5f, 0.5f), 0.1f, 0.6f, SR, false);
        SpellSave("slashwave", b, 0.25f, 0.9f);
        b = Buf(1.2f, SR); Mix(b, Thud(70f, 28f, 0.7f), 0f, 1.3f, SR, false); Mix(b, Bell(Svf(Noise(1f, SR), SR, 0, 120f, 380f, 0.9f, 90f), 0.2f, 1.2f), 0f, 1f, SR, false);
        for (int i = 0; i < 8; i++) Mix(b, Env(Svf(Noise(0.06f, SR), SR, 1, 900f + 900f * R01(), 500f, 1.5f), SR, 0.001f, 0.05f), 0.1f + 0.7f * R01(), 0.4f, SR, false);
        SpellSave("quake", b, 0.2f, 1.2f, 0.95f);
        b = Buf(0.9f, SR); Mix(b, Zaps(0.8f, 18, 180f), 0f, 1f, SR, false); Mix(b, Env(Tone(0.7f, SR, 120f, 90f, 2), SR, 0.01f, 0.5f), 0f, 0.25f, SR, false);
        SpellSave("chainlightning", b, 0.2f, 0.8f);
        b = Buf(1.1f, SR); Mix(b, Bell(Svf(Noise(0.8f, SR), SR, 0, 300f, 2400f, 0.7f, 800f), 0.35f, 1.3f), 0f, 1.1f, SR, false); Mix(b, Thud(90f, 35f, 0.4f), 0.25f, 0.9f, SR, false);
        for (int i = 0; i < 30; i++) Mix(b, Env(Svf(Noise(0.012f, SR), SR, 2, 3000f, 5000f, 1f), SR, 0.0003f, 0.008f), 0.2f + 0.8f * R01(), 0.3f, SR, false);
        SpellSave("flamenova", b, 0.25f, 1f, 0.95f);
        b = Buf(1.1f, SR); Mix(b, Bell(Svf(Noise(0.5f, SR), SR, 1, 800f, 6000f, 3f), 0.9f, 2f), 0f, 0.6f, SR, false); Mix(b, Chime(0.9f, new[] { 880f, 1108.7f, 1318.5f, 1760f }, 0.03f, 0.6f), 0.35f, 0.7f, SR, false);
        SpellSave("spearoflight", b, 0.35f, 1.3f);
        b = Buf(1.6f, SR); Mix(b, Bell(Svf(Tone(1f, SR, 1800f, 300f, 1), SR, 0, 3000f, 900f, 1f), 0.85f, 1.4f), 0f, 0.5f, SR, false); Mix(b, Bell(Svf(Noise(1f, SR), SR, 1, 2500f, 600f, 2f), 0.85f, 1.6f), 0f, 0.7f, SR, false);
        Mix(b, Thud(60f, 25f, 0.8f), 0.95f, 1.5f, SR, false); Mix(b, Env(Svf(Noise(0.6f, SR), SR, 0, 2500f, 300f, 0.7f), SR, 0.002f, 0.4f), 0.95f, 1f, SR, false);
        SpellSave("meteorfall", b, 0.25f, 1.3f, 0.95f);
        b = Buf(0.6f, SR); Mix(b, Whoosh(0.35f, 900f, 3800f, 1400f, 2.2f, 0.6f), 0f, 0.8f, SR, false); for (int i = 0; i < 6; i++) Mix(b, Bubble(800f + 1200f * R01(), 0.04f), 0.25f + 0.2f * R01(), 0.4f, SR, false);
        SpellSave("aqualance", b, 0.2f, 0.8f);
        b = Buf(2.2f, SR); Mix(b, Bell(Am(Svf(Noise(2f, SR), SR, 1, 300f, 900f, 1.4f, 400f), SR, 1.3f, 0.6f), 0.5f, 1.2f), 0f, 1f, SR, false); Mix(b, Zaps(1.6f, 12, 140f), 0.3f, 0.7f, SR, false); Mix(b, Thud(55f, 22f, 0.9f), 0.6f, 1.2f, SR, false);
        SpellSave("tempest", b, 0.35f, 1.5f, 0.95f);
        b = Buf(2f, SR); Mix(b, Bell(Svf(Fm(1.2f, 95f, 70f, 1.5f, 3.5f, 0.02f), SR, 0, 1200f, 600f, 1f), 0.3f, 1.2f), 0f, 1f, SR, false); Mix(b, Bell(Svf(Noise(1f, SR), SR, 0, 400f, 2600f, 0.7f, 700f), 0.4f, 1.3f), 0.7f, 1f, SR, false);
        SpellSave("dragonflame", b, 0.3f, 1.4f, 0.95f);
        b = Buf(2.2f, SR); Mix(b, Bell(Svf(Noise(1.8f, SR), SR, 0, 120f, 900f, 0.9f, 300f), 0.85f, 1.2f), 0f, 1.3f, SR, false); Mix(b, Bell(Tone(1.8f, SR, 45f, 70f, 0), 0.85f, 1.2f), 0f, 0.6f, SR, false);
        SpellSave("tsunami", b, 0.3f, 1.4f, 0.95f);
        // ---------- Cường hoá ----------
        b = Buf(0.9f, SR); Mix(b, Thud(120f, 55f, 0.25f), 0f, 1f, SR, false); Mix(b, Thud(120f, 55f, 0.25f), 0.16f, 0.8f, SR, false); Mix(b, Bell(Svf(Noise(0.6f, SR), SR, 1, 500f, 3500f, 1.2f), 0.8f, 1.6f), 0.15f, 0.6f, SR, false);
        SpellSave("atkbuff", b, 0.2f, 1f);
        b = Buf(1f, SR); Mix(b, Metal(0.9f, SR, 220f, Clang, 0.7f, 0.004f), 0f, 0.9f, SR, false); Mix(b, Metal(0.6f, SR, 330f, Clang, 0.4f), 0.12f, 0.5f, SR, false); Mix(b, Thud(100f, 45f, 0.2f), 0f, 0.6f, SR, false);
        SpellSave("ironskin", b, 0.25f, 1f);
        b = Buf(0.8f, SR); for (int i = 0; i < 4; i++) Mix(b, Whoosh(0.16f, 900f + i * 600f, 3500f + i * 900f, 1500f, 2.5f, 0.5f), i * 0.09f, 0.7f, SR, false); Mix(b, Bell(Tone(0.45f, SR, 600f, 1800f, 0), 0.6f, 2f), 0.1f, 0.25f, SR, false);
        SpellSave("haste", b, 0.2f, 0.8f);
        b = Buf(1.3f, SR); foreach (float f in new[] { 220f, 277.2f, 329.6f, 440f }) Mix(b, Bell(Tone(1.1f, SR, f, f * 1.01f, 0), 0.35f, 1.4f), 0f, 0.3f, SR, false); Mix(b, Bell(Svf(Noise(1f, SR), SR, 1, 2000f, 4000f, 6f), 0.3f, 1.5f), 0f, 0.3f, SR, false);
        SpellSave("barrier", b, 0.35f, 1.2f);
        b = Buf(1f, SR); float[] arp = { 523.3f, 659.3f, 784f, 1046.5f, 1318.5f }; for (int i = 0; i < arp.Length; i++) Mix(b, Metal(0.5f, SR, arp[i], BellR, 0.35f), i * 0.06f, 0.6f, SR, false); Mix(b, Bell(Svf(Noise(0.7f, SR), SR, 1, 1000f, 5000f, 2f), 0.7f, 1.5f), 0f, 0.4f, SR, false);
        SpellSave("manasurge", b, 0.3f, 1.1f);
        b = Buf(1.1f, SR); Mix(b, Bell(Svf(Svf(Noise(0.6f, SR), SR, 1, 700f, 650f, 4f), SR, 1, 1100f, 1000f, 3f), 0.15f, 1.2f), 0f, 1.2f, SR, false); Mix(b, Bell(Fm(0.6f, 170f, 150f, 1f, 1.2f, 0.03f), 0.15f, 1.2f), 0f, 0.5f, SR, false); Mix(b, Thud(80f, 35f, 0.35f), 0f, 0.9f, SR, false);
        SpellSave("battlecry", b, 0.3f, 1.2f);
        b = Buf(1.2f, SR); for (int i = 0; i < 2; i++) { Mix(b, Thud(65f, 40f, 0.18f), i * 0.42f, 1f, SR, false); Mix(b, Thud(60f, 38f, 0.14f), i * 0.42f + 0.14f, 0.7f, SR, false); } Mix(b, Bell(Svf(Noise(1f, SR), SR, 0, 200f, 700f, 1.3f), 0.8f, 1.4f), 0f, 0.6f, SR, false);
        SpellSave("bloodpact", b, 0.3f, 1.2f);
        b = Buf(0.8f, SR); Mix(b, Bell(Svf(Noise(0.35f, SR), SR, 1, 2500f, 7000f, 8f), 0.85f, 1.5f), 0f, 0.7f, SR, false); Mix(b, Metal(0.6f, SR, 2093f, BellR, 0.4f), 0.33f, 0.6f, SR, false); Mix(b, Env(Svf(Noise(0.02f, SR), SR, 2, 3000f, 3000f, 1f), SR, 0.0003f, 0.01f), 0.33f, 0.8f, SR, false);
        SpellSave("counterstance", b, 0.25f, 0.9f);
        b = Buf(1f, SR); var tw = Whoosh(0.4f, 400f, 2200f, 600f, 1.8f, 0.8f); Mix(b, Reverse(tw), 0f, 0.8f, SR, false); Mix(b, tw, 0.42f, 0.5f, SR, false); Mix(b, Bell(Fm(0.7f, 330f, 300f, 1.41f, 2f), 0.4f, 1.5f), 0.05f, 0.25f, SR, false);
        SpellSave("twinshadow", b, 0.35f, 1.2f);
        b = Buf(1.8f, SR); for (int i = 0; i < 9; i++) Mix(b, Metal(0.7f, SR, 1500f + 2200f * R01(), new[] { 1f, 2.76f, 5.4f }, 0.5f), i * 0.08f, 0.45f, SR, false); Mix(b, Bell(Tone(1.4f, SR, 660f, 660f, 0), 0.3f, 1.2f), 0f, 0.3f, SR, false);
        SpellSave("mirroraegis", b, 0.4f, 1.4f);
        b = Buf(2f, SR); Mix(b, Bell(Svf(Tone(1.8f, SR, 55f, 48f, 1), SR, 0, 600f, 300f, 1f), 0.4f, 1.1f), 0f, 1f, SR, false); Mix(b, Metal(1.6f, SR, 98f, GongR, 1.4f, 0.004f), 0.1f, 0.8f, SR, false); Mix(b, Bell(Fm(1.2f, 110f, 80f, 0.5f, 4f, 0.04f), 0.5f, 1.2f), 0.2f, 0.4f, SR, false);
        SpellSave("asuraform", b, 0.35f, 1.5f, 0.95f);
        b = Buf(1.8f, SR); Mix(b, Bell(Am(Svf(Noise(0.9f, SR), SR, 1, 900f, 1400f, 1.2f), SR, 11f, 0.8f), 0.3f, 1.2f), 0f, 0.6f, SR, false); Mix(b, Bell(Svf(Tone(1.2f, SR, 196f, 196f, 1), SR, 0, 1800f, 1200f, 1f), 0.25f, 1f), 0.35f, 0.7f, SR, false); Mix(b, Bell(Svf(Tone(1.0f, SR, 293.7f, 293.7f, 1), SR, 0, 2000f, 1400f, 1f), 0.25f, 1f), 0.6f, 0.5f, SR, false); Mix(b, Thud(90f, 40f, 0.3f), 0.35f, 0.8f, SR, false);
        SpellSave("warbanner", b, 0.35f, 1.4f);
        b = Buf(1.2f, SR); Mix(b, Bell(Svf(Noise(1f, SR), SR, 1, 400f, 1200f, 0.8f, 600f), 0.4f, 1.2f), 0f, 0.8f, SR, false); for (int i = 0; i < 6; i++) Mix(b, Bubble(300f + 500f * R01(), 0.06f), 0.2f + 0.7f * R01(), 0.2f, SR, false);
        SpellSave("mistveil", b, 0.45f, 1.3f);
        // ---------- Hồi máu ----------
        b = Chime(1.3f, new[] { 523.3f, 659.3f, 784f }, 0.05f, 0.9f); Mix(b, Bell(Svf(Noise(1f, SR), SR, 1, 1500f, 3500f, 3f), 0.4f, 1.5f), 0f, 0.15f, SR, false);
        SpellSave("heal", b, 0.35f, 1.2f, 0.8f);
        b = Buf(1.3f, SR); float[] rg = { 392f, 493.9f, 587.3f, 784f }; for (int i = 0; i < rg.Length; i++) Mix(b, Pluck(0.6f, SR, rg[i], 0.4f, 0.996f), i * 0.12f, 0.6f, SR, false);
        SpellSave("regeneration", b, 0.35f, 1.2f, 0.8f);
        b = Buf(1.2f, SR); Mix(b, Bell(Svf(Noise(0.7f, SR), SR, 1, 500f, 3000f, 2f), 0.7f, 1.5f), 0f, 0.6f, SR, false); Mix(b, Chime(0.9f, new[] { 1046.5f, 1568f }, 0.08f, 0.6f), 0.4f, 0.6f, SR, false); for (int i = 0; i < 6; i++) Mix(b, Bubble(900f + 900f * R01(), 0.03f), 0.1f + 0.4f * R01(), 0.2f, SR, false);
        SpellSave("purify", b, 0.35f, 1.1f, 0.8f);
        b = Buf(1.1f, SR); Mix(b, Reverse(Env(Svf(Noise(0.7f, SR), SR, 1, 2500f, 500f, 1.4f), SR, 0.002f, 0.5f)), 0f, 0.9f, SR, false); Mix(b, Bell(Am(Tone(0.8f, SR, 140f, 90f, 0), SR, 7f, 0.7f), 0.7f, 1.2f), 0.05f, 0.6f, SR, false);
        SpellSave("lifesiphon", b, 0.3f, 1.1f);
        b = Buf(1.3f, SR); for (int i = 0; i < 2; i++) { Mix(b, Thud(75f, 50f, 0.15f), i * 0.5f, 0.6f, SR, false); Mix(b, Metal(0.6f, SR, i == 0 ? 659.3f : 830.6f, BellR, 0.5f), i * 0.5f + 0.02f, 0.5f, SR, false); }
        SpellSave("soullink", b, 0.4f, 1.3f, 0.8f);
        b = Buf(2f, SR); Mix(b, Bell(Svf(Noise(1.2f, SR), SR, 0, 300f, 3000f, 0.8f, 1000f), 0.6f, 1.3f), 0f, 0.9f, SR, false); Mix(b, Bell(Fm(0.5f, 1800f, 2600f, 2f, 1.5f, 0.05f), 0.3f, 1.5f), 0.7f, 0.45f, SR, false); Mix(b, Bell(Fm(0.4f, 2200f, 3000f, 2f, 1.2f, 0.05f), 0.3f, 1.5f), 1.0f, 0.35f, SR, false);
        SpellSave("phoenixrebirth", b, 0.35f, 1.4f, 0.9f);
        b = Buf(2.2f, SR); for (int i = 0; i < 40; i++) Mix(b, Metal(0.25f, SR, 1800f + 2500f * R01(), BellR, 0.15f), 1.9f * R01(), 0.12f, SR, false); foreach (float f in new[] { 261.6f, 329.6f, 392f, 523.3f }) Mix(b, Bell(Tone(2f, SR, f, f, 0), 0.4f, 1.3f), 0f, 0.18f, SR, false);
        SpellSave("sacredrain", b, 0.4f, 1.4f, 0.85f);
        // ---------- Khống chế ----------
        b = Buf(0.6f, SR); Mix(b, Zaps(0.35f, 7, 220f), 0f, 1f, SR, false); Mix(b, Env(Svf(Noise(0.05f, SR), SR, 2, 4000f, 4000f, 1f), SR, 0.0003f, 0.03f), 0.32f, 1f, SR, false); Mix(b, Thud(160f, 70f, 0.08f), 0.32f, 0.6f, SR, false);
        SpellSave("stunbolt", b, 0.2f, 0.8f);
        b = Buf(1.3f, SR); Mix(b, Bell(Svf(Noise(1f, SR), SR, 2, 4000f, 7000f, 1.2f), 0.3f, 1.4f), 0f, 0.5f, SR, false); for (int i = 0; i < 14; i++) Mix(b, Metal(0.3f, SR, 2500f + 3000f * R01(), new[] { 1f, 2.9f, 5.1f }, 0.12f), 1.1f * R01(), 0.25f, SR, false);
        SpellSave("frostzone", b, 0.35f, 1.2f, 0.8f);
        b = Buf(0.9f, SR); Mix(b, Thud(90f, 40f, 0.25f), 0f, 1f, SR, false); Mix(b, Env(Svf(Noise(0.5f, SR), SR, 1, 300f, 2200f, 0.8f), SR, 0.003f, 0.3f), 0f, 1f, SR, false);
        SpellSave("repelpulse", b, 0.25f, 1f, 0.9f);
        b = Buf(1f, SR); for (int i = 0; i < 9; i++) Mix(b, Metal(0.15f, SR, 1300f + 700f * R01(), Clang, 0.06f, 0.01f), i * 0.06f + 0.02f * R01(), 0.5f, SR, false); Mix(b, Metal(0.5f, SR, 400f, Clang, 0.3f), 0.55f, 0.6f, SR, false);
        SpellSave("bindingchains", b, 0.25f, 1f);
        b = Buf(1.6f, SR); Mix(b, Bell(Fm(1.4f, 400f, 70f, 0.5f, 2.5f, 0.05f), 0.5f, 1.2f), 0f, 0.7f, SR, false); Mix(b, Bell(Tone(1.4f, SR, 50f, 38f, 0), 0.6f, 1.2f), 0f, 0.7f, SR, false);
        SpellSave("gravitywell", b, 0.35f, 1.3f, 0.9f);
        b = Buf(0.6f, SR); Mix(b, Reverse(Whoosh(0.25f, 500f, 2500f, 800f, 2f, 0.7f)), 0f, 0.8f, SR, false); Mix(b, Env(Svf(Noise(0.06f, SR), SR, 0, 1500f, 400f, 1f), SR, 0.001f, 0.05f), 0.25f, 0.8f, SR, false); Mix(b, Whoosh(0.2f, 600f, 2600f, 800f, 2f, 0.3f), 0.28f, 0.5f, SR, false);
        SpellSave("shadowstep", b, 0.3f, 1f);
        b = Buf(0.7f, SR); Mix(b, BladeSwish(0.16f, 2000f, 6000f, 2500f, 0.4f, 0.5f), 0f, 0.8f, SR, false); Mix(b, Env(Svf(Noise(0.45f, SR), SR, 2, 5000f, 3000f, 1f), SR, 0.01f, 0.3f), 0.15f, 0.4f, SR, false);
        SpellSave("venomkunai", b, 0.2f, 0.8f);
        b = Buf(1f, SR); for (int i = 0; i < 9; i++) Mix(b, BladeSwish(0.07f, 1800f + 900f * R01(), 5500f, 2200f, 0.4f, 0.4f), i * 0.075f, 0.6f, SR, false);
        SpellSave("thousandcuts", b, 0.2f, 0.9f);
        b = Buf(2f, SR); Mix(b, Bell(Svf(Noise(1.2f, SR), SR, 0, 2000f, 300f, 0.8f), 0.8f, 1.4f), 0f, 0.7f, SR, false); Mix(b, Env(Svf(Noise(0.5f, SR), SR, 2, 3500f, 2000f, 0.9f), SR, 0.001f, 0.35f), 1f, 1f, SR, false); for (int i = 0; i < 18; i++) Mix(b, Metal(0.4f, SR, 2000f + 3500f * R01(), new[] { 1f, 2.9f, 5.1f }, 0.2f), 1.0f + 0.5f * R01(), 0.3f, SR, false); Mix(b, Thud(70f, 30f, 0.5f), 1f, 0.9f, SR, false);
        SpellSave("absolutezero", b, 0.35f, 1.4f, 0.95f);
        b = Buf(1.8f, SR); Mix(b, Bell(Fm(1.5f, 260f, 300f, 1.5f, 1.8f, 0.03f), 0.5f, 1.3f), 0f, 0.4f, SR, false); for (int i = 0; i < 6; i++) { Mix(b, BladeSwish(0.12f, 1500f, 4500f, 2000f, 0.5f, 0.5f), 0.3f + i * 0.17f, 0.6f, SR, false); Mix(b, Metal(0.3f, SR, 1700f + 300f * i, BellR, 0.2f), 0.34f + i * 0.17f, 0.25f, SR, false); }
        SpellSave("phantomblades", b, 0.4f, 1.4f);
        b = Buf(2.4f, SR); Mix(b, Bell(Svf(Noise(2.2f, SR), SR, 0, 1500f, 80f, 1.1f), 0.85f, 1.2f), 0f, 1f, SR, false); Mix(b, Bell(Tone(2.2f, SR, 90f, 30f, 1), 0.85f, 1.2f), 0f, 0.7f, SR, false); Mix(b, Thud(45f, 20f, 0.9f), 1.95f, 1.2f, SR, false);
        SpellSave("blackhole", b, 0.35f, 1.6f, 0.95f);
        b = Buf(1.5f, SR); Mix(b, Bell(Svf(Noise(1.3f, SR), SR, 0, 200f, 1400f, 0.8f, 700f), 0.5f, 1.2f), 0f, 1.1f, SR, false); for (int i = 0; i < 16; i++) Mix(b, Bubble(250f + 700f * R01(), 0.05f + 0.05f * R01()), 0.2f + 1f * R01(), 0.3f, SR, false);
        SpellSave("flood", b, 0.3f, 1.3f, 0.9f);
    }

    // ================================================================== bản 3.19c: bước chân
    static void MakeSteps()
    {
        rng = new Random(3190);
        for (int k = 1; k <= 3; k++)
        {   // bước trên nền đất / sỏi: thân trầm ngắn + tiếng sột đất + vài hạt sỏi
            var b = Buf(0.16f, SR);
            Mix(b, Drum(SR, 150f + 25f * k, 70f, 0.05f, 0f), 0f, 0.8f, SR, false);
            Mix(b, Env(Svf(Noise(0.06f, SR), SR, 1, 1500f + 300f * k, 900f, 1.1f), SR, 0.002f, 0.04f), 0.004f, 0.7f, SR, false);
            for (int i = 0; i < 5; i++) Mix(b, Env(Svf(Noise(0.006f, SR), SR, 2, 3500f, 3500f, 1f), SR, 0.0003f, 0.004f), 0.01f + 0.05f * R01(), 0.15f + 0.2f * R01(), SR, false);
            Save("step" + k, b, SR, 0.7f);
        }
        {   // bước của boss: dậm nặng + đất rung + sỏi bắn
            var b = Buf(0.4f, SR);
            Mix(b, Drum(SR, 95f, 38f, 0.17f, 0.4f), 0f, 1f, SR, false);
            Mix(b, Env(Svf(Noise(0.15f, SR), SR, 1, 900f, 400f, 0.9f), SR, 0.002f, 0.1f), 0.003f, 0.6f, SR, false);
            for (int i = 0; i < 8; i++) Mix(b, Env(Svf(Noise(0.008f, SR), SR, 2, 3000f, 3000f, 1f), SR, 0.0003f, 0.005f), 0.03f + 0.12f * R01(), 0.12f + 0.15f * R01(), SR, false);
            Save("step_heavy", b, SR, 0.85f);
        }
    }

    // ================================================================== bản 3.19c: hậu kỳ (khử lệch DC, cân âm lượng theo nhóm)
    static float[] ReadMono(string path, out int sr, out int ch)
    {
        byte[] b = File.ReadAllBytes(path);
        ch = BitConverter.ToInt16(b, 22); sr = BitConverter.ToInt32(b, 24);
        int p = 12, off = 0, len = 0;
        while (p + 8 <= b.Length) { string id = System.Text.Encoding.ASCII.GetString(b, p, 4); int l = BitConverter.ToInt32(b, p + 4); if (id == "data") { off = p + 8; len = Math.Min(l, b.Length - off); break; } p += 8 + l + (l & 1); }
        var x = new float[len / 2];
        for (int i = 0; i < x.Length; i++) x[i] = BitConverter.ToInt16(b, off + i * 2) / 32768f;
        return x;
    }

    static void WriteMono(string path, float[] x, int sr)
    {
        using (var bw = new BinaryWriter(File.Create(path)))
        {
            int bytes = x.Length * 2;
            bw.Write(new[] { 'R', 'I', 'F', 'F' }); bw.Write(36 + bytes); bw.Write(new[] { 'W', 'A', 'V', 'E' });
            bw.Write(new[] { 'f', 'm', 't', ' ' }); bw.Write(16); bw.Write((short)1); bw.Write((short)1);
            bw.Write(sr); bw.Write(sr * 2); bw.Write((short)2); bw.Write((short)16);
            bw.Write(new[] { 'd', 'a', 't', 'a' }); bw.Write(bytes);
            for (int i = 0; i < x.Length; i++) bw.Write((short)Math.Max(-32767, Math.Min(32767, (int)Math.Round(x[i] * 32767.0))));
        }
    }

    /// <summary>Độ to cảm nhận thô: RMS lớn nhất trong cửa sổ 400 ms (clip ngắn hơn thì cả clip).</summary>
    static float Loud(float[] x, int sr)
    {
        int w = Math.Max(1, Math.Min(x.Length, (int)(float)(0.4f * sr)));
        double acc = 0, best = 0;
        for (int i = 0; i < x.Length; i++) { acc += x[i] * x[i]; if (i >= w) acc -= x[i - w] * x[i - w]; if (i >= w - 1) best = Math.Max(best, acc / w); }
        return (float)Math.Sqrt(Math.Max(0.0, best));
    }

    /// <summary>Nhân gain rồi chặn mềm phần vượt 80% trần (không vỡ tiếng, phần nhỏ giữ nguyên).</summary>
    static void GainLimit(float[] x, float g, float ceil)
    {
        float knee = 0.8f * ceil;
        for (int i = 0; i < x.Length; i++)
        {
            float v = x[i] * g, a = Math.Abs(v);
            if (a > knee) v = Math.Sign(v) * (knee + (ceil - knee) * (float)Math.Tanh((a - knee) / (ceil - knee)));
            x[i] = v;
        }
    }

    static readonly string[] UltSfx = { "tempest", "dragonflame", "mirroraegis", "asuraform", "warbanner", "phoenixrebirth", "sacredrain", "absolutezero", "phantomblades", "blackhole", "tsunami" };

    static void Post(string dir)
    {
        int sr, ch;
        // 1) khử lệch DC (lose.wav lệch -0.058: phí 0.5 dB headroom và "bụp" nhẹ khi bắt đầu / dừng)
        foreach (var path in Directory.GetFiles(dir, "*.wav"))
        {
            string n = Path.GetFileNameWithoutExtension(path);
            if (n.StartsWith("music_") || n.StartsWith("amb_")) continue;
            var x = ReadMono(path, out sr, out ch);
            if (ch != 1 || x.Length == 0) continue;
            double dc = 0; for (int i = 0; i < x.Length; i++) dc += x[i]; dc /= x.Length;
            if (Math.Abs(dc) < 0.002) continue;
            double R = 1.0 - 2.0 * Math.PI * 20.0 / sr, xp = 0, yp = 0;
            for (int i = 0; i < x.Length; i++) { double y = x[i] - xp + R * yp; xp = x[i]; yp = y; x[i] = (float)y; }
            int f = Math.Min(x.Length / 2, (int)(float)(0.004f * sr));
            for (int i = 0; i < f; i++) { float k = i / (float)f; x[i] *= k; x[x.Length - 1 - i] *= k; }
            WriteMono(path, x, sr);
            log.Add("post dc   " + n + "  " + dc.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture));
        }
        // 2) biến thể chọn ngẫu nhiên phải to bằng nhau (trước lệch tới 2.5 dB -> đánh liên tục nghe chỗ to chỗ nhỏ)
        MatchGroup(dir, new[] { "hit", "hit2", "hit3" });
        MatchGroup(dir, new[] { "swing_blade", "swing_blade2", "swing_blade3" });
        MatchGroup(dir, new[] { "step1", "step2", "step3" });
        // 3) tiếng niệm phép: trước chênh nhau 13 dB (Dragon Flame -5 dB, Venom Kunai -18 dB). Phép thường cùng một mức, tối thượng to hơn 2.5 dB.
        foreach (var path in Directory.GetFiles(dir, "sp_*.wav"))
        {
            string id = Path.GetFileNameWithoutExtension(path).Substring(3);
            bool ult = Array.IndexOf(UltSfx, id) >= 0;
            var x = ReadMono(path, out sr, out ch);
            float l = Loud(x, sr);
            if (l < 1e-5f) continue;
            GainLimit(x, (ult ? 0.30f : 0.225f) / l, 0.97f);
            WriteMono(path, x, sr);
        }
    }

    static void MatchGroup(string dir, string[] names)
    {
        int sr, ch;
        var xs = new float[names.Length][]; var srs = new int[names.Length]; double sum = 0;
        for (int k = 0; k < names.Length; k++) { xs[k] = ReadMono(Path.Combine(dir, names[k] + ".wav"), out sr, out ch); srs[k] = sr; sum += Loud(xs[k], sr); }
        float target = (float)(sum / names.Length);
        for (int k = 0; k < names.Length; k++)
        {
            GainLimit(xs[k], target / Math.Max(1e-5f, Loud(xs[k], srs[k])), 0.97f);
            WriteMono(Path.Combine(dir, names[k] + ".wav"), xs[k], srs[k]);
        }
    }

    public static string Run(string dir, bool music)
    {
        outDir = dir;
        log.Clear();
        rng = new Random(7);
        MakeSfx();
        Ambience();
        if (music) { Menu(); Battle(); Battle2(); Boss(); }
        MakeSfx2();
        MakeSfx3();
        MakeSteps();
        MakeImpacts();
        Post(dir);
        PostImpacts(dir);
        return string.Join("\n", log.ToArray());
    }
}
