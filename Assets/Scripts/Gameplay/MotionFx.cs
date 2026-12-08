using System.Collections;
using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>Vệt chém cong (lưỡi liềm) quét theo đường vung vũ khí, đứng hình cùng nhân vật khi hit-stop.</summary>
    public class SwingArc : MonoBehaviour
    {
        static Sprite crescent;

        /// <summary>Lưỡi liềm: cung 150 độ quanh hướng +X, dày ở giữa, nhọn hai đầu, sáng dần về phía đầu vệt.</summary>
        public static Sprite Crescent
        {
            get
            {
                if (crescent != null) return crescent;
                const int S = 128;
                var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
                var px = new Color[S * S];
                const float R = 0.95f, Half = 75f;
                for (int j = 0; j < S; j++)
                    for (int i = 0; i < S; i++)
                    {
                        float x = (i + 0.5f) / S * 2f - 1f, y = (j + 0.5f) / S * 2f - 1f;
                        float r = Mathf.Sqrt(x * x + y * y);
                        float ang = Mathf.Atan2(y, x) * Mathf.Rad2Deg;
                        float a = 0f;
                        if (Mathf.Abs(ang) < Half && r > 0.2f)
                        {
                            float t = (ang + Half) / (2f * Half);                    // 0 = đuôi vệt, 1 = đầu vệt
                            // lưỡi mảnh, sắc: mép ngoài sáng rõ, phía trong là quầng mờ dần; đầu vệt (t=1) dày và sáng nhất
                            float w = 0.2f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.8f)), 0.6f) + 0.004f;
                            float inner = R - w;
                            float k = Mathf.Clamp01((r - inner) / w);
                            float edge = Mathf.Clamp01((r - inner) / 0.02f) * Mathf.Clamp01((R - r) / 0.018f);
                            float core = Mathf.Pow(k, 2.2f);                       // lõi sáng sát mép ngoài
                            a = edge * (0.3f + 0.7f * core) * Mathf.Lerp(0.35f, 1f, t);
                        }
                        px[j * S + i] = new Color(1f, 1f, 1f, a);
                    }
                tex.SetPixels(px);
                tex.Apply();
                crescent = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), S / 2f);
                return crescent;
            }
        }

        SpriteRenderer sr;
        Color col;
        float from, to, life, age, radius, flat;
        int dir;

        /// <summary>
        /// center: tâm quay (vai người đánh). dir: +1 nhìn phải. fromDeg -> toDeg: góc quét tính theo người nhìn phải
        /// (0 = thẳng trước mặt, 90 = trên đầu). flat &lt; 1: bẹp theo chiều dọc (đòn quét thấp).
        /// </summary>
        public static void Spawn(Vector3 center, int dir, float radius, float fromDeg, float toDeg, Color c, float life, float flat = 1f, int order = 31)
        {
            var go = new GameObject("SwingArc");
            go.transform.position = center;
            var s = go.AddComponent<SpriteRenderer>();
            s.sprite = Crescent;
            s.sortingOrder = order;
            var a = go.AddComponent<SwingArc>();
            a.sr = s; a.col = c; a.from = fromDeg; a.to = toDeg; a.life = Mathf.Max(0.05f, life);
            a.radius = radius; a.flat = flat; a.dir = dir >= 0 ? 1 : -1;
            a.Apply(0f);
        }

        void Apply(float t)
        {
            float e = 1f - (1f - t) * (1f - t);
            float ang = Mathf.Lerp(from, to, e);
            float grow = Mathf.Lerp(0.9f, 1.1f, e) * radius;
            float sy = to < from ? -1f : 1f;                    // quét theo chiều kim đồng hồ: lật để đầu vệt đi trước
            transform.localScale = new Vector3(dir * grow, sy * grow * flat, 1f);
            transform.rotation = Quaternion.Euler(0f, 0f, dir * ang * (flat < 1f ? 0.35f : 1f));
            Color c = col;
            float fade = t < 0.12f ? t / 0.12f : (t < 0.55f ? 1f : 1f - (t - 0.55f) / 0.45f);
            c.a = col.a * Mathf.Clamp01(fade);
            sr.color = c;
        }

        void Update()
        {
            if (Time.timeScale <= 0f) return;
            age += Time.deltaTime;                               // đứng hình khi hit-stop, chậm theo slow-mo K.O.
            if (HitStopRunner.Frozen) age += Time.unscaledDeltaTime * 0.25f;
            float t = age / life;
            if (t >= 1f) { Destroy(gameObject); return; }
            Apply(t);
        }
    }

    /// <summary>Bóng mờ để lại phía sau khi lao nhanh / dịch chuyển.</summary>
    public class Afterimage : MonoBehaviour
    {
        SpriteRenderer sr;
        Color col;
        float life, age;

        public static void Spawn(SpriteRenderer src, Color c, float life) { Spawn(src, c, life, Vector3.zero); }

        public static void Spawn(SpriteRenderer src, Color c, float life, Vector3 offset)
        {
            if (src == null || src.sprite == null || GameSettings.Effects == 0) return;     // Effects Minimal: bỏ bóng mờ
            var go = new GameObject("Afterimage");
            Transform t = src.transform;
            go.transform.SetPositionAndRotation(t.position + offset, t.rotation);
            go.transform.localScale = t.lossyScale;
            var s = go.AddComponent<SpriteRenderer>();
            s.sprite = src.sprite;
            s.flipX = src.flipX;
            s.sortingLayerID = src.sortingLayerID;
            s.sortingOrder = src.sortingOrder - 4;
            s.color = c;
            var a = go.AddComponent<Afterimage>();
            a.sr = s; a.col = c; a.life = Mathf.Max(0.05f, life);
        }

        void Update()
        {
            age += Time.deltaTime + (HitStopRunner.Frozen ? Time.unscaledDeltaTime * 0.5f : 0f);
            float t = age / life;
            if (t >= 1f) { Destroy(gameObject); return; }
            Color c = col;
            c.a = col.a * (1f - t) * (1f - t);
            sr.color = c;
        }
    }

    /// <summary>
    /// Camera khoảnh khắc K.O.: thu gần vào người thua rồi trả về. Trong lúc thu gần, biên sân (ArenaBounds) được giữ nguyên
    /// để nhân vật không bị kẹp theo khung hình mới.
    /// </summary>
    public class KoCamera : MonoBehaviour
    {
        static KoCamera running;
        public static bool Active { get { return running != null; } }

        public static void Play(Vector3 focus, float zoom, float seconds)
        {
            Camera cam = Camera.main;
            if (cam == null || !cam.orthographic || running != null) return;
            running = cam.gameObject.AddComponent<KoCamera>();
            running.StartCoroutine(running.Run(cam, focus, Mathf.Clamp(zoom, 0.5f, 1f), Mathf.Max(0.3f, seconds)));
        }

        IEnumerator Run(Camera cam, Vector3 focus, float zoom, float seconds)
        {
            float size0 = cam.orthographicSize;
            Vector3 pos0 = cam.transform.position;
            float halfW0 = size0 * cam.aspect;
            ArenaBounds.Freeze(ArenaBounds.Left(cam), ArenaBounds.Right(cam));      // biên gốc (kể cả khi DuelCamera đang thu gần)
            float size1 = size0 * zoom;
            float halfW1 = size1 * cam.aspect;
            // tâm mới: nhìn về người thua nhưng không lộ ra ngoài khung hình gốc
            Vector3 pos1 = new Vector3(
                Mathf.Clamp(focus.x, pos0.x - (halfW0 - halfW1), pos0.x + (halfW0 - halfW1)),
                Mathf.Clamp(focus.y, pos0.y - (size0 - size1), pos0.y + (size0 - size1)), pos0.z);
            float tIn = 0.14f, tOut = 0.35f, hold = Mathf.Max(0f, seconds - tIn - tOut);
            Vector3 basePos = pos0;
            float t = 0f;
            while (t < tIn)
            {
                t += Time.unscaledDeltaTime;
                float e = Mathf.Clamp01(t / tIn); e = 1f - (1f - e) * (1f - e);
                basePos = Move(cam, basePos, Vector3.Lerp(pos0, pos1, e));
                cam.orthographicSize = Mathf.Lerp(size0, size1, e);
                yield return null;
            }
            t = 0f;
            while (t < hold) { t += Time.unscaledDeltaTime; yield return null; }
            t = 0f;
            while (t < tOut)
            {
                t += Time.unscaledDeltaTime;
                float e = Mathf.Clamp01(t / tOut); e = e * e * (3f - 2f * e);
                basePos = Move(cam, basePos, Vector3.Lerp(pos1, pos0, e));
                cam.orthographicSize = Mathf.Lerp(size1, size0, e);
                yield return null;
            }
            Move(cam, basePos, pos0);
            cam.orthographicSize = size0;
            Finish();
        }

        // dời camera theo độ lệch để không đè lên phần rung màn hình (CameraShake cộng/trừ offset riêng)
        static Vector3 Move(Camera cam, Vector3 prev, Vector3 next)
        {
            cam.transform.position += next - prev;
            return next;
        }

        void Finish()
        {
            ArenaBounds.Unfreeze();
            if (running == this) running = null;
            Destroy(this);
        }

        void OnDestroy()
        {
            if (running == this) { running = null; ArenaBounds.Unfreeze(); }
        }
    }
}
