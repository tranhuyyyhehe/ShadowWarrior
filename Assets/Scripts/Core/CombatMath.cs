using UnityEngine;

namespace ShadowWarrior
{
    public static class CombatMath
    {
        /// <summary>Trọng số giáp: DEF = ATK / 2 thì giảm một nửa sát thương.</summary>
        public const float DefWeight = 2f;

        /// <summary>
        /// Sát thương theo tỉ lệ: ATK² / (ATK + 2 x DEF).
        /// Cùng họ với giáp kiểu League of Legends / Diablo (giảm sát thương theo tỉ lệ, càng chồng giáp càng ít lợi):
        /// DEF = ATK/2 giảm một nửa, DEF = 1.5 x ATK giảm 75%, nhưng không bao giờ về 1 như kiểu "ATK - DEF" cũ.
        /// Ở mức chỉ số thường gặp (DEF ~ 25-50% ATK) kết quả sát với công thức cũ (lệch 0-10%).
        /// </summary>
        public static int Damage(int attackerAtk, int defenderDef)
        {
            float a = Mathf.Max(1, attackerAtk), d = Mathf.Max(0, defenderDef);
            return Mathf.Max(1, Mathf.RoundToInt(a * a / (a + DefWeight * d)));
        }

        /// <summary>Như trên nhưng giáp chỉ tính một phần (phép xuyên giáp: pierce = 0.5 nghĩa là bỏ qua 50% DEF).</summary>
        public static int Damage(float raw, int defenderDef, float pierce)
        {
            float a = Mathf.Max(1f, raw), d = Mathf.Max(0f, defenderDef * (1f - pierce));
            return Mathf.Max(1, Mathf.FloorToInt(a * a / (a + DefWeight * d)));
        }
    }
}
