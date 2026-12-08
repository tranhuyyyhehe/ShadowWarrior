// Bản 3.19n: xoá vệt nối giữa 4 ô ảnh ghép thành nền (chapter_N, home_bg, bp_stage).
// Ảnh nền ghép từ 4 ô 2x2 nên có một đường dọc giữa ảnh và một đường ngang giữa ảnh:
// đường kẻ sáng/tối 1-2 px (mép ô) và chênh màu nhẹ giữa hai ô. Công cụ này:
//  1) dò cột / hàng có độ chênh giữa hai điểm ảnh cạnh nhau cao bất thường (chỉ tìm gần giữa ảnh),
//  2) bù chênh màu hai bên bằng dốc mềm (tính bằng trung vị theo từng đoạn để không ăn vào chi tiết thật),
//  3) vẽ lại dải cột hỏng bằng nội suy giữa hai mép lành.
// Chỉ dùng System.Drawing (chạy được cả ngoài Unity để thử).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class SeamHeal
{
    /// <summary>Chênh màu tối đa (mức 0-255) còn coi là do ghép ô; lớn hơn là chi tiết thật của tranh.</summary>
    const double MaxStep = 14;

    class Px
    {
        public int W, H, Stride;
        public byte[] B;
        public int Idx(int x, int y) { return y * Stride + x * 4; }
    }

    static Px Load(Bitmap b)
    {
        var r = new Rectangle(0, 0, b.Width, b.Height);
        BitmapData d = b.LockBits(r, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var p = new Px { W = b.Width, H = b.Height, Stride = d.Stride, B = new byte[d.Stride * b.Height] };
        Marshal.Copy(d.Scan0, p.B, 0, p.B.Length);
        b.UnlockBits(d);
        return p;
    }

    static void Store(Bitmap b, Px p)
    {
        var r = new Rectangle(0, 0, b.Width, b.Height);
        BitmapData d = b.LockBits(r, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        Marshal.Copy(p.B, 0, d.Scan0, p.B.Length);
        b.UnlockBits(d);
    }

    // u: toạ độ vuông góc với đường nối, v: toạ độ dọc theo đường nối. vertical = đường nối dọc (u = x).
    static int At(Px p, bool vertical, int u, int v, int ch)
    {
        return vertical ? p.B[p.Idx(u, v) + ch] : p.B[p.Idx(v, u) + ch];
    }

    static void Put(Px p, bool vertical, int u, int v, int ch, double val)
    {
        int i = vertical ? p.Idx(u, v) : p.Idx(v, u);
        p.B[i + ch] = (byte)Math.Max(0, Math.Min(255, (int)Math.Round(val)));
    }

    /// <summary>D[u] = độ chênh trung bình giữa cột (hoặc hàng) u và u+1.</summary>
    static double[] Diffs(Px p, bool vertical)
    {
        int nu = vertical ? p.W : p.H, nv = vertical ? p.H : p.W;
        var d = new double[nu];
        for (int u = 0; u < nu - 1; u++)
        {
            double s = 0;
            for (int v = 0; v < nv; v++)
                for (int ch = 0; ch < 3; ch++) s += Math.Abs(At(p, vertical, u + 1, v, ch) - At(p, vertical, u, v, ch));
            d[u] = s / (nv * 3.0);
        }
        return d;
    }

    static double Median(List<double> a)
    {
        if (a.Count == 0) return 0;
        a.Sort();
        return a[a.Count / 2];
    }

    /// <summary>Tỉ lệ D[u] / trung vị D quanh đó (bỏ vùng ±4 quanh u). Đường nối thật thường > 1.5.</summary>
    static double Ratio(double[] d, int u)
    {
        var a = new List<double>();
        for (int k = u - 24; k <= u + 24; k++)
            if (k >= 0 && k < d.Length - 1 && Math.Abs(k - u) > 4) a.Add(d[k]);
        double m = Median(a);
        return m > 0.01 ? d[u] / m : 0;
    }

    /// <summary>Các chỗ chuyển (u -> u+1) bất thường trong khoảng ±search quanh giữa ảnh.</summary>
    static List<int> Find(Px p, bool vertical, int search, double thr, out string info)
    {
        double[] d = Diffs(p, vertical);
        int nu = vertical ? p.W : p.H, mid = nu / 2;
        var hits = new List<int>();
        info = "";
        for (int u = Math.Max(1, mid - search); u <= Math.Min(nu - 3, mid + search); u++)
        {
            double r = Ratio(d, u);
            if (r >= thr) { hits.Add(u); info += " " + u + ":" + r.ToString("0.00"); }
        }
        return hits;
    }

    /// <summary>Sửa một đường nối. Dải hỏng: cột a+1 .. b-1, a và b là hai mép lành.</summary>
    static void Fix(Px p, bool vertical, int a, int b, int ramp, int seg)
    {
        int nu = vertical ? p.W : p.H, nv = vertical ? p.H : p.W;
        a = Math.Max(3, a); b = Math.Min(nu - 4, b);
        // chênh màu từng hàng: 3 điểm phải - 3 điểm trái, rồi lấy trung vị theo đoạn ±seg dọc đường nối
        var step = new double[3][];
        for (int ch = 0; ch < 3; ch++)
        {
            var raw = new double[nv];
            for (int v = 0; v < nv; v++)
            {
                double l = 0, r = 0;
                for (int k = 0; k < 3; k++) { l += At(p, vertical, a - k, v, ch); r += At(p, vertical, b + k, v, ch); }
                raw[v] = (r - l) / 3.0;
            }
            // chênh lớn hơn MaxStep là chi tiết thật nằm vắt qua đường nối (cờ, mép tường...): bỏ qua hàng đó,
            // không thì dốc bù sẽ kéo màu chi tiết lan sang bên kia thành vệt mờ
            var sm = new double[nv];
            for (int v = 0; v < nv; v++)
            {
                var w = new List<double>();
                for (int k = Math.Max(0, v - seg); k <= Math.Min(nv - 1, v + seg); k++)
                    if (Math.Abs(raw[k]) <= MaxStep) w.Add(raw[k]);
                sm[v] = w.Count * 3 >= seg ? Median(w) : 0;
            }
            // làm mượt thêm (trung bình trượt) để dốc bù không tạo sọc ngang
            var sm2 = new double[nv];
            for (int v = 0; v < nv; v++)
            {
                double s = 0; int n = 0;
                for (int k = Math.Max(0, v - seg / 2); k <= Math.Min(nv - 1, v + seg / 2); k++) { s += sm[k]; n++; }
                sm2[v] = s / n;
            }
            step[ch] = sm2;
        }
        // bù chênh: bên trái cộng nửa, bên phải trừ nửa, giảm dần về 0 sau `ramp` điểm ảnh
        for (int v = 0; v < nv; v++)
            for (int ch = 0; ch < 3; ch++)
            {
                double s = step[ch][v] * 0.5;
                for (int k = 0; k < ramp; k++)
                {
                    double w = 1.0 - k / (double)ramp;
                    w = w * w * (3 - 2 * w);
                    int ul = a - k, ur = b + k;
                    if (ul >= 0) Put(p, vertical, ul, v, ch, At(p, vertical, ul, v, ch) + s * w);
                    if (ur < nu) Put(p, vertical, ur, v, ch, At(p, vertical, ur, v, ch) - s * w);
                }
            }
        // vẽ lại dải hỏng bằng nội suy giữa 2 mép (đã bù)
        for (int v = 0; v < nv; v++)
            for (int ch = 0; ch < 3; ch++)
            {
                double l = At(p, vertical, a, v, ch), r = At(p, vertical, b, v, ch);
                for (int u = a + 1; u < b; u++)
                {
                    double t = (u - a) / (double)(b - a);
                    Put(p, vertical, u, v, ch, l + (r - l) * t);
                }
            }
    }

    /// <summary>Báo cáo các chỗ nghi là đường nối (không sửa).</summary>
    public static string Scan(string path, int search, double thr)
    {
        using (var src = new Bitmap(path))
        using (var b = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb))
        {
            using (Graphics g = Graphics.FromImage(b)) g.DrawImage(src, new Rectangle(0, 0, b.Width, b.Height));
            Px p = Load(b);
            string iv, ih;
            Find(p, true, search, thr, out iv);
            Find(p, false, search, thr, out ih);
            return System.IO.Path.GetFileName(path) + "  cols:" + (iv.Length > 0 ? iv : " -") + "  rows:" + (ih.Length > 0 ? ih : " -");
        }
    }

    /// <summary>Dò và sửa đường nối giữa ảnh, ghi ra dst (jpg hoặc png theo đuôi).</summary>
    public static string Heal(string path, string dst, int search, double thr, int ramp, long jpgQuality)
    {
        string log = System.IO.Path.GetFileName(path);
        using (var src = new Bitmap(path))
        using (var b = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb))
        {
            using (Graphics g = Graphics.FromImage(b)) g.DrawImage(src, new Rectangle(0, 0, b.Width, b.Height));
            Px p = Load(b);
            for (int pass = 0; pass < 2; pass++)
            {
                bool vertical = pass == 0;
                string info;
                List<int> hits = Find(p, vertical, search, thr, out info);
                if (hits.Count == 0) { log += vertical ? "  cols: -" : "  rows: -"; continue; }
                // chỉ lấy cụm chứa chỗ chênh mạnh nhất (cho phép hở 2 điểm), bỏ chi tiết thật nằm lẻ gần đó
                double[] dd = Diffs(p, vertical);
                int best = hits[0];
                foreach (int h in hits) if (Ratio(dd, h) > Ratio(dd, best)) best = h;
                int lo = best, hi = best;
                bool grew = true;
                while (grew)
                {
                    grew = false;
                    foreach (int h in hits)
                    {
                        if (h < lo && lo - h <= 3) { lo = h; grew = true; }
                        if (h > hi && h - hi <= 3) { hi = h; grew = true; }
                    }
                }
                // chuyển u->u+1 hỏng: hai mép lành là lo-1 và hi+2 (bỏ thêm 1 điểm mỗi bên cho chắc)
                Fix(p, vertical, lo - 1, hi + 2, ramp, 18);
                log += (vertical ? "  cols" : "  rows") + info + " -> fixed " + (lo - 1) + ".." + (hi + 2);
            }
            Store(b, p);
            src.Dispose();
            Save(b, dst, jpgQuality);
        }
        return log;
    }

    static void Save(Bitmap b, string dst, long q)
    {
        if (dst.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) { b.Save(dst, ImageFormat.Png); return; }
        ImageCodecInfo jpg = null;
        foreach (ImageCodecInfo c in ImageCodecInfo.GetImageEncoders()) if (c.MimeType == "image/jpeg") jpg = c;
        var ep = new EncoderParameters(1);
        ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, q);
        b.Save(dst, jpg, ep);
    }
}
