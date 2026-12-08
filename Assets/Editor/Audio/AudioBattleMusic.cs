// Bản 3.19m: nhạc trong trận soạn lại từ đầu (2 bản đấu thường + 1 bản boss). Phần tiếp của AudioGen.cs, dùng chung các khối âm cơ bản.
// Mỗi bản = danh sách đoạn (Sec): hợp âm, giai điệu, mẫu trống... Muốn đổi nhạc thì sửa các chuỗi trong Battle(), Battle2(), Boss().
// Giai điệu viết dạng "nốt:số phách" theo số MIDI (74 = Rê quãng 5), nốt 0 = nghỉ.
using System;
using System.Collections.Generic;
using System.Globalization;

public static partial class AudioGen
{
    // ------------------------------------------------------------------ nhạc cụ
    static float Hz(int midi) { return (float)(440.0 * Math.Pow(2.0, (midi - 69) / 12.0)); }

    static float[] Norm(float[] x)
    {
        float m = 1e-6f;
        for (int i = 0; i < x.Length; i++) m = Math.Max(m, Math.Abs(x[i]));
        for (int i = 0; i < x.Length; i++) x[i] /= m;
        return x;
    }

    static float[] Drive(float[] x, float k) { for (int i = 0; i < x.Length; i++) x[i] = (float)Math.Tanh(x[i] * k); return x; }

    /// <summary>Tắt êm ở cuối để nốt không bị cắt cụt.</summary>
    static float[] Tail(float[] x, float sec)
    {
        int f = Math.Min(x.Length, (int)(float)(sec * MR));
        for (int i = 0; i < f; i++) x[x.Length - 1 - i] *= i / (float)f;
        return x;
    }

    /// <summary>Răng cưa đủ hoạ âm nhưng không rè (polyBLEP).</summary>
    static float[] Saw(float sec, float f, float phase)
    {
        var b = Buf(sec, MR);
        double ph = phase, dt = f / (double)MR;
        for (int i = 0; i < b.Length; i++)
        {
            double v = 2.0 * ph - 1.0;
            if (ph < dt) { double t = ph / dt; v -= t + t - t * t - 1.0; }
            else if (ph > 1.0 - dt) { double t = (ph - 1.0) / dt; v -= t * t + t + t + 1.0; }
            b[i] = (float)v;
            ph += dt; if (ph >= 1.0) ph -= 1.0;
        }
        return b;
    }

    /// <summary>Dây gảy chỉnh đúng cao độ (bản Pluck cũ làm tròn chu kỳ nên nốt cao bị phô tới 1/3 nửa cung).</summary>
    static float[] PluckT(float sec, float f, float bright, float decay) { return PluckT(sec, MR, f, bright, decay); }

    /// <summary>Như trên, chọn tần số lấy mẫu (hiệu ứng dùng SR, nhạc dùng MR).</summary>
    static float[] PluckT(float sec, int sr, float f, float bright, float decay)
    {
        double P = sr / (double)f - 0.5;
        int n = Math.Max(2, (int)(P - 0.1));
        double fr = P - n, C = (1.0 - fr) / (1.0 + fr);
        var d = new double[n];
        double prev = 0, mean = 0;
        for (int i = 0; i < n; i++) { prev += (Rnd() - prev) * (0.25 + 0.75 * bright); d[i] = prev; mean += prev / n; }
        for (int i = 0; i < n; i++) d[i] -= mean;
        var b = Buf(sec, sr);
        double last = 0, ax = 0, ay = 0;
        int p = 0;
        for (int i = 0; i < b.Length; i++)
        {
            double o = d[p], avg = 0.5 * (o + last);
            last = o;
            double y = C * avg + ax - C * ay;
            ax = avg; ay = y;
            d[p] = y * decay;
            p++; if (p == n) p = 0;
            b[i] = (float)o;
        }
        return Tail(b, 0.03f);
    }

    static float[] Shami(int midi)
    {   // đàn shamisen: gảy gắt, tắt nhanh, có tiếng miếng gảy chạm mặt da
        float f = Hz(midi);
        var b = Drive(Norm(PluckT(0.7f, f, 1f, 0.993f)), 1.8f);
        Mix(b, Env(Svf(Noise(0.03f, MR), MR, 1, 1500f, 900f, 2f), MR, 0.0005f, 0.018f), 0f, 0.7f, MR, false);
        return Norm(Svf(b, MR, 2, 180f, 180f, 0.8f));
    }

    static float[] Koto(int midi) { return Norm(PluckT(1.6f, Hz(midi), 0.55f, 0.9975f)); }

