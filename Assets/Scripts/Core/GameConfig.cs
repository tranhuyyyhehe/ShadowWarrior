using System;
using UnityEngine;

namespace ShadowWarrior
{
    [Serializable]
    public class EnemyTypeStats
    {
        public int baseHP;
        public int hpPerLevel;
        public int baseATK;
        public int atkLevelStep;   // +1 ATK mỗi atkLevelStep level (0 = không tăng)
        public int baseDEF;
        public int defLevelStep;   // +1 DEF mỗi defLevelStep level (0 = không tăng)
        public float cooldown;
        public float speed;
        public float attackRange;  // PLACEHOLDER (chưa chốt)
        public bool canBeStunned = true;  // cờ canBeStunned cho loại quái này
        public float width = 1f;          // hitbox (đơn vị Unity)
        public float height = 2f;
        public float stunImmunitySeconds = 0f;            // sau khi hết khựng, miễn khựng thêm bao lâu (vẫn nháy đỏ, vẫn mất máu)
        public bool immuneToStunWhileAttacking = false;   // đang ra đòn thì không bị khựng

        public int HP(int level) { return baseHP + hpPerLevel * (level - 1); }
        public int ATK(int level) { return baseATK + (atkLevelStep > 0 ? (level - 1) / atkLevelStep : 0); }
        public int DEF(int level) { return baseDEF + (defLevelStep > 0 ? (level - 1) / defLevelStep : 0); }
    }

    public enum SpellKind { Heal, AtkBuff, DefBuff }

    [Serializable]
    public class SpellConfig
    {
        public SpellKind kind;
        public int amount;
        public float duration;
        public float manaCost;
        public float cooldown;
        public int unlockAfterLevel;   // mở khoá sau khi thắng level này
        public bool locked;            // true = khoá hẳn, bỏ qua unlockAfterLevel
    }

    /// <summary>Mọi hằng số của game nằm ở đây.</summary>
    [Serializable]
    public class PurchasePack
    {
        public string name;
        public string priceText;   // chỉ để hiển thị, chưa mua được
    }

    public class GameConfig : ScriptableObject
    {
        public int configVersion = 0;   // builder dùng để nâng cấp giá trị mặc định khi đổi bản

        [Header("Arena")]
        public float cameraOrthoSize = 5f;
        public float groundHeightFraction = 0.18f;  // vị trí mặt đất tính từ đáy ảnh nền (nền ChatGPT mới: dải đất ~20% dưới cùng)

        [Header("Player ban đầu (ĐÃ CHỐT)")]
        public int baseHP = 100;
        public int baseATK = 12;
        public int baseDEF = 4;
        public int baseMana = 50;

        [Header("Player - di chuyển (PLACEHOLDER, chưa chốt)")]
        public float playerMoveSpeed = 5f;
        public float playerGravityScale = 3f;
        public float playerWidth = 1f;
        public float playerHeight = 2f;
        public float playerAttackRange = 1.5f;    // PLACEHOLDER

        [Header("Chiến đấu (ĐÃ CHỐT)")]
        public float attackCooldown = 0.4f;
        public float enemyHpMult = 2.75f;              // quái thường ~10-12 đòn
        public float bossHpMult = 3f;
        public float playerHitIFrames = 0.6f;          // miễn nhiễm sau khi trúng đòn
        public float playerKnockDistance = 0.7f;
        public float attackComboResetSeconds = 1.0f;   // không bấm trong 1.0s thì quay về ATTACK 1
        public float blockDamageMultiplier = 0.3f;
        public float hitStunSeconds = 0.3f;
        public int maxSimultaneousAttackers = 2;       // số quái được phép đánh cùng lúc
        public float attackRestAfterHitSeconds = 1.0f; // quái nghỉ thêm sau khi đánh trúng Player
        public float flashSeconds = 0.2f;              // nháy màu khi bị đánh
        public float shakeSeconds = 0.15f;             // rung màn hình khi Player bị đánh
        public float shakeMagnitude = 0.12f;
        public bool playerCanBeStunned = true;         // cờ canBeStunned cho Player

        [Header("Đấu 1v1 (Campaign)")]
        public int duelRoundsToWin = 2;                // thắng 2/3 hiệp
        public float duelRoundSeconds = 150f;     // 2 phút 30 giây thật mỗi hiệp
        public float duelEnemyHpMult = 3f;           // nhân thêm máu đối thủ thường (so với quái wave)
        public float duelBossHpMult = 0.4f;           // không dùng từ bản 3.12 (boss tính trong Balance.cs)
        // Đồ của người chơi mạnh lên theo chương nhanh hơn bảng chỉ số quái (bảng gốc làm cho đánh wave), nên trận 1v1
        // nhân thêm theo chương để chương sau không dễ hơn chương đầu: hệ số = 1 + growth * (chương - 1).
        public float duelChapterHpGrowth = 0.18f;
        public float duelChapterAtkGrowth = 0.1f;
        public float duelBossChapterHpGrowth = 0.12f;      // boss: chỉ tính từ chương 4 (x1.12, chương 5 x1.24)
        public float duelBossChapterAtkGrowth = 0.06f;
        public float duelFinalBossHpMult = 1.4f;          // không dùng từ bản 3.12
        public float duelBossAtkMult = 0.9f;           // không dùng từ bản 3.12
        public float duelEnemyAtkMult = 1.6f;
        public float duelEliteHpMult = 0.58f;          // Elite 1v1: tổng máu ~1.35 lần đối thủ thường (wave là 2.2 lần) để hạ được trong 1 hiệp
        public float duelEliteAtkMult = 0.8f;         // Elite 1v1: công ~1.1 lần đối thủ thường
        public float knockdownSeconds = 0.75f;         // nằm đất sau khi bị quét/vật
        public float getUpSeconds = 0.35f;
        public float crouchHeightRatio = 0.6f;

