using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowWarrior
{
    /// <summary>
    /// Chân dung vẽ tay của đối thủ (Resources/Portraits): boss_&lt;id&gt;, mini_&lt;chương&gt;, enemy_&lt;loại&gt;.
    /// Ảnh bán thân vẽ quay mặt sang PHẢI (vũ khí / khiên chìa bên phải, tóc bay về trái), nền trong suốt, mép dưới bị cắt ngang.
    /// Chỗ nào đặt đối thủ bên phải màn (huy hiệu HUD, màn VS) phải lật gương để đối thủ nhìn vào giữa.
    /// </summary>
    public static class EnemyPortraits
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        static Sprite Load(string key)
        {
            Sprite s;
            if (cache.TryGetValue(key, out s)) return s;
            Texture2D t = Resources.Load<Texture2D>("Portraits/" + key);
            s = t != null ? Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0f), 100f) : null;
            cache[key] = s;
            return s;
        }

        /// <summary>Màu viền bóng của nhân vật chính (giống viền trong trận).</summary>
        public static readonly Color HeroRim = new Color(0.45f, 0.9f, 1f, 1f);

        /// <summary>Màu viền bóng đối thủ: thường đỏ, Elite cam, mini-boss tím, boss theo màu riêng (giống trong trận).</summary>
        public static Color TintFor(EnemySpawn sp, LevelData d)
        {
            if (sp == null) return new Color(1f, 0.33f, 0.28f, 1f);
            if (sp.type == EnemyType.Boss)
            {
                switch (d != null ? d.bossId : 1)
                {
                    case 2: return new Color(0.72f, 0.52f, 1f, 1f);
                    case 3: return new Color(0.42f, 1f, 0.45f, 1f);
                    case 4: return new Color(1f, 0.42f, 0.92f, 1f);
                    case 5: return new Color(1f, 0.78f, 0.3f, 1f);
                    default: return new Color(1f, 0.3f, 0.22f, 1f);
                }
            }
            if (sp.miniBoss) return new Color(0.82f, 0.5f, 1f, 1f);
            if (sp.elite) return new Color(1f, 0.66f, 0.25f, 1f);
            return new Color(1f, 0.33f, 0.28f, 1f);
        }

        public static Color TintFor(LevelData d) { return TintFor(d != null ? DuelRoster.OpponentFor(d) : null, d); }

        public static Sprite ForType(EnemyType t)
        {
            return Load("enemy_" + (t == EnemyType.Melee ? "melee" : t.ToString().ToLower())) ?? Load("enemy_melee");
        }

        /// <summary>Đối thủ của màn: boss chương, mini-boss, hoặc theo loại.</summary>
        public static Sprite ForLevel(LevelData d)
        {
            if (d == null) return null;
            if (d.IsBossLevel) return Load("boss_" + d.bossId) ?? Load("enemy_melee");
            EnemySpawn op = DuelRoster.OpponentFor(d);
            if (op == null) return null;
            if (op.miniBoss) { Sprite m = Load("mini_" + d.chapter); if (m != null) return m; }
            return ForType(op.type);
        }

        public static Sprite ForSpawn(EnemySpawn sp, LevelData d)
        {
            if (sp == null) return null;
            if (sp.type == EnemyType.Boss) return Load("boss_" + (d != null ? d.bossId : 1)) ?? Load("enemy_melee");
            if (sp.miniBoss && d != null) { Sprite m = Load("mini_" + d.chapter); if (m != null) return m; }
            return ForType(sp.type);
        }

        static Sprite circle, ring;

        /// <summary>Hình tròn trắng mép mịn (dùng làm mặt nạ / nền huy hiệu).</summary>
        public static Sprite Circle
        {
            get
            {
                if (circle != null) return circle;
                const int N = 128;
                var t = new Texture2D(N, N, TextureFormat.RGBA32, false);
                t.wrapMode = TextureWrapMode.Clamp;
                float R = N * 0.5f - 1f;
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float d = Mathf.Sqrt((x + 0.5f - N * 0.5f) * (x + 0.5f - N * 0.5f) + (y + 0.5f - N * 0.5f) * (y + 0.5f - N * 0.5f));
                        t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(R - d + 0.5f)));
                    }
                t.Apply();
                circle = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
                return circle;
            }
        }

        /// <summary>Vòng viền kim loại (trắng có đổ bóng, nhuộm bằng Image.color), có rãnh tối phía trong.</summary>
        public static Sprite Ring
        {
            get
            {
                if (ring != null) return ring;
                const int N = 256;
                var t = new Texture2D(N, N, TextureFormat.RGBA32, false);
                t.wrapMode = TextureWrapMode.Clamp;
                float R = N * 0.5f - 1f, r0 = R * 0.88f, rIn = R * 0.84f;
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float dx = x + 0.5f - N * 0.5f, dy = y + 0.5f - N * 0.5f;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        Color c = new Color(0f, 0f, 0f, 0f);
                        if (d >= r0 - 1f && d <= R + 1f)
                        {
                            float u = Mathf.InverseLerp(r0, R, d);              // 0 trong -> 1 ngoài
                            float light = 0.55f + 0.45f * Mathf.Sin(u * Mathf.PI); // sáng giữa dải
                            light *= 0.85f + 0.15f * (dy / R);                   // sáng phía trên
                            float a = Mathf.Clamp01(d - (r0 - 1f)) * Mathf.Clamp01(R + 1f - d);
                            c = new Color(light, light, light, a);
                        }
                        else if (d > rIn && d < r0)
                        {
                            float a = 0.75f * Mathf.Sin(Mathf.InverseLerp(rIn, r0, d) * Mathf.PI);
                            c = new Color(0.05f, 0.02f, 0.02f, a);
                        }
                        t.SetPixel(x, y, c);
                    }
                t.Apply();
                ring = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
                return ring;
            }
        }

        /// <summary>
        /// Huy hiệu đối thủ giống hệt avatar người chơi: khung vàng hoa anh đào (UI/frame_medal = AvatarFrame khoét lòng, lật gương),
        /// lòng tròn là nền hoàng hôn màu đối thủ + chân dung bóng cắt tròn. size = cỡ khung (avatar người chơi 196).
        /// Trả về gốc, img = ảnh chân dung bên trong. Lòng khung: HoleX / HoleY / HoleD (tỉ lệ cỡ khung).
        /// </summary>
        // lòng tròn của UI/frame_medal (tỉ lệ theo cỡ khung) - bản 3.19 đo lại trên vòng thép mới
        // đo trên ảnh 500 px: lòng trong suốt x 61..438, y 60..439 -> tâm (0.5, 0.5), đường kính 0.756; lấy 0.74 cho mép đĩa nằm dưới vòng
        public const float HoleX = 0.5f, HoleY = 0.5f, HoleD = 0.74f;

        public static GameObject Medallion(Transform parent, Vector2 anchor, Vector2 pos, float size, out Image img)
        {
            RectTransform root = UIKit.NewRect("EnemyMedal", parent);
            UIKit.Place(root, anchor, pos, new Vector2(size, size));
            float inner = size * HoleD;
            RectTransform hole = UIKit.NewRect("Hole", root);
            hole.anchorMin = hole.anchorMax = new Vector2(1f - HoleX, HoleY);      // lật gương theo chiều ngang
            hole.pivot = new Vector2(0.5f, 0.5f); hole.sizeDelta = new Vector2(inner, inner); hole.anchoredPosition = Vector2.zero;
            Image disc = UIKit.Panel(hole, "Disc", new Color(0.85f, 0.3f, 0.15f, 1f), false);
            disc.sprite = Circle; disc.raycastTarget = false;
            UIKit.Stretch(disc.rectTransform);
            Image maskImg = UIKit.Panel(hole, "Mask", Color.white, false);
            maskImg.sprite = Circle; maskImg.raycastTarget = false;
            UIKit.Stretch(maskImg.rectTransform);
            maskImg.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            // nền hoàng hôn: sáng ở giữa-dưới, tối dần lên trên (giống avatar người chơi)
            Image sky = UIKit.Panel(maskImg.transform, "Sky", new Color(1f, 0.85f, 0.55f, 0.55f), false);
            sky.raycastTarget = false;
            UIKit.Stretch(sky.rectTransform);
            Sprite painted = SkySprite();
            if (painted != null) { sky.sprite = painted; sky.color = Color.white; }      // trời bình minh vẽ tay thay đĩa màu phẳng
            else { sky.sprite = UIStyle.VerticalFade; sky.rectTransform.localScale = new Vector3(1f, -1f, 1f); }
            img = UIKit.Panel(maskImg.transform, "Bust", Color.white, false);
            img.raycastTarget = false; img.preserveAspect = true;
            Texture2D ft = Resources.Load<Texture2D>("UI/frame_medal");
            if (ft != null)
            {
                Image fr = UIKit.Panel(root, "Ring", Color.white, false);
                fr.sprite = Sprite.Create(ft, new Rect(0, 0, ft.width, ft.height), new Vector2(0.5f, 0.5f), 100f);
                fr.raycastTarget = false;
                UIKit.Stretch(fr.rectTransform);
                fr.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            }
            else
            {
                Image rg = UIKit.Panel(hole, "Ring", new Color(0.92f, 0.72f, 0.36f, 1f), false);
                rg.sprite = Ring; rg.raycastTarget = false;
                UIKit.Stretch(rg.rectTransform);
                rg.rectTransform.offsetMin = new Vector2(-8f, -8f); rg.rectTransform.offsetMax = new Vector2(8f, 8f);
            }
            return root.gameObject;
        }
        /// <summary>
        /// Avatar người chơi dựng cùng kiểu huy hiệu với đối thủ (vòng thép mới + nền hoàng hôn + bóng đen viền xanh),
        /// thay ảnh AvatarFrame cũ (samurai đội nón trên mặt trời đỏ, hoa anh đào). Bóng lấy nửa trên tư thế theo vũ khí đang cầm.
        /// </summary>
        public static GameObject HeroMedallion(Transform parent, Vector2 anchor, Vector2 pos, float size)
        {
            Image img;
            GameObject m = Medallion(parent, anchor, pos, size, out img);
            m.name = "HeroMedal";
            FitHero(img, size);
            Transform d = m.transform.Find("Hole/Disc");
            if (d != null) d.GetComponent<Image>().color = new Color(0.93f, 0.5f, 0.28f, 1f);
            return m;
        }

        static Sprite skySprite; static bool skyTried;
        /// <summary>Nền trời bình minh vẽ tay trong lòng huy hiệu (UI/medal_sky, cắt từ ảnh sân khấu nhân vật).</summary>
        static Sprite SkySprite()
        {
            if (skyTried) return skySprite;
            skyTried = true;
            Texture2D t = Resources.Load<Texture2D>("UI/medal_sky");
            if (t != null) skySprite = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
            return skySprite;
        }

        static readonly System.Collections.Generic.Dictionary<string, Sprite> busts =new System.Collections.Generic.Dictionary<string, Sprite>();
        static readonly System.Collections.Generic.Dictionary<string, float> HeadX = new System.Collections.Generic.Dictionary<string, float>
        {
            { "hero", 0.43f }, { "hero_sword", 0.43f }, { "hero_dagger", 0.54f }, { "hero_gloves", 0.52f }, { "hero_greatsword", 0.53f },
            { "hero_kusarigama", 0.49f }, { "hero_spear", 0.435f }, { "hero_staff", 0.5f }
        };

        /// <summary>
        /// Đặt bóng nhân vật vào lòng huy hiệu. Có tượng bán thân vẽ riêng (Portraits/hero_bust: đầu nghiêng phải, dải băng đô bay)
        /// thì phóng to hơn lòng tròn, đầu vào giữa, mép cắt dưới chìm khuất sau vòng; không có thì dùng nửa trên tư thế theo vũ khí.
        /// </summary>
        public static void FitHero(Image img, float medalSize)
        {
            if (img == null) return;
            float hole = medalSize * HoleD;
            Sprite b = PaintedBust();
            if (b != null)
            {
                img.sprite = b;
                float h = hole * 0.88f, w = h * b.rect.width / b.rect.height;
                RectTransform r = img.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0.5f, 0f); r.pivot = new Vector2(0.5f, 0f);
                r.sizeDelta = new Vector2(w, h);
                r.anchoredPosition = new Vector2(-w * 0.07f, -hole * 0.07f);     // đầu ở ~0.6 bề ngang ảnh -> dời trái cho vào giữa
                img.color = HeroRim;
                return;
            }
            Sprite bust = HeroBust();
            if (bust != null) { FitBust(img, bust, hole); img.color = HeroRim; }
        }

        static Sprite paintedBust; static bool paintedTried;
        static Sprite PaintedBust()
        {
            if (paintedTried) return paintedBust;
            paintedTried = true;
            Texture2D t = Resources.Load<Texture2D>("Portraits/hero_bust");
            if (t != null) paintedBust = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0f), 100f);
            return paintedBust;
        }

        /// <summary>Đầu + vai từ chân dung toàn thân hero_&lt;vũ khí&gt; (cắt khung vuông nửa trên, đầu nằm giữa).</summary>
        public static Sprite HeroBust()
        {
            string kind = "";
            var gm = GameManager.I;
            if (gm != null && gm.Progress != null)
            {
                ItemData w = gm.Items.Find(gm.Progress.EquippedId(ItemSlot.Weapon));
                if (w != null) kind = w.weaponKind.ToString().ToLower();
            }
            Sprite s;
            if (busts.TryGetValue(kind, out s)) return s;
            Texture2D tex = kind.Length > 0 ? Resources.Load<Texture2D>("Portraits/hero_" + kind) : null;
            if (tex == null) tex = Resources.Load<Texture2D>("Portraits/hero");
            if (tex != null)
            {
                // tâm đầu theo chiều ngang (đo trên ảnh: trung vị điểm đen ở 16% trên cùng) - mỗi tư thế đầu lệch một chút
                float hx;
                if (!HeadX.TryGetValue(tex.name, out hx)) hx = 0.5f;
                float side = Mathf.Min(tex.width, tex.height * 0.42f);
                float x = Mathf.Clamp(tex.width * hx - side * 0.5f, 0f, tex.width - side);
                float y = Mathf.Max(0f, tex.height - side - tex.height * 0.01f);
                s = Sprite.Create(tex, new Rect(x, y, side, side), new Vector2(0.5f, 0f), 100f);
            }
            busts[kind] = s;
            return s;
        }

        /// <summary>Đặt ảnh bán thân vào trong huy hiệu: neo đáy giữa, cao hơn huy hiệu một chút để mặt nằm giữa vòng.</summary>
        public static void FitBust(Image img, Sprite sp, float size)
        {
            img.sprite = sp;
            img.color = Color.white;
            float h = size * 0.8f, w = h * sp.rect.width / sp.rect.height;
            RectTransform r = img.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0f); r.pivot = new Vector2(0.5f, 0f);
            r.sizeDelta = new Vector2(w, h);
            r.anchoredPosition = new Vector2(size * 0.02f, -size * 0.02f);
        }

        /// <summary>
        /// Đặt chân dung vào khung chữ nhật có mặt nạ (cắt gọn trong khung), kèm dải tối mờ dần phía trái cho chữ dễ đọc.
        /// size = kích thước vùng, h = chiều cao ảnh (ảnh neo đáy-phải), shiftX dịch ảnh sang phải (âm = trái).
        /// </summary>
        public static Image Frame(Transform parent, Sprite sp, Color tint, Vector2 anchor, Vector2 pos, Vector2 size, float h, float shiftX, bool locked, float fade = 0.75f)
        {
            RectTransform box = UIKit.NewRect("Portrait", parent);
            UIKit.Place(box, anchor, pos, size);
            box.gameObject.AddComponent<RectMask2D>();
            if (sp == null) return null;
            Image im = UIKit.Panel(box, "Img", Color.white, false);
            im.sprite = sp; im.preserveAspect = true; im.raycastTarget = false;
            float w = h * sp.rect.width / sp.rect.height;
            RectTransform r = im.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(1f, 0f); r.pivot = new Vector2(1f, 0f);
            r.sizeDelta = new Vector2(w, h); r.anchoredPosition = new Vector2(shiftX, 0f);
            im.color = locked ? new Color(0.32f, 0.3f, 0.34f, 0.85f) : tint;
            if (fade > 0f)
            {
                // dải mờ cũ (0 -> 55% chiều ngang, mờ rất nhanh) gần như không che được viền sáng của chân dung
                // -> viền tím / đỏ chạy ngang qua chữ "Level 25", tên đối thủ. Giờ: nửa trái tối đều, rồi mờ dần tới 85%.
                float a = fade * 0.85f;
                Image pl = UIKit.Panel(box, "Plate", new Color(0f, 0f, 0f, a), false);
                pl.raycastTarget = false;
                pl.rectTransform.anchorMin = new Vector2(0f, 0f); pl.rectTransform.anchorMax = new Vector2(0.48f, 1f);
                pl.rectTransform.offsetMin = Vector2.zero; pl.rectTransform.offsetMax = Vector2.zero;
                Image f = UIKit.Panel(box, "Fade", new Color(0f, 0f, 0f, a), false);
                f.sprite = UIStyle.HorizontalFade; f.raycastTarget = false;
                f.rectTransform.anchorMin = new Vector2(0.48f, 0f); f.rectTransform.anchorMax = new Vector2(0.85f, 1f);
                f.rectTransform.offsetMin = Vector2.zero; f.rectTransform.offsetMax = Vector2.zero;
            }
            return im;
        }
    }
}
