using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>
    /// Ánh sáng sân đấu - vài dải tia sáng mềm xiên từ trên xuống (nắng lọt rừng trúc, nắng sớm làng thác, trăng đền tím,
    /// quầng đỏ nhật thực; tường thành mưa thì không có) thở chậm và trôi nhẹ, nằm sau nhân vật; cộng một lớp tối dần ra 4 góc màn hình
    /// (vignette) ám màu theo sân để mắt dồn vào giữa. Ảnh tia / vignette vẽ bằng code (gradient mềm), không thêm file.
    /// Hiệu ứng "Minimal" thì bỏ tia sáng, vignette nhạt hơn.
    /// </summary>
    public class ArenaLight : MonoBehaviour
    {
        const int ShaftOrder = -45, VignetteOrder = 300;
        static Sprite beam, vig;

        class Shaft { public SpriteRenderer sr; public float baseA, phase, speed, x0, drift; }
        Shaft[] shafts = new Shaft[0];
        SpriteRenderer vignette;
        Camera cam;

        struct Look { public Color light; public float alpha, angle, xFrom, xTo; public int count; public Color vig; public float vigA; }

        static Look For(int chapter)
        {
            switch (chapter)
            {
                case 1: return new Look { light = new Color(1f, 0.97f, 0.82f), alpha = 0.22f, angle = -24f, xFrom = 0.05f, xTo = 0.6f, count = 4, vig = new Color(0.02f, 0.08f, 0.07f), vigA = 0.6f };
                case 2: return new Look { light = new Color(1f, 0.95f, 0.88f), alpha = 0.17f, angle = -18f, xFrom = 0.15f, xTo = 0.75f, count = 3, vig = new Color(0.05f, 0.06f, 0.08f), vigA = 0.55f };
                case 3: return new Look { light = Color.white, alpha = 0f, count = 0, vig = new Color(0.03f, 0.04f, 0.07f), vigA = 0.65f };
                case 4: return new Look { light = new Color(0.86f, 0.8f, 1f), alpha = 0.18f, angle = -28f, xFrom = 0.05f, xTo = 0.45f, count = 3, vig = new Color(0.07f, 0.03f, 0.1f), vigA = 0.62f };
                default: return new Look { light = new Color(1f, 0.45f, 0.3f), alpha = 0.17f, angle = 0f, xFrom = 0.5f, xTo = 0.8f, count = 3, vig = new Color(0.12f, 0.02f, 0.02f), vigA = 0.66f };
            }
        }

        public static ArenaLight Attach(int chapter, float groundY)
        {
            var old = FindFirstObjectByType<ArenaLight>();
            if (old != null) Destroy(old.gameObject);
            Camera cam = Camera.main;
            if (cam == null) return null;
            var go = new GameObject("ArenaLight");
            var al = go.AddComponent<ArenaLight>();
            al.cam = cam;
            al.Build(Mathf.Clamp(chapter, 1, 5), groundY);
            return al;
        }

        void Build(int chapter, float groundY)
        {
            Look lk = For(chapter);
            float h = cam.orthographicSize, w = h * cam.aspect;
            Vector3 c = cam.transform.position;
            float top = c.y + h, left = c.x - w, width = 2f * w;

            if (GameSettings.Effects > 0 && lk.count > 0)
            {
                shafts = new Shaft[lk.count];
                for (int i = 0; i < lk.count; i++)
                {
                    var g = new GameObject("Shaft" + i);
                    g.transform.SetParent(transform, false);
                    var sr = g.AddComponent<SpriteRenderer>();
                    sr.sprite = Beam();
                    sr.sortingOrder = ShaftOrder;
                    float u = lk.count == 1 ? 0.5f : i / (float)(lk.count - 1);
                    float x = left + width * Mathf.Lerp(lk.xFrom, lk.xTo, u) + Random.Range(-0.4f, 0.4f);
                    float bw = Random.Range(1.6f, 3.2f), bh = (top - groundY) * Random.Range(1.05f, 1.3f);
                    // nhật thực: tia toả ra từ một điểm (xoè quạt); các sân khác: tia song song cùng góc
                    float ang = chapter == 5 ? Mathf.Lerp(-22f, 22f, u) : lk.angle + Random.Range(-3f, 3f);
                    g.transform.position = new Vector3(x, top + 0.2f, 0f);
                    g.transform.rotation = Quaternion.Euler(0f, 0f, ang);
                    g.transform.localScale = new Vector3(bw / (Beam().rect.width / Beam().pixelsPerUnit), bh / (Beam().rect.height / Beam().pixelsPerUnit), 1f);
                    shafts[i] = new Shaft { sr = sr, baseA = lk.alpha * Random.Range(0.7f, 1.15f), phase = Random.Range(0f, 6.28f), speed = Random.Range(0.25f, 0.5f), x0 = x, drift = Random.Range(0.15f, 0.35f) };
                    sr.color = new Color(lk.light.r, lk.light.g, lk.light.b, 0f);
                }
            }

            // vignette bám camera, phủ rộng hơn khung (camera còn thu gần / rung)
            var vg = new GameObject("Vignette");
            vg.transform.SetParent(cam.transform, false);
            vg.transform.localPosition = new Vector3(0f, 0f, 5f);
            vignette = vg.AddComponent<SpriteRenderer>();
            vignette.sprite = Vig();
            vignette.sortingOrder = VignetteOrder;
            float a = lk.vigA * (GameSettings.Effects > 0 ? 1f : 0.6f);
            vignette.color = new Color(lk.vig.r, lk.vig.g, lk.vig.b, a);
            Fit();
            lightCol = lk.light;
        }

        Color lightCol;

        void Fit()
        {
            if (vignette == null) return;
            float h = 2f * cam.orthographicSize * 1.04f, w = h * cam.aspect;
            Sprite s = vignette.sprite;
            vignette.transform.localScale = new Vector3(w / (s.rect.width / s.pixelsPerUnit), h / (s.rect.height / s.pixelsPerUnit), 1f);
        }

        void OnDestroy() { if (vignette != null) Destroy(vignette.gameObject); }

        void LateUpdate()
        {
            if (cam == null) return;
            Fit();
            float t = Time.time;
            for (int i = 0; i < shafts.Length; i++)
            {
                Shaft s = shafts[i];
                if (s.sr == null) continue;
                float breathe = 0.65f + 0.35f * Mathf.Sin(t * s.speed + s.phase);
                s.sr.color = new Color(lightCol.r, lightCol.g, lightCol.b, s.baseA * breathe);
                Vector3 p = s.sr.transform.position;
                s.sr.transform.position = new Vector3(s.x0 + Mathf.Sin(t * s.speed * 0.6f + s.phase) * s.drift, p.y, p.z);
            }
        }

        /// <summary>Dải sáng: mềm hai mép (gauss), sáng ở đỉnh, tan dần về phía dưới.</summary>
        static Sprite Beam()
        {
            if (beam != null) return beam;
            const int W = 64, H = 256;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
            {
                float v = y / (float)(H - 1);                      // 0 đáy .. 1 đỉnh
                float vert = Mathf.SmoothStep(0f, 1f, v) * (0.55f + 0.45f * v);
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W * 2f - 1f;
                    float hor = Mathf.Exp(-u * u * 4.5f);
                    px[y * W + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(hor * vert)));
                }
            }
            tex.SetPixels32(px); tex.Apply();
            beam = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 1f), 64f);      // pivot ở đỉnh: tia mọc từ trên xuống
            return beam;
        }

        /// <summary>Tối dần ra 4 góc: trong suốt ở giữa, đặc ở mép (elip theo khung).</summary>
        static Sprite Vig()
        {
            if (vig != null) return vig;
            const int N = 128;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx * 0.9f + dy * dy * 1.1f);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1.3f, d));
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(255f * a));
                }
            tex.SetPixels32(px); tex.Apply();
            vig = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
            return vig;
        }
    }
}
