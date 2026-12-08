using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>
    /// Viền sáng mỏng quanh bóng đen (Player: xanh lơ sáng, quái: đỏ cam) để bóng tách khỏi nền.
    /// Vẽ 8 bản sao phẳng của sprite lệch nhẹ phía sau sprite chính, dùng material SpriteFlash.
    /// </summary>
    public class RimLight : MonoBehaviour
    {
        public bool isPlayer;
        public float thickness = 0.045f;
        public SpriteRenderer mainRenderer;     // dùng khi nhân vật không có HitFlash (Home)
        public Material rimMaterial;

        SpriteRenderer main;
        HitFlash flash;
        readonly SpriteRenderer[] rims = new SpriteRenderer[8];
        Color color;

        static readonly Vector2[] Dirs =
        {
            new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1),
            new Vector2(0.7f, 0.7f), new Vector2(-0.7f, 0.7f), new Vector2(0.7f, -0.7f), new Vector2(-0.7f, -0.7f)
        };

        void Start()
        {
            flash = GetComponent<HitFlash>();
            main = flash != null ? flash.main : mainRenderer;
            Material mat = flash != null && flash.flash != null ? flash.flash.sharedMaterial : rimMaterial;
            if (main == null || mat == null) { enabled = false; return; }
            color = isPlayer ? new Color(0.55f, 0.92f, 1f, 0.95f) : new Color(1f, 0.42f, 0.3f, 0.9f);
            if (GameSettings.ColorBlind) color = isPlayer ? new Color(0.45f, 0.85f, 1f, 0.95f) : new Color(1f, 0.75f, 0.2f, 0.95f);
            for (int i = 0; i < rims.Length; i++)
            {
                var go = new GameObject("Rim" + i);
                go.layer = main.gameObject.layer;
                go.transform.SetParent(main.transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sharedMaterial = mat;
                sr.sortingOrder = main.sortingOrder - 1;
                sr.color = color;
                rims[i] = sr;
            }
        }

        void LateUpdate()
        {
            if (main == null) return;
            // Bù theo scale của Visual để độ dày viền luôn cố định theo đơn vị thế giới
            Vector3 ls = main.transform.lossyScale;
            float sx = Mathf.Max(0.001f, Mathf.Abs(ls.x)), sy = Mathf.Max(0.001f, Mathf.Abs(ls.y));
            for (int i = 0; i < rims.Length; i++)
            {
                SpriteRenderer r = rims[i];
                if (r == null) continue;
                r.sprite = main.sprite;
                r.flipX = main.flipX;
                r.enabled = main.enabled;
                r.transform.localPosition = new Vector3(Dirs[i].x * thickness / sx, Dirs[i].y * thickness / sy, 0f);
                Color c = color;
                c.a = color.a * main.color.a;
                r.color = c;
            }
        }
    }
}
