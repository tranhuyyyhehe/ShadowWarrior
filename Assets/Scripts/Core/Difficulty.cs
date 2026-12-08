using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>
    /// Độ khó Campaign: Normal (0), Hard (1), Hell (2). Mỗi mức có tiến độ 50 màn riêng.
    /// Hard mở khi thắng màn 50 Normal, Hell mở khi thắng màn 50 Hard.
    /// Hard / Hell không nhân chỉ số màn tương ứng (màn 1 Hard sẽ quá dễ với nhân vật cuối game) mà lấy chỉ số
    /// màn 50 Normal làm gốc rồi tăng dần theo màn: Hard x0.95 -> x1.5, Hell x1.4 -> x1.7 (bản 3.12; ATK theo f^0.7, DEF theo căn bậc hai).
    /// AI đọc đòn tốt hơn (+0.22 / +0.38 kỹ năng), Elite chương 1 cũng có chiêu, thưởng EXP / Gold lớn hơn.
    /// </summary>
    public static class Difficulty
    {
        public const int Normal = 0, Hard = 1, Hell = 2;
        public static readonly string[] Names = { "Normal", "Hard", "Hell" };

        /// <summary>Độ khó đang chọn (theo save), dùng cho giao diện.</summary>
        public static int Selected
        {
            get
            {
                var gm = GameManager.I;
                return gm != null && gm.Progress != null ? Mathf.Clamp(gm.Progress.difficulty, 0, 2) : 0;
            }
        }

        /// <summary>Độ khó áp vào trận đang chơi: chỉ Campaign (Survival / Boss Rush / Training luôn Normal).</summary>
        public static int Current
        {
            get
            {
                var gm = GameManager.I;
                if (gm == null || gm.Progress == null || gm.Survival || gm.BossRush || gm.Training) return 0;
                return Mathf.Clamp(gm.Progress.difficulty, 0, 2);
            }
        }

        public static float SkillBonus { get { int d = Current; return d == Hard ? 0.22f : (d == Hell ? 0.38f : 0f); } }

        public static Color ColorOf(int d)
        {
            return d == Hard ? new Color(1f, 0.6f, 0.2f, 1f) : (d == Hell ? new Color(1f, 0.25f, 0.22f, 1f) : new Color(0.62f, 0.88f, 0.55f, 1f));
        }

        /// <summary>Hệ số chỉ số (so với màn 50 Normal) cho màn n ở độ khó d.</summary>
        public static float Scale(int d, int n)
        {
            float t = Mathf.Clamp01((n - 1) / 49f);
            if (d == Hard) return Mathf.Lerp(0.95f, 1.5f, t);    // người chơi đã kẹt cấp 60, chỉ mạnh thêm nhờ rèn / ngọc nên Hard / Hell tăng chậm
            if (d == Hell) return Mathf.Lerp(1.4f, 1.7f, t);
            return 1f;
        }

        /// <summary>Hệ số thưởng EXP / Gold (tính trên giá trị màn 50 Normal).</summary>
        public static float RewardMult(int d, int n)
        {
            float t = Mathf.Clamp01((n - 1) / 49f);
            if (d == Hard) return Mathf.Lerp(1.5f, 2.6f, t);      // thưởng gốc tính theo công thức mượt (thấp hơn đội hình màn 50 cũ) nên nâng hệ số
            if (d == Hell) return Mathf.Lerp(3.0f, 4.8f, t);
            return 1f;
        }

        /// <summary>Bản sao LevelData với chỉ số đã nâng theo độ khó (Normal trả về chính nó).</summary>
        public static LevelData Apply(LevelDatabase db, LevelData lv, int d)
        {
            if (lv == null || d == Normal || db == null) return lv;
            LevelData top = db.Get(50);
            if (top == null) return lv;
            // HP tăng đủ hệ số, ATK tăng chậm hơn (f^0.7) để trận dài và căng chứ không bị hạ trong 2-3 đòn, DEF theo căn bậc hai
            float f = Scale(d, lv.levelNumber), fa = Mathf.Pow(f, 0.7f), fd = Mathf.Sqrt(f);
            var c = new LevelData
            {
                levelNumber = lv.levelNumber, chapter = lv.chapter, position = lv.position, bossId = lv.bossId, waves = lv.waves,
                meleeHP = Mathf.RoundToInt(top.meleeHP * f), meleeATK = Mathf.RoundToInt(top.meleeATK * fa), meleeDEF = Mathf.RoundToInt(top.meleeDEF * fd),
                archerHP = Mathf.RoundToInt(top.archerHP * f), archerATK = Mathf.RoundToInt(top.archerATK * fa), archerDEF = Mathf.RoundToInt(top.archerDEF * fd),
            };
            if (lv.IsBossLevel)
            {
                // boss chương c lấy chỉ số boss cuối làm gốc, boss chương đầu yếu hơn (DuelManager còn nhân thêm theo chương)
                float bc = 0.72f + 0.04f * lv.chapter;
                // chỉ số boss 1v1 tính từ quái chuẩn của màn (Balance.DuelBoss) nên chỉ cần giữ boss wave cho đủ dữ liệu
                Balance.WaveBoss(5, bc * f, out c.bossHP, out c.bossATK, out c.bossDEF);
            }
            return c;
        }
    }
}
