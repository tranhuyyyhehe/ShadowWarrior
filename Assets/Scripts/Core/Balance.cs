using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>
    /// Đường cong chỉ số và phần thưởng, thay cho bảng số 50 dòng của GDD cũ.
    /// Mọi chỉ số quái tính theo số màn n (1..50, Survival có thể vượt 50) bằng đa thức bậc 2:
    /// tăng đều, không nhảy bậc giữa các chương, và tăng nhanh dần như phần lớn game nhập vai
    /// (người chơi mạnh lên theo cả điểm chỉ số lẫn bậc trang bị nên cần quái tăng nhanh hơn tuyến tính).
    /// </summary>
    public static class Balance
    {
        // ---------------------------------------------------------------- thang số "cân mắt"
        // máu quái x0.45 và sát thương người chơi gây ra x0.45 (số đòn cần hạ quái như cũ);
        // máu người chơi ~x2 (gốc + tăng theo cấp) và sát thương quái gây ra x2 (số đòn quái cần hạ mình như cũ, nhỉnh hơn chút).
        public const float EnemyHpScale = 0.45f;
        public const float PlayerDamageScale = 0.45f;
        public const float EnemyDamageScale = 2f;
        /// <summary>Hút máu tính trên sát thương trước khi co (x0.45) nhưng máu người chơi đã ~x2: nhân 2 để % hồi so với máu tối đa giữ như cũ.</summary>
        public const float HealFromDamage = 2f;

        /// <summary>Điểm chỉ số mỗi lần lên cấp: cố định 3 (GameConfig.statPointsPerLevel).</summary>
        public static int PointsForLevel(int level) { return level <= 1 ? 0 : PointsPerLevel; }
        public const int PointsPerLevel = 3;
        /// <summary>Tổng điểm chỉ số nhận được từ cấp 1 tới cấp L.</summary>
        public static int TotalPoints(int level) { return Mathf.Max(0, level - 1) * PointsPerLevel; }

        /// <summary>
        /// Bậc giá trị điểm chỉ số: mỗi 10 cấp một bậc - cấp 1-10: 0, 11-20: 1, 21-30: 2, 31-40: 3, 41-50: 4, 51-60: 5.
        /// Giá trị một điểm tăng theo bậc và áp cho MỌI điểm đã cộng (lên cấp là điểm cũ mạnh lên luôn, Reset Stats không có lợi gì thêm).
        /// </summary>
        public static int PointTier(int level) { return Mathf.Clamp((level - 1) / 10, 0, 5); }
        /// <summary>1 điểm ATK: +2 / +3 / +4 / +5 / +6 / +7.</summary>
        public static float AtkPerPoint(GameConfig c, int level) { return c.atkPerPoint + PointTier(level); }
        /// <summary>1 điểm HP: +16 / +20 / +24 / +28 / +32 / +36.</summary>
        public static float HpPerPoint(GameConfig c, int level) { return c.hpPerPoint + 4 * PointTier(level); }
        /// <summary>1 điểm DEF: +1 / +1.5 / +2 / +2.5 / +3 / +3.5.</summary>
        public static float DefPerPoint(GameConfig c, int level) { return c.defPerPoint + 0.5f * PointTier(level); }
        /// <summary>1 điểm Mana: +5 / +6 / +7 / +8 / +9 / +10.</summary>
        public static float ManaPerPoint(GameConfig c, int level) { return c.manaPerPoint + PointTier(level); }
        /// <summary>Máu tự cộng mỗi lần lên cấp L: 6 + L/5 (cấp càng cao cộng càng nhiều). Tổng tới cấp L.</summary>
        public static int AutoHp(int level) { int s = 0; for (int l = 2; l <= level; l++) s += 6 + l / 5; return s; }
        /// <summary>Mana tự cộng mỗi lần lên cấp: +1.</summary>
        public static int AutoMana(int level) { return Mathf.Max(0, level - 1); }

        // ---------------------------------------------------------------- quái gốc (đơn vị "wave")
        // Cận chiến chuẩn (Warrior). Cung thủ: máu x0.75, công x0.9, giáp x0.5.
        public static int MeleeHP(int n) { float k = Mathf.Max(0, n - 1); return Mathf.RoundToInt((45f + 9.5f * k + 0.30f * k * k) * PointCompHp(n)); }
        public static int MeleeATK(int n) { float k = Mathf.Max(0, n - 1); return Mathf.RoundToInt((10f + 1.85f * k + 0.012f * k * k) * PointCompAtk(n)); }

        /// <summary>
        /// Điểm chỉ số nhận ở cấp cao có giá trị lớn hơn (PointTier) -> người chơi "trung bình" ở màn 50 có ATK cao hơn ~55%, máu + giáp chịu đòn hơn ~43%
        /// so với điểm cố định. Quái bù ~80% phần đó (máu +1.4% / ATK +0.6% mỗi màn từ màn 6) - người chơi vẫn thấy mình mạnh lên rõ hơn, trận khó gần như cũ.
        /// </summary>
        public static float PointCompHp(int n) { return 1f + 0.014f * Mathf.Max(0, n - 5); }
        public static float PointCompAtk(int n) { return 1f + 0.006f * Mathf.Max(0, n - 5); }
        public static int MeleeDEF(int n) { float k = Mathf.Max(0, n - 1); return Mathf.RoundToInt(3f + 0.85f * k); }
        public static int ArcherHP(int n) { return Mathf.RoundToInt(MeleeHP(n) * 0.75f); }
        public static int ArcherATK(int n) { return Mathf.RoundToInt(MeleeATK(n) * 0.9f); }
        public static int ArcherDEF(int n) { return Mathf.RoundToInt(MeleeDEF(n) * 0.5f); }

        /// <summary>Boss trong chế độ đánh theo wave (Survival): bội số của quái chuẩn ở màn 10 x id.</summary>
        public static void WaveBoss(int id, float scale, out int hp, out int atk, out int def)
        {
            int n = Mathf.Clamp(id, 1, 5) * 10;
            hp = Mathf.RoundToInt(MeleeHP(n) * 8.5f * scale);
            atk = Mathf.RoundToInt(MeleeATK(n) * 1.9f * scale);
            def = Mathf.RoundToInt(MeleeDEF(n) * 1.35f * scale);
        }

        // ---------------------------------------------------------------- đấu tay đôi
        /// <summary>
        /// Hệ số máu / công đối thủ 1v1 so với quái wave: gốc (GameConfig duelEnemyHpMult / AtkMult) x tăng đều theo màn
        /// (duelChapterHpGrowth / AtkGrowth là mức tăng mỗi 10 màn, chia đều cho từng màn thay vì nhảy bậc mỗi chương).
        /// </summary>
        public static float DuelHpFactor(GameConfig c, int n) { return c.duelEnemyHpMult * (1f + c.duelChapterHpGrowth * 0.1f * Mathf.Max(0, n - 1)) * LateHp(n); }
        public static float DuelAtkFactor(GameConfig c, int n) { return c.duelEnemyAtkMult * (1f + c.duelChapterAtkGrowth * 0.1f * Mathf.Max(0, n - 1)) * LateAtk(n); }

        /// <summary>
        /// Dốc cuối game (Normal, bản 3.12c): từ màn 20 đối thủ trâu / mạnh thêm theo t² (t = (n-20)/30),
        /// tới màn 50 máu +18%, công +8%. Người chơi cuối game mạnh lên rất nhanh (gold, rèn, ngọc, phép rank 3)
        /// nên phần cuối cần dốc hơn để vẫn phải nâng đồ và đánh kỹ. Hard / Hell đã có đường riêng (Difficulty.Scale) nên không áp.
        /// </summary>
        public static float LateT(int n) { if (Difficulty.Current != Difficulty.Normal) return 0f; return Mathf.Clamp01((n - 20) / 30f); }
        public static float LateHp(int n) { float t = LateT(n); return 1f + 0.18f * t * t; }
        public static float LateAtk(int n) { float t = LateT(n); return 1f + 0.08f * t * t; }

        //                                         -   Brute Duelist Marksman Caster Final
        /// <summary>
        /// Boss = đối thủ chuẩn cùng màn x hệ số riêng. Hệ số khác nhau vì độ khó cơ chế khác nhau:
        /// Marksman đánh xa dễ bị áp sát nên cần trâu hơn; Caster dịch chuyển + gọi lính + mưa thiên thạch nên máu thấp hơn.
        /// Hệ số chốt sau khi cho bot "trung bình" và "người mới" chơi cả 50 màn: boss là trận khó nhất (thường phải thử 1-9 lần) nhưng vẫn thắng được.
        /// </summary>
        public static readonly float[] BossHp = { 1f, 0.92f, 0.95f, 0.95f, 0.51f, 1.00f };
        public static readonly float[] BossAtk = { 1f, 0.80f, 0.82f, 0.42f, 0.61f, 0.85f };
        public const float BossDef = 1.35f;

        /// <summary>Cuồng nộ khi boss sang giai đoạn mới (kiểu "enrage" của boss MMO): công x1.15 ở giai đoạn 2, x1.22 ở giai đoạn 3 (boss cuối).</summary>
        public static float EnrageAtk(int bossId, int phase) { if (bossId == 1 || bossId == 4) return 1f; return phase >= 3 ? 1.22f : (phase >= 2 ? 1.15f : 1f); }      // Brute (boss nhập môn) và Caster (giai đoạn 2 đã thêm thiên thạch đôi + loạt cầu) không tăng công

        /// <summary>Chỉ số boss 1v1 tính từ chỉ số quái chuẩn của màn (đã áp độ khó trong LevelData).</summary>
        public static void DuelBoss(GameConfig c, LevelData lv, out int hp, out int atk, out int def)
        {
            int id = Mathf.Clamp(lv.bossId, 1, 5), n = Mathf.Max(1, lv.levelNumber);
            hp = Mathf.RoundToInt(lv.meleeHP * c.enemyHpMult * DuelHpFactor(c, n) * BossHp[id]);
            atk = Mathf.RoundToInt(lv.meleeATK * DuelAtkFactor(c, n) * BossAtk[id]);
            def = Mathf.RoundToInt(lv.meleeDEF * BossDef);
        }

        // ---------------------------------------------------------------- phần thưởng
        /// <summary>Giá trị một trận thắng 1v1 tính theo màn, thay cho cách cộng dồn đội hình wave cũ (màn 10 từng cho 687 Gold còn màn 11 chỉ 235).</summary>
        public static float DuelWorth(int n) { return 6f + 0.35f * Mathf.Max(0, n - 1); }

        /// <summary>Hệ số theo loại đối thủ: thường 1, Elite 1.8, mini-boss 2.5, boss 4.</summary>
        public static float KindMult(bool boss, bool mini, bool elite) { return boss ? 4f : (mini ? 2.5f : (elite ? 1.8f : 1f)); }

        public static void DuelReward(GameConfig c, int n, bool boss, bool mini, bool elite, out float exp, out float gold)
        {
            float w = DuelWorth(n) * KindMult(boss, mini, elite);
            exp = (c.expPerKillBase + c.expPerKillPerLevel * Mathf.Max(0, n - 1)) * w;
            gold = (c.goldPerKillBase + c.goldPerKillPerLevel * Mathf.Max(0, n - 1)) * w;
        }
    }
}
