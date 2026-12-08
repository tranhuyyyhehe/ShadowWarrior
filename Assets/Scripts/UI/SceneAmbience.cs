using UnityEngine;
using UnityEngine.UI;

namespace ShadowWarrior
{
    public enum AmbienceTheme { Home, Character, Backpack, SpellTree, Gems, Shop, Levels }

    /// <summary>
    /// Nền "sống" cho các màn hình menu: ảnh nền trôi rất chậm (Ken Burns), 2 dải sương lướt ngang và các hạt theo chủ đề
    /// (lá phong rơi, tàn lửa bay lên, đom đóm, linh hoả, lấp lánh, bụi). Chỉ là hình trang trí: không nhận chuột,
    /// nằm dưới mọi nội dung, chạy theo thời gian thật và tự dừng khi màn hình bị ẩn.
    /// </summary>
    public class SceneAmbience : MonoBehaviour
    {
        enum Kind { Leaf, Ember, Firefly, Wisp, Sparkle, Dust }

        class P
        {
            public RectTransform rt;
            public Image img;
            public Kind kind;
            public Vector2 pos, vel;
            public float size, phase, alpha, age, life, spin, rot;
            public Color color;
        }

        RectTransform area, bgRt;
        RectTransform[] fog = new RectTransform[2];
        float[] fogSpeed = new float[2];
        P[] parts = new P[0];
        float t;
        bool motion = true;

        /// <summary>Gắn nền động làm lớp dưới cùng của `parent`. bg = null thì chỉ có sương + hạt.</summary>
        public static SceneAmbience Attach(Transform parent, Sprite bg, AmbienceTheme theme)
        {
            RectTransform rt = UIKit.NewRect("Ambience", parent);
            UIKit.Stretch(rt);
            rt.SetAsFirstSibling();
            var a = rt.gameObject.AddComponent<SceneAmbience>();
            a.area = rt;
            // cắt phần ảnh nền trôi ra ngoài khung
            rt.gameObject.AddComponent<RectMask2D>();
            a.Build(bg, theme);
            return a;
        }

        public static Sprite LoadBg(string key)
        {
            Texture2D tex = Resources.Load<Texture2D>("Backgrounds/" + key);
            if (tex == null) return null;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }

