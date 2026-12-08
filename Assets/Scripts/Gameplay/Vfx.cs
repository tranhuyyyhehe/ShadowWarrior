using System;
using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>Sprite hạt tạo lúc chạy (không cần file ảnh) + các hiệu ứng dựng sẵn: bụi, tia lửa, cánh hoa, vòng sóng.</summary>
    public static class Vfx
    {
        static Sprite dot, petal, ring, streak, sparkle;

        /// <summary>
        /// Hạt cơ bản là ảnh vẽ tay (ChatGPT) trắng đơn sắc trong Resources/FxArt/p_glow, p_petal, p_ring, p_streak, p_sparkle -
        /// ảnh vuông, nội dung đặt đúng tỉ lệ như hình vẽ bằng code cũ (1 x 1 đơn vị) nên mọi chỗ dùng không phải đổi kích thước. Nhuộm màu bằng SpriteRenderer.color.
        /// Thiếu ảnh thì vẽ bằng code như trước.
        /// </summary>
        static Sprite Painted(string name)
        {
            var tex = Resources.Load<Texture2D>("FxArt/" + name);
            if (tex == null) return null;
            tex.wrapMode = TextureWrapMode.Clamp;
            var s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width);
            s.name = name;
            return s;
        }

        public static Sprite Dot { get { if (dot == null) dot = Painted("p_glow") ?? Make(32, (x, y) => Mathf.Clamp01(1.2f - Mathf.Sqrt(x * x + y * y) * 1.2f)); return dot; } }

        /// <summary>Ngôi sao 4 cánh lấp lánh (vẽ tay); thiếu ảnh thì dùng chấm sáng.</summary>
        public static Sprite Sparkle { get { if (sparkle == null) sparkle = Painted("p_sparkle") ?? Dot; return sparkle; } }

        public static Sprite Petal
        {
            get
            {
                if (petal == null) petal = Painted("p_petal");
                if (petal == null)
                    petal = Make(32, (x, y) =>
                    {
                        float e = (x * x) / 0.36f + (y * y) / 1f;
                        return e < 1f ? Mathf.Clamp01((1f - e) * 3f) : 0f;
                    });
                return petal;
            }
        }

        public static Sprite Ring
        {
            get
            {
                if (ring == null) ring = Painted("p_ring");
                if (ring == null)
                    ring = Make(64, (x, y) =>
                    {
                        float r = Mathf.Sqrt(x * x + y * y);
                        return Mathf.Clamp01(1f - Mathf.Abs(r - 0.85f) / 0.12f);
                    });
                return ring;
            }
        }

        public static Sprite Streak
        {
            get
            {
                if (streak == null) streak = Painted("p_streak");
                if (streak == null)
                    streak = Make(32, (x, y) =>
                    {
                        float e = (x * x) / 1f + (y * y) / 0.04f;
                        return e < 1f ? Mathf.Clamp01((1f - e) * 2f) : 0f;
                    });
                return streak;
            }
        }

        static Sprite Make(int size, Func<float, float, float> alphaAt)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color[size * size];
            for (int j = 0; j < size; j++)
                for (int i = 0; i < size; i++)
                {
                    float x = (i + 0.5f) / size * 2f - 1f;
                    float y = (j + 0.5f) / size * 2f - 1f;
                    px[j * size + i] = new Color(1f, 1f, 1f, alphaAt(x, y));
                }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        // Pool hạt: tái sử dụng GameObject thay vì tạo/huỷ liên tục (đổi Scene thì hạt bị huỷ theo, ref null bị bỏ qua)
        static readonly System.Collections.Generic.Stack<SimpleParticle> pool = new System.Collections.Generic.Stack<SimpleParticle>();

        internal static void Release(SimpleParticle p)
        {
            p.gameObject.SetActive(false);
            if (pool.Count < 256) pool.Push(p);
            else UnityEngine.Object.Destroy(p.gameObject);
        }

        public static SimpleParticle Spawn(Sprite sprite, Vector3 pos, Color color, float size, float life, Vector2 vel,
                                           float gravity, float endScale, int order)
        {
            SimpleParticle p = null;
            while (pool.Count > 0 && p == null) p = pool.Pop();
            SpriteRenderer sr;
            if (p != null)
            {
                sr = p.GetComponent<SpriteRenderer>();
                p.transform.SetPositionAndRotation(pos, Quaternion.identity);
                p.ResetState();
                p.gameObject.SetActive(true);
            }
            else
            {
                var go = new GameObject("Fx");
                go.transform.position = pos;
                sr = go.AddComponent<SpriteRenderer>();
                p = go.AddComponent<SimpleParticle>();
            }
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            p.Setup(color, size, endScale, life, vel, gravity);
            return p;
        }

        public static void Dust(Vector3 pos, int count, float spread, float up)
        {
            count = GameSettings.Scale(count);
            for (int i = 0; i < count; i++)
            {
                float dx = UnityEngine.Random.Range(-1f, 1f);
                var c = new Color(0.82f, 0.8f, 0.76f, 0.55f);
                var p = Spawn(Dot, pos + new Vector3(dx * 0.12f, UnityEngine.Random.Range(0f, 0.08f), 0f), c,
                    UnityEngine.Random.Range(0.14f, 0.26f), UnityEngine.Random.Range(0.3f, 0.5f),
                    new Vector2(dx * spread, UnityEngine.Random.Range(0.1f, up)), -0.5f, 2.2f, 9);
                p.drag = 3f;
            }
        }

        public static void DustTrail(Vector3 pos, int dirBehind)
        {
            var c = new Color(0.82f, 0.8f, 0.76f, 0.5f);
            var p = Spawn(Dot, pos, c, UnityEngine.Random.Range(0.12f, 0.2f), UnityEngine.Random.Range(0.25f, 0.4f),
                new Vector2(dirBehind * UnityEngine.Random.Range(0.3f, 0.9f), UnityEngine.Random.Range(0.2f, 0.7f)), -0.4f, 2f, 9);
            p.drag = 2.5f;
        }

        public static void Sparks(Vector3 pos, int count, Color color, float speed, int dir)
        {
            count = GameSettings.Scale(count);
            for (int i = 0; i < count; i++)
            {
                float ang = UnityEngine.Random.Range(-70f, 70f) * Mathf.Deg2Rad;
                float sp = UnityEngine.Random.Range(speed * 0.5f, speed);
                var vel = new Vector2(Mathf.Cos(ang) * dir, Mathf.Sin(ang)) * sp;
                var p = Spawn(Streak, pos, color, UnityEngine.Random.Range(0.22f, 0.4f), UnityEngine.Random.Range(0.18f, 0.32f),
                    vel, -6f, 0.2f, 30);
                p.faceVelocity = true;
            }
        }

        public static void Burst(Vector3 pos, int count, Color color, float speed, float life, float size)
        {
            count = GameSettings.Scale(count);
            for (int i = 0; i < count; i++)
            {
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float sp = UnityEngine.Random.Range(speed * 0.4f, speed);
                var p = Spawn(Dot, pos, color, UnityEngine.Random.Range(size * 0.6f, size), UnityEngine.Random.Range(life * 0.6f, life),
                    new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * sp, 0f, 0.1f, 25);
                p.drag = 3f;
            }
        }

        /// <summary>Giọt mực đen bắn theo hướng đòn đánh rồi rơi xuống (thay máu, hợp phong cách bóng đen).</summary>
        public static void Ink(Vector3 pos, int count, int dir, float speed)
        {
            count = GameSettings.Scale(count);
            for (int i = 0; i < count; i++)
            {
                float ang = UnityEngine.Random.Range(-25f, 75f) * Mathf.Deg2Rad;
                float sp = UnityEngine.Random.Range(speed * 0.35f, speed);
                var vel = new Vector2(Mathf.Cos(ang) * dir, Mathf.Sin(ang)) * sp;
                var c = new Color(0.03f, 0.03f, 0.05f, 0.95f);
                var p = Spawn(Dot, pos + new Vector3(UnityEngine.Random.Range(-0.1f, 0.1f), UnityEngine.Random.Range(-0.15f, 0.15f), 0f), c,
                    UnityEngine.Random.Range(0.07f, 0.16f), UnityEngine.Random.Range(0.35f, 0.6f), vel, -16f, 0.45f, 29);
                p.drag = 1.2f;
            }
        }

        public static void RingWave(Vector3 pos, Color color, float from, float to, float life)
        {
            Spawn(Ring, pos, color, from, life, Vector2.zero, 0f, to / Mathf.Max(0.001f, from), 24);
        }

        public static void Petals(Vector3 pos, int count, Color a, Color b, float radius, float height)
        {
            count = GameSettings.Scale(count);
            for (int i = 0; i < count; i++)
            {
                Vector3 p0 = pos + new Vector3(UnityEngine.Random.Range(-radius, radius), UnityEngine.Random.Range(0f, height), 0f);
                Color c = Color.Lerp(a, b, UnityEngine.Random.value);
                var p = Spawn(Petal, p0, c, UnityEngine.Random.Range(0.14f, 0.24f), UnityEngine.Random.Range(0.9f, 1.4f),
                    new Vector2(0f, UnityEngine.Random.Range(0.6f, 1.6f)), 0f, 0.6f, 26);
                p.spin = UnityEngine.Random.Range(-240f, 240f);
                p.swayAmp = UnityEngine.Random.Range(0.3f, 0.7f);
                p.swayFreq = UnityEngine.Random.Range(2f, 4f);
                p.swayPhase = UnityEngine.Random.value * 6.28f;
            }
        }
    }

    /// <summary>Hạt đơn giản: bay theo vận tốc, trọng lực, lắc ngang, xoay, nhỏ/lớn dần và mờ dần.</summary>
    public class SimpleParticle : MonoBehaviour
    {
        public float drag, spin, swayAmp, swayFreq, swayPhase;
        public bool faceVelocity;
        public bool unscaled;

        SpriteRenderer sr;
        Color color;
        float startScale, endScale, life, age, gravity;
        Vector2 vel;

        public void ResetState()
        {
            drag = 0f; spin = 0f; swayAmp = 0f; swayFreq = 0f; swayPhase = 0f;
            faceVelocity = false; unscaled = false;
        }

        public void Setup(Color c, float size, float endScaleMul, float lifeSeconds, Vector2 velocity, float grav)
        {
            sr = GetComponent<SpriteRenderer>();
            age = 0f;
            color = c;
            startScale = size;
            endScale = size * endScaleMul;
            life = Mathf.Max(0.05f, lifeSeconds);
            vel = velocity;
            gravity = grav;
            transform.localScale = Vector3.one * startScale;
        }

        void Update()
        {
            float dt = unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            if (dt <= 0f) return;
            age += dt;
            float t = age / life;
            if (t >= 1f) { Vfx.Release(this); return; }

            vel.y += gravity * dt;
            if (drag > 0f) vel *= Mathf.Max(0f, 1f - drag * dt);
            Vector3 p = transform.position;
            p.x += vel.x * dt;
            p.y += vel.y * dt;
            if (swayAmp > 0f) p.x += Mathf.Cos(age * swayFreq + swayPhase) * swayAmp * dt;
            transform.position = p;

            if (faceVelocity && vel.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg);
            else if (spin != 0f)
                transform.Rotate(0f, 0f, spin * dt);

            transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, t);
            Color c = color;
            c.a = color.a * (1f - t * t);
            if (sr != null) sr.color = c;
        }
    }

    /// <summary>Quầng sáng quanh người khi có buff ATK/DEF: nhịp thở + hạt bay lên, mờ dần ở nửa giây cuối.</summary>
    public class BuffAura : MonoBehaviour
    {
        SpriteRenderer glow;
        Color color;
        float endTime, nextSpark;
        Vector2 size = new Vector2(1.5f, 2.1f);

        public void Init(float width, float height, int order)
        {
            glow = gameObject.AddComponent<SpriteRenderer>();
            glow.sprite = Vfx.Dot;
            glow.sortingOrder = order;
            glow.enabled = false;
            size = new Vector2(width * 1.9f, height * 1.25f);
            transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
        }

        public void Show(Color c, float seconds)
        {
            color = c;
            endTime = Time.time + seconds;
            if (glow != null) glow.enabled = true;
        }

        void Update()
        {
            if (glow == null || !glow.enabled) return;
            float left = endTime - Time.time;
            if (left <= 0f) { glow.enabled = false; return; }

            float fade = Mathf.Clamp01(left / 0.5f);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 5f);
            Color g = color;
            g.a = color.a * 0.6f * (0.75f + 0.25f * pulse) * fade;      // quầng nhạt hơn, nhịp thở nhẹ hơn
            glow.color = g;
            float s = 1f + 0.05f * pulse;
            transform.localScale = new Vector3(size.x * s, size.y * s, 1f);

            if (Time.time >= nextSpark && Time.timeScale > 0f)
            {
                nextSpark = Time.time + 0.38f;      // hạt bay thưa hơn (0.14 cũ: nhiều buff cùng lúc thành mưa hạt)
                Vector3 basePos = transform.position + new Vector3(UnityEngine.Random.Range(-0.4f, 0.4f), -size.y * 0.3f, 0f);
                Color pc = color;
                pc.a = 0.55f * fade;
                Vfx.Spawn(Vfx.Dot, basePos, pc, UnityEngine.Random.Range(0.06f, 0.11f), UnityEngine.Random.Range(0.6f, 0.9f),
                    new Vector2(0f, UnityEngine.Random.Range(0.8f, 1.5f)), 0f, 0.3f, 27);
            }
        }
    }
}
