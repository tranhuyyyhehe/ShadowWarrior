using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>
    /// Thanh máu nhỏ trên đầu quái (không xoay theo hướng mặt), cùng kiểu thanh máu HUD:
    /// viền vàng mảnh, nền tối, máu đỏ có dải sáng phía trên, vệt máu vừa mất (màu kem) tụt chậm phía sau.
    /// </summary>
    public class WorldHealthBar : MonoBehaviour
    {
        const float H = 0.13f;
        static readonly Color Gold = new Color(0.86f, 0.66f, 0.32f, 1f), Back = new Color(0.07f, 0.03f, 0.04f, 0.95f);
        static readonly Color Trail = new Color(1f, 0.86f, 0.62f, 1f), Shine = new Color(1f, 0.62f, 0.5f, 0.55f);
        Transform fill, shine, trail;
        float width, y, ratio = 1f, trailRatio = 1f, trailHold;
        readonly System.Collections.Generic.List<GameObject> parts = new System.Collections.Generic.List<GameObject>();

        Transform Part(string name, Color c, int order, float w, float h, float yy)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, yy, 0f);
            go.transform.localScale = new Vector3(w, h, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PlaceholderSprites.Square;
            sr.color = c;
            sr.sortingOrder = order;
            parts.Add(go);
            return go.transform;
        }

        public void Setup(float barWidth, float yOffset)
        {
            width = barWidth; y = yOffset;
            Part("HPBorder", Gold, 49, width + 0.09f, H + 0.09f, y);
            Part("HPBack", Back, 50, width + 0.03f, H + 0.03f, y);
            trail = Part("HPTrail", Trail, 51, width, H, y);
            fill = Part("HPFill", Palette.HP, 52, width, H, y);
            shine = Part("HPShine", Shine, 53, width, H * 0.32f, y + H * 0.3f);
            SetRatio(1f);
            Place(trail, 1f, H, y);
        }

        /// <summary>Ẩn/hiện riêng thanh máu (KHÔNG tắt GameObject vì component nằm ngay trên quái).</summary>
        public void SetVisible(bool v)
        {
            for (int i = 0; i < parts.Count; i++) if (parts[i] != null) parts[i].SetActive(v);
        }

        void Place(Transform t, float r, float h, float yy)
        {
            if (t == null) return;
            t.localScale = new Vector3(width * r, h, 1f);
            t.localPosition = new Vector3(-width * 0.5f + width * r * 0.5f, yy, 0f);
        }

        public void SetRatio(float r)
        {
            if (fill == null) return;
            r = Mathf.Clamp01(r);
            if (r < ratio) trailHold = 0.35f;          // vừa mất máu: vệt kem đứng yên một chút rồi mới tụt
            ratio = r;
            if (trailRatio < ratio) trailRatio = ratio;
            Place(fill, ratio, H, y);
            Place(shine, ratio, H * 0.32f, y + H * 0.3f);
        }

        void Update()
        {
            if (trail == null || trailRatio <= ratio) return;
            if (trailHold > 0f) { trailHold -= Time.deltaTime; return; }
            trailRatio = Mathf.MoveTowards(trailRatio, ratio, Time.deltaTime * 0.9f);
            Place(trail, trailRatio, H, y);
        }
    }
}
