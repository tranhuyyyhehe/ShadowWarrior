using UnityEngine;
using UnityEngine.UI;

namespace ShadowWarrior
{
    /// <summary>
    /// Banner combo giữa màn hình: dải tối viền màu combo, icon combo + tên + hiệu ứng ngắn, trượt vào rồi mờ dần;
    /// kèm loé màu toàn màn hình (Eclipse: tối đi, Execution: đỏ). Dòng "New combo noted" nhỏ bên dưới khi lần đầu gặp.
    /// </summary>
    public class ComboBanner : MonoBehaviour
    {
        static ComboBanner inst;
        Image flash, band, icon, edgeL, edgeR;
        Text title, sub, noted;
        RectTransform panel;
        float t = 99f, notedT = 99f;
        Color flashCol;

        static ComboBanner I
        {
            get
            {
                if (inst == null)
                {
                    var go = new GameObject("ComboBanner");
                    var cv = go.AddComponent<Canvas>();
                    cv.renderMode = RenderMode.ScreenSpaceOverlay;
                    cv.sortingOrder = 30;
                    var sc = go.AddComponent<CanvasScaler>();
                    sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    sc.referenceResolution = new Vector2(1920f, 1080f);
                    sc.matchWidthOrHeight = 0.5f;
                    inst = go.AddComponent<ComboBanner>();
                    inst.Build(go.transform);
                }
                return inst;
            }
        }

        void Build(Transform root)
        {
            flash = UIKit.Panel(root, "Flash", new Color(1f, 1f, 1f, 0f), false);
            flash.raycastTarget = false;
            UIKit.Stretch(flash.rectTransform);
            panel = UIKit.NewRect("Panel", root);
            UIKit.Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0f, 230f), new Vector2(980f, 150f));
            // băng rôn mờ dần hai đầu (cùng kiểu các dải tối khác trong game) thay cho hộp chữ nhật cạnh cứng
            band = UIKit.Panel(panel, "Band", new Color(0.04f, 0.02f, 0.03f, 0.82f), false);
            band.raycastTarget = false; band.sprite = UIStyle.Ribbon;
            UIKit.Stretch(band.rectTransform);
            band.rectTransform.offsetMin = new Vector2(-120f, 0f); band.rectTransform.offsetMax = new Vector2(160f, 0f);
            edgeL = UIKit.Panel(panel, "EdgeT", Color.white, false); edgeL.raycastTarget = false; edgeL.sprite = UIStyle.Ribbon;
            UIKit.Place(edgeL.rectTransform, new Vector2(0.5f, 1f), new Vector2(20f, 0f), new Vector2(1200f, 4f));
            edgeR = UIKit.Panel(panel, "EdgeB", Color.white, false); edgeR.raycastTarget = false; edgeR.sprite = UIStyle.Ribbon;
            UIKit.Place(edgeR.rectTransform, new Vector2(0.5f, 0f), new Vector2(20f, 0f), new Vector2(1200f, 4f));
            icon = UIKit.Panel(panel, "Icon", Color.white, false);
            icon.raycastTarget = false; icon.preserveAspect = true;
            UIKit.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(30f, 0f), new Vector2(136f, 136f));
            title = UIKit.LabelAt(panel, "", 66, TextAnchor.MiddleLeft, Color.white, new Vector2(0f, 1f), new Vector2(190f, -8f), new Vector2(770f, 84f));
            title.fontStyle = FontStyle.BoldAndItalic;
            var ol = title.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0f, 0f, 0f, 0.9f); ol.effectDistance = new Vector2(3f, -3f);
            sub = UIKit.LabelAt(panel, "", 30, TextAnchor.MiddleLeft, new Color(0.95f, 0.92f, 0.85f, 1f), new Vector2(0f, 0f), new Vector2(194f, 12f), new Vector2(770f, 44f));
            noted = UIKit.LabelAt(root, "", 30, TextAnchor.MiddleCenter, Palette.Gold, new Vector2(0.5f, 0.5f), new Vector2(0f, 128f), new Vector2(1200f, 44f));
            var ol2 = noted.gameObject.AddComponent<Outline>(); ol2.effectColor = new Color(0f, 0f, 0f, 0.9f);
            panel.gameObject.SetActive(false);
            noted.enabled = false;
        }

        public static void Show(ComboDef c)
        {
            ComboBanner b = I;
            b.icon.sprite = Icons.Get(c.Icon);
            b.title.text = c.name + "!";
            b.title.color = c.color;
            b.sub.text = c.shortFx;
            b.edgeL.color = c.color; b.edgeR.color = c.color;
            b.flashCol = c.id == ComboId.Eclipse ? new Color(0f, 0f, 0f, 0.45f)
                       : (c.id == ComboId.Execution ? new Color(0.9f, 0.05f, 0.05f, 0.35f) : new Color(c.color.r, c.color.g, c.color.b, 0.22f));
            b.t = 0f;
            b.panel.gameObject.SetActive(true);
        }

        public static void Discovered(ComboDef c)
        {
            ComboBanner b = I;
            b.noted.text = "New combo noted in Combo Notes!   +" + SpellCombos.DiscoverGold + " Gold";
            b.noted.enabled = true;
            b.notedT = 0f;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            t += dt; notedT += dt;
            const float In = 0.14f, Hold = 1.1f, Out = 0.4f;
            if (panel.gameObject.activeSelf)
            {
                if (t > In + Hold + Out) panel.gameObject.SetActive(false);
                else
                {
                    float a = t < In ? t / In : (t < In + Hold ? 1f : 1f - (t - In - Hold) / Out);
                    float s = t < In ? Mathf.Lerp(1.35f, 1f, t / In) : 1f;
                    float x = t < In ? Mathf.Lerp(-260f, 0f, 1f - (1f - t / In) * (1f - t / In)) : (t < In + Hold ? 0f : Mathf.Lerp(0f, 160f, (t - In - Hold) / Out));
                    panel.localScale = Vector3.one * s;
                    panel.anchoredPosition = new Vector2(x, 230f);
                    SetAlpha(band, 0.82f * a); SetAlpha(icon, a); SetAlpha(edgeL, a); SetAlpha(edgeR, a); SetAlpha(title, a); SetAlpha(sub, a);
                    icon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, t < In ? Mathf.Lerp(-40f, 0f, t / In) : 0f);
                }
            }
            float fa = t < 0.05f ? flashCol.a : Mathf.Max(0f, flashCol.a * (1f - (t - 0.05f) / 0.35f));
            flash.color = new Color(flashCol.r, flashCol.g, flashCol.b, fa);
            if (noted.enabled)
            {
                if (notedT > 2.4f) noted.enabled = false;
                else SetAlpha(noted, notedT < 1.8f ? 1f : 1f - (notedT - 1.8f) / 0.6f);
            }
        }

        static void SetAlpha(Graphic g, float a) { Color c = g.color; c.a = a; g.color = c; }

        void OnDestroy() { if (inst == this) inst = null; }
    }
}
