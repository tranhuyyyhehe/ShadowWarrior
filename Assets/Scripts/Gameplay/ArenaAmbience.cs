using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>
    /// Không khí riêng của từng chương trong trận: hạt bay trước / sau nhân vật, sương sát mặt đất và tiếng nền lặp.
    /// 1 rừng trúc: đom đóm + lá rơi | 2 đền thác nước: lá phong + hơi nước | 3 tường thành: mưa phùn
    /// 4 đền tím: hồn ma tím bay lên | 5 nhật thực: tàn lửa bốc lên + tro rơi.
    /// Tắt theo Settings > "Home character: Still" (GameSettings.HomeIdle == 2) để máy yếu đỡ nặng.
    /// </summary>
    public class ArenaAmbience : MonoBehaviour
    {
        int chapter;
        Camera cam;
        float nextBack, nextFront, nextFog;
        float groundY;

        const int BackOrder = -50, FogOrder = -40, FrontOrder = 45;

        public static ArenaAmbience Attach(int chapter, float groundY)
        {
            var old = FindFirstObjectByType<ArenaAmbience>();
            if (old != null) Destroy(old.gameObject);
            var go = new GameObject("ArenaAmbience");
            var a = go.AddComponent<ArenaAmbience>();
            a.chapter = Mathf.Clamp(chapter, 1, 5);
            a.groundY = groundY;
            a.cam = Camera.main;
            string[] beds = { "amb_forest", "amb_water", "amb_rain", "amb_wind", "amb_fire" };
            Sfx.PlayAmbience(beds[a.chapter - 1]);
            // rải sẵn một lớp để vừa vào trận đã có không khí
            if (GameSettings.BgMotion)
            {
                for (int i = 0; i < GameSettings.Scale(6); i++) a.SpawnFog(true);
                for (int i = 0; i < GameSettings.Scale(14); i++) a.SpawnBack(true);
            }
            return a;
        }

        void OnDestroy() { Sfx.PlayAmbience(null); }

        float Left { get { return cam != null ? cam.transform.position.x - cam.orthographicSize * cam.aspect : -9f; } }
        float Right { get { return cam != null ? cam.transform.position.x + cam.orthographicSize * cam.aspect : 9f; } }
        float Top { get { return cam != null ? cam.transform.position.y + cam.orthographicSize : 5f; } }
        float Bottom { get { return cam != null ? cam.transform.position.y - cam.orthographicSize : -5f; } }

        static float R(float a, float b) { return Random.Range(a, b); }

        void Update()
        {
            if (Time.timeScale <= 0f || GameSettings.HomeIdle == 2 || !GameSettings.BgMotion) return;
            float t = Time.time;
            float dens = GameSettings.EffectDensity;     // ít hạt hơn khi giảm hiệu ứng (mưa chương 3 rất dày)
            if (t >= nextBack) { nextBack = t + BackRate() / dens; SpawnBack(false); }
            if (t >= nextFront) { nextFront = t + BackRate() * 4f / dens; SpawnFront(); }
            if (t >= nextFog) { nextFog = t + 2.2f; SpawnFog(false); }
        }

        float BackRate()
        {
            switch (chapter)
            {
                case 1: return 0.32f;
                case 2: return 0.22f;
                case 3: return 0.02f;
                case 4: return 0.2f;
                default: return 0.07f;
            }
        }

        void SpawnBack(bool prewarm)
        {
            float x = R(Left - 1f, Right + 1f);
            switch (chapter)
            {
                case 1:
                {
                    // đom đóm: chấm vàng xanh trôi lững lờ, nhấp nháy
                    float y = R(groundY + 0.3f, groundY + 4.5f);
                    var p = Vfx.Spawn(Vfx.Dot, new Vector3(x, y, 0f), new Color(0.85f, 1f, 0.45f, R(0.6f, 1f)), R(0.1f, 0.18f), R(3f, 5f),
                        new Vector2(R(-0.25f, 0.25f), R(-0.1f, 0.25f)), 0f, 1.4f, BackOrder);
                    p.swayAmp = R(0.2f, 0.5f); p.swayFreq = R(0.8f, 1.6f); p.swayPhase = R(0f, 6.28f);
                    if (Random.value < 0.25f) Leaf(x, prewarm, new Color(0.75f, 0.12f, 0.1f, 0.9f), BackOrder);
                    break;
                }
                case 2: Leaf(x, prewarm, Color.Lerp(new Color(0.9f, 0.15f, 0.1f, 0.95f), new Color(1f, 0.45f, 0.15f, 0.95f), Random.value), BackOrder); break;
                case 3:
                {
                    // mưa phùn: vệt mảnh xiên rơi nhanh
                    float y = prewarm ? R(Bottom, Top) : Top + 0.5f;
                    var p = Vfx.Spawn(Vfx.Streak, new Vector3(x, y, 0f), new Color(0.75f, 0.82f, 0.95f, R(0.25f, 0.42f)), R(0.45f, 0.75f), 0.7f,
                        new Vector2(-2.2f, -16f), 0f, 1f, BackOrder);
                    p.faceVelocity = true;
                    break;
                }
                case 4:
                {
                    // hồn tím bay lên rồi tan
                    float y = prewarm ? R(groundY, Top) : groundY + R(-0.2f, 0.5f);
                    var p = Vfx.Spawn(Vfx.Dot, new Vector3(x, y, 0f), new Color(0.75f, 0.45f, 1f, R(0.35f, 0.7f)), R(0.1f, 0.22f), R(3f, 4.5f),
                        new Vector2(R(-0.2f, 0.2f), R(0.5f, 1.1f)), 0f, 0.2f, BackOrder);
                    p.swayAmp = R(0.3f, 0.7f); p.swayFreq = R(1f, 2f); p.swayPhase = R(0f, 6.28f);
                    if (Random.value < 0.2f) Leaf(x, prewarm, new Color(1f, 0.6f, 0.85f, 0.85f), BackOrder);
                    break;
                }
                default:
                {
                    // tàn lửa bốc lên + tro xám rơi chậm
                    if (Random.value < 0.6f)
                    {
                        float y = prewarm ? R(groundY, Top) : groundY + R(-0.3f, 0.3f);
                        var p = Vfx.Spawn(Vfx.Dot, new Vector3(x, y, 0f), new Color(1f, R(0.35f, 0.7f), 0.12f, 1f), R(0.06f, 0.12f), R(2f, 3.5f),
                            new Vector2(R(-0.4f, 0.4f), R(0.8f, 2f)), 0f, 0.2f, BackOrder);
                        p.swayAmp = R(0.4f, 0.9f); p.swayFreq = R(2f, 4f); p.swayPhase = R(0f, 6.28f);
                    }
                    else
                    {
                        float y = prewarm ? R(Bottom, Top) : Top + 0.3f;
                        var p = Vfx.Spawn(Vfx.Petal, new Vector3(x, y, 0f), new Color(0.35f, 0.32f, 0.33f, R(0.4f, 0.7f)), R(0.06f, 0.12f), R(5f, 7f),
                            new Vector2(R(-0.5f, 0.2f), R(-0.9f, -0.5f)), 0f, 1f, BackOrder);
                        p.spin = R(-180f, 180f); p.swayAmp = 0.5f; p.swayFreq = R(1f, 2f);
                    }
                    break;
                }
            }
        }

        void Leaf(float x, bool prewarm, Color c, int order)
        {
            float y = prewarm ? R(Bottom, Top) : Top + 0.4f;
            var p = Vfx.Spawn(Vfx.Petal, new Vector3(x, y, 0f), c, R(0.13f, 0.22f), R(6f, 8f),
                new Vector2(R(-0.7f, -0.2f), R(-1.1f, -0.6f)), 0f, 1f, order);
            p.spin = R(-200f, 200f); p.swayAmp = R(0.5f, 1.1f); p.swayFreq = R(1.2f, 2.4f); p.swayPhase = R(0f, 6.28f);
        }

        /// <summary>Vài hạt to, mờ, bay ngang phía trước nhân vật để có chiều sâu.</summary>
        void SpawnFront()
        {
            float x = R(Left, Right);
            switch (chapter)
            {
                case 2: case 1: Leaf(x, false, new Color(0.25f, 0.05f, 0.05f, 0.75f), FrontOrder); break;
                case 3:
                {
                    var p = Vfx.Spawn(Vfx.Streak, new Vector3(x, Top + 0.5f, 0f), new Color(0.75f, 0.82f, 0.95f, 0.22f), 0.9f, 0.5f, new Vector2(-3f, -22f), 0f, 1f, FrontOrder);
                    p.faceVelocity = true;
                    break;
                }
                case 4:
                {
                    var p = Vfx.Spawn(Vfx.Dot, new Vector3(x, groundY + R(0f, 1f), 0f), new Color(0.6f, 0.35f, 0.9f, 0.25f), R(0.35f, 0.55f), 3f, new Vector2(R(-0.3f, 0.3f), 0.6f), 0f, 0.3f, FrontOrder);
                    p.swayAmp = 0.5f; p.swayFreq = 1.2f;
                    break;
                }
                default:
                {
                    var p = Vfx.Spawn(Vfx.Dot, new Vector3(x, groundY + R(0f, 0.6f), 0f), new Color(1f, 0.45f, 0.1f, 0.8f), R(0.06f, 0.1f), 2.5f, new Vector2(R(-0.6f, 0.6f), R(1.5f, 2.5f)), 0f, 0.2f, FrontOrder);
                    p.swayAmp = 0.8f; p.swayFreq = 3f;
                    break;
                }
            }
        }

        /// <summary>Dải sương sát đất trôi ngang chậm (sau nhân vật).</summary>
        void SpawnFog(bool prewarm)
        {
            Color c;
            switch (chapter)
            {
                case 1: c = new Color(0.55f, 0.6f, 0.75f, 0.2f); break;
                case 2: c = new Color(0.8f, 0.82f, 0.9f, 0.22f); break;
                case 3: c = new Color(0.5f, 0.55f, 0.65f, 0.22f); break;
                case 4: c = new Color(0.6f, 0.4f, 0.85f, 0.22f); break;
                default: c = new Color(0.6f, 0.15f, 0.12f, 0.24f); break;
            }
            float w = Right - Left;
            float x = prewarm ? R(Left, Right) : Left - 2.5f;
            float s = R(3f, 5f);
            var f = FxObj.Make(BossFx.Smoke, new Vector3(x, groundY + R(0.1f, 0.6f), 0f), c, new Vector3(s, s * 0.35f, 1f), new Vector3(s * 1.3f, s * 0.45f, 1f),
                (w + 5f) / 0.55f, FogOrder, 0.08f, 0.8f);
            f.vel = new Vector3(R(0.45f, 0.65f), 0f, 0f);
        }
    }
}
