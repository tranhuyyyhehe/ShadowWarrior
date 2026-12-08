using UnityEngine;

namespace ShadowWarrior
{
    public static class RewardCalculator
    {
        static int RoundHalfUp(float v) { return Mathf.FloorToInt(v + 0.5f); }

        /// <summary>Thưởng thô của 1 quái (chưa nhân hệ số thắng/thua/chơi lại).</summary>
        public static void KillValue(GameConfig c, int level, EnemyType type, bool elite, out float exp, out float gold)
        {
            float e = c.expPerKillBase + c.expPerKillPerLevel * (Mathf.Max(1, level) - 1);
            float g = c.goldPerKillBase + c.goldPerKillPerLevel * (Mathf.Max(1, level) - 1);
            float m;
            switch (type)
            {
                case EnemyType.Archer: m = 1.2f; break;
                case EnemyType.Rusher: m = 1.1f; break;
                case EnemyType.Shield: m = 1.3f; break;
                case EnemyType.Caster: m = 1.5f; break;
                case EnemyType.Ronin: m = 1.3f; break;
                case EnemyType.Spearman: case EnemyType.Monk: case EnemyType.Brawler: m = 1.15f; break;
                case EnemyType.Reaper: m = 1.25f; break;
                case EnemyType.Boss: m = c.bossRewardMultiplier; break;
                default: m = 1f; break;
            }
            if (elite && type != EnemyType.Boss) m *= 3f;
            exp = e * m; gold = g * m;
        }

        public static void Finish(GameConfig c, float rawExp, float rawGold, bool won, bool alreadyCleared, out int exp, out int gold)
        {
            float mult = (won ? c.winMultiplier : c.loseMultiplier) * (alreadyCleared ? c.replayMultiplier : 1f);
            exp = RoundHalfUp(rawExp * mult);
            gold = RoundHalfUp(rawGold * mult);
        }
    }
}
