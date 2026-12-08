// Các bước xử lý ảnh nhỏ. ArtJobs.cs gọi tới.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

// ---- từ Backgrounds/menu_bg_v319.ps1
public static class MenuBg {
  public static void Grade(Bitmap b, double k, double vig) {
    int w = b.Width, h = b.Height;
    var d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
    int[] px = new int[w * h]; System.Runtime.InteropServices.Marshal.Copy(d.Scan0, px, 0, px.Length);
    for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) {
      double dx = (x - w * 0.5) / (w * 0.5), dy = (y - h * 0.5) / (h * 0.5);
      double r2 = Math.Min(1.0, (dx * dx * 0.8 + dy * dy) / 1.25);
      double m = k * (1.0 - vig * r2 * r2);
      int c = px[y * w + x];
      int rr = (int)Math.Min(255, ((c >> 16) & 255) * m), gg = (int)Math.Min(255, ((c >> 8) & 255) * m), bb = (int)Math.Min(255, (c & 255) * m);
      px[y * w + x] = unchecked((int)0xFF000000) | (rr << 16) | (gg << 8) | bb;
    }
    System.Runtime.InteropServices.Marshal.Copy(px, 0, d.Scan0, px.Length); b.UnlockBits(d);
  }
}

// ---- từ FxArt/fillholes.ps1
public static class CrackFill {
  public static string Run(string path, string dst, int r, int deep) {
    Bitmap b0 = new Bitmap(path); int w = b0.Width, h = b0.Height;
    Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
    using (Graphics g = Graphics.FromImage(b)) g.DrawImage(b0, 0, 0, w, h);
    b0.Dispose();
    BitmapData d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
    int[] px = new int[w * h]; System.Runtime.InteropServices.Marshal.Copy(d.Scan0, px, 0, px.Length);
    bool[] m = new bool[w * h];
    for (int i = 0; i < px.Length; i++) m[i] = ((px[i] >> 24) & 255) > 80;
    bool[] closed = Morph(Morph(m, w, h, r, true), w, h, r, false);
    bool[] inner = Morph(closed, w, h, deep, false);
    int filled = 0;
    for (int i = 0; i < px.Length; i++) if (inner[i] && !m[i]) { px[i] = unchecked((int)0xFF000000); filled++; }
    System.Runtime.InteropServices.Marshal.Copy(px, 0, d.Scan0, px.Length); b.UnlockBits(d);
    b.Save(dst, ImageFormat.Png); b.Dispose();
    return filled + " px filled";
  }
  // dilate = true: thành thân nếu có thân trong đĩa bán kính r; false (co): giữ nếu cả đĩa là thân
  static bool[] Morph(bool[] m, int w, int h, int r, bool dilate) {
    bool[] o = new bool[w * h];
    for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) {
      bool res = !dilate, stop = false;
      for (int dy = -r; dy <= r && !stop; dy++) for (int dx = -r; dx <= r; dx++) {
        if (dx * dx + dy * dy > r * r) continue;
        int xx = x + dx, yy = y + dy;
        bool v = (xx < 0 || yy < 0 || xx >= w || yy >= h) ? false : m[yy * w + xx];
        if (dilate && v) { res = true; stop = true; break; }
        if (!dilate && !v) { res = false; stop = true; break; }
      }
      o[y * w + x] = res;
    }
    return o;
  }
}

