using System.Collections.Generic;
using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>Vẽ sprite từ đa giác lúc chạy (có khử răng cưa) + sprite viền sáng nở ra từ cùng đa giác. Có cache.</summary>
    public static class RigPoly
    {
        public const float Ppu = 160f;
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static Vector2[] R(float x0, float y0, float x1, float y1)
        {
            return new[] { new Vector2(x0, y0), new Vector2(x1, y0), new Vector2(x1, y1), new Vector2(x0, y1) };
        }

        public static Vector2[] E(float cx, float cy, float rx, float ry, int n = 16)
        {
            var a = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float t = i * Mathf.PI * 2f / n;
                a[i] = new Vector2(cx + Mathf.Cos(t) * rx, cy + Mathf.Sin(t) * ry);
            }
            return a;
        }

        public static Vector2[] P(params float[] xy)
        {
            var a = new Vector2[xy.Length / 2];
            for (int i = 0; i < a.Length; i++) a[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
            return a;
        }

        public static Vector2[][] Scaled(Vector2[][] src, float s)
        {
            if (Mathf.Approximately(s, 1f)) return src;
            var o = new Vector2[src.Length][];
            for (int i = 0; i < src.Length; i++)
            {
                o[i] = new Vector2[src[i].Length];
                for (int j = 0; j < src[i].Length; j++) o[i][j] = src[i][j] * s;
            }
            return o;
        }

        static bool Inside(Vector2[][] polys, float x, float y)
        {
            for (int k = 0; k < polys.Length; k++)
            {
                Vector2[] p = polys[k];
                bool c = false;
                for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
                {
                    if (((p[i].y > y) != (p[j].y > y)) && (x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x)) c = !c;
                }
                if (c) return true;
            }
            return false;
        }

        static bool Near(Vector2[][] polys, float x, float y, float r2)
        {
            for (int k = 0; k < polys.Length; k++)
            {
                Vector2[] p = polys[k];
                for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
                {
                    float ex = p[i].x - p[j].x, ey = p[i].y - p[j].y;
                    float l2 = ex * ex + ey * ey;
                    float t = l2 > 0f ? Mathf.Clamp01(((x - p[j].x) * ex + (y - p[j].y) * ey) / l2) : 0f;
                    float dx = x - (p[j].x + ex * t), dy = y - (p[j].y + ey * t);
                    if (dx * dx + dy * dy < r2) return true;
                }
            }
            return false;
        }

        /// <summary>rim = 0: sprite đặc; rim &gt; 0: cùng hình nhưng nở ra rim đơn vị (làm viền sáng).</summary>
        public static Sprite Shape(string key, Vector2[][] polys, float rim)
        {
            string k = key + "#" + rim.ToString("0.000");
            Sprite s;
            if (cache.TryGetValue(k, out s) && s != null) return s;

            float minx = 1e9f, miny = 1e9f, maxx = -1e9f, maxy = -1e9f;
            for (int a = 0; a < polys.Length; a++)
                for (int b = 0; b < polys[a].Length; b++)
                {
                    Vector2 p = polys[a][b];
                    if (p.x < minx) minx = p.x; if (p.x > maxx) maxx = p.x;
                    if (p.y < miny) miny = p.y; if (p.y > maxy) maxy = p.y;
                }
            float pad = rim + 0.02f;
            minx -= pad; miny -= pad; maxx += pad; maxy += pad;
            int w = Mathf.Max(2, Mathf.CeilToInt((maxx - minx) * Ppu));
            int h = Mathf.Max(2, Mathf.CeilToInt((maxy - miny) * Ppu));
            var px = new Color32[w * h];
            float r2 = rim * rim;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int cov = 0;
                    for (int sy = 0; sy < 3; sy++)
                        for (int sx = 0; sx < 3; sx++)
                        {
                            float wx = minx + (x + (sx + 0.5f) / 3f) / Ppu;
                            float wy = miny + (y + (sy + 0.5f) / 3f) / Ppu;
                            if (Inside(polys, wx, wy) || (rim > 0f && Near(polys, wx, wy, r2))) cov++;
                        }
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(cov * 255 / 9));
                }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels32(px);
            tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(-minx * Ppu / w, -miny * Ppu / h), Ppu, 0, SpriteMeshType.FullRect);
            cache[k] = s;
            return s;
        }

        /// <summary>Viên nang 9-slice: vẽ bằng SpriteRenderer.drawMode = Sliced, size = (dài + thick*1.125, thick*1.125).</summary>
        public static Sprite Capsule(float thickness)
        {
            int key = Mathf.RoundToInt(thickness * 1000f);
            string k = "cap" + key;
            Sprite s;
            if (cache.TryGetValue(k, out s) && s != null) return s;
            const int N = 36;
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = x + 0.5f - N * 0.5f, dy = y + 0.5f - N * 0.5f;
                    float a = Mathf.Clamp01(16.5f - Mathf.Sqrt(dx * dx + dy * dy));
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels32(px);
            tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 32f / Mathf.Max(0.005f, thickness), 0, SpriteMeshType.FullRect, new Vector4(17, 17, 17, 17));
            cache[k] = s;
            return s;
        }
    }
}
