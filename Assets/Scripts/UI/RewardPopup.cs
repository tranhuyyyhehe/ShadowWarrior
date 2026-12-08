using UnityEngine;
using UnityEngine.UI;

namespace ShadowWarrior
{
    /// <summary>Chữ nổi bay lên tại chỗ quái chết: "+Gold +EXP".</summary>
    public class RewardPopup : MonoBehaviour
    {
        Text label;
        RectTransform rt;
        float t;
        Vector2 start;

        public static void Spawn(Transform canvasRoot, Camera cam, Vector3 world, string text, Color color)
        {
            if (canvasRoot == null || cam == null) return;
            Vector3 vp = cam.WorldToViewportPoint(world + new Vector3(0f, 1.2f, 0f));
            vp.x = Mathf.Clamp(vp.x, 0.05f, 0.95f); vp.y = Mathf.Clamp(vp.y, 0.1f, 0.9f);
            Text l = UIKit.LabelAt(canvasRoot, text, 30, TextAnchor.MiddleCenter, color, new Vector2(vp.x, vp.y), Vector2.zero, new Vector2(320f, 40f));
            l.raycastTarget = false;
            var p = l.gameObject.AddComponent<RewardPopup>();
            p.label = l; p.rt = l.rectTransform; p.start = p.rt.anchoredPosition;
        }

        void Update()
        {
            t += Time.deltaTime;
            float k = t / 0.9f;
            rt.anchoredPosition = start + new Vector2(0f, 70f * k);
            Color c = label.color; c.a = 1f - Mathf.Clamp01((k - 0.5f) * 2f); label.color = c;
            if (k >= 1f) Destroy(gameObject);
        }
    }
}