// ---- từ FxArt/fx_harmonize_v319.ps1
public static class FxGrade {
  static int[] Load(string p, out int w, out int h) {
    using (var b0 = new Bitmap(p)) { w = b0.Width; h = b0.Height;
      using (var b = new Bitmap(w, h, PixelFormat.Format32bppArgb)) { using (var g = Graphics.FromImage(b)) g.DrawImage(b0, 0, 0, w, h);
        var d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        int[] px = new int[w * h]; System.Runtime.InteropServices.Marshal.Copy(d.Scan0, px, 0, px.Length); b.UnlockBits(d); return px; } }
  }
  static void Save(string p, int[] px, int w, int h) {
    using (var b = new Bitmap(w, h, PixelFormat.Format32bppArgb)) {
      var d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
      System.Runtime.InteropServices.Marshal.Copy(px, 0, d.Scan0, px.Length); b.UnlockBits(d); b.Save(p, ImageFormat.Png); }
  }
  static float C(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }
  public static void Grade(string src, string dst, float sat, float mist, float alphaMul) {
    int w, h; int[] px = Load(src, out w, out h);
    const float mr = 0.86f, mg = 0.89f, mb = 0.92f;      // màu sương của sân đấu
    for (int i = 0; i < px.Length; i++) {
      int c = px[i]; int a = (c >> 24) & 255; if (a == 0) continue;
      float r = ((c >> 16) & 255) / 255f, g = ((c >> 8) & 255) / 255f, b = (c & 255) / 255f;
      float l = 0.3f * r + 0.59f * g + 0.11f * b;
      r = l + (r - l) * sat; g = l + (g - l) * sat; b = l + (b - l) * sat;
      float mx = Math.Max(r, Math.Max(g, b));
      if (mx > 0.82f) { float k = (0.82f + (mx - 0.82f) * 0.5f) / mx; r *= k; g *= k; b *= k; }
      r += (mr - r) * mist; g += (mg - g) * mist; b += (mb - b) * mist;
      float na = Math.Min(255f, a * (0.4f + 0.6f * C(l * 1.3f)) * alphaMul);
      px[i] = ((int)na << 24) | ((int)(C(r) * 255) << 16) | ((int)(C(g) * 255) << 8) | (int)(C(b) * 255);
    }
    Save(dst, px, w, h);
  }
  /// ảnh đã qua FxCut.Silhouette (thân đen, viền + quầng trắng): độ sáng 0 -> màu thân, 1 -> màu viền; thân trong suốt bớt (bodyA)
  public static void Recolor(string p, Color body, Color rim, float bodyA) {
    int w, h; int[] px = Load(p, out w, out h);
    for (int i = 0; i < px.Length; i++) {
      int c = px[i]; int a = (c >> 24) & 255; if (a == 0) continue;
      float l = (((c >> 16) & 255) + ((c >> 8) & 255) + (c & 255)) / 765f;
      float r = body.R + (rim.R - body.R) * l, g = body.G + (rim.G - body.G) * l, b = body.B + (rim.B - body.B) * l;
      float na = a * (bodyA + (1f - bodyA) * l);
      px[i] = ((int)na << 24) | ((int)r << 16) | ((int)g << 8) | (int)b;
    }
    Save(p, px, w, h);
  }
}

// ---- từ FxArt/iconfix.ps1
public static class IconFix {
  public static string Run(string path, bool despill, double keep) {
    Bitmap src; using (var f = new Bitmap(path)) src = new Bitmap(f);
    int w = src.Width, h = src.Height;
    var d = src.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
    var px = new byte[d.Stride * h]; System.Runtime.InteropServices.Marshal.Copy(d.Scan0, px, 0, px.Length);
    var lab = new int[w * h]; var sizes = new List<int>(); sizes.Add(0); var edge = new List<bool>(); edge.Add(false);
    var q = new Queue<int>();
    for (int i = 0; i < w * h; i++) {
      if (lab[i] != 0 || px[(i / w) * d.Stride + (i % w) * 4 + 3] < 24) continue;
      int id = sizes.Count, n = 0; bool touch = false; lab[i] = id; q.Enqueue(i);
      while (q.Count > 0) {
        int c = q.Dequeue(); n++; int cx = c % w, cy = c / w; if (cx <= 1 || cy <= 1 || cx >= w - 2 || cy >= h - 2) touch = true;
        for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) {
          int nx = cx + dx, ny = cy + dy; if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
          int j = ny * w + nx; if (lab[j] != 0 || px[ny * d.Stride + nx * 4 + 3] < 24) continue;
          lab[j] = id; q.Enqueue(j);
        }
      }
      sizes.Add(n); edge.Add(touch);
    }
    int big = 0; for (int k = 1; k < sizes.Count; k++) big = Math.Max(big, sizes[k]);
    int dropped = 0, tinted = 0;
    for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) {
      int o = y * d.Stride + x * 4; int id = lab[y * w + x];
      if (px[o + 3] == 0) continue;
      // pixel mờ không thuộc khối nào (alpha < 24) cạnh khối bị bỏ: giữ theo khối gần nhất -> đơn giản: chỉ xoá khối nhỏ
      if (id > 0 && (sizes[id] < big * keep || (edge[id] && sizes[id] < big * 0.4))) { px[o + 3] = 0; dropped++; continue; }
      if (despill) {
        int b = px[o], g = px[o + 1], r = px[o + 2];
        if (r > g + 12 && b > g) { px[o + 2] = (byte)(g * 0.65); tinted++; }
      }
    }
    // pixel alpha thấp (<24) nằm xa khối chính: làm mờ hẳn để không còn bụi
    System.Runtime.InteropServices.Marshal.Copy(px, 0, d.Scan0, px.Length); src.UnlockBits(d);
    src.Save(path, ImageFormat.Png); src.Dispose();
    return string.Format("blobs {0}, dropped {1}px, despilled {2}px", sizes.Count - 1, dropped, tinted);
  }
}

