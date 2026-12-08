using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ShadowWarrior
{
    /// <summary>Hàm easing dùng chung. Mọi animation UI dùng thời gian thật (unscaled) nên vẫn chạy khi Pause.</summary>
    public static class Ease
    {
        public static float OutCubic(float k) { k = Mathf.Clamp01(k); return 1f - (1f - k) * (1f - k) * (1f - k); }

        public static float OutBounce(float k)
        {
            k = Mathf.Clamp01(k);
            const float n1 = 7.5625f, d1 = 2.75f;
            if (k < 1f / d1) return n1 * k * k;
            if (k < 2f / d1) { k -= 1.5f / d1; return n1 * k * k + 0.75f; }
            if (k < 2.5f / d1) { k -= 2.25f / d1; return n1 * k * k + 0.9375f; }
            k -= 2.625f / d1;
            return n1 * k * k + 0.984375f;
        }
    }

    /// <summary>Nút: phóng to khi rê chuột, nhún khi bấm; tuỳ chọn "thở" hoặc xoay khi rê chuột.</summary>
    public class ButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public float hoverScale = 1.06f;
        public float pressScale = 0.94f;
        public float hoverRotate = 0f;
        public bool breathe;

        Button button;
        bool hover, down;
        float scale = 1f, rot;

        void Awake() { button = GetComponent<Button>(); }

        void OnEnable()
        {
            hover = false; down = false; scale = 1f; rot = 0f;
            transform.localScale = Vector3.one;
        }

        void Update()
        {
            bool active = button == null || button.interactable;
            float target = 1f;
            if (active)
            {
                if (down) target = pressScale;
                else if (hover) target = hoverScale;
                else if (breathe) target = 1f + 0.03f * Mathf.Sin(Time.unscaledTime * 2.2f);
            }
            float targetRot = (hoverRotate != 0f && active && hover) ? hoverRotate : 0f;
            if (!breathe && scale == target && rot == targetRot) return;   // đứng yên thì không đụng Transform

            float k = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);
            scale = Mathf.Lerp(scale, target, k);
            if (!breathe && Mathf.Abs(scale - target) < 0.0005f) scale = target;
            transform.localScale = Vector3.one * scale;
            if (hoverRotate != 0f)
            {
                rot = Mathf.Lerp(rot, targetRot, k);
                if (Mathf.Abs(rot - targetRot) < 0.05f) rot = targetRot;
                transform.localEulerAngles = new Vector3(0f, 0f, rot);
            }
        }

        public void OnPointerEnter(PointerEventData e) { hover = true; }
        public void OnPointerExit(PointerEventData e) { hover = false; down = false; }
        public void OnPointerDown(PointerEventData e) { down = true; }
        public void OnPointerUp(PointerEventData e) { down = false; }
    }

    /// <summary>Bảng hiện ra: phóng 90% lên 100% + mờ dần vào; đóng thì ngược lại.</summary>
    public class PanelPop : MonoBehaviour
    {
        public Transform target;
        const float Duration = 0.18f;
        CanvasGroup group;
        float t;
        bool closing;

        public bool IsClosing { get { return closing; } }

        void Awake() { group = GetComponent<CanvasGroup>(); }

        void OnEnable() { Open(); }

        public void Open()
        {
            closing = false;
            t = 0f;
            Apply(0f);
        }

        public void Close()
        {
            if (!gameObject.activeSelf || closing) return;
            closing = true;
            t = 0f;
        }

        void Update()
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / Duration);
            Apply(Ease.OutCubic(closing ? 1f - k : k));
            if (closing && k >= 1f)
            {
                closing = false;
                gameObject.SetActive(false);
            }
        }

        void Apply(float e)
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            if (group != null) group.alpha = e;
            if (target != null) target.localScale = Vector3.one * (0.9f + 0.1f * e);
        }
    }

    /// <summary>Rơi từ trên xuống và nảy (chữ Victory/Defeat).</summary>
    public class DropIn : MonoBehaviour
    {
        public float duration = 0.8f;
        public float height = 260f;
        RectTransform rt;
        Vector2 basePos;
        bool captured;
        float t;

        void OnEnable()
        {
            if (rt == null) rt = GetComponent<RectTransform>();
            if (!captured) { basePos = rt.anchoredPosition; captured = true; }
            t = 0f;
            Apply();
        }

        void Update()
        {
            if (t >= duration) return;
            t += Time.unscaledDeltaTime;
            Apply();
        }

        void Apply()
        {
            float b = Ease.OutBounce(t / duration);
            rt.anchoredPosition = basePos + new Vector2(0f, height * (1f - b));
        }
    }

    /// <summary>Số chạy đếm tăng/giảm dần tới giá trị mới.</summary>
    public class CountUp : MonoBehaviour
    {
        Text text;
        string prefix = "";
        float shown, rate;
        int target;
        bool init;

        public void Set(string textPrefix, int value, float duration, bool instant)
        {
            if (text == null) text = GetComponent<Text>();
            prefix = textPrefix;
            if (instant || duration <= 0f || !init) shown = value;
            else rate = Mathf.Abs(value - shown) / duration;
            init = true;
            target = value;
            Render();
        }

        void Update()
        {
            if (!init || Mathf.Approximately(shown, target)) return;
            shown = Mathf.MoveTowards(shown, target, rate * Time.unscaledDeltaTime);
            Render();
        }

        void Render()
        {
            if (text != null) text.text = prefix + UIKit.Gold(Mathf.RoundToInt(shown));
        }
    }

    /// <summary>Thanh chạy mượt tới giá trị mới; SetWrap: chạy tới đầy, về 0 rồi chạy tới giá trị (khi lên cấp).</summary>
    public class SmoothBar : MonoBehaviour
    {
        public RectTransform fill;
        public float speed = 1.5f;     // đơn vị tỉ lệ / giây
        float current, target, pending;
        bool wrapping;

        public void Set(float ratio, bool instant)
        {
            target = Mathf.Clamp01(ratio);
            wrapping = false;
            if (instant) current = target;
            UIKit.SetBar(fill, current);
        }

        public void SetWrap(float ratio)
        {
            pending = Mathf.Clamp01(ratio);
            target = 1f;
            wrapping = true;
        }

        void Update()
        {
            if (Mathf.Approximately(current, target) && !wrapping) return;
            current = Mathf.MoveTowards(current, target, speed * Time.unscaledDeltaTime);
            if (wrapping && Mathf.Approximately(current, 1f))
            {
                current = 0f;
                target = pending;
                wrapping = false;
            }
            UIKit.SetBar(fill, current);
        }
    }

    /// <summary>Thanh máu: phần đỏ giảm ngay, vệt trễ phía sau trôi xuống từ từ.</summary>
    public class TrailBar : MonoBehaviour
    {
        public RectTransform main;
        public RectTransform trail;
        float target, trailValue, holdUntil;
        bool init;

        public void Set(float ratio)
        {
            ratio = Mathf.Clamp01(ratio);
            if (!init) { init = true; trailValue = ratio; target = ratio; UIKit.SetBar(main, ratio); UIKit.SetBar(trail, ratio); return; }
            if (ratio < target) holdUntil = Time.unscaledTime + 0.35f;
            target = ratio;
            UIKit.SetBar(main, target);
            if (target > trailValue) { trailValue = target; UIKit.SetBar(trail, trailValue); }
        }

        void Update()
        {
            if (!init || trailValue <= target) return;
            if (Time.unscaledTime >= holdUntil)
                trailValue = Mathf.MoveTowards(trailValue, target, 0.9f * Time.unscaledDeltaTime);
            UIKit.SetBar(trail, trailValue);
        }
    }

    /// <summary>Phóng to rồi thu về 1 (chữ Wave, BOSS).</summary>
    public class PopScale : MonoBehaviour
    {
        public float duration = 0.35f;
        float from = 1f, t = 1f;

        public void Play(float fromScale)
        {
            from = fromScale;
            t = 0f;
            transform.localScale = Vector3.one * from;
        }

        void Update()
        {
            if (t >= duration) return;
            t += Time.unscaledDeltaTime;
            transform.localScale = Vector3.one * Mathf.Lerp(from, 1f, Ease.OutCubic(t / duration));
        }
    }

    /// <summary>Rung ngang một thanh UI (icon phép khi thiếu Mana).</summary>
    public class UIShake : MonoBehaviour
    {
        RectTransform rt;
        Vector2 basePos;
        bool captured;
        float t = 1f, dur = 0.25f, mag = 10f;

        public void Play(float duration, float magnitude)
        {
            if (rt == null) rt = GetComponent<RectTransform>();
            if (!captured) { basePos = rt.anchoredPosition; captured = true; }
            dur = Mathf.Max(0.01f, duration);
            mag = magnitude;
            t = 0f;
        }

        void Update()
        {
            if (!captured) return;
            if (t >= dur) { rt.anchoredPosition = basePos; return; }
            t += Time.unscaledDeltaTime;
            rt.anchoredPosition = basePos + new Vector2(Mathf.Sin(t * 70f) * mag * (1f - Mathf.Clamp01(t / dur)), 0f);
        }
    }

    /// <summary>Thông báo Wave boss: thanh cảnh báo kéo ra giữa màn hình + viền đỏ nhấp nháy. Dùng thời gian game (dừng khi Pause).</summary>
    public class BossWarning : MonoBehaviour
    {
        public RectTransform bar;
        public Image[] edges;
        public Text label;
        float duration = 2f, t;

        public void Play(float seconds)
        {
            duration = Mathf.Max(0.8f, seconds);
            t = 0f;
            gameObject.SetActive(true);
            Apply();
        }

        void Update()
        {
            t += Time.deltaTime;
            if (t >= duration) { gameObject.SetActive(false); return; }
            Apply();
        }

        void Apply()
        {
            float open = Ease.OutCubic(t / 0.25f);                       // kéo ra
            float close = Ease.OutCubic((duration - t) / 0.25f);         // thu lại ở cuối
            float k = Mathf.Min(open, close);
            if (bar != null) bar.localScale = new Vector3(1f, k, 1f);
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 12f);
            for (int i = 0; i < edges.Length; i++)
            {
                Color c = edges[i].color;
                c.a = (0.15f + 0.35f * pulse) * k;
                edges[i].color = c;
            }
            if (label != null)
            {
                float s = 1f + 0.06f * Mathf.Sin(t * 10f);
                label.transform.localScale = Vector3.one * s;
            }
        }
    }
}
