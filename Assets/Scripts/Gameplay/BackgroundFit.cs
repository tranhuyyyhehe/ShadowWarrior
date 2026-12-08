using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>Phủ vừa khít khung camera (chiều cao khớp, camera khoá 16:9).</summary>
    public class BackgroundFit : MonoBehaviour
    {
        void Start()
        {
            var cam = Camera.main;
            var sr = GetComponent<SpriteRenderer>();
            if (cam == null || sr == null || sr.sprite == null)
            {
                Debug.LogWarning("[ShadowWarrior] BackgroundFit: thiếu camera hoặc sprite nền.");
                return;
            }
            Vector2 size = sr.sprite.bounds.size;
            float viewH = 2f * cam.orthographicSize;
            float viewW = viewH * (16f / 9f);
            float s = Mathf.Max(viewH / size.y, viewW / size.x);
            transform.localScale = new Vector3(s, s, 1f);
            transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
        }

        /// <summary>Nạp nền riêng của chương (Resources/Backgrounds/chapter_N.png); thiếu file thì giữ nền hiện có.</summary>
        public void SetChapter(int chapter)
        {
            var sr = GetComponent<SpriteRenderer>();
            if (sr == null) return;
            // bản "_play" (Tools/Backgrounds/bake_play.ps1): nền đã làm mềm + tối dải HUD để nhân vật và thanh máu dễ nhìn; thiếu thì dùng ảnh gốc
            int ch = Mathf.Clamp(chapter, 1, 5);
            Texture2D tex = Resources.Load<Texture2D>("Backgrounds/chapter_" + ch + "_play");
            if (tex == null) tex = Resources.Load<Texture2D>("Backgrounds/chapter_" + ch);
            if (tex == null) return;
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            sr.color = Color.white;
            Fit();
        }

        public void Refit() { Fit(); }

        void Fit()
        {
            var cam = Camera.main;
            var sr = GetComponent<SpriteRenderer>();
            if (cam == null || sr == null || sr.sprite == null) return;
            Vector2 size = sr.sprite.bounds.size;
            float viewH = 2f * cam.orthographicSize;
            float viewW = viewH * (16f / 9f);
            float s = Mathf.Max(viewH / size.y, viewW / size.x);
            transform.localScale = new Vector3(s, s, 1f);
            transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
        }
    }
}