        void Build(Sprite bg, AmbienceTheme theme)
        {
            if (bg != null)
            {
                Image bi = UIKit.Panel(area, "Bg", Color.white, false);
                bi.sprite = bg; bi.raycastTarget = false; bi.preserveAspect = false;
                bgRt = bi.rectTransform;
                UIKit.Stretch(bgRt);
                bgRt.offsetMin = new Vector2(-48f, -27f);      // rộng hơn khung một chút để có chỗ trôi
                bgRt.offsetMax = new Vector2(48f, 27f);
            }

            Color fogCol; Kind k1, k2; int n1, n2; Color a1, b1, a2, b2;
            switch (theme)
            {
                // nền menu mới (không theo chủ đề Nhật) -> bỏ lá đỏ / cánh hoa, hạt bay khớp từng cảnh
                case AmbienceTheme.Backpack:        // kho vũ khí, nắng xiên qua cửa sổ: bụi nắng vàng
                    fogCol = new Color(1f, 0.78f, 0.5f, 0.08f);
                    k1 = Kind.Dust; n1 = 22; a1 = new Color(1f, 0.85f, 0.55f); b1 = new Color(1f, 0.95f, 0.8f);
                    k2 = Kind.Ember; n2 = 5; a2 = new Color(1f, 0.6f, 0.25f); b2 = new Color(1f, 0.8f, 0.45f);
                    break;
                case AmbienceTheme.SpellTree:       // đài thiên văn đêm, cây rune xanh
                    fogCol = new Color(0.4f, 0.6f, 1f, 0.11f);
                    k1 = Kind.Wisp; n1 = 18; a1 = new Color(0.45f, 0.85f, 1f); b1 = new Color(0.6f, 0.7f, 1f);
                    k2 = Kind.Sparkle; n2 = 12; a2 = new Color(0.8f, 0.95f, 1f); b2 = Color.white;
                    break;
                case AmbienceTheme.Gems:            // hang pha lê tím / ngọc lam
                    fogCol = new Color(0.7f, 0.45f, 1f, 0.10f);
                    k1 = Kind.Sparkle; n1 = 24; a1 = new Color(0.85f, 0.6f, 1f); b1 = new Color(0.55f, 1f, 0.95f);
                    k2 = Kind.Dust; n2 = 10; a2 = new Color(0.75f, 0.6f, 1f); b2 = new Color(0.6f, 0.95f, 1f);
                    break;
                case AmbienceTheme.Shop:
                    fogCol = new Color(1f, 0.6f, 0.3f, 0.10f);
                    k1 = Kind.Ember; n1 = 20; a1 = new Color(1f, 0.6f, 0.2f); b1 = new Color(1f, 0.85f, 0.4f);
                    k2 = Kind.Dust; n2 = 8; a2 = new Color(1f, 0.85f, 0.6f); b2 = new Color(1f, 0.7f, 0.5f);
                    break;
                case AmbienceTheme.Levels:          // đèo núi sương sớm
                    fogCol = new Color(0.8f, 0.88f, 1f, 0.10f);
                    k1 = Kind.Dust; n1 = 16; a1 = new Color(1f, 0.92f, 0.8f); b1 = new Color(0.85f, 0.92f, 1f);
                    k2 = Kind.Sparkle; n2 = 6; a2 = new Color(1f, 0.9f, 0.7f); b2 = Color.white;
                    break;
                case AmbienceTheme.Character:       // sân tập trên vách núi lúc rạng đông
                    fogCol = new Color(1f, 0.85f, 0.75f, 0.08f);
                    k1 = Kind.Dust; n1 = 16; a1 = new Color(1f, 0.85f, 0.6f); b1 = new Color(1f, 0.95f, 0.85f);
                    k2 = Kind.Ember; n2 = 5; a2 = new Color(1f, 0.65f, 0.3f); b2 = new Color(1f, 0.85f, 0.5f);
                    break;
                default:    // Home (bình minh trên biển mây -> cánh hoa hồng nhạt + bụi sáng vàng, sương ấm)
                    fogCol = new Color(1f, 0.88f, 0.8f, 0.09f);
                    k1 = Kind.Leaf; n1 = 14; a1 = new Color(1f, 0.72f, 0.78f); b1 = new Color(1f, 0.86f, 0.88f);
                    k2 = Kind.Dust; n2 = 14; a2 = new Color(1f, 0.85f, 0.55f); b2 = new Color(1f, 0.95f, 0.8f);
                    break;
            }

            for (int i = 0; i < 2; i++)
            {
                Image f = UIKit.Panel(area, "Fog", fogCol, false);
                f.sprite = UIStyle.Glow; f.raycastTarget = false;
                fog[i] = f.rectTransform;
                fog[i].anchorMin = fog[i].anchorMax = new Vector2(0f, 0f);
                fog[i].pivot = new Vector2(0.5f, 0.5f);
                fog[i].sizeDelta = new Vector2(1700f + i * 500f, 360f + i * 120f);
                fogSpeed[i] = i == 0 ? 22f : -14f;
            }

            // mật độ hạt theo tuỳ chọn Effects; tắt nền chuyển động thì không sinh hạt
            if (!GameSettings.BgMotion) { n1 = 0; n2 = 0; }
            else { n1 = Mathf.RoundToInt(n1 * GameSettings.EffectDensity); n2 = Mathf.RoundToInt(n2 * GameSettings.EffectDensity); }
            parts = new P[n1 + n2];
            for (int i = 0; i < parts.Length; i++)
            {
                bool first = i < n1;
                parts[i] = Make(first ? k1 : k2, Color.Lerp(first ? a1 : a2, first ? b1 : b2, Random.value));
            }
        }

        P Make(Kind k, Color c)
        {
            var p = new P { kind = k, color = c };
            Image im = UIKit.Panel(area, "p", c, false);
            im.sprite = k == Kind.Leaf ? Vfx.Petal : Vfx.Dot;
            im.raycastTarget = false;
            p.img = im; p.rt = im.rectTransform;
            p.rt.anchorMin = p.rt.anchorMax = new Vector2(0f, 0f);
            p.rt.pivot = new Vector2(0.5f, 0.5f);
            p.phase = Random.value * 20f;
            return p;
        }

        Vector2 Size { get { Rect r = area.rect; return new Vector2(Mathf.Max(200f, r.width), Mathf.Max(200f, r.height)); } }

