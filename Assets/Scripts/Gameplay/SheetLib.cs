using System.Collections.Generic;
using UnityEngine;

namespace ShadowWarrior
{
    public static class SheetLib
    {
        static Dictionary<string, Sprite[]> anims;                 // các bộ đã nạp (nạp khi dùng lần đầu)
        struct Meta { public int n, w, h; public float py, ppu; }
        static Dictionary<string, Meta> metas;
        static readonly Dictionary<Sprite[], int[]> tops = new Dictionary<Sprite[], int[]>();
        static readonly Dictionary<Sprite[], float> playerScale = new Dictionary<Sprite[], float>();

        /// <summary>
        /// Hệ số phóng để nhân vật cầm mọi loại vũ khí cao bằng nhau (lấy bộ Kiếm làm chuẩn).
        /// Các bộ ảnh được vẽ ở cỡ người khác nhau: Staff/Kusarigama/Gloves nhỏ hơn ~16%, Dagger to hơn ~10%.
        /// </summary>
        public static float PlayerScale(Sprite[] frames)
        {
            float k;
            return frames != null && playerScale.TryGetValue(frames, out k) ? k : 1f;
        }

        static float ScaleFor(string name)
        {
            if (name.StartsWith("SWORD_")) return 1f;
            if (name.StartsWith("DAGGER_") || name == "IDLE_dagger") return 0.91f;
            if (name.StartsWith("SPEAR_") || name == "IDLE_spear") return 0.98f;
            if (name.StartsWith("GREATSWORD_") || name == "IDLE_greatsword") return 1f;
            if (name.StartsWith("STAFF_") || name.StartsWith("KUSARIGAMA_") || name.StartsWith("GLOVES_")) return 1.19f;
            if (name.StartsWith("IDLE_")) return 0.93f;
            return 0.935f;     // bộ ảnh chung (nhảy, đỡ, chiêu...)
        }
        static bool tried;

        /// <summary>Trả về đỉnh (pixel cao nhất có hình) thấp nhất trong các khung; idx = khung đó. -1 nếu không có dữ liệu.</summary>
        public static int LowestFrame(Sprite[] frames, out int idx)
        {
            idx = 0;
            int[] t;
            if (frames == null || !tops.TryGetValue(frames, out t) || t.Length == 0) return -1;
            int best = int.MaxValue;
            for (int i = 0; i < t.Length; i++)
                if (t[i] >= 0 && t[i] < best) { best = t[i]; idx = i; }
            return best == int.MaxValue ? -1 : best;
        }

        // đầu vũ khí của từng khung (điểm cao nhất + điểm xa nhất phía trước), đơn vị local của sprite (gốc = pivot)
        static readonly Dictionary<Sprite[], Vector4[]> tips = new Dictionary<Sprite[], Vector4[]>();

        /// <summary>Điểm cao nhất (top) và điểm xa nhất về phía mặt (front) có hình trong khung idx. false = không có dữ liệu.</summary>
        public static bool Tips(Sprite[] frames, int idx, out Vector2 top, out Vector2 front)
        {
            top = front = Vector2.zero;
            Vector4[] t;
            if (frames == null || !tips.TryGetValue(frames, out t) || idx < 0 || idx >= t.Length) return false;
            top = new Vector2(t[idx].x, t[idx].y); front = new Vector2(t[idx].z, t[idx].w);
            return true;
        }

        static Vector4[] ComputeTips(byte[] bytes, int n, int w, int h, float py, float ppu)
        {
            var r = new Vector4[n];
            int stride = w * n;
            for (int k = 0; k < n; k++)
            {
                int tx = w / 2, ty = 0, fx = 0, fy = h / 2;
                bool gotTop = false;
                for (int y = h - 1; y >= 0; y--)
                {
                    int row = y * stride + k * w;
                    for (int x = 0; x < w; x++)
                    {
                        if (bytes[row + x] <= 90) continue;
                        if (!gotTop) { gotTop = true; tx = x; ty = y; }
                        if (x > fx) { fx = x; fy = y; }
                    }
                }
                r[k] = new Vector4((tx + 0.5f - w * 0.5f) / ppu, (ty + 0.5f - h * py) / ppu, (fx + 0.5f - w * 0.5f) / ppu, (fy + 0.5f - h * py) / ppu);
            }
            return r;
        }

