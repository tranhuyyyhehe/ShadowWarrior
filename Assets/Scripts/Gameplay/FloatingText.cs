using UnityEngine;

namespace ShadowWarrior
{
    public class FloatingText : MonoBehaviour
    {
        TextMesh tm;
        TextMesh[] edge;
        float t, life, rise, startScale;
        Color col;

        // viền tối 4 hướng (Effects Minimal: chỉ 1 bóng đổ) để số không chìm khi phía sau là lửa / sét / ánh sáng phép
        static readonly Vector2[] EdgeDirs = { new Vector2(1f, -1f), new Vector2(-1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f) };

        // số bật ra gần nhau trong thời gian ngắn (đòn 2 nhát, combo) -> xếp tầng lên trên, lệch trái / phải, không đè lên nhau
        static Vector3 lastPos;
        static float lastTime = -9f;
        static int stack;

        public static void Spawn(Vector3 pos, string text, Color color, bool crit)
        {
            if (Time.time - lastTime < 0.4f && Vector2.Distance(pos, lastPos) < 1.2f) stack = stack >= 3 ? 1 : stack + 1;     // xoay vòng tầng 1-3 (số cũ đã bay lên cao)
            else { stack = 0; lastPos = pos; }
            lastTime = Time.time;
            if (stack > 0) pos += new Vector3((stack % 2 == 1 ? 0.45f : -0.45f), 0.55f * stack, 0f);
            var go = new GameObject("FloatingText");
            go.transform.position = pos;
            var ft = go.AddComponent<FloatingText>();
            ft.Init(text, color, crit);
        }

        static TextMesh Make(GameObject go, Font f, string text, bool crit, int order)
        {
            var m = go.AddComponent<TextMesh>();
            m.font = f;
            m.text = text;
            m.anchor = TextAnchor.MiddleCenter;
            m.alignment = TextAlignment.Center;
            m.fontStyle = FontStyle.Bold;
            m.fontSize = 64;
            m.characterSize = crit ? 0.11f : 0.065f;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = f.material;
            mr.sortingOrder = order;
            return m;
        }

        void Init(string text, Color color, bool crit)
        {
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            string s = crit ? text + "!" : text;
            tm = Make(gameObject, f, s, crit, 500);
            int n = GameSettings.Effects == 0 ? 1 : EdgeDirs.Length;
            float off = crit ? 0.045f : 0.03f;
            edge = new TextMesh[n];
            for (int i = 0; i < n; i++)
            {
                var e = new GameObject("Edge");
                e.transform.SetParent(transform, false);
                e.transform.localPosition = new Vector3(EdgeDirs[i].x * off, EdgeDirs[i].y * off, 0f);
                edge[i] = Make(e, f, s, crit, 499);
                edge[i].color = new Color(0.05f, 0.02f, 0.03f, 0.85f);
            }
            col = color;
            tm.color = color;
            life = crit ? 0.95f : 0.7f;
            rise = crit ? 1.6f : 1.1f;
            startScale = crit ? 1.6f : 1f;
            transform.localScale = Vector3.one * startScale;
        }

        void Update()
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / life);
            transform.position += new Vector3(0f, rise * Time.deltaTime * (1f - k), 0f);
            float pop = k < 0.15f ? Mathf.Lerp(startScale * 1.5f, startScale, k / 0.15f) : startScale;
            transform.localScale = Vector3.one * pop;
            float a = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
            Color c = col; c.a = a;
            tm.color = c;
            for (int i = 0; i < edge.Length; i++) edge[i].color = new Color(0.05f, 0.02f, 0.03f, 0.85f * a * a);
            if (t >= life) Destroy(gameObject);
        }
    }
}