    /// <summary>Ghi-ta méo tiếng: hợp âm gốc + quãng 5 + quãng 8. take = lần thu (trái / phải khác nhau để tiếng rộng).</summary>
    static float[] Guitar(float sec, int midi, bool mute, int take)
    {
        float off = take == 0 ? 0.9975f : 1.0025f;
        var b = Buf(sec, MR);
        int[] iv = { 0, 7, 12 };
        for (int k = 0; k < 3; k++)
        {
            var s = Saw(sec, Hz(midi + iv[k]) * (k == 1 ? 1f : off), R01());
            for (int i = 0; i < b.Length; i++) b[i] += s[i] * (k == 0 ? 0.5f : 0.35f);
        }
        if (mute) { b = Env(Svf(b, MR, 0, 1500f, 350f, 0.8f), MR, 0.002f, Math.Min(sec, 0.13f)); Drive(b, 5f); }
        else { Drive(b, 5f); b = Env(b, MR, 0.004f, sec * 2.2f); }
        b = Svf(Svf(b, MR, 0, 3600f, 3000f, 0.9f), MR, 2, 95f, 95f, 0.8f);
        return Tail(Norm(b), 0.02f);
    }

    static float[] Bass(float sec, int midi)
    {
        float f = Hz(midi);
        var s = Svf(Saw(sec, f, 0f), MR, 0, 1400f, 420f, 1.1f);
        var q = Tone(sec, MR, f, f);
        for (int i = 0; i < s.Length; i++) s[i] = s[i] * 0.7f + q[i] * 0.8f;
        return Tail(Norm(Drive(Env(s, MR, 0.004f, sec * 2.5f), 1.4f)), 0.015f);
    }

    static float[] Strings(float sec, int midi, bool shortNote)
    {
        float f = Hz(midi);
        var b = Buf(sec, MR);
        float[] det = { 0.994f, 0.999f, 1.004f, 1.008f };
        for (int k = 0; k < 4; k++) { var s = Saw(sec, f * det[k], R01()); for (int i = 0; i < b.Length; i++) b[i] += s[i] * 0.25f; }
        if (shortNote) return Tail(Norm(Env(Svf(b, MR, 0, 3600f, 1200f, 0.9f), MR, 0.008f, sec * 0.9f)), 0.02f);
        b = Svf(b, MR, 0, 1500f, 2300f, 0.8f, 1500f);
        for (int i = 0; i < b.Length; i++) { float t = i / (float)b.Length; b[i] *= Math.Min(1f, t / 0.12f) * Math.Min(1f, (1f - t) / 0.15f); }
        return Norm(b);
    }

    static float[] Choir(float sec, int midi)
    {   // giọng "a": nguồn răng cưa rung nhẹ đi qua 3 vùng cộng hưởng của khoang miệng
        float f = Hz(midi);
        var src = Buf(sec, MR);
        float[] det = { 0.993f, 1f, 1.007f };
        for (int k = 0; k < 3; k++) { var s = Saw(sec, f * det[k], R01()); for (int i = 0; i < src.Length; i++) src[i] += s[i] / 3f; }
        var a = Svf(src, MR, 1, 730f, 730f, 5f); var e = Svf(src, MR, 1, 1150f, 1150f, 6f); var o = Svf(src, MR, 1, 2500f, 2500f, 6f);
        for (int i = 0; i < src.Length; i++)
        {
            float t = i / (float)src.Length;
            src[i] = (a[i] + e[i] * 0.6f + o[i] * 0.22f) * Math.Min(1f, t / 0.1f) * Math.Min(1f, (1f - t) / 0.15f);
        }
        return Norm(src);
    }

    static float[] Brass(float sec, int midi)
    {
        float f = Hz(midi);
        var a = Saw(sec, f * 0.998f, 0f); var c = Saw(sec, f * 1.003f, 0.4f);
        for (int i = 0; i < a.Length; i++) a[i] = (a[i] + c[i]) * 0.5f;
        return Tail(Norm(Env(Svf(a, MR, 0, 500f, 2800f, 0.9f, 800f), MR, 0.02f, sec * 1.6f)), 0.03f);
    }

    static float[] Snare()
    {
        var b = Buf(0.28f, MR);
        Mix(b, Env(Svf(Noise(0.26f, MR), MR, 1, 2600f, 1800f, 0.8f), MR, 0.0005f, 0.16f), 0f, 1f, MR, false);
        Mix(b, Drum(MR, 260f, 175f, 0.1f, 0.4f), 0f, 0.9f, MR, false);
        return Tail(Norm(Drive(b, 1.6f)), 0.03f);
    }

