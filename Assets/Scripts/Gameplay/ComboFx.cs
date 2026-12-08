using System;
using System.Collections;
using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>Hiệu ứng riêng của từng combo phép: mỗi combo một kiểu hình + âm + rung khác nhau để nhìn là nhận ra.</summary>
    public static class ComboFx
    {
        static float R(float a, float b) { return UnityEngine.Random.Range(a, b); }
        static Vector3 Chest(EnemyController e) { return e.transform.position + new Vector3(0f, e.height * 0.55f, 0f); }
        static float Gy(EnemyController e) { return e.transform.position.y; }
        static void Shake(float a, float t) { if (CameraShake.Instance != null) CameraShake.Instance.Shake(t, a); }

        // ---------------------------------------------------------------- Steam Burst: cột hơi nước trắng phụt lên + vòng hơi trên đất
        public static void SteamBurst(EnemyController e)
        {
            Vector3 g = e.transform.position;
            for (int i = 0; i < 14; i++)
            {
                float s = R(1.2f, 2.2f);
                var f = FxObj.Make(BossFx.Smoke, g + new Vector3(R(-0.5f, 0.5f), R(0f, 0.6f), 0f), new Color(1f, 1f, 1f, R(0.55f, 0.85f)),
                    Vector3.one * s * 0.4f, Vector3.one * s * 1.8f, R(0.9f, 1.4f), 38, 0.05f, 0.35f);
                f.vel = new Vector3(R(-0.6f, 0.6f), R(4f, 9f), 0f); f.spin = R(-90f, 90f);
            }
            FxObj.Make(Vfx.Ring, g + new Vector3(0f, 0.05f, 0f), new Color(1f, 1f, 1f, 0.9f), new Vector3(0.5f, 0.18f, 1f), new Vector3(6f, 2f, 1f), 0.55f, 37, 0.02f, 0.2f);
            PaintFx.Play("aura_wind", g + new Vector3(0f, -0.2f, 0f), e.height * 2.4f, 1.1f, 38, 0.06f).Grow(new Vector2(0.5f, 0.3f), new Vector2(1.2f, 1.25f)).Fade(0.05f, 0.45f).Tint(new Color(0.95f, 1f, 1f, 1f));
            for (int i = 0; i < 16; i++)
                Vfx.Spawn(Vfx.Dot, g + new Vector3(R(-0.4f, 0.4f), 0.3f, 0f), new Color(0.8f, 0.95f, 1f, 1f), R(0.05f, 0.1f), R(0.4f, 0.7f), new Vector2(R(-5f, 5f), R(3f, 8f)), -12f, 0.3f, 39);
            Sfx.Play("smoke", 1f, 1.3f); Sfx.Play("spell_fire", 0.6f, 1.5f);
            Shake(0.14f, 0.22f);
        }

        // ---------------------------------------------------------------- Electrocute: đối thủ ướt sũng bị điện giật - tia sét chạy dọc người, nước bắn dưới chân
        public static IEnumerator Electrocute(EnemyController e, Action strike)
        {
            if (e == null) yield break;
            PaintFx.Play("fx_splash", e.transform.position + new Vector3(0f, -0.15f, 0f), 1.5f, 0.5f, 9, 0.04f).Grow(new Vector2(0.6f, 0.4f), new Vector2(1.05f, 1.05f)).Fade(0.04f, 0.45f);
            Sfx.Play("spell_lightning", 0.8f, 1.3f);
            for (int i = 0; i < 4 && e != null && !e.Dying; i++)
            {
                Vector3 c = Chest(e);
                WeaponFx.Bolt(c + new Vector3(R(-0.5f, 0.5f), R(0.5f, 1f), 0f), c + new Vector3(R(-0.4f, 0.4f), R(-0.8f, 0f), 0f), new Color(0.65f, 0.9f, 1f, 1f));
                Vfx.Spawn(Vfx.Dot, c + new Vector3(R(-0.4f, 0.4f), R(-0.6f, 0.6f), 0f), new Color(0.8f, 0.95f, 1f, 1f), R(0.08f, 0.14f), 0.25f, Vector2.zero, 0f, 0.2f, 39);
                yield return new WaitForSeconds(0.07f);
            }
            if (strike != null) strike();
            Shake(0.08f, 0.15f);
        }

        // ---------------------------------------------------------------- Flash Freeze: nước trên người đóng băng tức thì
        public static void FlashFreeze(EnemyController e)
        {
            Vector3 g = e.transform.position;
            float hold = e.IsBoss ? 0.6f : 1.5f;
            PaintFx.Play("iceburst", g + new Vector3(0f, -0.2f, 0f), e.height * 1.35f, hold, 41, 0.08f).Follow(e.transform, new Vector3(0f, -0.2f, 0f))
                .Grow(new Vector2(0.6f, 0.2f), new Vector2(1f, 1f)).Fade(0.05f, 0.75f).Tint(new Color(0.85f, 0.97f, 1f, 0.8f));
            PaintFx.Play("fx_splash", g + new Vector3(0f, -0.15f, 0f), 1.5f, 0.35f, 9, 0.04f).Grow(0.7f, 1f).Fade(0.03f, 0.4f).Tint(new Color(0.85f, 1f, 1f, 1f));
            Sfx.Play("spell_ice", 1f, 1.1f);
            Shake(0.08f, 0.12f);
        }

        // ---------------------------------------------------------------- Thermal Shock: nứt nóng đỏ dưới chân rồi băng phủ lên thành vòng tinh thể
        public static void ThermalShock(EnemyController e)
        {
            Vector3 g = e.transform.position;
            FxObj.Make(BossFx.Crack, g + new Vector3(0f, 0.04f, 0f), new Color(1f, 0.45f, 0.15f, 1f), new Vector3(0.4f, 0.5f, 1f), new Vector3(1.1f, 0.7f, 1f), 1.2f, 16, 0.02f, 0.5f);
            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * Mathf.PI * 2f;
                Vector3 q = Chest(e) + new Vector3(Mathf.Cos(a) * 1.1f, Mathf.Sin(a) * 1.3f, 0f);
                var f = FxObj.Make(BossFx.Shard, q, new Color(0.65f, 0.9f, 1f, 1f), Vector3.one * 0.1f, Vector3.one * 0.4f, 0.8f, 40, 0.15f, 0.6f);
                f.transform.rotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f);
            }
            FxObj.Make(Vfx.Ring, Chest(e), new Color(1f, 0.5f, 0.2f, 1f), Vector3.one * 3f, Vector3.one * 0.6f, 0.4f, 39, 0.02f, 0.3f);
            PaintFx.Play("fireburst", g + new Vector3(0f, -0.2f, 0f), 2.8f, 0.45f, 38, 0.1f).Grow(1.1f, 0.5f).Fade(0.03f, 0.3f);
            PaintFx.Play("iceburst", g + new Vector3(0f, -0.2f, 0f), 3.2f, 0.9f, 39, 0.08f).Grow(0.3f, 1.1f).Fade(0.3f, 0.6f);
            FxObj.Make(Vfx.Ring, Chest(e), new Color(0.6f, 0.9f, 1f, 1f), Vector3.one * 0.6f, Vector3.one * 3f, 0.5f, 39, 0.1f, 0.3f);
            Sfx.Play("spell_ice", 0.9f, 0.9f); Sfx.Play("hit_heavy", 0.5f, 1.5f);
            Shake(0.1f, 0.15f);
        }

        // ---------------------------------------------------------------- Shatter: khối pha lê băng lớn bọc người rồi vỡ tung
        public static IEnumerator Shatter(EnemyController e, Action onBreak)
        {
            if (e == null) yield break;
            Vector3 c = Chest(e);
            var root = new GameObject("ShatterCrystal");
            root.transform.position = c;
            for (int i = 0; i < 9; i++)
            {
                var s = new GameObject("c"); s.transform.SetParent(root.transform, false);
                var sr = s.AddComponent<SpriteRenderer>(); sr.sprite = BossFx.Shard; sr.sortingOrder = 41;
                sr.color = new Color(0.75f, 0.95f, 1f, 0.85f);
                s.transform.localPosition = new Vector3(R(-0.5f, 0.5f), R(-0.9f, 0.7f), 0f);
                s.transform.localRotation = Quaternion.Euler(0f, 0f, R(-25f, 25f));
                s.transform.localScale = new Vector3(R(0.5f, 0.8f), R(1.1f, 1.8f), 1f);
            }
            Sfx.Play("spell_ice", 0.8f, 0.7f);
            PaintFx.Play("iceburst", e.transform.position + new Vector3(0f, -0.2f, 0f), 3f, 0.42f, 40, 0.08f).Grow(0.2f, 1f).Fade(0.1f, 0.9f).Tint(new Color(0.85f, 0.97f, 1f, 0.9f));
            float t = 0f;
            while (t < 0.28f) { t += Time.deltaTime; root.transform.localScale = Vector3.one * Mathf.SmoothStep(0.2f, 1f, t / 0.28f); yield return null; }
            yield return new WaitForSeconds(0.12f);
            UnityEngine.Object.Destroy(root);
            if (e == null) yield break;
            c = Chest(e);
            for (int i = 0; i < 26; i++)
            {
                float a = R(0f, 6.28f);
                var f = FxObj.Make(BossFx.Shard, c, new Color(0.8f, 0.97f, 1f, 1f), Vector3.one * R(0.25f, 0.5f), Vector3.one * 0.05f, R(0.5f, 0.9f), 42, 0.01f, 0.6f);
                f.vel = new Vector3(Mathf.Cos(a), Mathf.Sin(a) + 0.4f, 0f) * R(5f, 11f); f.gravity = -14f; f.spin = R(-700f, 700f);
            }
            FxObj.Make(Vfx.Dot, c, new Color(0.85f, 0.97f, 1f, 1f), Vector3.one * 0.5f, Vector3.one * 3.5f, 0.2f, 40, 0.01f, 0.2f);
            FxObj.Make(Vfx.Ring, c, new Color(0.7f, 0.95f, 1f, 1f), Vector3.one * 0.5f, Vector3.one * 5f, 0.35f, 40, 0.02f, 0.2f);
            PaintFx.Play("iceburst", e.transform.position + new Vector3(0f, -0.3f, 0f), 4.2f, 0.7f, 41, 0.08f).Grow(0.5f, 1.35f).Fade(0.02f, 0.4f);
            Sfx.Play("block", 1f, 1.6f); Sfx.Play("spell_ice", 1f, 1.5f);
            Shake(0.22f, 0.2f);
            if (onBreak != null) onBreak();
        }

        // ---------------------------------------------------------------- Overload: quả cầu lửa nổ + 8 tia sét toả ra
        public static void Overload(EnemyController e)
        {
            Vector3 c = Chest(e);
            FxObj.Make(Vfx.Dot, c, new Color(1f, 0.95f, 0.75f, 1f), Vector3.one * 0.8f, Vector3.one * 4.5f, 0.22f, 41, 0.01f, 0.15f);
            FxObj.Make(Vfx.Dot, c, new Color(1f, 0.45f, 0.1f, 0.9f), Vector3.one * 1.2f, Vector3.one * 5.5f, 0.5f, 40, 0.02f, 0.3f);
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f + R(-0.2f, 0.2f);
                WeaponFx.Bolt(c, c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * R(2.2f, 3.4f), new Color(0.6f, 0.85f, 1f, 1f));
            }
            for (int i = 0; i < 20; i++)
            {
                float a = R(0f, 6.28f);
                var f = FxObj.Make(BossFx.Flame, c, new Color(1f, R(0.4f, 0.7f), 0.1f, 0.9f), new Vector3(0.4f, 0.4f, 1f), new Vector3(0.1f, 0.9f, 1f), R(0.4f, 0.7f), 39, 0.02f, 0.3f);
                f.vel = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * R(4f, 8f);
                f.transform.rotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f);
            }
            PaintFx.Play("fireburst", c + new Vector3(0f, -1.2f, 0f), 4.6f, 0.75f, 40, 0.1f).Grow(0.3f, 1.3f).Fade(0.03f, 0.45f);
            PaintFx.Strike(c, new Color(0.6f, 0.85f, 1f, 1f), 6f);
            Sfx.Play("boss_slam", 1f, 1.2f); Sfx.Play("spell_lightning", 0.9f, 0.8f);
            Shake(0.32f, 0.3f);
        }

        // ---------------------------------------------------------------- Firestorm: 2 dải lửa xoắn ốc cao gấp đôi người + vòng lửa trên đất
        public static IEnumerator Firestorm(EnemyController e, float seconds)
        {
            Sfx.Play("spell_fire", 1f, 0.7f); Sfx.Play("boss_roar", 0.35f, 1.8f);
            if (e != null)
            {
                PaintFx.Play("runecircle", e.transform.position + new Vector3(0f, 0.04f, 0f), 3.4f, seconds, 8).Follow(e.transform, new Vector3(0f, 0.04f, 0f))
                    .Grow(new Vector2(0.4f, 0.1f), new Vector2(1f, 0.26f)).Fade(0.05f, 0.85f).Tint(new Color(1f, 0.55f, 0.3f, 1f));
                PaintFx.Play("aura_fire", e.transform.position, e.height * 2.3f, seconds, 33, 0.06f).Follow(e.transform, new Vector3(0f, -0.15f, 0f))
                    .Grow(new Vector2(0.4f, 0.3f), new Vector2(1.05f, 1f)).Fade(0.06f, 0.85f).Pulse(0.06f);
            }
            float end = Time.time + seconds, next = 0f;
            while (Time.time < end && e != null && !e.Dying)
            {
                if (Time.time >= next)
                {
                    next = Time.time + 0.55f;
                    PaintFx.Play("fireburst", e.transform.position + new Vector3(R(-0.4f, 0.4f), -0.2f, 0f), e.height * 1.3f, 0.5f, 34, 0.1f)
                        .Flip(R(-1f, 1f)).Grow(0.4f, 1.1f).Fade(0.05f, 0.4f);
                }
                yield return null;
            }
        }

        // ---------------------------------------------------------------- Conduction: vòng điện trên đất + 4 cọc sét quanh người, sét nhảy giữa cọc
        public static IEnumerator Conduction(EnemyController e, Action strike)
        {
            if (e == null) yield break;
            Vector3 g = e.transform.position;
            FxObj.Make(Vfx.Ring, g + new Vector3(0f, 0.05f, 0f), new Color(0.6f, 0.85f, 1f, 1f), new Vector3(0.6f, 0.2f, 1f), new Vector3(5f, 1.6f, 1f), 0.9f, 15, 0.05f, 0.5f);
            Vector3[] posts = { g + new Vector3(-1.8f, 0f, 0f), g + new Vector3(-0.8f, 0f, 0f), g + new Vector3(0.8f, 0f, 0f), g + new Vector3(1.8f, 0f, 0f) };
            for (int i = 0; i < posts.Length; i++)
                FxObj.Make(Vfx.Streak, posts[i] + Vector3.up * 0.6f, new Color(0.7f, 0.9f, 1f, 0.9f), new Vector3(1.4f, 0.3f, 1f), new Vector3(1.4f, 0.1f, 1f), 0.9f, 30, 0.05f, 0.6f)
                    .transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            Sfx.Play("spell_lightning", 0.8f, 1.3f);
            for (int n = 0; n < 2; n++)
            {
                yield return new WaitForSeconds(0.18f);
                if (e == null || e.Dying) yield break;
                for (int i = 0; i < posts.Length - 1; i++) WeaponFx.Bolt(posts[i] + Vector3.up * 1.2f, posts[i + 1] + Vector3.up * 1.2f, new Color(0.55f, 0.8f, 1f, 1f));
                WeaponFx.Bolt(posts[n == 0 ? 0 : 3] + Vector3.up * 1.2f, Chest(e), new Color(0.75f, 0.9f, 1f, 1f));
                PaintFx.Strike(Chest(e), new Color(0.6f, 0.85f, 1f, 1f));
                Sfx.PlayVaried("spell_lightning", 0.6f);
                Shake(0.1f, 0.1f);
                if (strike != null) strike();
            }
        }

        // ---------------------------------------------------------------- Glacier Crush: hàng gai băng trồi lên từ chân Player lao tới đối thủ
        public static IEnumerator GlacierCrush(Vector3 from, EnemyController e, int facing, Action onArrive)
        {
            if (e == null) yield break;
            float x0 = from.x, x1 = e.transform.position.x, gy = e.transform.position.y;
            int steps = Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(x1 - x0) / 0.7f), 3, 12);
            for (int i = 1; i <= steps; i++)
            {
                if (e != null) x1 = e.transform.position.x;
                float x = Mathf.Lerp(x0, x1, i / (float)steps);
                float h = Mathf.Lerp(0.8f, 2.4f, i / (float)steps);
                PaintFx.Play("iceburst", new Vector3(x, gy - 0.15f, 0f), h * 0.9f, 0.9f, 36, 0.08f).Flip(i % 2 == 0 ? 1f : -1f).Grow(new Vector2(0.8f, 0.1f), new Vector2(1f, 1f)).Fade(0.02f, 0.6f);
                Vfx.Dust(new Vector3(x, gy, 0f), 3, 2f, 0.5f);
                if (i % 2 == 0) Sfx.PlayVaried("spell_ice", 0.35f);
                yield return new WaitForSeconds(0.025f);
            }
            if (e != null)
            {
                BossFx.GroundSlam(e.transform.position, 2.2f, new Color(0.7f, 0.95f, 1f, 1f));
                PaintFx.Play("iceburst", e.transform.position + new Vector3(0f, -0.25f, 0f), 4.2f, 1f, 37, 0.08f).Grow(new Vector2(0.9f, 0.1f), new Vector2(1.15f, 1.1f)).Fade(0.02f, 0.6f);
            }
            Shake(0.28f, 0.25f);
            if (onArrive != null) onArrive();
        }

        // ---------------------------------------------------------------- Eclipse: mặt trời đen + vầng vàng trên đầu, tia sáng giáng xuống, màn hình tối
        public static IEnumerator Eclipse(EnemyController e)
        {
            if (e == null) yield break;
            Vector3 top = e.transform.position + new Vector3(0f, e.height + 2.2f, 0f);
            PaintFx.Play("runecircle", top, 3.4f, 1.1f, 36).Grow(0.3f, 1f).Spin(90f).Fade(0.1f, 0.75f);
            PaintFx.Play("void", top, 2.2f, 1.1f, 38).Grow(0.2f, 1f).Spin(-240f).Fade(0.1f, 0.75f).Tint(new Color(0.55f, 0.35f, 0.7f, 1f));
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * 360f;
                var r = FxObj.Make(Vfx.Streak, top, new Color(1f, 0.85f, 0.4f, 0.8f), new Vector3(0.4f, 0.08f, 1f), new Vector3(2.4f, 0.06f, 1f), 1f, 36, 0.15f, 0.7f);
                r.transform.rotation = Quaternion.Euler(0f, 0f, a);
            }
            Sfx.Play("spell_dark", 0.9f, 0.7f);
            yield return new WaitForSeconds(0.25f);
            if (e == null) yield break;
            PaintFx.Play("holypillar", e.transform.position + new Vector3(0f, -0.3f, 0f), e.height + 3f, 0.6f, 40, 0.04f).Grow(new Vector2(0.3f, 1f), new Vector2(1f, 1f)).Fade(0.03f, 0.45f);
            HitFx.Flash(Chest(e), 2f, new Color(1f, 0.9f, 0.6f, 1f), 0.15f);
            Sfx.Play("perfect", 1f, 0.6f);
            Shake(0.2f, 0.2f);
        }

        // ---------------------------------------------------------------- Twilight: cột sáng tím vàng trên người Player + cánh hoa xoáy, hạt hồi máu bay từ đối thủ về
        public static IEnumerator Twilight(Transform player, EnemyController e)
        {
            Vector3 p = player.position;
            PaintFx.Play("holypillar", p + new Vector3(0f, -0.2f, 0f), 5.5f, 0.9f, 30, 0.04f).Grow(new Vector2(0.4f, 1f), new Vector2(1f, 1f)).Fade(0.04f, 0.5f).Tint(new Color(0.85f, 0.7f, 1f, 1f));
            PaintFx.Play("aura_heal", p + new Vector3(0f, -0.1f, 0f), 2.6f, 0.9f, 31, 0.06f).Follow(player, new Vector3(0f, -0.1f, 0f)).Grow(0.5f, 1.1f).Fade(0.05f, 0.45f);
            Vfx.Petals(p, 18, new Color(0.8f, 0.6f, 1f, 0.95f), new Color(1f, 0.85f, 0.5f, 0.95f), 0.8f, 2.2f);
            Sfx.Play("heal", 1f, 0.9f);
            for (int i = 0; i < 12 && e != null; i++)
            {
                SeekFx.Spawn(Chest(e) + new Vector3(R(-0.4f, 0.4f), R(-0.5f, 0.5f), 0f), player, Vector3.up * 1f, i % 2 == 0 ? new Color(0.8f, 0.55f, 1f, 1f) : new Color(1f, 0.85f, 0.5f, 1f), R(0.1f, 0.18f), R(0.4f, 0.6f), R(1f, 2f));
                yield return new WaitForSeconds(0.03f);
            }
        }

        // ---------------------------------------------------------------- Night Chain: chuỗi mắt xích tím nối Player với đối thủ, Mana bay về
        public static IEnumerator NightChain(Transform player, EnemyController e)
        {
            if (e == null) yield break;
            Vector3 a = player.position + Vector3.up * 1.1f, b = Chest(e);
            PaintFx.Span("chain", a, b, 0.75f, 1.835f, 0.7f, 38);
            Sfx.Play("swing_chain", 0.9f, 0.8f);
            yield return new WaitForSeconds(0.2f);
            for (int i = 0; i < 10 && e != null; i++)
            {
                SeekFx.Spawn(Chest(e), player, Vector3.up * 1.1f, new Color(0.45f, 0.65f, 1f, 1f), R(0.1f, 0.16f), R(0.35f, 0.55f), R(-1.5f, 1.5f));
                yield return new WaitForSeconds(0.025f);
            }
            Sfx.Play("teleport", 0.5f, 1.2f);
        }

        // ---------------------------------------------------------------- Execution: chữ X đỏ khổng lồ, loé đỏ, khựng lâu
        public static void Execution(EnemyController e, int facing)
        {
            Vector3 c = Chest(e);
            HitFx.Slash(c, facing, 45f, 5f, 0.32f, new Color(1f, 0.15f, 0.1f, 1f), 0.75f);
            HitFx.Slash(c, facing, -45f, 5f, 0.32f, new Color(1f, 0.15f, 0.1f, 1f), 0.75f);
            HitFx.Slash(c, facing, 45f, 4.4f, 0.1f, Color.white, 0.55f);
            HitFx.Slash(c, facing, -45f, 4.4f, 0.1f, Color.white, 0.55f);
            FxObj.Make(Vfx.Ring, c, new Color(1f, 0.25f, 0.2f, 1f), Vector3.one * 0.4f, Vector3.one * 4f, 0.4f, 40, 0.02f, 0.2f);
            PaintFx.Play("slash", c, 3.6f, 0.55f, 41).Flip(facing).Rotate(55f).Grow(0.5f, 1.15f).Fade(0.02f, 0.45f).Tint(new Color(1f, 0.55f, 0.5f, 1f));
            PaintFx.Play("slash", c, 3.6f, 0.55f, 41).Flip(-facing).Rotate(-55f).Grow(0.5f, 1.15f).Fade(0.02f, 0.45f).Tint(new Color(1f, 0.55f, 0.5f, 1f));
            Vfx.Ink(c, 18, facing, 9f);
            Sfx.Play("ko", 0.8f, 1.2f); Sfx.Play("swing_heavy", 0.9f, 0.9f);
            Shake(0.3f, 0.25f);
        }

        // ---------------------------------------------------------------- Empower: hào quang lửa vàng bùng quanh Player + tàn bay lên
        public static IEnumerator Empower(Transform player)
        {
            Sfx.Play("buff", 0.9f, 1.3f);
            FxObj.Make(Vfx.Ring, player.position + Vector3.up, new Color(1f, 0.8f, 0.3f, 1f), Vector3.one * 0.5f, Vector3.one * 3.4f, 0.4f, 33, 0.02f, 0.2f);
            PaintFx.Play("aura_fire", player.position, 2.8f, 1f, 34, 0.06f).Follow(player, new Vector3(0f, -0.1f, 0f)).Grow(new Vector2(0.5f, 0.5f), new Vector2(1.1f, 1.08f)).Fade(0.05f, 0.45f).Tint(new Color(1f, 0.9f, 0.55f, 1f));
            float end = Time.time + 0.9f, next = 0f;
            while (Time.time < end && player != null)
            {
                if (Time.time >= next)
                {
                    next = Time.time + 0.02f;
                    Vector3 q = player.position + new Vector3(R(-0.6f, 0.6f), R(0f, 1.8f), 0f);
                    var f = FxObj.Make(BossFx.Flame, q, new Color(1f, R(0.7f, 0.9f), 0.3f, 0.85f), new Vector3(0.3f, 0.3f, 1f), new Vector3(0.12f, 0.8f, 1f), 0.45f, 33, 0.05f, 0.3f);
                    f.vel = new Vector3(0f, 2.4f, 0f);
                }
                yield return null;
            }
        }

        // ---------------------------------------------------------------- Resonance: 2 vòng màu 2 nguyên tố lồng nhau toả ra
        public static void Resonance(EnemyController e, SpellElement a, SpellElement b)
        {
            Vector3 c = Chest(e);
            FxObj.Make(Vfx.Ring, c, SpellCombos.ElementColor(a), Vector3.one * 0.4f, Vector3.one * 3f, 0.45f, 39, 0.02f, 0.2f);
            FxObj.Make(Vfx.Ring, c, SpellCombos.ElementColor(b), Vector3.one * 0.2f, Vector3.one * 2.2f, 0.55f, 39, 0.1f, 0.2f);
            PaintFx.Play("arcane", c, 2.6f, 0.6f, 40).Grow(0.3f, 1.2f).Spin(200f).Fade(0.04f, 0.4f).Tint(Color.Lerp(SpellCombos.ElementColor(a), Color.white, 0.4f));
            PaintFx.Play("arcane", c, 1.8f, 0.7f, 41).Grow(0.2f, 1.1f).Spin(-260f).Fade(0.1f, 0.45f).Tint(Color.Lerp(SpellCombos.ElementColor(b), Color.white, 0.4f));
            Vfx.Burst(c, 12, SpellCombos.ElementColor(a), 5f, 0.4f, 0.1f);
            Vfx.Burst(c, 12, SpellCombos.ElementColor(b), 5f, 0.4f, 0.1f);
            Sfx.Play("perfect", 0.6f, 1.2f);
        }
    }
}
