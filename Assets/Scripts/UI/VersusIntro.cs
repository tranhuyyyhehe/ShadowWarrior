using UnityEngine;
using UnityEngine.UI;

namespace ShadowWarrior
{
    /// <summary>
    /// Màn "VS" ngắn đầu trận 1v1: hai dải màu chéo, chân dung nhân vật trượt vào từ trái, đối thủ từ phải,
    /// chữ VS bật giữa màn, tên hai bên. Chạy theo thời gian thật rồi tự huỷ (~1.8 giây).
    /// </summary>
    public class VersusIntro : MonoBehaviour
    {
        public const float Duration = 1.8f;
        RectTransform hero, foe, vs, heroBand, foeBand;
        CanvasGroup group;
        Text vsText;
        float t;
        Vector2 heroEnd, foeEnd;

        public static VersusIntro Play(Transform root, Sprite foeSprite, string foeName, Color foeColor, string sub)
        {
            RectTransform rt = UIKit.NewRect("VersusIntro", root);
            UIKit.Stretch(rt);
            var v = rt.gameObject.AddComponent<VersusIntro>();
            v.Build(rt, foeSprite, foeName, foeColor, sub);
            return v;
        }

        void Build(RectTransform rt, Sprite foeSprite, string foeName, Color foeColor, string sub)
        {
            group = gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false; group.interactable = false;

            Image dim = UIKit.Panel(rt, "Dim", new Color(0f, 0f, 0f, 0.8f), false);
            dim.raycastTarget = false; UIKit.Stretch(dim.rectTransform);

            // dải màu hai bên: xanh lạnh cho nhân vật, đỏ cho đối thủ (mờ dần về giữa)
            heroBand = Band(rt, new Color(0.18f, 0.45f, 0.75f, 0.55f), false);
            foeBand = Band(rt, new Color(foeColor.r * 0.9f, foeColor.g * 0.35f, foeColor.b * 0.3f, 0.6f), true);

            Image h = UIKit.Panel(rt, "Hero", Color.white, false);
            h.raycastTarget = false; h.preserveAspect = true;
            hero = h.rectTransform;
            if (!PortraitSync.TryPainted(h)) h.enabled = false;
            Fit(hero, h.sprite, 660f, new Vector2(0f, 0f));
            var br = h.GetComponent<PortraitBreath>(); if (br != null) Destroy(br);
            heroEnd = new Vector2(40f, 0f);

            // khung giữ chỗ (trượt vào, mang tên) + ảnh bên trong lật gương: chân dung vẽ quay mặt sang phải,
            // đối thủ đứng bên phải màn nên phải nhìn sang trái (vào chữ VS, về phía nhân vật) - giống huy hiệu trên HUD
            foe = UIKit.NewRect("Foe", rt);
            Fit(foe, foeSprite, 600f, new Vector2(1f, 0f));
            Image f = UIKit.Panel(foe, "Art", Color.white, false);
            f.raycastTarget = false; f.preserveAspect = true; f.sprite = foeSprite; f.color = foeColor;
            UIKit.Stretch(f.rectTransform);
            f.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            if (foeSprite == null) f.enabled = false;
            foeEnd = new Vector2(-40f, 0f);

            // tên hai bên, chữ nghiêng đậm có viền
            Text hn = Name(rt, "SHADOW WARRIOR", new Vector2(0f, 0f), new Vector2(60f, 70f), TextAnchor.MiddleLeft, new Color(0.75f, 0.9f, 1f, 1f));
            hn.transform.SetParent(hero, true);
            Text fn = Name(rt, foeName.ToUpper(), new Vector2(1f, 0f), new Vector2(-60f, 110f), TextAnchor.MiddleRight, foeColor);
            fn.transform.SetParent(foe, true);
            if (!string.IsNullOrEmpty(sub))
            {
                Text s = Name(rt, sub, new Vector2(1f, 0f), new Vector2(-62f, 58f), TextAnchor.MiddleRight, new Color(1f, 0.86f, 0.6f, 1f));
                s.fontSize = 34; s.transform.SetParent(foe, true);
            }

            vsText = UIKit.Label(rt, "VS", 230, TextAnchor.MiddleCenter, Palette.Gold);
            vsText.fontStyle = FontStyle.BoldAndItalic; vsText.raycastTarget = false;
            vs = vsText.rectTransform;
            UIKit.Place(vs, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(600f, 300f));
            var ol = vsText.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0.25f, 0.02f, 0f, 1f); ol.effectDistance = new Vector2(5f, -5f);
            var sh = vsText.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0f, 0f, 0f, 0.8f); sh.effectDistance = new Vector2(10f, -12f);
            Apply(0f);
            Sfx.Play("gong", 0.5f, 1.25f);
        }

        static RectTransform Band(RectTransform rt, Color c, bool right)
        {
            Image b = UIKit.Panel(rt, right ? "FoeBand" : "HeroBand", c, false);
            b.sprite = UIStyle.HorizontalFade; b.raycastTarget = false;
            RectTransform r = b.rectTransform;
            r.anchorMin = new Vector2(right ? 0.45f : 0f, 0f); r.anchorMax = new Vector2(right ? 1f : 0.55f, 1f);
            r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
            r.pivot = new Vector2(0.5f, 0.5f);
            r.localScale = new Vector3(right ? -1.15f : 1.15f, 1.3f, 1f);      // phủ kín cả khi xoay nghiêng
            r.localRotation = Quaternion.Euler(0f, 0f, -6f);
            return r;
        }

        static void Fit(RectTransform r, Sprite sp, float h, Vector2 corner)
        {
            float w = sp != null ? h * sp.rect.width / sp.rect.height : h;
            r.anchorMin = r.anchorMax = corner; r.pivot = corner;
            r.sizeDelta = new Vector2(w, h);
        }

        static Text Name(RectTransform rt, string s, Vector2 anchor, Vector2 pos, TextAnchor al, Color c)
        {
            Text t = UIKit.LabelAt(rt, s, 48, al, c, anchor, pos, new Vector2(900f, 64f));
            t.fontStyle = FontStyle.BoldAndItalic; t.raycastTarget = false;
            var ol = t.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0f, 0f, 0f, 0.95f); ol.effectDistance = new Vector2(3f, -3f);
            return t;
        }

        static float EaseOut(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x) * (1f - x); }

        void Apply(float time)
        {
            float slide = EaseOut(time / 0.38f);
            hero.anchoredPosition = Vector2.Lerp(heroEnd + new Vector2(-700f, 0f), heroEnd, slide) + new Vector2(time * 14f, 0f);
            foe.anchoredPosition = Vector2.Lerp(foeEnd + new Vector2(700f, 0f), foeEnd, slide) - new Vector2(time * 14f, 0f);
            heroBand.anchoredPosition = new Vector2(Mathf.Lerp(-500f, 0f, slide), 0f);
            foeBand.anchoredPosition = new Vector2(Mathf.Lerp(500f, 0f, slide), 0f);
            // VS: bật to rồi thu về, rung nhẹ
            float vt = Mathf.Clamp01((time - 0.25f) / 0.22f);
            float s = time < 0.25f ? 0f : Mathf.Lerp(2.4f, 1f, EaseOut(vt)) * (1f + 0.03f * Mathf.Sin(time * 30f) * (1f - vt));
            vs.localScale = new Vector3(s, s, 1f);
            group.alpha = time < Duration - 0.3f ? Mathf.Clamp01(time / 0.12f) : Mathf.Clamp01((Duration - time) / 0.3f);
        }

        void Update()
        {
            t += Time.unscaledDeltaTime;
            if (t >= Duration) { Destroy(gameObject); return; }
            Apply(t);
        }
    }
}