    static float[] Kick() { return Norm(Drive(Drum(MR, 170f, 46f, 0.24f, 0.8f), 1.6f)); }
    static float[] Hat(float len) { return Norm(Env(Svf(Noise(len, MR), MR, 2, 6800f, 6800f, 0.8f), MR, 0.0005f, len * 0.7f)); }
    static float[] Crash()
    {
        var b = Env(Svf(Noise(2.2f, MR), MR, 2, 4200f, 5200f, 0.8f), MR, 0.002f, 1.5f);
        Mix(b, Metal(2f, MR, 520f, new[] { 1f, 1.34f, 1.71f, 2.43f, 3.17f, 4.1f }, 1.2f), 0f, 0.12f, MR, false);
        return Norm(b);
    }
    static float[] Riser(float sec) { return Norm(Bell(Svf(Noise(sec, MR), MR, 1, 400f, 6000f, 2.2f), 0.97f, 2.2f)); }

    // ------------------------------------------------------------------ bản nhạc
    sealed class Sec
    {
        public int bars = 8;
        public string chords = "Dm";        // mỗi ô nhịp một hợp âm, lặp lại nếu thiếu
        public string mel;                  // giai điệu
        public string lead = "";            // nhạc cụ giai điệu: s = shamisen, k = koto, v = kèn / vĩ cầm điện luyến nốt, f = sáo, h = bè cao đi kèm
        public string kick, snare, hat;     // mẫu 16 bước mỗi ô nhịp (x = đánh, X = mạnh, o = hi-hat mở), viết 2 ô liền cũng được
        public string taiko;                // B = trống cái, m = trống con, r = gõ vành
        public string gtr;                  // ghi-ta: x = chặn dây, X = để ngân
        public bool bass, bass8, riff, ost, pad, choir, brass, crash, riser, roll;
        public float gain = 1f;
    }

    static readonly Dictionary<string, int> NoteIdx = new Dictionary<string, int> { { "C", 0 }, { "Db", 1 }, { "D", 2 }, { "Eb", 3 }, { "E", 4 }, { "F", 5 }, { "Gb", 6 }, { "G", 7 }, { "Ab", 8 }, { "A", 9 }, { "Bb", 10 }, { "B", 11 } };

    static void Chord(string s, out int bassMidi, out int third)
    {
        third = s.EndsWith("m") ? 3 : 4;
        int pc = NoteIdx[s.TrimEnd('m')];
        bassMidi = 33 + (pc - 9 + 12) % 12;      // từ La trầm (33) lên
    }

    static List<float[]> ParseMel(string s)
    {
        var r = new List<float[]>();      // {phách bắt đầu, độ dài, nốt}
        float at = 0f;
        foreach (string tok in s.Split(new[] { ' ', '|', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string[] p = tok.Split(':');
            float d = float.Parse(p[1], CultureInfo.InvariantCulture);
            if (p[0] != "0") r.Add(new[] { at, d, float.Parse(p[0], CultureInfo.InvariantCulture) });
            at += d;
        }
        return r;
    }

    /// <summary>Giai điệu luyến liền nốt (kiểu vĩ cầm điện): cao độ trượt nhẹ từ nốt trước, rung sau khi giữ nốt.</summary>
    static float[] LeadLine(List<float[]> mel, float beat, int shift, float totalSec)
    {
        var b = Buf(totalSec, MR);
        double pa = 0, pb = 0.37;
        float cur = 0f, env = 0f;
        int k = 0;
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)MR;
            while (k + 1 < mel.Count && t >= mel[k + 1][0] * beat) k++;
            float st = mel[k][0] * beat, len = mel[k][1] * beat * 0.95f, local = t - st;
            bool on = local >= 0f && local < len;
            float target = mel[k][2] + shift;
            if (cur <= 0f || (env < 0.02f && on)) cur = target;
            cur += (target - cur) * 0.0012f;
            env += ((on ? 1f : 0f) - env) * (on ? 0.004f : 0.0012f);
            float vib = on && local > 0.16f ? 0.22f * Math.Min(1f, (local - 0.16f) / 0.3f) * (float)Math.Sin(2 * Math.PI * 5.6 * t) : 0f;
            double f = 440.0 * Math.Pow(2.0, (cur + vib - 69f) / 12.0);
            pa += f * 0.9985 / MR; pb += f * 1.0015 / MR;
            pa -= Math.Floor(pa); pb -= Math.Floor(pb);
            double v = 0;
            for (int h = 1; h <= 12 && f * h < 11000; h++) v += (Math.Sin(2 * Math.PI * pa * h) + Math.Sin(2 * Math.PI * pb * h)) / (2.0 * h);
            b[i] = (float)(v * env * 0.6);
        }
        return Norm(Svf(Drive(b, 1.5f), MR, 0, 3400f, 3400f, 0.9f));
    }

