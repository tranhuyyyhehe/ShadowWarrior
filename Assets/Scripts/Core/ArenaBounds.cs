using UnityEngine;

namespace ShadowWarrior
{
    public static class ArenaBounds
    {
        const float GroundDrop = 0.085f;   // hạ nhân vật xuống dải đất của nền để không bị lơ lửng

        /// <summary>Hệ số thu gần camera trong lúc đánh nhau: nhân vật chiếm nhiều màn hình hơn (kiểu Shadow Fight 2).</summary>
        public const float Zoom = 0.72f;

        public static float Ortho(GameConfig c) { return c.cameraOrthoSize * Zoom; }

        public static float GroundY(GameConfig c)
        {
            float o = Ortho(c);
            return -o + 2f * o * (c.groundHeightFraction - GroundDrop);
        }

        static bool frozen;
        static float frozenLeft, frozenRight;

        /// <summary>Giữ nguyên biên sân (dùng khi camera tạm thu gần lúc K.O.).</summary>
        public static void Freeze(float left, float right) { frozen = true; frozenLeft = left; frozenRight = right; }
        public static void Unfreeze() { frozen = false; }

        // biên gốc của trận (DuelCamera thu gần / dời khung không làm sân hẹp lại)
        static bool based;
        static float baseLeft, baseRight;
        public static void SetBase(float left, float right) { based = true; baseLeft = left; baseRight = right; }
        public static void ClearBase() { based = false; }

        public static float Left(Camera cam) { return frozen ? frozenLeft : (based ? baseLeft : cam.transform.position.x - cam.orthographicSize * cam.aspect); }
        public static float Right(Camera cam) { return frozen ? frozenRight : (based ? baseRight : cam.transform.position.x + cam.orthographicSize * cam.aspect); }
    }

    /// <summary>Bóng mềm dưới chân để nhân vật/quái chạm đất.</summary>
    public class GroundShadow : UnityEngine.MonoBehaviour
    {
        static UnityEngine.Sprite sprite;

        static UnityEngine.Sprite Blob()
        {
            if (sprite != null) return sprite;
            const int W = 64, H = 32;
            var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGBA32, false);
            tex.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = (x + 0.5f) / W * 2f - 1f, dy = (y + 0.5f) / H * 2f - 1f;
                    float d = UnityEngine.Mathf.Sqrt(dx * dx + dy * dy);
                    float a = UnityEngine.Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new UnityEngine.Color(0f, 0f, 0f, a * a * (3f - 2f * a)));
                }
            tex.Apply();
            sprite = UnityEngine.Sprite.Create(tex, new UnityEngine.Rect(0, 0, W, H), new UnityEngine.Vector2(0.5f, 0.5f), 32f);
            return sprite;
        }

        public static void Attach(UnityEngine.GameObject go, float width)
        {
            if (go == null || go.transform.Find("GroundShadow") != null) return;
            var child = new UnityEngine.GameObject("GroundShadow");
            child.transform.SetParent(go.transform, false);
            child.transform.localPosition = new UnityEngine.Vector3(0f, 0.04f, 0f);
            var sr = child.AddComponent<UnityEngine.SpriteRenderer>();
            sr.sprite = Blob();
            sr.color = new UnityEngine.Color(0f, 0f, 0f, 0.6f);
            int order = 0;
            var main = go.GetComponentInChildren<UnityEngine.SpriteRenderer>();
            if (main != null && main != sr) order = main.sortingOrder;
            sr.sortingLayerID = main != null ? main.sortingLayerID : 0;
            sr.sortingOrder = order - 3;
            child.transform.localScale = new UnityEngine.Vector3(width / 2f, width / 6f, 1f);
            if (main != null && main != sr && main.sprite != null)
            {
                UnityEngine.Bounds b = main.bounds;
                child.transform.position = new UnityEngine.Vector3(b.center.x, b.min.y + 0.05f, go.transform.position.z);
            }
        }
    }
}
