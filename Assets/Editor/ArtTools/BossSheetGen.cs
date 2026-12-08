// Dựng bộ hoạt ảnh riêng cho 5 boss từ các bộ ảnh bóng có sẵn (không vẽ lại nhân vật, chỉ ghép / biến đổi / thêm phụ kiện):
//   B1 Brute    : bộ BOSS_ gốc + 2 clip mới (LUNGE: cúi người lao húc, RAISE: giơ đao gầm gọi lính)
//   B2 Duelist  : bộ DAGGER_ (song đao) + nón lá rộng vành, thêm clip LUNGE (bắt chéo đao thủ thế)
//   B3 Marksman : bộ ARCHER_ + 2 lông vũ dài trên mũ trùm, thêm RAISE (ngắm lên trời) và CAST (bắn xuống đất)
//   B4 Caster   : bộ CASTER_ + vương miện gai và vầng hào quang
//   B5 Final    : bộ BOSS_ + lửa bóng tối cháy dọc lưng / lưỡi đao, thêm LUNGE, RAISE, CAST
// Chạy: menu Shadow Warrior > Art Tools
using System;
using System.IO;
using System.Collections.Generic;

public static class BossGen
{
    const int W = BSL.W, H = BSL.H, N = BSL.N;
    const float PX = 115f, PY = 8f;                    // điểm tựa bàn chân (giữa ô, sát đáy)
    static readonly List<string> metaLines = new List<string>();
    static string previewDir;

    static float[][] Clip(params float[][] frames)
    {
        var r = new float[N][];
        for (int i = 0; i < N; i++) r[i] = frames[Math.Min(i, frames.Length - 1)];
        return r;
    }

    static int Top(float[] f)
    {
        for (int y = H - 1; y >= 0; y--)
        {
            int c = 0;
            for (int x = 0; x < W; x++) if (f[y * W + x] > 0.4f) c++;
            if (c >= 3) return y;
        }
        return 0;
    }