    static char At(string p, int bar, int s) { return string.IsNullOrEmpty(p) ? '.' : p[(bar * 16 + s) % p.Length]; }

    static void Song(string name, int seed, float bpm, int[] riff, List<Sec> secs, float peak)
    {
        rng = new Random(seed);
        float beat = (float)(60f / bpm), s16 = (float)(beat * 0.25f), barSec = (float)(beat * 4f);
        int bars = 0;
        foreach (var q in secs) bars += q.bars;
        var m = NewSt((float)(bars * barSec), MR, true);
        var cache = new Dictionary<string, float[]>();
        Func<string, Func<float[]>, float[]> C = (key, make) => { float[] v; if (!cache.TryGetValue(key, out v)) { v = make(); cache[key] = v; } return v; };

        var kick = Kick(); var snare = Snare(); var hat = Hat(0.045f); var hatO = Hat(0.2f); var crash = Crash();
        var big = Norm(Drum(MR, 120f, 50f, 0.45f, 0.5f)); var mid = Norm(Drum(MR, 200f, 112f, 0.17f, 0.7f));
        var rim = Norm(Env(Svf(Noise(0.05f, MR), MR, 1, 2300f, 1800f, 4f), MR, 0.0005f, 0.03f));
        var riser = Riser(barSec * 2f);
        int[] arp = { 0, 7, 12, 99, 12, 7, 0, 7 };      // 99 = quãng 3 trên quãng 8

        int b0 = 0;
        for (int si = 0; si < secs.Count; si++)
        {
            Sec q = secs[si];
            string[] ch = q.chords.Split(' ');
            float tSec = (float)(b0 * barSec);
            for (int bar = 0; bar < q.bars; bar++)
            {
                float t0 = (float)((b0 + bar) * barSec);
                int bm, third;
                Chord(ch[bar % ch.Length], out bm, out third);
                bool lastBar = bar == q.bars - 1;
                for (int s = 0; s < 16; s++)
                {
                    float t = (float)(t0 + (float)(s * s16));
                    char c = At(q.kick, bar, s);
                    if (c != '.') MixP(m, kick, t, (c == 'X' ? 0.95f : 0.8f) * q.gain, 0f, 0.02f);
                    c = At(q.snare, bar, s);
                    bool fill = q.roll && lastBar && s >= 8;      // dồn trống cuối đoạn
                    if (fill) MixP(m, snare, t, 0.25f + 0.035f * (s - 8), 0.1f, 0.2f);
                    else if (c != '.') MixP(m, snare, t, c == 'X' ? 0.62f : 0.2f, 0.05f, 0.22f);
                    c = At(q.hat, bar, s);
                    if (c == 'o') MixP(m, hatO, t, 0.13f, 0.4f, 0.1f);
                    else if (c != '.') MixP(m, hat, t, (c == 'X' ? 0.15f : 0.09f) + 0.015f * Rnd(), 0.4f, 0.05f);
                    c = At(q.taiko, bar, s);
                    if (c == 'B') MixP(m, big, t, 0.75f, -0.1f, 0.3f);
                    else if (c == 'm') MixP(m, mid, t, 0.4f + 0.05f * Rnd(), s >= 8 ? 0.45f : -0.45f, 0.3f);
                    else if (c == 'r') MixP(m, rim, t, 0.2f, 0.5f, 0.3f);

                    // ghi-ta 2 bên
                    c = At(q.gtr, bar, s);
                    if (c != '.')
                    {
                        int len = 1;
                        if (c == 'X') while (s + len < 16 && At(q.gtr, bar, s + len) == '.') len++;
                        int note = bm < 36 ? bm + 12 : bm, l2 = len; bool mute = c == 'x';
                        for (int tk = 0; tk < 2; tk++)
                        {
                            int take = tk;
                            var g = C("g" + note + "_" + (mute ? 0 : l2) + "_" + take, () => Guitar(mute ? s16 * 1.1f : s16 * l2, note, mute, take));
                            MixP(m, g, t, (mute ? 0.17f : 0.2f) * q.gain, take == 0 ? -0.75f : 0.75f, 0.06f);
                        }
                    }
                    if (q.bass)
                    {
                        bool play = q.bass8 ? s % 2 == 0 : (c != '.' || (string.IsNullOrEmpty(q.gtr) && s % 4 == 0));
                        if (play)
                        {
                            int bn = bm + (q.bass8 && s % 8 == 6 ? 12 : 0); float bl = q.bass8 ? s16 * 1.9f : s16 * 1.4f;
                            MixP(m, C("b" + bn + "_" + (q.bass8 ? 1 : 0), () => Bass(bl, bn)), t, 0.36f, 0f, 0f);
                        }
                    }
                    if (q.riff)
                    {
                        int r = riff[(bar * 16 + s) % riff.Length];
                        if (r != 0)
                        {
                            MixP(m, C("s" + r, () => Shami(r)), t, 0.3f + 0.04f * Rnd(), 0.2f, 0.25f);
                            MixP(m, C("s" + (r + 12), () => Shami(r + 12)), t, 0.1f, -0.3f, 0.3f);
                        }
                    }
                    if (q.ost)
                    {
                        int a = arp[s % 8], n = bm + 24 + (a == 99 ? 12 + third : a);
                        while (n > 79) n -= 12;
                        MixP(m, C("o" + n, () => Strings(s16 * 1.3f, n, true)), t, s % 4 == 0 ? 0.13f : 0.09f, s % 2 == 0 ? -0.5f : 0.5f, 0.3f);
                    }
                }
                int[] tri = { 0, third, 7 };
                if (q.pad)
                    for (int k = 0; k < 3; k++)
                    {
                        int n = bm + 24 + tri[k]; if (n > 69) n -= 12;
                        MixP(m, C("p" + n, () => Strings(barSec * 1.12f, n, false)), t0, 0.085f, -0.6f + 0.6f * k, 0.5f);
                    }
                if (q.choir)
                    for (int k = 0; k < 3; k++)
                    {
                        int n = bm + 24 + tri[k]; if (n > 69) n -= 12;
                        MixP(m, C("c" + n, () => Choir(barSec * 1.12f, n)), t0, 0.12f, 0.6f - 0.6f * k, 0.7f);
                    }
                if (q.brass)
                {
                    int n1 = bm + 24 > 57 ? bm + 12 : bm + 24;
                    MixP(m, C("r" + n1, () => Brass(beat * 1.6f, n1)), t0, 0.2f, -0.3f, 0.4f);
                    MixP(m, C("r" + (n1 + 7), () => Brass(beat * 1.6f, n1 + 7)), t0, 0.14f, 0.3f, 0.4f);
                    MixP(m, C("rs" + (n1 + 7), () => Brass(beat * 0.7f, n1 + 7)), (float)(t0 + (float)(2.5f * beat)), 0.15f, 0.3f, 0.4f);
                }
                if (q.crash && bar % 8 == 0) MixP(m, crash, t0, 0.26f, 0.25f, 0.2f);
            }
            if (q.riser) MixP(m, riser, (float)(tSec + (float)((q.bars - 2) * barSec)), 0.22f, 0f, 0.3f);

            if (q.mel != null)
            {
                var mel = ParseMel(q.mel);
                float span = 0f;
                foreach (var n in mel) span = Math.Max(span, n[0] + n[1]);
                int reps = Math.Max(1, (int)Math.Round(q.bars * 4 / Math.Ceiling(span / 4) / 4));
                for (int rp = 0; rp < reps; rp++)
                {
                    float mt = (float)(tSec + (float)(rp * (float)(Math.Ceiling(span / 4) * 4) * beat));
                    if (q.lead.IndexOf('v') >= 0)
                    {
                        var line = LeadLine(mel, beat, -12, (float)(span * beat) + 0.3f);
                        MixP(m, line, mt, 0.27f, -0.05f, 0.35f);
                        MixP(m, line, (float)(mt + (float)(0.75f * beat)), 0.07f, 0.5f, 0.4f);      // vọng lại lệch phải
                    }
                    if (q.lead.IndexOf('h') >= 0)
                    {
                        // bè dưới: hạ xuống nốt gần nhất thuộc hợp âm đang chơi -> luôn thuận tai
                        var har = new List<float[]>();
                        foreach (var n in mel)
                        {
                            int bm, third; Chord(ch[(int)(n[0] / 4f) % ch.Length], out bm, out third);
                            int v = (int)n[2] - 3;
                            while (true) { int d = ((v - bm) % 12 + 12) % 12; if (d == 0 || d == third || d == 7) break; v--; }
                            har.Add(new[] { n[0], n[1], (float)v });
                        }
                        MixP(m, LeadLine(har, beat, -12, (float)(span * beat) + 0.3f), mt, 0.14f, 0.35f, 0.35f);
                    }
                    foreach (var n in mel)
                    {
                        int note = (int)n[2]; float at = (float)(mt + (float)(n[0] * beat)), dur = (float)(n[1] * beat);
                        if (q.lead.IndexOf('s') >= 0)
                        {
                            MixP(m, C("s" + note, () => Shami(note)), at, 0.34f, 0.18f, 0.3f);
                            // nốt dài: gảy dồn (tremolo) cho có sức sống
                            if (n[1] >= 2f) for (float x = 1f; x < n[1] - 0.3f; x += 0.25f) MixP(m, C("s" + note, () => Shami(note)), (float)(at + (float)(x * beat)), 0.13f, 0.18f, 0.3f);
                        }
                        if (q.lead.IndexOf('k') >= 0) MixP(m, C("k" + note, () => Koto(note)), at, 0.36f, -0.15f, 0.4f);
                        if (q.lead.IndexOf('f') >= 0) MixP(m, Flute(dur * 1.02f, Hz(note)), at, 0.2f, 0.1f, 0.7f);
                    }
                }
            }
            b0 += q.bars;
        }
        FinishSt(m, 0.3f, 1.15f, true);
        Glue(m);
        Bright(m.L, 0.9f); Bright(m.R, 0.9f);
        SaveSt(name, m.L, m.R, MR, peak, false);
    }

