using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShadowWarrior
{
    // 5 loại cuối thêm ở bản 3.6 (đặt cuối để không lệch số của save / dữ liệu cũ): dùng vũ khí giống người chơi
    public enum EnemyType { Melee, Archer, Boss, Rusher, Shield, Caster, Spearman, Ronin, Monk, Reaper, Brawler }
    public enum EliteMod { None, Swift, Armored, Vampiric, Explosive }

    [Serializable]
    public class EnemySpawn
    {
        public EnemyType type;
        public bool elite;
        public EliteMod mod;
        public bool miniBoss;          // mini-boss giữa chương (màn x5): Elite có tên riêng, to và trâu hơn, có chiêu riêng
        public EnemySpawn() { }
        public EnemySpawn(EnemyType t) { type = t; }
    }

    [Serializable]
    public class WaveData
    {
        public List<EnemySpawn> enemies = new List<EnemySpawn>();

        public bool HasBoss()
        {
            for (int i = 0; i < enemies.Count; i++)
                if (enemies[i].type == EnemyType.Boss) return true;
            return false;
        }
    }

    [Serializable]
    public class LevelData
    {
        public int levelNumber;
        public int chapter;       // 1..5
        public int position;      // 1..10
        public int bossId;        // 0 = không có boss
        public int meleeHP, meleeATK, meleeDEF;
        public int archerHP, archerATK, archerDEF;
        public int bossHP, bossATK, bossDEF;
        public List<WaveData> waves = new List<WaveData>();

        public bool IsBossLevel { get { return bossId > 0; } }
        public int TotalEnemies { get { int n = 0; for (int i = 0; i < waves.Count; i++) n += waves[i].enemies.Count; return n; } }
    }

    /// <summary>50 level, 5 chương. Dữ liệu sinh từ code (LevelTable + quy tắc wave).</summary>
    public class LevelDatabase : ScriptableObject
    {
        public const int ChapterCount = 5;
        public const int LevelsPerChapter = 10;
        public List<LevelData> levels = new List<LevelData>();

        public LevelData Get(int levelNumber)
        {
            for (int i = 0; i < levels.Count; i++)
                if (levels[i].levelNumber == levelNumber) return levels[i];
            return null;
        }

        public bool HasLevel(int levelNumber) { return Get(levelNumber) != null; }

        public static int ChapterOf(int level) { return (level - 1) / LevelsPerChapter + 1; }
        public static int PositionOf(int level) { return (level - 1) % LevelsPerChapter + 1; }
        public static string ChapterName(int c)
        {
            switch (c)
            {
                case 1: return "Chapter 1 - Bamboo Gate";
                case 2: return "Chapter 2 - Crimson Road";
                case 3: return "Chapter 3 - Iron Bastion";
                case 4: return "Chapter 4 - Spirit Court";
                default: return "Chapter 5 - Eclipse Throne";
            }
        }
        public static string BossName(int id)
        {
            switch (id)
            {
                case 1: return "Brute";
                case 2: return "Duelist";
                case 3: return "Marksman";
                case 4: return "Caster";
                default: return "Final";
            }
        }

        // ---------- Sinh dữ liệu ----------
        static LevelDatabase cached;

        public static LevelDatabase Build()
        {
            if (cached != null) return cached;
            var db = CreateInstance<LevelDatabase>();
            for (int n = 1; n <= 50; n++) db.levels.Add(MakeLevel(n));
            cached = db;
            return db;
        }

        // Tỉ lệ loại quái theo chương: Melee, Archer, Rusher, Shield, Caster
        static readonly float[][] Ratios =
        {
            new[] { 0.75f, 0.25f, 0f, 0f, 0f },
            new[] { 0.45f, 0.20f, 0.35f, 0f, 0f },
            new[] { 0.30f, 0.15f, 0.20f, 0.35f, 0f },
            new[] { 0.25f, 0.10f, 0.15f, 0.20f, 0.30f },
            new[] { 0.20f, 0.15f, 0.20f, 0.20f, 0.25f }
        };

        static LevelData MakeLevel(int n)
        {
            int c = ChapterOf(n), p = PositionOf(n);
            var lv = new LevelData { levelNumber = n, chapter = c, position = p };
            int i = n - 1;
            int count = LevelTable.Rows[i, 0];
            lv.meleeHP = Balance.MeleeHP(n); lv.meleeATK = Balance.MeleeATK(n); lv.meleeDEF = Balance.MeleeDEF(n);      // đường cong bản 3.12 (bỏ bảng GDD cũ)
            lv.archerHP = Balance.ArcherHP(n); lv.archerATK = Balance.ArcherATK(n); lv.archerDEF = Balance.ArcherDEF(n);
            if (p == 10)
            {
                lv.bossId = c;
                Balance.WaveBoss(c, 1f, out lv.bossHP, out lv.bossATK, out lv.bossDEF);
            }

            bool boss = lv.bossId > 0;
            int normalTotal = boss ? count - 1 : count;
            int addCount = boss ? 3 : 0;
            int waveCount = p <= 2 ? 2 : (p <= 5 ? 3 : (p <= 9 ? 4 : 3));
            if (c == 1 && p <= 5) waveCount = 1;                       // giữ trải nghiệm chương 1 của bản 1.0
            else if (c == 1 && p == 6) waveCount = 2;
            else if (c == 1 && p <= 9) waveCount = p == 7 ? 3 : 4;
            int forWaves = normalTotal - addCount;
            var rng = new System.Random(n * 7919 + 13);
            int[] sizes = Split(forWaves, waveCount);
            int elitesLeft = (p == 5 || p == 9) ? (c == 5 ? 2 : 1) : 0;

            for (int w = 0; w < waveCount; w++)
            {
                var wave = new WaveData();
                bool last = w == waveCount - 1;
                FillWave(wave, sizes[w], c, rng, last ? elitesLeft : 0);
                lv.waves.Add(wave);
            }
            if (boss)
            {
                var bw = new WaveData();
                bw.enemies.Add(new EnemySpawn(EnemyType.Boss));
                FillWave(bw, 3, 1 + (c > 2 ? 1 : 0) * 0, rng, 0);
                // quái đi kèm boss dùng Melee/Archer của chương
                for (int k = 1; k < bw.enemies.Count; k++)
                    if (bw.enemies[k].type != EnemyType.Melee && bw.enemies[k].type != EnemyType.Archer) bw.enemies[k].type = EnemyType.Melee;
                lv.waves.Add(bw);
            }
            return lv;
        }

        /// <summary>Wave Survival: chỉ số lấy theo bảng level (statLevel), vượt 50 thì tăng thêm 4% mỗi cấp.</summary>
        public static LevelData MakeSurvivalLevel(int wave, int statLevel, System.Random rng)
        {
            int sl = Mathf.Clamp(statLevel, 1, 50);
            float over = 1f + 0.04f * Mathf.Max(0, statLevel - 50);
            int c = ChapterOf(sl);
            var lv = new LevelData { levelNumber = statLevel, chapter = c, position = PositionOf(sl) };
            int i = sl - 1;
            int sn = Mathf.Max(1, statLevel);      // đường cong tự tăng tiếp sau màn 50
            lv.meleeHP = Balance.MeleeHP(sn); lv.meleeATK = Balance.MeleeATK(sn); lv.meleeDEF = Balance.MeleeDEF(sn);
            lv.archerHP = Balance.ArcherHP(sn); lv.archerATK = Balance.ArcherATK(sn); lv.archerDEF = Balance.ArcherDEF(sn);
            bool boss = wave % 10 == 0;
            int size = Mathf.Min(2 + wave / 2, 14);
            var w = new WaveData();
            if (boss)
            {
                int cycle = wave / 10 - 1;
                int id = cycle % 5 + 1;
                float bs = over * (1f + 0.25f * (cycle / 5));
                lv.bossId = id;
                Balance.WaveBoss(id, bs, out lv.bossHP, out lv.bossATK, out lv.bossDEF);
                
                
                w.enemies.Add(new EnemySpawn(EnemyType.Boss));
                FillWave(w, 3, Mathf.Min(c, 2), rng, 0);
                for (int k = 1; k < w.enemies.Count; k++)
                    if (w.enemies[k].type != EnemyType.Melee && w.enemies[k].type != EnemyType.Archer) w.enemies[k].type = EnemyType.Melee;
            }
            else
            {
                int elites = wave % 5 == 0 ? 1 + wave / 15 : 0;
                FillWave(w, size, c, rng, elites);
            }
            lv.waves.Add(w);
            return lv;
        }

        static int[] Split(int total, int parts)
        {
            var a = new int[parts];
            for (int k = 0; k < parts; k++) a[k] = total / parts + (k < total % parts ? 1 : 0);
            return a;
        }

        static void FillWave(WaveData wave, int size, int chapter, System.Random rng, int elites)
        {
            float[] r = Ratios[chapter - 1];
            var list = new List<EnemyType>();
            // Số lượng theo tỉ lệ, phần dư vào Melee
            int[] cnt = new int[5];
            int used = 0;
            for (int k = 1; k < 5; k++) { cnt[k] = Mathf.FloorToInt(size * r[k] + 0.5f); used += cnt[k]; }
            cnt[0] = Mathf.Max(1, size - used);
            while (cnt[0] + cnt[1] + cnt[2] + cnt[3] + cnt[4] > size)
                for (int k = 4; k >= 0 && cnt[0] + cnt[1] + cnt[2] + cnt[3] + cnt[4] > size; k--)
                    if (cnt[k] > (k == 0 ? 1 : 0)) cnt[k]--;
            cnt[1] = Mathf.Min(cnt[1], 2); cnt[4] = Mathf.Min(cnt[4], 2);     // tối đa 2 Archer / 2 Caster cùng lúc
            int total = cnt[0] + cnt[1] + cnt[2] + cnt[3] + cnt[4];
            cnt[0] += size - total;
            EnemyType[] map = { EnemyType.Melee, EnemyType.Archer, EnemyType.Rusher, EnemyType.Shield, EnemyType.Caster };
            for (int k = 0; k < 5; k++) for (int j = 0; j < cnt[k]; j++) list.Add(map[k]);
            // trộn
            for (int k = list.Count - 1; k > 0; k--) { int j = rng.Next(k + 1); EnemyType t = list[k]; list[k] = list[j]; list[j] = t; }
            for (int k = 0; k < list.Count; k++) wave.enemies.Add(new EnemySpawn(list[k]));
            // Elite: biến các quái cận chiến/lao/khiên đầu tiên thành elite
            for (int k = 0; k < wave.enemies.Count && elites > 0; k++)
            {
                EnemySpawn s = wave.enemies[k];
                if (s.type == EnemyType.Archer || s.type == EnemyType.Caster) continue;
                s.elite = true;
                s.mod = (EliteMod)(1 + rng.Next(4));
                elites--;
            }
        }
    }
}
