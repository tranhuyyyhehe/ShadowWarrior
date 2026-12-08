using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>Độ cao của đòn: High (ngồi né được), Mid (đỡ đứng hay ngồi đều chặn), Low (chỉ đỡ ngồi mới chặn).</summary>
    public enum AttackHeight { High, Mid, Low }

    /// <summary>Đòn của Player theo hướng bấm (1 nút đánh).</summary>
    public enum PlayerMove { None, Combo1, Combo2, Finisher, Thrust, BackSlash, Sweep, Throw }

    /// <summary>Thông số một đòn: hệ số sát thương, tầm, thời lượng, khoảnh khắc trúng, độ cao, hiệu ứng.</summary>
    public struct MoveSpec
    {
        public float dmg, range, duration, hitFrac, knockback, stepX, hop;
        public AttackHeight height;
        public bool knockdown;
        public string anim;

        public static MoveSpec Of(PlayerMove m)
        {
            var s = new MoveSpec { dmg = 1f, range = 1f, duration = 0.4f, hitFrac = 0.45f, height = AttackHeight.Mid, anim = "Attack1" };
            switch (m)
            {
                case PlayerMove.Finisher: s.dmg = 1.45f; s.range = 1.15f; s.duration = 0.55f; s.hitFrac = 0.5f; s.knockback = 1.6f; s.stepX = 0.35f; s.anim = "Heavy"; break;
                case PlayerMove.Thrust: s.dmg = 1.15f; s.range = 1.45f; s.duration = 0.48f; s.hitFrac = 0.45f; s.knockback = 0.6f; s.stepX = 1.1f; s.anim = "Thrust"; break;
                case PlayerMove.BackSlash: s.dmg = 0.85f; s.range = 1.1f; s.duration = 0.45f; s.hitFrac = 0.5f; s.stepX = -0.9f; s.hop = 3.5f; s.height = AttackHeight.High; s.anim = "Rising"; break;
                case PlayerMove.Sweep: s.dmg = 0.9f; s.range = 1.25f; s.duration = 0.5f; s.hitFrac = 0.42f; s.knockdown = true; s.height = AttackHeight.Low; s.stepX = 0.3f; s.anim = "Sweep"; break;
                case PlayerMove.Throw: s.dmg = 1.6f; s.range = 1.2f; s.duration = 0.7f; s.hitFrac = 0.55f; s.knockdown = true; s.anim = "Throw"; break;
                case PlayerMove.Combo2: s.anim = "Attack2"; break;
            }
            return s;
        }
    }

    /// <summary>
    /// Lối đánh riêng của từng loại vũ khí (cộng thêm vào ATK / tốc độ / tầm của chính món đồ).
    /// comboLen: số đòn của combo bấm liên tục (đòn cuối là Finisher). hits: số nhát mỗi đòn theo hướng.
    /// </summary>
    public struct WeaponStyle
    {
        public int comboLen, hits;
        public float moveDur, thrustStep, thrustRange, sweepRange, throwRange, throwDmg;
        /// <summary>Hệ số sát thương mỗi nhát của loại vũ khí (bù cho số nhát / tốc độ đánh). Đo bằng Tools/PlayTest -mode bench.</summary>
        public float dmgScale;
        /// <summary>Vũ khí tầm xa (xích liềm): đối thủ đứng gần hơn khoảng này chỉ nhận closeDmg sát thương. 0 = không áp dụng.</summary>
        public float closeRange, closeDmg;
        public bool bothSides, guardBreak, staggerAll, finisherKnockdown;
        public string blurb;

        public static WeaponStyle For(WeaponKind k)
        {
            var s = new WeaponStyle { comboLen = 3, hits = 1, moveDur = 1f, thrustStep = 1.1f, thrustRange = 1f, sweepRange = 1f, throwRange = 1.25f, throwDmg = 1f, dmgScale = 1f };
            switch (k)
            {
                case WeaponKind.Dagger:
                    s.comboLen = 4; s.hits = 2; s.moveDur = 0.75f; s.thrustStep = 1.6f; s.dmgScale = 0.6f;      // 0.56 -> 0.6 (dao găm tốn nhiều lần thử boss nhất trong đợt bot chơi thử)
                    s.blurb = "Twin daggers: every strike hits twice, 4-hit combo, fastest moves and a long dash stab, short reach, light hits (60% damage each)";
                    break;
                case WeaponKind.Spear:
                    s.moveDur = 1.08f; s.thrustStep = 1.4f; s.thrustRange = 1.3f; s.sweepRange = 1.3f; s.dmgScale = 1.06f;
                    s.blurb = "Spear: long thrusting reach (second only to the chain-sickle), the lunge pierces a whole line, a bit slow";
                    break;
                case WeaponKind.Greatsword:
                    s.comboLen = 2; s.moveDur = 1.18f; s.guardBreak = true; s.staggerAll = true; s.finisherKnockdown = true; s.dmgScale = 1.3f;
                    s.blurb = "Odachi: slow, crushing hits (130% damage each), 2-hit combo, every hit staggers and breaks guard";
                    break;
                case WeaponKind.Staff:
                    s.hits = 2; s.bothSides = true;
                    s.blurb = "Bo staff: longer reach than a sword, every attack spins, hits twice and hits both sides";
                    break;
                case WeaponKind.Kusarigama:
                    // quăng đầu liềm ra xa rồi điều khiển bằng xích: tầm rất dài, đổi lại đòn chậm, nhẹ, đứng yên khi đánh, yếu khi bị áp sát
                    s.throwRange = 3.4f; s.thrustStep = 0f; s.thrustRange = 1.1f; s.sweepRange = 0.85f; s.moveDur = 1.1f;
                    s.dmgScale = 1f; s.closeRange = 1.1f; s.closeDmg = 0.8f;   // 0.75 -> 0.8: bot người mới kẹt ở boss màn 10 / 20 / 40
                    // rút gọn (câu cũ ~260 ký tự bị cụt trên thẻ Shop), giữ đủ ý
                    s.blurb = "Chain-sickle: longest reach of all, a long chain grab, every hit shoves the foe back. Slow, no lunge step, -10% move speed, 80% damage up close";
                    break;
                case WeaponKind.Gloves:
                    s.comboLen = 5; s.moveDur = 0.85f; s.hits = 2; s.throwDmg = 1.5f; s.finisherKnockdown = true; s.dmgScale = 0.72f;
                    s.blurb = "Gauntlets: rapid 5-hit combo, double-hit moves, brutal throws, uppercut finisher knocks down, very short reach, 72% damage per hit";
                    break;
                case WeaponKind.Boss:
                    s.blurb = "Boss weapon: balanced 3-hit combo";
                    break;
                default:
                    s.blurb = "Katana: balanced 3-hit combo, all-round reach and speed";
                    break;
            }
            return s;
        }
    }

    public enum EliteSkillId { None, ShadowDash, GroundSpikes, ShurikenVolley, BloodRage, ParryStance, LeapSlam, SoulDrain, BlinkStrike }

    /// <summary>Đối thủ của từng level Campaign (đấu 1v1).</summary>
    public static class DuelRoster
    {
        public static EnemySpawn OpponentFor(LevelData lv)
        {
            if (lv == null) return new EnemySpawn(EnemyType.Melee);
            if (lv.IsBossLevel) return new EnemySpawn(EnemyType.Boss);
            int c = lv.chapter, p = lv.position;
            // mỗi màn 1..9 của chương: loại đối thủ (bản 3.6 thêm 5 loại mới, mỗi chương giới thiệu 1-2 loại)
            EnemyType[][] table =
            {
                new[] { EnemyType.Melee, EnemyType.Melee, EnemyType.Brawler, EnemyType.Melee, EnemyType.Brawler, EnemyType.Melee, EnemyType.Rusher, EnemyType.Brawler, EnemyType.Rusher },
                new[] { EnemyType.Melee, EnemyType.Rusher, EnemyType.Spearman, EnemyType.Brawler, EnemyType.Spearman, EnemyType.Rusher, EnemyType.Spearman, EnemyType.Melee, EnemyType.Rusher },
                new[] { EnemyType.Shield, EnemyType.Ronin, EnemyType.Rusher, EnemyType.Spearman, EnemyType.Ronin, EnemyType.Shield, EnemyType.Ronin, EnemyType.Brawler, EnemyType.Shield },
                new[] { EnemyType.Monk, EnemyType.Reaper, EnemyType.Shield, EnemyType.Monk, EnemyType.Monk, EnemyType.Ronin, EnemyType.Reaper, EnemyType.Spearman, EnemyType.Monk },
                new[] { EnemyType.Reaper, EnemyType.Ronin, EnemyType.Monk, EnemyType.Shield, EnemyType.Reaper, EnemyType.Spearman, EnemyType.Brawler, EnemyType.Rusher, EnemyType.Ronin },
            };
            EnemyType t = table[Mathf.Clamp(c, 1, 5) - 1][Mathf.Clamp(p, 1, 9) - 1];
            var sp = new EnemySpawn(t);
            if (p == 5 || p == 9)
            {
                sp.elite = true;
                sp.mod = (EliteMod)(1 + (lv.levelNumber * 7 + c) % 4);
                sp.miniBoss = p == 5;      // màn giữa chương: mini-boss có tên riêng
            }
            return sp;
        }

        /// <summary>Tên mini-boss giữa chương (màn 5, 15, 25, 35, 45).</summary>
        public static string MiniBossName(int chapter)
        {
            switch (chapter)
            {
                case 1: return "Kaito the Iron Fist";
                case 2: return "Hayato the Spear Saint";
                case 3: return "Goro the Mountain Ronin";
                case 4: return "Master Shen";
                default: return "Akane the Chain Reaper";
            }
        }

        /// <summary>Chiêu riêng của mini-boss.</summary>
        public static EliteSkillId MiniBossSkill(int chapter)
        {
            switch (chapter)
            {
                case 1: return EliteSkillId.BloodRage;
                case 2: return EliteSkillId.ShadowDash;
                case 3: return EliteSkillId.GroundSpikes;
                case 4: return EliteSkillId.ParryStance;
                default: return EliteSkillId.BlinkStrike;
            }
        }

        public static string TypeName(EnemyType t)
        {
            switch (t)
            {
                case EnemyType.Rusher: return "Blade Dancer";
                case EnemyType.Shield: return "Iron Guard";
                case EnemyType.Archer: return "Archer";
                case EnemyType.Caster: return "Caster";
                case EnemyType.Boss: return "Boss";
                case EnemyType.Spearman: return "Spearman";
                case EnemyType.Ronin: return "Odachi Ronin";
                case EnemyType.Monk: return "Bo Monk";
                case EnemyType.Reaper: return "Chain Reaper";
                case EnemyType.Brawler: return "Brawler";
                default: return "Warrior";
            }
        }

        public static string ModName(EliteMod m)
        {
            switch (m)
            {
                case EliteMod.Swift: return "Swift";
                case EliteMod.Armored: return "Armored";
                case EliteMod.Vampiric: return "Vampiric";
                case EliteMod.Explosive: return "Blazing";
            }
            return "";
        }

        public static string DisplayName(EnemySpawn sp, LevelData lv)
        {
            if (sp.type == EnemyType.Boss) return LevelDatabase.BossName(lv != null ? lv.bossId : 1);
            if (sp.miniBoss && lv != null) return MiniBossName(lv.chapter);
            string n = TypeName(sp.type);
            if (sp.elite) n = "Elite " + (ModName(sp.mod).Length > 0 ? ModName(sp.mod) + " " : "") + n;
            return n;
        }

        /// <summary>
        /// Skill riêng của Elite từ chương 2: 8 trận Elite (level 15,19,25,29,35,39,45,49) mỗi trận 1 skill khác nhau.
        /// None = chương 1 hoặc không phải Elite.
        /// </summary>
        public static EliteSkillId EliteSkillFor(LevelData lv, EnemySpawn sp)
        {
            if (lv == null || sp == null || !sp.elite) return EliteSkillId.None;
            if (sp.miniBoss) return MiniBossSkill(lv.chapter);
            if (lv.chapter < 2 && Difficulty.Current == 0) return EliteSkillId.None;      // Hard / Hell: Elite chương 1 cũng có chiêu
            int idx = (lv.chapter - 2) * 2 + (lv.position >= 9 ? 1 : 0);
            return (EliteSkillId)(1 + Mathf.Abs(idx) % 8);
        }

        public static string EliteSkillName(EliteSkillId s)
        {
            switch (s)
            {
                case EliteSkillId.ShadowDash: return "Shadow Dash";
                case EliteSkillId.GroundSpikes: return "Ground Spikes";
                case EliteSkillId.ShurikenVolley: return "Shuriken Volley";
                case EliteSkillId.BloodRage: return "Blood Rage";
                case EliteSkillId.ParryStance: return "Parry Stance";
                case EliteSkillId.LeapSlam: return "Leap Slam";
                case EliteSkillId.SoulDrain: return "Soul Drain";
                case EliteSkillId.BlinkStrike: return "Blink Strike";
            }
            return "";
        }

        public static string EliteSkillHint(EliteSkillId s)
        {
            switch (s)
            {
                case EliteSkillId.ShadowDash: return "dashes through you from range - block it";
                case EliteSkillId.GroundSpikes: return "spikes erupt under you - move away";
                case EliteSkillId.ShurikenVolley: return "throws shuriken high - crouch to dodge";
                case EliteSkillId.BloodRage: return "enrages at low HP: faster and stronger";
                case EliteSkillId.ParryStance: return "glowing blue stance - don't attack, it counters";
                case EliteSkillId.LeapSlam: return "leaps and slams low - block low (S + right mouse)";
                case EliteSkillId.SoulDrain: return "channels a heal - hit it to interrupt";
                case EliteSkillId.BlinkStrike: return "teleports behind you - turn and block";
            }
            return "";
        }

        /// <summary>Độ khó AI theo chương/vị trí: 0 (dễ) .. 1 (khó).</summary>
        public static float Skill(LevelData lv, bool elite)
        {
            if (lv == null) return 0.3f;
            float s = (lv.levelNumber - 1) / 49f;
            if (elite) s += 0.12f;
            // Hard / Hell: AI đọc đòn và phản xạ tốt hơn hẳn ngay từ màn đầu
            return Mathf.Clamp01(0.08f + s * 0.85f + Difficulty.SkillBonus);
        }
    }
}