        static int[] ComputeTops(byte[] bytes, int n, int w, int h)
        {
            var r = new int[n];
            int stride = w * n;
            for (int k = 0; k < n; k++)
            {
                r[k] = -1;
                for (int y = h - 1; y >= 0 && r[k] < 0; y--)
                {
                    int row = y * stride + k * w;
                    for (int x = 0; x < w; x++)
                        if (bytes[row + x] > 90) { r[k] = y; break; }
                }
            }
            return r;
        }

        public static bool Ready()
        {
            Load();
            return metas != null && metas.ContainsKey("IDLE");
        }

        public static bool Has(string name)
        {
            Load();
            return metas != null && metas.ContainsKey(name);
        }

        /// <summary>Lấy bộ khung theo tên; texture chỉ được tạo ở lần gọi đầu (đỡ tốn RAM cho các bộ không dùng tới).</summary>
        public static Sprite[] Get(string name)
        {
            Load();
            if (metas == null) return null;
            Sprite[] s;
            if (anims.TryGetValue(name, out s)) return s;
            Meta m;
            if (!metas.TryGetValue(name, out m)) return null;
            s = Build(name, m);
            anims[name] = s;                       // null cũng lưu lại để không thử nạp mãi
            return s;
        }

        static Sprite[] Build(string nm, Meta m)
        {
            var ta = Resources.Load<TextAsset>("Sheet/" + nm);
            if (ta == null) return null;
            var bytes = ta.bytes;
            int n = m.n, w = m.w, h = m.h;
            if (bytes.Length != w * n * h) return null;
            var tex = new Texture2D(w * n, h, TextureFormat.RGBA32, false);
            var px = new Color32[bytes.Length];
            for (int q = 0; q < bytes.Length; q++) px[q] = new Color32(255, 255, 255, bytes[q]);
            tex.SetPixels32(px);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply(false, true);
            var sp = new Sprite[n];
            for (int k = 0; k < n; k++)
                sp[k] = Sprite.Create(tex, new Rect(k * w, 0, w, h), new Vector2(0.5f, m.py), m.ppu, 0, SpriteMeshType.FullRect);
            playerScale[sp] = ScaleFor(nm);
            if (nm.Contains("ATTACK") || nm.EndsWith("HIT")) tops[sp] = ComputeTops(bytes, n, w, h);
            // quái / boss cũng dùng bảng đòn -> đo đầu vũ khí cho mọi dải đòn đánh / niệm phép
            if (nm.Contains("ATTACK") || nm.EndsWith("CAST") || nm.EndsWith("SLAM") || nm.EndsWith("RAISE") || nm.EndsWith("SUMMON") || nm.EndsWith("DASH") || nm == "HEAVY")
                tips[sp] = ComputeTips(bytes, n, w, h, m.py, m.ppu);
            Resources.UnloadAsset(ta);
            return sp;
        }

        static void Load()
        {
            if (tried) return;
            tried = true;
            var meta = Resources.Load<TextAsset>("Sheet/meta");
            if (meta == null) return;
            var d = new Dictionary<string, Meta>();
            string[] lines = meta.text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string[] t = lines[i].Trim().Split(' ');
                if (t.Length < 5) continue;
                Meta m; m.ppu = 132f;
                if (!int.TryParse(t[1], out m.n) || !int.TryParse(t[2], out m.w) || !int.TryParse(t[3], out m.h)) continue;
                m.py = float.Parse(t[4], System.Globalization.CultureInfo.InvariantCulture);
                if (t.Length > 5) float.TryParse(t[5], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out m.ppu);
                d[t[0]] = m;
            }
            if (d.Count > 0) { metas = d; anims = new Dictionary<string, Sprite[]>(); }
        }
    }
}