    static float Hash(int a, int b)
    {
        unchecked
        {
            uint h = (uint)(a * 374761393 + b * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / (float)0x1000000;
        }
    }

    /// <summary>Co giãn cả clip quanh bàn chân để khung đầu tiên cao đúng 'target' px; trả về hệ số.</summary>
    static float Normalize(float[][] fr, float target)
    {
        float h0 = Top(fr[0]) - PY;
        float k = Math.Max(0.88f, Math.Min(1.16f, target / Math.Max(1f, h0)));
        if (Math.Abs(k - 1f) < 0.015f) return 1f;
        for (int i = 0; i < fr.Length; i++) fr[i] = BSL.Xf(fr[i], PX, PY, k, k, 0f, 0f, 0f, 0f);
        return k;
    }

    static void Put(string name, float[][] fr, int ppu, List<float[][]> rows)
    {
        BSL.Save(name, fr);
        metaLines.Add(name + " 8 230 230 0.0348 " + ppu);
        if (rows != null) rows.Add(fr);
    }

    // ---------------------------------------------------------------- phụ kiện
    static void Hat(float[] f, float ax, float ay, float rot, float k)
    {
        // nón lá: chóp thấp, vành rộng, hơi chúi về trước
        BSL.Poly(f, BSL.Loc(ax, ay + 3f * k, rot - 7f, k, false,
            -23f, 0.5f, -15f, 6f, -6f, 12f, 0f, 15.5f, 6f, 12f, 15f, 6f, 23f, 0.5f, 21f, -2f, 0f, -0.5f, -21f, -2f));
        // dây quai sau gáy
        BSL.Stroke(f, BSL.Loc3(ax, ay + 3f * k, rot - 7f, k, false, -12f, 0f, 1.2f, -17f, -9f, 0.9f, -21f, -15f, 0.3f));
    }

    static void Feathers(float[] f, float ax, float ay, float rot, float k, float sw)
    {
        float[] a = BSL.Loc(ax, ay, rot, k, false, -1f, 9f, -15f, 27f + sw, -36f, 21f + sw * 2f);
        BSL.Curve(f, a[0], a[1], a[2], a[3], a[4], a[5], 3.4f * k, 0.4f, 12);
        float[] b = BSL.Loc(ax, ay, rot, k, false, -3f, 7f, -20f, 17f + sw, -38f, 7f + sw * 2f);
        BSL.Curve(f, b[0], b[1], b[2], b[3], b[4], b[5], 2.8f * k, 0.4f, 12);
        float[] c = BSL.Loc(ax, ay, rot, k, false, 0f, 10f, -6f, 24f + sw * 0.5f, -16f, 33f + sw);
        BSL.Curve(f, c[0], c[1], c[2], c[3], c[4], c[5], 2.4f * k, 0.3f, 10);
    }

    static void Crown(float[] f, float ax, float ay, float rot, float k, float pulse)
    {
        float[] bx = { -10f, -5.5f, 0f, 5.5f, 10f };
        for (int i = 0; i < bx.Length; i++)
        {
            float tipY = 20f - Math.Abs(bx[i]) * 0.55f + (i == 2 ? 6f : 0f) + pulse;
            BSL.Stroke(f, BSL.Loc3(ax, ay, rot, k, false, bx[i], 6f, 2.6f, bx[i] * 1.5f, 12f, 1.6f, bx[i] * 2.1f, tipY, 0.2f));
        }
        // vầng hào quang mảnh phía sau đầu
        int seg = 40;
        var q = new float[(seg + 1) * 3];
        for (int i = 0; i <= seg; i++)
        {
            double t = i / (double)seg * Math.PI * 2.0;
            q[i * 3] = (float)Math.Cos(t) * 21f; q[i * 3 + 1] = 9f + (float)Math.Sin(t) * 21f; q[i * 3 + 2] = 1.0f;
        }
        BSL.Stroke(f, BSL.Loc3(ax, ay, rot, k, false, q));
    }

    /// <summary>Lửa bóng tối: các lưỡi lửa mọc từ mép trên của bóng, ngả về phía sau (trái), bập bùng theo khung.</summary>
    static void Flames(float[] f, int frame, int seed, float power)
    {
        var top = new int[W];
        for (int x = 0; x < W; x++)
        {
            top[x] = -1;
            for (int y = H - 1; y >= 0; y--) if (f[y * W + x] > 0.5f) { top[x] = y; break; }
        }
        var add = BSL.New();
        for (int b = 0; b < W / 8; b++)
        {
            int x = b * 8 + (int)(Hash(b, seed) * 6f);
            if (x < 2 || x >= W - 2 || top[x] < 12) continue;
            if (Hash(b, seed + 7) < 0.22f) continue;
            double ph = 2.0 * Math.PI * (frame / 8.0 + Hash(b, seed + 3));
            float L = (9f + 15f * Hash(b, seed + 11)) * (0.62f + 0.38f * (float)Math.Sin(ph)) * power;
            if (L < 4f) continue;
            float sway = 2.5f * (float)Math.Sin(ph * 2.0 + b);
            float x0 = x, y0 = top[x] - 2f;
            float x1 = x - L * 0.42f - sway, y1 = Math.Min(H - 2f, top[x] + L);
            BSL.Curve(add, x0, y0, x + sway * 0.6f, y0 + L * 0.55f, x1, y1, 3.3f, 0.25f, 10);
        }
        BSL.Max(f, add);
    }

    // ---------------------------------------------------------------- dò đầu + sửa tay
    static float[] Anchors(float[][] fr, float[] tmpl, float hx, float hy, int R, float[] tilt, float[] fix)
    {
        float[] m = BSL.Track(fr, tmpl, hx, hy, R, 26, 0);
        for (int k = 0; k < N; k++)
        {
            m[k * 3 + 2] = tilt != null ? tilt[k] : 0f;
            if (fix != null && !float.IsNaN(fix[k * 2])) { m[k * 3] = fix[k * 2]; m[k * 3 + 1] = fix[k * 2 + 1]; }
        }
        return m;
    }

    static void Scale(float[] m, float k)
    {
        for (int i = 0; i < N; i++) { m[i * 3] = PX + (m[i * 3] - PX) * k; m[i * 3 + 1] = PY + (m[i * 3 + 1] - PY) * k; }
    }


    // ---------------------------------------------------------------- từng boss
    static void Brute()
    {
        var rows = new List<float[][]>();
        float[][] walk = BSL.Load("BOSS_WALK"), slam = BSL.Load("BOSS_SLAM");
        // LUNGE: hạ vai, chúi người dần về trước rồi giữ thế lao
        int[] src = { 0, 2, 3, 4, 5, 6, 4, 5 };
        float[] lean = { 0f, -6f, -11f, -15f, -17f, -17f, -17f, -17f };
        var lunge = new float[N][];
        for (int i = 0; i < N; i++) lunge[i] = BSL.Xf(walk[src[i]], 120f, PY, 1f, 1f - Math.Abs(lean[i]) * 0.004f, 0f, lean[i], Math.Abs(lean[i]) * 0.35f, 0f);
        Put("B1_LUNGE", lunge, 90, rows);
        // RAISE: vung đao lên đầu rồi rung giữ (gầm gọi lính)
        int[] rs = { 0, 1, 2, 3, 2, 3, 2, 3 };
        var raise = new float[N][];
        for (int i = 0; i < N; i++)
        {
            float s = i >= 3 ? 1f + 0.025f * ((i & 1) == 0 ? 1f : -0.4f) : 1f;
            raise[i] = BSL.Xf(slam[rs[i]], PX, PY, s, s, 0f, 0f, 0f, 0f);
        }
        Put("B1_RAISE", raise, 90, rows);
        BSL.Preview(Path.Combine(previewDir, "gen_b1.png"), rows, null, 1, false);
    }

    static void Duelist()
    {
        var rows = new List<float[][]>();
        float[] tmpl = BSL.Load("DAGGER_IDLE")[0];
        string[] clips = { "IDLE", "WALK", "ATTACK1", "ATTACK2", "HIT", "DEATH" };
        string[] outs = { "IDLE", "WALK", "ATTACK", "ATTACK2", "HIT", "DEATH" };
        float[][] tilts =
        {
            null, null,
            new[] { 0f, -4f, -8f, -8f, -8f, -8f, -3f, 0f },
            null,
            new[] { 0f, -5f, -10f, -14f, -8f, 0f, 0f, 0f },
            new[] { 0f, -8f, -15f, -25f, -35f, -60f, -85f, -90f }
        };
        float[][] fixes =
        {
            null, null, null,
            new[] { 120f, 152f, 132f, 147f, 124f, 147f, 116f, 157f, 137f, 137f, 139f, 128f, 126f, 146f, 120f, 149f },
            null, null
        };
        float[][] a2 = null; float[] a2m = null;
        for (int c = 0; c < clips.Length; c++)
        {
            float[][] fr = BSL.Load("DAGGER_" + clips[c]);
            float[] m = Anchors(fr, tmpl, 122f, 157f, 13, tilts[c], fixes[c]);
            float k = Normalize(fr, 160f);
            Scale(m, k);
            for (int i = 0; i < N; i++) Hat(fr[i], m[i * 3], m[i * 3 + 1], m[i * 3 + 2], 1.02f);
            Put("B2_" + outs[c], fr, 95, rows);
            if (clips[c] == "ATTACK2") { a2 = fr; a2m = m; }
        }
        // LUNGE: bước tới, bắt chéo song đao trước ngực và giữ (thế rút đao trước khi lướt chém)
        Put("B2_LUNGE", Clip(a2[0], a2[1], a2[2]), 95, rows);
        BSL.Preview(Path.Combine(previewDir, "gen_b2.png"), rows, null, 1, false);
    }

    static void Marksman()
    {
        var rows = new List<float[][]>();
        float[] tmpl = BSL.Load("ARCHER_IDLE")[0];
        string[] clips = { "IDLE", "WALK", "RUN", "ATTACK", "HIT", "DEATH" };
        float[][] tilts =
        {
            null, null, new[] { -12f, -12f, -12f, -12f, -12f, -12f, -12f, -12f }, null,
            new[] { 0f, -6f, -12f, -16f, -12f, -6f, 0f, 0f },
            new[] { 0f, -10f, -20f, -40f, -70f, -85f, -90f, -90f }
        };
        float[][] atk = null; float[] atkM = null;
        for (int c = 0; c < clips.Length; c++)
        {
            float[][] fr = BSL.Load("ARCHER_" + clips[c]);
            float[] m = Anchors(fr, tmpl, 128f, 143f, 13, tilts[c], null);
            float[][] raw = null;
            if (clips[c] == "ATTACK") { raw = new float[N][]; for (int i = 0; i < N; i++) raw[i] = BSL.Copy(fr[i]); atk = raw; atkM = (float[])m.Clone(); }
            for (int i = 0; i < N; i++)
            {
                float sw = 2.5f * (float)Math.Sin(2.0 * Math.PI * (i / 8.0 + c * 0.13));
                Feathers(fr[i], m[i * 3], m[i * 3 + 1], m[i * 3 + 2], 0.82f, sw);
            }
            Put("B3_" + clips[c], fr, 89, rows);
        }
        // RAISE / CAST: gập thân trên quanh thắt lưng để ngắm lên trời / chúc xuống đất (chân giữ nguyên)
        Put("B3_RAISE", Bend(atk, atkM, new[] { 0f, 10f, 22f, 32f, 34f, 34f, 34f, 34f }, new[] { 0, 1, 2, 3, 4, 5, 6, 7 }), 89, rows);
        Put("B3_CAST", Bend(atk, atkM, new[] { 0f, -6f, -14f, -20f, -22f, -22f, -22f, -14f }, new[] { 0, 1, 2, 3, 4, 5, 6, 7 }), 89, rows);
        BSL.Preview(Path.Combine(previewDir, "gen_b3.png"), rows, null, 1, false);
    }

    static float[][] Bend(float[][] atk, float[] m, float[] deg, int[] src)
    {
        const float wx = 118f, wy = 84f;
        var o = new float[N][];
        for (int i = 0; i < N; i++)
        {
            float[] f = atk[src[i]];
            // phần trên: trên thắt lưng, hoặc vùng cây cung bên phải thân
            var up = BSL.New();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float a = (y - (wy - 2f)) / 4f; a = a < 0 ? 0 : (a > 1 ? 1 : a);
                    if (x > 147 && y > 54) a = 1f;
                    up[y * W + x] = a;
                }
            float[] upper = BSL.Mul(f, up), lower = BSL.Mul(f, BSL.Inv(up));
            float[] rot = BSL.Xf(upper, wx, wy, 1f, 1f, 0f, deg[i], 0f, 0f);
            BSL.Max(lower, rot);
            // khớp nối ở thắt lưng để không hở khi gập
            BSL.Stroke(lower, wx - 5f, wy, 6f, wx + 3f, wy + 1f, 6f);
            // lông vũ trên mũ: xoay theo thân
            double r = deg[i] * Math.PI / 180.0;
            float hx = m[src[i] * 3] - wx, hy = m[src[i] * 3 + 1] - wy;
            float ax = wx + (float)(Math.Cos(r) * hx - Math.Sin(r) * hy), ay = wy + (float)(Math.Sin(r) * hx + Math.Cos(r) * hy);
            Feathers(lower, ax, ay, deg[i], 0.82f, 2f * (float)Math.Sin(i * 0.8));
            o[i] = lower;
        }
        return o;
    }

