using UnityEngine;
using UnityEngine.UI;

namespace ShadowWarrior
{
    /// <summary>
    /// Ngôi sao 5 cánh vẽ bằng code (không cần ảnh): thân vàng chuyển sắc, viền nâu đậm, khử răng cưa.
    /// Sao "trống" dùng cùng sprite nhưng tô màu tối.
    /// </summary>
    public static class StarIcon
    {
        static Sprite sprite;
        public static readonly Color Empty = new Color(0.22f, 0.19f, 0.18f, 0.95f);

        public static Sprite Get()
        {
            if (sprite != null) return sprite;
            const int N = 128;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            // 10 đỉnh: xen kẽ bán kính ngoài / trong, đỉnh đầu hướng lên
            var pts = new Vector2[10];
            float cx = N * 0.5f, cy = N * 0.47f, ro = N * 0.48f, ri = N * 0.2f;
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                float r = i % 2 == 0 ? ro : ri;
                pts[i] = new Vector2(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r);
            }
            Color outline = new Color(0.32f, 0.14f, 0.05f, 1f);
            Color top = new Color(1f, 0.93f, 0.55f, 1f), bottom = new Color(0.95f, 0.55f, 0.12f, 1f);
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float d = EdgeDist(p, pts);
                    bool inside = Inside(p, pts);
                    float sd = inside ? d : -d;           // >0 bên trong
                    float a = Mathf.Clamp01(sd + 0.5f);
                    if (a <= 0f) { px[y * N + x] = new Color(0f, 0f, 0f, 0f); continue; }
                    float t = Mathf.Clamp01((p.y - (cy - ro)) / (2f * ro));
                    Color body = Color.Lerp(bottom, top, t);
                    // vệt sáng chéo nửa trên bên trái
                    if (p.x < cx && p.y > cy) body = Color.Lerp(body, Color.white, 0.18f);
                    float o = Mathf.Clamp01(5.5f - sd);      // viền dày ~5px
                    Color c = Color.Lerp(body, outline, o);
                    c.a = a;
                    px[y * N + x] = c;
                }
            tex.SetPixels(px);
            tex.Apply();
            sprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = "Star";
            return sprite;
        }

        static float EdgeDist(Vector2 p, Vector2[] poly)
        {
            float best = float.MaxValue;
            for (int i = 0; i < poly.Length; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % poly.Length];
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, (a + ab * t - p).magnitude);
            }
            return best;
        }

        static bool Inside(Vector2 p, Vector2[] poly)
        {
            bool c = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                    p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) c = !c;
            return c;
        }

        /// <summary>Hàng n ngôi sao (filled đầu tiên tô vàng, còn lại tối), canh giữa tại pos.</summary>
        public static Image[] Row(Transform parent, int filled, int total, Vector2 anchor, Vector2 pos, float size, float gap)
        {
            var arr = new Image[total];
            float w = total * size + (total - 1) * gap;
            for (int i = 0; i < total; i++)
            {
                Image s = UIKit.SpriteImage(parent, "Star" + i, Get(), anchor, new Vector2(pos.x - w * 0.5f + size * 0.5f + i * (size + gap), pos.y), new Vector2(size, size));
                s.color = i < filled ? Color.white : Empty;
                s.raycastTarget = false;
                arr[i] = s;
            }
            return arr;
        }
    }

    /// <summary>Sao bật lên lần lượt ở bảng kết quả: phóng to quá đà rồi về cỡ thật, kèm tiếng.</summary>
    public class StarPop : MonoBehaviour
    {
        float delay, t;
        bool lit, played;
        Vector3 baseScale;

        public static void Attach(Image img, float delay, bool lit)
        {
            var sp = img.gameObject.AddComponent<StarPop>();
            sp.delay = delay; sp.lit = lit;
            sp.baseScale = img.rectTransform.localScale;
            img.rectTransform.localScale = Vector3.zero;
        }

        void Update()
        {
            t += Time.unscaledDeltaTime;
            float k = (t - delay) / 0.35f;
            if (k < 0f) return;
            if (!played) { played = true; if (lit) Sfx.Play("ui_levelup", 0.45f, 1f + delay * 0.25f); else Sfx.Play("ui_click", 0.4f); }
            if (k >= 1f) { transform.localScale = baseScale; Destroy(this); return; }
            // nảy: 0 -> 1.35 -> 1
            float s = k < 0.6f ? Mathf.Lerp(0f, 1.35f, k / 0.6f) : Mathf.Lerp(1.35f, 1f, (k - 0.6f) / 0.4f);
            transform.localScale = baseScale * s;
        }
    }
}