    /// <summary>Nén nhẹ cả bản cho các tiếng dính vào nhau, chạy 2 vòng để chỗ lặp không hụt.</summary>
    static void Glue(St s)
    {
        float m = 1e-6f;
        for (int i = 0; i < s.L.Length; i++) m = Math.Max(m, Math.Max(Math.Abs(s.L[i]), Math.Abs(s.R[i])));
        float th = m * 0.32f, e = 0f, at = 1f - (float)Math.Exp(-1.0 / (0.006 * s.sr)), re = 1f - (float)Math.Exp(-1.0 / (0.12 * s.sr));
        for (int ps = 0; ps < 2; ps++)
            for (int i = 0; i < s.L.Length; i++)
            {
                float a = Math.Max(Math.Abs(s.L[i]), Math.Abs(s.R[i]));
                e += (a - e) * (a > e ? at : re);
                if (ps == 0) continue;
                float g = e > th ? (float)Math.Pow(th / e, 0.5) : 1f;
                s.L[i] *= g; s.R[i] *= g;
            }
    }

    /// <summary>Nâng phần cao cho sáng, bớt phần siêu trầm cho đỡ ù.</summary>
    static void Bright(float[] x, float k)
    {
        double a = 1 - Math.Exp(-2 * Math.PI * 1800.0 / MR), c = 1 - Math.Exp(-2 * Math.PI * 90.0 / MR), lo = 0, sub = 0;
        for (int ps = 0; ps < 2; ps++)
            for (int i = 0; i < x.Length; i++)
            {
                lo += a * (x[i] - lo); sub += c * (x[i] - sub);
                if (ps == 1) x[i] = (float)(x[i] + (x[i] - lo) * k - sub * 0.25);
            }
    }

