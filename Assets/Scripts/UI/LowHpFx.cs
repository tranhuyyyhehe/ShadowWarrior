using UnityEngine;
using UnityEngine.UI;

namespace ShadowWarrior
{
    /// <summary>
    /// Báo nguy khi máu thấp: viền đỏ quanh màn hình đập theo nhịp tim + tiếng tim đập (dưới 30% máu, càng thấp càng nhanh).
    /// Bị đánh trúng thì viền loé đỏ một nhịp. Nằm dưới HUD (canvas riêng, sortingOrder thấp).
    /// </summary>
    public class LowHpFx : MonoBehaviour
    {
        PlayerController player;
        RawImage img;
        float pulse, nextBeat, hitFlash;
        int lastHp = -1;

        public static LowHpFx Create(PlayerController p)
        {
            var go = new GameObject("LowHpFx");
            var cv = go.AddComponent<Canvas>();
            cv.renderMode = RenderMode.ScreenSpaceOverlay;
            cv.sortingOrder = -20;
            var fx = go.AddComponent<LowHpFx>();
            fx.player = p;
            var ig = new GameObject("Vignette");
            ig.transform.SetParent(go.transform, false);
            var rt = ig.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            fx.img = ig.AddComponent<RawImage>();
            fx.img.texture = Vignette();
            fx.img.raycastTarget = false;
            fx.img.color = new Color(0.75f, 0.02f, 0.02f, 0f);
            return fx;
        }

        static Texture2D tex;

        static Texture2D Vignette()
        {
            if (tex != null) return tex;
            const int W = 128, H = 72;
            tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W * 2f - 1f, v = (y + 0.5f) / H * 2f - 1f;
                    // khoảng cách tới mép (hình chữ nhật bo tròn) -> chỉ phủ dải viền, giữa màn hình trong suốt
                    float d = Mathf.Pow(Mathf.Pow(Mathf.Abs(u), 4f) + Mathf.Pow(Mathf.Abs(v), 4f), 0.25f);
                    float a = Mathf.Clamp01((d - 0.72f) / 0.3f);
                    px[y * W + x] = new Color(1f, 1f, 1f, a * a);
                }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        void Update()
        {
            if (player == null || player.Health == null) { if (img != null) img.color = new Color(0.75f, 0.02f, 0.02f, 0f); return; }
            int hp = player.Health.Current;
            float ratio = hp / (float)Mathf.Max(1, player.Health.Max);
            if (lastHp >= 0 && hp < lastHp) hitFlash = 1f;
            lastHp = hp;

            float dt = Time.unscaledDeltaTime;
            bool danger = ratio > 0f && ratio < 0.3f && Time.timeScale > 0f;
            if (danger && Time.unscaledTime >= nextBeat)
            {
                float interval = Mathf.Lerp(0.55f, 1f, ratio / 0.3f);
                nextBeat = Time.unscaledTime + interval;
                pulse = 1f;
                Sfx.Play("heartbeat", Mathf.Lerp(0.75f, 0.4f, ratio / 0.3f));
            }
            pulse = Mathf.MoveTowards(pulse, 0f, dt * 2.2f);
            hitFlash = Mathf.MoveTowards(hitFlash, 0f, dt * 3.5f);
            float baseA = danger ? Mathf.Lerp(0.55f, 0.22f, ratio / 0.3f) : 0f;
            float a = Mathf.Clamp01(baseA * (0.55f + 0.45f * pulse) + hitFlash * 0.35f);
            img.color = new Color(0.75f, 0.02f, 0.02f, a);
        }
    }
}
