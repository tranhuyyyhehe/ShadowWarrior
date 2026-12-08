using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>
    /// Nháy màu phẳng lên hình khi bị đánh (qua shader SpriteFlash, vì hình là bóng đen nên không tô màu thường được).
    /// Cú trúng đòn (Play) = loé trắng 2-4 khung hình rồi sắc đỏ tắt nhanh theo t² - bóng đen đọc lại được ngay
    /// </summary>
    public class HitFlash : MonoBehaviour
    {
        public SpriteRenderer main;
        public SpriteRenderer flash;
        public Color color = new Color(1f, 0.25f, 0.2f, 0.85f);

        static readonly Color Hot = new Color(1f, 0.97f, 0.92f, 1f);
        float flashEnd, duration = 0.2f;
        bool impact;
        Color current;
        Color baseTint = new Color(0, 0, 0, 0);
        public Color BaseTint { get { return baseTint; } }
        public Color HitColor { get { return current; } }
        public float HitAlpha { get; private set; }
        /// <summary>Độ loé trắng lúc trúng đòn (0..1), FighterRig dùng để làm sáng thân + viền.</summary>
        public float Impact { get; private set; }

        /// <summary>Màu phủ cố định (Elite, loại quái, boss).</summary>
        public void SetTint(Color c) { baseTint = c; }

        public void Play(float seconds)
        {
            PlayColor(color, seconds);
            impact = true;
            flashEnd = Time.unscaledTime + duration;      // cú trúng đòn tính theo thời gian thật: khựng hình (hit-stop) không giữ thân trắng / đỏ lâu
        }

        public void PlayColor(Color c, float seconds)
        {
            current = c;
            duration = Mathf.Max(0.01f, seconds);
            flashEnd = Time.time + duration;
            impact = false;
        }

        void LateUpdate()
        {
            if (flash == null || main == null) return;
            flash.sprite = main.sprite;
            float now = impact ? Time.unscaledTime : Time.time;
            float t = now < flashEnd ? (flashEnd - now) / duration : 0f;
            Color c = current;
            if (impact && t > 0f)
            {
                Impact = Mathf.Clamp01((t - 0.75f) / 0.25f);                 // 25% đầu (~0.05 s): trắng
                HitAlpha = current.a * t * t * 0.5f;                           // sau đó đỏ nhạt, tắt nhanh
                c = Color.Lerp(new Color(current.r, current.g, current.b, HitAlpha), new Color(Hot.r, Hot.g, Hot.b, 0.8f), Impact);
            }
            else
            {
                Impact = 0f;
                HitAlpha = current.a * t;
                c.a = current.a * t;
            }
            if (baseTint.a > 0f && c.a < baseTint.a) c = Color.Lerp(baseTint, c, c.a > 0f ? Mathf.Clamp01(c.a / Mathf.Max(0.01f, c.a + baseTint.a)) : 0f);
            if (baseTint.a > 0f && t <= 0f) c = baseTint;
            flash.color = c;
        }
    }
}
