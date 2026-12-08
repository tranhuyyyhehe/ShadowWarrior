using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>
    /// Rung màn hình kiểu "trauma" (GDC 2016, Squirrel Eiserloh - Juicing Your Cameras With Math):
    /// độ rung = trauma² (đầu cú rung mạnh, tắt nhanh và êm), dùng nhiễu Perlin mượt thay cho số ngẫu nhiên mỗi khung hình
    /// (không giật lắc như bị lag), game 2D thì vừa dời vừa xoay nhẹ camera. Cú rung mới yếu hơn cú đang chạy thì không cắt ngang.
    /// </summary>
    public class CameraShake : MonoBehaviour
    {
        public static CameraShake Instance { get; private set; }

        const float Freq = 22f;          // số "nhịp" nhiễu mỗi giây
        const float MaxAngle = 1.4f;     // độ xoay tối đa (độ) ở cú rung mạnh nhất
        const float Gain = 1.35f;        // bù cho trauma² + Perlin (biên độ trung bình nhỏ hơn số ngẫu nhiên cũ)

        Vector3 offset;
        float angle;
        float end, duration = 0.15f, magnitude, seed;

        void Awake() { Instance = this; seed = Random.value * 100f; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        float Strength() { return Time.time < end ? magnitude * (end - Time.time) / duration : 0f; }

        public void Shake(float seconds, float mag)
        {
            if (!GameSettings.ScreenShake) return;
            if (mag < Strength()) return;
            duration = Mathf.Max(0.01f, seconds);
            end = Time.time + duration;
            magnitude = mag;
        }

        static float Noise(float s, float t) { return Mathf.PerlinNoise(s, t) * 2f - 1f; }

        void LateUpdate()
        {
            transform.localPosition -= offset;
            if (angle != 0f) transform.Rotate(0f, 0f, -angle, Space.Self);
            offset = Vector3.zero; angle = 0f;
            if (Time.time < end && Time.timeScale > 0f)
            {
                float k = (end - Time.time) / duration;
                float trauma = k * k;
                float t = Time.unscaledTime * Freq;
                float amp = magnitude * trauma * Gain;
                offset = new Vector3(Noise(seed, t), Noise(seed + 17.3f, t), 0f) * amp;
                angle = Noise(seed + 41.7f, t) * MaxAngle * trauma * Mathf.Clamp01(magnitude / 0.25f);
            }
            transform.localPosition += offset;
            if (angle != 0f) transform.Rotate(0f, 0f, angle, Space.Self);
        }
    }
}
