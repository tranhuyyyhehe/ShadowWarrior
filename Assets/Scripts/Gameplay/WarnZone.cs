using System;
using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>Vùng báo trước đòn diện rộng (tròn / chữ nhật). Tôn trọng GameSettings.WarningMode.</summary>
    public class WarnZone : MonoBehaviour
    {
        static bool ShowZones { get { return GameSettings.WarningMode != 1; } }

        /// <summary>Các vùng cảnh báo đang hiện (để AI / công cụ test đọc được như người chơi nhìn thấy).</summary>
        public static readonly System.Collections.Generic.List<WarnZone> Active = new System.Collections.Generic.List<WarnZone>();
        public float HalfWidth { get { return endScaleX * 0.5f; } }
        public float TimeLeft { get { return Mathf.Max(0f, start + seconds - Time.time); } }
        void OnEnable() { Active.Add(this); }
        void OnDisable() { Active.Remove(this); }

        SpriteRenderer fill, rim;
        float start, seconds;
        Color color;
        Action onEnd;
        float endScaleX, endScaleY;
        bool circle;

        public static WarnZone Circle(Vector3 center, float radius, float seconds, Color color, Action onEnd = null)
        {
            return Make(center, new Vector2(radius * 2f, radius * 2f), true, seconds, color, onEnd);
        }

        public static WarnZone Rect(Vector3 center, Vector2 size, float seconds, Color color, Action onEnd = null)
        {
            return Make(center, size, false, seconds, color, onEnd);
        }

        static WarnZone Make(Vector3 center, Vector2 size, bool isCircle, float seconds, Color color, Action onEnd)
        {
            var go = new GameObject("WarnZone");
            go.transform.position = center;
            var z = go.AddComponent<WarnZone>();
            z.circle = isCircle;
            z.seconds = Mathf.Max(0.05f, seconds);
            z.start = Time.time;
            z.onEnd = onEnd;
            z.color = GameSettings.ColorBlind ? new Color(1f, 0.6f, 0.1f, color.a) : color;
            z.endScaleX = size.x;
            z.endScaleY = isCircle ? size.x * 0.35f : size.y;     // vòng tròn dẹt thành elip trên mặt đất
            if (ShowZones)
            {
                // vòng tròn: vòng phù chú vẽ tay nằm dẹt trên đất; chữ nhật: cột sáng đậm ở chân, mờ dần lên trên
                Sprite rune = isCircle ? FxArt.Get("p_rune") : null;
                z.rim = z.Child("Rim", isCircle ? (rune != null ? rune : Vfx.Ring) : Column, 18);
                z.fill = z.Child("Fill", isCircle ? Vfx.Dot : Column, 17);
                z.rim.transform.localScale = new Vector3(size.x, z.endScaleY, 1f);
                if (!isCircle) z.rim.transform.localScale = new Vector3(size.x, size.y, 1f);
                z.rim.color = new Color(z.color.r, z.color.g, z.color.b, 0.9f);
                if (!isCircle) z.rim.color = new Color(z.color.r, z.color.g, z.color.b, 0.3f);
            }
            return z;
        }

        static Sprite column;
        /// <summary>Cột sáng: đậm ở đáy, mờ dần lên đỉnh, mép trái phải mềm (1 x 1 đơn vị, neo giữa).</summary>
        static Sprite Column
        {
            get
            {
                if (column != null) return column;
                const int W = 64, H = 64;   // vuông: sprite đúng 1 x 1 đơn vị, kéo giãn theo kích thước vùng
                var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                var px = new Color[W * H];
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float u = (x + 0.5f) / W, v = (y + 0.5f) / H;
                        float edge = Mathf.Clamp01(Mathf.Min(u, 1f - u) / 0.18f);
                        float side = Mathf.Clamp01(1f - Mathf.Min(u, 1f - u) / 0.08f) * 0.6f;   // viền sáng hai bên
                        float a = Mathf.Max(Mathf.Pow(1f - v, 1.6f) * edge, side * (1f - v * 0.7f));
                        a = Mathf.Max(a, Mathf.Clamp01(1f - v / 0.04f));                           // vạch sáng sát đất
                        px[y * W + x] = new Color(1f, 1f, 1f, a);
                    }
                tex.SetPixels(px);
                tex.Apply();
                column = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), H);
                return column;
            }
        }

        SpriteRenderer Child(string n, Sprite sp, int order)
        {
            var c = new GameObject(n);
            c.transform.SetParent(transform, false);
            var sr = c.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = order;
            return sr;
        }

        void Update()
        {
            float t = (Time.time - start) / seconds;
            if (t >= 1f)
            {
                var cb = onEnd;
                onEnd = null;
                Destroy(gameObject);
                if (cb != null) cb();
                return;
            }
            if (fill != null)
            {
                float k = Mathf.Clamp01(t);
                fill.transform.localScale = new Vector3(endScaleX * Mathf.Lerp(0.15f, 1f, k), endScaleY * Mathf.Lerp(0.15f, 1f, k), 1f);
                fill.color = new Color(color.r, color.g, color.b, Mathf.Lerp(0.15f, color.a, k) * (0.8f + 0.2f * Mathf.Sin(Time.time * 24f)));
            }
        }
    }
}
