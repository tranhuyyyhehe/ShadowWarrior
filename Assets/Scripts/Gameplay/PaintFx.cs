using System.Collections.Generic;
using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>
    /// Ảnh hiệu ứng vẽ tay (ChatGPT, đã tách nền đen thành trong suốt) trong Resources/FxArt.
    /// Sprite cao đúng 1 đơn vị thế giới; pivot tuỳ chọn (giữa, đáy, đỉnh) để cột sáng / sét mọc từ đúng chỗ.
    /// </summary>
    public static class FxArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static Sprite Get(string name, float pivotY = 0.5f)
        {
            string key = name + "|" + pivotY.ToString("0.00");
            Sprite s;
            if (cache.TryGetValue(key, out s) && s != null) return s;
            var tex = Resources.Load<Texture2D>("FxArt/" + name);
            if (tex == null) { cache[key] = null; return null; }
            tex.wrapMode = TextureWrapMode.Clamp;
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, pivotY), tex.height);
            s.name = name;
            cache[key] = s;
            return s;
        }

        public static bool Has(string name) { return Get(name) != null; }
    }

    /// <summary>
    /// Một ảnh hiệu ứng vẽ tay đang chạy: phóng to dần (ease-out), hiện nhanh rồi mờ dần, có thể xoay, bay, nhấp nháy,
    /// bám theo nhân vật, lật theo hướng mặt. Dùng kiểu "PaintFx.Play(...).Grow(0.6f, 1.2f).Spin(90f)".
    /// Vẽ bằng lưới chia nhỏ + shader FxBend nên ảnh uốn cong được:
    /// - bám nhân vật có quán tính (đuổi theo hơi trễ), phần xa chân cong ngược hướng chạy như lửa / khói gặp gió,
    ///   giãn dọc khi bật nhảy, lượn sóng nhẹ liên tục;
    /// - ảnh đang bay (Move) cong theo hướng bay.
    /// Thiếu shader thì quay về SpriteRenderer như cũ.
    /// </summary>
    public class PaintFx : MonoBehaviour
    {
        SpriteRenderer sr;
        MeshRenderer mr;
        MaterialPropertyBlock mpb;
        float life, age, fadeIn = 0.12f, fadeOutFrom = 0.55f, spin, flicker, pulse;
        Vector2 scaleFrom = Vector2.one, scaleTo = Vector2.one, baseSize = Vector2.one;
        Vector3 vel, followOffset;
        Transform follow;
        Color color = Color.white;
        float flipX = 1f, aspect = 1f, pivotV = 0.5f;

        // uốn cong / quán tính
        bool followInit;
        Vector3 prevTarget, dampVel;
        float targetVx, targetVy, bend, stretch, wave = -1f, phase;
        const float FollowLag = 0.07f;          // giây: hiệu ứng đuổi theo nhân vật hơi trễ
        const float MaxLag = 0.55f;             // không tụt lại quá xa (lướt nhanh)

        static Material bendMat;
        static bool matTried;
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static readonly int IdMain = Shader.PropertyToID("_MainTex"), IdColor = Shader.PropertyToID("_Color"), IdBend = Shader.PropertyToID("_Bend"),
            IdWave = Shader.PropertyToID("_Wave"), IdPhase = Shader.PropertyToID("_Phase"), IdPivot = Shader.PropertyToID("_Pivot"),
            IdStretch = Shader.PropertyToID("_Stretch"), IdFreq = Shader.PropertyToID("_WaveFreq"), IdSpeed = Shader.PropertyToID("_WaveSpeed");

        static Material BendMat
        {
            get
            {
                if (matTried) return bendMat;
                matTried = true;
                Shader s = Resources.Load<Shader>("Shaders/FxBend");
                if (s != null && s.isSupported) bendMat = new Material(s);
                return bendMat;
            }
        }

        /// <summary>Lưới 2 cột x 17 hàng: rộng = aspect, cao 1, pivot (0.5, pivotY) - đủ đỉnh để uốn thành đường cong mượt.</summary>
        static Mesh GridMesh(float aspect, float pivotY)
        {
            string key = aspect.ToString("0.000") + "|" + pivotY.ToString("0.00");
            Mesh m;
            if (meshes.TryGetValue(key, out m) && m != null) return m;
            const int Rows = 16;
            var v = new Vector3[(Rows + 1) * 2];
            var uv = new Vector2[v.Length];
            var tri = new int[Rows * 6];
            for (int r = 0; r <= Rows; r++)
            {
                float y = r / (float)Rows;
                v[r * 2] = new Vector3(-aspect * 0.5f, y - pivotY, 0f); uv[r * 2] = new Vector2(0f, y);
                v[r * 2 + 1] = new Vector3(aspect * 0.5f, y - pivotY, 0f); uv[r * 2 + 1] = new Vector2(1f, y);
                if (r < Rows)
                {
                    int i = r * 6, a = r * 2;
                    tri[i] = a; tri[i + 1] = a + 2; tri[i + 2] = a + 1;
                    tri[i + 3] = a + 1; tri[i + 4] = a + 2; tri[i + 5] = a + 3;
                }
            }
            m = new Mesh { name = "FxGrid" };
            m.vertices = v; m.uv = uv; m.triangles = tri;
            m.RecalculateBounds();
            // nới bounds để phần uốn cong không bị camera cắt mất
            m.bounds = new Bounds(m.bounds.center, m.bounds.size + new Vector3(aspect + 1f, 0.6f, 0f));
            meshes[key] = m;
            return m;
        }

        /// <summary>Tạo hiệu ứng: name = tên ảnh trong Resources/FxArt, height = chiều cao (đơn vị thế giới).</summary>
        public static PaintFx Play(string name, Vector3 pos, float height, float life, int order = 33, float pivotY = 0.5f)
        {
            Sprite sp = FxArt.Get(name, pivotY);
            var go = new GameObject("Paint_" + name);
            go.transform.position = pos;
            var fx = go.AddComponent<PaintFx>();
            fx.life = Mathf.Max(0.05f, life);
            fx.baseSize = new Vector2(height, height);
            fx.pivotV = pivotY;
            fx.phase = Random.value * 6.28f;
            Material mat = BendMat;
            if (sp != null && mat != null)
            {
                fx.aspect = sp.rect.width / Mathf.Max(1f, sp.rect.height);
                go.AddComponent<MeshFilter>().sharedMesh = GridMesh(fx.aspect, pivotY);
                fx.mr = go.AddComponent<MeshRenderer>();
                fx.mr.sharedMaterial = mat;
                fx.mr.sortingOrder = order;
                fx.mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                fx.mr.receiveShadows = false;
                fx.mpb = new MaterialPropertyBlock();
                fx.mpb.SetTexture(IdMain, sp.texture);
                fx.mpb.SetFloat(IdPivot, pivotY);
                fx.mpb.SetFloat(IdPhase, fx.phase);
            }
            else
            {
                fx.sr = go.AddComponent<SpriteRenderer>();
                fx.sr.sprite = sp;
                fx.sr.sortingOrder = order;
            }
            fx.order = order;
            if (sp != null && height >= BigHeight) { fx.big = true; bigCount++; }
            fx.Apply(0f);
            if (sp == null) go.SetActive(false);      // thiếu ảnh: bỏ qua, không lỗi
            return fx;
        }

        // hiệu ứng lớn không lấn át bóng nhân vật / không chọi nhau khi nhiều phép + combo nổ cùng lúc
        const float BigHeight = 2.4f;        // cao từ 2.4 đơn vị (hơn chiều cao nhân vật) coi là hiệu ứng lớn
        const int FighterTop = 24;           // lớp vẽ của đấu sĩ ~10..23: từ 24 trở lên là vẽ đè lên người
        static int bigCount;
        bool big;
        int order;

        void OnDestroy() { if (big) { big = false; bigCount = Mathf.Max(0, bigCount - 1); } }

        /// <summary>Hệ số độ đậm: hiệu ứng lớn đè lên người nhạt 12%; mỗi hiệu ứng lớn đang chạy thêm làm các cái lớn khác nhạt bớt.</summary>
        float Calm()
        {
            if (!big) return 1f;
            float k = order >= FighterTop ? 0.88f : 1f;
            return k / (1f + 0.18f * Mathf.Max(0, bigCount - 1));
        }

        public PaintFx Grow(float from, float to) { scaleFrom = new Vector2(from, from); scaleTo = new Vector2(to, to); return this; }
        public PaintFx Grow(Vector2 from, Vector2 to) { scaleFrom = from; scaleTo = to; return this; }
        public PaintFx Fade(float inFrac, float outFrom) { fadeIn = Mathf.Max(0.001f, inFrac); fadeOutFrom = outFrom; return this; }
        public PaintFx Spin(float degPerSec) { spin = degPerSec; return this; }
        public PaintFx Rotate(float deg) { transform.rotation = Quaternion.Euler(0f, 0f, deg); return this; }
        public PaintFx Move(Vector3 v) { vel = v; return this; }
        public PaintFx Flicker(float amount) { flicker = amount; return this; }
        public PaintFx Pulse(float amount) { pulse = amount; return this; }
        public PaintFx Tint(Color c) { color = c; Apply(0f); return this; }
        public PaintFx Flip(float facing) { flipX = facing < 0f ? -1f : 1f; Apply(0f); return this; }
        public PaintFx Follow(Transform t, Vector3 offset) { follow = t; followOffset = offset; return this; }
        public PaintFx Order(int o) { order = o; if (sr != null) sr.sortingOrder = o; if (mr != null) mr.sortingOrder = o; return this; }
        /// <summary>Lượn sóng (tỉ lệ chiều cao). Mặc định: hiệu ứng bám nhân vật 0.03, còn lại 0.</summary>
        public PaintFx Sway(float amount) { wave = Mathf.Max(0f, amount); return this; }

        /// <summary>Tia sét vẽ tay đánh thẳng xuống điểm p (nhấp nháy rồi tắt).</summary>
        public static PaintFx Strike(Vector3 p, Color c, float height = 5.2f)
        {
            Color tint = Color.Lerp(c, Color.white, 0.82f);
            return Play("lightning", p + new Vector3(0f, -0.9f, 0f), height, 0.32f, 37, 0.04f)
                .Flip(Random.value < 0.5f ? -1f : 1f).Grow(new Vector2(0.85f, 0.9f), new Vector2(1f, 1.05f)).Fade(0.02f, 0.45f).Flicker(0.45f).Tint(tint);
        }

        /// <summary>Ảnh dài (xích...) kéo từ a tới b. aspect = rộng / cao của ảnh gốc.</summary>
        public static PaintFx Span(string name, Vector3 a, Vector3 b, float thickness, float aspect, float life, int order)
        {
            float ang = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg, len = Vector3.Distance(a, b);
            float sx = len / Mathf.Max(0.01f, thickness * aspect);
            return Play(name, (a + b) * 0.5f, thickness, life, order).Rotate(ang).Grow(new Vector2(sx * 0.3f, 1f), new Vector2(sx, 1f)).Fade(0.04f, 0.5f).Sway(0f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            float t = age / life;
            if (t >= 1f) { Destroy(gameObject); return; }
            float bendTarget = 0f, stretchTarget = 0f;
            if (follow != null)
            {
                Vector3 target = follow.position + followOffset;
                if (!followInit) { followInit = true; transform.position = target; prevTarget = target; }
                if (dt > 0f)
                {
                    Vector3 tv = (target - prevTarget) / dt;
                    targetVx = Mathf.Lerp(targetVx, tv.x, 0.25f);
                    targetVy = Mathf.Lerp(targetVy, tv.y, 0.25f);
                }
                prevTarget = target;
                // đuổi theo có quán tính, nhưng không tụt quá xa
                Vector3 p = Vector3.SmoothDamp(transform.position, target, ref dampVel, FollowLag, Mathf.Infinity, dt);
                Vector3 off = p - target;
                if (off.magnitude > MaxLag) p = target + off.normalized * MaxLag;
                transform.position = p;
                // phần xa chân cong ngược hướng chạy (tỉ lệ chiều cao), giãn dọc khi bật nhảy / rơi
                bendTarget = -Mathf.Clamp(targetVx * 0.045f, -0.32f, 0.32f);
                stretchTarget = Mathf.Clamp(targetVy * 0.012f, -0.08f, 0.12f);
            }
            else if (vel != Vector3.zero)
            {
                transform.position += vel * dt;
                bendTarget = -Mathf.Clamp(vel.x * 0.025f, -0.22f, 0.22f);       // ảnh bay: đuôi cong lại phía sau
            }
            // lò xo mềm: cong / duỗi từ từ chứ không giật
            float k = 1f - Mathf.Exp(-dt * 9f);
            bend = Mathf.Lerp(bend, bendTarget, k);
            stretch = Mathf.Lerp(stretch, stretchTarget, k);
            if (spin != 0f) transform.Rotate(0f, 0f, spin * dt);
            Apply(t);
        }

        void Apply(float t)
        {
            if (sr == null && mr == null) return;
            float e = 1f - (1f - t) * (1f - t) * (1f - t);           // ease-out
            Vector2 s = Vector2.Lerp(scaleFrom, scaleTo, e);
            float p = pulse > 0f ? 1f + pulse * Mathf.Sin(age * 9f) : 1f;
            float sx = baseSize.x * s.x * p * flipX, sy = baseSize.y * s.y * p;
            transform.localScale = new Vector3(sx, sy, 1f);
            float a = Mathf.Clamp01(t / fadeIn);
            if (t > fadeOutFrom) a *= 1f - (t - fadeOutFrom) / Mathf.Max(0.001f, 1f - fadeOutFrom);
            if (flicker > 0f) a *= 1f - flicker * Random.value;
            a *= Calm();
            Color c = color;
            c.a *= a;
            if (sr != null) { sr.color = c; return; }
            // độ cong tính theo thế giới (tỉ lệ chiều cao) rồi đổi sang toạ độ cục bộ của lưới (cao 1, đã nhân scale)
            float ax = Mathf.Abs(sx) < 0.0001f ? 0.0001f : sx;
            float ratio = sy / ax;
            float w = wave >= 0f ? wave : (follow != null ? 0.03f : 0f);
            mpb.SetColor(IdColor, c);
            mpb.SetFloat(IdBend, bend * ratio);
            mpb.SetFloat(IdWave, w * Mathf.Abs(ratio));
            mpb.SetFloat(IdStretch, stretch);
            mpb.SetFloat(IdFreq, 6.5f);
            mpb.SetFloat(IdSpeed, 5.5f);
            mr.SetPropertyBlock(mpb);
        }
    }
}