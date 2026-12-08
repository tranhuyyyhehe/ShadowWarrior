// Tạo bản nền "dễ nhìn" cho trong trận từ ảnh nền gốc của từng chương (ảnh gốc giữ nguyên):
//  - làm mềm chi tiết (nhoè nhẹ kiểu chiều sâu trường ảnh) để nhân vật bóng đen nổi lên,
//  - giảm bão hoà / tương phản cục bộ, phủ một lớp sương mỏng ở dải nhân vật đứng (không khí xa),
//  - tối dần dải trên (sau thanh máu, đồng hồ) và dải dưới (sau 4 ô phép), tối nhẹ 4 góc.
// Toạ độ: y = 0 ở mép trên ảnh.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

public static class BgBake
{
    static float[] Blur(float[] src, int w, int h, int r)
    {
        // box blur tách 2 chiều, chạy 3 lần ~ gauss
        float[] a = (float[])src.Clone(), b = new float[src.Length];
        for (int pass = 0; pass < 3; pass++)
        {
            for (int y = 0; y < h; y++)
            {
                float acc = 0; int row = y * w;
                for (int x = -r; x <= r; x++) acc += a[row + Math.Max(0, Math.Min(w - 1, x))];
                for (int x = 0; x < w; x++)
                {
                    b[row + x] = acc / (2 * r + 1);
                    acc += a[row + Math.Min(w - 1, x + r + 1)] - a[row + Math.Max(0, x - r)];
                }
            }
            for (int x = 0; x < w; x++)
            {
                float acc = 0;
                for (int y = -r; y <= r; y++) acc += b[Math.Max(0, Math.Min(h - 1, y)) * w + x];
                for (int y = 0; y < h; y++)
                {
                    a[y * w + x] = acc / (2 * r + 1);
                    acc += b[Math.Min(h - 1, y + r + 1) * w + x] - b[Math.Max(0, y - r) * w + x];
                }
            }
        }
        return a;
    }

    static float Smooth(float e0, float e1, float x)
    {
        float t = Math.Max(0f, Math.Min(1f, (x - e0) / (e1 - e0)));
        return t * t * (3f - 2f * t);
    }

    /// <summary>soften: 0..1 lượng nhoè; haze: 0..1 độ dày sương dải giữa; topDark / botDark: độ tối dải trên / dưới (0..1).</summary>
    public static string Bake(string inPath, string outPath, float soften, float haze, float topDark, float botDark, float sat, float bright)
    {
        return Bake(inPath, outPath, soften, haze, topDark, botDark, sat, bright, 0f, 0f, 0f, 0.28f);
    }

    /// <summary>Phân vị p (0..1) của một kênh (lấy mẫu thưa).</summary>
    static float Pct(float[] a, float p)
    {
        int step = Math.Max(1, a.Length / 200000);
        var s = new float[(a.Length + step - 1) / step];
        for (int i = 0, k = 0; i < a.Length; i += step, k++) s[k] = a[i];
        Array.Sort(s);
        return s[Math.Max(0, Math.Min(s.Length - 1, (int)(p * (s.Length - 1))))];
    }

