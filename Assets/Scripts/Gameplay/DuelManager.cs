using System;
using System.Collections;
using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>
    /// Điều phối trận đấu 1v1 theo hiệp (Campaign): giới thiệu hiệp, đếm giờ, K.O./hết giờ, quay chậm,
    /// hồi sinh hai bên đầu hiệp mới, giữ hai đấu sĩ không chồng lên nhau. Kết thúc gọi onMatchEnd(thắng?).
    /// </summary>
    public class DuelManager : MonoBehaviour
    {
        public EnemyController Opponent { get; private set; }
        public int PlayerWins { get; private set; }
        public int EnemyWins { get; private set; }
        public int RoundIndex { get; private set; }
        public int PerfectRounds { get; private set; }
        public bool Fighting { get { return fighting; } }
        public float TimeLeft { get { return timeLeft; } }
        public string OpponentName { get; private set; }
        public bool OpponentElite { get; private set; }
        /// <summary>Gợi ý cách chống skill Elite (hiện đầu trận).</summary>
        public string EliteHint { get; private set; }

        public Action<bool> onMatchEnd;

        PlayerController player;
        WaveManager waves;
        GameConfig cfg;
        LevelData level;
        DuelHud hud;
        DuelBrain brain;
        bool fighting, roundOver, matchOver;
        float timeLeft;
        int playerHpAtStart;
        bool playerHurtThisRound;
        Sprite portrait;
        Color versusColor;
        string versusSub;

        public void Begin(PlayerController p, WaveManager w, LevelData lv, GameConfig config, DuelHud duelHud)
        {
            player = p; waves = w; level = lv; cfg = config; hud = duelHud;
            var cam = Camera.main;
            float left = cam != null ? ArenaBounds.Left(cam) : -8f;
            float right = cam != null ? ArenaBounds.Right(cam) : 8f;

            EnemySpawn sp = DuelRoster.OpponentFor(lv);
            OpponentName = DuelRoster.DisplayName(sp, lv);
            OpponentElite = sp.elite;
            Opponent = waves.SpawnDuel(sp, lv, cfg, new Vector3(StartX(false, left, right, sp.type == EnemyType.Boss), ArenaBounds.GroundY(cfg), 0f));
            if (Opponent == null) { Debug.LogError("[ShadowWarrior] Không tạo được đối thủ 1v1."); return; }
            float eliteHp = sp.elite ? cfg.duelEliteHpMult : 1f, eliteAtk = sp.elite ? cfg.duelEliteAtkMult : 1f;
            // tăng đều theo từng màn (Balance.DuelHpFactor) thay cho nhảy bậc mỗi chương; boss = quái chuẩn cùng màn x hệ số riêng
            int n = Mathf.Max(1, lv != null ? lv.levelNumber : 1);
            if (Opponent.IsBoss && lv != null)
            {
                int bh, ba, bd;
                Balance.DuelBoss(cfg, lv, out bh, out ba, out bd);
                Opponent.SetDuelStats(bh, ba, bd);
            }
            else
                Opponent.ScaleForDuel(Balance.DuelHpFactor(cfg, n) * eliteHp, Balance.DuelAtkFactor(cfg, n) * eliteAtk);
            if (!Opponent.IsBoss)
            {
                brain = Opponent.gameObject.AddComponent<DuelBrain>();
                brain.Setup(Opponent, player, DuelRoster.Skill(lv, sp.elite));
                // Elite từ chương 2: thêm 1 skill riêng
                EliteSkillId es = DuelRoster.EliteSkillFor(lv, sp);
                if (es != EliteSkillId.None)
                {
                    var sk = Opponent.gameObject.AddComponent<EliteSkill>();
                    sk.Setup(Opponent, player, brain, es, DuelRoster.Skill(lv, true));
                    EliteHint = DuelRoster.EliteSkillName(es) + ": " + DuelRoster.EliteSkillHint(es);
                }
            }
            else if (Opponent.Brain != null) Opponent.Brain.Halt();

            player.DuelMode = true;
            player.Opponent = Opponent;
            player.Health.Died += OnPlayerKO;
            Opponent.Health.Died += OnEnemyKO;
            player.Health.Changed += OnPlayerHpChanged;

            if (hud != null)
            {
                hud.SetOpponent(OpponentName, Opponent.IsBoss, sp.elite ? EnemyController.EliteTint(sp.mod) : (Color?)null);
                versusColor = EnemyPortraits.TintFor(sp, lv);
                portrait = EnemyPortraits.ForSpawn(sp, lv);
                hud.SetPortrait(portrait, versusColor);
                int d = Difficulty.Current;
                string tag = Opponent.IsBoss ? "BOSS" : (sp.miniBoss ? "MINI-BOSS" : (sp.elite ? "ELITE" : ""));
                string lvTxt = GameManager.I != null && GameManager.I.BossRush ? "BOSS RUSH" : (lv != null ? "Level " + lv.levelNumber : "");
                versusSub = (tag.Length > 0 ? tag + "   " : "") + (d > 0 ? Difficulty.Names[d].ToUpper() + "   " : "") + lvTxt;
            }
            StartCoroutine(RoundLoop());
        }

        /// <summary>Boss Rush: mỗi boss chỉ 1 hiệp, máu mang từ trận trước sang.</summary>
        int RoundsToWin { get { return GameManager.I != null && GameManager.I.BossRush ? 1 : cfg.duelRoundsToWin; } }

        float StartX(bool isPlayer, float left, float right, bool boss)
        {
            float span = right - left;
            float inset = Mathf.Min(span * 0.28f, 4.2f);
            return isPlayer ? left + inset : right - inset - (boss ? 0.4f : 0f);
        }

        void OnPlayerHpChanged(Health h)
        {
            if (fighting && h.Current < playerHpAtStart) playerHurtThisRound = true;
        }

        void OnPlayerKO(Health h) { if (fighting && !roundOver) StartCoroutine(EndRound(false, false)); }
        void OnEnemyKO(Health h) { if (fighting && !roundOver) StartCoroutine(EndRound(true, false)); }

        void SetActors(bool on)
        {
            player.InputEnabled = on;
            if (brain != null) brain.Active = on;
            if (Opponent != null && Opponent.Brain != null)
            {
                if (on) Opponent.Brain.Resume(); else Opponent.Brain.Halt();
            }
        }

        IEnumerator RoundLoop()
        {
            while (!matchOver)
            {
                RoundIndex++;
                roundOver = false;
                ResetPositions();
                SetActors(false);
                player.AddInvulnerable(2.2f);
                if (RoundIndex == 1 && hud != null && portrait != null)
                {
                    // màn VS trước hiệp đầu
                    player.AddInvulnerable(VersusIntro.Duration);
                    hud.ShowVersus(portrait, OpponentName, versusColor, versusSub);
                    yield return new WaitForSecondsRealtime(VersusIntro.Duration - 0.3f);
                }
                if (hud != null)
                {
                    hud.SetRounds(PlayerWins, EnemyWins, RoundsToWin);
                    hud.SetTimer(Mathf.CeilToInt(cfg.duelRoundSeconds));
                    bool finalRound = PlayerWins == RoundsToWin - 1 && EnemyWins == RoundsToWin - 1;
                    hud.Banner(finalRound ? "FINAL ROUND" : "ROUND " + RoundIndex, Palette.Text, 1.1f);
                }
                Sfx.Play("gong", 0.8f);
                // trọng tài hô hiệp (Kenney Voiceover Pack, CC0)
                bool lastRound = PlayerWins == RoundsToWin - 1 && EnemyWins == RoundsToWin - 1;
                Sfx.Voice(lastRound ? "vo_final_round" : "vo_round_" + Mathf.Clamp(RoundIndex, 1, 5), 0.35f);
                yield return new WaitForSeconds(1.2f);
                if (hud != null) hud.Banner("FIGHT!", Palette.Gold, 0.7f);
                Sfx.Play("perfect", 0.6f, 1.1f);
                Sfx.Voice("vo_fight");
                yield return new WaitForSeconds(0.25f);

                playerHpAtStart = player.Health.Current;
                playerHurtThisRound = false;
                timeLeft = cfg.duelRoundSeconds;
                fighting = true;
                SetActors(true);
                while (fighting && !roundOver)
                {
                    int secBefore = Mathf.CeilToInt(timeLeft);
                    timeLeft -= Time.deltaTime / GameSettings.Pace;      // đồng hồ hiệp chạy theo giây thật dù trận đang chậm lại
                    int secNow = Mathf.CeilToInt(timeLeft);
                    if (secNow < secBefore && secNow >= 1 && secNow <= 5) Sfx.Play("tick", 0.55f, secNow <= 2 ? 1.25f : 1f);   // 5 giây cuối: tích tắc
                    if (hud != null) hud.SetTimer(Mathf.Max(0, Mathf.CeilToInt(timeLeft)));
                    if (timeLeft <= 0f)
                    {
                        float pr = (float)player.Health.Current / Mathf.Max(1, player.Health.Max);
                        float er = Opponent.HpRatio;
                        yield return EndRound(pr >= er, true);
                        break;
                    }
                    yield return null;
                }
                while (!roundOver) yield return null;
                while (fighting) yield return null;      // EndRound đang chạy
            }
        }

        void ResetPositions()
        {
            var cam = Camera.main;
            float left = cam != null ? ArenaBounds.Left(cam) : -8f;
            float right = cam != null ? ArenaBounds.Right(cam) : 8f;
            float px = StartX(true, left, right, false);
            float ex = StartX(false, left, right, Opponent.IsBoss);
            if (RoundIndex == 1 && player.Health.Current == player.Health.Max)
            {
                player.ResetForRound(px, 1, 0.3f);
            }
            else player.ResetForRound(px, 1, Mathf.Max(0.3f, player.Mana / Mathf.Max(1, player.MaxMana)));
            Opponent.ReviveForRound(ex, -1f);
            if (RoundIndex == 1 && GameManager.I != null && GameManager.I.BossRush && GameManager.I.RushHp < 0.999f)
            {
                int keep = Mathf.Max(1, Mathf.RoundToInt(player.Health.Max * GameManager.I.RushHp));
                player.Health.Damage(player.Health.Current - keep);
                playerHpAtStart = player.Health.Current;
            }
            HomingOrb.ClearAll();
            // sang hiệp mới: mọi phép hồi xong ngay
            var sc = player.GetComponent<SpellController>();
            if (sc == null) sc = FindFirstObjectByType<SpellController>();
            if (sc != null) sc.ResetCooldowns();
        }

        IEnumerator EndRound(bool playerWon, bool timeUp)
        {
            if (roundOver) yield break;
            roundOver = true;
            fighting = true;     // giữ vòng lặp chờ tới khi xong
            if (playerWon) PlayerWins++; else EnemyWins++;
            bool perfect = playerWon && !playerHurtThisRound && !timeUp;
            if (perfect) PerfectRounds++;

            // dừng hai bên, quay chậm khoảnh khắc K.O.
            if (brain != null) brain.Active = false;
            if (Opponent.Brain != null) Opponent.Brain.Halt();
            if (!player.IsDead) player.InputEnabled = false;
            player.AddInvulnerable(3f);
            if (hud != null) { hud.SetRounds(PlayerWins, EnemyWins, RoundsToWin); hud.ClearHint(); }
            if (!timeUp)
            {
                Time.timeScale = 0.3f;
                // khoảnh khắc K.O.: camera thu gần vào người thua, vòng sóng + tia lửa + mực bắn
                Vector3 ko = playerWon ? Opponent.transform.position + new Vector3(0f, Opponent.height * 0.5f, 0f)
                                       : player.transform.position + new Vector3(0f, cfg.playerHeight * 0.5f, 0f);
                int away = playerWon ? (Opponent.transform.position.x >= player.transform.position.x ? 1 : -1)
                                     : (player.transform.position.x >= Opponent.transform.position.x ? 1 : -1);
                KoCamera.Play(ko, 0.78f, 0.9f);
                Vfx.RingWave(ko, new Color(1f, 1f, 1f, 0.9f), 0.4f, 3.6f, 0.22f);
                Vfx.RingWave(ko, playerWon ? new Color(0.6f, 0.92f, 1f, 0.8f) : new Color(1f, 0.45f, 0.35f, 0.8f), 0.3f, 2.4f, 0.3f);
                Vfx.Sparks(ko, 16, new Color(1f, 0.9f, 0.6f, 1f), 9f, away);
                Vfx.Ink(ko, 14, away, 8f);
                HitFx.Flash(ko, 2.2f, Color.white, 0.12f);
                if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.35f, 0.2f);
                Sfx.Play("ko", 1f);
                if (hud != null) hud.Flash();
                yield return new WaitForSecondsRealtime(0.9f);
                if (Time.timeScale > 0f) Time.timeScale = GameSettings.Pace;
            }
            if (hud != null)
            {
                string t = timeUp ? "TIME UP" : "K.O.";
                hud.Banner(t, timeUp ? Palette.Text : Palette.Red, 1.0f);
            }
            if (timeUp) Sfx.Voice("vo_time");
            yield return new WaitForSeconds(1.0f);
            bool matchDone = PlayerWins >= RoundsToWin || EnemyWins >= RoundsToWin;
            if (matchDone) Sfx.Voice(PlayerWins >= RoundsToWin ? (perfect ? "vo_flawless_victory" : "vo_you_win") : "vo_you_lose");
            else if (perfect) Sfx.Voice("vo_flawless_victory");
            if (hud != null)
                hud.Banner(perfect ? "PERFECT!" : (playerWon ? "YOU WIN THE ROUND" : "ROUND LOST"), playerWon ? Palette.Gold : Palette.Red, 1.1f);
            yield return new WaitForSeconds(1.3f);

            if (PlayerWins >= RoundsToWin || EnemyWins >= RoundsToWin)
            {
                matchOver = true;
                fighting = false;
                if (onMatchEnd != null) onMatchEnd(PlayerWins >= RoundsToWin);
                yield break;
            }
            fighting = false;
        }

        /// <summary>Dừng hẳn (thoát / kết thúc).</summary>
        public void Stop()
        {
            matchOver = true;
            fighting = false;
            StopAllCoroutines();
            if (Time.timeScale > 0f && Time.timeScale < GameSettings.Pace) Time.timeScale = GameSettings.Pace;
            if (brain != null) brain.Active = false;
            if (Opponent != null && Opponent.Brain != null) Opponent.Brain.Halt();
        }

        void OnDestroy()
        {
            if (player != null && player.Health != null)
            {
                player.Health.Died -= OnPlayerKO;
                player.Health.Changed -= OnPlayerHpChanged;
            }
            if (Opponent != null && Opponent.Health != null) Opponent.Health.Died -= OnEnemyKO;
        }

        /// <summary>
        /// Khoảng cách gần nhất giữa hai đấu sĩ (thân hình vẽ rộng hơn khung va chạm, đứng sát hơn thì lồng vào nhau);
        /// vẫn trong tầm vật (1.25 + 30% bề ngang đối thủ). AI đối thủ dùng số này để biết "đã sát người" (DuelBrain).
        /// </summary>
        public static float MinSeparation(GameConfig cfg, EnemyController e) { return 0.64f * (cfg.playerWidth + e.width); }

        /// <summary>Giữ hai đấu sĩ không đứng chồng lên nhau (nhảy qua đầu vẫn được).</summary>
        void LateUpdate()
        {
            if (player == null || Opponent == null || Opponent.Dying || player.IsDead) return;
            Vector3 pp = player.transform.position, ep = Opponent.transform.position;
            if (pp.y - ep.y > 0.9f) return;   // đang ở trên đầu đối thủ
            float minSep = MinSeparation(cfg, Opponent);      // boss cùng cỡ người chơi -> cùng công thức
            float dx = pp.x - ep.x;
            float ad = Mathf.Abs(dx);
            if (ad >= minSep) return;
            float push = (minSep - ad) * 0.5f;
            float s = dx >= 0f ? 1f : -1f;
            if (ad < 0.001f) s = player.Facing >= 0 ? -1f : 1f;
            var cam = Camera.main;
            float l = cam != null ? ArenaBounds.Left(cam) + 0.5f : -99f;
            float r = cam != null ? ArenaBounds.Right(cam) - 0.5f : 99f;
            float npx = Mathf.Clamp(pp.x + s * push, l, r);
            float nex = Mathf.Clamp(ep.x - s * push, l, r);
            // bị dồn vào góc: bên còn lại chịu phần đẩy
            float lostP = Mathf.Abs((pp.x + s * push) - npx), lostE = Mathf.Abs((ep.x - s * push) - nex);
            if (lostP > 0f) nex = Mathf.Clamp(nex - s * lostP, l, r);
            if (lostE > 0f) npx = Mathf.Clamp(npx + s * lostE, l, r);
            player.transform.position = new Vector3(npx, pp.y, pp.z);
            Opponent.transform.position = new Vector3(nex, ep.y, ep.z);
        }
    }
}