        [Header("Mana chỉ nạp khi đánh / bị đánh / đỡ (tỉ lệ Mana tối đa) - không hồi theo giây")]
        public float manaOnHitPct = 0.075f;
        public float manaOnHurtPct = 0.06f;
        public float manaOnBlockPct = 0.03f;

        [Header("Animation Player")]
        public int animFps = 12;
        public int animFrames = 8;

        [Header("Quái (ĐÃ CHỐT, trừ attackRange)")]
        public EnemyTypeStats melee = new EnemyTypeStats
        {
            baseHP = 40, hpPerLevel = 5, baseATK = 9, atkLevelStep = 2,
            baseDEF = 2, defLevelStep = 3, cooldown = 1.5f, speed = 2f, attackRange = 1.2f, width = 1f, height = 2f
        };
        public EnemyTypeStats archer = new EnemyTypeStats
        {
            baseHP = 30, hpPerLevel = 4, baseATK = 8, atkLevelStep = 2,
            baseDEF = 1, defLevelStep = 3, cooldown = 2.5f, speed = 1.8f, attackRange = 6f, width = 1f, height = 2f
        };
        public EnemyTypeStats boss = new EnemyTypeStats
        {
            baseHP = 700, hpPerLevel = 0, baseATK = 32, atkLevelStep = 0,
            baseDEF = 8, defLevelStep = 0, cooldown = 1.5f, speed = 1.8f, attackRange = 1.8f, width = 1.2f, height = 2f,      /* bản 3.19g: boss cao bằng người chơi (trước 3.4 x 2) */
            stunImmunitySeconds = 3f, immuneToStunWhileAttacking = true
        };
        public float archerStopDistance = 6f;
        public float arrowSpeed = 8f;

        [Header("Quái - placeholder hình vuông")]
        public float enemySquareSize = 1.5f;
        public float bossSizeMultiplier = 2f;

        [Header("Wave (ĐÃ CHỐT)")]
        public float spawnInterval = 1f;
        public float nextWaveDelay = 2f;
        public float bossNoticeSeconds = 2f;
        public float spawnMarginOutsideCamera = 1.5f;

        [Header("Phần thưởng (ĐÃ CHỐT)")]
        public int expPerKillBase = 15;
        public int expPerKillPerLevel = 3;
        public float goldPerKillBase = 6f;
        public float goldPerKillPerLevel = 1.5f;
        public int bossRewardMultiplier = 5;
        public float winMultiplier = 1f;
        public float loseMultiplier = 0.5f;
        public float replayMultiplier = 0.5f;

        [Header("Lên cấp (ĐÃ CHỐT)")]
        public int expToLevel1 = 100;
        public float expGrowth = 1.2f;
        public int statPointsPerLevel = 3;      // = Balance.PointsPerLevel

        [Header("Nâng chỉ số (ĐÃ CHỐT)")]
        public int hpPerPoint = 16;       // 10 -> 16. Các giá trị *PerPoint là bậc đầu (cấp 1-10); mỗi 10 cấp tăng thêm (Balance.AtkPerPoint...)
        public int atkPerPoint = 2;
        public int defPerPoint = 1;
        public int manaPerPoint = 5;
        public int resetStatsCost = 100;

        [Header("Shop (ĐÃ CHỐT)")]
        public float sellRatio = 0.5f;

        [Header("Phép 1/2/3 (ĐÃ CHỐT; phép 3 khoá hẳn)")]
        public SpellConfig[] spells = new SpellConfig[]
        {
            new SpellConfig { kind = SpellKind.Heal,    amount = 20, duration = 0f, manaCost = 15f, cooldown = 15f, unlockAfterLevel = 5,  locked = false },
            new SpellConfig { kind = SpellKind.AtkBuff, amount = 5,  duration = 5f, manaCost = 20f, cooldown = 15f, unlockAfterLevel = 10, locked = false },
            new SpellConfig { kind = SpellKind.DefBuff, amount = 5,  duration = 5f, manaCost = 20f, cooldown = 15f, unlockAfterLevel = 0,  locked = true  }
        };

        [Header("Gói mua bằng tiền thật (CHỈ GIAO DIỆN, dữ liệu mẫu)")]
        public PurchasePack[] goldPacks = new PurchasePack[]
        {
            new PurchasePack { name = "100 Gold",  priceText = "$0.99" },
            new PurchasePack { name = "550 Gold",  priceText = "$4.99" },
            new PurchasePack { name = "1200 Gold", priceText = "$9.99" }
        };
        public PurchasePack[] statPointPacks = new PurchasePack[]
        {
            new PurchasePack { name = "+3 Stat Points",  priceText = "$0.99" },
            new PurchasePack { name = "+10 Stat Points", priceText = "$2.99" },
            new PurchasePack { name = "+25 Stat Points", priceText = "$6.99" }
        };
        public PurchasePack[] statBoostPacks = new PurchasePack[]
        {
            new PurchasePack { name = "+20 HP",   priceText = "$1.99" },
            new PurchasePack { name = "+5 ATK",   priceText = "$1.99" },
            new PurchasePack { name = "+3 DEF",   priceText = "$1.99" },
            new PurchasePack { name = "+10 Mana", priceText = "$1.99" }
        };

        public EnemyTypeStats StatsFor(EnemyType t)
        {
            switch (t)
            {
                case EnemyType.Archer: return archer;
                case EnemyType.Boss: return boss;
                default: return melee;
            }
        }
    }
}
