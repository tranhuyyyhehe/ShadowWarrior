using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>Một hình hiệu ứng tự huỷ: phóng to/thu nhỏ, mờ dần, trôi, xoay.</summary>
    public class FxObj : MonoBehaviour
    {
        public Vector3 vel;
        public float spin, gravity;
        public Transform follow;
        public Vector3 followOffset;

        SpriteRenderer sr;
        Color col;
        Vector3 s0, s1;
        float life, age, fadeIn, hold;

        public static FxObj Make(Sprite sp, Vector3 pos, Color c, Vector3 from, Vector3 to, float life, int order, float fadeIn = 0.1f, float hold = 0.5f)
        {
            var go = new GameObject("BossFx");
            go.transform.position = pos;
            go.transform.localScale = from;
            var f = go.AddComponent<FxObj>();
            f.sr = go.AddComponent<SpriteRenderer>();
            f.sr.sprite = sp;
            f.sr.sortingOrder = order;
            f.col = c; f.s0 = from; f.s1 = to; f.life = Mathf.Max(0.05f, life); f.fadeIn = fadeIn; f.hold = hold;
            f.Apply(0f);
            return f;
        }

        void Apply(float t)
        {
            float e = 1f - (1f - t) * (1f - t);
            transform.localScale = Vector3.LerpUnclamped(s0, s1, e);
            float a = t < fadeIn ? t / Mathf.Max(0.0001f, fadeIn) : (t < hold ? 1f : 1f - (t - hold) / Mathf.Max(0.0001f, 1f - hold));
            Color c = col; c.a = col.a * Mathf.Clamp01(a);
            sr.color = c;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            age += dt;
            float t = age / life;
            if (t >= 1f) { Destroy(gameObject); return; }
            if (follow != null) transform.position = follow.position + followOffset;
            else
            {
                vel.y += gravity * dt;
                transform.position += vel * dt;
            }
            if (spin != 0f) transform.Rotate(0f, 0f, spin * dt);
            Apply(t);
        }
    }

    /// <summary>Hạt bay theo đường cong tới một đích đang di chuyển (hút hồn, tụ năng lượng).</summary>
    public class SeekFx : MonoBehaviour
    {
        SpriteRenderer sr;
        Transform target;
        Vector3 start, ctrl, off;
        Color col;
        float life, age, size;

        public static void Spawn(Vector3 from, Transform to, Vector3 targetOffset, Color c, float size, float life, float bend, int order = 28)
        {
            if (to == null) return;
            var go = new GameObject("SeekFx");
            go.transform.position = from;
            var s = go.AddComponent<SeekFx>();
            s.sr = go.AddComponent<SpriteRenderer>();
            s.sr.sprite = Vfx.Dot;
            s.sr.sortingOrder = order;
            s.sr.color = c;
            s.target = to; s.off = targetOffset; s.start = from; s.col = c; s.size = size; s.life = Mathf.Max(0.05f, life);
            Vector3 mid = (from + to.position + targetOffset) * 0.5f;
            s.ctrl = mid + new Vector3(UnityEngine.Random.Range(-0.4f, 0.4f), bend, 0f);
            go.transform.localScale = Vector3.one * size;
        }

        void Update()
        {
            age += Time.deltaTime;
            float t = age / life;
            if (t >= 1f || target == null) { Destroy(gameObject); return; }
            float e = t * t;
            Vector3 end = target.position + off;
            float u = 1f - e;
            transform.position = u * u * start + 2f * u * e * ctrl + e * e * end;
            transform.localScale = Vector3.one * size * Mathf.Lerp(1f, 0.45f, t);
            Color c = col; c.a = col.a * (t < 0.15f ? t / 0.15f : 1f);
            sr.color = c;
        }
    }

    /// <summary>Hào quang riêng của boss: pháp sư có 3 đốm hồn bay quanh, ma vương bốc tàn lửa (mạnh dần theo giai đoạn), Brute bốc hơi đỏ khi nổi điên.</summary>
    public class BossAura : MonoBehaviour
    {
        EnemyController e;
        BossBrain brain;
        int id;
        float next;
        readonly List<Transform> orbs = new List<Transform>();

        public void Init(EnemyController enemy, BossBrain b, int bossId)
        {
            e = enemy; brain = b; id = bossId;
            if (id == 4)
                for (int i = 0; i < 3; i++)
                {
                    var go = new GameObject("Wisp");
                    go.transform.SetParent(transform, false);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = Vfx.Dot;
                    sr.color = new Color(0.8f, 0.45f, 1f, 0.95f);
                    sr.sortingOrder = 27;
                    go.transform.localScale = Vector3.one * 0.26f;
                    orbs.Add(go.transform);
                }
        }

        void Update()
        {
            if (e == null) return;
            bool on = !e.Dying && !e.IsHidden;
            float h = e.height;
            for (int i = 0; i < orbs.Count; i++)
            {
                float a = Time.time * 2.2f + i * 2.094f;
                orbs[i].gameObject.SetActive(on);
                // quỹ đạo elip nghiêng quanh thân; đốm ở "phía sau" nhỏ và mờ hơn
                float depth = Mathf.Sin(a);
                orbs[i].position = e.transform.position + new Vector3(Mathf.Cos(a) * 0.95f, h * 0.55f + depth * 0.28f + Mathf.Sin(Time.time * 3f + i) * 0.06f, 0f);
                orbs[i].localScale = Vector3.one * (0.22f + 0.07f * depth);
            }
            if (!on || Time.timeScale <= 0f || Time.time < next) return;
            Vector3 p = e.transform.position;
            if (id == 4)
            {
                next = Time.time + 0.09f;
                Transform o = orbs[UnityEngine.Random.Range(0, orbs.Count)];
                Vfx.Spawn(Vfx.Dot, o.position, new Color(0.75f, 0.4f, 1f, 0.6f), 0.13f, 0.4f, new Vector2(0f, 0.3f), 0f, 0.2f, 26);
            }
            else if (id == 5)
            {
                int ph = brain != null ? brain.Phase : 1;
                next = Time.time + (ph >= 3 ? 0.035f : (ph == 2 ? 0.06f : 0.1f));
                Color c = ph >= 3 ? new Color(1f, 0.25f, 0.1f, 0.95f) : new Color(1f, 0.55f, 0.15f, 0.9f);
                Vector3 q = p + new Vector3(UnityEngine.Random.Range(-0.8f, 0.8f), UnityEngine.Random.Range(0.3f, h * 0.9f), 0f);
                var s = Vfx.Spawn(Vfx.Dot, q, c, UnityEngine.Random.Range(0.06f, 0.13f), UnityEngine.Random.Range(0.6f, 1.1f),
                    new Vector2(UnityEngine.Random.Range(-0.5f, 0.1f) * -e.FacingDir, UnityEngine.Random.Range(1.2f, 2.4f)), 0f, 0.2f, 27);
                s.swayAmp = 0.6f; s.swayFreq = 5f; s.swayPhase = UnityEngine.Random.value * 6.28f;
                if (UnityEngine.Random.value < 0.35f)
                    FxObj.Make(BossFx.Flame, q + Vector3.down * 0.2f, new Color(0.02f, 0.02f, 0.03f, 0.85f), new Vector3(0.25f, 0.2f, 1f), new Vector3(0.12f, 0.75f, 1f), 0.5f, 3, 0.15f, 0.3f)
                        .vel = new Vector3(0f, 1.2f, 0f);
            }
            else if (id == 1 && brain != null && brain.Phase >= 2)
            {
                next = Time.time + 0.09f;
                Vector3 q = p + new Vector3(UnityEngine.Random.Range(-0.6f, 0.6f), UnityEngine.Random.Range(h * 0.5f, h * 0.9f), 0f);
                Vfx.Spawn(Vfx.Dot, q, new Color(1f, 0.3f, 0.2f, 0.55f), 0.18f, 0.6f, new Vector2(0f, 1.4f), 0f, 2.2f, 26).drag = 1f;
            }
            else next = Time.time + 0.5f;
        }
    }

    /// <summary>Hình ảnh chiêu thức của 5 boss: toàn bộ sprite được vẽ bằng code lúc chạy.</summary>
    public static class BossFx
    {
        static Sprite crack, smoke, rune, flame, arrow, thorn, shard, bubble;

        /// <summary>
        /// Hạt hiệu ứng vẽ tay (ChatGPT, trắng đơn sắc để nhuộm màu) trong Resources/FxArt/p_*.png, cùng kích thước (đơn vị) và điểm neo
        /// với hình vẽ bằng code cũ; thiếu ảnh thì dùng hình cũ.
        /// </summary>
        static Sprite Painted(string name, float heightUnits, Vector2 pivot)
        {
            var tex = Resources.Load<Texture2D>("FxArt/" + name);
            if (tex == null) return null;
            tex.wrapMode = TextureWrapMode.Clamp;
            var s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, tex.height / heightUnits);
            s.name = name;
            return s;
        }

        static Sprite Tex(int w, int h, Vector2 pivot, float ppu, Func<float, float, float> alphaAt)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color[w * h];
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                    px[j * w + i] = new Color(1f, 1f, 1f, Mathf.Clamp01(alphaAt((i + 0.5f) / w, (j + 0.5f) / h)));
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), pivot, ppu);
        }

        static float Seg(float px, float py, float ax, float ay, float bx, float by, out float t)
        {
            float dx = bx - ax, dy = by - ay, l2 = dx * dx + dy * dy;
            t = l2 < 1e-8f ? 0f : Mathf.Clamp01(((px - ax) * dx + (py - ay) * dy) / l2);
            float ex = px - (ax + dx * t), ey = py - (ay + dy * t);
            return Mathf.Sqrt(ex * ex + ey * ey);
        }

        /// <summary>Vết nứt mặt đất toả ngang từ tâm (4 x 1 đơn vị).</summary>
        public static Sprite Crack
        {
            get
            {
                if (crack != null) return crack;
                crack = Painted("p_crack", 1.6f, new Vector2(0.5f, 0.5f));
                if (crack != null) return crack;
                const int W = 256, H = 64;
                var buf = new float[W * H];
                var rnd = new System.Random(11);
                for (int k = 0; k < 9; k++)
                {
                    float x = W * 0.5f, y = H * 0.5f;
                    float ang = (k % 2 == 0 ? 0f : Mathf.PI) + ((float)rnd.NextDouble() - 0.5f) * 0.9f;
                    float len = 60f + (float)rnd.NextDouble() * 60f;
                    for (float s = 0f; s < len; s += 1f)
                    {
                        ang += ((float)rnd.NextDouble() - 0.5f) * 0.5f;
                        ang = Mathf.Lerp(ang, k % 2 == 0 ? 0f : Mathf.PI, 0.08f);
                        x += Mathf.Cos(ang); y += Mathf.Sin(ang) * 0.45f;
                        float r = Mathf.Lerp(2.6f, 0.5f, s / len);
                        int ir = Mathf.CeilToInt(r);
                        for (int dy = -ir; dy <= ir; dy++)
                            for (int dx = -ir; dx <= ir; dx++)
                            {
                                int xi = (int)x + dx, yi = (int)y + dy;
                                if (xi < 0 || yi < 0 || xi >= W || yi >= H) continue;
                                float a = Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                                if (a > buf[yi * W + xi]) buf[yi * W + xi] = a;
                            }
                    }
                }
                crack = Tex(W, H, new Vector2(0.5f, 0.5f), 64f, (u, v) => buf[Mathf.Min(H - 1, (int)(v * H)) * W + Mathf.Min(W - 1, (int)(u * W))]);
                return crack;
            }
        }

        /// <summary>Cụm khói mềm, mép loang lổ.</summary>
        public static Sprite Smoke
        {
            get
            {
                if (smoke == null) smoke = Painted("p_smoke", 1f, new Vector2(0.5f, 0.5f));
                if (smoke == null)
                    smoke = Tex(64, 64, new Vector2(0.5f, 0.5f), 64f, (u, v) =>
                    {
                        float x = u * 2f - 1f, y = v * 2f - 1f;
                        float r = Mathf.Sqrt(x * x + y * y);
                        float n = Mathf.PerlinNoise(u * 5f + 3.1f, v * 5f + 7.7f);
                        return Mathf.Pow(Mathf.Clamp01(1f - r - (n - 0.5f) * 0.5f), 1.4f) * 1.5f;
                    });
                return smoke;
            }
        }

        /// <summary>Vòng phép: 2 vòng tròn, vạch chia, ngôi sao 6 cánh.</summary>
        public static Sprite Rune
        {
            get
            {
                if (rune != null) return rune;
                rune = Painted("p_rune", 2f, new Vector2(0.5f, 0.5f));
                if (rune != null) return rune;
                var tri = new Vector2[6];
                for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3f + Mathf.PI / 2f; tri[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.66f; }
                rune = Tex(128, 128, new Vector2(0.5f, 0.5f), 64f, (u, v) =>
                {
                    float x = u * 2f - 1f, y = v * 2f - 1f;
                    float r = Mathf.Sqrt(x * x + y * y);
                    float a = Mathf.Clamp01(1f - Mathf.Abs(r - 0.93f) / 0.035f);
                    a = Mathf.Max(a, Mathf.Clamp01(1f - Mathf.Abs(r - 0.68f) / 0.022f));
                    if (r > 0.74f && r < 0.87f)
                    {
                        float f = Mathf.Repeat(Mathf.Atan2(y, x) / (Mathf.PI * 2f) * 16f, 1f);
                        a = Mathf.Max(a, Mathf.Clamp01(1f - Mathf.Abs(f - 0.5f) / 0.09f));
                    }
                    if (r < 0.7f)
                        for (int i = 0; i < 6; i++)
                        {
                            float t;
                            float d = Seg(x, y, tri[i].x, tri[i].y, tri[(i + 2) % 6].x, tri[(i + 2) % 6].y, out t);
                            a = Mathf.Max(a, Mathf.Clamp01(1f - d / 0.022f));
                        }
                    a = Mathf.Max(a, Mathf.Clamp01(1f - r / 0.1f) * 0.9f);
                    return a;
                });
                return rune;
            }
        }

        /// <summary>Lưỡi lửa hình giọt nước, gốc ở đáy.</summary>
        public static Sprite Flame
        {
            get
            {
                if (flame == null) flame = Painted("p_flame", 2f, new Vector2(0.5f, 0.03f));
                if (flame == null)
                    flame = Tex(48, 96, new Vector2(0.5f, 0.02f), 48f, (u, v) =>
                    {
                        float w = 0.44f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(v, 0.55f)), 0.9f) * (1f - v * 0.35f);
                        float cx = 0.5f + 0.07f * Mathf.Sin(v * 8f) * v;
                        return Mathf.Clamp01((w - Mathf.Abs(u - cx)) / 0.07f) * Mathf.Lerp(1f, 0.55f, v);
                    });
                return flame;
            }
        }

        /// <summary>Mũi tên chỉ về +X.</summary>
        public static Sprite Arrow
        {
            get
            {
                if (arrow == null) arrow = Painted("p_arrow", 0.45f, new Vector2(0.5f, 0.5f));
                if (arrow == null)
                    arrow = Tex(96, 16, new Vector2(0.5f, 0.5f), 96f, (u, v) =>
                    {
                        float y = Mathf.Abs(v - 0.5f) * 2f;
                        float a = u < 0.84f ? Mathf.Clamp01((0.16f - y) / 0.1f) : 0f;
                        if (u > 0.8f) a = Mathf.Max(a, Mathf.Clamp01(((1f - u) / 0.2f * 0.75f - y) / 0.1f));
                        if (u < 0.2f) a = Mathf.Max(a, Mathf.Clamp01((0.85f - u * 2.2f - y) / 0.12f) * 0.9f);
                        return a;
                    });
                return arrow;
            }
        }

        /// <summary>Bụi gai nhọn mọc lên từ đất.</summary>
        public static Sprite Thorn
        {
            get
            {
                if (thorn != null) return thorn;
                thorn = Painted("p_thorn", 1.33f, new Vector2(0.5f, 0.03f));
                if (thorn != null) return thorn;
                float[] bx = { 0.5f, 0.38f, 0.62f, 0.27f, 0.74f }, tx = { 0.5f, 0.24f, 0.78f, 0.08f, 0.93f }, ty = { 0.97f, 0.74f, 0.7f, 0.42f, 0.38f }, wd = { 0.1f, 0.085f, 0.085f, 0.07f, 0.07f };
                thorn = Tex(96, 128, new Vector2(0.5f, 0.02f), 96f, (u, v) =>
                {
                    float a = 0f;
                    for (int i = 0; i < bx.Length; i++)
                    {
                        float t;
                        float d = Seg(u, v * 1.33f, bx[i], 0f, tx[i], ty[i] * 1.33f, out t);
                        a = Mathf.Max(a, Mathf.Clamp01((wd[i] * (1f - t) + 0.004f - d) / 0.02f));
                    }
                    return a;
                });
                return thorn;
            }
        }

        public static Sprite Shard
        {
            get
            {
                if (shard == null) shard = Painted("p_shard", 1f, new Vector2(0.5f, 0.5f));
                if (shard == null)
                    shard = Tex(32, 32, new Vector2(0.5f, 0.5f), 32f, (u, v) =>
                        Mathf.Clamp01(Mathf.Min(Mathf.Min((v - 0.1f) * 8f, (u * 1.9f - v + 0.05f) * 6f), ((1f - u) * 2.3f - v + 0.1f) * 6f)));
                return shard;
            }
        }

        /// <summary>Bong bóng khiên: viền sáng, lòng trong mờ, ánh phản chiếu.</summary>
        public static Sprite Bubble
        {
            get
            {
                if (bubble == null) bubble = Painted("p_bubble", 1f, new Vector2(0.5f, 0.5f));
                if (bubble == null)
                    bubble = Tex(96, 96, new Vector2(0.5f, 0.5f), 96f, (u, v) =>
                    {
                        float x = u * 2f - 1f, y = v * 2f - 1f;
                        float r = Mathf.Sqrt(x * x + y * y);
                        if (r > 1f) return 0f;
                        float a = Mathf.Pow(r, 5f) * 0.9f + 0.1f;
                        a *= Mathf.Clamp01((1f - r) / 0.03f);
                        float hl = Mathf.Clamp01(1f - Mathf.Sqrt((x + 0.4f) * (x + 0.4f) + (y - 0.45f) * (y - 0.45f)) / 0.3f);
                        return a + hl * 0.35f;
                    });
                return bubble;
            }
        }

        static float R(float a, float b) { return UnityEngine.Random.Range(a, b); }

        // ================================================================ dùng chung
        /// <summary>Cột lửa bùng lên từ mặt đất.</summary>
        public static void FlamePillar(Vector3 ground, float width, float height, Color c, float life, float delay = 0f)
        {
            Vector3 p = ground + new Vector3(0f, -0.05f, 0f);
            FxObj.Make(Flame, p, c, new Vector3(width * 0.5f, height * 0.15f, 1f), new Vector3(width, height, 1f), life, 26, 0.12f, 0.45f);
            FxObj.Make(Flame, p, new Color(1f, 1f, 0.85f, c.a * 0.8f), new Vector3(width * 0.25f, height * 0.1f, 1f), new Vector3(width * 0.45f, height * 0.75f, 1f), life * 0.8f, 27, 0.12f, 0.4f);
        }

        /// <summary>Vòng phép dẹt trên mặt đất, xoay chậm.</summary>
        public static GameObject RuneCircle(Vector3 ground, float radius, float seconds, Color c, float spin = 60f)
        {
            var root = new GameObject("RuneCircle");
            root.transform.position = ground + new Vector3(0f, 0.02f, 0f);
            root.transform.localScale = new Vector3(1f, 0.33f, 1f);
            FxObj f = FxObj.Make(Rune, root.transform.position, c, Vector3.one * radius * 0.4f, Vector3.one * radius, seconds, 16, 0.12f, 0.8f);
            f.transform.SetParent(root.transform, true);
            f.transform.localScale = Vector3.one * radius * 0.4f;
            f.spin = spin;
            UnityEngine.Object.Destroy(root, seconds + 0.1f);
            return root;
        }

        public static void SmokePuff(Vector3 pos, int count, Color c, float size)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 p = pos + new Vector3(R(-0.5f, 0.5f), R(-0.4f, 0.6f), 0f) * size;
                float s = R(0.7f, 1.2f) * size;
                FxObj f = FxObj.Make(Smoke, p, c, Vector3.one * s * 0.5f, Vector3.one * s * 1.7f, R(0.7f, 1.1f), 28, 0.1f, 0.25f);
                f.vel = new Vector3(R(-0.5f, 0.5f), R(0.2f, 0.9f), 0f);
                f.spin = R(-50f, 50f);
            }
        }

        // ================================================================ Boss 1: Brute
        /// <summary>Đất nứt + đá văng + cột bụi khi nện đất.</summary>
        public static void GroundSlam(Vector3 ground, float radius, Color c)
        {
            FxObj.Make(Crack, ground + new Vector3(0f, 0.04f, 0f), new Color(0.02f, 0.02f, 0.03f, 0.95f),
                new Vector3(radius * 0.2f, 0.5f, 1f), new Vector3(radius * 0.55f, 0.8f, 1f), 1.6f, 15, 0.03f, 0.6f);
            FxObj.Make(Crack, ground + new Vector3(0f, 0.04f, 0f), c, new Vector3(radius * 0.2f, 0.5f, 1f), new Vector3(radius * 0.55f, 0.8f, 1f), 0.5f, 16, 0.03f, 0.2f);
            for (int i = 0; i < 12; i++)
            {
                float x = R(-radius, radius) * 0.85f;
                float s = R(0.14f, 0.34f);
                FxObj f = FxObj.Make(Shard, ground + new Vector3(x, 0.1f, 0f), new Color(0.04f, 0.04f, 0.05f, 1f), Vector3.one * s, Vector3.one * s * 0.7f, R(0.7f, 1.1f), 29, 0.02f, 0.7f);
                f.vel = new Vector3(x * 0.9f + R(-1f, 1f), R(5f, 9.5f), 0f);
                f.gravity = -22f;
                f.spin = R(-500f, 500f);
            }
            for (int i = -2; i <= 2; i++)
            {
                if (i == 0) continue;
                Vector3 p = ground + new Vector3(i * radius * 0.38f, 0f, 0f);
                FxObj.Make(Smoke, p + Vector3.up * 0.3f, new Color(0.8f, 0.76f, 0.7f, 0.55f), new Vector3(0.5f, 0.4f, 1f), new Vector3(1.3f, 2.1f, 1f), 0.7f, 20, 0.08f, 0.2f)
                    .vel = new Vector3(i * 0.5f, 1.4f, 0f);
            }
            Vfx.RingWave(ground, c, 0.6f, radius * 2f, 0.4f);
            PaintFx.Play("shockwave", ground + new Vector3(0f, -0.45f, 0f), radius * 1.25f, 0.85f, 30, 0.2f).Grow(new Vector2(0.35f, 0.4f), new Vector2(1.45f, 1.1f)).Fade(0.03f, 0.5f).Tint(Color.Lerp(c, Color.white, 0.35f));
            PaintFx.Play("p_impact", ground + new Vector3(0f, 0.5f, 0f), radius * 1.1f, 0.35f, 31).Grow(0.3f, 1.2f).Fade(0.02f, 0.3f).Tint(Color.Lerp(c, Color.white, 0.5f));
            Sfx.Play("boss_slam", 1f);
        }

        /// <summary>Vệt gió + tia lửa dưới chân khi lao húc (gọi mỗi khung lúc đang lao).</summary>
        public static void ChargeTrail(Vector3 pos, float dir, float height, Color c)
        {
            if (UnityEngine.Random.value < 0.75f)
            {
                var s = Vfx.Spawn(Vfx.Streak, pos + new Vector3(-dir * R(0.2f, 1f), R(0.2f, height), 0f), c, R(0.9f, 1.8f), R(0.12f, 0.22f),
                    new Vector2(-dir * R(2f, 5f), 0f), 0f, 0.6f, 24);
                s.faceVelocity = true;
            }
            if (UnityEngine.Random.value < 0.5f) Vfx.Sparks(pos + new Vector3(-dir * 0.3f, 0.08f, 0f), 1, new Color(1f, 0.8f, 0.4f, 1f), 5f, -(int)dir);
            if (UnityEngine.Random.value < 0.14f)
                PaintFx.Play("p_wave", pos + new Vector3(dir * 0.4f, height * R(0.35f, 0.7f), 0f), height * 0.8f, 0.25f, 30).Flip(dir).Grow(new Vector2(0.6f, 0.8f), new Vector2(1.2f, 1f))
                    .Fade(0.03f, 0.3f).Tint(new Color(c.r, c.g, c.b, 0.75f));
        }

        /// <summary>Tiếng gầm: 3 vòng sóng lan từ ngực + bụi bị thổi bạt.</summary>
        public static void Roar(Vector3 chest, Color c)
        {
            for (int i = 0; i < 3; i++)
                FxObj.Make(Vfx.Ring, chest, c, Vector3.one * (0.3f + i * 0.5f), Vector3.one * (3.2f + i * 1.6f), 0.45f + i * 0.14f, 25, 0.05f, 0.2f);
            Vfx.Dust(chest + Vector3.down * 1.2f, 12, 5f, 0.6f);
            PaintFx.Play("p_enrage", chest, 3f, 0.7f, 26).Grow(0.3f, 2.2f).Spin(40f).Fade(0.03f, 0.45f).Tint(c);
            PaintFx.Play("p_enrage", chest, 2.4f, 0.55f, 26).Grow(0.2f, 1.6f).Spin(-60f).Fade(0.1f, 0.5f).Tint(Color.Lerp(c, Color.white, 0.4f));
            Sfx.Play("boss_roar", 1f);
        }

        /// <summary>Cổng bóng tối trên mặt đất nơi lính được gọi lên.</summary>
        public static void SummonPortal(Vector3 ground, Color c)
        {
            FxObj.Make(Vfx.Dot, ground + new Vector3(0f, 0.05f, 0f), new Color(0.02f, 0.02f, 0.04f, 0.95f), new Vector3(0.4f, 0.12f, 1f), new Vector3(2.6f, 0.7f, 1f), 1.1f, 14, 0.1f, 0.6f);
            RuneCircle(ground, 1.5f, 1.1f, c, 140f);
            PaintFx.Play("p_portal", ground + new Vector3(0f, -0.1f, 0f), 2.8f, 1.1f, 15, 0.02f).Grow(new Vector2(0.1f, 0.6f), new Vector2(1f, 1f)).Fade(0.08f, 0.6f).Tint(c);
            for (int i = 0; i < 4; i++)
                FxObj.Make(Flame, ground + new Vector3(R(-0.6f, 0.6f), 0f, 0f), new Color(0.03f, 0.03f, 0.05f, 0.9f),
                    new Vector3(0.3f, 0.2f, 1f), new Vector3(0.5f, R(1.6f, 2.6f), 1f), R(0.6f, 0.95f), 28, 0.1f, 0.35f);
            Vfx.Burst(ground + Vector3.up * 0.8f, 10, c, 4f, 0.5f, 0.14f);
            Sfx.Play("spell_dark", 0.5f);
        }

        // ================================================================ Boss 2: Duelist
        /// <summary>Đường chém lướt: vệt sáng kéo dài từ chỗ biến mất tới chỗ xuất hiện + vết chém chữ X tại đích.</summary>
        public static void DashSlash(Vector3 from, Vector3 to, float chestY, Color c)
        {
            Vector3 a = from + Vector3.up * chestY, b = to + Vector3.up * chestY;
            float len = Mathf.Abs(b.x - a.x) + 1.5f;
            int d = b.x >= a.x ? 1 : -1;
            Vector3 mid = (a + b) * 0.5f;
            FxObj.Make(Vfx.Streak, mid, c, new Vector3(len * 0.6f, 0.9f, 1f), new Vector3(len * 1.05f, 0.12f, 1f), 0.3f, 30, 0.02f, 0.25f);
            FxObj.Make(Vfx.Streak, mid, Color.white, new Vector3(len * 0.6f, 0.35f, 1f), new Vector3(len * 1.05f, 0.04f, 1f), 0.22f, 31, 0.02f, 0.25f);
            HitFx.Slash(b + new Vector3(d * 0.9f, 0f, 0f), d, 38f, 3.1f, 0.12f, c, 0.2f);
            PaintFx.Play("p_wave", b + new Vector3(d * 0.6f, 0f, 0f), 2.6f, 0.4f, 32).Flip(d).Move(new Vector3(d * 9f, 0f, 0f)).Grow(new Vector2(0.6f, 0.9f), new Vector2(1.2f, 1.1f)).Fade(0.02f, 0.45f).Tint(c);
            HitFx.Slash(b + new Vector3(d * 0.9f, 0f, 0f), d, -38f, 3.1f, 0.12f, Color.white, 0.2f);
            Sfx.Play("swing_blade", 0.9f, 1.2f);
        }

        /// <summary>Bom khói: cụm khói đen xám cuộn lên, che người.</summary>
        public static void SmokeBomb(Vector3 pos, float height)
        {
            SmokePuff(pos + Vector3.up * height * 0.45f, 9, new Color(0.16f, 0.16f, 0.2f, 0.92f), 1.5f);
            Vfx.Dust(pos, 8, 3.5f, 0.5f);
            Sfx.PlayVaried("smoke", 0.9f);
        }

        /// <summary>Phân thân tách ra: bóng xanh trượt từ boss sang vị trí phân thân.</summary>
        public static void CloneSplit(SpriteRenderer src, Vector3 from, Vector3 to, Color c)
        {
            if (src != null && src.sprite != null)
                for (int i = 1; i <= 4; i++)
                    Afterimage.Spawn(src, new Color(c.r, c.g, c.b, 0.2f + i * 0.1f), 0.25f + i * 0.06f, (to - from) * (i / 4f));
            Vfx.RingWave(to + Vector3.up, c, 0.3f, 2.4f, 0.35f);
            PaintFx.Play("p_portal", to + new Vector3(0f, -0.1f, 0f), 2.6f, 0.5f, 15, 0.02f).Grow(new Vector2(0.1f, 0.8f), new Vector2(0.9f, 1f)).Fade(0.05f, 0.4f).Tint(c);
            Sfx.Play("spell_dark", 0.5f, 1.3f);
        }

        // ================================================================ Boss 3: Marksman
        /// <summary>Chớp sáng hình quạt ở đầu cung khi bắn chùm.</summary>
        public static void BowFlash(Vector3 pos, float dir, float baseAngle, int count, float spread, Color c)
        {
            for (int i = 0; i < count; i++)
            {
                float ang = baseAngle + (i - (count - 1) * 0.5f) * spread;
                FxObj f = FxObj.Make(Vfx.Streak, pos, c, new Vector3(0.6f, 0.5f, 1f), new Vector3(2.6f, 0.1f, 1f), 0.2f, 30, 0.02f, 0.2f);
                f.transform.rotation = Quaternion.Euler(0f, 0f, ang);
                float r = ang * Mathf.Deg2Rad;
                f.vel = new Vector3(Mathf.Cos(r), Mathf.Sin(r), 0f) * 6f;
            }
            FxObj.Make(Vfx.Ring, pos, c, Vector3.one * 0.3f, Vector3.one * 1.6f, 0.22f, 29, 0.02f, 0.2f);
            PaintFx.Play("p_impact", pos, 1.3f, 0.22f, 31).Rotate(baseAngle).Grow(0.3f, 1.1f).Fade(0.02f, 0.3f).Tint(c);
        }

        /// <summary>Mưa tên thật: tên rơi xiên xuống rồi cắm lại trên đất một lúc.</summary>
        public static void ArrowVolley(float x, float groundY, float halfWidth, int count, Color c)
        {
            for (int k = 0; k < count; k++)
            {
                float tx = x + R(-halfWidth, halfWidth);
                float fall = R(0.12f, 0.3f);
                float ang = -90f + R(-12f, 12f);
                Vector3 dir = new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad), 0f);
                float speed = 30f;
                Vector3 start = new Vector3(tx, groundY + 0.35f, 0f) - dir * speed * fall;
                FxObj f = FxObj.Make(Arrow, start, c, new Vector3(1.1f, 1f, 1f), new Vector3(1.1f, 1f, 1f), fall, 30, 0.01f, 0.98f);
                f.transform.rotation = Quaternion.Euler(0f, 0f, ang);
                f.vel = dir * speed;
                // mũi tên cắm lại (xuất hiện ngay khi mũi tên rơi tới nơi)
                FxObj s = FxObj.Make(Arrow, new Vector3(tx, groundY + 0.33f, 0f), new Color(0.03f, 0.03f, 0.04f, 1f), new Vector3(0.9f, 1f, 1f), new Vector3(0.9f, 1f, 1f),
                    fall + 1.3f, 19, fall / (fall + 1.3f), 0.75f);
                s.transform.rotation = Quaternion.Euler(0f, 0f, ang);
            }
            Vfx.Dust(new Vector3(x, groundY, 0f), 6, 2.5f, 0.6f);
        }

        /// <summary>Bẫy gai bật lên khỏi mặt đất.</summary>
        public static void Thorns(Vector3 ground, float radius, Color c)
        {
            for (int i = -1; i <= 1; i++)
            {
                Vector3 p = ground + new Vector3(i * radius * 0.55f, 0f, 0f);
                float h = i == 0 ? 1.9f : 1.35f;
                FxObj.Make(Thorn, p, new Color(0.03f, 0.05f, 0.03f, 1f), new Vector3(radius * 0.8f, 0.1f, 1f), new Vector3(radius * 0.95f, h, 1f), 0.9f, 22, 0.02f, 0.7f);
                FxObj.Make(Thorn, p, c, new Vector3(radius * 0.8f, 0.1f, 1f), new Vector3(radius * 1.02f, h * 1.05f, 1f), 0.3f, 21, 0.02f, 0.2f);
            }
            Vfx.Burst(ground + Vector3.up * 0.3f, 12, c, 4f, 0.4f, 0.12f);
            Vfx.Dust(ground, 6, 2.5f, 0.8f);
            Sfx.PlayVaried("spell_earth", 0.6f);
        }

        /// <summary>Hạt giống bẫy bay vòng cung từ boss tới chỗ sẽ mọc gai.</summary>
        public static void SeedArc(Vector3 from, Vector3 to, float seconds, Color c)
        {
            var go = new GameObject("SeedTarget");
            go.transform.position = to;
            UnityEngine.Object.Destroy(go, seconds + 0.1f);
            for (int i = 0; i < 3; i++) SeekFx.Spawn(from, go.transform, Vector3.zero, c, 0.2f - i * 0.04f, seconds * (0.8f + i * 0.08f), 3.5f);
        }

        // ================================================================ Boss 4: Caster
        /// <summary>Thiên thạch rơi xiên tới đích trong 'seconds' giây, kéo đuôi lửa (gọi lúc bắt đầu cảnh báo).</summary>
        public static void MeteorFall(Vector3 target, float seconds, float fromSide)
        {
            var go = new GameObject("Meteor");
            go.AddComponent<MeteorMover>().Init(target + new Vector3(fromSide * 5f, 11f, 0f), target, seconds);
            Sfx.Play("boss_meteor", 0.5f, 1.1f / Mathf.Max(0.3f, seconds));
        }

        public static void MeteorImpact(Vector3 ground, float radius)
        {
            Color fire = new Color(1f, 0.5f, 0.12f, 1f);
            FlamePillar(ground, radius * 1.3f, 3.4f, fire, 0.55f);
            FlamePillar(ground + Vector3.left * radius * 0.6f, radius * 0.7f, 2f, fire, 0.45f);
            FlamePillar(ground + Vector3.right * radius * 0.6f, radius * 0.7f, 2.2f, fire, 0.5f);
            FxObj.Make(Crack, ground + new Vector3(0f, 0.04f, 0f), new Color(0.03f, 0.02f, 0.02f, 0.9f), new Vector3(radius * 0.25f, 0.4f, 1f), new Vector3(radius * 0.5f, 0.6f, 1f), 1.4f, 15, 0.03f, 0.6f);
            for (int i = 0; i < 6; i++)
            {
                float s = R(0.12f, 0.26f);
                FxObj f = FxObj.Make(Shard, ground + new Vector3(R(-radius, radius) * 0.6f, 0.1f, 0f), new Color(0.05f, 0.03f, 0.03f, 1f), Vector3.one * s, Vector3.one * s * 0.6f, R(0.6f, 0.9f), 29, 0.02f, 0.7f);
                f.vel = new Vector3(R(-4f, 4f), R(5f, 9f), 0f); f.gravity = -22f; f.spin = R(-500f, 500f);
            }
            SmokePuff(ground + Vector3.up * 0.8f, 3, new Color(0.12f, 0.1f, 0.1f, 0.6f), 1.2f);
            PaintFx.Play("fireburst", ground + new Vector3(0f, -0.25f, 0f), radius * 2.6f, 0.75f, 30, 0.08f).Grow(0.3f, 1.2f).Fade(0.03f, 0.45f);
            PaintFx.Play("shockwave", ground + new Vector3(0f, -0.45f, 0f), radius * 1.4f, 0.8f, 29, 0.2f).Grow(new Vector2(0.4f, 0.4f), new Vector2(1.3f, 1f)).Fade(0.03f, 0.5f);
            Sfx.PlayVaried("spell_fire", 0.8f);
        }

        /// <summary>Dịch chuyển: cột sáng dọc + vòng phép dưới chân.</summary>
        public static void TeleportColumn(Vector3 ground, float height, Color c)
        {
            FxObj.Make(Vfx.Streak, ground + Vector3.up * height * 0.6f, c, new Vector3(height * 2.2f, 2.2f, 1f), new Vector3(height * 3f, 0.1f, 1f), 0.35f, 29, 0.03f, 0.2f)
                .transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            RuneCircle(ground, 1.3f, 0.5f, c, 220f);
            PaintFx.Play("holypillar", ground + new Vector3(0f, -0.2f, 0f), height * 2.4f, 0.45f, 30, 0.04f).Grow(new Vector2(0.25f, 1f), new Vector2(0.8f, 1f)).Fade(0.03f, 0.4f).Tint(Color.Lerp(c, Color.white, 0.3f));
            PaintFx.Play("p_portal", ground + new Vector3(0f, -0.1f, 0f), height * 1.3f, 0.45f, 29, 0.02f).Grow(new Vector2(0.1f, 0.7f), new Vector2(0.9f, 1f)).Fade(0.03f, 0.4f).Tint(c);
            Vfx.Burst(ground + Vector3.up * height * 0.5f, 14, c, 4f, 0.4f, 0.13f);
            Sfx.PlayVaried("teleport", 0.6f);
        }

        /// <summary>Chớp vòng phép trước đầu gậy khi niệm chú.</summary>
        public static void CastGlyph(Vector3 pos, Color c, float size = 1.1f)
        {
            FxObj f = FxObj.Make(Rune, pos, c, Vector3.one * size * 0.3f, Vector3.one * size, 0.45f, 28, 0.08f, 0.5f);
            f.spin = 200f;
        }

        // ================================================================ Boss 5: Final
        /// <summary>Thảm hoạ bùng nổ: hàng cột lửa quét từ boss ra hai phía sân.</summary>
        public static void CataclysmBlast(Vector3 ground, float radius)
        {
            var go = new GameObject("CataclysmBlast");
            go.AddComponent<PillarSweep>().Init(ground, radius);
            Sfx.Play("boss_slam", 1f, 0.8f);
            Sfx.Play("spell_fire", 1f, 0.7f);
            FxObj.Make(Vfx.Dot, ground + Vector3.up * 1.5f, new Color(1f, 0.9f, 0.7f, 0.9f), Vector3.one * 2f, Vector3.one * radius * 2.4f, 0.4f, 31, 0.02f, 0.1f);
            PaintFx.Play("fireburst", ground + new Vector3(0f, -0.3f, 0f), 6.5f, 1f, 32, 0.08f).Grow(0.3f, 1.3f).Fade(0.02f, 0.45f);
            PaintFx.Play("shockwave", ground + new Vector3(0f, -0.5f, 0f), radius * 1.6f, 1.1f, 31, 0.2f).Grow(new Vector2(0.3f, 0.4f), new Vector2(1.5f, 1.2f)).Fade(0.02f, 0.5f).Tint(new Color(1f, 0.6f, 0.45f, 1f));
            PaintFx.Play("p_enrage", ground + Vector3.up * 1.5f, radius * 1.4f, 0.6f, 30).Grow(0.2f, 1.6f).Spin(80f).Fade(0.02f, 0.4f).Tint(new Color(1f, 0.4f, 0.25f, 1f));
        }

        /// <summary>Luồng hồn bị hút: đốm đỏ tím bay cong từ người chơi về boss.</summary>
        public static void SoulWisp(Vector3 from, Transform boss, float chestY)
        {
            SeekFx.Spawn(from + new Vector3(R(-0.3f, 0.3f), R(-0.4f, 0.5f), 0f), boss, Vector3.up * chestY, new Color(0.95f, 0.25f, 0.55f, 0.95f), R(0.12f, 0.22f), R(0.35f, 0.55f), R(0.6f, 1.8f));
            if (boss != null && UnityEngine.Random.value < 0.35f)
            {
                Vector3 to = boss.position + Vector3.up * chestY, v = (to - from) / 0.5f;
                // ảnh hồn: đầu hướng phải, đuôi bên trái -> xoay theo hướng bay
                PaintFx.Play("p_soul", from, 0.9f, 0.5f, 29).Rotate(Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg).Move(v).Grow(0.7f, 1f).Fade(0.1f, 0.7f).Tint(new Color(1f, 0.45f, 0.7f, 0.9f));
            }
        }

        /// <summary>Hạt năng lượng tụ về boss khi gồng chiêu.</summary>
        public static void Gather(Transform boss, float chestY, float radius, Color c)
        {
            float a = R(0f, Mathf.PI);
            Vector3 from = boss.position + new Vector3(Mathf.Cos(a) * radius, chestY + Mathf.Sin(a) * radius * 0.7f, 0f);
            SeekFx.Spawn(from, boss, Vector3.up * chestY, c, R(0.1f, 0.2f), R(0.4f, 0.7f), 0f);
        }

        /// <summary>Đổi giai đoạn: vòng cột lửa đen đỏ bùng quanh boss.</summary>
        public static void PhaseBurst(Vector3 ground, int bossId, Color c)
        {
            for (int i = -2; i <= 2; i++)
            {
                float h = 3.6f - Mathf.Abs(i) * 0.7f;
                FlamePillar(ground + new Vector3(i * 0.7f, 0f, 0f), 0.9f, h, i % 2 == 0 ? c : new Color(0.03f, 0.03f, 0.05f, 0.95f), 0.7f);
            }
            RuneCircle(ground, 2.6f, 0.9f, c, 160f);
            PaintFx.Play("aura_fire", ground + new Vector3(0f, -0.2f, 0f), 5f, 1.1f, 30, 0.06f).Grow(new Vector2(0.4f, 0.3f), new Vector2(1.2f, 1.1f)).Fade(0.04f, 0.5f).Tint(Color.Lerp(c, Color.white, 0.3f));
            PaintFx.Play("p_enrage", ground + Vector3.up * 1.6f, 4.5f, 0.8f, 31).Grow(0.3f, 1.5f).Spin(60f).Fade(0.03f, 0.45f).Tint(c);
            Sfx.Play("boss_phase", 1f);
        }
    }

    /// <summary>Thiên thạch: khối đá đỏ rực bay tới đích, để lại đuôi lửa và khói.</summary>
    public class MeteorMover : MonoBehaviour
    {
        Vector3 from, to;
        float life, age, next;
        SpriteRenderer core, glow;

        public void Init(Vector3 a, Vector3 b, float seconds)
        {
            from = a; to = b; life = Mathf.Max(0.1f, seconds);
            transform.position = a;
            glow = Child(Vfx.Dot, new Color(1f, 0.45f, 0.1f, 0.85f), 27, 1.5f);
            core = Child(Vfx.Dot, new Color(0.08f, 0.03f, 0.02f, 1f), 28, 0.75f);
            // thiên thạch vẽ tay: ảnh có đầu hướng xuống-trái (225°) -> xoay cho đầu hướng theo đường bay
            Sprite art = FxArt.Get("meteor");
            if (art != null)
            {
                core.sprite = art; core.color = Color.white;
                core.transform.localScale = Vector3.one * 2.6f;
                Vector3 v = b - a;
                core.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg - 225f);
                glow.color = new Color(1f, 0.45f, 0.1f, 0.45f);
            }
        }

        SpriteRenderer Child(Sprite sp, Color c, int order, float size)
        {
            var go = new GameObject("m");
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * size;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp; sr.color = c; sr.sortingOrder = order;
            return sr;
        }

        void Update()
        {
            age += Time.deltaTime;
            float t = age / life;
            if (t >= 1f) { Destroy(gameObject); return; }
            // treo trên cao lúc đầu rồi lao nhanh dần
            float e = t * t * t;
            transform.position = Vector3.Lerp(from, to + Vector3.up * 0.4f, e);
            float s = Mathf.Lerp(0.6f, 1.25f, t);
            transform.localScale = Vector3.one * s;
            if (Time.time >= next)
            {
                next = Time.time + 0.025f;
                Vector3 p = transform.position + new Vector3(UnityEngine.Random.Range(-0.2f, 0.2f), UnityEngine.Random.Range(-0.2f, 0.2f), 0f);
                Vfx.Spawn(Vfx.Dot, p, new Color(1f, UnityEngine.Random.Range(0.4f, 0.8f), 0.1f, 0.9f), 0.5f * s, 0.3f, Vector2.zero, 0f, 0.15f, 26);
                if (UnityEngine.Random.value < 0.4f)
                    Vfx.Spawn(Vfx.Dot, p, new Color(0.1f, 0.08f, 0.08f, 0.5f), 0.4f * s, 0.6f, new Vector2(0f, 0.5f), 0f, 2f, 25);
            }
        }
    }

    /// <summary>Hàng cột lửa lan dần từ tâm ra hai phía.</summary>
    public class PillarSweep : MonoBehaviour
    {
        Vector3 origin;
        float radius, dist, next;

        public void Init(Vector3 ground, float r) { origin = ground; radius = r; dist = 0.6f; }

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 0.035f;
            for (int side = -1; side <= 1; side += 2)
            {
                float h = UnityEngine.Random.Range(3f, 5.2f);
                BossFx.FlamePillar(origin + new Vector3(side * dist, 0f, 0f), 1.2f, h, dist % 2.4f < 1.2f ? new Color(1f, 0.3f, 0.12f, 1f) : new Color(0.04f, 0.02f, 0.03f, 0.95f), 0.55f);
            }
            dist += 1.2f;
            if (dist > radius) Destroy(gameObject);
        }
    }
}