    static void Caster()
    {
        var rows = new List<float[][]>();
        float[] tmpl = BSL.Load("CASTER_IDLE")[0];
        string[] clips = { "IDLE", "WALK", "CAST", "SUMMON", "HIT", "DEATH" };
        string[] outs = { "IDLE", "WALK", "CAST", "RAISE", "HIT", "DEATH" };
        float[][] tilts =
        {
            null, null, new[] { 0f, 0f, -4f, -8f, -10f, -12f, -12f, -12f }, null,
            new[] { 0f, 6f, 12f, 14f, 14f, 10f, 4f, 0f },
            new[] { 0f, -5f, -15f, -30f, -50f, -75f, -85f, -85f }
        };
        for (int c = 0; c < clips.Length; c++)
        {
            float[][] fr = BSL.Load("CASTER_" + clips[c]);
            float[] m = Anchors(fr, tmpl, 127f, 135f, 12, tilts[c], null);
            for (int i = 0; i < N; i++)
                Crown(fr[i], m[i * 3], m[i * 3 + 1], m[i * 3 + 2], 1f, 1.5f * (float)Math.Sin(2.0 * Math.PI * i / 8.0));
            Put("B4_" + outs[c], fr, 90, rows);
        }
        BSL.Preview(Path.Combine(previewDir, "gen_b4.png"), rows, null, 1, false);
    }

