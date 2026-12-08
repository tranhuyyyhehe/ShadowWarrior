using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>
    /// Đỉnh đầu NHÌN THẤY của đấu sĩ. `height` (2.0) là khung va chạm; ô sprite sheet có khoảng trống trên đầu,
    /// đo trên ảnh chụp thì đầu thật chỉ ở ~0.75 x height. Dấu "!", dấu nguyên tố... trước đây đặt theo height nên treo cao gần chạm thanh máu.
    /// </summary>
    public static class BodyBounds
    {
        public const float VisibleHead = 0.75f;
        public static float HeadY(EnemyController e)
        {
            if (e == null) return 0f;
            return e.IsDown ? 0.55f : e.height * VisibleHead;      // nằm đất: chỉ còn ngang hông
        }
    }

    /// <summary>
    /// Báo hiệu đòn đánh của quái: dấu "!" trên đầu (hình khác nhau theo loại đòn, không chỉ phụ thuộc màu),
    /// nhấp nháy ngày càng nhanh, tia ngắm cho cung thủ, âm báo. Tự huỷ khi đòn trúng hoặc bị huỷ.
    /// Chỉ hiện với CHIÊU của boss; đòn thường của quái (và của boss) không báo trước, chỉ còn động tác vung tay.
    /// </summary>
    public class AttackTelegraph : MonoBehaviour
    {
        static bool ShowIcons { get { return GameSettings.WarningMode != 2; } }
        static bool ShowZones { get { return GameSettings.WarningMode != 1; } }
        static bool ColorBlind { get { return GameSettings.ColorBlind; } }

        static Sprite circleMark, diamondMark;

        HitFlash flash;
        float height;
        SpriteRenderer marker, aim;
        float startTime, duration, nextPulse;
        bool ranged, active, visible;
        float dir = 1f;
        Color tint;

        public void Setup(float enemyHeight, HitFlash hitFlash)
        {
            height = enemyHeight;
            flash = hitFlash;
        }

        float markY = -1f;
        EnemyController owner;

        // trạng thái công khai (HUD, bot chơi thử đọc được đúng thứ người chơi nhìn thấy)
        public bool IsActive { get { return active && Time.time - startTime < duration; } }
        public float TimeLeft { get { return IsActive ? duration - (Time.time - startTime) : 0f; } }
        public bool IsRanged { get { return ranged; } }
        public AttackHeight Height { get; private set; }

        /// <summary>Báo hiệu kèm độ cao đòn: Low = dấu ở chân (đỏ cam, phải ngồi đỡ / nhảy), High = dấu tím (ngồi né được).</summary>
        public void Begin(float seconds, AttackHeight h, float facing, bool show)
        {
            Begin(seconds, false, facing, show);
            Height = h;
            if (h == AttackHeight.Mid) return;
            tint = h == AttackHeight.Low ? (ColorBlind ? new Color(1f, 0.55f, 0.1f, 1f) : new Color(1f, 0.32f, 0.2f, 1f))
                                         : new Color(0.78f, 0.5f, 1f, 1f);
            markY = height + 0.75f;      // luôn trên đầu, không che người; đòn thấp có thêm vệt đỏ dưới đất
            if (marker != null)
            {
                marker.color = tint;
                marker.sprite = h == AttackHeight.Low ? Diamond() : Circle();
            }
        }

        /// <summary>show = false: chỉ ghi trạng thái cho bot chơi thử, không hiện dấu "!", không nháy màu, không tia ngắm, không âm báo.</summary>
        public void Begin(float seconds, bool isRanged, float facing, bool show)
        {
            Cancel();
            visible = show;
            markY = -1f;
            Height = AttackHeight.Mid;
            active = true;
            duration = Mathf.Max(0.15f, seconds);
            ranged = isRanged;
            dir = facing;
            startTime = Time.time;
            nextPulse = Time.time;

            // vàng = đòn đỡ được, xanh dương/cam = đòn tầm xa (chế độ mù màu đổi sang xanh dương và cam)
            tint = ranged ? (ColorBlind ? new Color(1f, 0.6f, 0.1f, 1f) : new Color(0.35f, 0.75f, 1f, 1f))
                          : new Color(1f, 0.85f, 0.2f, 1f);

            if (!show) return;
            if (ShowIcons)
            {
                var go = new GameObject("TelegraphMark");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, height + 0.85f, 0f);
                marker = go.AddComponent<SpriteRenderer>();
                marker.sprite = ranged ? Diamond() : Circle();
                marker.color = tint;
                marker.sortingOrder = 60;
            }

            if (ranged && ShowZones)
            {
                var go = new GameObject("TelegraphAim");
                go.transform.position = transform.position + new Vector3(dir * 0.6f, height * 0.6f, 0f);
                aim = go.AddComponent<SpriteRenderer>();
                aim.sprite = Vfx.Streak;
                aim.color = new Color(tint.r, tint.g, tint.b, 0f);
                aim.sortingOrder = 55;
                go.transform.localScale = new Vector3(6f, 0.12f, 1f);
                go.transform.position += new Vector3(dir * 3f, 0f, 0f);
            }

            Sfx.Play(ranged ? "windup_ranged" : "windup", 0.7f);
        }

        public void Cancel()
        {
            active = false;
            if (marker != null) Destroy(marker.gameObject);
            if (aim != null) Destroy(aim.gameObject);
            marker = null;
            aim = null;
        }

        void Update()
        {
            if (!active) return;
            float t = (Time.time - startTime) / duration;
            if (t >= 1f) { Cancel(); return; }

            // nhấp nháy nhanh dần
            if (visible && flash != null && Time.time >= nextPulse)
            {
                flash.PlayColor(new Color(tint.r, tint.g, tint.b, 0.55f), 0.1f);
                nextPulse = Time.time + Mathf.Lerp(0.18f, 0.06f, t);
            }

            if (marker != null)
            {
                float pop = t < 0.2f ? Mathf.Lerp(0.5f, 1.15f, t / 0.2f) : 1f + 0.08f * Mathf.Sin(Time.time * 30f);
                marker.transform.localScale = Vector3.one * pop * 0.5f;
                // đặt ngay trên đỉnh đầu thật của hình
                if (owner == null) owner = GetComponent<EnemyController>();
                float ly = (owner != null ? BodyBounds.HeadY(owner) : height * BodyBounds.VisibleHead) + 0.5f;
                marker.transform.localPosition = new Vector3(0f, ly + 0.05f * Mathf.Sin(Time.time * 14f), 0f);
                Vector3 s = marker.transform.localScale;
                // đứng yên theo hướng thế giới, không bị lật theo visual
                marker.transform.localScale = new Vector3(Mathf.Abs(s.x), s.y, s.z);
            }

            if (aim != null)
            {
                aim.transform.position = transform.position + new Vector3(dir * 3.6f, height * 0.6f, 0f);
                aim.color = new Color(tint.r, tint.g, tint.b, Mathf.Lerp(0.1f, 0.85f, t));
            }
        }

        void OnDestroy()
        {
            if (aim != null) Destroy(aim.gameObject);
        }

        static Sprite Circle()
        {
            if (circleMark == null) circleMark = MakeMark(false);
            return circleMark;
        }

        static Sprite Diamond()
        {
            if (diamondMark == null) diamondMark = MakeMark(true);
            return diamondMark;
        }

        static Sprite MakeMark(bool diamond)
        {
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color[n * n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float x = (i + 0.5f) / n * 2f - 1f;
                    float y = (j + 0.5f) / n * 2f - 1f;
                    float d = diamond ? (Mathf.Abs(x) + Mathf.Abs(y)) / 0.95f : Mathf.Sqrt(x * x + y * y) / 0.92f;
                    float shape = Mathf.Clamp01((1f - d) * 14f);
                    float ink = 0f;
                    if (Mathf.Abs(x) < 0.12f && y > -0.12f && y < 0.55f) ink = 1f;
                    float dd = Mathf.Sqrt(x * x + (y + 0.42f) * (y + 0.42f));
                    if (dd < 0.14f) ink = 1f;
                    float rim = Mathf.Clamp01(1f - Mathf.Abs(d - 0.93f) * 14f);
                    Color c = Color.Lerp(Color.white, new Color(0.08f, 0.05f, 0.1f, 1f), ink);
                    c = Color.Lerp(c, new Color(0.08f, 0.05f, 0.1f, 1f), rim * 0.8f);
                    c.a = shape;
                    px[j * n + i] = c;
                }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 45f);
        }
    }
}
