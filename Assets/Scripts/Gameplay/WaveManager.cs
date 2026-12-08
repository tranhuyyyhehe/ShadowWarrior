using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ShadowWarrior
{
    public class WaveManager : MonoBehaviour
    {
        public EnemyController meleePrefab;
        public EnemyController archerPrefab;
        public EnemyController bossPrefab;
        public ArrowProjectile arrowPrefab;
        [HideInInspector] public PlayerController player;

        public int CurrentWave { get; private set; }
        public int TotalWaves { get; private set; }
        public bool Stopped { get; private set; }
        public EnemyController Boss { get; private set; }

        public event Action<int, int> WaveChanged;
        public event Action BossAnnounced;
        public event Action<EnemyController> BossSpawned;
        public event Action<EnemyController> EnemyKilled;     // chỉ quái tính thưởng (không phải quái triệu hồi)
        public event Action AllWavesCleared;

        readonly List<EnemyController> alive = new List<EnemyController>();
        GameConfig cfg;
        LevelData level;
        AttackCoordinator coordinator;
        int spawnCounter;

        public void Begin(LevelData data, GameConfig config)
        {
            cfg = config;
            level = data;
            int max = data.chapter >= 5 ? 3 : cfg.maxSimultaneousAttackers;
            coordinator = new AttackCoordinator(max);
            TotalWaves = data.waves.Count;
            HomingOrb.ClearAll();
            StartCoroutine(Run());
        }

        // ---------- Survival ----------
        public bool IsSurvival { get; private set; }
        public int StatLevel { get; private set; }
        int survivalStart;

        public void BeginSurvival(GameConfig config, int startLevel)
        {
            cfg = config;
            IsSurvival = true;
            survivalStart = Mathf.Max(1, startLevel);
            level = LevelDatabase.MakeSurvivalLevel(1, survivalStart, new System.Random(1));
            coordinator = new AttackCoordinator(cfg.maxSimultaneousAttackers);
            TotalWaves = 0;
            HomingOrb.ClearAll();
            StartCoroutine(RunSurvival());
        }

        IEnumerator RunSurvival()
        {
            var rng = new System.Random(System.Environment.TickCount);
            for (int wv = 1; !Stopped; wv++)
            {
                StatLevel = survivalStart + (wv - 1) / 2;
                level = LevelDatabase.MakeSurvivalLevel(wv, StatLevel, rng);
                CurrentWave = wv;
                if (WaveChanged != null) WaveChanged(CurrentWave, 0);
                WaveData wave = level.waves[0];
                if (wave.HasBoss())
                {
                    if (BossAnnounced != null) BossAnnounced();
                    yield return new WaitForSeconds(cfg.bossNoticeSeconds);
                }
                for (int i = 0; i < wave.enemies.Count; i++)
                {
                    SpawnOne(wave.enemies[i], false, null, null);
                    if (i < wave.enemies.Count - 1) yield return new WaitForSeconds(Mathf.Max(0.4f, cfg.spawnInterval - wv * 0.02f));
                }
                while (CountAlive() > 0) yield return null;
                if (player != null)
                {
                    player.Health.Heal(Mathf.CeilToInt(player.Health.Max * 0.15f));
                    player.AddMana(player.MaxMana * 0.3f);
                }
                yield return new WaitForSeconds(cfg.nextWaveDelay);
            }
        }

        // ---------- Training Mode ----------
        public void BeginTraining(LevelData data, GameConfig config)
        {
            cfg = config;
            level = data;
            coordinator = new AttackCoordinator(config.maxSimultaneousAttackers);
            TotalWaves = 1;
            CurrentWave = 1;
            HomingOrb.ClearAll();
        }

        public EnemyController SpawnTraining(EnemyType t, bool elite, bool dummy, LevelData lv)
        {
            if (lv == null || player == null || Camera.main == null) return null;
            level = lv;
            var sp = new EnemySpawn(t) { elite = elite && t != EnemyType.Boss, mod = elite ? (EliteMod)UnityEngine.Random.Range(1, 5) : EliteMod.None };
            float x = Mathf.Min(ArenaBounds.Right(Camera.main) - 2f, player.transform.position.x + 7f);
            if (x < player.transform.position.x + 3f) x = player.transform.position.x - 7f;
            EnemyController e = SpawnOne(sp, false, new Vector3(x, ArenaBounds.GroundY(cfg), 0f), null);
            if (e != null && dummy) e.MakeDummy();
            return e;
        }

        public void ClearTraining()
        {
            for (int i = 0; i < alive.Count; i++)
                if (alive[i] != null) Destroy(alive[i].gameObject);
            alive.Clear();
            Boss = null;
            HomingOrb.ClearAll();
        }

        /// <summary>Đấu 1v1: tạo đúng một đối thủ (không tính thưởng theo mạng, không triệu hồi quái phụ).</summary>
        public EnemyController SpawnDuel(EnemySpawn sp, LevelData lv, GameConfig config, Vector3 pos)
        {
            cfg = config;
            level = lv;
            TotalWaves = 1;
            CurrentWave = 1;
            HomingOrb.ClearAll();
            EnemyController prefab = PrefabFor(sp.type);
            if (prefab == null) { Debug.LogError("[ShadowWarrior] WaveManager thiếu prefab quái. Chạy Shadow Warrior > Rebuild Project."); return null; }
            EnemyController e = Instantiate(prefab, pos, Quaternion.identity);
            GroundShadow.Attach(e.gameObject, sp.type == EnemyType.Boss ? 3.2f : 1.7f);
            e.type = sp.type;
            e.DuelRevivable = true;
            e.Init(sp, lv, cfg, player, arrowPrefab, null);
            alive.Add(e);
            if (sp.type == EnemyType.Boss)
            {
                Boss = e;
                if (e.Brain != null) e.Brain.spawnAdd = null;
            }
            return e;
        }

        public void Stop()
        {
            Stopped = true;
            StopAllCoroutines();
            for (int i = 0; i < alive.Count; i++)
                if (alive[i] != null) alive[i].enabled = false;
            if (Boss != null && Boss.Brain != null) Boss.Brain.enabled = false;
        }

        IEnumerator Run()
        {
            for (int w = 0; w < level.waves.Count && !Stopped; w++)
            {
                CurrentWave = w + 1;
                if (WaveChanged != null) WaveChanged(CurrentWave, TotalWaves);
                WaveData wave = level.waves[w];
                if (wave.HasBoss())
                {
                    if (BossAnnounced != null) BossAnnounced();
                    yield return new WaitForSeconds(cfg.bossNoticeSeconds);
                }

                for (int i = 0; i < wave.enemies.Count; i++)
                {
                    SpawnOne(wave.enemies[i], false, null, null);
                    if (i < wave.enemies.Count - 1) yield return new WaitForSeconds(cfg.spawnInterval);
                }

                while (CountAlive() > 0) yield return null;

                if (w < level.waves.Count - 1) yield return new WaitForSeconds(cfg.nextWaveDelay);
            }
            if (!Stopped && AllWavesCleared != null) AllWavesCleared();
        }

        int CountAlive()
        {
            int n = 0;
            for (int i = alive.Count - 1; i >= 0; i--)
            {
                if (alive[i] == null) alive.RemoveAt(i);
                else n++;
            }
            return n;
        }

        EnemyController PrefabFor(EnemyType t)
        {
            switch (t)
            {
                case EnemyType.Archer:
                case EnemyType.Caster: return archerPrefab;
                case EnemyType.Boss: return bossPrefab;
                default: return meleePrefab;
            }
        }

        EnemyController SpawnOne(EnemySpawn sp, bool summon, Vector3? at, Color? tint)
        {
            EnemyController prefab = PrefabFor(sp.type);
            var cam = Camera.main;
            if (prefab == null || cam == null)
            {
                Debug.LogError("[ShadowWarrior] WaveManager thiếu prefab quái hoặc camera. Chạy Shadow Warrior > Rebuild Project.");
                return null;
            }
            Vector3 pos;
            if (at.HasValue) pos = at.Value;
            else
            {
                bool left = level.chapter >= 3 && sp.type != EnemyType.Boss && (spawnCounter++ % 3 == 2);
                float x = left ? ArenaBounds.Left(cam) - cfg.spawnMarginOutsideCamera
                               : ArenaBounds.Right(cam) + cfg.spawnMarginOutsideCamera + (sp.type == EnemyType.Boss ? 1.5f : 0f);
                pos = new Vector3(x, ArenaBounds.GroundY(cfg), 0f);
            }
            EnemyController e = Instantiate(prefab, pos, Quaternion.identity);
            GroundShadow.Attach(e.gameObject, sp.type == EnemyType.Boss ? 3.2f : 1.7f);
            e.type = sp.type;
            e.IsSummon = summon;
            e.Init(sp, level, cfg, player, arrowPrefab, coordinator);
            e.Died += OnEnemyDied;
            alive.Add(e);
            if (sp.type == EnemyType.Boss)
            {
                Boss = e;
                if (e.Brain != null) e.Brain.spawnAdd = SpawnAdd;
                if (BossSpawned != null) BossSpawned(e);
            }
            return e;
        }

        /// <summary>Triệu hồi quái phụ cho boss: chỉ số tuỳ chỉnh, không tính thưởng.</summary>
        EnemyController SpawnAdd(EnemyType t, Vector3 pos, int hp, int atk, int def, Color tint)
        {
            var sp = new EnemySpawn(t);
            var tmp = new LevelData
            {
                levelNumber = level.levelNumber, chapter = level.chapter, position = level.position, bossId = 0,
                meleeHP = hp, meleeATK = atk, meleeDEF = def, archerHP = hp, archerATK = atk, archerDEF = def
            };
            EnemyController prefab = PrefabFor(t);
            if (prefab == null) return null;
            EnemyController e = Instantiate(prefab, pos, Quaternion.identity);
            e.type = t;
            e.IsSummon = true;
            e.Init(sp, tmp, cfg, player, arrowPrefab, coordinator);
            var fl = e.GetComponent<HitFlash>();
            if (fl != null) fl.SetTint(tint);
            e.Died += OnEnemyDied;
            alive.Add(e);
            return e;
        }

        void OnEnemyDied(EnemyController e)
        {
            alive.Remove(e);
            if (e.IsSummon) return;
            if (player != null) player.NotifyKill();
            if (EnemyKilled != null) EnemyKilled(e);
        }
    }
}
