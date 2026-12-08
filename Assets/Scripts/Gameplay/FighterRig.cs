using System;
using System.Collections.Generic;
using UnityEngine;
using static ShadowWarrior.RigPoly;

namespace ShadowWarrior
{
    /// <summary>
    /// Nhân vật bóng đen dựng bằng code: thân/đầu/tay/chân + vũ khí cầm tay, IK hai khớp, viền sáng, vệt chém.
    /// Gắn vào cùng GameObject với VisualMotion/HitFlash; vẽ dưới Visual nên lật hướng/squash vẫn hoạt động.
    /// </summary>
    public class FighterRig : MonoBehaviour
    {
        public Action<int> onHit;                 // số thứ tự đòn trong clip (0,1,2...)
        public RigStyle style;
        public RigWeapon weapon;
        public int variant;                       // boss id

        class Part
        {
            public Transform t;
            public SpriteRenderer fill, rim;
            public bool sliced, far, img;
        }

        const float LegA = 0.46f, LegB = 0.46f, ArmA = 0.38f, ArmB = 0.38f, TorsoLen = 0.62f;
        static readonly Color NearCol = new Color(0.03f, 0.03f, 0.05f, 1f);
        static readonly Color FarCol = new Color(0.1f, 0.11f, 0.15f, 1f);

        Transform visual, root;
        HitFlash hitFlash;
        RigWeaponDef def;
        Color rimCol;
        float bulk = 1f, headR = 0.17f, rimW = 0.03f;
        int baseOrder = 10;

        Part hipsP, sheathP;
        bool imgMode;
        bool sheetMode;
        SpriteRenderer shMain;
        SpriteRenderer[] shRim = new SpriteRenderer[8];
        float sheetU, sheetHit = 0.5f, shTime;
        static readonly Vector2[] RimOff = { new Vector2(0.06f, 0f), new Vector2(-0.06f, 0f), new Vector2(0f, 0.06f), new Vector2(0f, -0.06f), new Vector2(0.042f, 0.042f), new Vector2(-0.042f, 0.042f), new Vector2(0.042f, -0.042f), new Vector2(-0.042f, -0.042f) };
        Part torso, head, tail1, tail2, capeP, cloth, pauldPF, pauldPB, kneePF, kneePB;
        SpriteRenderer shadowSr;
        Part uArmF, lArmF, uArmB, lArmB, thF, shF, thB, shB, handF, handB, bootF, bootB, itemA, itemB;
        Part[] chainSeg = new Part[6];
        Part chainWeight, strBow1, strBow2, arrow;
        readonly List<Part> all = new List<Part>();
        readonly List<Part> extras = new List<Part>();
        TrailRenderer trail;
        Transform tipT;

        // trạng thái phát
        string mode = "Idle";
        RigClip clip;
        float clipU, clipDur = 0.5f, hitOverride = -1f;
        bool clipHold;
        int firedHits;
        Pose cur, blendFrom;
        float blendT = 1f, blendDur = 0.07f;
        float runPhase, time, wobble;
        Vector3 lastPos;
        float vx, vy;
        bool built;
        float heightScale = 1f;
        //                                            -   Brute Duelist Marksman Caster Final
        // = chiều cao đứng (khung IDLE, pixel có hình) của người chơi / của boss, đo từ Resources/Sheet: 1.433 / 1.653, 1.759, 1.810, 1.665, 1.765
        static readonly float[] BossSize = { 1f, 0.867f, 0.815f, 0.792f, 0.861f, 0.812f };

        public bool IsReady { get { return built; } }


        /// <summary>Quái dùng bộ hoạt ảnh vũ khí của người chơi (SPEAR_*, GREATSWORD_*...) nhưng giữ viền đỏ của quái.</summary>
        public bool weaponSheets;
        bool WS { get { return style == RigStyle.Player || weaponSheets; } }

        public static FighterRig Attach(GameObject go, Transform visual, RigStyle style, RigWeapon weapon, float height, int variant = 0, bool weaponSheets = false)
        {
            var r = go.GetComponent<FighterRig>();
            if (r == null) r = go.AddComponent<FighterRig>();
            r.style = style; r.variant = variant; r.weaponSheets = weaponSheets;
            r.Build(visual, weapon, height);
            return r;
        }

        // ---------------------------------------------------------------- build
        void Build(Transform vis, RigWeapon w, float height)
        {
            visual = vis;
            hitFlash = GetComponent<HitFlash>();
            var rl = GetComponent<RimLight>();
            if (rl != null) rl.enabled = false;
            var anim = GetComponent<Animator>();
            if (anim != null) anim.enabled = false;
            if (hitFlash != null && hitFlash.main != null) { hitFlash.main.sprite = null; }
            if (hitFlash != null && hitFlash.flash != null) hitFlash.flash.sprite = null;
            visual.localPosition = Vector3.zero;

            // boss cao bằng người chơi. Mỗi bộ hình boss vẽ to nhỏ khác nhau -> hệ số riêng (đo bằng chế độ test bosses)
            heightScale = Mathf.Max(0.3f, height / 2f * (style == RigStyle.Boss ? BossSize[Mathf.Clamp(variant, 0, BossSize.Length - 1)] : 1f));
            bool cb = GameSettings.ColorBlind;
            rimCol = style == RigStyle.Player ? (cb ? new Color(0.45f, 0.85f, 1f, 0.95f) : new Color(0.55f, 0.92f, 1f, 0.95f))
                                              : (cb ? new Color(1f, 0.75f, 0.2f, 0.95f) : new Color(1f, 0.42f, 0.3f, 0.9f));
            if (style == RigStyle.Boss)
            {
                Color bc;
                switch (variant)
                {
                    case 2: bc = new Color(0.62f, 0.5f, 1f, 1f); break;
                    case 3: bc = new Color(0.4f, 1f, 0.5f, 1f); break;
                    case 4: bc = new Color(0.8f, 0.4f, 1f, 1f); break;
                    case 5: bc = new Color(1f, 0.3f, 0.12f, 1f); break;
                    default: bc = new Color(1f, 0.3f, 0.35f, 1f); break;
                }
                rimCol = cb ? new Color(1f, 0.8f, 0.25f, 1f) : bc;
            }

            switch (style)
            {
                case RigStyle.Rusher: bulk = 0.94f; break;
                case RigStyle.Shield: bulk = 1.22f; break;
                case RigStyle.Boss:
                    bulk = variant == 2 ? 0.98f : (variant == 3 ? 1.02f : (variant == 4 ? 1.0f : (variant == 5 ? 1.22f : 1.2f)));
                    headR = 0.18f; break;
                case RigStyle.Caster: bulk = 0.98f; break;
                case RigStyle.Archer: bulk = 0.96f; break;
                default: bulk = 1.06f; break;
            }

            var rg = new GameObject("Rig");
            rg.layer = gameObject.layer;
            root = rg.transform;
            root.SetParent(visual, false);
            root.localScale = Vector3.one * heightScale;

            BuildBody();
            SetWeapon(w);
            if (((style == RigStyle.Player || style == RigStyle.Grunt || style == RigStyle.Rusher) && SheetLib.Ready()) || (style == RigStyle.Archer && SheetLib.Has("ARCHER_IDLE")) || (style == RigStyle.Caster && SheetLib.Has("CASTER_IDLE")) || (style == RigStyle.Shield && SheetLib.Has("SHIELD_IDLE")) || (style == RigStyle.Boss && SheetLib.Has("BOSS_IDLE"))) BuildSheet();
            built = true;
        }

        Part Mk(string name, Sprite fillS, Sprite rimS, bool far, int order, bool sliced, bool noRim = false)
        {
            var go = new GameObject(name);
            go.layer = gameObject.layer;
            go.transform.SetParent(root, false);
            var p = new Part { t = go.transform, far = far, sliced = sliced };
            p.fill = go.AddComponent<SpriteRenderer>();
            p.fill.sprite = fillS;
            p.fill.sortingOrder = baseOrder + order;
            if (sliced) p.fill.drawMode = SpriteDrawMode.Sliced;
            if (!noRim)
            {
                var rgo = new GameObject("r");
                rgo.layer = gameObject.layer;
                rgo.transform.SetParent(go.transform, false);
                p.rim = rgo.AddComponent<SpriteRenderer>();
                p.rim.sprite = rimS;
                p.rim.sortingOrder = baseOrder - 2;
                if (sliced) p.rim.drawMode = SpriteDrawMode.Sliced;
            }
            all.Add(p);
            return p;
        }

        Part MkCap(string name, float thick, bool far, int order, bool noRim = false)
        {
            return Mk(name, Capsule(thick), noRim ? null : Capsule(thick + rimW * 2f), far, order, true, noRim);
        }

        Part MkPoly(string key, Vector2[][] polys, bool far, int order)
        {
            return Mk(key, Shape(key, polys, 0f), Shape(key, polys, rimW), far, order, false);
        }

        static readonly Dictionary<string, Sprite> imgCache = new Dictionary<string, Sprite>();

