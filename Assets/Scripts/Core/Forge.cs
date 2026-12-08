using UnityEngine;

namespace ShadowWarrior
{
    public enum ForgeResult { Success, Fail, FailDrop, NoGold, MaxLevel }

    /// <summary>
    /// Rèn đồ (đập đồ): tốn Gold để nâng cấp +1 .. +10. Mỗi cấp +7% ATK / DEF / HP gốc của món (tối thiểu +1).
    /// Cấp càng cao tỉ lệ thành công càng thấp; thất bại ở +5..+7 có 30% rớt 1 cấp, từ +8 trở lên thất bại chắc chắn rớt 1 cấp.
    /// </summary>
    public static class Forge
    {
        public const int MaxLevel = 10;
        public const float PerLevel = 0.07f;
        // tỉ lệ thành công khi rèn từ cấp i lên i+1
        static readonly float[] Chance = { 1f, 0.95f, 0.9f, 0.8f, 0.7f, 0.6f, 0.5f, 0.45f, 0.4f, 0.35f };

        public static float SuccessChance(int level) { return level >= MaxLevel ? 0f : Chance[Mathf.Clamp(level, 0, MaxLevel - 1)]; }

        /// <summary>Xác suất rớt 1 cấp nếu thất bại.</summary>
        public static float DropChance(int level) { return level >= 8 ? 1f : (level >= 5 ? 0.3f : 0f); }

        public static int Cost(ItemData it, int level)
        {
            float basePrice = Mathf.Max(200f, it.price > 0 ? it.price : 400f * it.tier);
            return Mathf.RoundToInt((60f + basePrice * 0.12f) * (1f + level * 0.55f) * (1f + level * level * 0.04f) / 10f) * 10;
        }

        /// <summary>Chỉ số sau khi rèn: gốc x (1 + 7%/cấp), mỗi cấp tối thiểu +1 nếu chỉ số gốc khác 0.</summary>
        public static int Stat(int baseValue, int level)
        {
            if (baseValue == 0 || level <= 0) return baseValue;
            return Mathf.Max(baseValue + level, Mathf.RoundToInt(baseValue * (1f + PerLevel * level)));
        }

        public static Color LevelColor(int level)
        {
            if (level >= 10) return new Color(1f, 0.35f, 0.25f, 1f);
            if (level >= 7) return new Color(1f, 0.7f, 0.2f, 1f);
            if (level >= 4) return new Color(0.75f, 0.55f, 1f, 1f);
            return new Color(0.6f, 0.9f, 1f, 1f);
        }

        /// <summary>Chuỗi chỉ số có tính cấp rèn: "+42 ATK" / "+12 DEF +40 HP".</summary>
        public static string StatsText(ItemData it, int level)
        {
            string s = "";
            if (it.atk != 0) s += "+" + Stat(it.atk, level) + " ATK ";
            if (it.def != 0) s += "+" + Stat(it.def, level) + " DEF ";
            if (it.hp != 0) s += "+" + Stat(it.hp, level) + " HP ";
            if (it.manaPerSecond > 0f) s += "+" + it.ManaGainPct + "% Mana gain";
            return s.Trim();
        }
    }
}