    // ------------------------------------------------------------------ 3 bản nhạc
    const string K4 = "X...x...X...x...", KRock = "X..x..x.x.X..x..", KDbl = "X.x.x.x.X.x.x.xx", SN = "....X.......X...", SNg = "....X..x.x..X..x";
    const string H8 = "X.x.X.x.X.x.X.o.", H16 = "XxxxXxxxXxxxXxox";
    const string TkA = "B..r..m.B..r..mmB..r..m.B.B.m.mm", TkB = "B...m...B.m.mm..B...m...B.m.mmmm";

    static void Battle()
    {   // 144 nhịp/phút, Rê thứ: riff shamisen -> giai điệu chính -> đoạn lắng có sáo -> cao trào 2 bè
        const string A = "74:1.5 77:.5 76:1 74:1 | 69:1.5 72:.5 74:2 | 77:1.5 79:.5 77:1 74:1 | 76:1.5 74:.5 72:1 67:1 | 69:.5 74:.5 76:.5 77:1.5 76:.5 74:.5 | 81:2 79:1 77:1 | 79:1.5 77:.5 74:1 70:1 | 76:1.5 74:.5 73:2";
        const string B = "82:1 81:.5 79:.5 77:1 74:1 | 79:1.5 76:.5 79:1 84:1 | 81:2 77:1 74:1 | 77:.5 79:.5 81:1 84:1 81:1 | 82:1.5 81:.5 82:1 86:1 | 84:1.5 82:.5 79:1 76:1 | 81:1 79:.5 76:.5 73:1 76:1 | 81:3 0:1";
        const string F = "77:3 74:1 | 76:3 72:1 | 74:2 69:2 | 74:4 | 82:3 81:1 | 79:3 76:1 | 77:2 81:2 | 76:2 73:2";
        const string cA = "Dm Dm Bb C Dm F Gm A", cB = "Bb C Dm F Bb C A A", cF = "Bb C Dm Dm Bb C F A";
        const string gal = "X..xx.xxX..xx.xx", big = "X.......X...X...";
        int[] riff = { 62, 0, 62, 0, 65, 0, 67, 69, 0, 69, 67, 65, 62, 0, 60, 0, 62, 0, 62, 0, 69, 0, 67, 65, 67, 0, 65, 0, 62, 60, 62, 0 };
        Song("music_battle", 4101, 144f, riff, new List<Sec>
        {
            new Sec { bars = 4, riff = true, taiko = TkA, gtr = "X...............", crash = true, roll = true },
            new Sec { riff = true, taiko = TkA, kick = KRock, snare = SN, hat = H8, gtr = gal, bass = true, crash = true, roll = true },
            new Sec { chords = cA, mel = A, lead = "s", kick = KRock, snare = SN, hat = H8, gtr = gal, bass = true, taiko = "........r...r.r.", crash = true, roll = true },
            new Sec { chords = cA, mel = A, lead = "sv", kick = KRock, snare = SNg, hat = H16, gtr = gal, bass = true, ost = true, crash = true, roll = true },
            new Sec { chords = cF, mel = F, lead = "f", taiko = TkB, bass = true, pad = true, hat = "x...x...x...x...", riser = true, roll = true, gain = 0.8f },
            new Sec { chords = cB, mel = B, lead = "sv", kick = KRock, snare = SN, hat = H16, gtr = big, bass = true, bass8 = true, pad = true, brass = true, crash = true, roll = true },
            new Sec { chords = cB, mel = B, lead = "svh", kick = KDbl, snare = SNg, hat = H16, gtr = gal, bass = true, bass8 = true, ost = true, brass = true, crash = true, roll = true },
            new Sec { bars = 4, riff = true, taiko = TkA, kick = K4, snare = SN, hat = H8, gtr = gal, bass = true, crash = true, roll = true },
        }, 0.8f);
    }

