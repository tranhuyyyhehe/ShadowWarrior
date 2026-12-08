using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace FxArt
{
    /// <summary>
    /// Cắt tấm ảnh hiệu ứng ChatGPT (nền đen, lưới cols x rows) thành từng PNG trong suốt:
    /// alpha = độ sáng (nền đen -> trong suốt), màu được "khử nhân alpha" để giữ đúng sắc khi vẽ đè lên cảnh,
    /// cắt sát phần có hình + chừa lề, thu nhỏ về tối đa maxSize.
    /// </summary>
    public static class FxCut
    {
        /// <summary>
        /// Biến ảnh bán thân (PNG trong suốt) thành BÓNG ĐEN kiểu trong trận: thân đen tuyền, viền sáng trắng mỏng ở mép trong
        /// và quầng mờ ngoài (trắng, để game nhuộm màu bằng Image.color). Không còn chi tiết bên trong.
        /// rim = độ dày viền trong (px), glow = bán kính quầng ngoài (px). Chừa lề = glow để quầng không bị cắt.
        /// </summary>
        public static string Silhouette(string src, string dst, int rim, int glow) { return Silhouette(src, dst, rim, glow, 0); }

        /// <summary>
        /// smooth > 0: lấp các lỗ thủng bên trong hình (khe tóc, khăn bay tạo "lỗ" lơ lửng) và làm mượt đường viền
        /// (mờ bán kính smooth rồi cắt ngưỡng 0.5) -> bỏ được các sợi mảnh, bóng gọn như nhân vật trong trận.
        /// </summary>
        public static string Silhouette(string src, string dst, int rim, int glow, int smooth)
        {
            using (var b0 = new Bitmap(src))
            {
                int pad = glow + 2, W = b0.Width + pad * 2, H = b0.Height + pad * 2;
                float[] a = new float[W * H];
                var r0 = new Rectangle(0, 0, b0.Width, b0.Height);
                var sd = b0.LockBits(r0, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                var px = new byte[sd.Stride * b0.Height];
                Marshal.Copy(sd.Scan0, px, 0, px.Length);
                b0.UnlockBits(sd);
                for (int y = 0; y < b0.Height; y++)
                    for (int x = 0; x < b0.Width; x++)
                    {
                        float v = px[y * sd.Stride + x * 4 + 3] / 255f;
                        a[(y + pad) * W + x + pad] = v < 0.08f ? 0f : Math.Min(1f, (v - 0.08f) / 0.5f);   // mép gọn
                    }
                if (smooth > 0) CleanMask(a, W, H, smooth, true);
                else if (smooth < 0) CleanMask(a, W, H, -smooth, false);   // chỉ làm mượt mép, không lấp lỗ (giữ vòng xích, khe giữa tay và vũ khí)
                // ảnh bán thân bị cắt ngang ở đáy: kéo dài hàng cuối xuống phần lề để viền không chạy dọc mép dưới
                int last = b0.Height - 1 + pad;
                for (int y = last + 1; y < H; y++)
                    for (int x = 0; x < W; x++) a[y * W + x] = a[last * W + x];
                // hình chạm mép trái / phải / trên (ô ChatGPT cắt cụt): cũng kéo dài ra lề rồi cắt bỏ lề đó, để không có viền dọc đường cắt
                int x0 = pad, x1 = W - 1 - pad, y0 = pad;
                bool cutL = EdgeHits(a, W, x0, true, pad, last), cutR = EdgeHits(a, W, x1, true, pad, last), cutT = EdgeHits(a, W, y0, false, pad, W - 1 - pad);
                if (cutL) for (int y = 0; y < H; y++) for (int x = 0; x < x0; x++) a[y * W + x] = a[y * W + x0];
                if (cutR) for (int y = 0; y < H; y++) for (int x = x1 + 1; x < W; x++) a[y * W + x] = a[y * W + x1];
                if (cutT) for (int y = 0; y < y0; y++) for (int x = 0; x < W; x++) a[y * W + x] = a[y0 * W + x];
                float[] inner = Blur(a, W, H, rim), outer = Blur(a, W, H, glow);
                var o = new Bitmap(W, H, PixelFormat.Format32bppArgb);
                var od = o.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                var op = new byte[od.Stride * H];
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        int i = y * W + x;
                        float av = a[i];
                        float rl = Clamp01((1f - inner[i]) * 2.6f) * av;            // viền sáng sát mép trong
                        if (y > last - rim * 2) rl *= Clamp01((H - pad - y) / (float)(rim * 2)); // không viền ở mép cắt đáy
                        float g = outer[i] * 0.55f * (1f - av);
                        if (y > last - glow) g *= Clamp01((last - y) / (float)glow);
                        float al = av + g * (1f - av);
                        float lum = al > 0.001f ? (rl * av + g * (1f - av)) / al : 0f;
                        byte c = (byte)(Clamp01(lum) * 255f);
                        int k = y * od.Stride + x * 4;
                        op[k] = c; op[k + 1] = c; op[k + 2] = c; op[k + 3] = (byte)(Clamp01(al) * 255f);
                    }
                Marshal.Copy(op, 0, od.Scan0, op.Length);
                o.UnlockBits(od);
                // cắt bỏ phần lề đã kéo dài (đáy luôn, trái / phải / trên nếu hình chạm mép)
                int cx = cutL ? pad : 0, cy = cutT ? pad : 0, cw = W - cx - (cutR ? pad : 0), ch = H - pad - cy;
                using (var crop = o.Clone(new Rectangle(cx, cy, cw, ch), PixelFormat.Format32bppArgb))
                    crop.Save(dst, ImageFormat.Png);
                o.Dispose();
                return cw + "x" + ch + (cutL ? " L" : "") + (cutR ? " R" : "") + (cutT ? " T" : "");
            }
        }

        /// <summary>
        /// Ảnh bóng đen trên nền xanh: tô đen các khe xanh mảnh (≤ r px) nằm kẹp giữa hai phần đen (vệt sáng dọc lưỡi kiếm,
        /// nét viền trong) để khi tách nền thân hình không bị chẻ làm hai mảnh.
        /// </summary>
        public static void CloseGreenGaps(string src, string dst, int r)
        {
            using (var b = new Bitmap(src))
            {
                int W = b.Width, H = b.Height;
                var dark = new bool[W * H];
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { Color c = b.GetPixel(x, y); dark[y * W + x] = c.G < 110 && c.R < 110 && c.B < 110; }
                var o = new Bitmap(b);
                int[,] dirs = { { 1, 0 }, { 0, 1 }, { 1, 1 }, { 1, -1 } };
                for (int y = r; y < H - r; y++)
                    for (int x = r; x < W - r; x++)
                    {
                        if (dark[y * W + x]) continue;
                        for (int k = 0; k < 4; k++)
                        {
                            bool a = false, bb = false;
                            for (int s = 1; s <= r && !a; s++) a = dark[(y + dirs[k, 1] * s) * W + x + dirs[k, 0] * s];
                            for (int s = 1; s <= r && !bb; s++) bb = dark[(y - dirs[k, 1] * s) * W + x - dirs[k, 0] * s];
                            if (a && bb) { o.SetPixel(x, y, Color.Black); break; }
                        }
                    }
                o.Save(dst, ImageFormat.Png);
                o.Dispose();
            }
        }

        /// <summary>Lấp các vùng trống kín (không nối ra mép ảnh) có diện tích dưới maxPx điểm ảnh.</summary>
        static void FillSmallHoles(float[] a, int W, int H, int maxPx)
        {
            int n = W * H;
            var seen = new bool[n];
            var st = new System.Collections.Generic.Stack<int>();
            var comp = new System.Collections.Generic.List<int>();
            for (int s = 0; s < n; s++)
            {
                if (seen[s] || a[s] > 0.5f) continue;
                comp.Clear(); bool edge = false;
                st.Push(s); seen[s] = true;
                while (st.Count > 0)
                {
                    int i = st.Pop(); comp.Add(i);
                    int x = i % W, y = i / W;
                    if (x == 0 || y == 0 || x == W - 1 || y == H - 1) edge = true;
                    int[] nb = { x > 0 ? i - 1 : -1, x < W - 1 ? i + 1 : -1, y > 0 ? i - W : -1, y < H - 1 ? i + W : -1 };
                    foreach (int j in nb) if (j >= 0 && !seen[j] && a[j] <= 0.5f) { seen[j] = true; st.Push(j); }
                }
                if (!edge && comp.Count < maxPx) foreach (int i in comp) a[i] = 1f;
            }
        }

        /// <summary>Lấp lỗ trong (vùng trống không nối ra mép ảnh) rồi làm mượt + cắt ngưỡng đường viền.</summary>
        static void CleanMask(float[] a, int W, int H, int r, bool fill)
        {
            int n = W * H;
            if (!fill)
            {
                // chỉ lấp lỗ NHỎ (mắt, nét viền trong) - lỗ lớn như vòng xích, khe giữa tay và thân vẫn giữ
                FillSmallHoles(a, W, H, 2500);
                float[] bb = Blur(a, W, H, r);
                for (int i = 0; i < n; i++) a[i] = Clamp01((bb[i] - 0.5f) * 3f + 0.5f);
                return;
            }
            var outside = new bool[n];
            var st = new System.Collections.Generic.Stack<int>();
            for (int x = 0; x < W; x++) { st.Push(x); st.Push((H - 1) * W + x); }
            for (int y = 0; y < H; y++) { st.Push(y * W); st.Push(y * W + W - 1); }
            while (st.Count > 0)
            {
                int i = st.Pop();
                if (outside[i] || a[i] > 0.5f) continue;
                outside[i] = true;
                int x = i % W, y = i / W;
                if (x > 0) st.Push(i - 1);
                if (x < W - 1) st.Push(i + 1);
                if (y > 0) st.Push(i - W);
                if (y < H - 1) st.Push(i + W);
            }
            for (int i = 0; i < n; i++) if (!outside[i]) a[i] = 1f;
            // làm mượt: mờ rồi kéo dốc quanh ngưỡng 0.5 (mép vẫn khử răng cưa ~1-2 px)
            float[] b = Blur(a, W, H, r);
            for (int i = 0; i < n; i++) a[i] = Clamp01((b[i] - 0.5f) * 3f + 0.5f);
            // lỗ nhỏ mới khép lại sau khi mượt cũng lấp nốt
            for (int i = 0; i < n; i++) outside[i] = false;
            for (int x = 0; x < W; x++) { st.Push(x); st.Push((H - 1) * W + x); }
            for (int y = 0; y < H; y++) { st.Push(y * W); st.Push(y * W + W - 1); }
            while (st.Count > 0)
            {
                int i = st.Pop();
                if (outside[i] || a[i] > 0.5f) continue;
                outside[i] = true;
                int x = i % W, y = i / W;
                if (x > 0) st.Push(i - 1);
                if (x < W - 1) st.Push(i + 1);
                if (y > 0) st.Push(i - W);
                if (y < H - 1) st.Push(i + W);
            }
            for (int i = 0; i < n; i++) if (!outside[i]) a[i] = 1f;
        }

        /// <summary>Hình có chạm cột (vertical) / hàng này một đoạn dài liền nhau (>= 40 px) không -> coi là mép bị cắt.</summary>
        static bool EdgeHits(float[] a, int W, int line, bool vertical, int from, int to)
        {
            int run = 0, best = 0;
            for (int i = from; i <= to; i++)
            {
                float v = vertical ? a[i * W + line] : a[line * W + i];
                run = v > 0.5f ? run + 1 : 0;
                if (run > best) best = run;
            }
            return best >= 40;
        }

        /// <summary>
        /// Vật thể đặc trên nền đen (cờ, đồ vật): điểm nào sáng hơn ngưỡng th (kênh lớn nhất) là đặc hoàn toàn, mép mềm 0.06,
        /// giữ khối lớn nhất, cắt sát, thu về tối đa maxH chiều cao. Khác Cut: phần tối của vật (cán gỗ, nếp vải) không bị trong suốt.
        /// </summary>
        public static string Solid(string src, string dst, float th, int maxH)
        {
            using (var b = new Bitmap(src))
            using (var o = new Bitmap(b.Width, b.Height, PixelFormat.Format32bppArgb))
            {
                var r = new Rectangle(0, 0, b.Width, b.Height);
                var sd = b.LockBits(r, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                var od = o.LockBits(r, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                int n = sd.Stride * b.Height;
                var px = new byte[n];
                Marshal.Copy(sd.Scan0, px, 0, n);
                for (int i = 0; i < n; i += 4)
                {
                    float m = Math.Max(px[i], Math.Max(px[i + 1], px[i + 2])) / 255f;
                    px[i + 3] = (byte)(Clamp01((m - th) / 0.06f) * 255f);
                }
                Marshal.Copy(px, 0, od.Scan0, n);
                b.UnlockBits(sd); o.UnlockBits(od);
                KeepMainBody(o);
                Rectangle bb = Bounds(o, 20);
                if (bb.Width <= 0) return "empty";
                bb.Inflate(4, 4); bb.Intersect(r);
                using (var crop = o.Clone(bb, PixelFormat.Format32bppArgb))
                {
                    float s = Math.Min(1f, maxH / (float)crop.Height);
                    int w = Math.Max(1, (int)(float)(crop.Width * s)), h = Math.Max(1, (int)(float)(crop.Height * s));
                    using (var outBmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
                    {
                        using (var g = Graphics.FromImage(outBmp))
                        {
                            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                            g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                            g.DrawImage(crop, 0, 0, w, h);
                        }
                        outBmp.Save(dst, ImageFormat.Png);
                        return w + "x" + h;
                    }
                }
            }
        }

        /// <summary>Làm mờ hộp tách 2 chiều (3 lượt ~ Gauss).</summary>
        static float[] Blur(float[] src, int W, int H, int r)
        {
            float[] a = (float[])src.Clone(), t = new float[W * H];
            for (int pass = 0; pass < 3; pass++)
            {
                for (int y = 0; y < H; y++)
                {
                    float s = 0f; int n = 0;
                    for (int x = -r; x <= r; x++) if (x >= 0 && x < W) { s += a[y * W + x]; n++; }
                    for (int x = 0; x < W; x++)
                    {
                        t[y * W + x] = s / (2 * r + 1);
                        int xo = x - r, xi = x + r + 1;
                        if (xo >= 0) s -= a[y * W + xo];
                        if (xi < W) s += a[y * W + xi];
                    }
                }
                for (int x = 0; x < W; x++)
                {
                    float s = 0f;
                    for (int y = -r; y <= r; y++) if (y >= 0 && y < H) s += t[y * W + x];
                    for (int y = 0; y < H; y++)
                    {
                        a[y * W + x] = s / (2 * r + 1);
                        int yo = y - r, yi = y + r + 1;
                        if (yo >= 0) s -= t[yo * W + x];
                        if (yi < H) s += t[yi * W + x];
                    }
                }
            }
            return a;
        }

        public static string Cut(string sheet, int cols, int rows, string[] names, string outDir, int maxSize, float floor)
        {
            var log = "";
            using (var src = new Bitmap(sheet))
            {
                int cw = src.Width / cols, ch = src.Height / rows;
                for (int r = 0; r < rows; r++)
                    for (int c = 0; c < cols; c++)
                    {
                        int k = r * cols + c;
                        if (k >= names.Length || string.IsNullOrEmpty(names[k])) continue;
                        // bỏ 2% sát mép ô (tránh vệt của ô bên cạnh)
                        int m = Math.Max(2, cw / 50);
                        var rect = new Rectangle(c * cw + m, r * ch + m, cw - 2 * m, ch - 2 * m);
                        using (var cell = src.Clone(rect, PixelFormat.Format32bppArgb))
                        using (var keyed = Key(cell, floor))
                        {
                            Rectangle bb = Bounds(keyed, 10);
                            if (bb.Width <= 0) { log += names[k] + ": empty\n"; continue; }
                            int pad = Math.Max(bb.Width, bb.Height) / 20 + 4;
                            bb.Inflate(pad, pad);
                            bb.Intersect(new Rectangle(0, 0, keyed.Width, keyed.Height));
                            using (var crop = keyed.Clone(bb, PixelFormat.Format32bppArgb))
                            {
                                float s = Math.Min(1f, maxSize / (float)Math.Max(crop.Width, crop.Height));
                                int w = Math.Max(1, (int)(float)(crop.Width * s)), h = Math.Max(1, (int)(float)(crop.Height * s));
                                using (var outBmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
                                {
                                    using (var g = Graphics.FromImage(outBmp))
                                    {
                                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                                        g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                                        g.DrawImage(crop, 0, 0, w, h);
                                    }
                                    string path = System.IO.Path.Combine(outDir, names[k] + ".png");
                                    outBmp.Save(path, ImageFormat.Png);
                                    log += names[k] + ": " + w + "x" + h + "\n";
                                }
                            }
                        }
                    }
            }
            return log;
        }

        /// <summary>Bản trắng của ảnh đã tách nền: giữ alpha, màu = độ sáng (để nhuộm màu bất kỳ trong game).</summary>
        public static void Whiten(string src, string dst)
        {
            using (var b = new Bitmap(src))
            using (var o = new Bitmap(b.Width, b.Height, PixelFormat.Format32bppArgb))
            {
                var r = new Rectangle(0, 0, b.Width, b.Height);
                var sd = b.LockBits(r, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                var od = o.LockBits(r, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                int n = sd.Stride * b.Height;
                var px = new byte[n];
                Marshal.Copy(sd.Scan0, px, 0, n);
                for (int i = 0; i < n; i += 4)
                {
                    float l = (0.3f * px[i + 2] + 0.59f * px[i + 1] + 0.11f * px[i]) / 255f;
                    byte v = (byte)Math.Min(255f, (0.35f + 0.65f * l) * 255f * 1.25f);
                    px[i] = px[i + 1] = px[i + 2] = v;
                }
                Marshal.Copy(px, 0, od.Scan0, n);
                b.UnlockBits(sd); o.UnlockBits(od);
                o.Save(dst, ImageFormat.Png);
            }
        }

        /// <summary>
        /// Tách nền xanh lá (#00FF00) của ảnh nhân vật: pixel càng "xanh trội" càng trong suốt, khử viền xanh ở mép,
        /// cắt sát hình, thu về tối đa maxH chiều cao. Trả về kích thước.
        /// </summary>
        public static string Chroma(string src, string dst, int maxH)
        {
            using (var b = new Bitmap(src))
            using (var o = new Bitmap(b.Width, b.Height, PixelFormat.Format32bppArgb))
            {
                var r = new Rectangle(0, 0, b.Width, b.Height);
                var sd = b.LockBits(r, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                var od = o.LockBits(r, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                int n = sd.Stride * b.Height;
                var px = new byte[n];
                Marshal.Copy(sd.Scan0, px, 0, n);
                for (int i = 0; i < n; i += 4)
                {
                    float bl = px[i] / 255f, gr = px[i + 1] / 255f, rd = px[i + 2] / 255f;
                    float other = Math.Max(rd, bl);
                    float dom = gr - other;                       // độ "xanh trội"
                    float a = 1f - Clamp01((dom - 0.12f) / 0.28f); // trội > 0.4 -> trong suốt hoàn toàn
                    if (gr > other) gr = other + (gr - other) * 0.15f; // khử ám xanh ở viền
                    px[i] = (byte)(bl * 255f); px[i + 1] = (byte)(gr * 255f); px[i + 2] = (byte)(rd * 255f);
                    px[i + 3] = (byte)(a * 255f);
                }
                Marshal.Copy(px, 0, od.Scan0, n);
                b.UnlockBits(sd); o.UnlockBits(od);
                KeepMainBody(o);
                Rectangle bb = Bounds(o, 20);
                if (bb.Width <= 0) return "empty";
                bb.Inflate(6, 6); bb.Intersect(r);
                using (var crop = o.Clone(bb, PixelFormat.Format32bppArgb))
                {
                    float s = Math.Min(1f, maxH / (float)crop.Height);
                    int w = Math.Max(1, (int)(float)(crop.Width * s)), h = Math.Max(1, (int)(float)(crop.Height * s));
                    using (var outBmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
                    {
                        using (var g = Graphics.FromImage(outBmp))
                        {
                            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                            g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                            g.DrawImage(crop, 0, 0, w, h);
                        }
                        outBmp.Save(dst, ImageFormat.Png);
                        return w + "x" + h;
                    }
                }
            }
        }

        /// <summary>
        /// Icon trang bị từ ảnh nền chroma (xanh lá hoặc hồng sen): tách nền, căn giữa vào ô size x size (món chiếm ~86%),
        /// thêm quầng sáng mờ phía sau lấy màu chủ đạo của chính món đồ (giống icon cũ: nền trong suốt + glow màu).
        /// </summary>
        public static bool IconKeepAll = false;
        public static string Icon(string src, string dst, bool magenta, int size, int glowRgb)
        {
            using (var b = new Bitmap(src))
            using (var o = KeyChroma(b, magenta))
            {
                if (IconKeepAll) KeepBig(o, 0.004f); else KeepMainBody(o, true);          // bỏ mẩu hình của ô bên cạnh lọt vào mép (IconKeepAll: món 2 mảnh rời như đôi ống quyển)
                Rectangle bb = Bounds(o, 24);
                if (bb.Width <= 0) return "empty";
                // màu chủ đạo: trung bình các pixel đậm màu của món
                double sr = 0, sg = 0, sb = 0, sw = 0;
                for (int y = bb.Top; y < bb.Bottom; y += 3)
                    for (int x = bb.Left; x < bb.Right; x += 3)
                    {
                        Color c = o.GetPixel(x, y);
                        if (c.A < 200) continue;
                        int mx = Math.Max(c.R, Math.Max(c.G, c.B)), mn = Math.Min(c.R, Math.Min(c.G, c.B));
                        double sat = mx > 0 ? (mx - mn) / (double)mx : 0;
                        double w = sat * sat * (mx / 255.0);
                        sr += c.R * w; sg += c.G * w; sb += c.B * w; sw += w;
                    }
                if (glowRgb >= 0) { sw = 1; sr = (glowRgb >> 16) & 255; sg = (glowRgb >> 8) & 255; sb = glowRgb & 255; }
                Color glow = sw > 0.5 ? Color.FromArgb(255, (int)(sr / sw), (int)(sg / sw), (int)(sb / sw)) : Color.FromArgb(255, 150, 150, 165);
                // tăng độ tươi của quầng
                float gm = 255f / Math.Max(1, Math.Max((int)glow.R, Math.Max((int)glow.G, (int)glow.B)));
                glow = Color.FromArgb(255, (int)Math.Min(255, glow.R * gm), (int)Math.Min(255, glow.G * gm), (int)Math.Min(255, glow.B * gm));
                using (var outBmp = new Bitmap(size, size, PixelFormat.Format32bppArgb))
                using (var g = Graphics.FromImage(outBmp))
                {
                    g.Clear(Color.Transparent);
                    // quầng sáng: nhiều vòng tròn mờ chồng nhau
                    for (int k = 0; k < 24; k++)
                    {
                        float rr = size * (0.46f - k * 0.016f);
                        int a = (int)(4 + k * 0.55f);
                        using (var br = new SolidBrush(Color.FromArgb(a, glow)))
                            g.FillEllipse(br, size / 2f - rr, size / 2f - rr, rr * 2, rr * 2);
                    }
                    float s = size * 0.88f / Math.Max(bb.Width, bb.Height);
                    int w2 = (int)(float)(bb.Width * s), h2 = (int)(float)(bb.Height * s);
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    g.DrawImage(o, new Rectangle((size - w2) / 2, (size - h2) / 2, w2, h2), bb, GraphicsUnit.Pixel);
                    outBmp.Save(dst, ImageFormat.Png);
                }
                return bb.Width + "x" + bb.Height + " glow " + glow.R + "," + glow.G + "," + glow.B;
            }
        }

        /// <summary>
        /// Mảnh UI (bản 3.15) từ ảnh nền chroma: tách nền, bỏ mẩu của ô bên cạnh, cắt sát nội dung rồi đặt vào khung đúng w x h của mảnh cũ.
        /// mode "fit": giữ tỉ lệ, căn giữa (icon tròn, nút); "fill": kéo giãn cho kín khung (khung / thanh dùng 9-slice, viền phải chạm mép).
        /// </summary>
        /// <summary>Key: 0 = bỏ mẩu chạm mọi mép (icon, mảnh UI), 1 = chỉ mép trái/phải, 2 = giữ hết (chân dung: đầu / vũ khí có thể tách khỏi thân bởi nét xanh mảnh).</summary>
        public static int KeyEdgeMode = 0;

        public static string Key(string src, string dst, bool magenta, int w, int h, string mode)
        {
            using (var b = new Bitmap(src))
            using (var o = KeyChroma(b, magenta))
            {
                if (KeyEdgeMode == 0) KeepMainBody(o, true); else if (KeyEdgeMode == 1) KeepMainBody(o, false); else if (KeyEdgeMode == 3) KeepBig(o, 0.004f);
                Rectangle bb = Bounds(o, 24);
                if (bb.Width <= 0) return "empty";
                // "trim": giữ tỉ lệ nội dung, cao đúng h (bỏ qua w) - tiêu đề chữ, logo
                if (mode == "trim") { w = Math.Max(1, (int)Math.Round(h * bb.Width / (double)bb.Height)); mode = "fill"; }
                using (var outBmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
                using (var g = Graphics.FromImage(outBmp))
                {
                    g.Clear(Color.Transparent);
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                    if (mode == "fill") g.DrawImage(o, new Rectangle(0, 0, w, h), bb, GraphicsUnit.Pixel);
                    else if (mode.StartsWith("slice:"))
                    {
                        // 9-slice (l,b,r,t theo pixel ảnh đích, như Vector4 border của Unity): góc co giãn đều theo tỉ lệ chiều cao,
                        // cạnh chỉ kéo theo một chiều, giữa kéo cả hai -> hoa văn góc không bị méo khi ảnh nguồn khác tỉ lệ khung đích
                        string[] p = mode.Substring(6).Split(',');
                        float L = float.Parse(p[0]), B = float.Parse(p[1]), R = float.Parse(p[2]), T = float.Parse(p[3]);
                        float k = h / (float)bb.Height;
                        float sl = Math.Min(L / k, bb.Width * 0.45f), sr = Math.Min(R / k, bb.Width * 0.45f), st = Math.Min(T / k, bb.Height * 0.45f), sb = Math.Min(B / k, bb.Height * 0.45f);
                        float[] sx = { bb.Left, bb.Left + sl, bb.Right - sr, bb.Right }, sy = { bb.Top, bb.Top + st, bb.Bottom - sb, bb.Bottom };
                        float[] dx = { 0, L, w - R, w }, dy = { 0, T, h - B, h };
                        g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                        using (var ia = new ImageAttributes())
                        {
                            ia.SetWrapMode(System.Drawing.Drawing2D.WrapMode.TileFlipXY);
                            for (int yi = 0; yi < 3; yi++)
                                for (int xi = 0; xi < 3; xi++)
                                {
                                    float sw = sx[xi + 1] - sx[xi], shh = sy[yi + 1] - sy[yi], dw = dx[xi + 1] - dx[xi], dh = dy[yi + 1] - dy[yi];
                                    if (sw < 0.5f || shh < 0.5f || dw < 0.5f || dh < 0.5f) continue;
                                    g.DrawImage(o, new Rectangle((int)Math.Round(dx[xi]), (int)Math.Round(dy[yi]), (int)Math.Round(dw), (int)Math.Round(dh)),
                                        sx[xi], sy[yi], sw, shh, GraphicsUnit.Pixel, ia);
                                }
                        }
                    }
                    else
                    {
                        float s = Math.Min(w / (float)bb.Width, h / (float)bb.Height);
                        int w2 = (int)Math.Round(bb.Width * s), h2 = (int)Math.Round(bb.Height * s);
                        g.DrawImage(o, new Rectangle((w - w2) / 2, (h - h2) / 2, w2, h2), bb, GraphicsUnit.Pixel);
                    }
                    outBmp.Save(dst, ImageFormat.Png);
                }
                return bb.Width + "x" + bb.Height + " -> " + w + "x" + h;
            }
        }

        /// <summary>Tách nền chroma: xanh lá (#00FF00) hoặc hồng sen (#FF00FF), khử ám màu nền ở viền.</summary>
        static Bitmap KeyChroma(Bitmap b, bool magenta)
        {
            var o = new Bitmap(b.Width, b.Height, PixelFormat.Format32bppArgb);
            var r = new Rectangle(0, 0, b.Width, b.Height);
            var sd = b.LockBits(r, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var od = o.LockBits(r, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            int n = sd.Stride * b.Height;
            var px = new byte[n];
            Marshal.Copy(sd.Scan0, px, 0, n);
            for (int i = 0; i < n; i += 4)
            {
                float bl = px[i] / 255f, gr = px[i + 1] / 255f, rd = px[i + 2] / 255f;
                float dom = magenta ? Math.Min(rd, bl) - gr : gr - Math.Max(rd, bl);
                // hồng sen: chừa màu tím / hồng thật của món (độ trội thấp hơn nền rất nhiều)
                float a = magenta ? 1f - Clamp01((dom - 0.3f) / 0.55f) : 1f - Clamp01((dom - 0.12f) / 0.28f);
                // tách màu thật khỏi màu nền ở pixel bán trong suốt: I = a*C + (1-a)*K  =>  C = (I - (1-a)K) / a
                if (a > 0.02f && a < 1f)
                {
                    float kr = magenta ? 1f : 0f, kg = magenta ? 0f : 1f, kb = magenta ? 1f : 0f;
                    rd = Clamp01((rd - (1f - a) * kr) / a); gr = Clamp01((gr - (1f - a) * kg) / a); bl = Clamp01((bl - (1f - a) * kb) / a);
                }
                if (magenta) { float m = Math.Min(rd, bl); if (m > gr + 0.25f) { rd -= (m - gr - 0.25f) * 0.6f; bl -= (m - gr - 0.25f) * 0.6f; } }
                else if (gr > Math.Max(rd, bl)) gr = Math.Max(rd, bl) + (gr - Math.Max(rd, bl)) * 0.15f;
                px[i] = (byte)(bl * 255f); px[i + 1] = (byte)(gr * 255f); px[i + 2] = (byte)(rd * 255f);
                px[i + 3] = (byte)(a * 255f);
            }
            Marshal.Copy(px, 0, od.Scan0, n);
            b.UnlockBits(sd); o.UnlockBits(od);
            return o;
        }

        /// <summary>Giữ khối hình lớn nhất (nhân vật) và các mảnh nằm trong khung của nó; xoá mẩu của hình bên cạnh lọt vào mép.</summary>
        static void KeepMainBody(Bitmap o) { KeepMainBody(o, false); }

        /// <summary>
        /// Chân dung bóng đen (bản 3.15): giữ mọi khối đủ lớn (>= minFrac khối lớn nhất) ở bất kỳ đâu - đầu / mũ / vũ khí hay bị nét xanh mảnh
        /// tách khỏi thân; chỉ bỏ hạt bụi và mẩu NHỎ chạm mép trái / phải (mẩu hình của ô bên cạnh).
        /// </summary>
        static void KeepBig(Bitmap o, float minFrac)
        {
            int w = o.Width, h = o.Height;
            var d = o.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            var px = new byte[d.Stride * h];
            Marshal.Copy(d.Scan0, px, 0, px.Length);
            var lab = new int[w * h];
            var sizes = new System.Collections.Generic.List<int> { 0 };
            var lr = new System.Collections.Generic.List<bool> { false };
            var q = new int[w * h];
            for (int i = 0; i < w * h; i++)
            {
                if (lab[i] != 0 || px[(i / w) * d.Stride + (i % w) * 4 + 3] < 40) continue;
                int id = sizes.Count, head = 0, tail = 0, cnt = 0; bool edge = false;
                lab[i] = id; q[tail++] = i;
                while (head < tail)
                {
                    int c = q[head++]; int cx = c % w, cy = c / w; cnt++;
                    if (cx <= 2 || cx >= w - 3) edge = true;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = cx + dx, ny = cy + dy;
                            if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                            int ni = ny * w + nx;
                            if (lab[ni] != 0 || px[ny * d.Stride + nx * 4 + 3] < 40) continue;
                            lab[ni] = id; q[tail++] = ni;
                        }
                }
                sizes.Add(cnt); lr.Add(edge);
            }
            int best = 0;
            for (int k = 1; k < sizes.Count; k++) if (sizes[k] > best) best = sizes[k];
            for (int i = 0; i < w * h; i++)
            {
                int id = lab[i];
                bool keep = id == 0 ? px[(i / w) * d.Stride + (i % w) * 4 + 3] > 0 : sizes[id] >= best * minFrac && !(lr[id] && sizes[id] < best * 0.25f);
                if (id == 0) continue;
                if (!keep) px[(i / w) * d.Stride + (i % w) * 4 + 3] = 0;
            }
            Marshal.Copy(px, 0, d.Scan0, px.Length);
            o.UnlockBits(d);
        }

        /// <summary>allEdges = true (icon): mảnh chạm bất kỳ mép nào (kể cả trên / dưới) đều là mẩu của ô bên cạnh.</summary>
        static void KeepMainBody(Bitmap o, bool allEdges)
        {
            int w = o.Width, h = o.Height;
            var r = new Rectangle(0, 0, w, h);
            var d = o.LockBits(r, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            int n = d.Stride * h;
            var px = new byte[n];
            Marshal.Copy(d.Scan0, px, 0, n);
            var lab = new int[w * h];
            var sizes = new System.Collections.Generic.List<int> { 0 };
            var boxes = new System.Collections.Generic.List<Rectangle> { Rectangle.Empty };
            var q = new int[w * h];
            for (int i = 0; i < w * h; i++)
            {
                if (lab[i] != 0 || px[(i / w) * d.Stride + (i % w) * 4 + 3] < 40) continue;
                int id = sizes.Count, head = 0, tail = 0, cnt = 0, x0 = w, y0 = h, x1 = 0, y1 = 0;
                lab[i] = id; q[tail++] = i;
                while (head < tail)
                {
                    int c = q[head++]; int cx = c % w, cy = c / w; cnt++;
                    if (cx < x0) x0 = cx; if (cx > x1) x1 = cx; if (cy < y0) y0 = cy; if (cy > y1) y1 = cy;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = cx + dx, ny = cy + dy;
                            if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                            int ni = ny * w + nx;
                            if (lab[ni] != 0 || px[ny * d.Stride + nx * 4 + 3] < 40) continue;
                            lab[ni] = id; q[tail++] = ni;
                        }
                }
                sizes.Add(cnt); boxes.Add(Rectangle.FromLTRB(x0, y0, x1 + 1, y1 + 1));
            }
            int best = 0;
            for (int k = 1; k < sizes.Count; k++) if (sizes[k] > sizes[best]) best = k;
            if (best > 0)
            {
                Rectangle keep = boxes[best]; keep.Inflate(keep.Width / 20, keep.Height / 20);
                var ok = new bool[sizes.Count];
                for (int k = 1; k < sizes.Count; k++)
                {
                    Rectangle bx = boxes[k];
                    // mảnh chạm mép trái / phải ảnh = mẩu của hình bên cạnh -> bỏ
                    bool edge = bx.Left <= 2 || bx.Right >= w - 2 || (allEdges && (bx.Top <= 2 || bx.Bottom >= h - 2));
                    ok[k] = k == best || (!edge && sizes[k] * 300 >= sizes[best] && keep.Contains(new Point(bx.Left + bx.Width / 2, bx.Top + bx.Height / 2)));
                }
                for (int i = 0; i < w * h; i++)
                {
                    int L = lab[i];
                    int p = (i / w) * d.Stride + (i % w) * 4;
                    if (L == 0) { if (px[p + 3] < 40) px[p + 3] = 0; continue; }
                    if (!ok[L]) px[p + 3] = 0;
                }
            }
            Marshal.Copy(px, 0, d.Scan0, n);
            o.UnlockBits(d);
        }

        static float Clamp01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }

        static Bitmap Key(Bitmap b, float floor)
        {
            var o = new Bitmap(b.Width, b.Height, PixelFormat.Format32bppArgb);
            var r = new Rectangle(0, 0, b.Width, b.Height);
            var sd = b.LockBits(r, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var od = o.LockBits(r, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            int n = sd.Stride * b.Height;
            var px = new byte[n];
            Marshal.Copy(sd.Scan0, px, 0, n);
            for (int i = 0; i < n; i += 4)
            {
                float bl = px[i] / 255f, gr = px[i + 1] / 255f, rd = px[i + 2] / 255f;
                float mx = Math.Max(rd, Math.Max(gr, bl));
                // nền gần đen -> 0; phần sáng giữ nguyên độ mờ theo độ sáng
                float a = (mx - floor) / (1f - floor);
                if (a <= 0f) { px[i] = px[i + 1] = px[i + 2] = px[i + 3] = 0; continue; }
                a = Math.Min(1f, a);
                // khử nhân alpha: màu = màu gốc / độ sáng (giữ sắc), alpha = độ sáng
                float inv = mx > 0.001f ? 1f / mx : 0f;
                px[i] = (byte)Math.Min(255f, bl * inv * 255f);
                px[i + 1] = (byte)Math.Min(255f, gr * inv * 255f);
                px[i + 2] = (byte)Math.Min(255f, rd * inv * 255f);
                px[i + 3] = (byte)(a * 255f);
            }
            Marshal.Copy(px, 0, od.Scan0, n);
            b.UnlockBits(sd); o.UnlockBits(od);
            return o;
        }

        static Rectangle Bounds(Bitmap b, int alphaMin)
        {
            var r = new Rectangle(0, 0, b.Width, b.Height);
            var d = b.LockBits(r, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            int n = d.Stride * b.Height;
            var px = new byte[n];
            Marshal.Copy(d.Scan0, px, 0, n);
            b.UnlockBits(d);
            int x0 = b.Width, y0 = b.Height, x1 = -1, y1 = -1;
            for (int y = 0; y < b.Height; y++)
                for (int x = 0; x < b.Width; x++)
                    if (px[y * d.Stride + x * 4 + 3] > alphaMin)
                    {
                        if (x < x0) x0 = x; if (x > x1) x1 = x;
                        if (y < y0) y0 = y; if (y > y1) y1 = y;
                    }
            return x1 < 0 ? Rectangle.Empty : Rectangle.FromLTRB(x0, y0, x1 + 1, y1 + 1);
        }
    }
}
