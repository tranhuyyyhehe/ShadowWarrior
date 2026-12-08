using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>Hiệu ứng trúng đòn: vệt chém, lõi sáng, tia lửa, khựng khung hình, rung màn hình — riêng cho từng vũ khí.</summary>
    public static class HitFx
    {
        static bool flip;
        static HitStopRunner runner;

        public static void Impact(Vector3 pos, int dir, WeaponKind kind, bool crit, bool heavy)
        {
            flip = !flip;
            float f = flip ? 1f : -1f;
            float cs = crit ? 1.4f : 1f;
            Color core = crit ? new Color(1f, 0.9f, 0.4f, 1f) : new Color(1f, 0.97f, 0.9f, 1f);
            Color spark = crit ? new Color(1f, 0.75f, 0.2f, 1f) : new Color(1f, 0.7f, 0.35f, 1f);
            float stop = 0.04f, shake = 0f, shakeMag = 0f;

            switch (kind)
            {
                case WeaponKind.Dagger:
                    Slash(pos, dir, 22f * f, 0.75f * cs, 0.07f, core, 0.12f);
                    Slash(pos, dir, -28f * f, 0.6f * cs, 0.06f, core, 0.12f);
                    Vfx.Sparks(pos, crit ? 7 : 4, spark, 7f, dir);
                    stop = 0.02f;
                    break;
                case WeaponKind.Spear:
                    // mũi giáo xuyên thẳng qua người (vệt thẳng, không trăng khuyết)
                    Stab(pos - new Vector3(dir * 0.9f * cs, 0f, 0f), dir, 0f, 2.1f * cs, 0.1f, new Color(0.85f, 0.95f, 1f, 1f), 0.14f);
                    Vfx.Sparks(pos, crit ? 9 : 6, spark, 8f, dir);
                    stop = 0.045f;
                    break;
                case WeaponKind.Greatsword:
                    Slash(pos, dir, 40f * f, 2.2f * cs, 0.28f, core, 0.2f);
                    Slash(pos, dir, 40f * f, 1.4f * cs, 0.1f, Color.white, 0.18f);
                    Vfx.Sparks(pos, crit ? 16 : 11, spark, 10f, dir);
                    Vfx.Dust(pos + Vector3.down * 0.4f, 4, 1.4f, 0.8f);
                    Vfx.RingWave(pos, new Color(1f, 0.85f, 0.6f, 0.9f), 0.2f, 1.5f, 0.2f);
                    stop = 0.09f; shake = 0.12f; shakeMag = 0.07f;
                    break;
                case WeaponKind.Staff:
                    // gậy: đòn tù - chớp tròn + vòng chấn (không vệt chém)
                    Flash(pos, 0.5f * cs, new Color(0.8f, 0.92f, 1f, 1f), 0.1f);
                    Vfx.RingWave(pos, new Color(0.7f, 0.9f, 1f, 0.9f), 0.2f, 1.2f, 0.2f);
                    Vfx.Sparks(pos, crit ? 8 : 5, new Color(0.7f, 0.9f, 1f, 1f), 7f, dir);
                    stop = 0.05f;
                    break;
                case WeaponKind.Kusarigama:
                    Slash(pos, dir, -35f * f, 1.5f * cs, 0.07f, new Color(0.85f, 0.9f, 0.95f, 1f), 0.15f);
                    Vfx.Sparks(pos, crit ? 9 : 6, new Color(0.9f, 0.95f, 1f, 1f), 8f, dir);
                    stop = 0.04f;
                    break;
                case WeaponKind.Gloves:
                    // cú đấm: chớp nhỏ gọn + hai vệt lực bung chéo
                    Flash(pos, 0.32f * cs, core, 0.09f);
                    Stab(pos - new Vector3(dir * 0.35f * cs, 0f, 0f), dir, 10f * f, 0.7f * cs, 0.06f, core, 0.08f);      // lực đấm đi thẳng
                    Vfx.RingWave(pos, new Color(core.r, core.g, core.b, 0.45f), 0.1f, 0.6f * cs, 0.1f);
                    Vfx.Sparks(pos, crit ? 8 : 5, spark, 6f, dir);
                    stop = 0.03f;
                    break;
                default:
                    Slash(pos, dir, 35f * f, 1.4f * cs, 0.12f, core, 0.15f);
                    Vfx.Sparks(pos, crit ? 10 : 6, spark, 8f, dir);
                    stop = 0.04f;
                    break;
            }
            Flash(pos, (heavy ? 1.1f : (kind == WeaponKind.Gloves ? 0.5f : 0.8f)) * cs, Color.white, kind == WeaponKind.Gloves ? 0.1f : 0.14f);
            Vfx.Ink(pos, heavy || crit ? 9 : 5, dir, heavy || crit ? 7.5f : 5.5f);
            if (crit) { stop += 0.04f; shake = Mathf.Max(shake, 0.1f); shakeMag = Mathf.Max(shakeMag, 0.06f); }
            if (shake > 0f && CameraShake.Instance != null) CameraShake.Instance.Shake(shake, shakeMag);
            HitStop(stop);
        }

        public static void Hurt(Vector3 pos, int dir)
        {
            Flash(pos, 0.7f, new Color(1f, 0.3f, 0.25f, 1f), 0.14f);
            Slash(pos, dir, 30f, 1.3f, 0.14f, new Color(1f, 0.35f, 0.3f, 1f), 0.16f);
            Vfx.Sparks(pos, 8, new Color(1f, 0.35f, 0.3f, 1f), 7f, dir);
            Vfx.Ink(pos, 6, dir, 6f);
            HitStop(0.06f);
        }

        public static void Slash(Vector3 pos, int dir, float angle, float length, float thick, Color c, float life)
        {
            var go = new GameObject("SlashFx");
            go.transform.position = pos;
            float a = (dir >= 0 ? angle : 180f - angle);
            go.transform.rotation = Quaternion.Euler(0f, 0f, a);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Vfx.Streak;
            sr.color = c;
            sr.sortingOrder = 32;
            go.AddComponent<FxFlash>().Setup(sr, c, new Vector2(length * 0.6f, thick * 3.2f), new Vector2(length * 1.25f, thick * 0.6f), life * 1.5f);
            // vệt chém vẽ tay (ảnh trăng khuyết trắng, nhuộm màu đòn) chồng lên vệt sáng mảnh
            Sprite art = FxArt.Get("slash_white");
            if (art == null) return;
            var pg = new GameObject("SlashArt");
            pg.transform.position = pos;
            // ảnh gốc hình "C" (lưng cong bên trái): đánh sang phải thì lật thành ")" để lưng cong hướng theo đòn
            pg.transform.rotation = Quaternion.Euler(0f, 0f, dir >= 0 ? angle : -angle);
            var ps = pg.AddComponent<SpriteRenderer>();
            ps.sprite = art;
            ps.sortingOrder = 31;
            Color pc = Color.Lerp(c, Color.white, 0.15f);
            pc.a = Mathf.Min(1f, c.a * 0.95f);
            ps.color = pc;
            float h = Mathf.Max(0.45f, length * 0.62f + thick * 1.5f);
            float fx = dir >= 0 ? -1f : 1f;
            pg.AddComponent<FxFlash>().Setup(ps, pc, new Vector2(h * 0.55f * fx, h * 0.7f), new Vector2(h * 1.05f * fx, h), life * 1.7f);
        }

        /// <summary>
        /// Vệt đâm thẳng (giáo đâm, xích quất) - chỉ vệt sáng mảnh phóng dọc theo hướng đòn, không chồng ảnh trăng khuyết
        /// (trăng khuyết làm mọi đòn trông như quét ngang). origin = gốc đòn (vai / tay), length = tầm thật của vũ khí.
        /// </summary>
        public static void Stab(Vector3 origin, int dir, float angle, float length, float thick, Color c, float life)
        {
            float a = (dir >= 0 ? angle : 180f - angle) * Mathf.Deg2Rad;
            Vector3 v = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            var go = new GameObject("StabFx");
            go.transform.position = origin + v * length * 0.55f;
            go.transform.rotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Vfx.Streak;
            sr.color = c;
            sr.sortingOrder = 32;
            // phóng dài ra rất nhanh theo hướng đâm rồi mảnh dần
            go.AddComponent<FxFlash>().Setup(sr, c, new Vector2(length * 0.35f, thick * 2.6f), new Vector2(length * 1.1f, thick * 0.5f), life * 1.4f);
            Flash(origin + v * length, 0.32f + thick, new Color(c.r, c.g, c.b, 0.9f), life);      // loé ở mũi
        }

        public static void Flash(Vector3 pos, float size, Color c, float life)
        {
            var go = new GameObject("FlashFx");
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Vfx.Dot;
            sr.color = c;
            sr.sortingOrder = 33;
            go.AddComponent<FxFlash>().Setup(sr, c, new Vector2(size * 0.5f, size * 0.5f), new Vector2(size * 1.5f, size * 1.5f), life);
        }

        public static void HitStop(float seconds)
        {
            if (seconds <= 0f) return;
            if (runner == null)
            {
                var go = new GameObject("HitStop");
                runner = go.AddComponent<HitStopRunner>();
            }
            runner.Begin(seconds);
        }
    }

    /// <summary>Sprite nháy sáng: co giãn từ A đến B và mờ dần, chạy theo thời gian thật (không bị khựng khi hit-stop).</summary>
    public class FxFlash : MonoBehaviour
    {
        SpriteRenderer sr;
        Color col;
        Vector2 from, to;
        float life, age;

        public void Setup(SpriteRenderer r, Color c, Vector2 a, Vector2 b, float seconds)
        {
            sr = r; col = c; from = a; to = b; life = Mathf.Max(0.04f, seconds);
            transform.localScale = new Vector3(a.x, a.y, 1f);
        }

        void Update()
        {
            if (Time.timeScale <= 0f) return;
            age += HitStopRunner.Frozen ? Time.unscaledDeltaTime : Time.deltaTime;
            float t = age / life;
            if (t >= 1f) { Destroy(gameObject); return; }
            float e = 1f - (1f - t) * (1f - t);
            transform.localScale = new Vector3(Mathf.Lerp(from.x, to.x, e), Mathf.Lerp(from.y, to.y, e), 1f);
            Color c = col;
            c.a = col.a * (1f - t * t);
            sr.color = c;
        }
    }

    public class HitStopRunner : MonoBehaviour
    {
        const float Slow = 0.05f;
        public static bool Frozen;
        bool active;
        float endReal;

        public void Begin(float seconds)
        {
            if (!active)
            {
                if (Time.timeScale < 0.5f) return;
                active = true; Frozen = true;
                Time.timeScale = Slow;
            }
            endReal = Mathf.Max(endReal, Time.unscaledTime + seconds);
        }

        void Update()
        {
            if (active && Time.unscaledTime >= endReal) Stop();
        }

        void Stop()
        {
            active = false; Frozen = false;
            if (Mathf.Approximately(Time.timeScale, Slow)) Time.timeScale = GameSettings.Pace;
        }

        void OnDestroy() { if (active) Stop(); }
    }
}