    static void Battle2()
    {   // 152 nhịp/phút, Sol thứ: nhanh và sáng hơn, koto + sáo dẫn, bass chạy liên tục
        const string A = "79:1 82:.5 81:.5 79:1 74:1 | 75:1.5 77:.5 79:2 | 81:1 84:.5 82:.5 81:1 77:1 | 74:3 72:.5 74:.5 | 79:1 82:.5 84:.5 86:1 82:1 | 87:1.5 86:.5 82:1 79:1 | 84:1 82:.5 81:.5 77:1 81:1 | 78:2 81:1 78:1";
        const string B = "82:1.5 79:.5 82:1 87:1 | 84:1.5 81:.5 84:1 89:1 | 86:2 82:1 79:1 | 77:1 79:1 82:1 86:1 | 87:1.5 86:.5 84:1 82:1 | 81:1 82:.5 84:.5 81:1 77:1 | 78:1 81:1 84:1 81:1 | 78:3 0:1";
        const string F = "79:3 75:1 | 77:3 81:1 | 82:2 79:2 | 74:4 | 79:2 82:2 | 84:3 81:1 | 82:2 86:2 | 81:2 78:2";
        const string cA = "Gm Eb F Dm Gm Eb F D", cB = "Eb F Gm Bb Eb F D D", cF = "Eb F Gm Gm Eb F Bb D";
        const string brk = "X.....x...X.....X.....x..xX.....", sBrk = "....X..x.x..X......xX..x.x..X.xx";
        const string ch = "X...x.x.X...x.x.";
        int[] riff = { 67, 0, 70, 0, 74, 0, 72, 70, 0, 67, 0, 65, 67, 0, 62, 0, 67, 0, 70, 0, 74, 0, 75, 74, 0, 72, 70, 0, 72, 70, 67, 0 };
        Song("music_battle2", 4202, 152f, riff, new List<Sec>
        {
            new Sec { bars = 4, chords = "Gm", riff = true, taiko = TkB, hat = H8, crash = true, roll = true },
            new Sec { chords = "Gm Gm Eb F", riff = false, ost = true, kick = brk, snare = sBrk, hat = H16, bass = true, bass8 = true, taiko = "B.......r...r.r.", crash = true, roll = true },
            new Sec { chords = cA, mel = A, lead = "k", kick = brk, snare = sBrk, hat = H8, bass = true, bass8 = true, gtr = ch, crash = true, roll = true },
            new Sec { chords = cA, mel = A, lead = "kv", kick = brk, snare = sBrk, hat = H16, bass = true, bass8 = true, gtr = ch, ost = true, crash = true, roll = true },
            new Sec { chords = cF, mel = F, lead = "f", pad = true, bass = true, taiko = TkA, riser = true, roll = true, gain = 0.8f },
            new Sec { chords = cB, mel = B, lead = "kv", kick = K4, snare = SN, hat = H16, bass = true, bass8 = true, gtr = "X.......X.......", pad = true, crash = true, roll = true },
            new Sec { chords = cB, mel = B, lead = "svh", kick = KRock, snare = SNg, hat = H16, bass = true, bass8 = true, gtr = "X..xx.xxX..xx.xx", ost = true, brass = true, crash = true, roll = true },
            new Sec { bars = 4, chords = "Gm", riff = true, taiko = TkB, kick = K4, snare = SN, hat = H8, bass = true, bass8 = true, crash = true, roll = true },
        }, 0.8f);
    }

