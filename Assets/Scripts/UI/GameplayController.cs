using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowWarrior
{
    /// <summary>Điều phối trận đấu: HUD, Pause, kết thúc, trao thưởng (một lần), ResultScreen.</summary>
    public class GameplayController : MonoBehaviour
    {
        public PlayerController player;
        public WaveManager waves;
        public SpellController spells;
        public Sprite avatarFrame;

        enum State { Running, Won, Lost, Exited }

        State state = State.Running;
        GameManager gm;
        GameConfig cfg;
        int level, runId;
        int killNormal, killElite, killBoss;
        bool navigating;
        bool ready;
        TrainingPanel training;

        Text waveText, hpText, manaText, tallyText;
        float runExp, runGold;
        bool survival;
        // Đấu 1v1 (Campaign)
        bool duel;
        DuelManager duelMgr;
        DuelHud duelHud;
        GameObject wavePillObj;
        float playerBarX;
        LevelData levelData;
        int survivalStart;
        RectTransform hpFill, manaFill;
        TrailBar hpBar;
        SmoothBar manaBar;
        PopScale wavePop;
        BossWarning bossWarning;
        CountUp expCount, goldCount;
        const int Slots = 4;
        readonly Image[] spellGlow = new Image[Slots];
        readonly UIShake[] spellShake = new UIShake[Slots];
        readonly float[] prevCooldown = new float[Slots];
        readonly Text[] spellName = new Text[Slots];
        readonly Image[] spellIcon = new Image[Slots];
        readonly GameObject[] spellLock = new GameObject[Slots];
        // thanh máu boss
        GameObject bossBarRoot;
        RectTransform bossFill;
        Text bossName;
        EnemyController boss;
        int lastBossPhase = 1;
        GameObject pausePanel, resultPanel;
        Text resultTitle, resultExp, resultGold;
        Text goldHud;
        Transform resultBox;
        readonly Image[] spellBox = new Image[Slots];
        readonly RectTransform[] spellCdFill = new RectTransform[Slots];
        readonly Text[] spellCdText = new Text[Slots];
        int lastHp = -1, lastHpMax = -1, lastMana = -1, lastManaMax = -1;
        readonly int[] lastCd = { -1, -1, -1, -1 };
        readonly int[] lastState = { -1, -1, -1, -1 };
        // ô phép: sẵn sàng = sáng + quầng nhấp nháy, đang hồi / thiếu mana = tối
        readonly Image[] spellReady = new Image[Slots];
        readonly Image[] spellFrame = new Image[Slots];
        readonly int[] lastReady = { -1, -1, -1, -1 };
        readonly Image[] spellBack = new Image[Slots];
        Image resultTitleImg;
        /// <summary>Ảnh tiêu đề chữ cọ (Resources/UI/title_xxx), null nếu chưa có.</summary>
        static Sprite TitleArt(string key)
        {
            Texture2D t = Resources.Load<Texture2D>("UI/title_" + key);
            return t != null ? Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f) : null;
        }
        static Material brightMat;
        /// <summary>Vật liệu UI tăng sáng (Resources/Shaders/UIBright): icon phép sẵn sàng sáng hơn ảnh gốc.</summary>
        static Material BrightMat
        {
            get
            {
                if (brightMat == null)
                {
                    Shader s = Resources.Load<Shader>("Shaders/UIBright");
                    if (s != null) { brightMat = new Material(s); brightMat.SetFloat("_Boost", 1.55f); brightMat.SetFloat("_Glow", 0.05f); }
                }
                return brightMat;
            }
        }
        static readonly Color SpellDim = new Color(0.26f, 0.26f, 0.3f, 1f), FrameDim = new Color(0.5f, 0.47f, 0.47f, 1f);

        // 2 bản nhạc đấu thường, chương lẻ và chương chẵn khác nhau; sinh tồn dùng bản nhanh hơn
        static string BattleMusic(GameManager g)
        {
            if (g.Training) return "music_battle";
            return g.Survival || ((g.SelectedLevel - 1) / 10) % 2 == 1 ? "music_battle2" : "music_battle";
        }

        void Start()
        {
            gm = GameManager.I;
            cfg = gm.Config;
            Time.timeScale = GameSettings.Pace;
            Sfx.PlayMusic(BattleMusic(gm));

            if (player == null || waves == null)
            {
                Debug.LogError("[ShadowWarrior] GameplayController thiếu tham chiếu Player/WaveManager. Chạy Shadow Warrior > Rebuild Project.");
                return;
            }
            survival = gm.Survival;
            if (survival)
            {
                int hi = 0;
                for (int i = 1; i <= 50; i++) if (gm.Progress.IsCleared(i)) hi = i;
                survivalStart = Mathf.Clamp(hi / 2, 1, 40);
            }
            level = survival ? survivalStart : gm.SelectedLevel;
            LevelData data = survival ? LevelDatabase.MakeSurvivalLevel(1, survivalStart, new System.Random(1)) : Difficulty.Apply(gm.Levels, gm.Levels.Get(level), Difficulty.Current);
            if (data == null)
            {
                Debug.LogError("[ShadowWarrior] Không có dữ liệu cho Level " + level + ". Quay về Home.");
                gm.GoHome();
                return;
            }

            levelData = data;
            duel = !survival && !gm.Training;
            if (duel && data.IsBossLevel) Sfx.PlayMusic("music_boss");
            runId = gm.BeginRun();
            var zoomCam = Camera.main;
            if (zoomCam != null) zoomCam.orthographicSize = ArenaBounds.Ortho(cfg);
            var bgFit = FindFirstObjectByType<BackgroundFit>();
            if (bgFit != null) { bgFit.SetChapter(data.chapter); bgFit.Refit(); }
            ArenaAmbience.Attach(data.chapter, ArenaBounds.GroundY(cfg));
            ArenaLight.Attach(data.chapter, ArenaBounds.GroundY(cfg));      // tia sáng + vignette theo sân
            LowHpFx.Create(player);
            if (spells != null) { spells.Init(player); spells.NotEnoughMana += OnNotEnoughMana; }
            UIKit.EnsureEventSystem();
            BuildHUD();

            var cam = Camera.main;
            float x = cam != null ? ArenaBounds.Left(cam) + 2.5f : -6f;
            GameObject groundObj = GameObject.Find("Ground");
            if (groundObj != null) groundObj.transform.position = new Vector3(0f, ArenaBounds.GroundY(cfg) - 1f, 0f);
            player.transform.position = new Vector3(x, ArenaBounds.GroundY(cfg), 0f);
            GroundShadow.Attach(player.gameObject, 1.7f);

            player.Died += OnPlayerDied;
            waves.player = player;
            waves.WaveChanged += OnWaveChanged;
            waves.BossAnnounced += OnBossAnnounced;
            waves.EnemyKilled += OnEnemyKilled;
            waves.BossSpawned += OnBossSpawned;
            waves.AllWavesCleared += OnAllWavesCleared;
            ready = true;
            if (survival)
            {
                waveText.text = "Wave 1";
                waves.BeginSurvival(cfg, survivalStart);
                return;
            }
            if (gm.Training)
            {
                waves.BeginTraining(data, cfg);
                waveText.text = "Training";
                if (wavePillObj != null) wavePillObj.SetActive(false);     // bảng Training đã có tiêu đề riêng
                training = gameObject.AddComponent<TrainingPanel>();
                training.Setup(hudRoot, player, waves);
                return;
            }
            // Campaign: đấu 1v1 theo hiệp
            if (wavePillObj != null) wavePillObj.SetActive(false);
            if (tallyText != null) tallyText.gameObject.SetActive(false);
            duelHud = hudRoot.gameObject.AddComponent<DuelHud>();
            duelHud.Build(hudRoot, playerBarX);
            // 1v1: thanh máu đối thủ chiếm góc phải -> dời nút Pause sang cạnh đồng hồ
            Transform pbt = hudRoot.Find("PauseButton");
            if (pbt != null) UIKit.Place((RectTransform)pbt, new Vector2(0.5f, 1f), new Vector2(150f, -24f), new Vector2(78f, 78f));
            duelMgr = gameObject.AddComponent<DuelManager>();
            duelMgr.onMatchEnd = OnDuelEnd;
            duelMgr.Begin(player, waves, data, cfg, duelHud);
            duelHud.Track(duelMgr.Opponent);
            DuelCamera.Attach(Camera.main, player, duelMgr, ArenaBounds.GroundY(cfg));      // khung hình thu gần / dời theo trận
            StatusChips.Create(hudRoot, "EnemyStatus", new Vector2(1f, 1f), new Vector2(-(DuelHud.EnemyBarX + 30f), -128f), true,      // dưới thanh máu, không đè vòng huy hiệu
                l => { if (duelMgr != null && duelMgr.Opponent != null) duelMgr.Opponent.CollectStatus(l); });
            // HUD 1v1 dựng sau cùng: đưa lớp phủ Pause / Kết quả lên trên để chúng che đúng mọi thứ
            if (pausePanel != null) pausePanel.transform.SetAsLastSibling();
            if (resultPanel != null) resultPanel.transform.SetAsLastSibling();
            player.MoveUsed += duelHud.Toast;
            if (level <= 3) StartCoroutine(ShowControlsHint());
            if (!string.IsNullOrEmpty(duelMgr.EliteHint)) StartCoroutine(EliteHintAfterIntro("Elite skill  ·  " + duelMgr.EliteHint));
        }

        /// <summary>Gợi ý chiêu Elite hiện sau màn VS.</summary>
        IEnumerator EliteHintAfterIntro(string text)
        {
            yield return new WaitForSecondsRealtime(VersusIntro.Duration);
            if (duelHud != null) duelHud.Hint(text, 8f);
        }

        /// <summary>Hướng dẫn phím (level 1-3): một hàng ô "phím / tác dụng" dưới đồng hồ, ẩn khi pause / hết trận, mờ dần sau 14s.</summary>
        IEnumerator ShowControlsHint()
        {
            string[,] keys =
            {
                { "A / D", "Move" }, { "S", "Crouch" }, { "Right Mouse", "Block" },
                { "Left Mouse", "Attack" }, { "Toward + Atk", "Lunge / Throw" }, { "S + Atk", "Low sweep" }, { "1 - 4", "Spells" }
            };
            int n = keys.GetLength(0);
            const float W = 168f, H = 70f, Gap = 10f;
            var group = UIKit.NewRect("ControlsHint", hudRoot);
            UIKit.Place(group, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(n * (W + Gap) - Gap, H));
            var cg = group.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            for (int i = 0; i < n; i++)
            {
                Image chip = UIKit.Panel(group, "Key", new Color(0.04f, 0.02f, 0.04f, 0.82f), true);
                chip.raycastTarget = false;
                UIKit.Place(chip.rectTransform, new Vector2(0f, 0.5f), new Vector2(i * (W + Gap), 0f), new Vector2(W, H));
                Text k = UIKit.LabelAt(chip.transform, keys[i, 0], 22, TextAnchor.MiddleCenter, Palette.Gold, new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(W - 12f, 30f));
                k.fontStyle = FontStyle.Bold;
                UIKit.LabelAt(chip.transform, keys[i, 1], 19, TextAnchor.MiddleCenter, Color.white, new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(W - 12f, 28f));
            }
            float shown = 0f;
            while (group != null && shown < 14f)
            {
                bool visible = state == State.Running && (pausePanel == null || !pausePanel.activeSelf);
                cg.alpha = Mathf.MoveTowards(cg.alpha, visible ? 1f : 0f, Time.unscaledDeltaTime * 6f);
                if (visible) shown += Time.unscaledDeltaTime;
                if (state != State.Running && cg.alpha <= 0f) break;
                yield return null;
            }
            for (float a = cg != null ? cg.alpha : 0f; a > 0f && group != null; a -= Time.unscaledDeltaTime * 2f) { cg.alpha = a; yield return null; }
            if (group != null) Destroy(group.gameObject);
        }

        const string ControlsLine1 = "A/D move   S crouch (dodges high attacks)   Right mouse block (hold S to block low)";
        const string ControlsLine2 = "Left mouse attack: tap = 3-hit combo   toward enemy = lunge (throw when close)   away = rising retreat   S = low sweep   1-4 spells";

        void OnDuelEnd(bool won)
        {
            if (state != State.Running) return;
            // thưởng theo công thức mượt của màn + loại đối thủ (Balance.DuelReward),
            // không cộng dồn đội hình wave cũ nữa. Hard / Hell: lấy giá trị màn 50 rồi nhân hệ số độ khó.
            float ex = 0f, go = 0f;
            if (levelData != null)
            {
                EnemyController op = duelMgr != null ? duelMgr.Opponent : null;
                bool isBoss = levelData.IsBossLevel, mini = op != null && op.IsMiniBoss, elite = duelMgr != null && duelMgr.OpponentElite;
                int dlv = Difficulty.Current > 0 ? 50 : level;
                Balance.DuelReward(cfg, dlv, isBoss, mini, elite, out ex, out go);
                float rm = Difficulty.RewardMult(Difficulty.Current, level);
                ex *= rm; go *= rm;
            }
            float frac = won ? 1f : (duelMgr != null && duelMgr.PlayerWins > 0 ? 0.5f : 0.2f);
            runExp = ex * frac;
            runGold = go * frac;
            if (won && duelMgr != null && duelMgr.Opponent != null)
            {
                if (duelMgr.Opponent.IsBoss) killBoss = 1;
                else if (duelMgr.OpponentElite) killElite = 1;
                else killNormal = 1;
                if (!duelMgr.Opponent.IsBoss && Random.value < (duelMgr.OpponentElite ? 0.25f : 0.08f)) runGems.Add(Random.Range(0, Gems.Count));
                player.NotifyKill();
            }
            Finish(won);
        }

        readonly System.Collections.Generic.List<int> runGems = new System.Collections.Generic.List<int>();

        void OnDestroy() { Time.timeScale = 1f; Sfx.SetMuffled(false); }

        void Update()
        {
            if (!ready) return;
            if (state == State.Running && Input.GetKeyDown(KeyCode.Escape))
            {
                if (training != null && training.AnyPanelOpen) training.CloseTopPanel();
                else SetPaused(!pausePanel.activeSelf);
            }

            if (player != null)
            {
                Health h = player.Health;
                if (h.Current != lastHp || h.Max != lastHpMax)
                {
                    lastHp = h.Current; lastHpMax = h.Max;
                    hpText.text = HudBars.Numbers(lastHp, lastHpMax);
                }
                hpBar.Set(h.Max > 0 ? (float)h.Current / h.Max : 0f);
                int mn = Mathf.FloorToInt(player.Mana);
                if (mn != lastMana || player.MaxMana != lastManaMax)
                {
                    lastMana = mn; lastManaMax = player.MaxMana;
                    manaText.text = HudBars.Numbers(mn, lastManaMax);
                }
                manaBar.Set(player.MaxMana > 0 ? player.Mana / player.MaxMana : 0f, false);
            }
            UpdateSpellIcons();
            UpdateBossBar();
        }

        // ---------- Sự kiện trận ----------
        void OnWaveChanged(int current, int total)
        {
            waveText.text = total > 0 ? "Wave " + current + "/" + total : "Wave " + current;
            wavePop.Play(1.5f);
        }

        void OnBossAnnounced()
        {
            bossWarning.Play(cfg.bossNoticeSeconds);
            if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.4f, 0.15f);
        }

        void OnEnemyKilled(EnemyController e)
        {
            if (state != State.Running) return;
            if (e.IsBoss) killBoss++;
            else if (e.IsElite) killElite++;
            else killNormal++;
            if (gm.Training) return;
            float ex, go;
            RewardCalculator.KillValue(cfg, survival ? waves.StatLevel : level, e.type, e.IsElite, out ex, out go);
            runExp += ex; runGold += go;
            RewardPopup.Spawn(hudRoot, Camera.main, e.transform.position, "+" + Mathf.RoundToInt(go) + " Gold  +" + Mathf.RoundToInt(ex) + " EXP", Palette.Gold);
            float gemChance = e.IsBoss ? 0f : (e.IsElite ? 0.15f : 0.03f);
            if (Random.value < gemChance)
            {
                int g = Random.Range(0, Gems.Count);
                runGems.Add(g);
                RewardPopup.Spawn(hudRoot, Camera.main, e.transform.position + new Vector3(0f, 0.8f, 0f), Gems.Label(g, 1), Gems.Get(g).color);
            }
            if (goldHud != null) goldHud.text = Mathf.RoundToInt(runGold).ToString();
            if (tallyText != null) tallyText.text = "Gold +" + Mathf.RoundToInt(runGold) + "    EXP +" + Mathf.RoundToInt(runExp);
        }

        void OnBossSpawned(EnemyController b)
        {
            boss = b;
            bossName.text = LevelDatabase.BossName(b.BossId);
            bossBarRoot.SetActive(true);
            lastBossPhase = 1;
        }

        void UpdateBossBar()
        {
            if (bossBarRoot == null) return;
            if (boss == null) { if (bossBarRoot.activeSelf) bossBarRoot.SetActive(false); return; }
            if (boss.Dying) { bossBarRoot.SetActive(false); return; }
            UIKit.SetBar(bossFill, boss.HpRatio);
            if (boss.Brain != null && boss.Brain.Phase != lastBossPhase)
            {
                lastBossPhase = boss.Brain.Phase;
                bossName.text = LevelDatabase.BossName(boss.BossId) + "  -  Phase " + lastBossPhase;
            }
        }

        void OnAllWavesCleared() { Finish(true); }
        void OnPlayerDied(PlayerController p)
        {
            if (duel) return;                       // 1v1: DuelManager xử lý theo hiệp
            if (gm.Training) { StartCoroutine(ReloadTraining()); return; }
            Finish(false);
        }

        IEnumerator ReloadTraining()
        {
            yield return new WaitForSeconds(1.2f);
            gm.StartTraining();
        }

        int rushBonus = -1;      // Boss Rush: Gold thưởng khi hạ hết boss (-1 = lượt chưa kết thúc)

        void Finish(bool won)
        {
            if (state != State.Running) return;
            state = won ? State.Won : State.Lost;
            if (duelMgr != null) duelMgr.Stop();
            waves.Stop();
            player.InputEnabled = false;
            pausePanel.SetActive(false);
            Time.timeScale = GameSettings.Pace;

            // sao (Campaign): 1 = thắng, 2 = thắng không mất hiệp nào, 3 = thắng 2-0 và có hiệp Perfect hoặc còn >= 60% máu
            starsNow = 0; starsBonus = 0;
            if (won && duel && !gm.BossRush && duelMgr != null && Difficulty.Current == 0)
            {
                float hpr = player != null ? player.Health.Current / (float)Mathf.Max(1, player.Health.Max) : 0f;
                bool clean = duelMgr.EnemyWins == 0;
                starsNow = 1 + (clean ? 1 : 0) + (clean && (duelMgr.PerfectRounds > 0 || hpr >= 0.6f) ? 1 : 0);
                starsBefore = gm.Progress.SetStars(level, starsNow);
                if (starsNow == 3 && starsBefore < 3) { starsBonus = 20 + level * 8; gm.Progress.gold += starsBonus; }
                chestText = starsNow > starsBefore ? gm.Progress.ClaimStarChests(LevelDatabase.ChapterOf(level)) : "";
            }
            int exp, gold;
            if (survival) gm.GrantSurvival(runId, Mathf.Max(0, waves.CurrentWave - 1), runExp, runGold, killElite, survivalStart, out exp, out gold);
            else gm.GrantReward(runId, level, runExp, runGold, killNormal, killElite, killBoss, won, out exp, out gold);
            gm.GrantGems(runGems, survival ? Mathf.Max(0, waves.CurrentWave - 1) : 0, won && !survival && !string.IsNullOrEmpty(gm.LastExtra.weaponName));
            if (gm.BossRush)
            {
                bool more = won && gm.RushStage + 1 < gm.RushLevels.Count;
                if (!more) rushBonus = gm.EndBossRush(gm.RushStage + (won ? 1 : 0));
            }
            ShowResult(won, exp, gold);
        }

        int starsNow, starsBefore, starsBonus;
        string chestText = "";
        const float StarShift = 44f;

        void OnRushNext()
        {
            if (navigating) return;
            navigating = true;
            gm.ContinueBossRush(player != null ? player.Health.Current / (float)Mathf.Max(1, player.Health.Max) : 1f);
        }

        void OnRushGiveUp()
        {
            if (navigating) return;
            gm.EndBossRush(gm.RushStage + 1);
            OnHome();
        }

        void OnRushRetry()
        {
            if (navigating) return;
            navigating = true;
            gm.StartBossRush();
        }

        // ---------- Pause ----------
        void SetPaused(bool paused)
        {
            if (paused) pausePanel.transform.SetAsLastSibling();     // che cả các dòng gợi ý được tạo muộn
            pausePanel.SetActive(paused);
            Time.timeScale = paused ? 0f : GameSettings.Pace;
            Sfx.SetMuffled(paused);      // nhạc + tiếng nền bị bịt (lọc thấp) khi Pause
        }

        void OnResume() { GameSettings.Save(); SetPaused(false); }

        void OnRestart()
        {
            if (navigating) return;
            navigating = true;
            GameSettings.Save();
            state = State.Exited;     // bỏ trận đang đánh: không thưởng, chơi lại từ hiệp 1
            if (duelMgr != null) duelMgr.Stop();
            gm.StartLevel(level);
        }

        void BuildPauseVolume(Transform parent, string label, float x, float value, System.Action<float> onChange)
        {
            Image back = UIKit.Panel(parent, label + "Vol", new Color(0f, 0f, 0f, 0.45f), false);
            UIKit.Place(back.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, 238f), new Vector2(700f, 76f));
            UIKit.LabelAt(back.transform, label, 32, TextAnchor.MiddleLeft, Palette.Text, new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(130f, 60f)).raycastTarget = false;
            Text val = UIKit.LabelAt(back.transform, Mathf.RoundToInt(value * 100f) + "%", 30, TextAnchor.MiddleRight, Palette.Gold, new Vector2(1f, 0.5f), new Vector2(-20f, 0f), new Vector2(100f, 60f));
            val.raycastTarget = false;
            UIKit.MakeSlider(back.transform, new Vector2(0f, 0.5f), new Vector2(160f, 0f), new Vector2(410f, 56f), value, v => { onChange(v); val.text = Mathf.RoundToInt(v * 100f) + "%"; });
        }

        void OnExit()
        {
            if (navigating) return;
            if (survival) { Finish(false); return; }   // Survival: thoát vẫn nhận thưởng đã kiếm
            navigating = true;
            state = State.Exited;     // không nhận thưởng, không mở khoá gì
            if (duelMgr != null) duelMgr.Stop();
            gm.GoHome();
        }

        // ---------- Result ----------
        void OnNext()
        {
            if (navigating) return;
            navigating = true;
            gm.StartLevel(level + 1);
        }

        void OnRetry()
        {
            if (navigating) return;
            navigating = true;
            if (survival) gm.StartSurvival(); else gm.StartLevel(level);
        }

        void OnHome()
        {
            if (navigating) return;
            navigating = true;
            gm.GoHome();
        }

        void ShowResult(bool won, int exp, int gold)
        {
            resultPanel.transform.SetAsLastSibling();
            resultTitle.text = won ? "Victory" : "Defeat";
            Sprite tArt = TitleArt(won ? "victory" : "defeat");
            resultTitleImg.enabled = tArt != null;
            if (tArt != null) resultTitleImg.sprite = tArt;
            resultTitle.enabled = tArt == null;
            Sfx.Play(won ? "win" : "lose", 0.9f);
            resultTitle.color = won ? Palette.Gold : Palette.Red;
            resultExp.text = "EXP +0";
            resultGold.text = "Gold +0";

            GameManager.RewardExtra ex = gm.LastExtra;
            var lines = new System.Collections.Generic.List<string>();
            if (survival)
            {
                int cleared = Mathf.Max(0, waves.CurrentWave - 1);
                resultTitle.text = "Wave " + cleared;
                resultTitle.enabled = true; resultTitleImg.enabled = false;
                resultTitle.color = Palette.Gold;
                lines.Add("Waves cleared: " + cleared + "     Best: " + gm.Progress.survivalBest);
                if (gm.LastExtra.newBest) lines.Add("New record!");
            }
            if (gm.BossRush)
            {
                int n = gm.RushLevels.Count, beaten = gm.RushStage + (won ? 1 : 0);
                resultTitle.enabled = true; resultTitleImg.enabled = false;
                resultTitle.text = won && beaten >= n ? "Boss Rush Clear!" : (won ? "Boss " + beaten + " / " + n : "Boss Rush Over");
                resultTitle.color = won ? Palette.Gold : Palette.Red;
                lines.Add("Bosses defeated: " + beaten + " / " + n + "     Best: " + gm.Progress.bossRushBest);
                if (won && beaten < n) lines.Add("Next: " + LevelDatabase.BossName(gm.Levels.Get(gm.RushLevels[beaten]).bossId) + "  (your HP carries over, +30% heal)");
                if (rushBonus > 0) lines.Add("Rush clear bonus: +" + rushBonus + " gold");
            }
            if (starsNow > 0)
            {
                // hàng sao thay cho đường kẻ dưới tiêu đề; sao mới đạt được nảy lên lần lượt
                Transform dv = resultBox.Find("Divider");
                if (dv != null) dv.gameObject.SetActive(false);
                Image[] st = StarIcon.Row(resultBox, starsNow, 3, new Vector2(0.5f, 1f), new Vector2(0f, -166f), 76f, 22f);
                // dời EXP / Gold xuống nhường chỗ cho hàng sao
                foreach (string nm in new[] { "ExpIco", "GoldIco" }) { Transform ic = resultBox.Find(nm); if (ic != null) ((RectTransform)ic).anchoredPosition += new Vector2(0f, -StarShift); }
                resultExp.rectTransform.anchoredPosition += new Vector2(0f, -StarShift);
                resultGold.rectTransform.anchoredPosition += new Vector2(0f, -StarShift);
                for (int i = 0; i < st.Length; i++) StarPop.Attach(st[i], 0.35f + i * 0.28f, i < starsNow);
            }
            if (duel && duelMgr != null)
            {
                lines.Add("vs " + duelMgr.OpponentName + "     Rounds  " + duelMgr.PlayerWins + " - " + duelMgr.EnemyWins + (duelMgr.PerfectRounds > 0 ? "     Perfect x" + duelMgr.PerfectRounds : ""));
                if (starsBonus > 0) lines.Add("New 3-star clear!  Bonus +" + starsBonus + " gold");
                if (!string.IsNullOrEmpty(chestText)) lines.Add("New " + chestText);
                else if (won && starsNow > 0 && starsNow < 3) lines.Add("3 stars: win 2-0 with a Perfect round or 60%+ HP left" + (starsBefore > starsNow ? "   (best: " + starsBefore + ")" : ""));
                if (!won) lines.Add(duelMgr.PlayerWins > 0 ? "Partial reward for the round you won." : "Tip: hold S + right mouse to block low sweeps.");
            }
            if (ex.levelsGained > 0) Sfx.Play("ui_levelup", 0.8f);
            if (ex.levelsGained > 0)
            {
                int lv = gm.Progress.level;
                lines.Add("Level up!  Now Lv " + lv + "  (+" + (Balance.TotalPoints(lv) - Balance.TotalPoints(lv - ex.levelsGained)) + " stat points)");
                if (Balance.PointTier(lv) > Balance.PointTier(lv - ex.levelsGained))
                    lines.Add("New stat points are stronger: +" + Balance.AtkPerPoint(gm.Config, lv) + " ATK / +" + Balance.HpPerPoint(gm.Config, lv) + " HP / +"
                        + Balance.DefPerPoint(gm.Config, lv).ToString("0.#") + " DEF / +" + Balance.ManaPerPoint(gm.Config, lv) + " Mana each");
            }
            if (ex.chapterGold > 0) lines.Add("Chapter clear bonus: +" + ex.chapterGold + " gold");
            if (!string.IsNullOrEmpty(ex.weaponName)) lines.Add("New weapon: " + ex.weaponName);
            if (ex.newSlot) lines.Add("New spell slot unlocked!");
            if (won && level == 3) lines.Add("Free Heal scroll unlocked (root of the Spell Tree)!");
            if (won && level == 20) lines.Add("4th spell slot unlocked!");
            if (!string.IsNullOrEmpty(ex.gemText)) lines.Add("Gems: " + ex.gemText);
            if (!string.IsNullOrEmpty(ex.eliteDrops)) lines.Add("Elite drop: " + ex.eliteDrops);
            if (ex.droppedScroll >= 0) lines.Add("Scroll drop: " + Spells.Get(ex.droppedScroll).name);
            // nhiều dòng thưởng (thắng boss lần đầu): thu hẹp khoảng cách dòng để bảng không tràn khỏi màn hình
            bool hasChoicesPre = won && ex.scrollChoices != null && ex.scrollChoices.Length > 0;
            float step = lines.Count > 6 ? 32f : (lines.Count > 4 || (hasChoicesPre && lines.Count > 2) ? 36f : 44f);
            float sh = starsNow > 0 ? StarShift : 0f;
            // thẻ chọn cuộn cao hơn (hình + mô tả) -> nếu nhiều dòng thưởng thì ép dòng sát lại để bảng không vượt 1040
            if (hasChoicesPre && lines.Count > 0) step = Mathf.Max(26f, Mathf.Min(step, (1040f - ChoiceBlockH - 385f - sh) / lines.Count));
            int fs = step < 30f ? 22 : (step < 40f ? 26 : 30);
            for (int k = 0; k < lines.Count; k++)
            {
                // dòng đầu (đối thủ, tỉ số) màu nhạt; các dòng thưởng màu xanh, dòng "Level up / New" màu vàng
                string ln = lines[k];
                Color lc = k == 0 && duel ? new Color(0.85f, 0.82f, 0.76f, 1f)
                         : (ln.StartsWith("Level up") || ln.StartsWith("New") || ln.Contains("unlocked") ? Palette.Gold : new Color32(0xB8, 0xF0, 0xB0, 0xFF));
                Image row = UIKit.Panel(resultBox, "LineBg", new Color(0f, 0f, 0f, k % 2 == 0 ? 0.28f : 0.16f), false);
                row.raycastTarget = false;
                UIKit.Place(row.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -385f - sh - k * step), new Vector2(900f, step - 2f));
                Text t = UIKit.Label(resultBox, ln, fs, TextAnchor.MiddleCenter, lc);
                UIKit.Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -385f - sh - k * step), new Vector2(980f, step));
            }

            float navY = 50f;
            if (won && ex.scrollChoices != null && ex.scrollChoices.Length > 0)
            {
                Text hdr = UIKit.Label(resultBox, "Choose one spell scroll:", 36, TextAnchor.MiddleCenter, Palette.Gold);
                UIKit.Place(hdr.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, ChoiceY + ChoiceH + 10f), new Vector2(900f, 46f));
                choiceButtons.Clear();
                for (int k = 0; k < ex.scrollChoices.Length; k++)
                {
                    int sid = ex.scrollChoices[k];
                    SpellDef d = Spells.Get(sid);
                    // giữ nút thép như mọi nút khác, màu hệ chỉ ở tên phép và vạch dưới.
                    // thẻ cao hơn - hình phép to góc trái trên, tên + bậc / hệ + mana / hồi chiêu bên phải, mô tả phép ở nửa dưới
                    Button b = UIKit.MakeButton(resultBox, "", () => OnPickScroll(sid, hdr), 30);
                    float x = (k - (ex.scrollChoices.Length - 1) * 0.5f) * (ChoiceW + 14f);
                    UIKit.Place((RectTransform)b.transform, new Vector2(0.5f, 0f), new Vector2(x, ChoiceY), new Vector2(ChoiceW, ChoiceH));
                    UIKit.Skin(b, UIStyle.Bp("cell0", new Vector4(34f, 34f, 34f, 34f)));
                    Sprite art = Icons.Spell(d.id);
                    if (art != null) UIKit.SpriteImage(b.transform, "Art", art, new Vector2(0f, 1f), new Vector2(16f, -16f), new Vector2(104f, 104f)).raycastTarget = false;
                    float tx = art != null ? 132f : 20f, tw = ChoiceW - tx - 14f;
                    Text nm = UIKit.LabelAt(b.transform, d.name, 28, TextAnchor.MiddleLeft, Color.Lerp(d.SchoolColor, Color.white, 0.45f), new Vector2(0f, 1f), new Vector2(tx, -16f), new Vector2(tw, 38f));
                    UIKit.Fit(nm, 17);
                    UIKit.LabelAt(b.transform, "Tier " + d.tier + "  ·  " + d.school, 20, TextAnchor.MiddleLeft, Palette.Gold, new Vector2(0f, 1f), new Vector2(tx, -56f), new Vector2(tw, 28f));
                    UIKit.LabelAt(b.transform, "Mana " + Mathf.RoundToInt(d.mana) + "   CD " + d.cooldown.ToString("0.#") + "s", 20, TextAnchor.MiddleLeft, new Color(0.72f, 0.86f, 1f, 1f), new Vector2(0f, 1f), new Vector2(tx, -86f), new Vector2(tw, 28f));
                    Image sep = UIKit.Panel(b.transform, "Sep", new Color(1f, 1f, 1f, 0.14f), false);
                    sep.raycastTarget = false;
                    UIKit.Place(sep.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(ChoiceW - 32f, 2f));
                    Text ds = UIKit.LabelAt(b.transform, d.desc, 20, TextAnchor.UpperLeft, new Color(0.92f, 0.9f, 0.86f, 1f), new Vector2(0f, 1f), new Vector2(18f, -140f), new Vector2(ChoiceW - 36f, ChoiceH - 172f));
                    UIKit.Fit(ds, 14, 20);
                    Image line = UIKit.Panel(b.transform, "School", d.SchoolColor, false);
                    line.raycastTarget = false;
                    UIKit.Place(line.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(ChoiceW - 60f, 4f));
                    choiceButtons.Add(b);
                }
                navHidden = true;
            }
            bool hasChoices = won && ex.scrollChoices != null && ex.scrollChoices.Length > 0;
            float topH = (lines.Count > 0 ? 385f + lines.Count * step : 370f) + (starsNow > 0 ? StarShift : 0f);
            float boxH = Mathf.Min(1040f, Mathf.Max(520f, topH + (hasChoices ? ChoiceBlockH : 170f)));
            ((RectTransform)resultBox).sizeDelta = new Vector2(1040f, boxH);
            BuildNavButtons(won, navY);
            resultPanel.SetActive(true);
            expCount.Set("EXP +", 0, 0f, true);
            expCount.Set("EXP +", exp, 0.9f, false);
            goldCount.Set("Gold +", 0, 0f, true);
            goldCount.Set("Gold +", gold, 0.9f, false);
        }

        // thẻ chọn cuộn phép sau boss: đáy thẻ cách đáy bảng ChoiceY, khối chọn (thẻ + tiêu đề + lề) cao ChoiceBlockH
        const float ChoiceW = 300f, ChoiceH = 270f, ChoiceY = 44f, ChoiceBlockH = ChoiceY + ChoiceH + 70f;
        readonly System.Collections.Generic.List<Button> choiceButtons = new System.Collections.Generic.List<Button>();
        readonly System.Collections.Generic.List<GameObject> navObjects = new System.Collections.Generic.List<GameObject>();
        bool navHidden;

        void OnPickScroll(int spellId, Text header)
        {
            if (!gm.ClaimBossScroll(spellId)) return;
            Sfx.Play("heal", 0.9f);
            for (int i = 0; i < choiceButtons.Count; i++) choiceButtons[i].gameObject.SetActive(false);
            header.text = "Learned scroll: " + Spells.Get(spellId).name + "  (use it in the Spell Tree)";
            header.color = new Color32(0xB8, 0xF0, 0xB0, 0xFF);
            navHidden = false;
            for (int i = 0; i < navObjects.Count; i++) navObjects[i].SetActive(true);
        }

        void BuildNavButtons(bool won, float y)
        {
            bool hasNext = won && gm.Levels.HasLevel(level + 1);
            string[] labels;
            UnityEngine.Events.UnityAction[] actions;
            if (gm.BossRush)
            {
                bool more = won && gm.RushStage + 1 < gm.RushLevels.Count;
                if (more) { labels = new[] { "Next Boss", "Give up" }; actions = new UnityEngine.Events.UnityAction[] { OnRushNext, OnRushGiveUp }; }
                else { labels = new[] { "Rush again", "Home" }; actions = new UnityEngine.Events.UnityAction[] { OnRushRetry, OnHome }; }
            }
            else if (won)
            {
                if (hasNext) { labels = new[] { "Next", "Home" }; actions = new UnityEngine.Events.UnityAction[] { OnNext, OnHome }; }
                else { labels = new[] { "Home" }; actions = new UnityEngine.Events.UnityAction[] { OnHome }; }
            }
            else
            {
                labels = new[] { "Retry", "Home" };
                actions = new UnityEngine.Events.UnityAction[] { OnRetry, OnHome };
            }
            float total = labels.Length * 280f + (labels.Length - 1) * 40f;
            float startX = -total * 0.5f + 140f;
            for (int i = 0; i < labels.Length; i++)
            {
                Button b = UIKit.MakeButton(resultBox, labels[i], actions[i]);
                UIKit.Place((RectTransform)b.transform, new Vector2(0.5f, 0f), new Vector2(startX + i * 320f, y), new Vector2(280f, 90f));
                navObjects.Add(b.gameObject);
                if (navHidden) b.gameObject.SetActive(false);
            }
        }

        void UpdateSpellIcons()
        {
            if (spells == null) return;
            for (int i = 0; i < Slots; i++)
            {
                bool unlocked = spells.IsUnlocked(i);
                SpellDef def = spells.SpellAt(i);
                bool has = unlocked && def != null;
                float rem = has ? spells.CooldownRemaining(i) : 0f;
                float total = Mathf.Max(0.01f, spells.CooldownTotal(i));
                bool noMana = has && !spells.HasEnoughMana(i);
                int st = !unlocked ? 0 : (!has ? 3 : (noMana ? 2 : 1)) + (has ? (int)def.id * 10 : 0);
                if (st != lastState[i])
                {
                    lastState[i] = st;
                    spellBox[i].color = !unlocked ? new Color(0.55f, 0.5f, 0.5f, 1f) : (noMana ? new Color(0.35f, 0.3f, 0.3f, 1f) : Palette.Panel);
                    spellName[i].text = !unlocked ? (i == 2 ? "Clear Lv 10" : (i == 3 ? "Clear Lv 20" : "Locked")) : (!has ? "Empty" : def.name);
                    spellName[i].fontSize = 19;
                    spellName[i].enabled = !unlocked || spellName[i].enabled;
                    spellIcon[i].gameObject.SetActive(has);
                    if (spellLock[i] != null) spellLock[i].SetActive(!unlocked);
                    if (has) spellIcon[i].sprite = Icons.Spell(def.id);
                    lastReady[i] = -1;
                }
                bool cooling = has && rem > 0f;
                int ready = !has ? 0 : (cooling || noMana ? 1 : 2);
                if (ready != lastReady[i])
                {
                    // vừa hồi xong / đủ mana: icon và khung sáng lên, quầng phía sau nhấp nháy; ngược lại tối đi
                    bool justReady = ready == 2 && lastReady[i] == 1;
                    lastReady[i] = ready;
                    spellIcon[i].color = ready == 2 ? Color.white : SpellDim;
                    spellIcon[i].material = ready == 2 ? BrightMat : null;
                    if (spellBack[i] != null) spellBack[i].color = ready == 2 ? new Color(0.32f, 0.18f, 0.07f, 1f) : new Color(0.05f, 0.03f, 0.04f, 1f);
                    if (spellFrame[i] != null) spellFrame[i].color = ready == 2 ? Color.white : FrameDim;
                    if (spellReady[i] != null) spellReady[i].gameObject.SetActive(ready == 2);
                    if (justReady && spellShake[i] != null) { var pop = spellBox[i].GetComponent<PopScale>(); if (pop != null) pop.Play(1.12f); }
                }
                if (spellCdFill[i].gameObject.activeSelf != cooling) spellCdFill[i].gameObject.SetActive(cooling);
                if (cooling) UIKit.SetBar(spellCdFill[i], rem / total);
                int cdSec = cooling ? Mathf.CeilToInt(rem) : 0;
                if (cdSec != lastCd[i])
                {
                    lastCd[i] = cdSec;
                    spellCdText[i].text = cdSec > 0 ? cdSec.ToString() : "";
                }
                if (has && prevCooldown[i] > 0f && rem <= 0f) spellGlow[i].color = new Color(1f, 0.95f, 0.7f, 0.9f);
                prevCooldown[i] = rem;
                Color g = spellGlow[i].color;
                if (g.a > 0f)
                {
                    g.a = Mathf.MoveTowards(g.a, 0f, 2.2f * Time.unscaledDeltaTime);
                    spellGlow[i].color = g;
                }
            }
        }

        void BuildBossWarning(Transform root)
        {
            RectTransform holder = UIKit.NewRect("BossWarning", root);
            UIKit.Stretch(holder);
            bossWarning = holder.gameObject.AddComponent<BossWarning>();

            // Viền đỏ nhấp nháy ở 4 mép màn hình
            var edgeImgs = new Image[4];
            Vector2[] amin = { new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(1f, 0f) };
            Vector2[] amax = { new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            Vector2[] size = { new Vector2(0f, 36f), new Vector2(0f, 36f), new Vector2(36f, 0f), new Vector2(36f, 0f) };
            Vector2[] piv = { new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 0.5f), new Vector2(1f, 0.5f) };
            for (int i = 0; i < 4; i++)
            {
                Image e = UIKit.Panel(holder, "Edge" + i, new Color(0.9f, 0.1f, 0.1f, 0f), false);
                e.raycastTarget = false;
                RectTransform r = e.rectTransform;
                r.anchorMin = amin[i];
                r.anchorMax = amax[i];
                r.pivot = piv[i];
                r.sizeDelta = size[i];
                r.anchoredPosition = Vector2.zero;
                edgeImgs[i] = e;
            }

            // Thanh cảnh báo ở giữa màn hình
            Image bar = UIKit.Panel(holder, "Bar", new Color(0.05f, 0.02f, 0.02f, 0.88f), false);
            bar.raycastTarget = false;
            RectTransform br = bar.rectTransform;
            br.anchorMin = new Vector2(0f, 0.5f);
            br.anchorMax = new Vector2(1f, 0.5f);
            br.pivot = new Vector2(0.5f, 0.5f);
            br.sizeDelta = new Vector2(0f, 190f);
            br.anchoredPosition = new Vector2(0f, 40f);
            for (int i = 0; i < 2; i++)
            {
                Image line = UIKit.Panel(bar.transform, "Line" + i, Palette.Red, false);
                line.raycastTarget = false;
                RectTransform lr = line.rectTransform;
                lr.anchorMin = new Vector2(0f, i == 0 ? 1f : 0f);
                lr.anchorMax = new Vector2(1f, i == 0 ? 1f : 0f);
                lr.pivot = new Vector2(0.5f, i == 0 ? 1f : 0f);
                lr.sizeDelta = new Vector2(0f, 8f);
                lr.anchoredPosition = Vector2.zero;
            }
            Text label = UIKit.Label(bar.transform, "WARNING - BOSS", 100, TextAnchor.MiddleCenter, new Color32(0xFF, 0x4A, 0x3A, 0xFF));
            UIKit.Stretch(label.rectTransform);

            bossWarning.bar = br;
            bossWarning.edges = edgeImgs;
            bossWarning.label = label;
            holder.gameObject.SetActive(false);
        }

        void OnNotEnoughMana(int i)
        {
            if (i >= 0 && i < Slots && spellShake[i] != null) spellShake[i].Play(0.28f, 12f);
            Sfx.Play("mana_empty", 0.7f);      // báo hết mana bằng tiếng xì rỗng
        }

        void BuildSpellIcons(Transform root)
        {
            Sprite slotSp = UIStyle.Hud("slot");
            // 4 ô phép dồn vào góc phải dưới;
            // khi nhân vật đứng sau thì cả dãy mờ đi (SpellBarFade)
            RectTransform bar = UIKit.NewRect("SpellBar", root);
            bar.anchorMin = bar.anchorMax = new Vector2(1f, 0f);
            bar.pivot = new Vector2(1f, 0f);
            bar.sizeDelta = new Vector2(Slots * 104f + 28f, 136f);
            bar.anchoredPosition = new Vector2(-18f, 10f);
            Image plate = UIKit.Panel(bar, "Plate", new Color(0.03f, 0.01f, 0.02f, 0.8f), false);
            plate.raycastTarget = false;
            UIKit.Stretch(plate.rectTransform);
            var fade = bar.gameObject.AddComponent<SpellBarFade>();
            fade.Init(bar, player, waves);
            for (int i = 0; i < Slots; i++)
            {
                // quầng vàng nhấp nháy sau ô khi phép dùng được
                Image rg = UIKit.Panel(bar, "Ready" + (i + 1), new Color(1f, 0.78f, 0.25f, 1f), false);
                rg.sprite = UIStyle.Glow; rg.raycastTarget = false;
                UIKit.Place(rg.rectTransform, new Vector2(0f, 0f), new Vector2(14f + i * 104f - 63f, 10f - 62f), new Vector2(220f, 240f));
                var rgp = rg.gameObject.AddComponent<GlowPulse>(); rgp.min = 0.7f; rgp.max = 1f; rgp.speed = 3.2f;
                rg.gameObject.SetActive(false);
                spellReady[i] = rg;
                Image box = UIKit.Panel(bar, "Spell" + (i + 1), Color.white, slotSp == null);
                if (slotSp != null) { box.sprite = slotSp; box.type = Image.Type.Simple; }
                else box.color = Palette.Panel;
                UIKit.Place(box.rectTransform, new Vector2(0f, 0f), new Vector2(14f + i * 104f, 10f), new Vector2(94f, 116f));
                spellBox[i] = box;

                RectTransform area = UIKit.NewRect("IconArea", box.transform);
                UIKit.Stretch(area);
                area.anchorMin = new Vector2(0.12f, 0.32f);
                area.anchorMax = new Vector2(0.88f, 0.93f);
                area.offsetMin = Vector2.zero;
                area.offsetMax = Vector2.zero;
                Image back = UIKit.Panel(area, "Back", new Color(0.07f, 0.03f, 0.04f, 1f), false);
                back.raycastTarget = false;
                UIKit.Stretch(back.rectTransform);
                back.transform.SetSiblingIndex(0);

                Image icon = UIKit.Panel(area, "Icon", Color.white, false);
                icon.raycastTarget = false;
                UIKit.Stretch(icon.rectTransform);
                icon.rectTransform.offsetMin = new Vector2(4f, 4f);
                icon.rectTransform.offsetMax = new Vector2(-4f, -4f);
                icon.gameObject.SetActive(false);
                spellIcon[i] = icon;

                // ô chưa mở khoá: hình ổ khoá
                Sprite lockSp = UIStyle.Icon("lock");
                Image lk = UIKit.Panel(area, "Lock", Color.white, false);
                lk.raycastTarget = false;
                UIKit.Stretch(lk.rectTransform);
                if (lockSp != null) { lk.sprite = lockSp; lk.preserveAspect = true; }
                else lk.color = new Color(0.2f, 0.2f, 0.2f, 0.9f);
                lk.gameObject.SetActive(false);
                spellLock[i] = lk.gameObject;

                Image cd = UIKit.Panel(area, "Cooldown", new Color(0f, 0f, 0f, 0.55f), false);
                UIKit.Stretch(cd.rectTransform);
                spellCdFill[i] = cd.rectTransform;
                cd.gameObject.SetActive(false);
                Text cdt = UIKit.Label(area, "", 40, TextAnchor.MiddleCenter, Palette.Text);
                UIKit.Stretch(cdt.rectTransform);
                spellCdText[i] = cdt;

                Image glow = UIKit.Panel(area, "Glow", new Color(1f, 0.95f, 0.7f, 0f), false);
                UIKit.Stretch(glow.rectTransform);
                glow.raycastTarget = false;
                spellGlow[i] = glow;

                Image frameTop = UIKit.Panel(box.transform, "FrameTop", Color.white, false);
                frameTop.sprite = slotSp;
                frameTop.raycastTarget = false;
                UIKit.Stretch(frameTop.rectTransform);
                // khung vẽ TRƯỚC icon. Khung vẽ lại ở 3.15 có lòng đặc (không trong suốt) và từng nằm đè lên icon
                // -> mọi ô phép trông trống trơn. Icon nằm gọn trong ô cửa sổ của khung nên vẽ sau không lấn viền.
                frameTop.transform.SetSiblingIndex(area.GetSiblingIndex());
                if (slotSp == null) frameTop.gameObject.SetActive(false);
                else box.color = new Color(1f, 1f, 1f, 0f);
                spellFrame[i] = slotSp != null ? frameTop : null;
                box.gameObject.AddComponent<PopScale>();

                // số phím màu vàng nằm trên dải khung vàng -> gần như không thấy. Chữ trắng ngà, viền đen.
                Text key = UIKit.Label(box.transform, (i + 1).ToString(), 26, TextAnchor.MiddleCenter, new Color(1f, 0.96f, 0.86f, 1f));
                key.fontStyle = FontStyle.Bold;
                var keyOl = key.gameObject.AddComponent<Outline>();
                keyOl.effectColor = new Color(0f, 0f, 0f, 0.95f); keyOl.effectDistance = new Vector2(1.6f, -1.6f);
                UIKit.Place(key.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(80f, 30f));
                Text nm = UIKit.Label(box.transform, "", 16, TextAnchor.LowerCenter, Palette.Text);
                UIKit.Stretch(nm.rectTransform);
                nm.enabled = false;
                spellName[i] = nm;
                spellShake[i] = box.gameObject.AddComponent<UIShake>();
            }
        }

        void BuildBossBar(Transform root)
        {
            // thanh máu boss cùng kiểu thanh xiên viền thép như HP/Mana (bỏ khung đầu rồng vàng)
            RectTransform noTrail; Text nums;
            bossFill = HudBars.Build(root, "BossBar", Vector2.zero, new Vector2(1000f, 34f), new Color32(0xE0, 0x2C, 0x2C, 0xFF), false, out noTrail, out nums);
            RectTransform fr = (RectTransform)nums.transform.parent;
            fr.anchorMin = fr.anchorMax = new Vector2(0.5f, 1f);
            fr.pivot = new Vector2(0.5f, 1f);
            fr.anchoredPosition = new Vector2(0f, -150f);
            nums.text = "";
            bossBarRoot = fr.gameObject;
            for (int i = 0; i < 2; i++)
            {
                // đinh thép hình thoi ở hai đầu thanh
                Image cap = UIKit.Panel(fr, "Cap" + i, new Color(0.86f, 0.88f, 0.92f, 1f), false);
                cap.raycastTarget = false;
                cap.rectTransform.anchorMin = cap.rectTransform.anchorMax = new Vector2(i, 0.5f);
                cap.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                cap.rectTransform.sizeDelta = new Vector2(30f, 30f);
                cap.rectTransform.anchoredPosition = new Vector2(i == 0 ? -6f : 6f, 0f);
                cap.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                Image gem = UIKit.Panel(cap.transform, "Core", new Color(0.75f, 0.12f, 0.1f, 1f), false);
                gem.raycastTarget = false;
                UIKit.Stretch(gem.rectTransform);
                gem.rectTransform.offsetMin = new Vector2(7f, 7f); gem.rectTransform.offsetMax = new Vector2(-7f, -7f);
            }
            bossName = UIKit.Label(fr, "", 26, TextAnchor.MiddleCenter, Palette.Text);
            UIKit.Place(bossName.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 36f), new Vector2(760f, 36f));
            bossName.fontStyle = FontStyle.Bold;
            bossName.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.95f);
            bossBarRoot.SetActive(false);
        }

        // ---------- HUD ----------
        Transform hudRoot;

        void BuildHUD()
        {
            Canvas canvas = UIKit.CreateCanvas("GameplayCanvas", 0);
            Transform root = canvas.transform;
            hudRoot = root;

            float barX = avatarFrame != null ? 176f : 24f;
            playerBarX = barX;
            RectTransform trailRt;
            hpFill = HudBars.Build(root, "HpBar", new Vector2(barX, -36f), new Vector2(DuelHud.BarW, DuelHud.BarH), DuelHud.HpColor, true, out trailRt, out hpText);
            hpBar = hpText.transform.parent.gameObject.AddComponent<TrailBar>();
            hpBar.main = hpFill;
            hpBar.trail = trailRt;
            var pulse = hpText.transform.parent.gameObject.AddComponent<HudLowPulse>();
            pulse.frame = hpText.transform.parent.GetComponent<Image>();
            pulse.ratio = () => (player != null && player.Health != null && player.Health.Max > 0) ? (float)player.Health.Current / player.Health.Max : 1f;

            RectTransform noTrail;
            manaFill = HudBars.Build(root, "ManaBar", new Vector2(barX + 14f, -84f), new Vector2(420f, 28f), new Color(0.25f, 0.62f, 1f, 1f), false, out noTrail, out manaText);
            manaBar = manaFill.gameObject.AddComponent<SmoothBar>();
            manaBar.fill = manaFill;
            manaBar.speed = 3f;
            manaBar.Set(1f, true);
            // thẻ trạng thái (buff / debuff) của Player, ngay dưới thanh Mana
            StatusChips.Create(root, "PlayerStatus", new Vector2(0f, 1f), new Vector2(barX + 30f, -128f), false,
                l => { if (player != null && !player.IsDead) player.CollectStatus(l); });

            // avatar = huy hiệu vòng thép cùng kiểu đối thủ, bóng nhân vật theo vũ khí (bỏ ảnh AvatarFrame hoa anh đào)
            if (avatarFrame != null)
                EnemyPortraits.HeroMedallion(root, new Vector2(0f, 1f), new Vector2(4f, -4f), DuelHud.MedalSize);

            Image wavePill = UIKit.Panel(root, "WavePill", new Color(Palette.Panel.r, Palette.Panel.g, Palette.Panel.b, 0.85f), true);
            wavePill.raycastTarget = false;
            UIKit.Place(wavePill.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(320f, 70f));
            waveText = UIKit.Label(wavePill.transform, "Wave 1/1", 40, TextAnchor.MiddleCenter, Palette.Text);
            UIKit.Stretch(waveText.rectTransform);
            wavePop = waveText.gameObject.AddComponent<PopScale>();
            wavePillObj = wavePill.gameObject;
            tallyText = UIKit.LabelAt(root, "", 28, TextAnchor.MiddleCenter, Palette.Gold, new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(620f, 40f));
            tallyText.raycastTarget = false;

            BuildBossWarning(root);

            BuildBossBar(root);
            BuildSpellIcons(root);

            Sprite pauseSp = UIStyle.Hud("pause");
            if (pauseSp != null)
            {
                Image pb = UIKit.SpriteImage(root, "PauseButton", pauseSp, new Vector2(1f, 1f), new Vector2(-24f, -20f), new Vector2(96f, 96f));
                pb.raycastTarget = true;
                var pbtn = pb.gameObject.AddComponent<Button>();
                pbtn.targetGraphic = pb;
                pbtn.onClick.AddListener(() => SetPaused(!pausePanel.activeSelf));
            }
            // Pause: tiêu đề, 2 nút, bảng đòn 2 cột (phím | tác dụng)
            Image pause = UIKit.Panel(root, "PausePanel", new Color(0.01f, 0f, 0.01f, 0.9f), false);
            UIKit.Stretch(pause.rectTransform);
            pausePanel = pause.gameObject;
            UIKit.AddPop(pausePanel, null);
            Text pt = UIKit.LabelAt(pause.transform, "PAUSED", 72, TextAnchor.MiddleCenter, Palette.Gold, new Vector2(0.5f, 0.5f), new Vector2(0f, 440f), new Vector2(800f, 100f));
            if (UIKit.TitleImageAt(pause.transform, "paused", new Vector2(0.5f, 0.5f), new Vector2(0f, 425f), 112f)) pt.enabled = false;
            pt.raycastTarget = false;
            var po = pt.gameObject.AddComponent<Outline>();
            po.effectColor = new Color(0f, 0f, 0f, 0.9f); po.effectDistance = new Vector2(3f, -3f);
            // Resume | Restart | Exit (Restart chỉ có ở Campaign: chơi lại màn, không nhận thưởng)
            bool canRestart = !survival && !gm.Training && !gm.BossRush;
            string[] pl = canRestart ? new[] { "Resume", "Restart", "Exit" } : new[] { "Resume", "Exit" };
            UnityEngine.Events.UnityAction[] pa = canRestart ? new UnityEngine.Events.UnityAction[] { OnResume, OnRestart, OnExit } : new UnityEngine.Events.UnityAction[] { OnResume, OnExit };
            float bw = canRestart ? 360f : 420f, bgap = 40f, bx0 = -(pl.Length * bw + (pl.Length - 1) * bgap) * 0.5f + bw * 0.5f;
            for (int i = 0; i < pl.Length; i++)
            {
                Button pbn = UIKit.MakeButton(pause.transform, pl[i], pa[i]);
                UIKit.Place((RectTransform)pbn.transform, new Vector2(0.5f, 0.5f), new Vector2(bx0 + i * (bw + bgap), 340f), new Vector2(bw, 90f));
            }
            // âm lượng ngay trong trận
            BuildPauseVolume(pause.transform, "Music", -380f, GameSettings.Music, v => { GameSettings.Music = v; Sfx.RefreshVolume(); });
            BuildPauseVolume(pause.transform, "Sound", 380f, GameSettings.Sound, v => { GameSettings.Sound = v; });
            Image moves = UIKit.Panel(pause.transform, "MoveList", new Color(Palette.Panel.r, Palette.Panel.g, Palette.Panel.b, 0.94f), true);
            moves.raycastTarget = false;
            UIKit.Place(moves.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -170f), new Vector2(1500f, 660f));
            if (UIStyle.HasKit) { UIKit.ApplyFrame(moves, UIStyle.FrameLarge, null); moves.color = new Color(0.07f, 0.04f, 0.05f, 0.95f); }
            UIKit.LabelAt(moves.transform, "MOVES", 40, TextAnchor.MiddleCenter, Palette.Gold, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(600f, 54f)).raycastTarget = false;
            string[,] rows =
            {
                { "LMB / J", "Combo - keep tapping, the last hit is a Finisher" },
                { "Toward + LMB", "Lunge.  Point blank: Throw (cannot be blocked)" },
                { "Away + LMB", "Rising Retreat - hop back, hits high" },
                { "S + LMB", "Low Sweep - knocks the opponent down" },
                { "RMB / K", "Block high and mid attacks" },
                { "S + RMB", "Block low and mid attacks" },
                { "Hold S", "Crouch - high attacks miss you" },
                { "1  2  3  4", "Spells.  Mana fills when you hit, get hit or block" }
            };
            const float rowH = 52f;
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                float y = -86f - i * rowH;
                if (i % 2 == 0)
                {
                    Image stripe = UIKit.Panel(moves.transform, "Stripe", new Color(1f, 1f, 1f, 0.045f), false);
                    stripe.raycastTarget = false;
                    UIKit.Place(stripe.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(1420f, rowH - 4f));
                }
                Image key = UIKit.Panel(moves.transform, "Key", new Color(0.42f, 0.14f, 0.11f, 0.95f), true);
                key.raycastTarget = false;
                UIKit.Place(key.rectTransform, new Vector2(0f, 1f), new Vector2(60f, y - 4f), new Vector2(330f, rowH - 12f));
                Text kt = UIKit.Label(key.transform, rows[i, 0], 28, TextAnchor.MiddleCenter, Palette.Text);
                UIKit.Stretch(kt.rectTransform); kt.raycastTarget = false;
                Text dt = UIKit.LabelAt(moves.transform, rows[i, 1], 30, TextAnchor.MiddleLeft, Palette.Text, new Vector2(0f, 1f), new Vector2(430f, y - 4f), new Vector2(1020f, rowH - 12f));
                dt.raycastTarget = false;
            }
            Text legend = UIKit.LabelAt(moves.transform,
                "Boss skill mark:   <color=#FFD933>yellow</color> = block it     <color=#C780FF>purple</color> = high, crouch under it     <color=#FF5233>red</color> = low, block it low (S + RMB)",
                22, TextAnchor.MiddleCenter, Palette.Text, new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(1380f, 40f));      // chữ nhỏ lại, không tràn khung
            legend.supportRichText = true; legend.raycastTarget = false;
            pausePanel.SetActive(false);

            // Result
            Image result = UIKit.Panel(root, "ResultPanel", new Color(0f, 0f, 0f, 0.75f), false);
            UIKit.Stretch(result.rectTransform);
            resultPanel = result.gameObject;
            Image box = UIKit.Panel(result.transform, "Box", Palette.Panel, true);
            UIKit.Place(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(1040f, 1000f));
            resultBox = box.transform;
            UIKit.AddPop(resultPanel, box.transform);
            if (UIStyle.HasKit) UIKit.ApplyFrame(box, UIStyle.FrameLarge, null);
            box.color = new Color(0.06f, 0.07f, 0.09f, 0.97f);      // xám đá như bộ khung thép
            // quầng sáng sau tiêu đề
            Image tg = UIKit.Panel(box.transform, "TitleGlow", new Color(1f, 0.55f, 0.2f, 0.35f), false);
            tg.sprite = UIStyle.Glow; tg.raycastTarget = false;
            UIKit.Place(tg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 10f), new Vector2(760f, 260f));
            resultTitle = UIKit.Label(box.transform, "Victory", 116, TextAnchor.MiddleCenter, Palette.Gold);
            UIKit.Place(resultTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(800f, 140f));
            resultTitle.fontStyle = FontStyle.Bold;
            var tol = resultTitle.gameObject.AddComponent<Outline>(); tol.effectColor = new Color(0f, 0f, 0f, 0.9f); tol.effectDistance = new Vector2(3f, -3f);
            var tsh = resultTitle.gameObject.AddComponent<Shadow>(); tsh.effectColor = new Color(0.6f, 0.1f, 0.05f, 0.8f); tsh.effectDistance = new Vector2(0f, -6f);
            resultTitle.gameObject.AddComponent<DropIn>();
            resultTitleImg = UIKit.Panel(box.transform, "TitleArt", Color.white, false);
            resultTitleImg.raycastTarget = false; resultTitleImg.preserveAspect = true;
            UIKit.Place(resultTitleImg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(620f, 170f));
            resultTitleImg.gameObject.AddComponent<DropIn>();
            resultTitleImg.enabled = false;
            if (UIStyle.Divider != null) UIKit.SpriteImage(box.transform, "Divider", UIStyle.Divider, new Vector2(0.5f, 1f), new Vector2(0f, -180f), new Vector2(620f, 30f));
            resultExp = UIKit.Label(box.transform, "EXP +0", 54, TextAnchor.MiddleLeft, Color.white);
            UIKit.Place(resultExp.rectTransform, new Vector2(0.5f, 1f), new Vector2(80f, -220f), new Vector2(420f, 76f));
            resultExp.fontStyle = FontStyle.Bold;
            expCount = resultExp.gameObject.AddComponent<CountUp>();
            Sprite stIco = UIStyle.Icon("stat");
            if (stIco != null) UIKit.SpriteImage(box.transform, "ExpIco", stIco, new Vector2(0.5f, 1f), new Vector2(-190f, -224f), new Vector2(68f, 68f));
            resultGold = UIKit.Label(box.transform, "Gold +0", 54, TextAnchor.MiddleLeft, Palette.Gold);
            UIKit.Place(resultGold.rectTransform, new Vector2(0.5f, 1f), new Vector2(80f, -304f), new Vector2(420f, 76f));
            resultGold.fontStyle = FontStyle.Bold;
            goldCount = resultGold.gameObject.AddComponent<CountUp>();
            Sprite gIco = UIStyle.Icon("coins");
            if (gIco != null) UIKit.SpriteImage(box.transform, "GoldIco", gIco, new Vector2(0.5f, 1f), new Vector2(-190f, -308f), new Vector2(68f, 68f));
            resultPanel.SetActive(false);
        }
    }
}
