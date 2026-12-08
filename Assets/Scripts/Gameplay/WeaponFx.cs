using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>Hình ảnh + âm thanh nội tại của vũ khí huyền thoại (Frostbite, Thunderclap, Venom, Phantom, Guardian) và phép Mirror Aegis.</summary>
    public static class WeaponFx
    {
        static float R(float a, float b) { return Random.Range(a, b); }

        /// <summary>Tia sét gấp khúc từ trời xuống điểm p.</summary>
        public static void Lightning(Vector3 p, Color? color = null)
        {
            Color c = color ?? new Color(0.6f, 0.85f, 1f, 1f);
            Vector3 a = p + new Vector3(R(-0.8f, 0.8f), 6f, 0f);
            Bolt(a, p, c);
            Vfx.Sparks(p, 10, Color.Lerp(c, Color.white, 0.5f), 8f, Random.value < 0.5f ? 1 : -1);
            Vfx.RingWave(p, c, 0.3f, 1.8f, 0.25f);
            Sfx.Play("spell_lightning", 0.55f, 1.2f);
            if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.08f, 0.08f);
        }

        public static void Bolt(Vector3 a, Vector3 b, Color c)
        {
            float dist = Vector3.Distance(a, b);
            if (dist < 0.05f) return;
            // tia sét vẽ tay (FxArt/p_bolt, nằm ngang) kéo từ a tới b - 1 lớp quầng màu + 1 lõi trắng, nhấp nháy rồi tắt
            Sprite painted = FxArt.Get("p_bolt");
            if (painted != null)
            {
                float aspect = painted.rect.width / painted.rect.height;
                Color glowC = new Color(c.r, c.g, c.b, 0.75f), coreC = Color.Lerp(c, Color.white, 0.7f);
                float flip = R(0f, 1f) < 0.5f ? -1f : 1f;
                for (int layer = 0; layer < 2; layer++)
                {
                    float th = layer == 0 ? 0.62f : 0.36f;
                    float sx = dist / (th * aspect);
                    PaintFx.Span("p_bolt", a, b, th, aspect, 0.22f, 35 + layer).Grow(new Vector2(sx, 1f), new Vector2(sx, 1.05f))
                        .Flip(flip).Flicker(0.35f).Fade(0.02f, 0.45f).Tint(layer == 0 ? glowC : coreC);
                }
                HitFx.Flash(b, 0.9f, coreC, 0.14f);
                return;
            }
            int segs = Mathf.Clamp(Mathf.RoundToInt(dist / 0.7f), 3, 10);
            Vector3 dir = (b - a) / dist, perp = new Vector3(-dir.y, dir.x, 0f);
            float jit = Mathf.Min(0.34f, dist * 0.14f);
            Color core = Color.Lerp(c, Color.white, 0.65f);
            Vector3 prev = a;
            for (int i = 1; i <= segs; i++)
            {
                Vector3 q = Vector3.Lerp(a, b, i / (float)segs);
                if (i < segs) q += perp * R(-jit, jit);
                Seg(prev, q, new Color(c.r, c.g, c.b, 0.4f), 0.5f, 35);
                Seg(prev, q, core, 0.17f, 36);
                prev = q;
            }
            HitFx.Flash(b, 0.9f, core, 0.14f);
        }

        static void Seg(Vector3 a, Vector3 b, Color c, float thick, int order)
        {
            var go = new GameObject("Bolt");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Vfx.Streak;
            sr.color = c;
            sr.sortingOrder = order;
            go.transform.position = (a + b) * 0.5f;
            float d = Vector3.Distance(a, b) * 1.18f;
            go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
            go.AddComponent<FxFlash>().Setup(sr, c, new Vector2(d, thick), new Vector2(d, thick * 0.3f), 0.2f);
        }

        /// <summary>Băng giá: tinh thể băng vỡ toả ra + hơi lạnh.</summary>
        public static void Frost(Vector3 p)
        {
            for (int i = 0; i < 8; i++)
            {
                float ang = i * 45f + R(-12f, 12f);
                float rad = ang * Mathf.Deg2Rad;
                var f = FxObj.Make(BossFx.Shard, p, new Color(0.75f, 0.95f, 1f, 0.95f), Vector3.one * 0.22f, Vector3.one * 0.08f, 0.45f, 32, 0.02f, 0.4f);
                f.vel = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f) * R(3f, 5f);
                f.spin = R(-400f, 400f);
            }
            FxObj.Make(Vfx.Ring, p, new Color(0.7f, 0.95f, 1f, 0.9f), Vector3.one * 0.3f, Vector3.one * 1.6f, 0.3f, 31, 0.02f, 0.2f);
            Vfx.Burst(p, 8, new Color(0.85f, 0.97f, 1f, 0.8f), 2.5f, 0.6f, 0.12f);
            Sfx.Play("spell_ice", 0.45f, 1.3f);
        }

        /// <summary>Nọc độc: giọt xanh bắn ra, càng nhiều tầng càng nhiều giọt.</summary>
        public static void Venom(Vector3 p, int stacks)
        {
            Color c = Color.Lerp(new Color(0.55f, 1f, 0.35f, 1f), new Color(0.3f, 0.85f, 0.2f, 1f), stacks / 5f);
            for (int i = 0; i < 3 + stacks * 2; i++)
            {
                var s = Vfx.Spawn(Vfx.Dot, p + new Vector3(R(-0.2f, 0.2f), R(-0.2f, 0.2f), 0f), c, R(0.08f, 0.15f), R(0.5f, 0.8f),
                    new Vector2(R(-2f, 2f), R(1f, 3.5f)), -9f, 0.5f, 30);
                s.drag = 0.6f;
            }
            if (stacks >= 5) FxObj.Make(Vfx.Ring, p, new Color(0.45f, 1f, 0.3f, 0.8f), Vector3.one * 0.3f, Vector3.one * 1.4f, 0.3f, 31, 0.02f, 0.2f);
        }

        /// <summary>Bóng ma chém thêm 1 nhát: vết chém tím xuyên qua.</summary>
        public static void Phantom(Vector3 p, int facing)
        {
            HitFx.Slash(p, facing, R(-35f, 35f), 2.6f, 0.11f, new Color(0.7f, 0.5f, 1f, 0.95f), 0.18f);
            Vfx.Burst(p, 10, new Color(0.6f, 0.45f, 1f, 0.9f), 4f, 0.35f, 0.1f);
            Sfx.Play("swing_light", 0.6f, 0.8f);
        }

        /// <summary>Hộ vệ: đòn được cường hoá sau khi đỡ.</summary>
        public static void Guardian(Vector3 p)
        {
            FxObj.Make(Vfx.Ring, p, new Color(1f, 0.85f, 0.35f, 1f), Vector3.one * 0.4f, Vector3.one * 2.4f, 0.35f, 31, 0.02f, 0.2f);
            Vfx.Sparks(p, 12, new Color(1f, 0.85f, 0.4f, 1f), 9f, 1);
            Vfx.Sparks(p, 12, new Color(1f, 0.85f, 0.4f, 1f), 9f, -1);
            Sfx.Play("perfect", 0.5f, 1.3f);
        }

        /// <summary>Gương phản đòn: mảnh gương loé sáng phía trước người.</summary>
        public static void Mirror(Vector3 p, int facing)
        {
            HitFx.Flash(p, 1.2f, new Color(0.8f, 0.95f, 1f, 1f), 0.12f);
            for (int i = 0; i < 6; i++)
            {
                var f = FxObj.Make(BossFx.Shard, p, new Color(0.85f, 0.95f, 1f, 0.9f), Vector3.one * 0.2f, Vector3.one * 0.06f, 0.4f, 32, 0.02f, 0.4f);
                f.vel = new Vector3(facing * R(2f, 5f), R(-2f, 2.5f), 0f);
                f.spin = R(-300f, 300f);
            }
            Sfx.Play("block", 0.7f, 1.4f);
        }
    }
}
