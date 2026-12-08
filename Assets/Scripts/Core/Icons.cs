using System.Collections.Generic;
using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>Icon trang bị / phép: đọc Resources/Icons/&lt;id&gt;.png; thiếu file thì vẽ ô màu thay thế.</summary>
    public static class Icons
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static Sprite Get(string id)
        {
            Sprite s;
            if (cache.TryGetValue(id, out s)) return s;
            Texture2D tex = Resources.Load<Texture2D>("Icons/" + id);
            if (tex != null) s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            else s = Fallback(id);
            cache[id] = s;
            return s;
        }

        public static Sprite Gem(GemId id) { return Get("gem_" + id.ToString().ToLower()); }

        public static Sprite Scroll(SpellSchool school) { return Get("scroll_" + school.ToString().ToLower()); }

        public static Sprite Spell(SpellId id) { return Get("spell_" + id.ToString().ToLower()); }

        static Sprite Fallback(string id)
        {
            const int n = 64;
            int h = 17;
            for (int i = 0; i < id.Length; i++) h = h * 31 + id[i];
            var rnd = new System.Random(h);
            Color c = new Color((float)rnd.NextDouble() * 0.6f + 0.3f, (float)rnd.NextDouble() * 0.6f + 0.3f, (float)rnd.NextDouble() * 0.6f + 0.3f, 1f);
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color[n * n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float x = (i + 0.5f) / n * 2f - 1f, y = (j + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y));
                    px[j * n + i] = d < 0.85f ? Color.Lerp(c, Color.white, 0.25f * (1f - d)) : new Color(0, 0, 0, 0);
                }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
