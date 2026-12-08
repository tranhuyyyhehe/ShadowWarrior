using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>Hệ nguyên tố của phép: quyết định kiểu hạt lúc trúng, màu và tiếng va (imp_&lt;hệ&gt;).</summary>
    public enum FxElement { Fire, Ice, Lightning, Shadow, Holy, Water, Earth, Wind, Poison, Steel }

    /// <summary>
    /// Ngôn ngữ hình ảnh + âm thanh chung cho mọi phép, theo 3 pha của một hiệu ứng (chuẩn bị -> bùng nổ -> tan dần):
    /// - Chuẩn bị: hạt màu hệ hút vào người lúc niệm (Gather).
    /// - Bùng nổ: mỗi lần phép trúng có lớp trúng riêng theo hệ (lửa toé tàn lửa bay lên, băng vỡ mảnh rơi xuống, sét chớp trắng + tia ngắn,
    ///   bóng tối hút vào trong, ánh sáng toả tia dọc...), tiếng va ghép 3 dải (trầm / thân / rít cao), khựng hình theo cấp phép.
    /// - Tan dần: hạt mờ, sống lâu hơn, độ tương phản thấp (khói, sương, bụi) để không giành mắt sau khi đòn đã xong.
    /// Phép tối thượng thêm một nhịp "super move": nền tối đi, camera thu vào người niệm rồi trả lại.
    /// Hạt nhân theo GameSettings.Scale (Effects thấp thì ít hạt).
    /// </summary>
    public static class SpellFx
    {
        public static FxElement ElementOf(SpellId id)
        {
            switch (id)
            {
                case SpellId.FlameNova: case SpellId.MeteorFall: case SpellId.DragonFlame: case SpellId.Phoenix: case SpellId.PhoenixRebirth:
                    return FxElement.Fire;
                case SpellId.FrostZone: case SpellId.AbsoluteZero:
                    return FxElement.Ice;
                case SpellId.ChainLightning: case SpellId.StunBolt: case SpellId.ThunderSnare: case SpellId.Tempest:
                    return FxElement.Lightning;
                case SpellId.ShadowRain: case SpellId.GravityWell: case SpellId.TimeRift: case SpellId.TwinShadow: case SpellId.BlackHole:
                case SpellId.PhantomBlades: case SpellId.ShadowStep: case SpellId.ThousandCuts: case SpellId.LifeSiphon: case SpellId.SoulLink:
                case SpellId.BloodPact:
                    return FxElement.Shadow;
                case SpellId.SpearOfLight: case SpellId.RadiantBurst: case SpellId.SacredRain: case SpellId.Heal: case SpellId.Regeneration:
                case SpellId.Purify: case SpellId.Sanctuary: case SpellId.ManaBloom:
                    return FxElement.Holy;
                case SpellId.AquaLance: case SpellId.Flood: case SpellId.Tsunami: case SpellId.MistVeil:
                    return FxElement.Water;
                case SpellId.Quake: case SpellId.IronSkin:
                    return FxElement.Earth;
                case SpellId.SlashWave: case SpellId.RepelPulse: case SpellId.Haste:
                    return FxElement.Wind;
                case SpellId.VenomKunai:
                    return FxElement.Poison;
                default:
                    return FxElement.Steel;
            }
        }

        /// <summary>Màu chủ đạo của hệ (lõi sáng hơn, viền đậm hơn tự suy ra từ màu này).</summary>
        public static Color ColorOf(FxElement el)
        {
            switch (el)
            {
                case FxElement.Fire: return new Color(1f, 0.55f, 0.2f, 1f);
                case FxElement.Ice: return new Color(0.62f, 0.88f, 1f, 1f);
                case FxElement.Lightning: return new Color(0.7f, 0.85f, 1f, 1f);
                case FxElement.Shadow: return new Color(0.62f, 0.4f, 0.95f, 1f);
                case FxElement.Holy: return new Color(1f, 0.9f, 0.55f, 1f);
                case FxElement.Water: return new Color(0.35f, 0.75f, 1f, 1f);
                case FxElement.Earth: return new Color(0.72f, 0.56f, 0.38f, 1f);
                case FxElement.Wind: return new Color(0.78f, 1f, 0.88f, 1f);
                case FxElement.Poison: return new Color(0.55f, 0.95f, 0.35f, 1f);
                default: return new Color(0.88f, 0.9f, 0.95f, 1f);
            }
        }

        static string SoundOf(FxElement el) { return "imp_" + el.ToString().ToLower(); }

        static float R(float a, float b) { return Random.Range(a, b); }
        static int N(int n) { return GameSettings.Scale(n); }

        // ------------------------------------------------------------------ bùng nổ: phép trúng đối thủ
        static float lastStop = -9f;

        /// <summary>
        /// Gọi mỗi lần một phép gây sát thương. coeff = hệ số sát thương của nhát đó: nhát nhỏ (sát thương theo giây, mưa nhiều tia)
        /// chỉ có lớp hạt nhẹ; nhát lớn thêm chớp sáng + khựng hình (nhát nhiều lần thì khựng ngắn, cách nhau tối thiểu 0.3 s).
        /// </summary>
        public static void OnHit(SpellDef d, EnemyController e, float coeff, float casterX)
        {
            if (d == null || e == null) return;
            FxElement el = ElementOf(d.id);
            bool ult = d.tier >= 5;
            float power = Mathf.Clamp(coeff, 0.3f, 3f);
            bool big = coeff >= 0.8f;
            Vector3 c = e.transform.position + new Vector3(0f, e.height * 0.55f, 0f);
            int dir = e.transform.position.x >= casterX ? 1 : -1;      // hướng từ người niệm tới đối thủ
            float k = (big ? 1f : 0.6f) * (ult ? 1.25f : 1f);
            Impact(el, c, e.transform.position, k, dir);

            Sfx.SpellImpact(SoundOf(el), e.transform.position, big ? (ult ? 0.85f : 0.7f) : 0.4f);

            if (big && Time.unscaledTime - lastStop > 0.3f)
            {
                lastStop = Time.unscaledTime;
                // khựng hình theo cấp phép (Capcom: đòn nặng khựng lâu hơn, đòn nhiều nhát khựng ngắn lại)
                HitFx.HitStop(ult ? 0.06f : (d.tier >= 3 ? 0.045f : 0.035f) * Mathf.Lerp(0.85f, 1.15f, Mathf.InverseLerp(0.8f, 3f, power)));
                if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.18f, ult ? 0.16f : 0.07f + 0.03f * d.tier);
            }
        }

        /// <summary>Lớp trúng theo hệ tại điểm c (ngực đối thủ), feet = chân đối thủ. k = độ to (1 = nhát chính).</summary>
        public static void Impact(FxElement el, Vector3 c, Vector3 feet, float k, int dir)
        {
            Color col = ColorOf(el);
            Color core = Color.Lerp(col, Color.white, 0.6f);
            switch (el)
            {
                case FxElement.Fire:
                    HitFx.Flash(c, 1.1f * k, new Color(1f, 0.75f, 0.4f, 0.85f), 0.16f);
                    for (int i = 0; i < N(Mathf.RoundToInt(9 * k)); i++)      // tàn lửa bắn ra rồi bay lên
                    {
                        var p = Vfx.Spawn(Vfx.Dot, c + Rand(0.25f), Color.Lerp(new Color(1f, 0.85f, 0.35f, 1f), col, R(0f, 1f)), R(0.07f, 0.14f) * k, R(0.45f, 0.8f),
                            new Vector2(R(-2.6f, 2.6f), R(0.5f, 3.2f)), 3.5f, 0.2f, 31);
                        p.drag = 2.2f; p.swayAmp = R(0.3f, 0.8f); p.swayFreq = R(6f, 10f);
                    }
                    Smoke(c + Vector3.up * 0.2f, N(2), new Color(0.22f, 0.18f, 0.16f, 0.3f), k);
                    break;

                case FxElement.Ice:
                    HitFx.Flash(c, 0.95f * k, new Color(0.85f, 0.97f, 1f, 0.8f), 0.14f);
                    for (int i = 0; i < N(Mathf.RoundToInt(8 * k)); i++)      // mảnh băng văng ra, rơi xuống
                    {
                        float a = R(-20f, 200f) * Mathf.Deg2Rad;
                        var p = Vfx.Spawn(Vfx.Streak, c + Rand(0.15f), Color.Lerp(core, Color.white, 0.3f), R(0.16f, 0.3f) * k, R(0.35f, 0.6f),
                            new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * R(3f, 6.5f), -16f, 0.5f, 31);
                        p.faceVelocity = true;
                    }
                    Vfx.RingWave(c, new Color(col.r, col.g, col.b, 0.55f), 0.3f * k, 1.6f * k, 0.3f);
                    Smoke(c, N(3), new Color(0.85f, 0.95f, 1f, 0.22f), k);      // sương lạnh
                    break;

                case FxElement.Lightning:
                    HitFx.Flash(c, 1.3f * k, new Color(1f, 1f, 1f, 0.95f), 0.08f);
                    HitFx.Flash(c, 0.9f * k, new Color(col.r, col.g, col.b, 0.6f), 0.22f);      // quầng dư sau chớp
                    for (int i = 0; i < N(Mathf.RoundToInt(2 + k)); i++)                      // tia điện ngắn toả ra
                    {
                        float a = R(0f, Mathf.PI * 2f);
                        WeaponFx.Bolt(c, c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * R(0.6f, 1.1f) * k, core);
                    }
                    Vfx.Sparks(c, Mathf.RoundToInt(6 * k), core, 9f, 1);
                    Vfx.Sparks(c, Mathf.RoundToInt(4 * k), core, 8f, -1);
                    break;

                case FxElement.Shadow:
                    HitFx.Flash(c, 0.9f * k, new Color(0.45f, 0.25f, 0.75f, 0.7f), 0.18f);
                    for (int i = 0; i < N(Mathf.RoundToInt(10 * k)); i++)      // hút vào trong (ngược với nổ)
                    {
                        float a = R(0f, Mathf.PI * 2f), r = R(0.9f, 1.4f) * k;
                        Vector3 o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * r;
                        var p = Vfx.Spawn(Vfx.Dot, c + o, Color.Lerp(new Color(0.12f, 0.05f, 0.22f, 0.9f), col, R(0f, 0.6f)), R(0.1f, 0.18f) * k, 0.28f,
                            -(Vector2)o / 0.28f, 0f, 0.2f, 31);
                        p.faceVelocity = false;
                    }
                    Vfx.Spawn(Vfx.Ring, c, new Color(col.r, col.g, col.b, 0.6f), 1.5f * k, 0.3f, Vector2.zero, 0f, 0.15f, 30);      // vòng co lại
                    Smoke(c, N(2), new Color(0.1f, 0.05f, 0.16f, 0.35f), k);
                    break;

                case FxElement.Holy:
                    HitFx.Flash(c, 1.1f * k, new Color(1f, 0.97f, 0.8f, 0.85f), 0.16f);
                    // cột sáng dọc ngắn xuyên qua người (hướng dọc = phép từ trên giáng xuống)
                    var col1 = Vfx.Spawn(Vfx.Streak, c + Vector3.up * 0.3f, new Color(1f, 0.95f, 0.7f, 0.7f), 2.4f * k, 0.25f, Vector2.zero, 0f, 0.6f, 30);
                    col1.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
                    for (int i = 0; i < N(Mathf.RoundToInt(7 * k)); i++)
                    {
                        var p = Vfx.Spawn(Vfx.Sparkle, c + Rand(0.5f), core, R(0.12f, 0.22f) * k, R(0.5f, 0.85f), new Vector2(R(-0.6f, 0.6f), R(0.8f, 2f)), 0f, 0.3f, 31);
                        p.spin = R(-200f, 200f); p.drag = 1.5f;
                    }
                    break;

                case FxElement.Water:
                    HitFx.Flash(c, 0.8f * k, new Color(0.8f, 0.95f, 1f, 0.7f), 0.14f);
                    for (int i = 0; i < N(Mathf.RoundToInt(10 * k)); i++)      // giọt nước bắn vòng cung rồi rơi
                    {
                        var p = Vfx.Spawn(Vfx.Dot, c + Rand(0.2f), Color.Lerp(col, Color.white, R(0.2f, 0.6f)), R(0.07f, 0.13f) * k, R(0.45f, 0.7f),
                            new Vector2(R(-3.5f, 3.5f), R(2f, 5.5f)), -15f, 0.6f, 31);
                        p.drag = 0.5f;
                    }
                    Vfx.RingWave(c, new Color(col.r, col.g, col.b, 0.45f), 0.3f * k, 1.4f * k, 0.3f);
                    break;

                case FxElement.Earth:
                    HitFx.Flash(c, 0.8f * k, new Color(1f, 0.9f, 0.75f, 0.6f), 0.12f);
                    for (int i = 0; i < N(Mathf.RoundToInt(8 * k)); i++)      // sỏi đá văng, rơi nặng
                    {
                        var p = Vfx.Spawn(Vfx.Dot, c + Rand(0.25f), Color.Lerp(new Color(0.35f, 0.27f, 0.2f, 1f), col, R(0f, 0.7f)), R(0.08f, 0.16f) * k, R(0.45f, 0.7f),
                            new Vector2(R(-3f, 3f), R(1.5f, 5f)), -20f, 0.8f, 31);
                        p.spin = R(-300f, 300f);
                    }
                    Vfx.Dust(feet, N(Mathf.RoundToInt(6 * k)), 2.2f, 0.9f);
                    break;

                case FxElement.Wind:
                    for (int i = 0; i < N(Mathf.RoundToInt(5 * k)); i++)      // vệt gió quét ngang qua người
                    {
                        var p = Vfx.Spawn(Vfx.Streak, c + new Vector3(-dir * R(0.3f, 0.8f), R(-0.6f, 0.6f), 0f), new Color(col.r, col.g, col.b, 0.65f),
                            R(0.5f, 0.9f) * k, R(0.2f, 0.32f), new Vector2(dir * R(8f, 13f), R(-0.5f, 0.5f)), 0f, 1.4f, 31);
                        p.faceVelocity = true; p.drag = 3f;
                    }
                    Vfx.RingWave(c, new Color(col.r, col.g, col.b, 0.45f), 0.3f * k, 1.5f * k, 0.25f);
                    break;

                case FxElement.Poison:
                    HitFx.Flash(c, 0.7f * k, new Color(0.7f, 1f, 0.5f, 0.6f), 0.14f);
                    for (int i = 0; i < N(Mathf.RoundToInt(7 * k)); i++)      // bọt độc lơ lửng bay lên chậm
                    {
                        var p = Vfx.Spawn(Vfx.Ring, c + Rand(0.4f), new Color(col.r, col.g, col.b, 0.7f), R(0.08f, 0.16f) * k, R(0.7f, 1.1f),
                            new Vector2(R(-0.4f, 0.4f), R(0.4f, 1.1f)), 0f, 1.4f, 31);
                        p.swayAmp = R(0.3f, 0.6f); p.swayFreq = R(3f, 5f); p.swayPhase = R(0f, 6.28f);
                    }
                    break;

                default:      // thép / xích / sức mạnh thuần: tia lửa kim loại + vòng sáng
                    HitFx.Flash(c, 0.9f * k, new Color(1f, 1f, 1f, 0.75f), 0.12f);
                    Vfx.Sparks(c, Mathf.RoundToInt(7 * k), new Color(1f, 0.9f, 0.6f, 1f), 8f, dir);
                    Vfx.RingWave(c, new Color(col.r, col.g, col.b, 0.5f), 0.3f * k, 1.3f * k, 0.25f);
                    break;
            }
        }

        static Vector3 Rand(float r) { return new Vector3(R(-r, r), R(-r, r), 0f); }

        /// <summary>Tan dần: khói / sương mờ, nở to, sống lâu, độ tương phản thấp.</summary>
        static void Smoke(Vector3 at, int count, Color c, float k)
        {
            for (int i = 0; i < count; i++)
            {
                var p = Vfx.Spawn(Vfx.Dot, at + Rand(0.3f), c, R(0.35f, 0.55f) * k, R(0.8f, 1.2f), new Vector2(R(-0.3f, 0.3f), R(0.3f, 0.8f)), 0f, 2.4f, 29);
                p.drag = 1f;
            }
        }

        // ------------------------------------------------------------------ chuẩn bị: lúc niệm
        /// <summary>Hạt màu hệ từ xung quanh hút vào tay / ngực người niệm (báo trước "sắp có phép").</summary>
        public static void Gather(SpellDef d, Vector3 chest, int facing)
        {
            if (d == null) return;
            Color col = ColorOf(ElementOf(d.id));
            bool ult = d.tier >= 5;
            Vector3 hand = chest + new Vector3(facing * 0.35f, 0.05f, 0f);
            int n = N(ult ? 14 : 8);
            for (int i = 0; i < n; i++)
            {
                float a = R(0f, Mathf.PI * 2f), r = R(1.1f, ult ? 2.2f : 1.6f);
                Vector3 o = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.8f, 0f) * r;
                float life = R(0.2f, 0.3f);
                Vfx.Spawn(Vfx.Dot, hand + o, Color.Lerp(col, Color.white, 0.35f), R(0.07f, 0.13f), life, -(Vector2)o / life, 0f, 0.4f, 31);
            }
            HitFx.Flash(hand, ult ? 0.9f : 0.6f, new Color(col.r, col.g, col.b, 0.6f), 0.25f);
        }

        // ------------------------------------------------------------------ phép tối thượng: nhịp "super move"
        static SpriteRenderer dim;
        static float dimStart = -9f, dimLen = 0.6f;
        static Color dimCol;

        /// <summary>
        /// Như "super flash" của game đối kháng: nền (sau nhân vật) tối đi chốc lát, ám màu hệ, camera thu vào người niệm.
        /// Lớp tối nằm trên ảnh nền nhưng dưới nhân vật + hiệu ứng nên đấu sĩ và phép nổi bật lên.
        /// </summary>
        public static void Super(SpellDef d, Vector3 at)
        {
            Camera cam = Camera.main;
            if (cam == null || d == null) return;
            Color col = ColorOf(ElementOf(d.id));
            if (dim == null)
            {
                var go = new GameObject("SuperDim");
                dim = go.AddComponent<SpriteRenderer>();
                var tex = new Texture2D(4, 4); var px = new Color[16];
                for (int i = 0; i < 16; i++) px[i] = Color.white;
                tex.SetPixels(px); tex.Apply();
                dim.sprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
                dim.sortingOrder = -30;      // trên nền (-50..-40), dưới nhân vật (10) và hiệu ứng
                go.AddComponent<SuperDimRunner>();
            }
            dim.transform.SetParent(cam.transform, false);
            dim.transform.localPosition = new Vector3(0f, 0f, 5f);
            float h = cam.orthographicSize * 2.6f;
            dim.transform.localScale = new Vector3(h * cam.aspect, h, 1f);
            dimCol = Color.Lerp(new Color(0.02f, 0.02f, 0.04f, 1f), col * 0.35f, 0.35f);
            dimStart = Time.unscaledTime;
            dimLen = 0.7f;
            dim.gameObject.SetActive(true);
            DuelCamera.Punch(at, 0.05f, 0.55f);
        }

        internal static void UpdateDim()
        {
            if (dim == null) return;
            float t = (Time.unscaledTime - dimStart) / dimLen;
            if (t >= 1f) { dim.gameObject.SetActive(false); return; }
            // vào nhanh (0.08 s), giữ, ra êm
            float a = t < 0.12f ? t / 0.12f : 1f - Mathf.SmoothStep(0f, 1f, (t - 0.12f) / 0.88f);
            Color c = dimCol; c.a = 0.55f * a;
            dim.color = c;
        }
    }

    /// <summary>Chạy fade của lớp tối "super move" theo thời gian thật (không đứng hình theo hit-stop).</summary>
    public class SuperDimRunner : MonoBehaviour
    {
        void LateUpdate() { SpellFx.UpdateDim(); }
    }
}
