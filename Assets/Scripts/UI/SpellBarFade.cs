using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>Dãy ô phép mờ nhẹ (78%) khi có nhân vật đứng phía sau: vẫn đọc rõ icon / hồi chiêu, chỉ hơi thấy người phía sau.</summary>
    public class SpellBarFade : MonoBehaviour
    {
        RectTransform bar;
        PlayerController player;
        CanvasGroup group;
        Camera cam;
        Canvas canvas;
        readonly Vector3[] corners = new Vector3[4];

        public void Init(RectTransform r, PlayerController p, WaveManager w)
        {
            bar = r;
            player = p;
            group = r.gameObject.AddComponent<CanvasGroup>();
            canvas = r.GetComponentInParent<Canvas>();
        }

        void LateUpdate()
        {
            if (bar == null || group == null) return;
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            bar.GetWorldCorners(corners);
            Camera uiCam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            Vector2 a = RectTransformUtility.WorldToScreenPoint(uiCam, corners[0]);
            Vector2 b = RectTransformUtility.WorldToScreenPoint(uiCam, corners[2]);
            Rect r = Rect.MinMaxRect(a.x, a.y, b.x, b.y);
            bool behind = false;
            if (player != null && !player.IsDead) behind = Overlaps(r, player.transform.position, 1f, 2f);
            for (int i = 0; i < EnemyController.All.Count && !behind; i++)
            {
                EnemyController e = EnemyController.All[i];
                if (e != null && !e.Dying && !e.IsHidden) behind = Overlaps(r, e.transform.position, e.width, e.height);
            }
            group.alpha = Mathf.MoveTowards(group.alpha, behind ? 0.78f : 1f, Time.unscaledDeltaTime * 4f);
        }

        bool Overlaps(Rect r, Vector3 feet, float w, float h)
        {
            Vector2 p0 = cam.WorldToScreenPoint(feet + new Vector3(-w * 0.5f, 0f, 0f));
            Vector2 p1 = cam.WorldToScreenPoint(feet + new Vector3(w * 0.5f, h, 0f));
            return r.Overlaps(Rect.MinMaxRect(Mathf.Min(p0.x, p1.x), Mathf.Min(p0.y, p1.y), Mathf.Max(p0.x, p1.x), Mathf.Max(p0.y, p1.y)));
        }
    }
}
