using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FxArt;

/// <summary>
/// Mọi công việc làm ảnh cho game (trước đây là các script PowerShell trong Tools). Mở bằng menu Shadow Warrior > Art Tools.
/// Ảnh gốc / ảnh cũ để khôi phục vẫn nằm trong thư mục Tools (không đưa vào Assets để Unity khỏi phải nhập).
/// </summary>
public static class ArtJobs
{
    /// <summary>Thư mục project. Chỉ đổi khi chạy thử trên bản sao.</summary>
    public static string Root = Directory.GetCurrentDirectory();

    static string Res(string sub) { return Path.Combine(Root, "Assets/Resources/" + sub).Replace('/', '\\'); }
    static string Tools(string sub) { return Path.Combine(Root, "Tools/" + sub).Replace('/', '\\'); }
    static string Dir(string d) { Directory.CreateDirectory(d); return d; }
    static int I(double v) { return (int)Math.Round(v); }      // làm tròn giống script cũ

    /// <summary>Giữ bản cũ một lần duy nhất (lần chạy sau không đè lên bản gốc).</summary>
    static void Keep(string file, string backupDir)
    {
        string b = Path.Combine(Dir(backupDir), Path.GetFileName(file));
        if (File.Exists(file) && !File.Exists(b)) File.Copy(file, b);
    }

    static void SaveJpg(Bitmap b, string path, long quality)
    {
        ImageCodecInfo enc = ImageCodecInfo.GetImageEncoders().First(e => e.MimeType == "image/jpeg");
        var ep = new EncoderParameters(1);
        ep.Param[0] = new EncoderParameter(Encoder.Quality, quality);
        b.Save(path, enc, ep);
    }

    /// <summary>Cắt vùng (x, y, w, h) của ảnh thành PNG cùng kích thước.</summary>
    static void Crop(string src, string dst, int x, int y, int w, int h)
    {
        using (Image img = Image.FromFile(src))
        using (var b = new Bitmap(w, h))
        {
            using (Graphics g = Graphics.FromImage(b)) g.DrawImage(img, new Rectangle(0, 0, w, h), new Rectangle(x, y, w, h), GraphicsUnit.Pixel);
            b.Save(dst, ImageFormat.Png);
        }
    }

    /// <summary>Ảnh mới chưa có file .meta: chép cài đặt nhập ảnh từ một ảnh mẫu, đổi guid.</summary>
    static void EnsureMeta(string png, string template)
    {
        if (File.Exists(png + ".meta")) return;
        string t = File.ReadAllText(template);
        File.WriteAllText(png + ".meta", Regex.Replace(t, "guid: [0-9a-f]{32}", "guid: " + Guid.NewGuid().ToString("N")));
    }

    /// <summary>Số cố định suy từ tên (string.GetHashCode khác nhau giữa các bản .NET).</summary>
    static int Seed(string s)
    {
        int h = 17;
        foreach (char c in s) h = (h * 31 + c) & 0x7FFFFFFF;
        return h % 1000;
    }

    // ==================================================================== đang dùng
    public static string BossSheets(string preview)
    {
        if (string.IsNullOrEmpty(preview)) preview = Path.Combine(Path.GetTempPath(), "sw_boss_preview");
        Dir(preview);
        BossGen.Run(Res("Sheet"), preview);
        return "Done. Preview: " + preview;
    }

    /// <summary>chapter_N.png -> chapter_N_play.jpg (nền trong trận). Cột: soften, haze, topDark, botDark, sat, bright, dehaze, clarity, sharpen, vignette.</summary>
    public static string BakePlay(string outDir)
    {
        string bg = Res("Backgrounds");
        if (string.IsNullOrEmpty(outDir)) outDir = bg;
        Dir(outDir);
        float[][] p =
        {
            new[] { 0, 0, 0.3f, 0.25f, 1.12f, 1.0f, 0.85f, 0.55f, 0.45f, 0.14f },
            new[] { 0, 0, 0.3f, 0.25f, 1.12f, 1.0f, 0.85f, 0.55f, 0.45f, 0.14f },
            new[] { 0, 0, 0.28f, 0.22f, 1.08f, 1.06f, 0.6f, 0.5f, 0.4f, 0.12f },
            new[] { 0, 0, 0.28f, 0.22f, 1.05f, 1.07f, 0.55f, 0.5f, 0.4f, 0.12f },
            new[] { 0, 0, 0.28f, 0.22f, 1.05f, 1.04f, 0.7f, 0.5f, 0.4f, 0.12f },
        };
        var log = new List<string>();
        for (int n = 1; n <= 5; n++)
        {
            float[] a = p[n - 1];
            log.Add(BgBake.Bake(Path.Combine(bg, "chapter_" + n + ".png"), Path.Combine(outDir, "chapter_" + n + "_play.jpg"), a[0], a[1], a[2], a[3], a[4], a[5], a[6], a[7], a[8], a[9]));
        }
        return string.Join("\n", log);
    }

