// Thư viện xử lý ảnh bóng (alpha 8-bit) cho bộ hoạt ảnh boss.
// Toạ độ: x sang phải, y hướng LÊN (hàng 0 là đáy ảnh, giống Texture2D của Unity).
using System;
using System.IO;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;

public static class BSL
{
    public const int W = 230, H = 230, N = 8;
    public static string SheetDir = "";

    public static float[][] Load(string name)
    {
        byte[] b = File.ReadAllBytes(Path.Combine(SheetDir, name + ".bytes"));
        var fr = new float[N][];
        for (int k = 0; k < N; k++)
        {
            fr[k] = new float[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    fr[k][y * W + x] = b[y * W * N + k * W + x] / 255f;
        }
        return fr;
    }

    public static void Save(string name, float[][] fr)
    {
        var b = new byte[W * N * H];
        for (int k = 0; k < N; k++)
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float v = fr[k][y * W + x];
                    b[y * W * N + k * W + x] = (byte)Math.Max(0, Math.Min(255, (int)Math.Round(v * 255f)));
                }
        File.WriteAllBytes(Path.Combine(SheetDir, name + ".bytes"), b);
    }

    public static float[] New() { return new float[W * H]; }
    public static float[] Copy(float[] f) { return (float[])f.Clone(); }

    public static float S(float[] f, float x, float y)
    {
        x -= 0.5f; y -= 0.5f;
        int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
        float fx = x - x0, fy = y - y0;
        return P(f, x0, y0) * (1 - fx) * (1 - fy) + P(f, x0 + 1, y0) * fx * (1 - fy) + P(f, x0, y0 + 1) * (1 - fx) * fy + P(f, x0 + 1, y0 + 1) * fx * fy;
    }

    static float P(float[] f, int x, int y) { return x < 0 || y < 0 || x >= W || y >= H ? 0f : f[y * W + x]; }

    public static void Max(float[] dst, float[] src)
    {
        for (int i = 0; i < dst.Length; i++) if (src[i] > dst[i]) dst[i] = src[i];
    }