    static void Boss()
    {   // 160 nhịp/phút, Rê thứ màu tối (có Mi giáng): ghi-ta nặng, hợp xướng, kèn đồng, trống đôi
        const string A = "74:1.5 69:.5 74:1 77:1 | 79:1 77:1 75:1 74:1 | 75:1.5 79:.5 82:2 | 81:1 77:1 74:2 | 82:1.5 81:.5 82:1 86:1 | 86:1 82:1 79:2 | 87:1 86:.5 82:.5 79:1 75:1 | 73:2 76:1 79:1";
        const string B = "86:2 82:1 77:1 | 84:2 79:1 76:1 | 81:1 77:1 74:1 77:1 | 79:2 82:1 87:1 | 86:1.5 84:.5 82:1 77:1 | 79:1 81:.5 82:.5 84:2 | 85:1.5 81:.5 79:1 76:1 | 73:1 76:1 79:1 81:1";
        const string cA = "Dm Dm Eb Dm Bb Gm Eb A", cB = "Bb C Dm Eb Bb C A A";
        const string chug = "XxxxXxxxX.xxX.xx", gal = "X.xxX.xxX.xxX.xx", half = "X...............";
        int[] riff = { 62, 0, 62, 62, 63, 0, 62, 0, 65, 0, 63, 0, 62, 0, 60, 0, 62, 0, 62, 62, 68, 0, 67, 0, 65, 0, 63, 0, 65, 63, 62, 0 };
        Song("music_boss", 4303, 160f, riff, new List<Sec>
        {
            new Sec { bars = 4, chords = "Dm Dm Eb Eb", choir = true, taiko = TkB, gtr = half, brass = true, crash = true, riser = true, roll = true },
            new Sec { chords = "Dm", riff = true, kick = KDbl, snare = SN, hat = H8, gtr = chug, bass = true, taiko = "B...............", crash = true, roll = true },
            new Sec { chords = cA, mel = A, lead = "sv", kick = KRock, snare = SN, hat = H8, gtr = gal, bass = true, brass = true, crash = true, roll = true },
            new Sec { chords = cA, mel = A, lead = "svh", kick = KDbl, snare = SNg, hat = H16, gtr = gal, bass = true, ost = true, choir = true, crash = true, roll = true },
            new Sec { chords = "Dm Eb Dm Eb Gm Eb A A", choir = true, taiko = TkA, gtr = half, bass = true, brass = true, kick = "X...............", snare = "........X.......", riser = true, roll = true },
            new Sec { chords = cB, mel = B, lead = "sv", kick = KDbl, snare = SN, hat = H16, gtr = "X.......X.......", bass = true, bass8 = true, choir = true, crash = true, roll = true },
            new Sec { chords = cB, mel = B, lead = "svh", kick = KDbl, snare = SNg, hat = H16, gtr = gal, bass = true, bass8 = true, ost = true, choir = true, brass = true, crash = true, roll = true },
            new Sec { bars = 4, chords = "Dm", riff = true, kick = KDbl, snare = SNg, hat = H16, gtr = chug, bass = true, taiko = TkA, crash = true, roll = true },
        }, 0.82f);
    }
}