        static Sprite ImgSprite(string name, float px, float py, float ppu)
        {
            string key = name + "|" + px + "|" + py + "|" + ppu;
            Sprite sp;
            if (imgCache.TryGetValue(key, out sp) && sp != null) return sp;
            var ta = Resources.Load<TextAsset>("RigParts/" + name);
            if (ta == null) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(ta.bytes)) return null;
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(px, py), ppu, 0, SpriteMeshType.FullRect);
            imgCache[key] = sp;
            return sp;
        }

        Part MkImg(string name, string file, float px, float py, float ppu, float rot, bool far, int order, bool flipX = false)
        {
            Sprite sp = ImgSprite(file, px, py, ppu);
            var go = new GameObject(name);
            go.layer = gameObject.layer;
            go.transform.SetParent(root, false);
            var child = new GameObject("i");
            child.layer = gameObject.layer;
            child.transform.SetParent(go.transform, false);
            child.transform.localRotation = Quaternion.Euler(0f, 0f, rot);
            var p = new Part { t = go.transform, far = far, img = true };
            p.fill = child.AddComponent<SpriteRenderer>();
            p.fill.sprite = sp;
            p.fill.flipX = flipX;
            p.fill.sortingOrder = baseOrder + order;
            all.Add(p);
            return p;
        }

        void BuildBossImg()
        {
            imgMode = true;
            const string f = "b1_";
            capeP = MkImg("cape", f + "scarf", 0.95f, 0.9f, 560f, 0f, true, 1, true);
            hipsP = MkImg("hips", f + "hips", 0.5f, 0.9f, 560f, 0f, false, 2);
            torso = MkImg("torso", f + "torso", 0.5f, 0.07f, 450f, 0f, false, 2);
            head = MkImg("head", f + "head", 0.55f, 0.4f, 760f, 0f, false, 4);

            bootB = MkImg("bootB", f + "foot", 0.4f, 0.05f, 600f, 0f, true, 0);
            handB = MkImg("handB", f + "hand", 0.1f, 0.5f, 800f, 0f, true, 0);
            uArmB = MkImg("uarmB", f + "uarm", 0.5f, 0.88f, 600f, 90f, true, 0);
            lArmB = MkImg("farmB", f + "farm", 0.5f, 0.93f, 620f, 90f, true, 0);
            thB = MkImg("thighB", f + "thigh", 0.5f, 0.92f, 520f, 90f, true, 0);
            shB = MkImg("shinB", f + "shin", 0.5f, 0.92f, 552f, 90f, true, 0);

            thF = MkImg("thighF", f + "thigh", 0.5f, 0.92f, 520f, 90f, false, 3);
            shF = MkImg("shinF", f + "shin", 0.5f, 0.92f, 552f, 90f, false, 3);
            bootF = MkImg("bootF", f + "foot", 0.4f, 0.05f, 600f, 0f, false, 3);
            uArmF = MkImg("uarmF", f + "uarm", 0.5f, 0.88f, 600f, 90f, false, 5);
            lArmF = MkImg("farmF", f + "farm", 0.5f, 0.93f, 620f, 90f, false, 5);
            handF = MkImg("handF", f + "hand", 0.1f, 0.5f, 800f, 0f, false, 5);

            var sg = new GameObject("Shadow");
            sg.layer = gameObject.layer;
            sg.transform.SetParent(root, false);
            sg.transform.localPosition = new Vector3(0f, 0.01f, 0f);
            sg.transform.localScale = new Vector3(1.2f, 0.16f, 1f);
            shadowSr = sg.AddComponent<SpriteRenderer>();
            shadowSr.sprite = Vfx.Dot;
            shadowSr.sortingOrder = baseOrder - 4;
        }

        void BuildImgBody()
        {
            if (style == RigStyle.Boss) { BuildBossImg(); return; }
            imgMode = true;
            bool en = style != RigStyle.Player;
            bool ar = style == RigStyle.Archer;
            bool wr = en && !ar;
            string f = ar ? "a_" : (en ? "e_" : "");
            if (!en) sheathP = MkImg("sheath", f + "sheath", 0.04f, 0.5f, 560f, 25f, true, 1, true);
            else if (ar) sheathP = MkImg("sheath", f + "sheath", 0.5f, 0.5f, 640f, 0f, true, 1);
            else if (wr) sheathP = MkImg("sheath", f + "sheath", 0.04f, 0.5f, 560f, 25f, true, 1, true);
            tail1 = en ? MkImg("scarf", f + "scarf", 0.95f, wr ? 0.68f : 0.9f, ar ? 820f : (wr ? 720f : 760f), 0f, true, 1, true) : MkImg("scarf", "scarf", 0.95f, 0.68f, 560f, 0f, true, 1, true);
            hipsP = en ? MkImg("hips", f + "hips", 0.5f, 0.93f, wr ? 600f : 560f, 0f, false, 2) : MkImg("hips", "hips", 0.5f, 0.9f, 560f, 0f, false, 2);
            torso = MkImg("torso", f + "torso", 0.45f, 0.08f, (wr ? 480f : (en ? 440f : 480f)), 0f, false, 2);
            head = en ? MkImg("head", f + "head", wr ? 0.6f : 0.55f, wr ? 0.28f : 0.38f, ar ? 720f : (wr ? 720f : 760f), 0f, false, 4) : MkImg("head", "head", 0.58f, 0.3f, 640f, 0f, false, 4);

            float pTh = en ? 630f : 520f, pSh = en ? 585f : 500f, pUa = en ? 650f : 640f, pFa = en ? 580f : 610f, pFt = en ? 520f : 640f, pHd = en ? 700f : 900f;
            if (ar) { pTh = 570f; pSh = 580f; pUa = 650f; pFa = 685f; pFt = 620f; pHd = 950f; }
            if (wr) { pTh = 555f; pSh = 550f; pUa = 675f; pFa = 635f; pFt = 580f; pHd = 920f; }
            float yTh = 0.93f, yUa = (en && !wr) ? 0.88f : 0.9f, xFt = (en && !wr) ? 0.35f : 0.25f, yFt = 0.05f, xHd = (en && !wr) ? 0.1f : 0.12f, yHd = (en && !wr) ? 0.5f : 0.3f;

            bootB = MkImg("bootB", f + "foot", xFt, yFt, pFt, 0f, true, 0);
            handB = MkImg("handB", f + "hand", xHd, yHd, pHd, 0f, true, 0);
            uArmB = MkImg("uarmB", f + "uarm", 0.5f, yUa, pUa, 90f, true, 0);
            lArmB = MkImg("farmB", f + "farm", 0.5f, 0.93f, pFa, 90f, true, 0);
            thB = MkImg("thighB", f + "thigh", 0.5f, yTh, pTh, 90f, true, 0);
            shB = MkImg("shinB", f + "shin", 0.5f, 0.92f, pSh, 90f, true, 0);

            thF = MkImg("thighF", f + "thigh", 0.5f, yTh, pTh, 90f, false, 3);
            shF = MkImg("shinF", f + "shin", 0.5f, 0.92f, pSh, 90f, false, 3);
            bootF = MkImg("bootF", f + "foot", xFt, yFt, pFt, 0f, false, 3);
            uArmF = MkImg("uarmF", f + "uarm", 0.5f, yUa, pUa, 90f, false, 5);
            lArmF = MkImg("farmF", f + "farm", 0.5f, 0.93f, pFa, 90f, false, 5);
            handF = MkImg("handF", f + "hand", xHd, yHd, pHd, 0f, false, 5);

            var sg = new GameObject("Shadow");
            sg.layer = gameObject.layer;
            sg.transform.SetParent(root, false);
            sg.transform.localPosition = new Vector3(0f, 0.01f, 0f);
            sg.transform.localScale = new Vector3(1.0f * bulk, 0.16f, 1f);
            shadowSr = sg.AddComponent<SpriteRenderer>();
            shadowSr.sprite = Vfx.Dot;
            shadowSr.sortingOrder = baseOrder - 4;
        }

        void BuildBody()
        {
            if ((style == RigStyle.Player || style == RigStyle.Grunt || style == RigStyle.Rusher || style == RigStyle.Archer || (style == RigStyle.Boss && variant == 1)) && Resources.Load<TextAsset>(style == RigStyle.Player ? "RigParts/torso" : (style == RigStyle.Boss ? "RigParts/b1_torso" : (style == RigStyle.Archer ? "RigParts/a_torso" : "RigParts/e_torso"))) != null) { BuildImgBody(); return; }
            float b = bulk;
            // thân
            var tp = new List<Vector2[]>();
            tp.Add(P(-0.16f * b, -0.08f, 0.16f * b, -0.08f, 0.2f * b, 0.05f, 0.14f * b, 0.2f, 0.235f * b, 0.42f, 0.24f * b, 0.56f, 0.1f * b, 0.68f, -0.08f * b, 0.68f, -0.22f * b, 0.58f, -0.25f * b, 0.4f, -0.15f * b, 0.2f, -0.2f * b, 0.05f));
            tp.Add(P(-0.07f, 0.6f, 0.08f, 0.6f, 0.08f, 0.8f, -0.07f, 0.8f));   // cổ
            if (style != RigStyle.Caster && style != RigStyle.Boss && style != RigStyle.Shield)
                tp.Add(P(0.06f * b, 0.02f, 0.22f * b, -0.01f, 0.3f * b, -0.28f, 0.16f * b, -0.34f, 0.07f * b, -0.18f));   // khố trước
            switch (style)
            {
                case RigStyle.Player:
                    tp.Add(P(-0.16f, 0.5f, -0.04f, 0.58f, 0.1f, 0.2f, -0.04f, 0.1f));   // vạt áo chéo
                    tp.Add(P(-0.2f, 0.12f, -0.27f, 0.1f, -0.52f, 0.98f, -0.45f, 1.03f));   // bao kiếm sau lưng
                    tp.Add(P(-0.45f, 0.96f, -0.36f, 1.06f, -0.52f, 1.14f, -0.57f, 1.02f));   // chuôi kiếm
                    break;
                case RigStyle.Grunt:
                    tp.Add(P(-0.05f, 0.5f, 0.22f, 0.5f, 0.24f, 0.36f, 0.04f, 0.4f));   // giáp vai
                    break;
                case RigStyle.Archer:
                    tp.Add(P(-0.32f, 0.12f, -0.2f, 0.06f, -0.08f, 0.58f, -0.18f, 0.66f));   // bao tên
                    tp.Add(P(-0.17f, 0.64f, -0.1f, 0.78f, -0.22f, 0.74f));
                    break;
                case RigStyle.Rusher:
                    break;
                case RigStyle.Shield:
                    tp.Add(P(-0.14f, 0.5f, 0.3f, 0.52f, 0.3f, 0.32f, 0.08f, 0.36f));   // vai to
                    break;
                case RigStyle.Caster:
                    tp.Add(P(-0.26f, 0.05f, 0.28f, 0.05f, 0.4f, -0.58f, -0.42f, -0.62f));   // áo choàng dài
                    break;
                case RigStyle.Boss:
                    if (variant == 2)          // sát thủ: áo bó, khố dài xẻ, đai chéo
                    {
                        tp.Add(P(0.04f, 0.02f, 0.2f, -0.02f, 0.3f, -0.42f, 0.14f, -0.5f, 0.06f, -0.3f));
                        tp.Add(P(-0.04f, 0.0f, -0.2f, -0.02f, -0.3f, -0.36f, -0.12f, -0.44f));
                        tp.Add(P(-0.16f, 0.52f, -0.02f, 0.6f, 0.12f, 0.16f, -0.02f, 0.08f));
                    }
                    else if (variant == 3)     // thợ săn: bao tên, vai da
                    {
                        tp.Add(P(-0.34f, 0.1f, -0.2f, 0.04f, -0.06f, 0.6f, -0.2f, 0.7f));
                        tp.Add(P(-0.19f, 0.66f, -0.1f, 0.84f, -0.26f, 0.78f));
                        tp.Add(P(0.02f, 0.54f, 0.22f, 0.62f, 0.26f, 0.48f, 0.06f, 0.44f));
                        tp.Add(P(0.06f * b, 0.02f, 0.24f * b, -0.01f, 0.3f * b, -0.34f, 0.14f * b, -0.4f, 0.05f * b, -0.2f));
                    }
                    else if (variant == 4)     // pháp sư: áo choàng dài chấm đất
                    {
                        tp.Add(P(-0.28f, 0.05f, 0.3f, 0.05f, 0.44f, -0.62f, 0.2f, -0.74f, 0.0f, -0.6f, -0.2f, -0.76f, -0.46f, -0.64f));
                        tp.Add(P(0.02f, 0.54f, 0.22f, 0.64f, 0.28f, 0.5f, 0.06f, 0.44f));
                    }
                    else if (variant == 5)     // ma vương: giáp gai khổng lồ
                    {
                        tp.Add(P(0.02f, 0.54f, 0.28f, 0.7f, 0.38f, 0.52f, 0.32f, 0.4f, 0.06f, 0.44f));
                        tp.Add(P(0.24f, 0.68f, 0.38f, 1.0f, 0.18f, 0.7f));
                        tp.Add(P(0.3f, 0.6f, 0.52f, 0.78f, 0.34f, 0.52f));
                        tp.Add(P(-0.02f, 0.54f, -0.3f, 0.7f, -0.4f, 0.5f, -0.34f, 0.38f, -0.06f, 0.44f));
                        tp.Add(P(-0.26f, 0.68f, -0.4f, 1.0f, -0.2f, 0.7f));
                        tp.Add(P(-0.2f, 0.0f, 0.24f, 0.0f, 0.3f, -0.34f, 0.12f, -0.44f, 0.0f, -0.3f, -0.14f, -0.46f, -0.3f, -0.34f));
                    }
                    else                       // 1 - thú dữ: giáp vai gai, váy giáp
                    {
                        tp.Add(P(0.04f, 0.54f, 0.24f, 0.66f, 0.3f, 0.54f, 0.26f, 0.44f, 0.06f, 0.46f));
                        tp.Add(P(0.22f, 0.64f, 0.34f, 0.88f, 0.16f, 0.66f));
                        tp.Add(P(-0.04f, 0.54f, -0.26f, 0.66f, -0.32f, 0.52f, -0.28f, 0.42f, -0.06f, 0.46f));
                        tp.Add(P(-0.22f, 0.64f, -0.36f, 0.88f, -0.16f, 0.66f));
                        tp.Add(P(-0.2f, 0.0f, 0.22f, 0.0f, 0.26f, -0.3f, 0.0f, -0.36f, -0.26f, -0.3f));
                    }
                    break;
            }
            torso = MkPoly("torso" + style + (style == RigStyle.Boss ? variant : 0) + b, tp.ToArray(), false, 2);

            var hp = new List<Vector2[]>();
            hp.Add(E(0f, 0f, headR * 0.94f, headR * 1.03f, 18));
            hp.Add(E(headR * 0.2f, -headR * 0.5f, headR * 0.68f, headR * 0.5f, 12));                 // hàm
            hp.Add(P(headR * 0.8f, 0.03f, headR * 1.22f, -0.025f, headR * 0.85f, -0.06f));            // mũi
            switch (style)
            {
                case RigStyle.Player:
                    hp.Add(P(-0.12f, 0.12f, -0.36f, 0.24f, -0.28f, 0.07f, -0.4f, -0.04f, -0.14f, -0.04f));   // tóc xõa
                    hp.Add(P(-0.17f, 0.04f, 0.17f, 0.06f, 0.17f, 0.1f, -0.17f, 0.1f));    // băng trán
                    break;
                case RigStyle.Grunt:
                    hp.Add(P(-0.2f, 0.02f, -0.15f, 0.2f, 0f, 0.26f, 0.15f, 0.2f, 0.22f, 0.02f));  // mũ
                    break;
                case RigStyle.Archer:
                    hp.Add(P(-0.24f, -0.12f, -0.12f, 0.22f, 0.04f, 0.36f, 0.18f, 0.16f, 0.2f, -0.04f));  // mũ trùm nhọn
                    break;
                case RigStyle.Rusher:
                    hp.Add(P(-0.15f, 0.08f, -0.2f, 0.34f, -0.06f, 0.18f, 0.02f, 0.4f, 0.1f, 0.18f, 0.22f, 0.3f, 0.18f, 0.06f));  // tóc dựng
                    break;
                case RigStyle.Shield:
                    hp.Add(P(-0.22f, 0.02f, -0.18f, 0.24f, 0f, 0.3f, 0.18f, 0.24f, 0.24f, 0.02f));
                    hp.Add(P(-0.03f, 0.28f, 0.03f, 0.28f, 0.05f, 0.46f, -0.05f, 0.46f));  // mào mũ
                    break;
                case RigStyle.Caster:
                    hp.Add(P(-0.27f, -0.16f, -0.16f, 0.26f, 0.02f, 0.44f, 0.2f, 0.18f, 0.22f, -0.08f));  // mũ trùm cao
                    break;
                case RigStyle.Boss:
                    if (variant == 2)          // sát thủ: mũ trùm + tóc buộc
                    {
                        hp.Add(P(-0.22f, -0.14f, -0.14f, 0.2f, 0.02f, 0.26f, 0.16f, 0.14f, 0.2f, 0.0f));
                        hp.Add(P(-0.14f, 0.1f, -0.44f, 0.16f, -0.34f, 0.0f, -0.4f, -0.12f, -0.14f, -0.04f));
                    }
                    else if (variant == 3)     // thợ săn: mũ trùm nhọn + lông vũ
                    {
                        hp.Add(P(-0.26f, -0.14f, -0.14f, 0.24f, 0.06f, 0.4f, 0.2f, 0.16f, 0.22f, -0.02f));
                        hp.Add(P(-0.06f, 0.26f, -0.3f, 0.56f, -0.16f, 0.3f));
                        hp.Add(P(-0.1f, 0.24f, -0.42f, 0.46f, -0.2f, 0.22f));
                    }
                    else if (variant == 4)     // pháp sư: vương miện gai
                    {
                        hp.Add(P(-0.2f, 0.1f, -0.2f, 0.4f, -0.1f, 0.22f, -0.04f, 0.5f, 0.04f, 0.24f, 0.12f, 0.46f, 0.18f, 0.12f));
                        hp.Add(P(-0.22f, -0.1f, -0.2f, 0.12f, 0.2f, 0.1f, 0.2f, -0.1f));
                    }
                    else if (variant == 5)     // ma vương: sừng cao cong
                    {
                        hp.Add(P(-0.1f, 0.14f, -0.38f, 0.5f, -0.26f, 0.84f, -0.12f, 0.46f, -0.02f, 0.3f));
                        hp.Add(P(0.06f, 0.14f, 0.36f, 0.52f, 0.28f, 0.86f, 0.12f, 0.46f, 0.1f, 0.3f));
                        hp.Add(P(-0.2f, 0.02f, -0.14f, 0.2f, 0.14f, 0.2f, 0.2f, 0.02f));
                    }
                    else
                    {
                        hp.Add(P(-0.1f, 0.14f, -0.3f, 0.5f, -0.04f, 0.36f));   // sừng
                        hp.Add(P(0.06f, 0.14f, 0.3f, 0.52f, 0.1f, 0.34f));
                        hp.Add(P(-0.2f, 0.02f, -0.14f, 0.2f, 0.14f, 0.2f, 0.2f, 0.02f));
                    }
                    break;
            }
            head = MkPoly("head" + style + (style == RigStyle.Boss ? variant : 0) + headR, hp.ToArray(), false, 4);

            // đuôi khăn / áo choàng
            if (style == RigStyle.Player)
            {
                tail1 = MkPoly("scarf1", new[] { P(0f, 0.045f, 0.3f, 0.028f, 0.38f, 0f, 0.3f, -0.032f, 0f, -0.045f) }, true, 1);
                tail2 = MkPoly("scarf2", new[] { P(0f, 0.03f, 0.26f, 0.02f, 0.34f, -0.01f, 0.26f, -0.03f, 0f, -0.03f) }, true, 1);
            }
            else if (style == RigStyle.Boss)
            {
                if (variant == 2)
                {
                    tail1 = MkPoly("bscarf1", new[] { P(0f, 0.05f, 0.34f, 0.03f, 0.46f, 0f, 0.34f, -0.036f, 0f, -0.05f) }, true, 1);
                    tail2 = MkPoly("bscarf2", new[] { P(0f, 0.035f, 0.32f, 0.02f, 0.44f, -0.01f, 0.32f, -0.034f, 0f, -0.035f) }, true, 1);
                }
                else if (variant == 3)
                    capeP = MkPoly("cape3", new[] { P(0f, 0.2f, 0.5f, 0.12f, 0.8f, -0.08f, 0.7f, -0.3f, 0.5f, -0.5f, 0.3f, -0.36f, 0.12f, -0.56f, 0f, -0.26f) }, true, 1);
                else if (variant == 5)
                    capeP = MkPoly("cape5", new[] { Scaled(new[] { P(0f, 0.22f, 0.6f, 0.14f, 0.9f, -0.04f, 0.84f, -0.14f, 0.8f, -0.3f, 0.66f, -0.24f, 0.6f, -0.44f, 0.48f, -0.36f, 0.36f, -0.52f, 0.22f, -0.3f, 0f, -0.24f) }, 1.35f)[0] }, true, 1);
                else if (variant != 4)
                    capeP = MkPoly("cape", new[] { P(0f, 0.22f, 0.6f, 0.14f, 0.9f, -0.04f, 0.84f, -0.14f, 0.8f, -0.3f, 0.66f, -0.24f, 0.6f, -0.44f, 0.48f, -0.36f, 0.36f, -0.52f, 0.22f, -0.3f, 0f, -0.24f) }, true, 1);
            }
            else if (style == RigStyle.Archer || style == RigStyle.Rusher || style == RigStyle.Grunt)
            {
                tail1 = MkPoly("band", new[] { P(0f, 0.035f, 0.26f, 0.02f, 0.32f, 0f, 0.26f, -0.025f, 0f, -0.035f) }, true, 1);
            }

            // tay chân
            string sk = style.ToString() + b.ToString("0.00");
            var thighP = Limb(LegA, new[] { 0.27f, 0.285f, 0.24f, 0.2f, 0.18f }, b);
            var shinP = Limb(LegB, new[] { 0.185f, 0.2f, 0.165f, 0.13f, 0.145f }, b);
            var uarmP = Limb(ArmA, new[] { 0.18f, 0.2f, 0.175f, 0.145f, 0.128f }, b);
            var farmP = Limb(ArmB, new[] { 0.13f, 0.14f, 0.13f, 0.17f, 0.15f }, b);
            var boot = new[] { P(-0.12f, 0f, 0.2f, 0f, 0.31f, 0.04f, 0.32f, 0.1f, 0.17f, 0.14f, 0.12f, 0.27f, -0.1f, 0.27f, -0.15f, 0.12f) };
            var hand = new[] { E(0.02f, 0f, 0.088f * b, 0.078f * b, 12), P(0.02f, 0.02f, 0.13f * b, 0.1f, 0.12f * b, 0.04f) };
            bootB = MkPoly("boot" + style, boot, true, 0);
            handB = MkPoly("hand" + sk, hand, true, 0);
            uArmB = MkPoly("uarm" + sk, uarmP, true, 0); lArmB = MkPoly("farm" + sk, farmP, true, 0);
            thB = MkPoly("thigh" + sk, thighP, true, 0); shB = MkPoly("shin" + sk, shinP, true, 0);

            thF = MkPoly("thigh" + sk, thighP, false, 3); shF = MkPoly("shin" + sk, shinP, false, 3);
            bootF = MkPoly("boot" + style, boot, false, 3);
            uArmF = MkPoly("uarm" + sk, uarmP, false, 5); lArmF = MkPoly("farm" + sk, farmP, false, 5);
            handF = MkPoly("hand" + sk, hand, false, 5);

            if (style != RigStyle.Caster)
            {
                var pauld = new[] { P(-0.15f * b, -0.03f, -0.13f * b, 0.11f, -0.02f * b, 0.19f, 0.13f * b, 0.14f, 0.18f * b, -0.02f, 0.03f * b, -0.11f) };
                var knee = new[] { E(0.03f, 0f, 0.115f * b, 0.125f * b, 10) };
                pauldPB = MkPoly("pauld" + sk, pauld, true, 1); pauldPF = MkPoly("pauld" + sk, pauld, false, 6);
                kneePB = MkPoly("knee" + sk, knee, true, 0); kneePF = MkPoly("knee" + sk, knee, false, 4);
            }
            if (style != RigStyle.Caster && style != RigStyle.Boss)
                cloth = MkPoly("cloth" + style, new[] { P(0f, 0.07f, 0.3f, 0.05f, 0.5f, -0.06f, 0.4f, -0.13f, 0.2f, -0.11f, 0f, -0.07f) }, true, 1);

            var sg = new GameObject("Shadow");
            sg.layer = gameObject.layer;
            sg.transform.SetParent(root, false);
            sg.transform.localPosition = new Vector3(0f, 0.01f, 0f);
            sg.transform.localScale = new Vector3(1.0f * b, 0.16f, 1f);
            shadowSr = sg.AddComponent<SpriteRenderer>();
            shadowSr.sprite = Vfx.Dot;
            shadowSr.sortingOrder = baseOrder - 4;
        }

        /// <summary>Chi tiết có thuôn: bề rộng tại 5 mốc dọc theo chi, hai đầu bo tròn. Gốc toạ độ ở khớp đầu, chi hướng +x.</summary>
        static Vector2[][] Limb(float len, float[] w, float b)
        {
            float[] ts = { 0f, 0.25f, 0.5f, 0.8f, 1f };
            var poly = new Vector2[10];
            for (int i = 0; i < 5; i++)
            {
                poly[i] = new Vector2(ts[i] * len, w[i] * b * 0.5f);
                poly[9 - i] = new Vector2(ts[i] * len, -w[i] * b * 0.5f);
            }
            return new[] { poly, E(0f, 0f, w[0] * b * 0.5f, w[0] * b * 0.5f, 12), E(len, 0f, w[4] * b * 0.5f, w[4] * b * 0.5f, 10) };
        }

        // ---------------------------------------------------------------- vũ khí
        public void SetWeapon(RigWeapon w)
        {
            if (root == null) return;
            if (built && w == weapon && def != null) return;
            weapon = w;
            def = RigDefs.Get(w);
            lowTried = false; lowSet = null;
            for (int i = 0; i < extras.Count; i++) if (extras[i] != null && extras[i].t != null) { all.Remove(extras[i]); Destroy(extras[i].t.gameObject); }
            extras.Clear();
            itemA = itemB = null; chainWeight = null; strBow1 = strBow2 = arrow = null;
            for (int i = 0; i < chainSeg.Length; i++) chainSeg[i] = null;
            if (tipT != null) { Destroy(tipT.gameObject); tipT = null; trail = null; }

            string k = "wA" + w + style;
            float sc = def.scale * 1.15f;
            if (def.shapeA != null)
            {
                var sh = Scaled(def.shapeA, sc);
                itemA = MkPoly(k, sh, false, 8); extras.Add(itemA);
            }
            if (def.shapeB != null)
            {
                var sh = Scaled(def.shapeB, def.shieldB ? sc : sc);
                itemB = MkPoly("wB" + w + style, sh, def.shieldB ? false : true, def.shieldB ? 9 : 1); extras.Add(itemB);
            }
            if (def.chain)
            {
                for (int i = 0; i < chainSeg.Length; i++) { chainSeg[i] = MkCap("chain" + i, 0.032f, true, 1); extras.Add(chainSeg[i]); }
                chainWeight = MkPoly("weight", new[] { E(0f, 0f, 0.075f, 0.075f, 12) }, true, 1); extras.Add(chainWeight);
            }
            if (def.bow)
            {
                strBow1 = MkCap("str1", 0.016f, true, 7, true); strBow2 = MkCap("str2", 0.016f, true, 7, true);
                arrow = MkCap("arrow", 0.03f, false, 7); extras.Add(strBow1); extras.Add(strBow2); extras.Add(arrow);
            }
            if (def.fists && handF != null) { handF.fill.enabled = false; if (handF.rim != null) handF.rim.enabled = false; handB.fill.enabled = false; if (handB.rim != null) handB.rim.enabled = false; }
            else if (handF != null) { handF.fill.enabled = true; if (handF.rim != null) handF.rim.enabled = true; handB.fill.enabled = true; if (handB.rim != null) handB.rim.enabled = true; }

            if (def.tip != Vector2.zero && itemA != null)
            {
                var tg = new GameObject("Tip");
                tg.layer = gameObject.layer;
                tg.transform.SetParent(itemA.t, false);
                tg.transform.localPosition = new Vector3(def.tip.x * sc, def.tip.y * sc, 0f);
                tipT = tg.transform;
                trail = tg.AddComponent<TrailRenderer>();
                trail.time = 0.16f;
                trail.startWidth = 0.2f * heightScale;
                trail.endWidth = 0f;
                trail.minVertexDistance = 0.04f;
                trail.sortingOrder = baseOrder + 10;
                trail.material = new Material(Shader.Find("Sprites/Default"));
                Color c = style == RigStyle.Player ? new Color(0.7f, 0.95f, 1f, 0.6f) : new Color(1f, 0.55f, 0.4f, 0.6f);
                trail.startColor = c; c.a = 0f; trail.endColor = c;
                trail.emitting = false;
            }
            cur = def.stance;
            PlayIdleImmediate();
            if (sheetMode) HideParts();
        }

        void PlayIdleImmediate() { mode = "Idle"; clip = null; blendT = 1f; }

        // ---------------------------------------------------------------- phát
        public void Play(string state, bool restart, float duration = -1f)
        {
            if (!built) return;
            if (!restart && state == mode) return;
            hitOverride = -1f;      // PlayAttack đặt lại ngay sau; đòn khác không còn dính tỉ lệ trúng của đòn trước
            Pose from = cur;
            switch (state)
            {
                case "Idle": case "Run": case "Walk":
                    mode = state; clip = null; break;
                case "Attack1": StartClip(state, def.a1, duration > 0f ? duration : 0.4f); break;
                case "Attack2": StartClip(state, def.a2, duration > 0f ? duration : 0.4f); break;
                case "Attack": StartClip(state, def.a1, duration > 0f ? duration : 0.6f); break;
                case "Block": StartClip(state, def.block, 0.1f); clipHold = true; break;
                case "Hit": StartClip(state, RigDefs.HitClip(def.stance), duration > 0f ? duration : 0.3f); break;
                case "Death": StartClip(state, RigDefs.DeathClip(def.stance), duration > 0f ? duration : 0.7f); clipHold = true; break;
                case "Cast": StartClip(state, def.cast, duration > 0f ? duration : 0.5f); break;
                case "Raise": StartClip(state, RigDefs.RaiseClip(def.stance), duration > 0f ? duration : 0.6f); clipHold = true; break;
                case "Slam": StartClip(state, RigDefs.SlamClip(def.stance), duration > 0f ? duration : 0.75f); clipHold = true; break;
                case "Lunge": StartClip(state, RigDefs.LungeClip(def.stance), duration > 0f ? duration : 0.4f); clipHold = true; break;
                case "Shoot": StartClip(state, def.bow ? def.a1 : def.cast, duration > 0f ? duration : 0.5f); break;
                // đòn theo hướng (đấu 1v1)
                case "Thrust": StartClip(state, def.a1, duration > 0f ? duration : 0.45f); break;
                case "Heavy": StartClip(state, def.a1, duration > 0f ? duration : 0.5f); break;
                case "Rising": case "Throw": StartClip(state, def.a2, duration > 0f ? duration : 0.45f); break;
                case "Sweep": StartClip(state, RigDefs.SweepClip(def.stance), duration > 0f ? duration : 0.5f); break;
                case "Crouch": StartClip(state, RigDefs.CrouchClip(def.stance), 0.08f); clipHold = true; break;
                case "Knockdown": StartClip(state, RigDefs.DeathClip(def.stance), duration > 0f ? duration : 0.45f); clipHold = true; break;
                case "GetUp": StartClip(state, RigDefs.GetUpClip(def.stance), duration > 0f ? duration : 0.35f); break;
                default: mode = "Idle"; clip = null; break;
            }
            blendFrom = from;
            blendDur = IsAttackMode(state) ? 0.04f : 0.08f;
            blendT = 0f;
        }

        /// <summary>Đang trong một clip đòn đánh (có vệt chém, có tín hiệu trúng đòn).</summary>
        static bool IsAttackMode(string m)
        {
            switch (m)
            {
                case "Attack1": case "Attack2": case "Attack":
                case "Thrust": case "Heavy": case "Rising": case "Sweep": case "Throw":
                    return true;
            }
            return false;
        }

        public string Mode { get { return mode; } }

        /// <summary>Phát đòn đánh với thời lượng cố định; hitFrac &gt; 0 ép khoảnh khắc trúng đòn đầu tiên về đúng tỉ lệ này.</summary>
        public void PlayAttack(int index, float duration, float hitFrac = -1f)
        {
            hitOverride = hitFrac;
            Play(index == 2 ? "Attack2" : "Attack1", true, duration);
            hitOverride = hitFrac;
        }

        void StartClip(string state, RigClip c, float dur)
        {
            mode = state; clip = c; clipU = 0f; clipDur = Mathf.Max(0.05f, dur); clipHold = false; firedHits = 0; swingFired = false;
            if (!IsAttackMode(state)) hitOverride = -1f;
            MvBegin(state);
        }

        float WarpU(float u)
        {
            if (clip == null || hitOverride <= 0.01f || clip.hits.Length == 0) return u;
            float oh = clip.hits[0], nh = Mathf.Clamp(hitOverride, 0.05f, 0.95f);
            if (u < nh) return u / nh * oh;
            return oh + (u - nh) / (1f - nh) * (1f - oh);
        }

        // ---------------------------------------------------------------- cập nhật
        void LateUpdate()
        {
            if (!built || def == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            time += dt;

            Vector3 wp = transform.position;
            vx = Mathf.Lerp(vx, (wp.x - lastPos.x) / dt, 0.3f);
            vy = Mathf.Lerp(vy, (wp.y - lastPos.y) / dt, 0.3f);
            lastPos = wp;
            Footsteps(dt, wp);

            if (sheetMode) { Evaluate(dt); SheetUpdate(dt); return; }
            Pose target = Evaluate(dt);
            if (blendT < 1f)
            {
                blendT += dt / blendDur;
                Pose from = blendFrom;
                from.wa = target.wa + Mathf.DeltaAngle(target.wa, from.wa);
                from.wb = target.wb + Mathf.DeltaAngle(target.wb, from.wb);
                float s = Mathf.Clamp01(blendT);
                target = Pose.Lerp(from, target, s * s * (3f - 2f * s));
            }
            cur = target;
            Layout(cur);
            Colorize();
        }

        // ---- bước chân theo tốc độ chạy thật (chạy nhanh bước dày), boss dậm nặng
        float stepT;
        int bossCheck = -1;      // -1 chưa kiểm tra, 0 không phải boss, 1 boss
        void Footsteps(float dt, Vector3 wp)
        {
            float sp = Mathf.Abs(vx);
            if ((mode != "Run" && mode != "Walk") || sp < 0.8f || Mathf.Abs(vy) > 0.5f) { stepT = 0.18f; return; }
            if (bossCheck < 0)
            {
                EnemyController ec = GetComponentInParent<EnemyController>();
                bossCheck = ec != null && ec.IsBoss ? 1 : 0;
            }
            bool heavy = bossCheck == 1;
            float interval = Mathf.Clamp(1.25f / sp, 0.24f, 0.5f) * (heavy ? 1.3f : 1f);
            stepT += dt;
            if (stepT < interval) return;
            stepT = 0f;
            bool player = style == RigStyle.Player;
            Sfx.Step(wp, heavy, heavy ? 0.35f : (player ? 0.2f : 0.14f));
        }

        Pose Evaluate(float dt)
        {
            Pose s = def.stance;
            if (clip != null)
            {
                clipU += dt / clipDur;
                float u = Mathf.Min(clipU, 1f);
                float su = WarpU(u);
                // chỉ 3 đòn gốc phát tín hiệu trúng qua clip; các đòn theo hướng tự hẹn giờ trong controller
                bool atk = mode == "Attack1" || mode == "Attack2" || mode == "Attack";
                RigClip playing = clip;
                for (int i = firedHits; atk && clip == playing && i < playing.hits.Length; i++)
                {
                    if (su >= playing.hits[i]) { firedHits = i + 1; if (onHit != null) onHit(i); }
                    else break;
                }
                // tín hiệu trúng đòn có thể đổi trạng thái (hết hiệp, bị phản đòn...) -> clip đã bị thay
                if (clip != playing)
                {
                    if (trail != null) trail.emitting = false;
                    return clip != null ? clip.Sample(0f) : s;
                }
                bool attacking = IsAttackMode(mode);
                if (trail != null)
                {
                    float h0 = clip.hits.Length > 0 ? clip.hits[0] : 0.45f;
                    float h1 = clip.hits.Length > 0 ? clip.hits[clip.hits.Length - 1] : 0.55f;
                    bool em = attacking && clipU < 1f && su > h0 - 0.3f && su < h1 + 0.22f;
                    if (em && !trail.emitting) trail.Clear();
                    trail.emitting = em;
                }
                sheetU = su; sheetHit = clip.hits.Length > 0 ? clip.hits[0] : 0.5f;
                return clip.Sample(su);
            }
            if (trail != null && trail.emitting) trail.emitting = false;

            if (mode == "Run" || mode == "Walk")
            {
                bool run = mode == "Run";
                float rate = run ? 11f : 6.5f;
                runPhase += dt * rate;
                float stride = run ? 0.36f : 0.26f, lift = run ? 0.24f : 0.16f;
                float sn = Mathf.Sin(runPhase), cs = Mathf.Cos(runPhase);
                s.ffx = 0.02f + stride * sn; s.fbx = -0.02f - stride * sn;
                s.ffy = Mathf.Max(0f, cs) * lift; s.fby = Mathf.Max(0f, -cs) * lift;
                s.hy = def.stance.hy + 0.03f - 0.05f * Mathf.Abs(sn);
                s.lean = def.stance.lean + (run ? 6f : 1f);
                s.hfy += 0.04f * Mathf.Sin(runPhase * 2f);
                s.hby += 0.04f * Mathf.Sin(runPhase * 2f + 1f);
                s.head = -2f;
                return s;
            }
            float b = Mathf.Sin(time * 2.4f);
            s.hy += 0.012f * b; s.hfy += 0.012f * b; s.hby += 0.012f * b; s.lean += 0.8f * b;
            s.hx += 0.004f * b;
            return s;
        }

        // ---------------------------------------------------------------- hình học
        static Vector2 Rot(Vector2 v, float deg)
        {
            float r = deg * Mathf.Deg2Rad, c = Mathf.Cos(r), sn = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * sn, v.x * sn + v.y * c);
        }

        static Vector2 Elbow(Vector2 o, Vector2 tgt, float l1, float l2, float side, out Vector2 end)
        {
            Vector2 d = tgt - o;
            float dist = d.magnitude;
            float max = (l1 + l2) * 0.999f, min = Mathf.Abs(l1 - l2) + 0.02f;
            if (dist < 0.0001f) { d = Vector2.right * 0.0001f; dist = 0.0001f; }
            float dc = Mathf.Clamp(dist, min, max);
            Vector2 n = d / dist;
            end = o + n * dc;
            float a = (l1 * l1 - l2 * l2 + dc * dc) / (2f * dc);
            float h = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - a * a));
            Vector2 perp = new Vector2(-n.y, n.x) * side;
            return o + n * a + perp * h;
        }

        void Cap(Part p, Vector2 a, Vector2 b, float thick)
        {
            Vector2 m = (a + b) * 0.5f, d = b - a;
            float len = d.magnitude;
            p.t.localPosition = new Vector3(m.x, m.y, 0f);
            p.t.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            float k = 1.125f;
            p.fill.size = new Vector2(len + thick * k, thick * k);
            if (p.rim != null)
            {
                float rt = thick + rimW * 2f;
                p.rim.size = new Vector2(len + rt * k, rt * k);
            }
        }

        void Seg(Part p, Vector2 a, Vector2 b)
        {
            Vector2 d = b - a;
            p.t.localPosition = new Vector3(a.x, a.y, 0f);
            p.t.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }

        void Place(Part p, Vector2 pos, float deg)
        {
            if (p == null) return;
            p.t.localPosition = new Vector3(pos.x, pos.y, 0f);
            p.t.localRotation = Quaternion.Euler(0f, 0f, deg);
        }

        void Layout(Pose p)
        {
            float b = bulk;
            Vector2 hip = new Vector2(p.hx, p.hy);
            float lr = p.lean * Mathf.Deg2Rad;
            Vector2 up = new Vector2(Mathf.Sin(lr), Mathf.Cos(lr));
            Vector2 fwd = new Vector2(up.y, -up.x);
            Vector2 neck = hip + up * TorsoLen;
            Vector2 shoulder = hip + up * (TorsoLen - 0.07f);
            Vector2 headC = neck + up * (headR * 1.05f) + fwd * 0.02f;

            Place(torso, hip, -p.lean);
            if (hipsP != null) Place(hipsP, hip + up * 0.02f, -p.lean * 0.5f);
            if (sheathP != null) Place(sheathP, hip + up * 0.5f - fwd * 0.1f, -p.lean + 8f);
            Place(head, headC, -p.lean * 0.6f + p.head);

            // chân
            Vector2 hipF = hip + fwd * 0.03f, hipB = hip - fwd * 0.03f;
            Vector2 ankF = new Vector2(p.ffx, p.ffy + 0.07f), ankB = new Vector2(p.fbx, p.fby + 0.07f);
            Vector2 endF, endB;
            Vector2 kneeF = Elbow(hipF, ankF, LegA, LegB, 1f, out endF);
            Vector2 kneeB = Elbow(hipB, ankB, LegA, LegB, 1f, out endB);
            Seg(thF, hipF, kneeF); Seg(shF, kneeF, endF);
            Seg(thB, hipB, kneeB); Seg(shB, kneeB, endB);
            Place(bootF, new Vector2(endF.x, endF.y - 0.07f), -p.ffy * 50f);
            Place(bootB, new Vector2(endB.x, endB.y - 0.07f), -p.fby * 50f);

            // tay
            Vector2 axisA = new Vector2(Mathf.Cos(p.wa * Mathf.Deg2Rad), Mathf.Sin(p.wa * Mathf.Deg2Rad));
            Vector2 hF = new Vector2(p.hfx, p.hfy);
            Vector2 hB = def.twoHand ? hF - axisA * def.grip2 : new Vector2(p.hbx, p.hby);
            Vector2 shoF = shoulder + fwd * 0.03f, shoB = shoulder - fwd * 0.03f;
            Vector2 endHF, endHB;
            Vector2 elF = Elbow(shoF, hF, ArmA, ArmB, -1f, out endHF);
            Vector2 elB = Elbow(shoB, hB, ArmA, ArmB, -1f, out endHB);
            Seg(uArmF, shoF, elF); Seg(lArmF, elF, endHF);
            Seg(uArmB, shoB, elB); Seg(lArmB, elB, endHB);
            Place(pauldPF, shoF + up * 0.03f, -p.lean); Place(pauldPB, shoB + up * 0.03f, -p.lean);
            Place(kneePF, kneeF, 0f); Place(kneePB, kneeB, 0f);
            Place(handF, endHF, Mathf.Atan2(endHF.y - elF.y, endHF.x - elF.x) * Mathf.Rad2Deg);
            Place(handB, endHB, Mathf.Atan2(endHB.y - elB.y, endHB.x - elB.x) * Mathf.Rad2Deg);

            // vũ khí (đặt theo vị trí tay thật sau IK)
            float sc = def.scale;
            if (itemA != null) Place(itemA, endHF, p.wa);
            if (itemB != null)
            {
                if (def.twoHand) itemB.t.gameObject.SetActive(false);
                else Place(itemB, endHB, p.wb);
            }

            // xích kusarigama
            if (def.chain && chainWeight != null)
            {
                Vector2 dirB = new Vector2(Mathf.Cos(p.wb * Mathf.Deg2Rad), Mathf.Sin(p.wb * Mathf.Deg2Rad));
                float L = 0.3f + 1.4f * p.ext;
                Vector2 p0 = endHB + dirB * 0.1f, p1 = endHB + dirB * L;
                float sag = (1f - p.ext) * 0.35f + 0.04f;
                Vector2 prev = p0;
                for (int i = 0; i < chainSeg.Length; i++)
                {
                    float t = (i + 1f) / chainSeg.Length;
                    Vector2 pt = Vector2.Lerp(p0, p1, t) + new Vector2(0f, -sag * 4f * t * (1f - t));
                    Cap(chainSeg[i], prev, pt, 0.032f);
                    prev = pt;
                }
                Place(chainWeight, p1, 0f);
            }

            // cung
            if (def.bow && strBow1 != null)
            {
                Vector2 gx = endHF;
                Vector2 axis = Rot(Vector2.up, p.wa);
                Vector2 topT = gx + axis * 0.58f, botT = gx - axis * 0.58f;
                Vector2 mid = gx;
                Vector2 sp = Vector2.Lerp(mid, endHB, Mathf.Clamp01(p.ext));
                Cap(strBow1, topT, sp, 0.016f);
                Cap(strBow2, sp, botT, 0.016f);
                bool nock = p.ext > 0.05f;
                arrow.t.gameObject.SetActive(nock);
                if (nock)
                {
                    Vector2 fdir = Rot(Vector2.right, p.wa);
                    Cap(arrow, sp, sp + fdir * 0.7f, 0.03f);
                }
            }

            // đuôi khăn / áo choàng
            float flow = Mathf.Clamp01(Mathf.Abs(vx) / 6f);
            float sway = Mathf.Sin(time * 5f) * 10f + Mathf.Sin(time * 2.3f + 1f) * 6f;
            if (tail1 != null)
            {
                float a1 = 180f + Mathf.Lerp(34f, 4f, flow) + sway * Mathf.Lerp(0.8f, 0.4f, flow) + Mathf.Clamp(-vy * 3f, -25f, 25f);
                Vector2 pivot = headC - up * headR * 0.2f - fwd * headR * 0.7f;
                if (style != RigStyle.Player && !(style == RigStyle.Boss && variant == 2)) pivot = headC + fwd * -headR * 0.2f;
                if (imgMode) pivot = neck - up * 0.02f - fwd * 0.05f;
                Place(tail1, pivot, a1);
                if (tail2 != null)
                {
                    float len1 = 0.34f;
                    Vector2 e1 = pivot + Rot(Vector2.right, a1) * len1;
                    float a2 = a1 + Mathf.Sin(time * 5f + 1.2f) * 16f * Mathf.Lerp(1f, 0.5f, flow) - 8f;
                    Place(tail2, e1, a2);
                }
            }
            if (cloth != null)
            {
                float ca = 180f + Mathf.Lerp(52f, 12f, flow) + sway * 0.55f + Mathf.Clamp(-vy * 4f, -30f, 30f) - p.lean * 0.4f;
                Place(cloth, hip + up * 0.02f - fwd * 0.1f, ca);
            }
            if (shadowSr != null)
            {
                float air = Mathf.Clamp01(Mathf.Abs(vy) / 3f);
                Color sc2 = new Color(0f, 0f, 0f, 0.38f * (1f - air * 0.6f));
                if (hitFlash != null && hitFlash.main != null) sc2.a *= hitFlash.main.color.a;
                shadowSr.color = sc2;
            }
            if (capeP != null)
            {
                float a = 180f + Mathf.Lerp(66f, 28f, flow) + sway * 0.3f;
                Place(capeP, imgMode ? neck - up * 0.05f - fwd * 0.08f : neck - up * 0.04f - fwd * 0.12f, a);
            }
            _ = sc;
        }

        string shPre = "";

        /// <summary>Tiền tố bộ ảnh của vũ khí Player. Vũ khí boss (Cleaver) dùng bộ ảnh Odachi.</summary>
        string WeaponPrefix { get { return (weapon == RigWeapon.Cleaver ? "GREATSWORD" : weapon.ToString().ToUpper()) + "_"; } }

        /// <summary>
        /// Khung hình riêng từng vũ khí cho các hành động không có bộ ảnh riêng (đỡ, ngồi, dùng phép)
        /// và khung "trúng đòn" thật của 2 đòn chém (s1/s2 = (chỉ số khung + 0.5) / 8).
        /// </summary>
        struct PFrames { public int block, crouch, cast; public bool heavyA2; public float s1, s2; }

        static PFrames PF(RigWeapon w)
        {
            switch (w)
            {
                case RigWeapon.Dagger: return new PFrames { block = 1, crouch = 3, cast = 3, heavyA2 = true, s1 = 0.44f, s2 = 0.56f };
                case RigWeapon.Spear: return new PFrames { block = 1, crouch = 6, cast = 2, heavyA2 = true, s1 = 0.56f, s2 = 0.56f };
                case RigWeapon.Greatsword:
                case RigWeapon.Cleaver: return new PFrames { block = 1, crouch = 6, cast = 2, heavyA2 = false, s1 = 0.56f, s2 = 0.56f };
                case RigWeapon.Staff: return new PFrames { block = 1, crouch = 6, cast = 2, heavyA2 = true, s1 = 0.5f, s2 = 0.44f };
                case RigWeapon.Kusarigama: return new PFrames { block = 1, crouch = 6, cast = 3, heavyA2 = true, s1 = 0.44f, s2 = 0.56f };
                case RigWeapon.Gloves: return new PFrames { block = 1, crouch = 6, cast = 3, heavyA2 = true, s1 = 0.44f, s2 = 0.69f };
                default: return new PFrames { block = 1, crouch = 5, cast = 4, heavyA2 = false, s1 = 0.44f, s2 = 0.44f };
            }
        }

        // ---------------------------------------------------------------- bộ đòn riêng từng vũ khí (Player)
        // Mỗi đòn là một chuỗi khung chọn tay từ các dải gốc của vũ khí (a = ATTACK1, b = ATTACK2, h = HIT, w = WALK, i = IDLE;
        // dấu * = khung trúng đòn, ^ = hiệu ứng đặt ở điểm cao nhất của khung thay vì điểm xa nhất phía trước).
        // Khung trước nhát đầu chia nhau thời gian gồng (khung gồng cuối giữ lâu nhất), mỗi khung trúng hiện ra đúng lúc nhát đó trúng
        // và giữ một nhịp, khung giữa các nhát / sau nhát cuối chia đều phần còn lại. Kèm dáng thân: ngả theo wr (độ, + = ngả ra sau)
        // khi gồng, chúi theo hr + đẩy tới hp khi trúng, rồi thu về.
        // Khoá: C0..C3 = nhịp combo, F = đòn kết, T = lao đâm, R = chém lùi, S = quét chân, A = trên không, W = vật,
        // K = niệm phép đánh / khống chế (chĩa vũ khí tới), U = niệm phép buff / hồi máu (giơ vũ khí lên).
        struct MvTok { public char c; public int f; public bool hit, up; }
        sealed class MvDef { public MvTok[] t; public int strikes; public float wr, hr, hp; public bool big; }
        static Dictionary<string, MvDef> mvTable;

        static void Mv(RigWeapon w, string key, string seq, float wr, float hr, float hp, bool big = false) { Mv(w.ToString(), key, seq, wr, hr, hp, big); }

        static void Mv(string w, string key, string seq, float wr, float hr, float hp, bool big = false)
        {
            string[] s = seq.Split(' ');
            var d = new MvDef { t = new MvTok[s.Length], wr = wr, hr = hr, hp = hp, big = big };
            for (int i = 0; i < s.Length; i++)
            {
                string q = s[i];
                d.t[i] = new MvTok { c = q[0], f = q[1] - '0', hit = q.IndexOf('*') > 0, up = q.IndexOf('^') > 0 };
                if (d.t[i].hit) d.strikes++;
            }
            mvTable[w + ":" + key] = d;
        }

        static void MvBuild()
        {
            mvTable = new Dictionary<string, MvDef>();
            // Kiếm: chém chéo xuống / chém hất lên / đòn kết: thu thấp -> giơ cao -> lao chém sâu
            RigWeapon w = RigWeapon.Sword;
            Mv(w, "C0", "a0 a2 a3* a4 a6 a7", 5f, -7f, 0.1f);
            Mv(w, "C1", "b1 b2 b3 b4*^ b5 b6", -5f, 6f, 0.06f);
            Mv(w, "F", "b2 b4 a2 a4* a5 a5 a6", 8f, -12f, 0.22f, true);
            Mv(w, "T", "a1 a1 a5* a4 a6", 3f, -10f, 0.12f);
            Mv(w, "R", "a6 b2 b4*^ b5 b6", -4f, 8f, 0f);
            Mv(w, "S", "b1 b2 h3* h4 h5 b6", -3f, -6f, 0.08f);
            Mv(w, "A", "a2 a3* a4 a5", 4f, -4f, 0.05f);
            Mv(w, "W", "b1 a4 b2 b4*^ b5 b6", -6f, 8f, -0.05f, true);
            Mv(w, "K", "a1 a5* a5 a5 a6", 3f, -6f, 0.08f);
            Mv(w, "U", "b2 b4*^ b4 b4 b5", -3f, 5f, 0f);
            // Dao găm: mỗi lần bấm 2 nhát - đâm đôi / chém chéo X / đâm từ trên + rạch ngang; đòn kết: giơ 2 dao -> rạch rộng -> đâm lao
            w = RigWeapon.Dagger;
            Mv(w, "C0", "a1 a3* a4 a5* a6", 3f, -8f, 0.08f);
            Mv(w, "C1", "b1 b2 b4* b5* b6", 4f, -6f, 0.08f);
            Mv(w, "C2", "b2 b3 a3* b4 b5* a6", 6f, -9f, 0.1f);
            Mv(w, "F", "b2 b3 b5* a4 a5* a6 a7", 8f, -12f, 0.2f, true);
            Mv(w, "T", "a1 a2 a3* a4 a5* a6", 2f, -10f, 0.12f);
            Mv(w, "R", "a6 b2 b3*^ a4 b4* b6", -4f, 8f, 0f);
            Mv(w, "S", "h1 h3 a4* b5* a6", -2f, -6f, 0.08f);
            Mv(w, "A", "b3 b4* b5* a5", 4f, -4f, 0.05f);
            Mv(w, "W", "a2 b4 b2 b3*^ b5 b6", -6f, 6f, 0f, true);
            Mv(w, "K", "a1 a3* a3 a3 a4", 3f, -6f, 0.06f);
            Mv(w, "U", "b1 b3*^ b3 b3 b6", -2f, 5f, 0f);
            // Giáo: đâm thẳng / bổ giáo từ trên đầu xuống; đòn kết: rút giáo về giữ lâu rồi lao đâm sát đất
            w = RigWeapon.Spear;
            Mv(w, "C0", "a1 a2 a4* a5 a6", 4f, -8f, 0.12f);
            Mv(w, "C1", "b1 b2 b3 b4* b5 b6", 7f, -10f, 0.08f);
            Mv(w, "F", "a2 a2 a3 a5* a5 a4 a6", 6f, -12f, 0.25f, true);
            Mv(w, "T", "b1 a2 a5* a4 a6", 3f, -12f, 0.15f);
            Mv(w, "R", "b5 b1 b2*^ b3 a7", -4f, 8f, 0f);
            Mv(w, "S", "h2 b4 b5* b5 b6", -3f, -6f, 0.1f);
            Mv(w, "A", "b2 b3 b4* b5", 4f, -5f, 0.05f);
            Mv(w, "W", "a3 a4 b1 b2*^ b3 b4 b6", -6f, 8f, 0f, true);
            Mv(w, "K", "a2 a4* a4 a4 a6", 3f, -6f, 0.08f);
            Mv(w, "U", "b1 b2*^ b2 b2 b6", -2f, 5f, 0f);
            // Đại đao: chém ngang ngang hông; đòn kết: giơ qua đầu giữ lâu rồi bổ xuống đất
            w = RigWeapon.Greatsword;
            Mv(w, "C0", "b1 b2 b3 b4* b5 b6 b7", 6f, -8f, 0.12f);
            Mv(w, "C1", "a1 a2 a3 a4* a5 a6 a7", 9f, -9f, 0.14f);
            Mv(w, "F", "a1 a2 a3 a4* a5 a5 a6 a7", 10f, -10f, 0.18f, true);
            Mv(w, "T", "a1 b3 b4* b5 b6", 3f, -9f, 0.14f);
            Mv(w, "R", "b5 a1*^ a2 a0", -4f, 8f, 0f);
            Mv(w, "S", "b2 b3 b5* b5 a6 a7", 4f, -6f, 0.1f);
            Mv(w, "A", "a2 a3 a4* a5", 6f, -6f, 0.05f);
            Mv(w, "W", "b4 a1 a2 a4* a5 a7", -8f, -8f, 0.06f, true);
            Mv(w, "K", "b1 b4* b4 b4 b6", 3f, -6f, 0.08f);
            Mv(w, "U", "a0 a1*^ a1 a1 a0", -2f, 4f, 0f);
            // Gậy: chọc thẳng / phang từ trên xuống; đòn theo hướng đánh 2 nhát (gậy đánh cả hai đầu)
            w = RigWeapon.Staff;
            Mv(w, "C0", "a1 a2 a4* a5 a6", 3f, -8f, 0.1f);
            Mv(w, "C1", "b1 b2 b3 b4* b5 b6", 6f, -9f, 0.08f);
            Mv(w, "F", "h6 b1 b3 b4* a2 a4* a5 a6", 7f, -10f, 0.18f, true);
            Mv(w, "T", "a1 a3* a2 a4* a5 a6", 2f, -10f, 0.12f);
            Mv(w, "R", "b5 b2*^ b3 b1*^ b6", -3f, 7f, 0f);
            Mv(w, "S", "h6 b5* a5* b6", -2f, -6f, 0.1f);
            Mv(w, "A", "b1 b3* b4* b5", 4f, -5f, 0.05f);
            Mv(w, "W", "a2 a4 b1 b2*^ b3 b6", -6f, 7f, 0f, true);
            Mv(w, "K", "a2 a4* a4 a4 a6", 3f, -6f, 0.08f);
            Mv(w, "U", "b0 b1*^ b1 b1 b7", -2f, 4f, 0f);
            // Xích liềm: quăng xích thẳng / vung liềm; đòn kết: quay xích 2 vòng trên đầu rồi quất thẳng (giật đối thủ về)
            w = RigWeapon.Kusarigama;
            Mv(w, "C0", "a1 a2 a4* a5 a6", 4f, -8f, 0.08f);
            Mv(w, "C1", "a2 b1 b4* b5 b6", 5f, -8f, 0.06f);
            Mv(w, "F", "b1 b2 b3 b2 b3 a4* a5 a6", 3f, -10f, 0.12f, true);
            Mv(w, "T", "a2 a3* a4 a5 a6", 3f, -9f, 0.05f);
            Mv(w, "R", "b5 b1 b2*^ b3 b7", -4f, 7f, 0f);
            Mv(w, "S", "b2 b3 b5* b5 b6", 3f, -6f, 0.06f);
            Mv(w, "A", "b2 b3 b4* b5", 4f, -5f, 0.05f);
            Mv(w, "W", "a2 a4 a4 b1 b2 b3*^ b4 b6", -5f, 7f, 0f, true);
            Mv(w, "K", "a2 a4* a4 a4 a6", 3f, -6f, 0.06f);
            Mv(w, "U", "b1 b2*^ b3 b2 b3 b6", -2f, 4f, 0f);
            // Găng: mỗi lần bấm 3 nhát, mỗi nhịp combo một chuỗi khác (đấm thẳng / đấm thân + móc / đấm + gối / gối + đấm + móc);
            // đòn kết: thu người -> móc lên -> đá cao
            w = RigWeapon.Gloves;
            Mv(w, "C0", "a1 a3* a2 a5* a2 a4* a6", 2f, -7f, 0.06f);
            Mv(w, "C1", "a2 a4* b1 a5* b2 b3*^ a7", 3f, -6f, 0.05f);
            Mv(w, "C2", "a2 a5* a6 b4* a2 a4* a6", 2f, -6f, 0.06f);
            Mv(w, "C3", "b1 b4* a2 a3* b2 b3*^ b6", 3f, -6f, 0.05f);
            Mv(w, "F", "b1 b2 b3*^ b4 b5* b5 b6", -4f, 4f, 0.1f, true);
            Mv(w, "T", "a1 a2 a4* a2 a3* a6", 2f, -9f, 0.12f);
            Mv(w, "R", "b1 b3*^ b4* b6", -3f, 6f, 0f);
            Mv(w, "S", "b1 h5 b2* h6* b6", -3f, -5f, 0.08f);
            Mv(w, "A", "b4 b5* a4* a5", 3f, -4f, 0.05f);
            Mv(w, "W", "a3 a4 b4 b3*^ b6", -5f, 7f, 0f, true);
            Mv(w, "K", "a2 a4* a4 a4 a6", 3f, -6f, 0.06f);
            Mv(w, "U", "b2 b3*^ b3 b3 b6", -3f, 5f, 0f);

            // ---- quái và boss. Quái cầm vũ khí có bộ hình riêng (giáo, đại đao, gậy, xích, găng) dùng luôn bảng của vũ khí đó.
            // Chữ cái thêm cho bộ hình của quái: t = ATTACK, y = HEAVY, s = SLAM, l = LUNGE, r = RAISE, c = CAST, m = SUMMON, d = DASH.
            // Khoá thêm: M = dậm đất (Slam), O = bắn (Shoot), U = giơ tay gọi phép (Raise). Đòn liền nhau của quái tự tăng nhịp combo.
            // Gồng của quái: khung gồng cuối giữ lâu + viền nóng dần lên trước khi trúng -> người chơi kịp thấy mà né / đỡ.
            // Đấu sĩ cầm kiếm / kẻ đâm lén (bộ hình gốc): đâm thẳng / bổ từ trên đầu / chém thấp; đòn nặng ngả người giơ kiếm rồi bổ
            string e = "BASE";
            Mv(e, "C0", "a0 a1 a2* a2 a3 a0", 4f, -9f, 0.12f);
            Mv(e, "C1", "b1 b2 b3*^ b4 b7", 7f, -9f, 0.08f);
            Mv(e, "C2", "a5 a6 a7* a7 a3 a0", 4f, -8f, 0.1f);
            Mv(e, "F", "y2 y4 y5 y7* y7 y6 y0", 9f, -12f, 0.18f, true);
            Mv(e, "T", "a1 a1 a2* a2 a3 a0", 3f, -12f, 0.15f);
            Mv(e, "R", "a7 b2 b3*^ b6 b7", -4f, 8f, 0f);
            Mv(e, "W", "b1 b2 a2 b3*^ b4 b7", -6f, 8f, 0f, true);
            // Lính khiên: giơ kiếm sau khiên rồi chém ngang / húc khiên
            e = "SHIELD";
            Mv(e, "C0", "t1 t2 t3 t4* t5 t7", 7f, -10f, 0.12f);
            Mv(e, "C1", "d1 d2 d3* d4 t5 t7", 3f, -10f, 0.14f);
            Mv(e, "F", "t1 t2 t3 t3 t4* t5 t6 t7", 9f, -12f, 0.2f, true);
            Mv(e, "T", "d0 d1 d2 d3* d4 d5 d6", 4f, -12f, 0.2f);
            Mv(e, "R", "t5 t2*^ t3 t7", -4f, 8f, 0f);
            // Cung thủ: kéo dây giữ lâu ở khung căng hết cỡ rồi buông, giật lùi nhẹ
            e = "ARCHER";
            Mv(e, "C0", "t0 t2 t3 t5 t6 t7* t7 t0", 2f, -3f, -0.06f);
            Mv(e, "O", "t0 t2 t3 t5 t6 t7* t7 t0", 2f, -3f, -0.06f);
            // Pháp sư: giơ gậy lên giữ, rồi chĩa tới bắn cầu phép / giơ hai tay gọi phép
            e = "CASTER";
            Mv(e, "C0", "c1 c2 c3 c6* c7 c7 c4", -3f, -5f, 0.08f);
            Mv(e, "K", "c1 c2 c3 c6* c7 c7 c4", -3f, -5f, 0.08f);
            Mv(e, "O", "c1 c2 c3 c6* c7 c7 c4", -3f, -5f, 0.08f);
            Mv(e, "U", "m1 m2 m3 m4*^ m5 m4 m6", -2f, 4f, 0f);
            // Boss to con (Brute và bộ BOSS_ chung): vác đao ra sau -> bổ xuống / quét tiếp / nện đất; dậm đất giơ cao giữ lâu rồi nện
            foreach (string b in new[] { "BOSS", "B1" })
            {
                Mv(b, "C0", "t1 t2 t3 t5* t6 t7 t0", 9f, -12f, 0.18f);
                Mv(b, "C1", "t3 t4* t5 t6 t0", 5f, -8f, 0.1f);
                Mv(b, "C2", "s2 s3 s5* s6 s0", 8f, -10f, 0.12f);
                Mv(b, "S", "t4 t6* t7 t6 t0", -2f, -6f, 0.1f);
                Mv(b, "M", "s1 s2 s3 s3 s4* s5 s6 s7", 10f, -14f, 0.15f, true);
            }
            // Duelist (B2, dao găm): đâm thẳng / giơ dao bổ chéo / đâm thấp nối đòn
            e = "B2";
            Mv(e, "C0", "t1 t2 t3* t4 t6 t7", 3f, -9f, 0.12f);
            Mv(e, "C1", "b1 b2 b3 b5* b6 b7", 6f, -9f, 0.1f);
            Mv(e, "C2", "t4 t5* t6 b6 b7", 3f, -8f, 0.1f);
            Mv(e, "S", "t1 t4 t5* t6 t7", -2f, -6f, 0.1f);
            // Marksman (B3, cung): kéo căng giữ lâu rồi buông; bắn mưa tên = ngửa người bắn lên trời
            e = "B3";
            Mv(e, "C0", "t1 t2 t3 t4 t6 t7* t7 t0", 2f, -3f, -0.06f);
            Mv(e, "O", "t1 t2 t3 t4 t6 t7* t7 t0", 2f, -3f, -0.06f);
            Mv(e, "K", "c1 c2 c3 c4 c6 c7* c7 c0", 2f, -3f, -0.05f);
            Mv(e, "U", "r1 r2 r3 r5 r6 r7*^ r7 r0", 3f, 4f, 0f);
            // Pháp sư boss (B4): như pháp sư thường nhưng gồng lâu hơn
            e = "B4";
            Mv(e, "C0", "c1 c2 c3 c3 c6* c7 c7 c4", -3f, -5f, 0.08f);
            Mv(e, "K", "c1 c2 c3 c3 c6* c7 c7 c4", -3f, -5f, 0.08f);
            Mv(e, "O", "c1 c2 c3 c3 c6* c7 c7 c4", -3f, -5f, 0.08f);
            Mv(e, "U", "r1 r2 r3 r4*^ r5 r4 r6", -2f, 4f, 0f);
            // Boss cuối (B5): đại đao gai - như boss to con, nện đất mạnh hơn
            e = "B5";
            Mv(e, "C0", "t1 t2 t3 t5* t6 t7 t0", 9f, -12f, 0.18f);
            Mv(e, "C1", "t3 t4* t5 t6 t0", 5f, -8f, 0.1f);
            Mv(e, "C2", "s2 s3 s4* s5 s0", 8f, -10f, 0.12f);
            Mv(e, "S", "t4 t6* t7 t0", -2f, -6f, 0.1f);
            Mv(e, "M", "s1 s2 s3 s3 s4* s5 s6 s7", 11f, -15f, 0.16f, true);
        }

        static string MvClip(char c)
        {
            switch (c)
            {
                case 'b': return "ATTACK2";
                case 'h': return "HIT";
                case 'w': return "WALK";
                case 'i': return "IDLE";
                case 't': return "ATTACK";
                case 'y': return "HEAVY";
                case 's': return "SLAM";
                case 'l': return "LUNGE";
                case 'r': return "RAISE";
                case 'c': return "CAST";
                case 'm': return "SUMMON";
                case 'd': return "DASH";
                default: return "ATTACK1";
            }
        }

        // bộ bảng đòn của rig này: tên vũ khí (người chơi + quái cầm vũ khí có bộ hình riêng) hoặc tên bộ hình của quái / boss
        string mvSetName;
        bool mvWeaponSet;
        string MvSet
        {
            get
            {
                if (mvSetName == null)
                {
                    mvWeaponSet = WS && shPre.Length == 0 && SheetLib.Has(WeaponPrefix + "IDLE");
                    if (mvWeaponSet) mvSetName = (weapon == RigWeapon.Cleaver ? RigWeapon.Greatsword : weapon).ToString();
                    else if (bossPre != null) mvSetName = bossPre.TrimEnd('_');
                    else mvSetName = shPre.Length == 0 ? "BASE" : shPre.TrimEnd('_');
                }
                return mvSetName;
            }
        }

        Sprite[] MvSheet(char c)
        {
            string n = MvClip(c);
            if (mvWeaponSet) return SheetLib.Get(WeaponPrefix + n);
            Sprite[] r = bossPre != null ? SheetLib.Get(bossPre + n) : null;
            return r ?? SheetLib.Get(shPre + n);
        }

        // bộ hình bắn xa / pháp sư: không vẽ vệt chém ở nhát "trúng" (mũi tên / cầu phép tự có hiệu ứng)
        bool MvRanged { get { string s = MvSet; return s == "ARCHER" || s == "CASTER" || s == "B3" || s == "B4"; } }

        static string MvKey(string state, bool player, bool castStrike)
        {
            switch (state)
            {
                case "Attack1": case "Attack2": case "Attack": return "C";
                case "Heavy": return "F";
                case "Thrust": return "T";
                case "Rising": return "R";
                case "Sweep": return "S";
                case "Throw": return "W";
                case "Cast": return player ? (castStrike ? "K" : "U") : "K";
                case "Raise": return player ? null : "U";
                case "Slam": return player ? null : "M";
                case "Shoot": return player ? null : "O";
            }
            return null;
        }

        /// <summary>Quái / boss: đòn này có trong bảng đòn không (VisualMotion bỏ lò xo cũ cho các đòn rig tự dựng dáng).</summary>
        public bool Choreographs(string state)
        {
            if (!Choreo) return false;
            string k = MvKey(state, style == RigStyle.Player, true);
            if (k == null) return false;
            if (mvTable == null) MvBuild();
            string s = MvSet;
            return mvTable.ContainsKey(s + ":" + (k == "C" ? "C0" : k));
        }

        float mvChainEnd = -9f;
        int mvChainStep;
        string mvMode;
        float windGlow;

        MvDef mv;                                         // đòn đang phát theo bảng (null = cách cũ)
        readonly float[] mvStart = new float[16];         // thời điểm (0..1) bắt đầu từng khung trong chuỗi
        readonly float[] mvStrike = new float[4];         // thời điểm khung trúng thứ j hiện ra
        readonly float[] mvH = new float[4];
        int mvStrikeN, mvFx, mvTok = -1, mvLastTok = -1, fxStrike;
        float mvRecover = 1f, strikeGlow, castGlow, rimK = 1f;
        int nextStep; float nextH1 = -1f, nextH2 = -1f;
        bool nextCastStrike, castStrikeNow, castUlt;
        Color castCol = Color.white;
        VisualMotion vm;

        /// <summary>Rig tự dựng dáng từng đòn của Player (bảng đòn theo vũ khí).</summary>
        public bool Choreo { get { return sheetMode; } }

        /// <summary>Player báo trước đòn sắp phát: step = nhịp thứ mấy của combo (0..), h1/h2 = thời điểm trúng (0..1) của đòn theo hướng.</summary>
        public void NextMove(int step, float h1 = -1f, float h2 = -1f) { nextStep = step; nextH1 = h1; nextH2 = h2; }

        /// <summary>Phép sắp niệm: strike = phép đánh / khống chế (chĩa vũ khí tới), ngược lại giơ vũ khí lên (buff / hồi máu).</summary>
        public void NextCast(bool strike, Color col, bool ult) { nextCastStrike = strike; castCol = col; castUlt = ult; }

        bool MvOn { get { return mv != null && clip != null && mode == mvMode; } }

        void MvBegin(string state)
        {
            mv = null; mvTok = -1; mvLastTok = -1; mvFx = 0; mvStrikeN = 0; fxStrike = 0; mvMode = null;
            int step = nextStep; float h1 = nextH1, h2 = nextH2;
            nextStep = 0; nextH1 = nextH2 = -1f;
            if (!Choreo) return;
            bool player = style == RigStyle.Player;
            string key = MvKey(state, player, nextCastStrike);
            if (key == null) return;
            if (key == "C")
            {
                // quái không báo nhịp combo: đòn đánh ra ngay sau đòn trước (trong 0.45s) = nhịp tiếp theo -> chuỗi đòn mỗi nhát một kiểu
                if (!player) step = Time.time < mvChainEnd + 0.45f ? mvChainStep + 1 : 0;
                mvChainStep = step;
                mvChainEnd = Time.time + clipDur;
                if (!player && state == "Attack2") step++;      // quái mở đầu bằng đòn 2 -> lấy đòn thứ 2 trong bảng
                key = "C" + step;
            }
            if (state == "Cast" || state == "Raise")
            {
                castStrikeNow = player ? nextCastStrike : state == "Cast";
                if (!player) { castUlt = false; castCol = MvRanged ? new Color(0.78f, 0.42f, 1f, 1f) : new Color(1f, 0.42f, 0.22f, 1f); }
            }
            if (mvTable == null) MvBuild();
            string wn = MvSet;
            MvDef d;
            if (!mvTable.TryGetValue(wn + ":" + key, out d) && key[0] == 'C')
            {
                // nhịp combo chưa khai báo: quái quay vòng các đòn đã có, người chơi theo đòn 1 / 2
                int have = 0;
                while (have < 6 && mvTable.ContainsKey(wn + ":C" + have)) have++;
                int pick = player || have == 0 ? (state == "Attack2" ? 1 : 0) : step % have;
                mvTable.TryGetValue(wn + ":C" + pick, out d);
                if (d == null) mvTable.TryGetValue(wn + ":C0", out d);
            }
            if (d == null) return;
            mvMode = state;

            // thời điểm trúng: niệm phép bung ra gần như ngay (phép đã phát), đòn theo hướng do controller hẹn, combo theo clip gốc
            int hn = 0;
            if (state == "Cast" && player) mvH[hn++] = 0.14f;
            else if (h1 > 0f) { mvH[hn++] = h1; if (h2 > 0f) mvH[hn++] = h2; }
            else if (clip != null) for (int i = 0; i < clip.hits.Length && hn < mvH.Length; i++) mvH[hn++] = clip.hits[i];
            if (hn == 0) mvH[hn++] = 0.45f;

            mv = d;
            const float lead = 0.035f;              // khung trúng hiện ra sớm hơn lúc trúng một chút để mắt kịp thấy
            int n = Mathf.Min(d.t.Length, mvStart.Length);
            mvStrikeN = Mathf.Min(d.strikes, mvStrike.Length);
            for (int j = 0; j < mvStrikeN; j++)
            {
                float s = j < hn ? mvH[j] : Mathf.Min(0.9f, (j > 0 ? mvStrike[j - 1] + lead : 0.3f) + 0.16f);
                if (j > 0) s = Mathf.Max(s, mvStrike[j - 1] + lead + 0.06f);
                mvStrike[j] = Mathf.Clamp(s - lead, 0f, 0.95f);
            }
            int first = 0;
            while (first < n && !d.t[first].hit) first++;
            MvSpread(0, first, 0f, mvStrikeN > 0 ? mvStrike[0] : 0.45f, true);
            mvRecover = 0.6f;
            int sj = 0;
            for (int i = first; i < n; sj++)
            {
                if (sj >= mvStrikeN) { MvSpread(i, n, mvStart[Mathf.Max(0, i - 1)], 0.97f, false); break; }
                mvStart[i] = mvStrike[sj];
                int nx = i + 1;
                while (nx < n && !d.t[nx].hit) nx++;
                float a, b;
                if (nx < n && sj + 1 < mvStrikeN)
                {
                    float gap = mvStrike[sj + 1] - mvStrike[sj];
                    a = mvStrike[sj] + Mathf.Min(0.1f, gap * 0.5f); b = mvStrike[sj + 1];
                }
                else
                {
                    a = mvStrike[sj] + Mathf.Max(0.08f, (1f - mvStrike[sj]) * 0.32f); b = 0.97f;
                    mvRecover = a;
                }
                MvSpread(i + 1, nx, a, b, false);
                i = nx;
            }
            // niệm phép: giữ dáng bung phép tới khi khung thu về bắt đầu (khung trúng được lặp lại để giữ lâu)
            if (state == "Cast" && n > 1) mvRecover = Mathf.Max(mvRecover, mvStart[n - 1]);
        }

        void MvSpread(int from, int to, float a, float b, bool holdLast)
        {
            int c = to - from;
            if (c <= 0) return;
            if (b < a) b = a;
            float step = (b - a) / (c + (holdLast ? 0.8f : 0f));       // khung gồng cuối giữ gấp ~1.8 lần
            for (int q = 0; q < c; q++) mvStart[from + q] = a + q * step;
        }

        bool MvFrame(out Sprite[] fr, out int idx)
        {
            fr = null; idx = 0;
            float u = Mathf.Clamp01(sheetU);
            int n = Mathf.Min(mv.t.Length, mvStart.Length), ti = 0;
            for (int i = 1; i < n; i++) if (u >= mvStart[i]) ti = i;
            MvTok tk = mv.t[ti];
            fr = MvSheet(tk.c);
            if (fr == null) return false;
            idx = Mathf.Clamp(tk.f, 0, fr.Length - 1);
            mvTok = ti;
            return true;
        }

        /// <summary>Điểm đặt hiệu ứng của khung đang hiện: đầu vũ khí phía trước (hoặc điểm cao nhất), toạ độ thế giới.</summary>
        Vector3 MvTip(bool up)
        {
            if (mv != null && mvTok >= 0 && mvTok < mv.t.Length && shMain != null)
            {
                MvTok tk = mv.t[mvTok];
                Sprite[] fr = MvSheet(tk.c);
                Vector2 top, fwd;
                if (fr != null && SheetLib.Tips(fr, Mathf.Clamp(tk.f, 0, fr.Length - 1), out top, out fwd))
                    return shMain.transform.TransformPoint(up ? new Vector3(top.x, top.y - 0.06f, 0f) : new Vector3(fwd.x - 0.06f, fwd.y, 0f));
            }
            float k = BodyScale;
            return transform.position + new Vector3(FaceDir * (up ? 0.15f : 0.9f) * k, (up ? 1.9f : 1.15f) * k, 0f);
        }

        /// <summary>Dáng thân theo đòn: gồng (ngả + lùi nhẹ + nén) -> trúng (chúi + đẩy tới + giãn, nảy nhẹ mỗi nhát) -> thu về.</summary>
        void MvPose(out float rot, out float push, out float sx, out float sy)
        {
            rot = push = sx = sy = 0f;
            float u = Mathf.Clamp01(sheetU);
            float s0 = mvStrikeN > 0 ? mvStrike[0] : 0.45f;
            float hp = mv.hp;
            if (u < s0)
            {
                float k = s0 > 0.001f ? u / s0 : 1f;
                k = 1f - (1f - k) * (1f - k);
                rot = mv.wr * k; push = -Mathf.Abs(hp) * 0.3f * k; sx = 0.03f * k; sy = -0.04f * k;
            }
            else if (u < mvRecover)
            {
                int j = 0;
                for (int q = 1; q < mvStrikeN; q++) if (u >= mvStrike[q]) j = q;
                float kick = Mathf.Exp(-(u - mvStrike[j]) * clipDur * 22f);
                float beat = j % 2 == 1 ? 1.35f : 1f;          // nhát chẵn / lẻ chúi + đẩy khác nhau -> chuỗi nhiều nhát có nhịp
                rot = mv.hr * beat; push = hp * beat * (0.75f + 0.25f * kick); sx = 0.05f * kick; sy = -0.02f * kick;
            }
            else
            {
                float k = Mathf.Clamp01((u - mvRecover) / Mathf.Max(0.05f, 1f - mvRecover));
                k = k * k * (3f - 2f * k);
                rot = mv.hr * (1f - k); push = hp * 0.75f * (1f - k);
            }
        }

        /// <summary>Khoảnh khắc khung trúng thứ j hiện ra: vệt đòn đúng nhát đó, viền sáng loé, thân giật tới.</summary>
        void MvStrikeFx(int j)
        {
            bool heavy = mode == "Heavy" || (mv != null && mv.big);
            strikeGlow = heavy ? 1f : 0.7f;
            if (mode == "Cast" || mode == "Raise") { MvCastFx(); return; }
            fxStrike = j;
            if (mode != "Throw" && mode != "Sweep" && mode != "Shoot" && !MvRanged) FireSwing();
            if (vm == null) vm = GetComponent<VisualMotion>();
            if (vm != null) vm.StrikeKick(heavy ? 1.7f : (mode == "Thrust" ? 1.4f : (mvStrikeN > 1 ? 0.7f : 1f)));
        }

        /// <summary>Niệm phép: loé sáng + vòng sóng ở đầu vũ khí theo màu hệ phép, đốm sáng bám đầu vũ khí suốt lúc giữ;
        /// phép đánh có thêm vệt phóng tới, phép buff / hồi có quầng sáng sau lưng.</summary>
        void MvCastFx()
        {
            castGlow = 1f;
            int d = FaceDir;
            float k = BodyScale * (castUlt ? 1.3f : 1f);
            bool fwd = castStrikeNow;
            Vector3 tip = MvTip(!fwd);
            Color c = castCol, hot = Color.Lerp(castCol, Color.white, 0.5f);
            PaintFx.Play("p_sparkle", tip, 1.3f * k, 0.32f, 35).Grow(0.25f, 1.1f).Fade(0.03f, 0.3f)
                .Rotate(UnityEngine.Random.Range(-14f, 14f)).Tint(new Color(hot.r, hot.g, hot.b, 1f));
            PaintFx.Play("p_ring", tip, 0.8f * k, 0.3f, 34).Grow(0.25f, 1.6f).Fade(0.02f, 0.25f).Tint(new Color(c.r, c.g, c.b, 0.9f));
            PaintFx.Play("p_glow", tip, 0.7f * k, 0.5f, 34).Grow(0.7f, 1f).Pulse(0.18f).Fade(0.05f, 0.55f)
                .Tint(new Color(c.r, c.g, c.b, 0.8f)).Follow(transform, tip - transform.position);
            if (fwd)
                PaintFx.Play("p_streak", tip + new Vector3(d * 0.55f * k, 0f, 0f), 1.5f * k, 0.22f, 35)
                    .Grow(new Vector2(0.3f, 1f), new Vector2(1.25f, 1f)).Fade(0.02f, 0.3f).Tint(new Color(hot.r, hot.g, hot.b, 0.95f));
            else
            {
                Vector3 mid = new Vector3(0f, 1.05f * BodyScale, 0f);
                PaintFx.Play("p_glow", transform.position + mid, 2.3f * k, 0.6f, baseOrder - 1).Grow(0.7f, 1.12f).Fade(0.08f, 0.4f)
                    .Tint(new Color(c.r, c.g, c.b, 0.42f)).Follow(transform, mid);
            }
        }

        /// <summary>Chọn khung cho Player cầm vũ khí có bộ ảnh riêng. false = để switch chung xử lý.</summary>
        bool PlayerSheet(string m, out Sprite[] fr, out int idx)
        {
            fr = null; idx = 0;
            if (MvOn && MvFrame(out fr, out idx)) return true;
            string wp = WeaponPrefix;
            PFrames f = PF(weapon);
            switch (m)
            {
                case "Block":
                    fr = SheetLib.Get(wp + "HIT"); idx = f.block; break;
                case "Crouch":
                    fr = SheetLib.Get(wp + "HIT"); idx = f.crouch; break;
                case "Cast":
                {
                    // giơ vũ khí lên, giữ lúc phép bung ra, rồi thu về
                    fr = SheetLib.Get(wp + "ATTACK2");
                    if (fr == null) break;
                    int last = fr.Length - 1, c = Mathf.Clamp(f.cast, 0, last);
                    float u = Mathf.Clamp01(sheetU);
                    // không đi qua các khung chém thấp ở giữa: đứng thủ -> giơ thẳng lên -> 2 khung thu về
                    if (u < 0.12f) idx = 0;
                    else if (u < 0.8f) idx = c;
                    else idx = u < 0.9f ? Mathf.Max(c, last - 1) : last;
                    break;
                }
                case "Attack1": case "Attack": case "Thrust": case "Shoot":
                    fr = SheetLib.Get(wp + "ATTACK1");
                    if (fr != null) idx = (int)(HitMap(sheetU, f.s1) * fr.Length);
                    break;
                case "Attack2": case "Rising": case "Throw":
                    fr = SheetLib.Get(wp + "ATTACK2");
                    if (fr != null) idx = (int)(HitMap(sheetU, f.s2) * fr.Length);
                    break;
                case "Heavy":
                    fr = SheetLib.Get(wp + (f.heavyA2 ? "ATTACK2" : "ATTACK1"));
                    if (fr != null) idx = (int)(HitMap(sheetU, f.heavyA2 ? f.s2 : f.s1) * fr.Length);
                    break;
                default: return false;
            }
            if (fr == null) return false;
            idx = Mathf.Clamp(idx, 0, fr.Length - 1);
            return true;
        }

        Sprite[] G(string n)
        {
            if (shPre.Length == 0)
            {
                if (WS)
                {
                    string wp = WeaponPrefix;
                    if (SheetLib.Has(wp + "IDLE"))
                    {
                        string wq = n == "RUN" ? "WALK" : n;
                        Sprite[] wr = SheetLib.Get(wp + wq);
                        if (wr != null) return wr;
                    }
                    else if (n == "IDLE")
                    {
                        Sprite[] ow = SheetLib.Get("IDLE_" + weapon.ToString().ToLower());
                        if (ow != null) return ow;
                    }
                }
                return SheetLib.Get(n);
            }
            string q = n;
            switch (n)
            {
                case "HEAVY": q = shPre == "BOSS_" ? "SLAM" : (shPre == "CASTER_" ? "CAST" : "ATTACK"); break;
                case "ATTACK1": case "ATTACK2": case "SKILL1": q = shPre == "CASTER_" ? "CAST" : "ATTACK"; break;
                case "SKILL2": q = shPre == "CASTER_" ? "SUMMON" : "ATTACK"; break;
                case "SKILL3": q = shPre == "SHIELD_" ? "DASH" : (shPre == "CASTER_" ? "CAST" : "ATTACK"); break;
                case "BLOCK": q = "IDLE"; break;
            }
            Sprite[] r = SheetLib.Get(shPre + q);
            if (r == null && q == "RUN") r = SheetLib.Get(shPre + "WALK");
            return r ?? SheetLib.Get(shPre + "IDLE");
        }

        string bossPre;                 // "B1_".."B5_" khi boss có bộ hoạt ảnh riêng

        Sprite[] BossGet(params string[] names)
        {
            for (int i = 0; i < names.Length; i++)
            {
                Sprite[] r = SheetLib.Get(bossPre + names[i]);
                if (r == null && shPre != bossPre) r = SheetLib.Get(shPre + names[i]);
                if (r != null) return r;
            }
            return null;
        }

        /// <summary>Chọn khung cho boss có bộ hoạt ảnh riêng: mỗi trạng thái của BossBrain có clip của nó.</summary>
        bool BossSheet(string m, out Sprite[] fr, out int idx)
        {
            fr = null; idx = 0;
            bool loop = false; float fps = 7f, strike = -1f; bool reverse = false;
            switch (m)
            {
                case "Idle": fr = BossGet("IDLE"); loop = true; break;
                case "Walk": fr = BossGet("WALK"); loop = true; fps = 9f; break;
                case "Run": fr = BossGet("RUN", "WALK"); loop = true; fps = 12f; break;
                case "Attack": case "Attack1": case "Thrust": case "Heavy":
                    fr = BossGet("ATTACK", "CAST"); strike = variant == 2 ? 0.44f : 0.6f; break;
                case "Attack2": case "Rising": case "Throw": case "Sweep":
                    fr = BossGet("ATTACK2", "ATTACK", "CAST"); strike = 0.6f; break;
                case "Shoot": fr = BossGet("SHOOT", "ATTACK", "CAST"); strike = variant == 3 || variant == 4 ? 0.85f : 0.6f; break;
                case "Cast": fr = BossGet("CAST", "ATTACK"); break;
                case "Raise": fr = BossGet("RAISE", "CAST", "SLAM"); break;
                case "Slam": fr = BossGet("SLAM", "ATTACK", "CAST"); break;
                case "Lunge": fr = BossGet("LUNGE", "WALK"); break;
                case "Hit": fr = BossGet("HIT"); break;
                case "Death": case "Knockdown": fr = BossGet("DEATH"); break;
                case "GetUp": fr = BossGet("DEATH"); reverse = true; break;
                default: return false;
            }
            if (fr == null) return false;
            int n = fr.Length;
            if (loop) idx = (int)(shTime * fps) % n;
            else if (strike > 0f) idx = (int)(HitMap(sheetU, strike) * n);
            else idx = (int)(sheetU * n);
            idx = Mathf.Clamp(idx, 0, n - 1);
            if (reverse) idx = n - 1 - idx;
            return true;
        }

        void BuildSheet()
        {
            sheetMode = true;
            shPre = style == RigStyle.Archer ? "ARCHER_" : (style == RigStyle.Caster ? "CASTER_" : (style == RigStyle.Shield ? "SHIELD_" : (style == RigStyle.Boss ? "BOSS_" : "")));
            // Boss dùng bộ ảnh đúng vai của mình: Marksman (3) = cung thủ, Caster (4) = pháp sư; Brute / Duelist / Final giữ bộ đấu sĩ.
            if (style == RigStyle.Boss)
            {
                if (variant == 3 && SheetLib.Has("ARCHER_IDLE")) shPre = "ARCHER_";
                else if (variant == 4 && SheetLib.Has("CASTER_IDLE")) shPre = "CASTER_";
                // bộ hoạt ảnh riêng của từng boss (Tools/BossSheets): B1_..B5_. Clip nào boss không có thì lấy từ bộ gốc (shPre).
                string bp = "B" + variant + "_";
                if (SheetLib.Has(bp + "IDLE")) { bossPre = bp; shPre = bp; }
                else if (SheetLib.Has(bp + "LUNGE") || SheetLib.Has(bp + "RAISE")) bossPre = bp;
            }
            var go = new GameObject("Sheet");
            go.layer = gameObject.layer;
            go.transform.SetParent(root, false);
            shMain = go.AddComponent<SpriteRenderer>();
            shMain.sortingOrder = baseOrder + 3;
            for (int i = 0; i < 8; i++)
            {
                var rg = new GameObject("rim" + i);
                rg.layer = gameObject.layer;
                rg.transform.SetParent(go.transform, false);
                rg.transform.localPosition = RimOff[i];
                shRim[i] = rg.AddComponent<SpriteRenderer>();
                shRim[i].sortingOrder = baseOrder + 2;
            }
            HideParts();
        }

        void HideParts()
        {
            for (int i = 0; i < all.Count; i++)
            {
                var p = all[i];
                if (p == null) continue;
                if (p.fill != null) p.fill.enabled = false;
                if (p.rim != null) p.rim.enabled = false;
            }
            if (tipT != null) { Destroy(tipT.gameObject); tipT = null; trail = null; }
        }

        Sprite[] lowSet;
        int lowIdx;
        bool lowTried;

        /// <summary>Khung hình thấp nhất (ngồi) trong các đòn sẵn có: dùng cho tư thế ngồi và quét chân.</summary>
        Sprite[] LowSet(out int idx)
        {
            if (!lowTried)
            {
                lowTried = true;
                string[] names = { "ATTACK2", "ATTACK1", "HIT" };
                int best = int.MaxValue;
                for (int i = 0; i < names.Length; i++)
                {
                    if (i == 2 && lowSet != null) break;           // HIT chỉ dùng khi không có khung đòn nào
                    Sprite[] s = G(names[i]);
                    if (s == null) continue;
                    int k; int top = SheetLib.LowestFrame(s, out k);
                    if (top >= 0 && top < best - 2) { best = top; lowSet = s; lowIdx = k; }
                }
                if (lowSet == null) { lowSet = G("IDLE"); lowIdx = 0; }
            }
            idx = lowIdx;
            return lowSet;
        }

        float HitMap(float su, float strike)
        {
            float oh = Mathf.Clamp(sheetHit, 0.05f, 0.95f);
            return su < oh ? su / oh * strike : strike + (su - oh) / (1f - oh) * (1f - strike);
        }

        // ---------------------------------------------------------------- vệt chém + bóng mờ (chế độ sheet)
        bool swingFired;
        float nextGhost;

        int FaceDir { get { return visual != null && visual.lossyScale.x < 0f ? -1 : 1; } }
        float BodyScale { get { return heightScale * Mathf.Abs(transform.lossyScale.y); } }

        /// <summary>Để lại 1 bóng mờ tại vị trí hiện tại (gọi trước khi dịch chuyển tức thời).</summary>
        public void SpawnGhost(float life = 0.3f, float alpha = 0.5f)
        {
            if (!sheetMode || shMain == null || !shMain.enabled) return;
            Color c = rimCol; c.a = alpha;
            Afterimage.Spawn(shMain, c, life);
        }

        float SwingRadius()
        {
            if (WS)
            {
                switch (weapon)
                {
                    case RigWeapon.Dagger: return 0.85f;
                    case RigWeapon.Spear: return 1.5f;
                    case RigWeapon.Greatsword: case RigWeapon.Cleaver: return 1.75f;
                    case RigWeapon.Staff: return 1.75f;      // tầm gậy dài hơn kiếm
                    case RigWeapon.Kusarigama: return 2.5f;
                    case RigWeapon.Gloves: return 0.65f;
                    default: return 1.25f;
                }
            }
            switch (style)
            {
                case RigStyle.Rusher: return 0.9f;
                case RigStyle.Shield: return 1.15f;
                case RigStyle.Boss: return variant == 2 ? 1.05f : 1.45f;
                default: return 1.2f;
            }
        }

        /// <summary>Vệt chém cong ngay trước khoảnh khắc trúng đòn, hình dạng theo loại đòn và vũ khí.</summary>
        void FireSwing()
        {
            int d = FaceDir;
            float k = BodyScale, r = SwingRadius() * k;
            Vector3 c = transform.position + new Vector3(d * 0.12f * k, 1.12f * k, 0f);
            Color col = Color.Lerp(rimCol, Color.white, 0.6f); col.a = 1f;
            bool player = WS;
            if (player && PlayerSwingFx(c, d, k, col)) return;      // mỗi vũ khí một kiểu vệt riêng
            bool thin = player && weapon == RigWeapon.Kusarigama;
            float life = player && (weapon == RigWeapon.Dagger || weapon == RigWeapon.Gloves) ? 0.13f : 0.18f;
            // giáo: đòn thường là đâm thẳng -> vệt thẳng thay cho lưỡi liềm
            bool stab = player && weapon == RigWeapon.Spear && (mode == "Attack1" || mode == "Attack2" || mode == "Attack");
            switch (mode)
            {
                case "Attack1": case "Attack":
                    if (stab) HitFx.Slash(c + new Vector3(d * 1.2f * k, -0.1f * k, 0f), d, 0f, 2.3f * k, 0.09f, col, 0.14f);
                    else SwingArc.Spawn(c, d, r, 70f, -35f, col, life);
                    break;
                case "Attack2":
                    if (stab) HitFx.Slash(c + new Vector3(d * 1.2f * k, 0.05f * k, 0f), d, 6f, 2.3f * k, 0.09f, col, 0.14f);
                    else SwingArc.Spawn(c, d, r * 0.95f, -55f, 45f, col, life);
                    break;
                case "Heavy":
                    SwingArc.Spawn(c, d, r * 1.28f, 95f, -55f, col, life + 0.08f);
                    SwingArc.Spawn(c, d, r * 1.05f, 95f, -55f, new Color(1f, 1f, 1f, 0.55f), life + 0.03f);
                    break;
                case "Rising":
                    SwingArc.Spawn(c + new Vector3(0f, -0.2f * k, 0f), d, r * 1.05f, -70f, 80f, col, life + 0.03f);
                    break;
               case "Thrust":
                    if (!player) HitFx.Slash(c + new Vector3(d * 1.1f * k, -0.15f * k, 0f), d, 0f, 2.1f * k, 0.09f, col, 0.15f);
                    break;
                default: return;
            }
            // gậy: xoay trúng cả hai phía -> thêm nửa vệt phía sau lưng
            if (player && weapon == RigWeapon.Staff && mode != "Thrust")
                SwingArc.Spawn(c, -d, r * 0.8f, -35f, 40f, new Color(col.r, col.g, col.b, 0.35f), life);
            if (thin) { }
        }

        /// <summary>
        /// Vệt đòn của người chơi theo loại vũ khí, dài đúng tầm thật của vũ khí:
        /// giáo = đâm thẳng (dài nhất trừ xích), găng = cú đấm ngắn bung vòng, dao găm = 2 nhát chéo chữ X sát người, đại đao = bổ dọc từ trên đầu,
        /// gậy = xoay trước + sau lưng, xích liềm = quất dây thẳng ra xa + lưỡi liềm ở đầu, kiếm = chém chéo (giữ trăng khuyết).
        /// Trả về false để dùng vệt chung (kiếm).
        /// </summary>
        bool PlayerSwingFx(Vector3 c, int d, float k, Color col)
        {
            string m = mode;
            bool heavy = m == "Heavy", rising = m == "Rising", thrust = m == "Thrust", second = m == "Attack2";
            if (!(heavy || rising || thrust || second || m == "Attack1" || m == "Attack")) return false;
            float aim = rising ? 32f : (second ? 8f : 0f);      // hướng đòn: chém lùi hất lên
            Color soft = new Color(col.r, col.g, col.b, 0.5f);
            switch (weapon)
            {
                case RigWeapon.Spear:
                {
                    Vector3 o = c + new Vector3(d * 0.1f * k, -0.12f * k, 0f);
                    float len = (heavy || thrust ? 2.7f : 2.25f) * k;
                    HitFx.Stab(o, d, aim, len, heavy ? 0.13f : 0.09f, col, 0.13f);
                    if (heavy) HitFx.Stab(o + new Vector3(0f, 0.12f * k, 0f), d, aim + 4f, len * 0.85f, 0.06f, soft, 0.16f);      // đòn kết: đâm 2 mũi
                    return true;
                }
                case RigWeapon.Gloves:
                {
                    // theo bảng đòn - vệt đi từ vai tới đúng nắm đấm / gối / bàn chân của khung đang hiện
                    if (MvOn && mvTok >= 0)
                    {
                        Vector3 sh = c + new Vector3(0f, 0.12f * k, 0f);
                        Vector3 hitP = MvTip(mv.t[mvTok].up);
                        Vector3 v = hitP - sh;
                        float ang = Mathf.Atan2(v.y, Mathf.Abs(v.x)) * Mathf.Rad2Deg;
                        HitFx.Stab(sh, d, ang, Mathf.Max(0.3f * k, v.magnitude), 0.07f, soft, 0.09f);
                        Vfx.RingWave(hitP, col, 0.08f * k, (heavy ? 0.75f : 0.5f) * k, 0.14f);
                        return true;
                    }
                    // cú đấm: vệt ngắn sau nắm tay + vòng bung ở điểm chạm, tầm rất ngắn
                    float reach = (heavy ? 0.95f : 0.8f) * k;
                    float a = (heavy ? 55f : aim) * Mathf.Deg2Rad;            // đòn kết găng = móc lên
                    Vector3 fist = c + new Vector3(d * Mathf.Cos(a) * reach, Mathf.Sin(a) * reach - 0.05f * k, 0f);
                    HitFx.Stab(c + new Vector3(0f, -0.05f * k, 0f), d, heavy ? 55f : aim, reach, 0.07f, soft, 0.09f);
                    Vfx.RingWave(fist, col, 0.08f * k, (heavy ? 0.75f : 0.5f) * k, 0.14f);
                    return true;
                }
                case RigWeapon.Dagger:
                {
                    // 2 nhát chéo ngắn chữ X sát người
                    Vector3 p = c + new Vector3(d * 0.62f * k, -0.05f * k, 0f);
                    float len = (thrust ? 1.5f : 1.05f) * k;
                    if (thrust) { HitFx.Stab(c, d, aim + (fxStrike == 1 ? -10f : 0f), len, 0.07f, col, 0.1f); return true; }
                    if (MvOn && fxStrike == 1)
                    {
                        // nhát thứ 2 là một đường rạch ngang thấp hơn, không lặp lại chữ X
                        HitFx.Slash(p + new Vector3(d * 0.1f * k, -0.12f * k, 0f), d, -12f + aim, len * 1.2f, 0.07f, col, 0.11f);
                        return true;
                    }
                    HitFx.Slash(p, d, 38f + aim, len, 0.06f, col, 0.1f);
                    HitFx.Slash(p, d, -38f + aim, len, 0.06f, soft, 0.12f);
                    return true;
                }
                case RigWeapon.Greatsword:
                {
                    // bổ dọc: lưỡi đi từ sau đầu vòng qua đỉnh xuống trước mặt, đòn kết có bụi + sóng chấn ở đất
                    float r = SwingRadius() * k;
                    if (rising) { SwingArc.Spawn(c, d, r, -80f, 95f, col, 0.2f); return true; }
                    // đòn thường theo bảng đòn là chém ngang ngang hông -> vệt ngang; bổ dọc dành cho đòn kết
                    if (MvOn && (m == "Attack1" || m == "Attack" || thrust)) { SwingArc.Spawn(c + new Vector3(0f, -0.15f * k, 0f), d, r * 1.05f, 55f, -40f, col, 0.2f); return true; }
                    SwingArc.Spawn(c, d, r * (heavy ? 1.25f : 1.05f), 150f, -80f, col, heavy ? 0.26f : 0.2f);
                    if (heavy)
                    {
                        Vector3 g = new Vector3(transform.position.x + d * r * 0.9f, transform.position.y + 0.05f, 0f);
                        Vfx.Dust(g, 10, 2.4f, 1.1f);
                        Vfx.RingWave(g, soft, 0.2f * k, 1.4f * k, 0.25f);
                    }
                    return true;
                }
                case RigWeapon.Staff:
                {
                    // xoay gậy: vòng trước mặt + nửa vòng sau lưng (đánh cả hai phía), đòn đâm thì chọc thẳng
                    float r = SwingRadius() * k;
                    if (thrust) { HitFx.Stab(c, d, aim + (fxStrike == 1 ? -8f : 0f), r * 1.3f, 0.09f, col, 0.12f); return true; }
                    if (MvOn && fxStrike == 1)
                    {
                        // nhát thứ 2 của gậy = đầu gậy sau quét ra sau lưng
                        SwingArc.Spawn(c, -d, r * 0.95f, -80f, 80f, col, 0.18f, 0.55f);
                        SwingArc.Spawn(c, d, r * 0.7f, 40f, -40f, soft, 0.16f, 0.55f);
                        return true;
                    }
                    SwingArc.Spawn(c, d, r, 90f + aim, -90f + aim, col, 0.18f, 0.55f);
                    SwingArc.Spawn(c, -d, r * 0.85f, -90f, 90f, soft, 0.18f, 0.55f);
                    return true;
                }
                case RigWeapon.Kusarigama:
                    return true;      // xích + lưỡi liềm đã vẽ theo tầm thật ở PlayerController.HitPass mỗi nhát - không vẽ lần 2
                default:
                   return false;
            }
        }

        float ghostTrailEnd, nextTwin;
        /// <summary>Trong `seconds` giây liên tục để lại bóng tím sau lưng (phép Twin Shadow). 0 = tắt.</summary>
        public void GhostTrail(float seconds) { ghostTrailEnd = seconds > 0f ? Time.time + seconds : 0f; }

        void SheetFx(float dt)
        {
            if (Time.time < ghostTrailEnd && time >= nextTwin && shMain != null && shMain.enabled)
            {
                nextTwin = time + 0.14f;      // vệt bóng Twin Shadow thưa + nhạt hơn
                Afterimage.Spawn(shMain, new Color(0.62f, 0.42f, 1f, 0.26f), 0.24f, new Vector3(-FaceDir * 0.32f * BodyScale, 0f, 0f));
            }
            if (MvOn)
            {
                // mỗi nhát một vệt + loé viền, đúng lúc khung trúng của nhát đó hiện ra
                while (mvFx < mvStrikeN && sheetU >= mvStrike[mvFx]) { MvStrikeFx(mvFx); mvFx++; }
            }
            else if (clip != null && !swingFired && IsAttackMode(mode) && mode != "Throw" && mode != "Sweep" && sheetU >= sheetHit - 0.16f)
            {
                swingFired = true;
                FireSwing();
            }
            // bóng mờ khi lao nhanh (đâm lao, lướt, bị hất văng)
            float sp = Mathf.Abs(vx);
            bool dashMove = mode == "Thrust" || mode == "Lunge";
            if (sp < 60f && (sp > 8.5f || (dashMove && sp > 3.2f)) && time >= nextGhost && shMain != null && shMain.enabled)
            {
                nextGhost = time + 0.04f;
                Color g = rimCol; g.a = 0.38f;
                Afterimage.Spawn(shMain, g, 0.2f);
            }
        }

        // ---------------------------------------------------------------- dáng thân theo từng đòn (nghiêng / đẩy / nén giãn khung hình)
        float poseRot, posePush, poseSx, poseSy;
        void PoseXf(float dt, float baseK)
        {
            float rot = 0f, push = 0f, sx = 0f, sy = 0f, rate = 18f;
            if (MvOn) { MvPose(out rot, out push, out sx, out sy); rate = 34f; }
            float k = 1f - Mathf.Exp(-dt * rate);
            poseRot = Mathf.Lerp(poseRot, rot, k);
            posePush = Mathf.Lerp(posePush, push, k);
            poseSx = Mathf.Lerp(poseSx, sx, k);
            poseSy = Mathf.Lerp(poseSy, sy, k);
            Transform t = shMain.transform;
            t.localRotation = Mathf.Abs(poseRot) < 0.05f ? Quaternion.identity : Quaternion.Euler(0f, 0f, poseRot);
            t.localPosition = Mathf.Abs(posePush) < 0.002f ? Vector3.zero : new Vector3(posePush, 0f, 0f);
            Vector3 sc = new Vector3(baseK * (1f + poseSx), baseK * (1f + poseSy), 1f);
            if ((t.localScale - sc).sqrMagnitude > 1e-8f) t.localScale = sc;
        }
        void SheetUpdate(float dt)
        {
            shTime += dt;
            Sprite[] fr = null;
            int idx = 0;
            string m = mode;
            mvTok = -1;
            bool done = WS && shPre.Length == 0 && SheetLib.Has(WeaponPrefix + "IDLE") && PlayerSheet(m, out fr, out idx);
            if (!done && MvOn) done = MvFrame(out fr, out idx);          // quái / boss theo bảng đòn
            if (!done && bossPre != null) done = BossSheet(m, out fr, out idx);
            if (!done)
            switch (m)
            {
                case "Run": fr = G("RUN"); if (fr != null) idx = (int)(shTime * (fr.Length <= 8 ? 12f : 14f)) % fr.Length; break;
                case "Walk": fr = G("WALK"); if (fr != null) idx = (int)(shTime * 9f) % fr.Length; break;
               case "Attack1": case "Attack": case "Shoot": fr = G("ATTACK1"); if (fr != null) idx = Mathf.Min(fr.Length - 1, (int)(HitMap(sheetU, 0.31f) * fr.Length)); break;
                case "Attack2": fr = G("ATTACK2"); if (fr != null) idx = Mathf.Min(fr.Length - 1, (int)(HitMap(sheetU, 0.44f) * fr.Length)); break;
                case "Block": fr = G("BLOCK"); if (fr != null) idx = Mathf.Min(4, fr.Length - 1); break;
                case "Hit": fr = G("HIT"); if (fr != null) idx = Mathf.Min(fr.Length - 1, (int)(sheetU * fr.Length)); break;
                case "Death": fr = G("DEATH"); if (fr != null) idx = Mathf.Min(fr.Length - 1, (int)(sheetU * fr.Length)); break;
                case "Cast": fr = G("SKILL1"); if (fr != null) idx = Mathf.Min(fr.Length - 1, (int)(sheetU * fr.Length)); break;
                case "Raise": fr = G("SKILL2"); if (fr != null) idx = Mathf.Min(fr.Length - 1, (int)(sheetU * fr.Length)); break;
                case "Slam": fr = G("HEAVY"); if (fr != null) idx = Mathf.Min(fr.Length - 1, (int)(sheetU * fr.Length)); break;
                case "Lunge": fr = G("SKILL3"); if (fr != null) idx = Mathf.Min(fr.Length - 1, (int)(sheetU * fr.Length)); break;
                case "Thrust": case "Heavy":
                    fr = G("ATTACK1"); if (fr != null) idx = Mathf.Min(fr.Length - 1, (int)(HitMap(sheetU, 0.31f) * fr.Length)); break;
                case "Rising": case "Throw":
                    fr = G("ATTACK2"); if (fr != null) idx = Mathf.Min(fr.Length - 1, (int)(HitMap(sheetU, 0.44f) * fr.Length)); break;
                case "Crouch":
                case "Sweep":
                {
                    int low;
                    fr = LowSet(out low);
                    if (fr != null)
                    {
                        if (m == "Sweep" && sheetU < 0.3f) idx = Mathf.RoundToInt(sheetU / 0.3f * low);
                        else if (m == "Sweep" && sheetU > 0.8f) idx = Mathf.Min(fr.Length - 1, low + Mathf.RoundToInt((sheetU - 0.8f) / 0.2f * 1f));
                        else idx = low;
                    }
                    break;
                }
                case "Knockdown":
                    fr = G("DEATH"); if (fr != null) idx = Mathf.Min(fr.Length - 1, (int)(sheetU * fr.Length)); break;
                case "GetUp":
                    fr = G("DEATH"); if (fr != null) idx = Mathf.Clamp(fr.Length - 1 - (int)(sheetU * fr.Length), 0, fr.Length - 1); break;
                default: fr = G("IDLE"); if (fr != null) idx = (int)(shTime * 7f) % fr.Length; break;
            }
            if (fr == null) return;
            Sprite sp = fr[Mathf.Clamp(idx, 0, fr.Length - 1)];
            // đòn lớn (đòn kết, vật) để lại bóng mờ của khung gồng ngay lúc vung -> thấy rõ đường đòn
            if (mvTok != mvLastTok)
            {
                if (mvTok >= 0 && mv != null && mv.big && mv.t[mvTok].hit && shMain.sprite != null && shMain.enabled)
                {
                    Color g = Color.Lerp(rimCol, Color.white, 0.3f); g.a = 0.5f;
                    Afterimage.Spawn(shMain, g, 0.22f);
                }
                mvLastTok = mvTok;
            }
            shMain.sprite = sp;
            PoseXf(dt, WS ? SheetLib.PlayerScale(fr) : 1f);
            strikeGlow = Mathf.Max(0f, strikeGlow - dt * 6f);
            if ((mode == "Cast" || mode == "Raise") && MvOn)
            {
                float u = Mathf.Clamp01(sheetU), s0 = mvStrikeN > 0 ? Mathf.Max(0.01f, mvStrike[0]) : 0.1f;
                castGlow = u < s0 ? u / s0 : (u < mvRecover ? 1f - 0.25f * (u - s0) / Mathf.Max(0.01f, mvRecover - s0) : 0.75f * (1f - (u - mvRecover) / Mathf.Max(0.05f, 1f - mvRecover)));
            }
            else castGlow = Mathf.Max(0f, castGlow - dt * 5f);
            // quái gồng đòn -> viền nóng dần lên (vàng cam) ở nửa sau thời gian gồng, tắt ngay khi nhát đánh ra
            float wg = 0f;
            if (style != RigStyle.Player && MvOn && mode != "Cast" && mode != "Raise" && mvStrikeN > 0)
            {
                float u = Mathf.Clamp01(sheetU), s0 = Mathf.Max(0.01f, mvStrike[0]);
                if (u < s0) wg = Mathf.Clamp01((u / s0 - 0.4f) / 0.6f);
            }
            windGlow = wg > windGlow ? wg : Mathf.Max(wg, windGlow - dt * 8f);
            Color hitC = Color.white; float hitA = 0f, alpha = 1f, hot = 0f;
            if (hitFlash != null)
            {
                hitC = hitFlash.HitColor; hitA = hitFlash.HitAlpha; hot = hitFlash.Impact;
                if (hitFlash.main != null) alpha = hitFlash.main.color.a;
            }
            // trúng đòn = loé trắng ngắn rồi về bóng đen nhanh; viền sáng bừng theo cú loé
            Color c = Color.Lerp(new Color(0.02f, 0.02f, 0.03f, 1f), new Color(1f, 0.3f, 0.25f, 1f), Mathf.Clamp01(hitA) * 0.6f);
            c = Color.Lerp(c, new Color(1f, 0.96f, 0.9f, 1f), hot * 0.85f);
            c.a = alpha;
            shMain.color = c;
            Color rc = Color.Lerp(rimCol, new Color(1f, 1f, 1f, rimCol.a), hot * 0.8f);
            // niệm phép = viền đổi sang màu hệ phép và dày lên; mỗi nhát trúng = viền loé trắng + dày lên một thoáng
            if (castGlow > 0.001f) { Color cc = Color.Lerp(castCol, Color.white, 0.2f); cc.a = rimCol.a; rc = Color.Lerp(rc, cc, Mathf.Clamp01(castGlow) * 0.9f); }
            if (windGlow > 0.001f) rc = Color.Lerp(rc, new Color(1f, 0.86f, 0.35f, rc.a), windGlow * 0.75f);
            if (strikeGlow > 0.001f) rc = Color.Lerp(rc, new Color(0.94f, 1f, 1f, rc.a), strikeGlow * 0.6f);
            rc.a *= alpha;
            float rk = 1f + Mathf.Max(Mathf.Max(strikeGlow * 0.7f, castGlow * 0.6f), windGlow * 0.55f);
            if (Mathf.Abs(rk - rimK) > 0.01f)
            {
                rimK = rk;
                for (int i = 0; i < 8; i++) shRim[i].transform.localPosition = RimOff[i] * rimK;
            }
            for (int i = 0; i < 8; i++) { shRim[i].sprite = sp; shRim[i].color = rc; }
            UpdateFilm(sp, alpha);
            SheetFx(dt);
        }

        // ---------------------------------------------------------------- lớp màng (khiên / giáp / vòm)
        // Một lớp màng mỏng bám sát hình nhân vật (cùng khung hình, cùng tư thế): quầng ngoài 12 bản sao lệch đều quanh viền
        // + một lớp phủ trong suốt trên thân, gợn sáng chạy dọc từ chân lên đầu. Thay cho bong bóng / vòm to che kín người.
        SpriteRenderer[] filmHalo;
        SpriteRenderer filmFront;
        Transform filmRoot;
        Color filmCol;
        float filmStart, filmEnd = -1f;

        /// <summary>Bật lớp màng màu c trong `seconds` giây (gọi lại thì đổi màu / gia hạn).</summary>
        public void Film(Color c, float seconds)
        {
            if (!sheetMode || shMain == null) return;
            if (filmRoot == null)
            {
                var go = new GameObject("Film");
                go.layer = gameObject.layer;
                filmRoot = go.transform;
                filmRoot.SetParent(shMain.transform, false);
                filmHalo = new SpriteRenderer[16];
                for (int i = 0; i < filmHalo.Length; i++)
                {
                    var h = new GameObject("h");
                    h.layer = gameObject.layer;
                    h.transform.SetParent(filmRoot, false);
                    filmHalo[i] = h.AddComponent<SpriteRenderer>();
                    filmHalo[i].sortingOrder = baseOrder + 1;           // sau viền sáng của nhân vật
                }
                var f = new GameObject("front");
                f.layer = gameObject.layer;
                f.transform.SetParent(filmRoot, false);
                filmFront = f.AddComponent<SpriteRenderer>();
                filmFront.sortingOrder = baseOrder + 4;                  // phủ lên thân
            }
            if (Time.time >= filmEnd) filmStart = Time.time;
            filmCol = c;
            filmEnd = Time.time + Mathf.Max(0.2f, seconds);
        }

        public void ClearFilm() { filmEnd = -1f; }

        void UpdateFilm(Sprite sp, float bodyAlpha)
        {
            if (filmRoot == null) return;
            float now = Time.time;
            bool on = now < filmEnd && GameSettings.Effects >= 0;
            filmRoot.gameObject.SetActive(on);
            if (!on) return;
            float a = Mathf.Clamp01((now - filmStart) / 0.18f) * Mathf.Clamp01((filmEnd - now) / 0.45f) * bodyAlpha;
            float breathe = 1f + 0.15f * Mathf.Sin(now * 3.4f);
            for (int i = 0; i < filmHalo.Length; i++)
            {
                // 2 vòng lệch góc nhau (trong 0.09, ngoài 0.16): viền màng mịn, không lộ từng bản sao ở chỗ mảnh (lưỡi kiếm, tóc)
                bool outer = i >= 8;
                float ang = (i % 8) * Mathf.PI * 0.25f + (outer ? Mathf.PI * 0.125f : 0f);
                filmHalo[i].sprite = sp;
                filmHalo[i].transform.localPosition = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * ((outer ? 0.16f : 0.09f) * breathe);
                filmHalo[i].color = new Color(filmCol.r, filmCol.g, filmCol.b, (outer ? 0.2f : 0.27f) * a);
            }
            // gợn sáng chạy từ chân lên đầu: độ đậm lớp phủ nhấp nhô nhẹ
            float shimmer = 0.5f + 0.5f * Mathf.Sin(now * 5.5f);
            filmFront.sprite = sp;
            filmFront.color = new Color(Mathf.Lerp(filmCol.r, 1f, 0.35f), Mathf.Lerp(filmCol.g, 1f, 0.35f), Mathf.Lerp(filmCol.b, 1f, 0.35f), (0.2f + 0.12f * shimmer) * a);
        }

        void Colorize()
        {
            Color tint = new Color(0, 0, 0, 0), hitC = Color.white;
            float hitA = 0f, alpha = 1f;
            if (hitFlash != null)
            {
                tint = hitFlash.BaseTint; hitC = hitFlash.HitColor; hitA = hitFlash.HitAlpha;
                if (hitFlash.main != null) alpha = hitFlash.main.color.a;
            }
            Color rc = rimCol; rc.a *= alpha;
            for (int i = 0; i < all.Count; i++)
            {
                Part p = all[i];
                if (p == null || p.fill == null) continue;
                if (p.img)
                {
                    Color ic = p.far ? new Color(0.5f, 0.55f, 0.62f, 1f) : Color.white;
                    ic = Color.Lerp(ic, new Color(1f, 0.3f, 0.25f, 1f), Mathf.Clamp01(hitA) * 0.8f);
                    ic.a = alpha;
                    if (p.fill.color != ic) p.fill.color = ic;
                    continue;
                }
                Color c = p.far ? FarCol : NearCol;
                c = Color.Lerp(c, new Color(tint.r, tint.g, tint.b, 1f), Mathf.Clamp01(tint.a * (style == RigStyle.Boss ? 0.25f : 0.5f)));
                c = Color.Lerp(c, new Color(hitC.r, hitC.g, hitC.b, 1f), Mathf.Clamp01(hitA));
                c.a = alpha;
                if (p.fill.color != c) p.fill.color = c;
                if (p.rim != null) p.rim.color = rc;
            }
            if (trail != null && trail.emitting == false) { }
        }

        void OnDestroy()
        {
            if (root != null) Destroy(root.gameObject);
        }
    }
}
