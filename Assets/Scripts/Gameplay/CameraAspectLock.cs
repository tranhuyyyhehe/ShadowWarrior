using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>Khoá camera gameplay ở 16:9 (viền đen nếu cửa sổ khác tỉ lệ) để mặt đất luôn khớp nền.</summary>
    [RequireComponent(typeof(Camera))]
    public class CameraAspectLock : MonoBehaviour
    {
        const float Target = 16f / 9f;
        Camera cam;
        int lastW, lastH;

        void Awake()
        {
            cam = GetComponent<Camera>();
            var bars = new GameObject("LetterboxCamera");
            var bc = bars.AddComponent<Camera>();
            bc.clearFlags = CameraClearFlags.SolidColor;
            bc.backgroundColor = Color.black;
            bc.cullingMask = 0;
            bc.depth = cam.depth - 10f;
            Apply();
        }

        void Update()
        {
            if (Screen.width != lastW || Screen.height != lastH) Apply();
        }

        void Apply()
        {
            lastW = Screen.width;
            lastH = Screen.height;
            if (lastW <= 0 || lastH <= 0) return;
            float window = (float)lastW / lastH;
            if (window > Target)
            {
                float w = Target / window;
                cam.rect = new Rect((1f - w) * 0.5f, 0f, w, 1f);
            }
            else
            {
                float h = window / Target;
                cam.rect = new Rect(0f, (1f - h) * 0.5f, 1f, h);
            }
        }
    }
}