        void Respawn(P p, bool anywhere)
        {
            Vector2 s = Size;
            p.age = 0f;
            p.rot = Random.value * 360f;
            switch (p.kind)
            {
                case Kind.Leaf:
                    p.size = Random.Range(16f, 30f);
                    p.pos = new Vector2(Random.Range(0f, s.x + 300f), anywhere ? Random.Range(0f, s.y) : s.y + 30f);
                    p.vel = new Vector2(Random.Range(-120f, -45f), Random.Range(-135f, -60f));
                    p.spin = Random.Range(-160f, 160f);
                    p.alpha = Random.Range(0.55f, 0.9f);
                    p.life = 99f;
                    break;
                case Kind.Ember:
                    p.size = Random.Range(5f, 11f);
                    p.pos = new Vector2(Random.Range(0f, s.x), anywhere ? Random.Range(0f, s.y * 0.6f) : -12f);
                    p.vel = new Vector2(Random.Range(-18f, 18f), Random.Range(35f, 95f));
                    p.alpha = Random.Range(0.5f, 0.95f);
                    p.life = Random.Range(5f, 9f);
                    if (anywhere) p.age = Random.value * p.life;
                    break;
                case Kind.Wisp:
                    p.size = Random.Range(9f, 22f);
                    p.pos = new Vector2(Random.Range(0f, s.x), anywhere ? Random.Range(0f, s.y) : -20f);
                    p.vel = new Vector2(Random.Range(-10f, 10f), Random.Range(18f, 50f));
                    p.alpha = Random.Range(0.3f, 0.65f);
                    p.life = Random.Range(8f, 14f);
                    if (anywhere) p.age = Random.value * p.life;
                    break;
                case Kind.Firefly:
                    p.size = Random.Range(6f, 11f);
                    p.pos = new Vector2(Random.Range(0f, s.x), Random.Range(s.y * 0.1f, s.y * 0.8f));
                    p.vel = Vector2.zero;
                    p.alpha = Random.Range(0.6f, 1f);
                    p.life = Random.Range(7f, 13f);
                    if (anywhere) p.age = Random.value * p.life;
                    break;
                case Kind.Sparkle:
                    p.size = Random.Range(5f, 12f);
                    p.pos = new Vector2(Random.Range(0f, s.x), Random.Range(0f, s.y));
                    p.vel = Vector2.zero;
                    p.alpha = Random.Range(0.6f, 1f);
                    p.life = Random.Range(1.4f, 3.2f);
                    if (anywhere) p.age = Random.value * p.life;
                    break;
                default:
                    p.size = Random.Range(3f, 7f);
                    p.pos = new Vector2(Random.Range(0f, s.x), Random.Range(0f, s.y));
                    p.vel = new Vector2(Random.Range(-14f, 14f), Random.Range(-6f, 10f));
                    p.alpha = Random.Range(0.2f, 0.45f);
                    p.life = Random.Range(8f, 14f);
                    if (anywhere) p.age = Random.value * p.life;
                    break;
            }
        }

        bool seeded;

        void OnEnable()
        {
            motion = GameSettings.HomeIdle != 2;      // "đứng yên" trong Settings: tắt luôn chuyển động nền
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (!seeded)
            {
                if (area.rect.width < 10f) return;     // chờ layout
                seeded = true;
                for (int i = 0; i < parts.Length; i++) Respawn(parts[i], true);
                Vector2 s0 = Size;
                for (int i = 0; i < 2; i++) fog[i].anchoredPosition = new Vector2(s0.x * (0.25f + 0.5f * i), s0.y * (0.16f + 0.2f * i));
                Step(0f);
                return;
            }
            if (GameSettings.HomeIdle == 2 || !GameSettings.BgMotion) return;      // Settings: tắt chuyển động nền
            Step(dt);
        }