    static void Final()
    {
        var rows = new List<float[][]>();
        string[] clips = { "IDLE", "WALK", "ATTACK", "SLAM", "HIT", "DEATH" };
        var set = new Dictionary<string, float[][]>();
        for (int c = 0; c < clips.Length; c++) set[clips[c]] = BSL.Load("BOSS_" + clips[c]);
        // clip ghép thêm (chưa có lửa)
        float[][] walk = set["WALK"], slam = set["SLAM"], hit = set["HIT"];
        int[] ls = { 0, 2, 3, 4, 5, 6, 4, 5 };
        float[] lean = { 0f, -6f, -11f, -15f, -17f, -17f, -17f, -17f };
        var lunge = new float[N][];
        for (int i = 0; i < N; i++) lunge[i] = BSL.Xf(walk[ls[i]], 120f, PY, 1f, 1f - Math.Abs(lean[i]) * 0.004f, 0f, lean[i], Math.Abs(lean[i]) * 0.35f, 0f);
        set["LUNGE"] = lunge;
        set["RAISE"] = new[] { slam[0], slam[1], slam[2], slam[3], slam[2], slam[3], slam[2], slam[3] };
        set["CAST"] = new[] { hit[0], hit[1], hit[2], hit[3], hit[3], hit[3], hit[2], hit[1] };
        string[] all = { "IDLE", "WALK", "ATTACK", "SLAM", "HIT", "DEATH", "LUNGE", "RAISE", "CAST" };
        for (int c = 0; c < all.Length; c++)
        {
            float[][] src = set[all[c]];
            var fr = new float[N][];
            for (int i = 0; i < N; i++)
            {
                fr[i] = BSL.Copy(src[i]);
                float power = all[c] == "DEATH" ? 1f - i / 7f * 0.85f : (all[c] == "RAISE" || all[c] == "CAST" ? 1.25f : 1f);
                Flames(fr[i], i, 17 + c * 0, power);
            }
            Put("B5_" + all[c], fr, 90, rows);
        }
        BSL.Preview(Path.Combine(previewDir, "gen_b5.png"), rows, null, 1, false);
    }

    public static void Run(string sheetDir, string preview)
    {
        BSL.SheetDir = sheetDir;
        previewDir = preview;
        metaLines.Clear();
        Brute(); Duelist(); Marksman(); Caster(); Final();
        // cập nhật meta: bỏ các dòng B?_ cũ rồi thêm mới
        string metaPath = Path.Combine(sheetDir, "meta.bytes");
        var keep = new List<string>();
        foreach (string l in File.ReadAllLines(metaPath))
        {
            string t = l.Trim();
            if (t.Length == 0) continue;
            if (t.Length > 3 && t[0] == 'B' && char.IsDigit(t[1]) && t[2] == '_') continue;
            keep.Add(t);
        }
        keep.AddRange(metaLines);
        File.WriteAllText(metaPath, string.Join("\n", keep.ToArray()) + "\n");
    }
}
