using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShadowWarrior
{
    /// <summary>Tự tạo trước khi Scene nào load, nên bấm Play từ Scene nào cũng chạy được.</summary>
    public class GameManager : MonoBehaviour
    {
        public const string HomeScene = "Home";
        public const string GameplayScene = "MainGameplay";

        static GameManager instance;

        public static GameManager I
        {
            get
            {
                if (instance == null) Create();
                return instance;
            }
        }

        public GameConfig Config { get; private set; }
        public LevelDatabase Levels { get; private set; }
        public ItemDatabase Items { get; private set; }
        public PlayerProgress Progress { get; private set; }
        public int SelectedLevel = 1;
        public bool Training { get; private set; }   // Training Mode: dùng bản sao tiến trình, không thưởng, không lưu
        PlayerProgress realProgress;

        // Giá trị Home đã hiển thị lần trước, để Home chạy hoạt ảnh tới giá trị mới sau khi về từ màn chơi.
        public int HomeShownGold = -1;
        public int HomeShownLevel = -1;
        public float HomeShownExpRatio = -1f;

        int runCounter;
        int lastRewardedRun = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap() { if (instance == null) Create(); }

        static void Create()
        {
            var go = new GameObject("GameManager");
            go.AddComponent<GameManager>();
        }

        void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            DontDestroyOnLoad(gameObject);
            // Tuỳ chọn đồ họa trong Settings (mặc định: tự đoán theo máy, khóa 60 khung hình + VSync)
            GameSettings.ApplyGraphics();

            Config = Resources.Load<GameConfig>("Config/GameConfig");
            if (Config == null)
            {
                Debug.LogError("[ShadowWarrior] Không tìm thấy Resources/Config/GameConfig. Chạy menu Shadow Warrior > Rebuild Project. Đang dùng giá trị mặc định.");
                Config = ScriptableObject.CreateInstance<GameConfig>();
            }
            Levels = LevelDatabase.Build();      // 50 level sinh từ code (GDD 2.0)
            Items = ItemCatalog.Build();         // 45 trang bị sinh từ code
            Accounts.Restore();                  // đăng nhập lần trước -> đọc save của tài khoản đó
            Progress = SaveSystem.Load() ?? new PlayerProgress();
            Progress.Normalize(Config, Items);

            ScreenFader.I.FadeFromBlack();

            Physics2D.IgnoreLayerCollision(Layers.Player, Layers.Enemy, true);
            Physics2D.IgnoreLayerCollision(Layers.Enemy, Layers.Enemy, true);
        }

        public int BeginRun() { runCounter++; return runCounter; }

        /// <summary>Trao thưởng đúng 1 lần cho mỗi lượt chơi (runId).</summary>
        public bool GrantReward(int runId, int levelNumber, float rawExp, float rawGold, int normalKills, int eliteKills, int bossKills,
                                bool won, out int exp, out int gold)
        {
            exp = 0; gold = 0;
            LastExtra = new RewardExtra();
            if (runId == lastRewardedRun) return false;
            lastRewardedRun = runId;

            int diff = Difficulty.Current;
            bool already = Progress.IsClearedAt(levelNumber, diff);
            RewardCalculator.Finish(Config, rawExp, rawGold, won, already, out exp, out gold);
            int levelBefore = Progress.level;
            Progress.AddExp(Config, exp);
            LevelData lv0 = Levels.Get(levelNumber);
            RollEliteDrops(lv0 != null ? lv0.chapter : 1, eliteKills);
            LastExtra.levelsGained = Progress.level - levelBefore;
            if (won)
            {
                LevelData data = Levels.Get(levelNumber);
                if (data != null && data.IsBossLevel) GrantBossRewards(data, already, ref gold);
                if (diff == 0) Progress.MarkCleared(levelNumber);
                else Progress.MarkClearedAt(levelNumber, diff);
            }
            Progress.gold += gold;
            Progress.RefreshUnlocks(Config);
            SaveNow();
            return true;
        }

        /// <summary>Thưởng Survival: không nhân hệ số thắng/thua; lưu wave cao nhất.</summary>
        public bool GrantSurvival(int runId, int wave, float rawExp, float rawGold, int eliteKills, int startLevel, out int exp, out int gold)
        {
            exp = 0; gold = 0;
            LastExtra = new RewardExtra();
            if (runId == lastRewardedRun) return false;
            lastRewardedRun = runId;
            exp = Mathf.FloorToInt(rawExp + 0.5f);
            gold = Mathf.FloorToInt(rawGold + 0.5f);
            int levelBefore = Progress.level;
            Progress.AddExp(Config, exp);
            RollEliteDrops(Mathf.Clamp(LevelDatabase.ChapterOf(Mathf.Clamp(startLevel, 1, 50)), 1, 5), eliteKills);
            LastExtra.levelsGained = Progress.level - levelBefore;
            Progress.gold += gold;
            if (wave > Progress.survivalBest) { Progress.survivalBest = wave; LastExtra.newBest = true; }
            SaveNow();
            return true;
        }

        public class RewardExtra
        {
            public bool newBest;
            public int levelsGained;
            public int chapterGold;
            public string weaponName = "";
            public int bossId;
            public int[] scrollChoices;      // lần đầu: chọn 1 trong các cuộn này
            public int droppedScroll = -1;   // lần sau: 25% rơi 1 cuộn
            public bool newSlot;
            public string gemText = "";     // ngọc nhận được
            public string eliteDrops = "";   // tên món rơi từ Elite (5%/Elite)
        }

        public RewardExtra LastExtra = new RewardExtra();

        /// <summary>Ngọc rơi trong màn + thưởng mốc Survival (wave 10/20/30) + boss lần đầu (1 ngọc cấp II). Gọi sau Grant*.</summary>
        public void GrantGems(System.Collections.Generic.List<int> drops, int survivalWave, bool bossFirstClear)
        {
            if (Training) return;
            var names = new System.Collections.Generic.List<string>();
            for (int i = 0; i < drops.Count; i++) { Progress.AddGem(drops[i], 1, 1); names.Add(Gems.Label(drops[i], 1)); }
            int[] milestones = { 10, 20, 30 };
            for (int m = 0; m < 3; m++)
            {
                if (survivalWave < milestones[m]) continue;
                int g = Random.Range(0, Gems.Count);
                Progress.AddGem(g, m + 1, 1); names.Add(Gems.Label(g, m + 1));
            }
            if (bossFirstClear)
            {
                int g = Random.Range(0, Gems.Count);
                Progress.AddGem(g, 2, 1); names.Add(Gems.Label(g, 2));
            }
            LastExtra.gemText = string.Join(", ", names.ToArray());
            if (names.Count > 0) SaveNow();
        }

        void RollEliteDrops(int chapter, int eliteKills)
        {
            if (eliteKills <= 0) return;
            var pool = ItemCatalog.ElitePool(Items, Mathf.Clamp(chapter, 1, 5));
            for (int k = 0; k < eliteKills; k++)
            {
                if (Random.value >= 0.05f) continue;
                var free = pool.FindAll(it => !Progress.Owns(it.id));
                if (free.Count == 0) break;
                ItemData it2 = free[Random.Range(0, free.Count)];
                Progress.ownedItems.Add(it2.id);
                LastExtra.eliteDrops += (LastExtra.eliteDrops.Length > 0 ? ", " : "") + it2.displayName;
            }
        }

        void GrantBossRewards(LevelData data, bool alreadyCleared, ref int gold)
        {
            int boss = data.bossId;
            LastExtra.bossId = boss;
            int[] pool = Spells.BossPool(boss);
            if (!alreadyCleared)
            {
                LastExtra.chapterGold = 500 * data.chapter;
                gold += LastExtra.chapterGold;
                string wid = ItemCatalog.BossWeaponId(boss);
                if (!Progress.Owns(wid)) Progress.ownedItems.Add(wid);
                ItemData w = Items.Find(wid);
                LastExtra.weaponName = w != null ? w.displayName : "";
                if (boss == 1 || boss == 2) LastExtra.newSlot = true;
            }
            if (!Progress.bossRewardsClaimed.Contains(boss))
            {
                // chọn 3 cuộn ngẫu nhiên (không trùng) từ bể phần thưởng
                var list = new System.Collections.Generic.List<int>(pool);
                var pick = new System.Collections.Generic.List<int>();
                while (pick.Count < 3 && list.Count > 0)
                {
                    int i = Random.Range(0, list.Count);
                    pick.Add(list[i]);
                    list.RemoveAt(i);
                }
                LastExtra.scrollChoices = pick.ToArray();
            }
            else if (Random.value < 0.25f)
            {
                int id = pool[Random.Range(0, pool.Length)];
                Progress.AddScroll(id, 1);
                LastExtra.droppedScroll = id;
            }
        }

        public bool ClaimBossScroll(int spellId)
        {
            if (LastExtra == null || LastExtra.scrollChoices == null) return false;
            if (System.Array.IndexOf(LastExtra.scrollChoices, spellId) < 0) return false;
            Progress.AddScroll(spellId, 1);
            if (!Progress.bossRewardsClaimed.Contains(LastExtra.bossId)) Progress.bossRewardsClaimed.Add(LastExtra.bossId);
            LastExtra.scrollChoices = null;
            SaveNow();
            return true;
        }

        // ---------- Lưu ----------
        public void SaveNow() { if (Training) return; SaveSystem.Save(Progress); }

        void OnApplicationQuit()
        {
            if (instance == this) { EndTraining(); SaveNow(); }
        }

        // ---------- Thao tác dữ liệu (mỗi thao tác tự lưu) ----------
        public bool UpgradeStat(StatKind k) { bool ok = Progress.SpendStatPoint(k); if (ok) SaveNow(); Sfx.Play(ok ? "ui_tab" : "ui_error", 0.6f); return ok; }
        public bool ResetStats() { bool ok = Progress.ResetStats(Config.resetStatsCost); if (ok) SaveNow(); return ok; }
        public bool BuyItem(ItemData item) { bool ok = Progress.Buy(item); if (ok) SaveNow(); Sfx.Play(ok ? "ui_buy" : "ui_error", 0.7f); return ok; }
        public bool SellItem(ItemData item) { bool ok = Progress.Sell(item, Config); if (ok) { SaveNow(); Sfx.Play("ui_buy", 0.6f, 0.85f); } return ok; }
        public bool EquipItem(ItemData item) { bool ok = Progress.Equip(item); if (ok) { SaveNow(); Sfx.Play("ui_equip", 0.7f); } return ok; }
        public bool UnequipSlot(ItemSlot slot) { bool ok = Progress.Unequip(slot); if (ok) { SaveNow(); Sfx.Play("ui_equip", 0.5f, 0.8f); } return ok; }
        public bool BuyScroll(int id) { bool ok = Progress.BuyScroll(id); if (ok) SaveNow(); Sfx.Play(ok ? "ui_buy" : "ui_error", 0.7f); return ok; }
        public bool UseScroll(int id) { bool ok = Progress.UseScroll(id); if (ok) SaveNow(); return ok; }
        public ForgeResult ForgeItem(ItemData item)
        {
            ForgeResult r = Progress.ForgeItem(item);
            if (r == ForgeResult.Success || r == ForgeResult.Fail || r == ForgeResult.FailDrop) SaveNow();
            return r;
        }
        public bool EquipSpell(int id, int slot) { bool ok = Progress.EquipSpell(id, slot); if (ok) SaveNow(); return ok; }
        public void UnequipSpell(int slot) { Progress.UnequipSpell(slot); SaveNow(); }

        /// <summary>Đổi tài khoản (Log in / Log out): đọc lại save của tài khoản hiện tại (chưa có thì bắt đầu mới).</summary>
        public void ReloadProgress()
        {
            EndTraining();
            Progress = SaveSystem.Load() ?? new PlayerProgress();
            Progress.Normalize(Config, Items);
            HomeShownLevel = 1;
            SaveNow();
        }

        public void NewGame()
        {
            SaveSystem.Delete();
            Progress = new PlayerProgress();
            Progress.Normalize(Config, Items);
            HomeShownLevel = 1;
        }

        /// <summary>Level 1 luôn mở; level N mở khi đã thắng level N-1.</summary>
        public bool IsLevelUnlocked(int levelNumber)
        {
            int d = Difficulty.Selected;
            if (d > 0 && !Progress.DifficultyUnlocked(d)) return false;
            if (levelNumber <= 1) return true;
            return Progress.IsClearedAt(levelNumber - 1, d);
        }

        /// <summary>Màn đã thắng ở độ khó đang chọn.</summary>
        public bool IsClearedNow(int levelNumber) { return Progress.IsClearedAt(levelNumber, Difficulty.Selected); }

        public void SetDifficulty(int d)
        {
            d = Mathf.Clamp(d, 0, 2);
            if (!Progress.DifficultyUnlocked(d)) return;
            Progress.difficulty = d;
            SaveNow();
        }

        public bool Survival { get; private set; }

        // ---------- Boss Rush: đánh liên tiếp các boss đã hạ, máu mang sang trận sau (+30%) ----------
        public bool BossRush { get; private set; }
        public int RushStage { get; private set; }
        public float RushHp { get; private set; }
        public System.Collections.Generic.List<int> RushLevels = new System.Collections.Generic.List<int>();

        /// <summary>Các màn boss đã thắng (10, 20, ...), theo thứ tự.</summary>
        public System.Collections.Generic.List<int> ClearedBossLevels()
        {
            var l = new System.Collections.Generic.List<int>();
            for (int lv = 10; lv <= 50; lv += 10) if (Progress.IsCleared(lv)) l.Add(lv);
            return l;
        }

        public void StartBossRush()
        {
            var l = ClearedBossLevels();
            if (l.Count == 0) return;
            EndTraining();
            Survival = false;
            BossRush = true;
            RushLevels = l;
            RushStage = 0;
            RushHp = 1f;
            Time.timeScale = 1f;
            SelectedLevel = l[0];
            ScreenFader.I.Load(GameplayScene);
        }

        /// <summary>Sang boss kế: máu còn lại + 30% máu tối đa.</summary>
        public void ContinueBossRush(float hpRatio)
        {
            if (!BossRush || RushStage + 1 >= RushLevels.Count) return;
            RushStage++;
            RushHp = Mathf.Clamp01(hpRatio + 0.3f);
            SelectedLevel = RushLevels[RushStage];
            Time.timeScale = 1f;
            ScreenFader.I.Load(GameplayScene);
        }

        /// <summary>Kết thúc lượt Boss Rush: lưu kỷ lục, thưởng thêm khi hạ hết. Trả về Gold thưởng.</summary>
        public int EndBossRush(int bossesBeaten)
        {
            int bonus = 0;
            if (bossesBeaten > Progress.bossRushBest) Progress.bossRushBest = bossesBeaten;
            if (bossesBeaten >= RushLevels.Count && RushLevels.Count > 0)
            {
                bonus = 800 * RushLevels.Count * RushLevels.Count;
                Progress.gold += bonus;
                Progress.bossRushClears++;
                int g = Random.Range(0, Gems.Count);
                Progress.AddGem(g, Mathf.Min(3, 1 + RushLevels.Count / 2), 1);
                LastExtra.gemText += (LastExtra.gemText.Length > 0 ? ", " : "") + Gems.Label(g, Mathf.Min(3, 1 + RushLevels.Count / 2));
            }
            SaveNow();
            return bonus;
        }

        public void StartSurvival()
        {
            EndTraining();
            BossRush = false;
            Time.timeScale = 1f;
            Survival = true;
            SelectedLevel = 1;
            ScreenFader.I.Load(GameplayScene);
        }

        public void GoHome()
        {
            Survival = false;
            BossRush = false;
            EndTraining();
            Time.timeScale = 1f;
            ScreenFader.I.Load(HomeScene);
        }

        /// <summary>Vào Training: bản sao tiến trình với mọi trang bị và phép (rank 3), mở đủ 4 ô phép. Tiến trình thật được giữ nguyên.</summary>
        public void StartTraining()
        {
            Survival = false;
            BossRush = false;
            Time.timeScale = 1f;
            if (!Training)
            {
                realProgress = Progress;
                var t = JsonUtility.FromJson<PlayerProgress>(JsonUtility.ToJson(realProgress));
                t.Normalize(Config, Items);
                t.level = PlayerProgress.LevelCap;
                for (int i = 1; i <= 20; i++) t.MarkCleared(i);
                t.ownedItems.Clear();
                foreach (ItemData it in Items.items) t.ownedItems.Add(it.id);
                t.learnedIds.Clear(); t.learnedRanks.Clear();
                foreach (SpellDef d in Spells.Active) { t.learnedIds.Add((int)d.id); t.learnedRanks.Add(Spells.MaxRank); }
                if (t.spellSlots.TrueForAll(x => x < 0))
                {
                    t.spellSlots[0] = (int)SpellId.SlashWave; t.spellSlots[1] = (int)SpellId.Heal;
                    t.spellSlots[2] = (int)SpellId.AtkBuff; t.spellSlots[3] = (int)SpellId.StunBolt;
                }
                Progress = t;
                t.allGemsMode = true;
                Training = true;
            }
            SelectedLevel = 1;
            ScreenFader.I.Load(GameplayScene);
        }

        void EndTraining()
        {
            if (!Training) return;
            Training = false;
            if (realProgress != null) Progress = realProgress;
            realProgress = null;
        }

        public void StartLevel(int levelNumber)
        {
            if (!IsLevelUnlocked(levelNumber)) return;
            EndTraining();
            Survival = false;
            BossRush = false;
            Time.timeScale = 1f;
            SelectedLevel = levelNumber;
            ScreenFader.I.Load(GameplayScene);
        }
    }
}
