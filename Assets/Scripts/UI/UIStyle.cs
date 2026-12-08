using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>Sprite khung viền vàng + nền gradient sinh lúc chạy (9-slice), dùng chung cho mọi bảng UI.</summary>
    public static class UIStyle
    {
        static Sprite frame;
        static Sprite fill;

        public static Sprite Frame
        {
            get
            {
                if (frame != null) return frame;
                const int S = 48;
                var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                var clear = new Color(1f, 1f, 1f, 0f);
                for (int y = 0; y < S; y++)
                {
                    for (int x = 0; x < S; x++)
                    {
                        int d = Mathf.Min(Mathf.Min(x, S - 1 - x), Mathf.Min(y, S - 1 - y));
                        Color c = clear;
                        if (d <= 1) c = new Color(1f, 1f, 1f, 1f);
                        else if (d == 2) c = new Color(0.25f, 0.2f, 0.12f, 0.9f);
                        else if (d == 5) c = new Color(1f, 1f, 1f, 0.45f);
                        int cx = Mathf.Min(x, S - 1 - x);
                        int cy = Mathf.Min(y, S - 1 - y);
                        if (cx >= 3 && cx <= 9 && cy >= 3 && cy <= 9 && (cx == 3 || cy == 3 || cx + cy == 12)) c = new Color(1f, 1f, 1f, 0.9f);
                        tex.SetPixel(x, y, c);
                    }
                }
                tex.Apply();
                frame = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(14, 14, 14, 14));
                return frame;
            }
        }

        static readonly System.Collections.Generic.Dictionary<string, Sprite> icons = new System.Collections.Generic.Dictionary<string, Sprite>();

        /// <summary>Icon huy hiệu tròn (Resources/UI/ico_xxx.png). Trả về null nếu thiếu.</summary>
        public static Sprite Icon(string name)
        {
            Sprite s;
            if (icons.TryGetValue(name, out s)) return s;
            Texture2D tex = Resources.Load<Texture2D>("UI/ico_" + name);
            s = tex != null ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f) : null;
            icons[name] = s;
            return s;
        }

        static readonly System.Collections.Generic.Dictionary<string, Sprite> huds = new System.Collections.Generic.Dictionary<string, Sprite>();
        public static Sprite Hud(string name)
        {
            Sprite s;
            if (huds.TryGetValue(name, out s)) return s;
            Texture2D tex = Resources.Load<Texture2D>("UI/hud_" + name);
            s = tex != null ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f) : null;
            huds[name] = s;
            return s;
        }

        static readonly System.Collections.Generic.Dictionary<string, Sprite> bps = new System.Collections.Generic.Dictionary<string, Sprite>();
        /// <summary>Asset Backpack/ChatGPT (Resources/UI/bp_[name]); border = l,b,r,t (px của ảnh gốc), mặc định không cắt 9 mảnh.</summary>
        public static Sprite Bp(string name, Vector4 border)
        {
            Sprite s;
            if (bps.TryGetValue(name, out s)) return s;
            Texture2D tex = Resources.Load<Texture2D>("UI/bp_" + name);
            s = tex != null ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border) : null;
            bps[name] = s;
            return s;
        }
        public static Sprite Bp(string name) { return Bp(name, Vector4.zero); }

        static Sprite glow, hGrad, vGrad, fLarge, fSlot, fBtn, hexFill, banner, divider;

        static Sprite LoadSliced(string name, Vector4 border)
        {
            Texture2D tex = Resources.Load<Texture2D>("UI/" + name);
            if (tex == null) return null;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        public static Sprite FrameLarge { get { if (fLarge == null) fLarge = LoadSliced("frame_large", new Vector4(120, 120, 120, 120)); return fLarge != null ? fLarge : Frame; } }
        public static Sprite FrameSlot { get { if (fSlot == null) fSlot = LoadSliced("frame_slot", new Vector4(52, 52, 52, 52)); return fSlot != null ? fSlot : Frame; } }
        public static Sprite FrameBtn { get { if (fBtn == null) fBtn = LoadSliced("frame_btn", new Vector4(64, 0, 64, 0)); return fBtn != null ? fBtn : Frame; } }
        public static bool HasKit { get { return Resources.Load<Texture2D>("UI/frame_large") != null; } }

        public static Sprite Banner
        {
            get
            {
                if (banner != null) return banner;
                Texture2D tex = Resources.Load<Texture2D>("UI/banner");
                if (tex != null) banner = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                return banner;
            }
        }

        public static Sprite Divider
        {
            get
            {
                if (divider != null) return divider;
                Texture2D tex = Resources.Load<Texture2D>("UI/divider");
                if (tex != null) divider = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                return divider;
            }
        }

        /// <summary>Nền nút hình lục giác dài (nhọn hai đầu), 9-slice ngang, khớp khung vàng FrameBtn.</summary>
        public static Sprite HexFill
        {
            get
            {
                if (hexFill != null) return hexFill;
                // nền cắt đúng theo hình khung frame_btn (cùng kích thước + cùng 9-slice nên luôn khớp khung)
                Sprite fit = LoadSliced("frame_btn_fill", new Vector4(64, 0, 64, 0));
                if (fit != null) { hexFill = fit; return hexFill; }
                const int W = 192, H = 96, tip = 58;
                var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                for (int y = 0; y < H; y++)
                {
                    float dy = Mathf.Abs(y + 0.5f - H * 0.5f) / (H * 0.5f);
                    float v = Mathf.Lerp(0.72f, 1f, y / (H - 1f));
                    for (int x = 0; x < W; x++)
                    {
                        float ex = Mathf.Min(x + 0.5f, W - x - 0.5f);
                        float a = ex >= tip ? 1f : Mathf.Clamp01((ex / tip - dy) * 20f + 0.5f);
                        tex.SetPixel(x, y, new Color(v, v * 0.97f, v * 0.95f, a));
                    }
                }
                tex.Apply();
                hexFill = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(64, 0, 64, 0));
                return hexFill;
            }
        }


        /// <summary>Quầng sáng tròn mờ dần (alpha), dùng làm ánh trăng/đèn sau nhân vật.</summary>
        public static Sprite Glow
        {
            get
            {
                if (glow != null) return glow;
                const int N = 64;
                var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                        float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                    }
                tex.Apply();
                glow = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
                return glow;
            }
        }

        /// <summary>Dải mờ dần từ trái (đặc) sang phải (trong suốt) - vệt đỏ sau tiêu đề.</summary>
        public static Sprite HorizontalFade
        {
            get
            {
                if (hGrad != null) return hGrad;
                const int N = 128;
                var tex = new Texture2D(N, 4, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                for (int x = 0; x < N; x++)
                {
                    float a = 1f - x / (N - 1f);
                    for (int y = 0; y < 4; y++) tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * 0.5f + a * 0.5f));
                }
                tex.Apply();
                hGrad = Sprite.Create(tex, new Rect(0, 0, N, 4), new Vector2(0.5f, 0.5f), 100f);
                return hGrad;
            }
        }

        static Sprite ribbon;
        /// <summary>Dải ngang đặc ở giữa, mờ dần về hai đầu (băng rôn combo, vạch nhấn) - không còn hộp chữ nhật cạnh cứng.</summary>
        public static Sprite Ribbon
        {
            get
            {
                if (ribbon != null) return ribbon;
                const int N = 256;
                var tex = new Texture2D(N, 4, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                for (int x = 0; x < N; x++)
                {
                    float u = x / (N - 1f);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.22f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - u) / 0.3f));
                    for (int y = 0; y < 4; y++) tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
                tex.Apply();
                ribbon = Sprite.Create(tex, new Rect(0, 0, N, 4), new Vector2(0.5f, 0.5f), 100f);
                return ribbon;
            }
        }

        /// <summary>Dải mờ dần từ dưới (đặc) lên trên (trong suốt) - ánh lửa đèn lồng ở đáy bảng.</summary>
        public static Sprite VerticalFade
        {
            get
            {
                if (vGrad != null) return vGrad;
                const int N = 128;
                var tex = new Texture2D(4, N, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                for (int y = 0; y < N; y++)
                {
                    float a = 1f - y / (N - 1f);
                    for (int x = 0; x < 4; x++) tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
                tex.Apply();
                vGrad = Sprite.Create(tex, new Rect(0, 0, 4, N), new Vector2(0.5f, 0.5f), 100f);
                return vGrad;
            }
        }

        public static Sprite Fill
        {
            get
            {
                if (fill != null) return fill;
                const int H = 64;
                var tex = new Texture2D(4, H, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                for (int y = 0; y < H; y++)
                {
                    float t = y / (H - 1f);
                    float v = Mathf.Lerp(0.72f, 1f, t);
                    for (int x = 0; x < 4; x++) tex.SetPixel(x, y, new Color(v, v * 0.97f, v * 0.95f, 1f));
                }
                tex.Apply();
                fill = Sprite.Create(tex, new Rect(0, 0, 4, H), new Vector2(0.5f, 0.5f), 100f);
                return fill;
            }
        }
    }
}
