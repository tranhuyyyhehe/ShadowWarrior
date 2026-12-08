using UnityEngine;
using UnityEngine.UI;

namespace ShadowWarrior
{
    /// <summary>
    /// Thanh HP/Mana kiểu đối kháng: hình bình hành xiên, viền vàng mảnh, ruột tối,
    /// fill chuyển màu có vệt sáng trên và mép sáng ở đầu thanh, vệt "mất máu" chạy sau, số ở bên trong.
    /// </summary>
    public static class HudBars
    {
        const int SlantPx = 14;           // độ xiên (px trên ảnh gốc cao 32px)
        static Sprite slant, grad, shine;

        /// <summary>Hình bình hành xiên "/" hai đầu, 9-slice ngang.</summary>
        static Sprite Slant()
        {
            if (slant != null) return slant;
            const int W = 96, H = 32;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < H; y++)
            {
                float t = (y + 0.5f) / H;                       // 0 đáy -> 1 đỉnh
                float left = SlantPx * t, right = W - SlantPx * (1f - t);
                for (int x = 0; x < W; x++)
                {
                    float cx = x + 0.5f;
                    float a = Mathf.Clamp01(cx - left + 0.5f) * Mathf.Clamp01(right - cx + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            slant = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(SlantPx + 4, 0, SlantPx + 4, 0));
            return slant;
        }

        /// <summary>Dải dọc: sáng ở trên, tối dần xuống dưới (nhân với màu fill).</summary>
        static Sprite Grad()
        {
            if (grad != null) return grad;
            const int H = 32;
            var tex = new Texture2D(1, H, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < H; y++)
            {
                float t = y / (float)(H - 1);
                float v = Mathf.Lerp(0.5f, 1f, Mathf.SmoothStep(0f, 1f, t));
                if (t > 0.62f && t < 0.78f) v = Mathf.Min(1f, v + 0.18f);     // dải sáng ngang
                tex.SetPixel(0, y, new Color(v, v, v, 1f));
            }
            tex.Apply();
            grad = Sprite.Create(tex, new Rect(0, 0, 1, H), new Vector2(0.5f, 0.5f), 100f);
            return grad;
        }

        /// <summary>Mép sáng ở đầu thanh: trắng ở phải, mờ dần sang trái.</summary>
        static Sprite Shine()
        {
            if (shine != null) return shine;
            const int W = 32;
            var tex = new Texture2D(W, 1, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int x = 0; x < W; x++) { float t = x / (float)(W - 1); tex.SetPixel(x, 0, new Color(1f, 1f, 1f, t * t)); }
            tex.Apply();
            shine = Sprite.Create(tex, new Rect(0, 0, W, 1), new Vector2(0.5f, 0.5f), 100f);
            return shine;
        }

        static Image Img(Transform parent, string name, Color c, Sprite sp, bool sliced)
        {
            RectTransform rt = UIKit.NewRect(name, parent);
            var im = rt.gameObject.AddComponent<Image>();
            im.color = c;
            im.sprite = sp;
            im.raycastTarget = false;
            if (sliced) { im.type = Image.Type.Sliced; }
            return im;
        }

        static void Inset(RectTransform rt, float l, float r, float t, float b)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b);
            rt.offsetMax = new Vector2(-r, -t);
        }