// ---- từ FxArt/set_icons_v319.ps1
public static class PinkFix {
  public static int Run(string path) {
    Bitmap b; using (var f = new Bitmap(path)) b = new Bitmap(f);
    var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
    int[] px = new int[b.Width * b.Height]; System.Runtime.InteropServices.Marshal.Copy(d.Scan0, px, 0, px.Length);
    int n = 0;
    for (int i = 0; i < px.Length; i++) {
      int c = px[i]; int a = (c >> 24) & 255; if (a == 0) continue;
      int r = (c >> 16) & 255, g = (c >> 8) & 255, bl = c & 255;
      int m = Math.Min(r, bl);
      if (m > g + 6) { int ex = (m - g) * 3 / 4; r -= ex; bl -= ex; n++; px[i] = (a << 24) | (r << 16) | (g << 8) | bl; }
    }
    System.Runtime.InteropServices.Marshal.Copy(px, 0, d.Scan0, px.Length); b.UnlockBits(d); b.Save(path, ImageFormat.Png); b.Dispose();
    return n;
  }
}

// ---- từ FxArt/mono.ps1
public static class FxMono {
  public static string Run(string src, string dst, string mode, int size, double floor, double fill) {
    using (var b = new Bitmap(src)) {
      int w = b.Width, h = b.Height;
      var a = new byte[w * h];
      var d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
      var px = new byte[d.Stride * h]; System.Runtime.InteropServices.Marshal.Copy(d.Scan0, px, 0, px.Length); b.UnlockBits(d);
      int minX = w, minY = h, maxX = -1, maxY = -1;
      for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) {
        int i = y * d.Stride + x * 3;
        double l = Math.Max(px[i], Math.Max(px[i + 1], px[i + 2])) / 255.0;
        l = Math.Max(0, (l - floor) / (1 - floor));
        byte v = (byte)Math.Round(Math.Min(1, l) * 255);
        a[y * w + x] = v;
        if (v > 70) { if (x < minX) minX = x; if (y < minY) minY = y; if (x > maxX) maxX = x; if (y > maxY) maxY = y; }
      }
      if (maxX < 0) return "empty";
      int pad = 14; minX = Math.Max(0, minX - pad); minY = Math.Max(0, minY - pad); maxX = Math.Min(w - 1, maxX + pad); maxY = Math.Min(h - 1, maxY + pad);
      int cw = maxX - minX + 1, ch = maxY - minY + 1;
      using (var crop = new Bitmap(cw, ch, PixelFormat.Format32bppArgb)) {
        var cd = crop.LockBits(new Rectangle(0, 0, cw, ch), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        var cp = new byte[cd.Stride * ch];
        for (int y = 0; y < ch; y++) for (int x = 0; x < cw; x++) {
          int o = y * cd.Stride + x * 4; byte v = a[(y + minY) * w + (x + minX)];
          cp[o] = 255; cp[o + 1] = 255; cp[o + 2] = 255; cp[o + 3] = v;
        }
        System.Runtime.InteropServices.Marshal.Copy(cp, 0, cd.Scan0, cp.Length); crop.UnlockBits(cd);
        int ow, oh; double s;
        if (mode == "trim") { s = Math.Min(1.0, (double)size / Math.Max(cw, ch)); ow = (int)Math.Round(cw * s); oh = (int)Math.Round(ch * s); }
        else {
          ow = oh = size;
          if (mode == "wide") s = size * fill / cw;
          else if (mode == "tall") s = size * fill / ch;
          else s = size * fill / Math.Max(cw, ch);
        }
        using (var o = new Bitmap(ow, oh, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(o)) {
          g.Clear(Color.Transparent); g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.CompositingMode = CompositingMode.SourceCopy;
          float dw = (float)(cw * s), dh = (float)(ch * s);
          g.DrawImage(crop, new RectangleF((ow - dw) / 2f, (oh - dh) / 2f, dw, dh));
          o.Save(dst, ImageFormat.Png);
        }
        return string.Format("{0}x{1} (content {2}x{3})", ow, oh, cw, ch);
      }
    }
  }
}

// ---- từ FxArt/split_rows.ps1
public static class RowSplit {
  static bool Bg(byte b, byte g, byte r) { return g > 150 && r < 140 && b < 140 && g > r + 60 && g > b + 60; }
  public static string[] Run(string src, string prefix, int gap, int minH) {
    var res = new List<string>();
    using (var bmp = new Bitmap(src)) {
      int w = bmp.Width, h = bmp.Height;
      var d = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
      var px = new byte[d.Stride * h]; System.Runtime.InteropServices.Marshal.Copy(d.Scan0, px, 0, px.Length); bmp.UnlockBits(d);
      var rowHas = new int[h]; var x0 = new int[h]; var x1 = new int[h];
      for (int y = 0; y < h; y++) { x0[y] = w; x1[y] = -1; for (int x = 0; x < w; x++) { int i = y * d.Stride + x * 3; if (!Bg(px[i], px[i + 1], px[i + 2])) { rowHas[y]++; if (x < x0[y]) x0[y] = x; if (x > x1[y]) x1[y] = x; } } }
      int yStart = -1, empty = 0, k = 0;
      for (int y = 0; y <= h; y++) {
        bool has = y < h && rowHas[y] > 3;
        if (has) { if (yStart < 0) yStart = y; empty = 0; }
        else if (yStart >= 0) { empty++; if (empty >= gap || y == h) { int yEnd = y - empty; if (yEnd - yStart + 1 >= minH) {
              int bx0 = w, bx1 = -1; for (int yy = yStart; yy <= yEnd; yy++) { bx0 = Math.Min(bx0, x0[yy]); bx1 = Math.Max(bx1, x1[yy]); }
              int pad = 6; var r = Rectangle.FromLTRB(Math.Max(0, bx0 - pad), Math.Max(0, yStart - pad), Math.Min(w, bx1 + pad + 1), Math.Min(h, yEnd + pad + 1));
              using (var c = bmp.Clone(r, PixelFormat.Format24bppRgb)) { string p = prefix + "_" + k + ".png"; c.Save(p, ImageFormat.Png); res.Add(p + " " + r.Width + "x" + r.Height + " @y" + r.Top); k++; } }
            yStart = -1; empty = 0; } }
      }
    }
    return res.ToArray();
  }
}

// ---- từ FxArt/ui_kit_v319.ps1
public static class UiPost {
  static int[] Load(string p, out int w, out int h) {
    using (var b0 = new Bitmap(p)) { w = b0.Width; h = b0.Height;
      using (var b = new Bitmap(w, h, PixelFormat.Format32bppArgb)) { using (var g = Graphics.FromImage(b)) g.DrawImage(b0, 0, 0, w, h);
        var d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        int[] px = new int[w * h]; System.Runtime.InteropServices.Marshal.Copy(d.Scan0, px, 0, px.Length); b.UnlockBits(d); return px; } }
  }
  static void Save(string p, int[] px, int w, int h) {
    using (var b = new Bitmap(w, h, PixelFormat.Format32bppArgb)) {
      var d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
      System.Runtime.InteropServices.Marshal.Copy(px, 0, d.Scan0, px.Length); b.UnlockBits(d); b.Save(p, ImageFormat.Png); }
  }
  static float Luma(int c) { return 0.3f * ((c >> 16) & 255) + 0.59f * ((c >> 8) & 255) + 0.11f * (c & 255); }
  // dò từ tâm ra 4 phía tới vạch sáng đầu tiên (chỉ đồng / thép), đục trong suốt phần lòng bên trong (mép mềm 2 px)
  public static string Punch(string p, float cy, int margin) {
    int w, h; int[] px = Load(p, out w, out h);
    int x0 = w / 2, y0 = (int)(h * cy);
    int L = x0, R = x0, T = y0, B = y0;
    while (L > 0 && Luma(px[y0 * w + L]) < 95) L--;
    while (R < w - 1 && Luma(px[y0 * w + R]) < 95) R++;
    while (T > 0 && Luma(px[T * w + x0]) < 95) T--;
    while (B < h - 1 && Luma(px[B * w + x0]) < 95) B++;
    L += margin; R -= margin; T += margin; B -= margin;
    for (int y = T; y <= B; y++) for (int x = L; x <= R; x++) {
      int e = Math.Min(Math.Min(x - L, R - x), Math.Min(y - T, B - y));
      float k = e >= 2 ? 0f : (e == 1 ? 0.35f : 0.7f);
      int c = px[y * w + x]; int a = (c >> 24) & 255; a = (int)(a * k);
      px[y * w + x] = (a << 24) | (c & 0xFFFFFF);
    }
    Save(p, px, w, h);
    return "punch L" + L + " R" + R + " T" + T + " B" + B + " (" + w + "x" + h + ")";
  }
  public static void Mask(string p) {
    int w, h; int[] px = Load(p, out w, out h);
    for (int i = 0; i < px.Length; i++) { int a = (px[i] >> 24) & 255; px[i] = (a << 24) | 0xFFFFFF; }
    Save(p, px, w, h);
  }
  // viền thép (ít màu, sáng) nhuộm sang màu độ hiếm; lòng tối giữ nguyên
  public static void Tint(string p, int rgb, float amt) {
    int w, h; int[] px = Load(p, out w, out h);
    float tr = ((rgb >> 16) & 255) / 255f, tg = ((rgb >> 8) & 255) / 255f, tb = (rgb & 255) / 255f;
    for (int i = 0; i < px.Length; i++) {
      int c = px[i]; int a = (c >> 24) & 255; if (a == 0) continue;
      float r = ((c >> 16) & 255) / 255f, g = ((c >> 8) & 255) / 255f, b = (c & 255) / 255f;
      float l = 0.3f * r + 0.59f * g + 0.11f * b;
      float k = Math.Max(0f, Math.Min(1f, (l - 0.22f) / 0.25f)) * amt;
      float nr = l * tr * 1.7f, ng = l * tg * 1.7f, nb = l * tb * 1.7f;
      r = r + (Math.Min(1f, nr) - r) * k; g = g + (Math.Min(1f, ng) - g) * k; b = b + (Math.Min(1f, nb) - b) * k;
      px[i] = (a << 24) | ((int)(r * 255) << 16) | ((int)(g * 255) << 8) | (int)(b * 255);
    }
    Save(p, px, w, h);
  }
}

// ---- từ PlayTest/fxcover.ps1
public static class FxCover {
  static Bitmap Small(string path) {
    using (var src = new Bitmap(path)) {
      var b = new Bitmap(320, 180, PixelFormat.Format24bppRgb);
      using (var g = Graphics.FromImage(b)) { g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear; g.DrawImage(src, 0, 0, 320, 180); }
      return b;
    }
  }
  static byte[] Bytes(Bitmap b) {
    var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
    var a = new byte[d.Stride * b.Height]; System.Runtime.InteropServices.Marshal.Copy(d.Scan0, a, 0, a.Length); b.UnlockBits(d); return a;
  }
  // trả về [sân %, đối thủ %, nhân vật %]
  public static double[] Measure(string basePath, string fxPath) {
    var b0 = Small(basePath); var b1 = Small(fxPath);
    byte[] p0 = Bytes(b0), p1 = Bytes(b1); int stride = p0.Length / 180;
    int arena = 0, arenaN = 0, foe = 0, foeN = 0, hero = 0, heroN = 0;
    for (int y = 0; y < 180; y++) for (int x = 0; x < 320; x++) {
      bool hud = y < 24 || (x > 240 && y > 150);
      int i = y * stride + x * 3;
      int d = Math.Abs(p0[i] - p1[i]) + Math.Abs(p0[i+1] - p1[i+1]) + Math.Abs(p0[i+2] - p1[i+2]);
      bool ch = d > 75;
      if (!hud) { arenaN++; if (ch) arena++; }
      if (x >= 128 && x <= 182 && y >= 112 && y <= 168) { foeN++; if (ch) foe++; }      // đối thủ (Place -2.5, 2.4)
      if (x >= 84 && x <= 116 && y >= 118 && y <= 168) { heroN++; if (ch) hero++; }     // nhân vật
    }
    b0.Dispose(); b1.Dispose();
    return new double[] { 100.0 * arena / arenaN, 100.0 * foe / foeN, 100.0 * hero / heroN };
  }
}