    /// <summary>Biến đổi quanh điểm (px,py): co giãn (sx,sy) -> xô nghiêng (shear: x += shear*y) -> xoay rot độ -> dời (tx,ty).</summary>
    public static float[] Xf(float[] src, float px, float py, float sx, float sy, float shear, float rotDeg, float tx, float ty)
    {
        double r = rotDeg * Math.PI / 180.0, c = Math.Cos(r), s = Math.Sin(r);
        // A = R * Sh * S
        double a00 = sx, a01 = shear * sy, a10 = 0, a11 = sy;
        double m00 = c * a00 - s * a10, m01 = c * a01 - s * a11, m10 = s * a00 + c * a10, m11 = s * a01 + c * a11;
        double det = m00 * m11 - m01 * m10;
        double i00 = m11 / det, i01 = -m01 / det, i10 = -m10 / det, i11 = m00 / det;
        var d = New();
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                double qx = x + 0.5 - tx - px, qy = y + 0.5 - ty - py;
                float ux = (float)(px + i00 * qx + i01 * qy), uy = (float)(py + i10 * qx + i11 * qy);
                d[y * W + x] = S(src, ux, uy);
            }
        return d;
    }

    /// <summary>Chỉ biến đổi phần ảnh thoả mask (mask 0..1), phần còn lại giữ nguyên rồi gộp.</summary>
    public static float[] Mul(float[] a, float[] m)
    {
        var d = New();
        for (int i = 0; i < d.Length; i++) d[i] = a[i] * m[i];
        return d;
    }

    /// <summary>Mask nửa mặt phẳng: 1 ở phía pháp tuyến (nx,ny) tính từ điểm (px,py), chuyển mềm trong 'soft' pixel.</summary>
    public static float[] Half(float px, float py, float nx, float ny, float soft)
    {
        var d = New();
        float l = (float)Math.Sqrt(nx * nx + ny * ny); nx /= l; ny /= l;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float t = ((x + 0.5f - px) * nx + (y + 0.5f - py) * ny) / Math.Max(0.001f, soft) + 0.5f;
                d[y * W + x] = t < 0 ? 0 : (t > 1 ? 1 : t);
            }
        return d;
    }

    public static float[] Inv(float[] m)
    {
        var d = New();
        for (int i = 0; i < d.Length; i++) d[i] = 1f - m[i];
        return d;
    }

    // ------------------------------------------------------------------ vẽ hình
    /// <summary>Tô đa giác (danh sách x0,y0,x1,y1,...) khử răng cưa 4x4, gộp kiểu max.</summary>
    public static void Poly(float[] dst, params float[] p)
    {
        int n = p.Length / 2;
        float minx = 1e9f, maxx = -1e9f, miny = 1e9f, maxy = -1e9f;
        for (int i = 0; i < n; i++)
        {
            minx = Math.Min(minx, p[i * 2]); maxx = Math.Max(maxx, p[i * 2]);
            miny = Math.Min(miny, p[i * 2 + 1]); maxy = Math.Max(maxy, p[i * 2 + 1]);
        }
        int x0 = Math.Max(0, (int)Math.Floor(minx)), x1 = Math.Min(W - 1, (int)Math.Ceiling(maxx));
        int y0 = Math.Max(0, (int)Math.Floor(miny)), y1 = Math.Min(H - 1, (int)Math.Ceiling(maxy));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                int hit = 0;
                for (int sy = 0; sy < 4; sy++)
                    for (int sx = 0; sx < 4; sx++)
                        if (Inside(p, n, x + (sx + 0.5f) / 4f, y + (sy + 0.5f) / 4f)) hit++;
                float a = hit / 16f;
                if (a > dst[y * W + x]) dst[y * W + x] = a;
            }
    }

    static bool Inside(float[] p, int n, float x, float y)
    {
        bool c = false;
        for (int i = 0, j = n - 1; i < n; j = i++)
        {
            float xi = p[i * 2], yi = p[i * 2 + 1], xj = p[j * 2], yj = p[j * 2 + 1];
            if (((yi > y) != (yj > y)) && (x < (xj - xi) * (y - yi) / (yj - yi) + xi)) c = !c;
        }
        return c;
    }

    /// <summary>Nét có bề dày thay đổi qua các điểm (x,y,bánKính,...): dùng cho sừng, lông vũ, lưỡi dao, dải vải.</summary>
    public static void Stroke(float[] dst, params float[] q)
    {
        int n = q.Length / 3;
        for (int i = 0; i < n - 1; i++)
        {
            float ax = q[i * 3], ay = q[i * 3 + 1], ar = q[i * 3 + 2], bx = q[i * 3 + 3], by = q[i * 3 + 4], br = q[i * 3 + 5];
            float m = Math.Max(ar, br) + 2f;
            int x0 = Math.Max(0, (int)Math.Floor(Math.Min(ax, bx) - m)), x1 = Math.Min(W - 1, (int)Math.Ceiling(Math.Max(ax, bx) + m));
            int y0 = Math.Max(0, (int)Math.Floor(Math.Min(ay, by) - m)), y1 = Math.Min(H - 1, (int)Math.Ceiling(Math.Max(ay, by) + m));
            float dx = bx - ax, dy = by - ay, l2 = dx * dx + dy * dy;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float px = x + 0.5f - ax, py = y + 0.5f - ay;
                    float t = l2 < 1e-6f ? 0f : (px * dx + py * dy) / l2;
                    t = t < 0 ? 0 : (t > 1 ? 1 : t);
                    float ex = px - dx * t, ey = py - dy * t;
                    float d = (float)Math.Sqrt(ex * ex + ey * ey);
                    float a = (ar + (br - ar) * t) - d + 0.5f;
                    a = a < 0 ? 0 : (a > 1 ? 1 : a);
                    if (a > dst[y * W + x]) dst[y * W + x] = a;
                }
        }
    }

    /// <summary>Đường cong Bezier bậc 2 thành nét có bề dày r0 -> r1 (chia 'seg' đoạn).</summary>
    public static void Curve(float[] dst, float x0, float y0, float cx, float cy, float x1, float y1, float r0, float r1, int seg)
    {
        var q = new float[(seg + 1) * 3];
        for (int i = 0; i <= seg; i++)
        {
            float t = i / (float)seg, u = 1 - t;
            q[i * 3] = u * u * x0 + 2 * u * t * cx + t * t * x1;
            q[i * 3 + 1] = u * u * y0 + 2 * u * t * cy + t * t * y1;
            q[i * 3 + 2] = r0 + (r1 - r0) * t;
        }
        Stroke(dst, q);
    }

    /// <summary>Đổi điểm cục bộ (lx,ly) của phụ kiện gắn tại (ax,ay), xoay rot độ, co giãn k, lật ngang nếu flip.</summary>
    public static float[] Loc(float ax, float ay, float rotDeg, float k, bool flip, params float[] l)
    {
        double r = rotDeg * Math.PI / 180.0, c = Math.Cos(r), s = Math.Sin(r);
        var o = new float[l.Length];
        for (int i = 0; i < l.Length / 2; i++)
        {
            double x = l[i * 2] * k * (flip ? -1 : 1), y = l[i * 2 + 1] * k;
            o[i * 2] = (float)(ax + c * x - s * y);
            o[i * 2 + 1] = (float)(ay + s * x + c * y);
        }
        return o;
    }

    /// <summary>Như Loc nhưng cho bộ ba (x,y,r) của Stroke.</summary>
    public static float[] Loc3(float ax, float ay, float rotDeg, float k, bool flip, params float[] l)
    {
        double r = rotDeg * Math.PI / 180.0, c = Math.Cos(r), s = Math.Sin(r);
        var o = new float[l.Length];
        for (int i = 0; i < l.Length / 3; i++)
        {
            double x = l[i * 3] * k * (flip ? -1 : 1), y = l[i * 3 + 1] * k;
            o[i * 3] = (float)(ax + c * x - s * y);
            o[i * 3 + 1] = (float)(ay + s * x + c * y);
            o[i * 3 + 2] = l[i * 3 + 2] * k;
        }
        return o;
    }

    // ------------------------------------------------------------------ dò vị trí đầu
    /// <summary>
    /// Dò đầu qua các khung: mẫu là đĩa bán kính R quanh (hx,hy) trong khung 'tmpl'.
    /// Trả về mảng [k*3] = x, y, góc nghiêng (độ). Khung 0 tìm quanh điểm gốc, các khung sau tìm quanh kết quả khung trước.
    /// </summary>
    public static float[] Track(float[][] fr, float[] tmpl, float hx, float hy, int R, int win, int rotWin)
    {
        var offs = new List<int>();
        var tv = new List<float>();
        for (int dy = -R; dy <= R; dy++)
            for (int dx = -R; dx <= R; dx++)
                if (dx * dx + dy * dy <= R * R) { offs.Add(dx); offs.Add(dy); tv.Add(S(tmpl, hx + dx, hy + dy)); }
        int cnt = tv.Count;
        var res = new float[fr.Length * 3];
        float px = hx, py = hy, pr = 0f;
        for (int k = 0; k < fr.Length; k++)
        {
            double best = 1e18; float bx = px, by = py, br = pr;
            int w = k == 0 ? 8 : win;
            for (int ri = -rotWin; ri <= rotWin; ri += 5)
            {
                double r = (pr + ri) * Math.PI / 180.0, c = Math.Cos(r), s = Math.Sin(r);
                for (int oy = -w; oy <= w; oy++)
                    for (int ox = -w; ox <= w; ox++)
                    {
                        float cx = px + ox, cy = py + oy;
                        double sc = 0;
                        for (int i = 0; i < cnt; i++)
                        {
                            float dx = offs[i * 2], dy = offs[i * 2 + 1];
                            float v = S(fr[k], (float)(cx + c * dx - s * dy), (float)(cy + s * dx + c * dy));
                            sc += Math.Abs(v - tv[i]);
                            if (sc > best) break;
                        }
                        sc += cnt * 0.0025 * Math.Sqrt(ox * ox + oy * oy) + cnt * 0.0012 * Math.Abs(ri);
                        if (sc < best) { best = sc; bx = cx; by = cy; br = pr + ri; }
                    }
            }
            res[k * 3] = bx; res[k * 3 + 1] = by; res[k * 3 + 2] = br;
            px = bx; py = by; pr = br;
        }
        return res;
    }

    /// <summary>Ảnh phóng to 1 clip (4 khung mỗi dòng) kèm lưới 10 px để đọc toạ độ bằng mắt.</summary>
    public static void Zoom(string path, float[][] fr, int zoom)
    {
        using (var bmp = new Bitmap(W * 4 * zoom, H * 2 * zoom, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(bmp))
        using (var f = new Font("Arial", 8))
        using (var body = new SolidBrush(Color.FromArgb(90, 90, 90)))
        {
            g.Clear(Color.White);
            for (int k = 0; k < N; k++)
            {
                int ox = (k % 4) * W * zoom, oy = (k / 4) * H * zoom;
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                        if (fr[k][y * W + x] > 0.4f) g.FillRectangle(body, ox + x * zoom, oy + (H - 1 - y) * zoom, zoom, zoom);
                for (int t = 0; t <= 230; t += 10)
                {
                    Pen pen = t % 50 == 0 ? Pens.Red : Pens.LightBlue;
                    g.DrawLine(pen, ox + t * zoom, oy, ox + t * zoom, oy + H * zoom);
                    g.DrawLine(pen, ox, oy + (H - t) * zoom, ox + W * zoom, oy + (H - t) * zoom);
                    if (t % 50 == 0 && t > 0)
                    {
                        g.DrawString(t.ToString(), f, Brushes.Red, ox + t * zoom + 1, oy + H * zoom - 12);
                        g.DrawString(t.ToString(), f, Brushes.Red, ox + 1, oy + (H - t) * zoom - 12);
                    }
                }
                g.DrawString("#" + k, f, Brushes.Blue, ox + 4, oy + 4);
            }
            bmp.Save(path, ImageFormat.Png);
        }
    }

    // ------------------------------------------------------------------ xuất ảnh xem thử
    /// <summary>Lưu PNG: mỗi dòng là 1 clip 8 khung. marks[dòng] (có thể null) = x,y,rot mỗi khung để vẽ dấu chữ thập.</summary>
    public static void Preview(string path, List<float[][]> rows, List<float[]> marks, int zoom, bool grid)
    {
        using (var bmp = new Bitmap(W * N * zoom, H * rows.Count * zoom, PixelFormat.Format32bppArgb))
        {
            var rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
            BitmapData bd = bmp.LockBits(rect, ImageLockMode.WriteOnly, bmp.PixelFormat);
            var buf = new byte[bd.Stride * bmp.Height];
            for (int r = 0; r < rows.Count; r++)
                for (int k = 0; k < N; k++)
                    for (int y = 0; y < H * zoom; y++)
                        for (int x = 0; x < W * zoom; x++)
                        {
                            float a = rows[r][k][(H - 1 - y / zoom) * W + x / zoom];
                            byte v = (byte)(255 - (int)(a * 225));
                            int o = (r * H * zoom + y) * bd.Stride + (k * W * zoom + x) * 4;
                            buf[o] = v; buf[o + 1] = v; buf[o + 2] = v; buf[o + 3] = 255;
                        }
            System.Runtime.InteropServices.Marshal.Copy(buf, 0, bd.Scan0, buf.Length);
            bmp.UnlockBits(bd);
            using (var g = Graphics.FromImage(bmp))
            using (var f = new Font("Arial", 8))
            {
                for (int r = 0; r < rows.Count; r++)
                    for (int k = 0; k < N; k++)
                    {
                        int ox = k * W * zoom, oy = r * H * zoom;
                        g.DrawRectangle(Pens.LightGray, ox, oy, W * zoom, H * zoom);
                        if (grid)
                            for (int t = 50; t < 230; t += 50)
                            {
                                g.DrawLine(Pens.LightSkyBlue, ox + t * zoom, oy, ox + t * zoom, oy + H * zoom);
                                g.DrawLine(Pens.LightSkyBlue, ox, oy + (H - t) * zoom, ox + W * zoom, oy + (H - t) * zoom);
                            }
                        if (marks != null && r < marks.Count && marks[r] != null)
                        {
                            float mx = marks[r][k * 3], my = marks[r][k * 3 + 1], mr = marks[r][k * 3 + 2];
                            float sx = ox + mx * zoom, sy = oy + (H - my) * zoom;
                            double a = (mr + 90) * Math.PI / 180.0;
                            g.DrawLine(Pens.Red, sx - 5, sy, sx + 5, sy);
                            g.DrawLine(Pens.Red, sx, sy - 5, sx, sy + 5);
                            g.DrawLine(Pens.Blue, sx, sy, sx + (float)Math.Cos(a) * 14 * zoom, sy - (float)Math.Sin(a) * 14 * zoom);
                            g.DrawString(((int)mx) + "," + ((int)my) + "," + ((int)mr), f, Brushes.Red, ox + 2, oy + 2);
                        }
                    }
            }
            bmp.Save(path, ImageFormat.Png);
        }
    }
}
