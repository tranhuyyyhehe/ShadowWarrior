// Tạo icon mới từ icon vẽ tay có sẵn (giữ nét vẽ gốc): đổi sắc độ về màu chủ đề, thêm quầng sáng viền, tia lấp lánh,
// tuỳ chọn vòng vàng (phép tối thượng). Toạ độ ảnh: y = 0 ở trên.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class IconRemix
{
    static void RgbToHsv(float r, float g, float b, out float h, out float s, out float v)
    {
        float max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min;
        v = max; s = max <= 0 ? 0 : d / max;
        if (d <= 1e-5f) { h = 0; return; }
        if (max == r) h = ((g - b) / d) % 6f; else if (max == g) h = (b - r) / d + 2f; else h = (r - g) / d + 4f;
        h *= 60f; if (h < 0) h += 360f;
    }

    static void HsvToRgb(float h, float s, float v, out float r, out float g, out float b)
    {
        float c = v * s, x = c * (1 - Math.Abs((h / 60f) % 2 - 1)), m = v - c;
        float r1, g1, b1;
        if (h < 60) { r1 = c; g1 = x; b1 = 0; } else if (h < 120) { r1 = x; g1 = c; b1 = 0; } else if (h < 180) { r1 = 0; g1 = c; b1 = x; }
        else if (h < 240) { r1 = 0; g1 = x; b1 = c; } else if (h < 300) { r1 = x; g1 = 0; b1 = c; } else { r1 = c; g1 = 0; b1 = x; }
        r = r1 + m; g = g1 + m; b = b1 + m;
    }

    /// <summary>
    /// hue: sắc độ đích (độ); hueMix 0..1: kéo sắc độ các vùng có màu về hue (giữ vùng xám / kim loại);
    /// glow: màu quầng (A = độ mạnh); ring: vẽ vòng vàng; sparkles: số tia lấp lánh; seed: ngẫu nhiên vị trí tia.
    /// </summary>
    public static void Make(string src, string dst, float hue, float hueMix, float satBoost, Color glow, bool ring, int sparkles, int seed)
    {
        using (var b0 = new Bitmap(src))
        {
            int w = b0.Width, h = b0.Height;
            var bd = b0.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var px = new byte[bd.Stride * h];
            Marshal.Copy(bd.Scan0, px, 0, px.Length);
            b0.UnlockBits(bd);
            int st = bd.Stride;
            var outPx = new float[w * h * 4];
            var alpha = new float[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int o = y * st + x * 4;
                    float bb = px[o] / 255f, gg = px[o + 1] / 255f, rr = px[o + 2] / 255f, aa = px[o + 3] / 255f;
                    float hh, ss, vv;
                    RgbToHsv(rr, gg, bb, out hh, out ss, out vv);
                    float k = hueMix * Math.Min(1f, ss * 2.2f);           // vùng xám ít bị đổi màu
                    float dh = ((hue - hh + 540f) % 360f) - 180f;
                    hh = (hh + dh * k + 360f) % 360f;
                    ss = Math.Min(1f, ss * satBoost);
                    HsvToRgb(hh, ss, vv, out rr, out gg, out bb);
                    int i = (y * w + x) * 4;
                    outPx[i] = rr; outPx[i + 1] = gg; outPx[i + 2] = bb; outPx[i + 3] = aa;
                    alpha[y * w + x] = aa;
                }
            // quầng sáng: làm nhoè kênh alpha rồi phủ màu glow phía sau hình
            var blur = (float[])alpha.Clone();
            var tmp = new float[w * h];
            int rad = w / 32;
            for (int pass = 0; pass < 3; pass++)
            {
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float s = 0; int n = 0;
                        for (int k2 = -rad; k2 <= rad; k2++) { int xx = x + k2; if (xx < 0 || xx >= w) continue; s += blur[y * w + xx]; n++; }
                        tmp[y * w + x] = s / n;
                    }
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float s = 0; int n = 0;
                        for (int k2 = -rad; k2 <= rad; k2++) { int yy = y + k2; if (yy < 0 || yy >= h) continue; s += tmp[yy * w + x]; n++; }
                        blur[y * w + x] = s / n;
                    }
            }
            float gr = glow.R / 255f, gg2 = glow.G / 255f, gb = glow.B / 255f, ga = glow.A / 255f;
            using (var outB = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            {
                var od = outB.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                var ob = new byte[od.Stride * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int i = (y * w + x) * 4;
                        float fa = outPx[i + 3];
                        float halo = Math.Min(1f, blur[y * w + x] * 1.8f) * ga;
                        float a = fa + halo * (1 - fa);
                        float r = a > 0 ? (outPx[i] * fa + gr * halo * (1 - fa)) / a : 0;
                        float g = a > 0 ? (outPx[i + 1] * fa + gg2 * halo * (1 - fa)) / a : 0;
                        float b = a > 0 ? (outPx[i + 2] * fa + gb * halo * (1 - fa)) / a : 0;
                        int o = y * od.Stride + x * 4;
                        ob[o] = (byte)(Math.Min(1f, b) * 255); ob[o + 1] = (byte)(Math.Min(1f, g) * 255); ob[o + 2] = (byte)(Math.Min(1f, r) * 255); ob[o + 3] = (byte)(Math.Min(1f, a) * 255);
                    }
                Marshal.Copy(ob, 0, od.Scan0, ob.Length);
                outB.UnlockBits(od);
                using (var g = Graphics.FromImage(outB))
                {
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    if (ring)
                    {
                        using (var p1 = new Pen(Color.FromArgb(200, 255, 205, 90), w * 0.035f))
                        using (var p2 = new Pen(Color.FromArgb(120, 255, 240, 180), w * 0.012f))
                        {
                            float m = w * 0.05f;
                            g.DrawEllipse(p1, m, m, w - 2 * m, h - 2 * m);
                            g.DrawEllipse(p2, m, m, w - 2 * m, h - 2 * m);
                        }
                    }
                    var rnd = new Random(seed);
                    for (int s = 0; s < sparkles; s++)
                    {
                        // tia lấp lánh 4 cánh, đặt gần mép hình
                        float sx = 0, sy = 0;
                        for (int tries = 0; tries < 40; tries++)
                        {
                            sx = (float)rnd.NextDouble() * w; sy = (float)rnd.NextDouble() * h;
                            float bl = blur[Math.Min(h - 1, (int)sy) * w + Math.Min(w - 1, (int)sx)];
                            if (bl > 0.2f && bl < 0.7f) break;
                        }
                        float len = w * (0.022f + 0.025f * (float)rnd.NextDouble());
                        using (var pen = new Pen(Color.FromArgb(150, 255, 255, 235), w * 0.006f))
                        {
                            g.DrawLine(pen, sx - len, sy, sx + len, sy);
                            g.DrawLine(pen, sx, sy - len, sx, sy + len);
                        }
                        using (var br = new SolidBrush(Color.FromArgb(220, 255, 255, 255))) g.FillEllipse(br, sx - w * 0.007f, sy - w * 0.007f, w * 0.014f, w * 0.014f);
                    }
                }
                outB.Save(dst, ImageFormat.Png);
            }
        }
    }

    /// <summary>
    /// Icon combo: nửa trên-trái lấy icon A, nửa dưới-phải lấy icon B, đường chéo sáng màu combo ở giữa, cắt tròn + viền tròn màu combo.
    /// srcB = null: chỉ dùng A (combo đặc biệt).
    /// </summary>
    public static void Split(string srcA, string srcB, string dst, Color ring)
    {
        using (var a = new Bitmap(srcA))
        using (var b = !string.IsNullOrEmpty(srcB) ? new Bitmap(srcB) : null)      // PowerShell đổi $null thành chuỗi rỗng
        {
            int w = a.Width, h = a.Height;
            using (var o = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            {
                float cx = w / 2f, cy = h / 2f, rad = w * 0.46f;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float dx = x - cx, dy = y - cy;
                        float d = (float)Math.Sqrt(dx * dx + dy * dy);
                        if (d > rad + 1) continue;
                        // nền tròn tối để icon có hình dạng đồng nhất
                        Color bg = Color.FromArgb(255, 22, 16, 22);
                        float side = (x - y) / (float)w;      // > 0: nửa trên-phải theo đường chéo / ; dùng x+y để chia trên-trái / dưới-phải
                        float diag = (x + y - w) / (float)w;  // < 0: trên-trái, > 0: dưới-phải
                        Color px;
                        if (b == null) px = a.GetPixel(x, y);
                        else px = diag < 0 ? a.GetPixel(Math.Min(w - 1, (int)(x * 0.92f + w * 0.04f)), Math.Min(h - 1, (int)(y * 0.92f + h * 0.04f))) : b.GetPixel(x, y);
                        float pa = px.A / 255f;
                        int r = (int)(px.R * pa + bg.R * (1 - pa)), g = (int)(px.G * pa + bg.G * (1 - pa)), bl = (int)(px.B * pa + bg.B * (1 - pa));
                        if (b != null)
                        {
                            float seam = Math.Abs(diag) * w;            // khoảng cách tới đường chéo (px)
                            float k = Math.Max(0f, 1f - seam / (w * 0.035f));
                            r = (int)(r + (Math.Min(255, ring.R + 60) - r) * k); g = (int)(g + (Math.Min(255, ring.G + 60) - g) * k); bl = (int)(bl + (Math.Min(255, ring.B + 60) - bl) * k);
                        }
                        float edge = Math.Max(0f, Math.Min(1f, rad + 0.5f - d));
                        o.SetPixel(x, y, Color.FromArgb((int)(255 * edge), Math.Max(0, Math.Min(255, r)), Math.Max(0, Math.Min(255, g)), Math.Max(0, Math.Min(255, bl))));
                    }
                using (var gr = Graphics.FromImage(o))
                {
                    gr.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    using (var p1 = new Pen(ring, w * 0.05f))
                    using (var p2 = new Pen(Color.FromArgb(150, 255, 255, 255), w * 0.012f))
                    {
                        float m = w * 0.04f + w * 0.025f;
                        gr.DrawEllipse(p1, m, m, w - 2 * m, h - 2 * m);
                        gr.DrawEllipse(p2, m, m, w - 2 * m, h - 2 * m);
                    }
                }
                o.Save(dst, ImageFormat.Png);
            }
        }
    }
}