    class MenuBgJob { public string name, shot; public double y; public int w, h; }
    static readonly MenuBgJob[] MenuBgJobs =
    {
        new MenuBgJob { name = "tab_backpack",  shot = "bg1_0", y = 0.55, w = 1600, h = 900 },
        new MenuBgJob { name = "tab_gems",      shot = "bg1_1", y = 0.5,  w = 1600, h = 900 },
        new MenuBgJob { name = "tab_shop",      shot = "bg1_2", y = 0.5,  w = 1600, h = 900 },
        new MenuBgJob { name = "tab_spelltree", shot = "bg1_3", y = 0.45, w = 1600, h = 900 },
        new MenuBgJob { name = "tab_character", shot = "bg2_0", y = 0.5,  w = 1600, h = 900 },
        new MenuBgJob { name = "tab_levels",    shot = "bg2_1", y = 0.5,  w = 1600, h = 900 },
        new MenuBgJob { name = "panel_bg",      shot = "bg2_2", y = 0.5,  w = 1920, h = 1080 },
    };

    /// <summary>Nền các bảng menu từ ảnh Tools/FxArt/raw_v319. k = độ sáng, vig = tối dần ra mép.</summary>
    public static string MenuBackgrounds(double k, double vig, string only)
    {
        string bg = Res("Backgrounds"), raw = Tools("FxArt/raw_v319"), old = Tools("Backgrounds/before_v319");
        var log = new List<string>();
        foreach (MenuBgJob m in MenuBgJobs)
        {
            if (!string.IsNullOrEmpty(only) && !Regex.IsMatch(m.name, only, RegexOptions.IgnoreCase)) continue;
            string shot = Path.Combine(raw, m.shot + ".jpg");
            if (!File.Exists(shot)) { log.Add(m.name + " : no shot " + m.shot); continue; }
            string dst = Path.Combine(bg, m.name + ".jpg");
            Keep(dst, old);
            int sw = 796, sh = I(sw * 9 / 16.0), sy = I((531 - sh) * m.y) + 1;
            using (var o = new Bitmap(m.w, m.h, PixelFormat.Format32bppArgb))
            {
                using (Image img = Image.FromFile(shot))
                using (Graphics g = Graphics.FromImage(o))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(img, new Rectangle(0, 0, o.Width, o.Height), new Rectangle(2, sy, sw, sh), GraphicsUnit.Pixel);
                }
                MenuBg.Grade(o, k, vig);
                SaveJpg(o, dst, 92L);
            }
            log.Add(m.name + " <- " + m.shot);
        }
        return string.Join("\n", log);
    }

    /// <summary>Đồng bộ màu mọi ảnh hiệu ứng, luôn tính từ bản gốc trong Tools/FxArt/fx_before_v319h. Bỏ qua ảnh trắng dùng để nhuộm (p_*, slash_white).</summary>
    public static string HarmonizeFx(double sat, double mist, string only)
    {
        string fx = Res("FxArt"), bak = Dir(Tools("FxArt/fx_before_v319h"));
        int n = 0;
        foreach (string f in Directory.GetFiles(fx, "*.png"))
        {
            string name = Path.GetFileNameWithoutExtension(f);
            if (!string.IsNullOrEmpty(only) && !Regex.IsMatch(name, only, RegexOptions.IgnoreCase)) continue;
            if (name.StartsWith("p_", StringComparison.OrdinalIgnoreCase) || name == "slash_white") continue;
            Keep(f, bak);
            string b = Path.Combine(bak, Path.GetFileName(f));
            if (name == "fx_asura") FxGrade.Grade(b, f, 0.62f, 0.05f, 1.45f);      // hồn ma đỏ mờ sau lưng
            else FxGrade.Grade(b, f, (float)sat, (float)mist, 1f);
            n++;
        }
        return "graded " + n + " images (originals in " + bak + ")";
    }

    // tên, ảnh chụp, cách co (slice:L,B,R,T | fit | fill), hậu kỳ
    static readonly string[,] UiKitJobs =
    {
        { "bp_detail",      "kit1_0", "slice:40,40,40,40", "" },
        { "bp_frame_r",     "kit1_0", "slice:60,55,60,70", "" },
        { "bp_frame_l",     "kit1_0", "slice:70,60,70,75", "punch" },
        { "bp_slot0",       "kit1_1", "slice:44,44,44,44", "" },
        { "frame_large",    "kit1_1", "slice:120,120,120,120", "punch" },
        { "bp_cell0",       "kit1_2", "slice:34,34,34,34", "" },
        { "bp_cell1",       "kit1_2", "slice:34,34,34,34", "tint:4FC46A" },
        { "bp_cell2",       "kit1_2", "slice:34,34,34,34", "tint:3A8FE0" },
        { "bp_cell3",       "kit1_2", "slice:34,34,34,34", "tint:9A4FD8" },
        { "bp_cell4",       "kit1_2", "slice:34,34,34,34", "tint:E0A030" },
        { "frame_slot",     "kit1_2", "slice:52,52,52,52", "punch" },
        { "hud_slot",       "kit1_3", "fill", "punch:0.4" },
        { "bp_spellslot",   "kit1_3", "fill", "" },
        { "bp_btn_equip",   "kit2_0", "slice:36,0,36,0", "" },
        { "bp_btn_sell",    "kit2_1", "slice:36,0,36,0", "" },
        { "bp_tab_on",      "kit2_2", "slice:45,0,45,0", "" },
        { "bp_filt_on",     "kit2_2", "slice:26,0,26,0", "" },
        { "bp_tab_off",     "kit2_3", "slice:45,0,45,0", "" },
        { "bp_filt_off",    "kit2_3", "slice:26,0,26,0", "" },
        { "frame_btn",      "kit2_3", "slice:64,0,64,0", "punch" },
        { "frame_btn_fill", "kit2_3", "slice:64,0,64,0", "mask" },
        { "frame_tab",      "kit2_3", "fill", "punch" },
    };

    /// <summary>Bộ khung UI thép + đồng. punch = đục lòng trong suốt, mask = tô trắng giữ alpha, tint = nhuộm viền theo độ hiếm.</summary>
    public static string UiKit(string only)
    {
        string ui = Res("UI"), raw = Tools("FxArt/raw_v319"), old = Tools("FxArt/ui_before_v319"), tmp = Dir(Path.Combine(raw, "crop"));
        FxCut.KeyEdgeMode = 0;
        var log = new List<string>();
        for (int i = 0; i < UiKitJobs.GetLength(0); i++)
        {
            string name = UiKitJobs[i, 0], shot = UiKitJobs[i, 1], mode = UiKitJobs[i, 2], post = UiKitJobs[i, 3];
            if (!string.IsNullOrEmpty(only) && !Regex.IsMatch(name, only, RegexOptions.IgnoreCase)) continue;
            string dst = Path.Combine(ui, name + ".png");
            if (!File.Exists(dst)) { log.Add(name + " : no old image (skip)"); continue; }
            Keep(dst, old);
            int w, h;
            using (Image im0 = Image.FromFile(Path.Combine(old, name + ".png"))) { w = im0.Width; h = im0.Height; }
            string cp = Path.Combine(tmp, shot + ".png");
            if (!File.Exists(cp)) Crop(Path.Combine(raw, shot + ".jpg"), cp, 2, 2, 588, 588);
            string msg = FxCut.Key(cp, dst, false, w, h, mode);
            if (post.StartsWith("punch"))
            {
                double cy = post.Length > 6 ? double.Parse(post.Substring(6), CultureInfo.InvariantCulture) : 0.5;
                msg += " ; " + UiPost.Punch(dst, (float)cy, 1);
            }
            else if (post == "mask") { UiPost.Mask(dst); msg += " ; mask"; }
            else if (post.StartsWith("tint:")) { UiPost.Tint(dst, Convert.ToInt32(post.Substring(5), 16), 0.9f); msg += " ; " + post; }
            log.Add(name + " : " + msg);
        }
        return string.Join("\n", log);
    }

    // ==================================================================== từ ảnh mới
    /// <summary>Ảnh hiệu ứng nền đen trong thư mục raw -> PNG trong suốt ở Resources/FxArt.</summary>
    public static string CutFx(string raw)
    {
        string outDir = Dir(Res("FxArt"));
        var log = new List<string>();
        foreach (string f in Directory.GetFiles(raw, "*.*", SearchOption.AllDirectories))
        {
            string e = Path.GetExtension(f).ToLowerInvariant();
            if (e != ".jpg" && e != ".png") continue;
            log.Add(FxCut.Cut(f, 1, 1, new[] { Path.GetFileNameWithoutExtension(f) }, outDir, 512, 0.07f));
        }
        FxCut.Whiten(Path.Combine(outDir, "slash.png"), Path.Combine(outDir, "slash_white.png"));
        return string.Join("\n", log);
    }

    /// <summary>Tấm 2x2 icon trang bị (danh sách ở GearRoster) -> 4 icon.</summary>
    public static string GearSheet(int sheet, string jpg, int size)
    {
        string src = Dir(Tools("FxArt/gear_src")), keep = Path.Combine(src, "sheet_" + sheet.ToString("00") + ".jpg");
        if (string.IsNullOrEmpty(jpg)) jpg = keep;
        if (Path.GetFullPath(jpg) != Path.GetFullPath(keep)) File.Copy(jpg, keep, true);
        GearRoster.Sheet s = GearRoster.Sheets[sheet];
        bool m = s.bg == "m";
        FxCut.IconKeepAll = false;
        var log = new List<string>();
        string tmp = Path.Combine(Path.GetTempPath(), "sw_gear_q.png");
        using (Image img = Image.FromFile(keep))
        {
            int side = Math.Min(img.Width, img.Height), x0 = I((img.Width - side) / 2.0), y0 = I((img.Height - side) / 2.0), half = I(side / 2.0);
            for (int k = 0; k < 4; k++)
            {
                string id = s.ids[k];
                if (id.Length == 0) continue;
                int inset = I(half * 0.02), c = half - 2 * inset;      // bỏ 2% sát mép ô: tránh dính mẩu của món ở ô bên cạnh
                using (var q = new Bitmap(half, half))
                {
                    using (Graphics g = Graphics.FromImage(q))
                    {
                        g.Clear(m ? Color.FromArgb(255, 255, 0, 255) : Color.FromArgb(255, 0, 255, 0));
                        g.DrawImage(img, new Rectangle(inset, inset, c, c), new Rectangle(x0 + (k % 2) * half + inset, y0 + (k / 2) * half + inset, c, c), GraphicsUnit.Pixel);
                    }
                    q.Save(tmp, ImageFormat.Png);
                }
                string dst = Path.Combine(Res("Icons"), id + ".png");
                Keep(dst, Tools("FxArt/icons_old"));
                int glow = -1;
                if (id.StartsWith("iron_")) glow = 0xA8AEBE;
                else if (id.StartsWith("crimson_")) glow = 0xE03838;
                else if (id.StartsWith("nightfall_")) glow = 0x9A50FF;
                else if (id.StartsWith("sun_")) glow = 0xFFC040;
                else if (id.StartsWith("eclipse_")) glow = 0x30D8D0;
                else if (id.StartsWith("boss")) glow = 0xE04030;
                log.Add(id + " : " + FxCut.Icon(tmp, dst, m, size, glow));
            }
        }
        return string.Join("\n", log);
    }

    static IEnumerable<string[]> Lines(string text)
    {
        foreach (string l in text.Split('\n'))
        {
            string t = l.Trim();
            if (t.Length > 0) yield return t.Split('|').Select(x => x.Trim()).ToArray();
        }
    }
    static string At(string[] a, int i, string def) { return i < a.Length && a[i].Length > 0 ? a[i] : def; }

    /// <summary>Mỗi dòng: ảnh | ô 0-3 | tên icon | g hoặc m | ult (tuỳ chọn, thêm vòng vàng).</summary>
    public static string IconsFromShots(string jobs, int cell)
    {
        string ic = Res("Icons"), raw = Dir(Tools("FxArt/raw_v315"));
        FxCut.IconKeepAll = false;
        var log = new List<string>();
        foreach (string[] j in Lines(jobs))
        {
            int k = int.Parse(j[1]), crop = cell - 4;
            string name = j[2], rp = Path.Combine(raw, name + ".png"), dst = Path.Combine(ic, name + ".png"), r;
            bool magenta = At(j, 3, "g") == "m", ult = At(j, 4, "") == "ult";
            Crop(j[0], rp, (k % 2) * cell + 2, (k / 2) * cell + 2, crop, crop);
            if (ult)
            {
                string tmp = Path.Combine(raw, name + "_base.png");
                r = FxCut.Icon(rp, tmp, magenta, 256, -1);
                IconRemix.Make(tmp, dst, 0f, 0f, 1.05f, Color.FromArgb(190, 255, 220, 140), true, 3, Seed(name));
            }
            else r = FxCut.Icon(rp, dst, magenta, 256, -1);
            EnsureMeta(dst, Path.Combine(ic, "spell_heal.png.meta"));
            log.Add(name + " : " + r);
        }
        return string.Join("\n", log);
    }

    /// <summary>Lưới 3x2 (800x533) của một bộ đồ -> tối đa 6 icon. green = nền xanh lá, ngược lại nền hồng.</summary>
    public static string SetIcons(string shot, string names, bool green, bool keepAll)
    {
        string ic = Res("Icons"), raw = Dir(Tools("FxArt/raw_v319/icons"));
        FxCut.IconKeepAll = keepAll;
        string[] list = names.Split(new[] { ',', ' ', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        var outs = new List<string>();
        var log = new List<string>();
        double cw = 800 / 3.0, ch = 533 / 2.0;
        using (Image img = Image.FromFile(shot))
            for (int k = 0; k < list.Length; k++)
            {
                int x = I((k % 3) * cw) + 4, y = I((k / 3) * ch) + 4, s = I(Math.Min(cw, ch)) - 8;
                string rp = Path.Combine(raw, list[k] + ".png"), dst = Path.Combine(ic, list[k] + ".png");
                using (var b = new Bitmap(s, s))
                {
                    using (Graphics g = Graphics.FromImage(b))
                    {
                        g.Clear(green ? Color.FromArgb(255, 0, 255, 0) : Color.FromArgb(255, 255, 0, 255));
                        g.DrawImage(img, new Rectangle(0, 0, s, s), new Rectangle(x, y, s, s), GraphicsUnit.Pixel);
                    }
                    b.Save(rp, ImageFormat.Png);
                }
                log.Add(list[k] + " : " + FxCut.Icon(rp, dst, !green, 256, -1));
                EnsureMeta(dst, Path.Combine(ic, "nightfall_helm.png.meta"));
                outs.Add(dst);
            }
        FxCut.IconKeepAll = false;
        foreach (string p in outs) log.Add(Path.GetFileName(p) + ": " + IconFix.Run(p, false, 0.12));
        if (!green) foreach (string p in outs) log.Add(Path.GetFileName(p) + ": pink fixed " + PinkFix.Run(p) + " px");
        return string.Join("\n", log);
    }

    /// <summary>Hình hiệu ứng phép: ảnh raw_v319/tấm_0.jpg, tấm_1.jpg... (598 px góc trái trên). loose = tên phép cần giữ mọi mảnh rời.</summary>
    public static string SpellFx(string sheet, string names, bool magenta, string loose, int size)
    {
        string fx = Res("FxArt"), raw = Tools("FxArt/raw_v319"), tmp = Dir(Path.Combine(raw, "fxcrop"));
        string[] list = names.Split(','), keepLoose = (loose ?? "").Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var log = new List<string>();
        for (int k = 0; k < list.Length; k++)
        {
            string name = list[k].Trim();
            if (name.Length == 0) continue;
            string shot = Path.Combine(raw, sheet + "_" + k + ".jpg");
            if (!File.Exists(shot)) { log.Add(name + " : no shot " + shot); continue; }
            string cp = Path.Combine(tmp, name + ".png"), dst = Path.Combine(fx, name + ".png");
            Crop(shot, cp, 2, 2, 588, 588);
            FxCut.KeyEdgeMode = keepLoose.Contains(name) ? 2 : 3;
            string r = FxCut.Key(cp, dst, magenta, 0, size, "trim");
            int w;
            using (Image im = Image.FromFile(dst)) w = im.Width;
            if (w > 900) r = FxCut.Key(cp, dst, magenta, 0, I(size * 900.0 / w), "trim");      // quá rộng: co bề ngang về 900
            EnsureMeta(dst, Path.Combine(fx, "fx_waterlance.png.meta"));
            log.Add(name + " : " + r);
        }
        FxCut.KeyEdgeMode = 0;
        return string.Join("\n", log);
    }

    /// <summary>Mỗi dòng: ảnh | ô 0-3 | tên chân dung. Bóng đen trên nền xanh lá -> chân dung viền sáng.</summary>
    public static string PortraitsFromShots(string jobs, int cell, int size, int rim, int glow, int smooth)
    {
        string pdir = Res("Portraits"), raw = Dir(Tools("FxArt/raw_v315/portraits")), old = Tools("FxArt/portraits_before_v315");
        FxCut.KeyEdgeMode = 3;
        var log = new List<string>();
        foreach (string[] j in Lines(jobs))
        {
            int k = int.Parse(j[1]), c = cell - 14;
            string name = j[2], dst = Path.Combine(pdir, name + ".png"), rp = Path.Combine(raw, name + ".png"), keyed = Path.Combine(raw, name + "_keyed.png");
            Keep(dst, old);
            Crop(j[0], rp, (k % 2) * cell + 2, (k / 2) * cell + 2, c, c);
            FxCut.Key(rp, keyed, false, 0, size, "trim");
            log.Add(name + " : " + FxCut.Silhouette(keyed, dst, rim, glow, smooth));
        }
        FxCut.KeyEdgeMode = 0;
        return string.Join("\n", log);
    }

    /// <summary>Vá khe nứt bên trong chân dung bóng đen rồi dựng lại viền sáng.</summary>
    public static string FillPortraitHoles(string names, int r, int deep)
    {
        string outDir = Res("Portraits"), raw = Tools("FxArt/raw_v315/portraits"), old = Tools("FxArt/portraits_before_v319");
        var log = new List<string>();
        foreach (string n in names.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string patched = Path.Combine(raw, n + "_keyed_v319.png"), dst = Path.Combine(outDir, n + ".png");
            Keep(dst, old);
            string msg = CrackFill.Run(Path.Combine(raw, n + "_keyed.png"), patched, r, deep);
            log.Add(n + " : " + msg + " ; " + FxCut.Silhouette(patched, dst, 4, 12, 2));
        }
        return string.Join("\n", log);
    }

    /// <summary>Mỗi dòng: ảnh | ô 0-3 (hoặc -1 = cả khung) | tên mảnh | g hoặc m | fit, fill hoặc slice:L,B,R,T. Giữ đúng kích thước ảnh cũ.</summary>
    public static string UiFromShots(string jobs, int cell, int w0, int h0)
    {
        string ui = Res("UI"), raw = Dir(Tools("FxArt/raw_v315/ui")), old = Tools("FxArt/ui_before_v315");
        FxCut.KeyEdgeMode = 0;
        var log = new List<string>();
        foreach (string[] j in Lines(jobs))
        {
            int k = int.Parse(j[1]), w, h;
            string name = j[2], dst = Path.Combine(ui, name + ".png"), rp = Path.Combine(raw, name + ".png");
            if (!File.Exists(dst)) { log.Add(name + " : no old image (skip)"); continue; }
            Keep(dst, old);
            using (Image im0 = Image.FromFile(dst)) { w = im0.Width; h = im0.Height; }
            if (k >= 0) Crop(j[0], rp, (k % 2) * cell + 2, (k / 2) * cell + 2, cell - 4, cell - 4);
            else Crop(j[0], rp, 0, 0, w0, h0);
            log.Add(name + " : " + FxCut.Key(rp, dst, At(j, 3, "g") == "m", w, h, At(j, 4, "fit")));
        }
        return string.Join("\n", log);
    }

    /// <summary>Ghép ảnh chụp từng phần (lưới n x n). Mỗi dòng một ảnh.</summary>
    public static string Stitch(string tiles, int n, int tileW, int tileH, string outPng)
    {
        string[] t = tiles.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).Where(x => x.Length > 0).ToArray();
        using (var b = new Bitmap(tileW * n, tileH * n))
        {
            using (Graphics g = Graphics.FromImage(b))
                for (int i = 0; i < t.Length; i++)
                    using (Image im = Image.FromFile(t[i]))
                        g.DrawImage(im, new Rectangle((i % n) * tileW, (i / n) * tileH, tileW, tileH), new Rectangle(0, 0, tileW, tileH), GraphicsUnit.Pixel);
            b.Save(outPng, ImageFormat.Png);
        }
        return "stitched " + tileW * n + "x" + tileH * n + " -> " + outPng;
    }

    /// <summary>4 ảnh góc của một nền -> ghép, cắt đúng tỉ lệ ảnh cũ, phóng về kích thước ảnh cũ.</summary>
    public static string BackgroundFromTiles(string tiles, string name, double xBias, double yBias, int tileW, int tileH)
    {
        string[] t = tiles.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).Where(x => x.Length > 0).ToArray();
        if (t.Length != 4) return "Need 4 tiles, got " + t.Length;
        string dst = Path.Combine(Res("Backgrounds"), name), raw = Dir(Tools("Backgrounds/raw_v315"));
        Keep(dst, Tools("Backgrounds/before_v315"));
        int W, H;
        using (Image im0 = Image.FromFile(dst)) { W = im0.Width; H = im0.Height; }
        int BW = 2 * tileW, BH = 2 * tileH, cw, ch, cx = 0, cy = 0;
        using (var big = new Bitmap(BW, BH))
        using (var o = new Bitmap(W, H))
        {
            using (Graphics g = Graphics.FromImage(big))
                for (int i = 0; i < 4; i++)
                    using (Image im = Image.FromFile(t[i]))      // bỏ 3 px mép phải / dưới (viền tối của lớp phủ)
                        g.DrawImage(im, new Rectangle((i % 2) * tileW, (i / 2) * tileH, tileW, tileH), new Rectangle(0, 0, tileW - 3, tileH - 3), GraphicsUnit.Pixel);
            big.Save(Path.Combine(raw, Path.GetFileNameWithoutExtension(name) + "_full.png"), ImageFormat.Png);
            double ar = W / (double)H;
            if (BW / (double)BH > ar) { cw = I(BH * ar); ch = BH; cx = I((BW - cw) * xBias); }
            else { cw = BW; ch = I(BW / ar); cy = I((BH - ch) * yBias); }
            using (Graphics g = Graphics.FromImage(o))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(big, new Rectangle(0, 0, W, H), new Rectangle(cx, cy, cw, ch), GraphicsUnit.Pixel);
            }
            if (name.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)) SaveJpg(o, dst, 92L); else o.Save(dst, ImageFormat.Png);
        }
        // bản 3.19n: xoá luôn vệt nối giữa 4 ô (đường kẻ dọc / ngang giữa ảnh)
        string seam = SeamHeal.Heal(dst, dst, 12, 1.5, 40, 95L);
        return name + " : crop " + cw + "x" + ch + " @(" + cx + "," + cy + ") -> " + W + "x" + H + "\n" + seam;
    }

    /// <summary>Bản 3.19n: xoá vệt nối giữa ảnh ở các nền ghép từ 4 ô. Bản cũ giữ trong Tools/Backgrounds/before_v319n.
    /// Sửa chapter_N.png thì làm lại luôn chapter_N_play.jpg.</summary>
    public static string HealSeams(string names, double thr)
    {
        string bg = Res("Backgrounds"), old = Tools("Backgrounds/before_v319n");
        var log = new List<string>();
        bool chapters = false;
        foreach (string n in names.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).Where(x => x.Length > 0))
        {
            string f = Path.Combine(bg, n);
            if (!File.Exists(f)) { log.Add(n + " : missing"); continue; }
            Keep(f, old);
            log.Add(SeamHeal.Heal(f, f, 12, thr, 40, 95L));
            if (Regex.IsMatch(n, @"^chapter_\d\.png$")) chapters = true;
        }
        if (chapters) log.Add(BakePlay(""));
        return string.Join("\n", log);
    }

    public static string FixIcons(string paths, bool despill, double keep)
    {
        var log = new List<string>();
        foreach (string p in paths.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).Where(x => x.Length > 0))
            log.Add(Path.GetFileName(p) + ": " + IconFix.Run(Path.GetFullPath(p), despill, keep));
        return string.Join("\n", log);
    }

    // ==================================================================== cũ: ghi đè lên ảnh vẽ tay mới hơn
    /// <summary>Nền tab kiểu cũ = ảnh chương tối đi. Đã thay bằng MenuBackgrounds.</summary>
    public static string OldTabs(double k)
    {
        string bg = Res("Backgrounds"), old = Tools("Backgrounds/before_v315");
        string[,] map = { { "tab_backpack", "chapter_1.png" }, { "tab_gems", "chapter_2.png" }, { "tab_shop", "chapter_3.png" }, { "tab_spelltree", "chapter_4.png" }, { "tab_levels", "chapter_5.png" }, { "tab_character", "panel_bg.jpg" } };
        var log = new List<string>();
        for (int i = 0; i < map.GetLength(0); i++)
        {
            string dst = Path.Combine(bg, map[i, 0] + ".jpg");
            Keep(dst, old);
            float kk = map[i, 0] == "tab_character" ? 0.65f : (float)k;
            using (Image src = Image.FromFile(Path.Combine(bg, map[i, 1])))
            using (var o = new Bitmap(1600, 900))
            {
                using (Graphics g = Graphics.FromImage(o))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    var ia = new ImageAttributes();
                    ia.SetColorMatrix(new ColorMatrix { Matrix00 = kk, Matrix11 = kk, Matrix22 = kk, Matrix33 = 1f, Matrix44 = 1f });
                    g.DrawImage(src, new Rectangle(0, 0, 1600, 900), 0, 0, src.Width, src.Height, GraphicsUnit.Pixel, ia);
                }
                SaveJpg(o, dst, 90L);
            }
            log.Add(map[i, 0] + " <- " + map[i, 1] + " x" + kk);
        }
        return string.Join("\n", log);
    }

    static Color C(int a, int r, int g, int b) { return Color.FromArgb(a, r, g, b); }

    /// <summary>Icon huyền thoại đổi màu từ icon khác (bản cũ, đã thay bằng icon vẽ ChatGPT).</summary>
    public static string OldLegendaryIcons()
    {
        string ic = Res("Icons");
        Color frost = C(200, 120, 220, 255), thunder = C(210, 140, 190, 255), venom = C(200, 110, 230, 90), phantom = C(200, 170, 120, 255);
        Color berserk = C(210, 255, 70, 50), guard = C(210, 255, 200, 90), arcane = C(200, 120, 140, 255);
        // id, icon gốc, hue, hueMix, satBoost, quầng sáng, số tia
        object[][] list =
        {
            new object[] { "lg_frostfang", "nightfall_sword", 195f, 0.85f, 1.1f, frost, 1 },
            new object[] { "lg_raijin", "eclipse_sword", 210f, 0.7f, 1.2f, thunder, 3 },
            new object[] { "lg_vipertwins", "crimson_dagger", 110f, 0.9f, 1.2f, venom, 1 },
            new object[] { "lg_ghostwhisper", "eclipse_dagger", 270f, 0.8f, 1.1f, phantom, 3 },
            new object[] { "lg_thunderspire", "sun_spear", 215f, 0.75f, 1.2f, thunder, 2 },
            new object[] { "lg_serpentspear", "eclipse_spear", 115f, 0.85f, 1.2f, venom, 3 },
            new object[] { "lg_onicleaver", "sun_greatsword", 5f, 0.9f, 1.25f, berserk, 2 },
            new object[] { "lg_mountain", "eclipse_greatsword", 42f, 0.8f, 1.1f, guard, 3 },
            new object[] { "lg_sagestaff", "nightfall_staff", 230f, 0.8f, 1.15f, arcane, 1 },
            new object[] { "lg_stormstaff", "eclipse_staff", 205f, 0.75f, 1.2f, thunder, 3 },
            new object[] { "lg_serpentchain", "sun_kusarigama", 112f, 0.85f, 1.2f, venom, 2 },
            new object[] { "lg_specterchain", "eclipse_kusarigama", 275f, 0.8f, 1.1f, phantom, 3 },
            new object[] { "lg_tigerclaws", "crimson_gloves", 25f, 0.8f, 1.2f, berserk, 1 },
            new object[] { "lg_frostknuckles", "eclipse_gloves", 192f, 0.85f, 1.1f, frost, 3 },
            new object[] { "lg_dragonhelm", "sun_helm", 140f, 0.85f, 1.2f, C(200, 90, 230, 120), 2 },
            new object[] { "lg_kitsunemask", "eclipse_helm", 330f, 0.8f, 1.15f, C(200, 255, 140, 220), 3 },
            new object[] { "lg_roninhaori", "crimson_armor", 350f, 0.6f, 1.2f, C(200, 255, 80, 80), 1 },
            new object[] { "lg_shogunplate", "eclipse_armor", 45f, 0.8f, 1.15f, C(210, 255, 200, 90), 3 },
            new object[] { "lg_windhakama", "nightfall_legs", 165f, 0.85f, 1.15f, C(200, 120, 240, 210), 2 },
            new object[] { "lg_bloodgreaves", "eclipse_legs", 355f, 0.85f, 1.25f, C(210, 255, 50, 50), 3 },
            new object[] { "lg_shadowtabi", "nightfall_boots", 265f, 0.8f, 1.15f, C(200, 160, 110, 255), 1 },
            new object[] { "lg_celestial", "eclipse_boots", 50f, 0.85f, 1.15f, C(210, 255, 240, 160), 3 },
        };
        int seed = 1;
        foreach (object[] e in list)
            IconRemix.Make(Path.Combine(ic, e[1] + ".png"), Path.Combine(ic, e[0] + ".png"), (float)e[2], (float)e[3], (float)e[4], (Color)e[5], false, (int)e[6], seed++);
        return "made " + list.Length + " icons";
    }

    /// <summary>Icon nguyên tố + combo ghép từ icon khác (bản cũ, đã thay bằng icon vẽ ChatGPT).</summary>
    public static string OldComboIcons()
    {
        string ic = Res("Icons");
        Func<string, string> p = n => Path.Combine(ic, n + ".png");
        Action<string, string, int, int, int> el = (id, src, r, g, b) => IconRemix.Split(p(src), null, p("elem_" + id), C(255, r, g, b));
        el("lightning", "spell_stunbolt", 150, 205, 255);
        el("fire", "spell_flamenova", 255, 130, 50);
        el("ice", "spell_frostzone", 180, 240, 255);
        el("shadow", "spell_shadowstep", 175, 115, 255);
        el("holy", "spell_radiantburst", 255, 230, 140);
        el("force", "spell_quake", 220, 180, 120);
        Action<string, string, string, int, int, int> cb = (id, a, b2, r, g, b) => IconRemix.Split(p("elem_" + a), p("elem_" + b2), p("combo_" + id), C(255, r, g, b));
        cb("steamburst", "ice", "fire", 240, 240, 255);
        cb("thermalshock", "fire", "ice", 255, 175, 150);
        cb("shatter", "ice", "lightning", 190, 240, 255);
        cb("overload", "fire", "lightning", 255, 160, 80);
        cb("firestorm", "force", "fire", 255, 115, 40);
        cb("conduction", "force", "lightning", 165, 215, 255);
        cb("glaciercrush", "ice", "force", 150, 215, 255);
        cb("eclipse", "shadow", "holy", 255, 215, 100);
        cb("twilight", "holy", "shadow", 205, 150, 255);
        cb("nightchain", "shadow", "shadow", 155, 100, 255);
        IconRemix.Split(p("spell_thousandcuts"), null, p("combo_execution"), C(255, 255, 75, 60));
        IconRemix.Split(p("spell_atkbuff"), null, p("combo_empower"), C(255, 255, 190, 75));
        IconRemix.Split(p("spell_manasurge"), null, p("combo_resonance"), C(255, 230, 230, 230));
        return "ok";
    }
}
