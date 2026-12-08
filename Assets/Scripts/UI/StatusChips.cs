using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowWarrior
{
    /// <summary>Một trạng thái đang có hiệu lực (buff / debuff) để HUD hiển thị.</summary>
    public struct StatusInfo
    {
        public string label;
        public Color color;
        public float left;      // giây còn lại
        public bool bad;        // debuff (viền đỏ)

        public StatusInfo(string label, Color color, float left, bool bad = false)
        {
            this.label = label; this.color = color; this.left = left; this.bad = bad;
        }
    }

    /// <summary>
    /// Hàng "thẻ trạng thái" dưới thanh máu: mỗi buff / debuff là một thẻ nhỏ có nhãn và vạch thời gian co dần,
    /// nhấp nháy khi sắp hết. Người chơi biết phép nào còn tác dụng mà không phải nhớ.
    /// </summary>
    public class StatusChips : MonoBehaviour
    {
        const int Max = 7;
        const float W = 86f, H = 36f, Gap = 6f;

        class Chip
        {
            public GameObject go;
            public Image bg, bar;
            public Outline edge;
            public Text label;
            public string key = "";
            public float total;
        }

        readonly Chip[] chips = new Chip[Max];
        readonly List<StatusInfo> buf = new List<StatusInfo>(8);
        bool rightToLeft;
        System.Action<List<StatusInfo>> source;

        /// <summary>anchor/pos: góc trên của thẻ đầu tiên. rightToLeft: xếp từ phải sang trái (phía đối thủ).</summary>
        public static StatusChips Create(Transform root, string name, Vector2 anchor, Vector2 pos, bool rightToLeft, System.Action<List<StatusInfo>> source)
        {
            RectTransform rt = UIKit.NewRect(name, root);
            UIKit.Place(rt, anchor, pos, new Vector2(Max * (W + Gap), H));
            rt.pivot = new Vector2(rightToLeft ? 1f : 0f, 1f);
            rt.anchoredPosition = pos;
            var sc = rt.gameObject.AddComponent<StatusChips>();
            sc.rightToLeft = rightToLeft;
            sc.source = source;
            for (int i = 0; i < Max; i++) sc.chips[i] = sc.Make(rt, i);
            return sc;
        }

        Chip Make(RectTransform parent, int i)
        {
            var c = new Chip();
            Image bg = UIKit.Panel(parent, "Chip", new Color(0.08f, 0.06f, 0.08f, 0.88f), false);
            bg.raycastTarget = false;
            c.edge = bg.gameObject.AddComponent<Outline>();
            c.edge.effectDistance = new Vector2(2f, -2f);
            RectTransform r = bg.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(rightToLeft ? 1f : 0f, 1f);
            r.pivot = new Vector2(rightToLeft ? 1f : 0f, 1f);
            r.sizeDelta = new Vector2(W, H);
            r.anchoredPosition = new Vector2((rightToLeft ? -1f : 1f) * i * (W + Gap), 0f);
            c.go = bg.gameObject; c.bg = bg;
            c.label = UIKit.Label(bg.transform, "", 20, TextAnchor.MiddleCenter, Color.white);
            c.label.fontStyle = FontStyle.Bold;
            c.label.raycastTarget = false;
            UIKit.Stretch(c.label.rectTransform);
            c.label.rectTransform.offsetMin = new Vector2(2f, 6f);
            var ol = c.label.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0f, 0f, 0f, 0.9f); ol.effectDistance = new Vector2(1.5f, -1.5f);
            Image bar = UIKit.Panel(bg.transform, "Timer", Color.white, false);
            bar.raycastTarget = false;
            RectTransform br = bar.rectTransform;
            br.anchorMin = new Vector2(0f, 0f); br.anchorMax = new Vector2(0f, 0f); br.pivot = new Vector2(0f, 0f);
            br.anchoredPosition = new Vector2(5f, 4f);
            br.sizeDelta = new Vector2(W - 10f, 4f);
            c.bar = bar;
            c.go.SetActive(false);
            return c;
        }

        void LateUpdate()
        {
            buf.Clear();
            if (source != null) source(buf);
            int n = Mathf.Min(buf.Count, Max);
            for (int i = 0; i < Max; i++)
            {
                Chip c = chips[i];
                if (i >= n) { if (c.go.activeSelf) { c.go.SetActive(false); c.key = ""; } continue; }
                StatusInfo s = buf[i];
                if (c.key != s.label) { c.key = s.label; c.total = Mathf.Max(0.1f, s.left); c.label.text = s.label; }
                if (s.left > c.total) c.total = s.left;         // được làm mới / kéo dài
                if (!c.go.activeSelf) c.go.SetActive(true);
                float k = Mathf.Clamp01(s.left / c.total);
                // sắp hết (dưới 1.5s): nhấp nháy
                float blink = s.left < 1.5f ? 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 9f)) : 1f;
                Color col = s.color; col.a = blink;
                c.label.color = col;
                c.bar.color = col;
                c.bar.rectTransform.sizeDelta = new Vector2((W - 10f) * k, 4f);
                c.edge.effectColor = s.bad ? new Color(1f, 0.3f, 0.25f, 0.95f * blink) : new Color(s.color.r, s.color.g, s.color.b, 0.8f * blink);
            }
        }
    }
}