    /// <summary>
    /// Bản 3.16b - khử "bụi": dehaze 0..1 kéo điểm đen / trắng từng kênh (bỏ lớp xám phủ đều),
    /// clarity 0..1 tăng tương phản cục bộ (bán kính lớn), sharpen 0..1 làm nét chi tiết nhỏ; vignette = độ tối 4 góc.
    /// </summary>
    public static string Bake(string inPath, string outPath, float soften, float haze, float topDark, float botDark, float sat, float bright,
                              float dehaze, float clarity, float sharpen, float vignette)
    {
        using (var src = new Bitmap(inPath))
        {
            int w = src.Width, h = src.Height;
            var bd = src.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var buf = new byte[bd.Stride * h];
            Marshal.Copy(bd.Scan0, buf, 0, buf.Length);
            src.UnlockBits(bd);
            int stride = bd.Stride;
            var ch = new float[3][];
            for (int c = 0; c < 3; c++)
            {
                ch[c] = new float[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        ch[c][y * w + x] = buf[y * stride + x * 4 + (2 - c)] / 255f;      // c: 0 = R, 1 = G, 2 = B
            }
            if (dehaze > 0f)
            {
                // điểm đen chung (giữ cân bằng màu) + điểm trắng chung; sương = lớp xám cộng đều -> trừ đi rồi kéo giãn
                float lo = 1f, hi = 0f;
                for (int c = 0; c < 3; c++) { lo = Math.Min(lo, Pct(ch[c], 0.005f)); hi = Math.Max(hi, Pct(ch[c], 0.997f)); }
                float l0 = lo * dehaze, h0 = hi + (1f - hi) * (1f - dehaze);
                float sc = 1f / Math.Max(0.05f, h0 - l0);
                for (int c = 0; c < 3; c++)
                    for (int i = 0; i < w * h; i++) ch[c][i] = Math.Max(0f, Math.Min(1f, (ch[c][i] - l0) * sc));
            }
            if (clarity > 0f || sharpen > 0f)
            {
                var lum = new float[w * h];
                for (int i = 0; i < w * h; i++) lum[i] = 0.299f * ch[0][i] + 0.587f * ch[1][i] + 0.114f * ch[2][i];
                float[] big = clarity > 0f ? Blur(lum, w, h, Math.Max(4, w / 90)) : null;
                float[] small = sharpen > 0f ? Blur(lum, w, h, 1) : null;
                for (int i = 0; i < w * h; i++)
                {
                    float d = 0f;
                    if (big != null) { float m = lum[i] - big[i]; d += clarity * 1.2f * m * (1f - Math.Abs(lum[i] - 0.5f)); }   // ít tác động ở vùng rất sáng / rất tối
                    if (small != null) d += sharpen * 1.5f * (lum[i] - small[i]);
                    for (int c = 0; c < 3; c++) ch[c][i] = Math.Max(0f, Math.Min(1f, ch[c][i] + d));
                }
            }
            int rad = Math.Max(1, (int)Math.Round(w / 1920f * 3f));
            var bl = new float[3][];
            for (int c = 0; c < 3; c++) bl[c] = Blur(ch[c], w, h, rad);
            // màu sương = trung bình dải nhân vật đứng, kéo sáng lên một chút
            double sr = 0, sg = 0, sb = 0; int n = 0;
            for (int y = (int)(h * 0.45f); y < (int)(h * 0.8f); y += 2)
                for (int x = 0; x < w; x += 2) { int i = y * w + x; sr += bl[0][i]; sg += bl[1][i]; sb += bl[2][i]; n++; }
            float fr = (float)(sr / n), fg = (float)(sg / n), fb = (float)(sb / n);
            float fl = 0.299f * fr + 0.587f * fg + 0.114f * fb;
            float lift = Math.Max(1f, 0.32f / Math.Max(0.01f, fl));
            fr = Math.Min(1f, fr * lift); fg = Math.Min(1f, fg * lift); fb = Math.Min(1f, fb * lift);

            var outBmp = new Bitmap(w, h, PixelFormat.Format24bppRgb);
            var od = outBmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
            var ob = new byte[od.Stride * h];
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                // nhoè mạnh hơn ở dải giữa (sau lưng nhân vật), giữ nét hơn ở dải trên cùng / mặt sàn gần
                float soft = soften * (0.55f + 0.45f * Smooth(0.15f, 0.45f, v) * (1f - Smooth(0.86f, 0.98f, v)));
                float hz = haze * Smooth(0.3f, 0.55f, v) * (1f - Smooth(0.78f, 0.9f, v));
                float dark = 1f - topDark * (1f - Smooth(0.02f, 0.22f, v)) - botDark * Smooth(0.84f, 1f, v);
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    float u = x / (float)(w - 1);
                    float r = ch[0][i] + (bl[0][i] - ch[0][i]) * soft;
                    float g = ch[1][i] + (bl[1][i] - ch[1][i]) * soft;
                    float b = ch[2][i] + (bl[2][i] - ch[2][i]) * soft;
                    float l = 0.299f * r + 0.587f * g + 0.114f * b;
                    r = l + (r - l) * sat; g = l + (g - l) * sat; b = l + (b - l) * sat;
                    r = r + (fr - r) * hz; g = g + (fg - g) * hz; b = b + (fb - b) * hz;
                    float dx = (u - 0.5f) * 2f, dy = (v - 0.5f) * 2f;
                    float vig = 1f - vignette * Smooth(0.55f, 1.35f, (float)Math.Sqrt(dx * dx * 0.8f + dy * dy));
                    float k = bright * dark * vig;
                    int o = y * od.Stride + x * 3;
                    ob[o] = (byte)Math.Max(0, Math.Min(255, (int)(b * k * 255f + 0.5f)));
                    ob[o + 1] = (byte)Math.Max(0, Math.Min(255, (int)(g * k * 255f + 0.5f)));
                    ob[o + 2] = (byte)Math.Max(0, Math.Min(255, (int)(r * k * 255f + 0.5f)));
                }
            }
            Marshal.Copy(ob, 0, od.Scan0, ob.Length);
            outBmp.UnlockBits(od);
            var enc = Array.Find(ImageCodecInfo.GetImageEncoders(), e => e.MimeType == "image/jpeg");
            var ep = new EncoderParameters(1);
            ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 92L);
            outBmp.Save(outPath, enc, ep);
            outBmp.Dispose();
            return string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0}: haze rgb({1:0.00},{2:0.00},{3:0.00})", Path.GetFileName(outPath), fr, fg, fb);
        }
    }
}
