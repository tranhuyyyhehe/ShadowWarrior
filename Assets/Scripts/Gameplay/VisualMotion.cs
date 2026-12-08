using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>
    /// Chuyển động mềm chồng lên animation khung hình: thở, nhún khi chạy, nghiêng theo hướng đi, giãn khi nhảy,
    /// dẹt khi chạm đất, lao nhẹ khi đánh, giật khi trúng đòn. Dùng lò xo giảm chấn nên không bị giật cục.
    /// Component này sở hữu scale/rotation/position của Visual (kể cả lật hướng).
    /// </summary>
    public class VisualMotion : MonoBehaviour
    {
        public Transform visual;
        public float idleAmount = 1f;      // 0 = không thở, 1 = đầy đủ
        public float runBob = 0.035f;
        public float leanDegrees = 5f;
        public WeaponKind weapon = WeaponKind.Sword;   // chọn kiểu chuyển động khi đánh

        Vector3 baseScale = Vector3.one;
        Vector3 basePos;
        float faceTarget = 1f, faceCur = 1f;
        Vector2 scaleVel, scaleOff;        // lệch scale (x,y) quanh 1
        float rotOff, rotVel;
        Vector2 posOff, posVel;
        Vector3 lastPos;
        float vx;
        string state = "Idle";
        float t0;
        bool ready;

        void Start()
        {
            if (visual == null) { enabled = false; return; }
            baseScale = new Vector3(Mathf.Abs(visual.localScale.x), Mathf.Abs(visual.localScale.y), 1f);
            basePos = visual.localPosition;
            lastPos = transform.position;
            t0 = Random.value * 10f;
            ready = true;
        }

        /// <summary>sign = +1 nhìn phải, -1 nhìn trái (đã tính hướng gốc của hình).</summary>
        public void SetFacing(float sign)
        {
            faceTarget = sign >= 0f ? 1f : -1f;
            if (!ready) { faceCur = faceTarget; }
        }

        public void OnState(string s, bool restart)
        {
            if (s == state && !restart) return;
            state = s;
            // FighterRig dựng dáng từng đòn + gọi StrikeKick đúng lúc mỗi nhát trúng -> ở đây chỉ nhún nhẹ lúc bắt đầu gồng
            if (rigPoses || (rig != null && rig.Choreographs(s)))
                switch (s)
                {
                    case "Attack": case "Attack1": case "Attack2": case "Thrust": case "Heavy": case "Rising": case "Sweep": case "Throw":
                        Punch(new Vector2(-0.03f, 0.03f));
                        return;
                }
            switch (s)
            {
                case "Attack":
                case "Attack1":
                case "Attack2": WeaponAttack(s == "Attack2"); break;
                case "Hit": Punch(new Vector2(0.10f, -0.10f)); Lunge(-0.12f); rotVel += -faceCur * 90f; break;
                case "Cast": Punch(new Vector2(0.06f, 0.08f)); break;
                case "Block": Punch(new Vector2(0.08f, -0.06f)); break;
                // đòn theo hướng
                case "Thrust": Punch(new Vector2(-0.07f, 0.03f)); rotVel += -faceCur * 90f; Lunge(0.42f); break;
                case "Heavy":
                    Punch(new Vector2(-0.10f, 0.14f)); rotVel += faceCur * 120f; Lunge(-0.06f);
                    After(0.14f, () => { Punch(new Vector2(0.16f, -0.16f)); rotVel += -faceCur * 300f; Lunge(0.38f); });
                    break;
                case "Rising": Punch(new Vector2(-0.08f, 0.14f)); rotVel += faceCur * 140f; break;
                case "Sweep": Punch(new Vector2(0.12f, -0.10f)); Lunge(0.22f); rotVel += -faceCur * 40f; break;
                case "Throw": Lunge(0.25f); After(0.18f, () => { rotVel += faceCur * 200f; Punch(new Vector2(-0.06f, 0.1f)); }); break;
                case "Crouch": Punch(new Vector2(0.08f, -0.08f)); break;
                case "Knockdown": Punch(new Vector2(0.14f, -0.12f)); Lunge(-0.2f); break;
                case "GetUp": Punch(new Vector2(-0.06f, 0.08f)); break;
            }
        }

        /// <summary>Chuyển động đòn đánh riêng cho từng loại vũ khí (lò xo scale/xoay/lao tới).</summary>
        void WeaponAttack(bool second)
        {
            float side = second ? -1f : 1f;
            switch (weapon)
            {
                case WeaponKind.Dagger:      // hai nhát đâm nhanh liên tiếp
                    Punch(new Vector2(-0.04f, 0.04f)); Lunge(0.12f);
                    After(0.08f, () => { Punch(new Vector2(-0.05f, 0.03f)); Lunge(0.14f); rotVel += -faceCur * 40f; });
                    break;
                case WeaponKind.Gloves:      // ba cú đấm nhanh, người rung theo từng cú
                    Punch(new Vector2(-0.03f, 0.03f)); Lunge(0.10f);
                    After(0.08f, () => { Punch(new Vector2(0.04f, -0.02f)); Lunge(0.10f); rotVel += faceCur * 50f * side; });
                    After(0.16f, () => { Punch(new Vector2(-0.05f, 0.04f)); Lunge(0.16f); rotVel += -faceCur * 70f; });
                    break;
                case WeaponKind.Greatsword:  // nhấc lên rồi bổ xuống
                    Punch(new Vector2(-0.10f, 0.14f)); rotVel += faceCur * 120f; Lunge(-0.08f);
                    After(0.11f, () => { Punch(new Vector2(0.14f, -0.16f)); rotVel += -faceCur * 330f; Lunge(0.34f); });
                    break;
                case WeaponKind.Spear:       // đâm thẳng, người nghiêng về trước
                    Punch(new Vector2(-0.07f, 0.02f)); rotVel += -faceCur * 120f; Lunge(0.36f);
                    break;
                case WeaponKind.Staff:       // xoay gậy: người xoay đảo chiều
                    Punch(new Vector2(0.10f, -0.03f)); rotVel += -faceCur * 260f * side; Lunge(0.1f);
                    After(0.10f, () => { rotVel += faceCur * 300f * side; Punch(new Vector2(0.08f, -0.02f)); });
                    break;
                case WeaponKind.Kusarigama:  // thu xích về rồi quất ra
                    Punch(new Vector2(0.06f, -0.04f)); Lunge(-0.10f); rotVel += faceCur * 90f;
                    After(0.10f, () => { Punch(new Vector2(-0.08f, 0.05f)); rotVel += -faceCur * 220f; Lunge(0.26f); });
                    break;
                default:                     // kiếm dài: chém xuống một nhịp
                    Punch(new Vector2(-0.05f, 0.06f)); Lunge(0.16f); rotVel += -faceCur * 60f * side;
                    break;
            }
        }

        void After(float seconds, System.Action act) { StartCoroutine(Delayed(seconds, act)); }
        System.Collections.IEnumerator Delayed(float seconds, System.Action act)
        {
            yield return new WaitForSeconds(seconds);
            if (this != null && enabled) act();
        }

        /// <summary>FighterRig tự dựng dáng từng đòn của người chơi (bảng đòn theo vũ khí).</summary>
        public bool rigPoses;
        /// <summary>Quái / boss - chỉ các đòn có trong bảng đòn của rig mới bỏ lò xo cũ.</summary>
        public FighterRig rig;

        /// <summary>Một nhát trúng: thân dẹt lại + giật tới theo lực p (1 = đòn thường).</summary>
        public void StrikeKick(float p) { Punch(new Vector2(0.06f * p, -0.05f * p)); Lunge(0.09f * p); }

        /// <summary>Đẩy lò xo scale: x/y là độ lệch tức thời.</summary>
        public void Punch(Vector2 amount) { scaleOff += amount; }
        public void Lunge(float dx) { posVel.x += dx * faceCur * 22f; }

        static void Spring(ref float x, ref float v, float target, float k, float c, float dt)
        {
            float a = -k * (x - target) - c * v;
            v += a * dt;
            x += v * dt;
        }

        void LateUpdate()
        {
            if (!ready || visual == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;

            Vector3 p = transform.position;
            float svx = (p.x - lastPos.x) / dt;
            lastPos = p;
            vx = Mathf.Lerp(vx, svx, 0.35f);

            float t = Time.time + t0;
            float tx = 0f, ty = 0f, tr = 0f, py = 0f;
            bool moving = Mathf.Abs(vx) > 0.6f;

            if (state == "Idle" && !moving)
            {
                float b = Mathf.Sin(t * 2.2f);
                ty = 0.014f * b * idleAmount;
                tx = -0.007f * b * idleAmount;
            }
            else if (state == "Run" || moving)
            {
                float cyc = Mathf.Abs(Mathf.Sin(t * 13f));
                py = runBob * cyc;
                ty = 0.015f * cyc;
                tr = -Mathf.Clamp(vx / 6f, -1f, 1f) * leanDegrees;
            }

            Spring(ref scaleOff.x, ref scaleVel.x, tx, 180f, 16f, dt);
            Spring(ref scaleOff.y, ref scaleVel.y, ty, 180f, 16f, dt);
            Spring(ref rotOff, ref rotVel, tr, 140f, 14f, dt);
            Spring(ref posOff.x, ref posVel.x, 0f, 160f, 15f, dt);
            Spring(ref posOff.y, ref posVel.y, py, 160f, 15f, dt);

            faceCur = Mathf.MoveTowards(faceCur, faceTarget, dt * 16f);

            visual.localScale = new Vector3(baseScale.x * (1f + scaleOff.x) * faceCur, baseScale.y * (1f + scaleOff.y), 1f);
            visual.localRotation = Quaternion.Euler(0f, 0f, rotOff);
            visual.localPosition = basePos + new Vector3(posOff.x, Mathf.Max(0f, posOff.y), 0f);
        }
    }
}