        /// <summary>
        /// Dựng một thanh; trả về RectTransform của fill (kéo anchorMax.x để đổi tỉ lệ).
        /// label nằm trên cùng (số liệu), gốc của label là khung ngoài.
        /// </summary>
        public static RectTransform Build(Transform root, string name, Vector2 pos, Vector2 size, Color fillColor, bool withTrail, out RectTransform trail, out Text label)
        {
            // hệ số để độ xiên trông giống nhau ở mọi chiều cao thanh
            float ppum = 32f / Mathf.Max(8f, size.y);

            // viền thép sáng (khớp bộ khung thép + chỉ đồng), trước là viền vàng
            Image frame = Img(root, name, new Color(0.8f, 0.83f, 0.88f, 1f), Slant(), true);
            frame.pixelsPerUnitMultiplier = ppum;
            UIKit.Place(frame.rectTransform, new Vector2(0f, 1f), pos, size);

            // bóng đổ mềm sau thanh
            Image shadow = Img(frame.transform, "Shadow", new Color(0f, 0f, 0f, 0.45f), Slant(), true);
            shadow.pixelsPerUnitMultiplier = ppum;
            Inset(shadow.rectTransform, -4f, -10f, 2f, -8f);
            shadow.transform.SetAsFirstSibling();
            shadow.rectTransform.anchoredPosition += new Vector2(4f, -5f);

            // chỉ đồng mảnh nằm giữa viền thép và ruột thanh
            Image brass = Img(frame.transform, "Brass", new Color(0.78f, 0.58f, 0.3f, 1f), Slant(), true);
            brass.pixelsPerUnitMultiplier = ppum;
            Inset(brass.rectTransform, 2f, 2f, 2f, 2f);
            Image inner = Img(frame.transform, "Inner", new Color(0.05f, 0.06f, 0.08f, 1f), Slant(), true);
            inner.pixelsPerUnitMultiplier = ppum;
            Inset(inner.rectTransform, 4f, 4f, 4f, 4f);
            var mask = inner.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;

            RectTransform area = UIKit.NewRect("Area", inner.transform);
            UIKit.Stretch(area);

            trail = null;
            if (withTrail)
            {
                Image tr = Img(area, "Trail", new Color(1f, 0.86f, 0.55f, 1f), Grad(), false);
                UIKit.Stretch(tr.rectTransform);
                trail = tr.rectTransform;
            }

            Image fill = Img(area, "Fill", fillColor, Grad(), false);
            UIKit.Stretch(fill.rectTransform);

            // mép sáng ở đầu thanh
            Image tip = Img(fill.transform, "Tip", new Color(1f, 1f, 1f, 0.55f), Shine(), false);
            tip.rectTransform.anchorMin = new Vector2(1f, 0f);
            tip.rectTransform.anchorMax = new Vector2(1f, 1f);
            tip.rectTransform.pivot = new Vector2(1f, 0.5f);
            tip.rectTransform.sizeDelta = new Vector2(Mathf.Clamp(size.y * 0.9f, 14f, 40f), 0f);
            tip.rectTransform.anchoredPosition = Vector2.zero;

            // viền sáng mảnh phía trên ruột thanh
            Image top = Img(area, "TopLine", new Color(1f, 1f, 1f, 0.12f), null, false);
            top.rectTransform.anchorMin = new Vector2(0f, 1f);
            top.rectTransform.anchorMax = new Vector2(1f, 1f);
            top.rectTransform.pivot = new Vector2(0.5f, 1f);
            top.rectTransform.sizeDelta = new Vector2(0f, 2f);

            label = UIKit.Label(frame.transform, "", Mathf.RoundToInt(Mathf.Clamp(size.y * 0.7f, 21f, 28f)), TextAnchor.MiddleRight, Color.white);
            UIKit.Stretch(label.rectTransform);
            label.rectTransform.offsetMax = new Vector2(-(size.y * 0.45f + 10f), 0f);
            label.rectTransform.offsetMin = new Vector2(size.y * 0.45f + 10f, 0f);
            label.fontStyle = FontStyle.Bold;
            label.raycastTarget = false;
            var ol = label.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0f, 0f, 0f, 0.95f);
            ol.effectDistance = new Vector2(1.6f, -1.6f);

            return fill.rectTransform;
        }

        /// <summary>Chữ "1234 / 2000".</summary>
        public static string Numbers(int cur, int max) { return Mathf.Max(0, cur) + " / " + max; }
    }

    /// <summary>Nhấp nháy viền khi máu thấp.</summary>
    public class HudLowPulse : MonoBehaviour
    {
        public Image frame;
        public System.Func<float> ratio;
        Color baseColor;

        void Start() { if (frame != null) baseColor = frame.color; }

        void Update()
        {
            if (frame == null || ratio == null) return;
            float r = ratio();
            if (r > 0.3f || r <= 0f) { frame.color = baseColor; return; }
            float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f);
            frame.color = Color.Lerp(baseColor, new Color(1f, 0.2f, 0.15f, 1f), k);
        }
    }
}