        void Step(float dt)
        {
            t += dt;
            Vector2 s = Size;
            if (bgRt != null)
            {
                bgRt.anchoredPosition = new Vector2(Mathf.Sin(t * 0.07f) * 26f, Mathf.Cos(t * 0.05f) * 12f);
                float z = 1.03f + 0.012f * Mathf.Sin(t * 0.045f);
                bgRt.localScale = new Vector3(z, z, 1f);
            }
            for (int i = 0; i < 2; i++)
            {
                Vector2 fp = fog[i].anchoredPosition;
                fp.x += fogSpeed[i] * dt;
                float half = fog[i].sizeDelta.x * 0.5f;
                if (fp.x - half > s.x) fp.x = -half;
                if (fp.x + half < 0f) fp.x = s.x + half;
                fog[i].anchoredPosition = fp;
            }
            for (int i = 0; i < parts.Length; i++)
            {
                P p = parts[i];
                p.age += dt;
                float a = p.alpha;
                float sz = p.size;
                switch (p.kind)
                {
                    case Kind.Leaf:
                        p.pos += p.vel * dt;
                        p.pos.x += Mathf.Sin(t * 1.3f + p.phase) * 38f * dt;
                        p.rot += p.spin * dt;
                        if (p.pos.y < -30f || p.pos.x < -40f) Respawn(p, false);
                        p.rt.localRotation = Quaternion.Euler(0f, 0f, p.rot);
                        p.rt.sizeDelta = new Vector2(sz * (0.55f + 0.45f * Mathf.Abs(Mathf.Sin(t * 2.1f + p.phase))), sz * 1.5f);   // lật như lá xoay
                        break;
                    case Kind.Ember:
                    case Kind.Wisp:
                    case Kind.Dust:
                    {
                        p.pos += p.vel * dt;
                        p.pos.x += Mathf.Sin(t * 0.9f + p.phase) * 22f * dt;
                        float k = p.age / p.life;
                        if (k >= 1f || p.pos.y > s.y + 30f) { Respawn(p, false); k = 0f; }
                        a *= Mathf.Clamp01(k * 5f) * Mathf.Clamp01((1f - k) * 2.5f);
                        if (p.kind == Kind.Ember) a *= 0.7f + 0.3f * Mathf.Sin(t * 9f + p.phase);
                        if (p.kind == Kind.Wisp) sz *= 0.8f + 0.3f * Mathf.Sin(t * 1.7f + p.phase);
                        p.rt.sizeDelta = new Vector2(sz, sz);
                        break;
                    }
                    case Kind.Firefly:
                    {
                        // bay lượn lờ theo nhiễu Perlin, chớp tắt chậm
                        float nx = Mathf.PerlinNoise(p.phase, t * 0.18f) - 0.5f, ny = Mathf.PerlinNoise(t * 0.18f, p.phase) - 0.5f;
                        p.pos += new Vector2(nx, ny) * 90f * dt;
                        p.pos.x = Mathf.Repeat(p.pos.x, s.x); p.pos.y = Mathf.Clamp(p.pos.y, 20f, s.y - 20f);
                        a *= Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 1.6f + p.phase), 2f);
                        p.rt.sizeDelta = new Vector2(sz, sz);
                        break;
                    }
                    default:    // Sparkle: loé lên rồi tắt, đổi chỗ
                    {
                        float k = p.age / p.life;
                        if (k >= 1f) { Respawn(p, false); k = 0f; }
                        float tw = Mathf.Sin(k * Mathf.PI);
                        a *= tw * tw;
                        float ss = sz * (0.5f + tw);
                        p.rt.sizeDelta = new Vector2(ss, ss);
                        break;
                    }
                }
                p.rt.anchoredPosition = p.pos;
                Color c = p.color; c.a = Mathf.Clamp01(a);
                p.img.color = c;
            }
        }
    }

    /// <summary>Trượt vào + hiện dần khi màn hình mở (các nút menu lần lượt xuất hiện).</summary>
    public class EntranceFx : MonoBehaviour
    {
        public float delay, duration = 0.38f;
        public Vector2 offset = new Vector2(-90f, 0f);
        RectTransform rt;
        CanvasGroup cg;
        Vector2 basePos;
        bool captured;
        float t;

        public static void Add(GameObject go, float delay, Vector2 offset)
        {
            var e = go.AddComponent<EntranceFx>();
            e.delay = delay; e.offset = offset;
        }

        void OnEnable()
        {
            if (rt == null) rt = GetComponent<RectTransform>();
            if (cg == null) { cg = GetComponent<CanvasGroup>(); if (cg == null) cg = gameObject.AddComponent<CanvasGroup>(); }
            if (!captured) { basePos = rt.anchoredPosition; captured = true; }
            t = -delay;
            Apply(0f);
        }

        void Update()
        {
            if (t >= duration) return;
            t += Time.unscaledDeltaTime;
            Apply(Ease.OutCubic(Mathf.Clamp01(t / duration)));
        }

        void Apply(float e)
        {
            rt.anchoredPosition = basePos + offset * (1f - e);
            cg.alpha = e;
        }
    }

    /// <summary>Lơ lửng nhẹ lên xuống (logo, thẻ nổi bật).</summary>
    public class FloatFx : MonoBehaviour
    {
        public float amplitude = 6f, speed = 1.2f;
        RectTransform rt;
        Vector2 basePos;
        bool captured;

        void OnEnable()
        {
            if (rt == null) rt = GetComponent<RectTransform>();
            if (!captured) { basePos = rt.anchoredPosition; captured = true; }
        }

        void Update()
        {
            rt.anchoredPosition = basePos + new Vector2(0f, Mathf.Sin(Time.unscaledTime * speed) * amplitude);
        }
    }

    /// <summary>Quầng sáng thở chậm (sau logo, sau thẻ "trận kế tiếp").</summary>
    public class GlowPulse : MonoBehaviour
    {
        public float min = 0.25f, max = 0.55f, speed = 1.6f;
        Graphic g;

        void Update()
        {
            if (g == null) g = GetComponent<Graphic>();
            if (g == null) return;
            Color c = g.color;
            c.a = Mathf.Lerp(min, max, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * speed));
            g.color = c;
        }
    }
}
