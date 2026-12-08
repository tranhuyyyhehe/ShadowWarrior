#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowWarrior
{
    /// <summary>Input kịch bản: giữ phím bằng cờ, bấm 1 lần bằng Press*().</summary>
    public class ScriptInput : IInputSource
    {
        public bool left, right, down, block;
        bool jump, attack; int spell = -1;
        public bool Left { get { return left; } }
        public bool Right { get { return right; } }
        public bool Down { get { return down; } }
        public bool Block { get { return block; } }
        public bool JumpDown { get { return jump; } }
        public bool AttackDown { get { return attack; } }
        public bool SpellDown(int slot) { return spell == slot; }
        public void PressAttack() { attack = true; }
        public void PressJump() { jump = true; }
        public void PressSpell(int s) { spell = s; }
        public void EndFrame() { jump = false; attack = false; spell = -1; }
        public void Release() { left = right = down = block = false; }
    }

    /// <summary>Các chế độ test tuỳ biến (chụp hoạt ảnh, chụp UI...).</summary>
    public partial class SmokeDriver
    {
        ScriptInput si;
        PlayerController pc;
        DuelManager dm;
        GameplayController gcur;

        IEnumerator Custom(string mode)
        {
            switch (mode)
            {
                case "anim": yield return AnimCapture(); break;
                case "moves": yield return MovesCapture(); break;
                case "emoves": yield return EnemyMovesCapture(); break;
                case "gfxbench": yield return GfxBench(); break;
                case "ui": yield return UiCapture(); break;
                case "portraits": yield return PortraitCapture(); break;
                case "bosses": yield return BossShots(); break;
                case "bench": yield return Bench(); break;
                case "ultimates": yield return Ultimates(); break;
                case "legends": yield return Legends(); break;
                case "bossrush": yield return BossRushRun(); break;
                case "combos": yield return ComboTest(); break;
                case "weapons": yield return WeaponCheck(); break;
                case "forge": yield return ForgeTest(); break;
                case "ui2": yield return UiCapture2(); break;
                case "spells": yield return SpellCapture(); break;
                case "homecheck": yield return HomeCheck(); break;
                case "survdiag": yield return SurvivalDiag(); break;
                case "enemyatk": yield return EnemyAttackShots(); break;
                case "sets319": yield return Sets319(); break;
                case "audio319": yield return Audio319(); break;
                case "perf": yield return PerfCheck(); break;
                case "title": yield return TitleTest(); break;
                case "guestexit": yield return GuestExitTest(); break;
                case "training": yield return TrainingTest(); break;
                case "mastery": yield return MasteryTest(); break;
                case "audiogen": yield return AudioGenTest(); break;
                case "guarddiag": yield return GuardDiag(); break;
                case "versus": yield return VersusCheck(); break;
                default: R("unknown mode " + mode); break;
            }
        }

        /// <summary>
        /// Bản 3.19c: kiểm tra âm thanh trong engine - clip stereo nạp đúng, bước chân khi chạy, tiếng lệch trái / phải theo vị trí,
        /// chặn chồng tiếng, nhạc nhỏ xuống khi tối thượng, lọc thấp khi Pause, mức ra loa trái / phải thật (AudioListener.GetOutputData).
        /// </summary>
        IEnumerator Audio319()
        {
            // chi phí nạp lần đầu (process mới, chưa clip nào được nạp): Resources.Load + giải nén dữ liệu tiếng
            double total = 0;
            foreach (string n in new[] { "sp_tsunami", "sp_blackhole", "ult_cast", "hit_heavy", "win", "ko", "boss_phase", "sp_heal" })
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var c = Resources.Load<AudioClip>("Audio/" + n);
                double a = sw.Elapsed.TotalMilliseconds;
                string st0 = c != null ? c.loadState.ToString() : "-";
                if (c != null) c.LoadAudioData();
                double b = sw.Elapsed.TotalMilliseconds;
                total += b;
                R("LOADCOST " + n + " load=" + a.ToString("0.00") + "ms state=" + st0 + " +data=" + (b - a).ToString("0.00") + "ms -> " + (c != null ? c.loadState.ToString() : "-"));
            }
            R("LOADCOST total=" + total.ToString("0.0") + "ms");
            yield return Wait(3f);
            int loaded = 0, all = 0;
            foreach (var c in Resources.LoadAll<AudioClip>("Audio")) { if (c.loadType == AudioClipLoadType.Streaming) continue; all++; if (c.loadState == AudioDataLoadState.Loaded) loaded++; }
            R("WARMUP after 3s: " + loaded + "/" + all + " clips ready");
            foreach (string n in new[] { "music_menu", "music_battle", "music_battle2", "music_boss", "amb_forest", "amb_rain", "step1", "step_heavy", "sp_dragonflame", "lose" })
            {
                var c = Resources.Load<AudioClip>("Audio/" + n);
                R("CLIP " + n + (c == null ? " MISSING" : " ch=" + c.channels + " hz=" + c.frequency + " len=" + c.length.ToString("0.00") + " load=" + c.loadType));
            }
            var gm = GameManager.I;
            gm.NewGame();
            si = new ScriptInput(); GameInput.Override = si;
            yield return EnterLevel(1);
            if (pc == null) { R("no player"); yield break; }
            pc.AddInvulnerable(60f);
            GameObject sg = GameObject.Find("Sfx");
            if (sg == null) { R("no Sfx object"); yield break; }
            var srcs = sg.GetComponents<AudioSource>();
            var music = sg.transform.Find("Music").GetComponent<AudioSource>();
            var lp = sg.transform.Find("Music").GetComponent<AudioLowPassFilter>();
            R("voices=" + srcs.Length + " music=" + (music.clip != null ? music.clip.name : "none") + " amb=" + (sg.transform.Find("Ambience").GetComponent<AudioSource>().clip != null ? sg.transform.Find("Ambience").GetComponent<AudioSource>().clip.name : "none"));

            // mixer thật: phát thử MỌI tiếng, xem mỗi tiếng có ra đúng nhóm không
            {
                int ok = 0, bad = 0, none = 0; var badList = new List<string>();
                foreach (var c in Resources.LoadAll<AudioClip>("Audio"))
                {
                    if (c.loadType == AudioClipLoadType.Streaming) continue;
                    string want = Sfx.GroupNameOf(c.name);
                    if (want == "Music" || want == "Ambience") continue;
                    Sfx.Play(c.name, 0.2f);
                    AudioSource hit = null; foreach (var a in srcs) if (a.clip == c && a.isPlaying) hit = a;
                    string got = hit == null ? null : (hit.outputAudioMixerGroup != null ? hit.outputAudioMixerGroup.name : "(direct)");
                    if (got == null) none++; else if (got == want) ok++; else { bad++; badList.Add(c.name + ":" + got + "/" + want); }
                    foreach (var a in srcs) a.Stop();
                }
                var am = sg.transform.Find("Ambience").GetComponent<AudioSource>();
                R("ROUTE ok=" + ok + " wrong=" + bad + " notPlaying=" + none + " music=" + (music.outputAudioMixerGroup != null ? music.outputAudioMixerGroup.name : "(direct)") + " amb=" + (am.outputAudioMixerGroup != null ? am.outputAudioMixerGroup.name : "(direct)") + " " + string.Join(",", badList.ToArray()));
                yield return Wait(0.2f);
            }
            // ghi lại mọi tiếng bắt đầu phát (tên + pan) trong một khoảng thời gian
            var seen = new Dictionary<AudioSource, float>();
            Func<float, Action, IEnumerator> watch = null;
            var log = new List<string>();
            watch = (sec, act) => WatchSfx(srcs, sec, act, log);

            // 1) chạy sang phải 1.6s -> phải có tiếng bước chân
            log.Clear(); si.right = true;
            yield return watch(1.6f, null);
            si.Release();
            int steps = log.FindAll(x => x.StartsWith("step")).Count;
            R("RUN steps=" + steps + " : " + string.Join(" ", log.ToArray()));

            // 2) đánh 4 nhát -> tiếng vung / trúng có pan theo vị trí
            log.Clear();
            yield return watch(2.2f, () => { if (Time.frameCount % 20 == 0) si.PressAttack(); });
            R("ATTACK : " + string.Join(" ", log.ToArray()));

            // 3) chặn chồng tiếng: gọi "hit" 4 lần trong 1 khung hình -> chỉ 2 kênh phát
            Sfx.Play("hit", 1f); Sfx.Play("hit", 1f); Sfx.Play("hit", 1f); Sfx.Play("hit", 1f);
            yield return null;
            int hits = 0; foreach (var a in srcs) if (a.isPlaying && a.clip != null && a.clip.name == "hit" && a.time < 0.1f) hits++;
            R("BURST 4 calls -> playing=" + hits);

            // 4) lệch trái / phải: tiếng ở mép phải màn hình -> loa phải to hơn
            yield return Wait(0.6f);
            Camera cam = Camera.main;
            float half = cam.orthographicSize * cam.aspect;
            float[] l = new float[2048], r = new float[2048];
            for (int side = 1; side >= -1; side -= 2)
            {
                Sfx.PlayAt("hit_heavy", cam.transform.position + new Vector3(side * half, 0f, 0f), 1f);
                float bl = 0f, br = 0f, until = Time.realtimeSinceStartup + 0.35f;
                while (Time.realtimeSinceStartup < until)
                {
                    AudioListener.GetOutputData(l, 0); AudioListener.GetOutputData(r, 1);
                    float a = Rms(l), b = Rms(r);
                    if (a + b > bl + br) { bl = a; br = b; }
                    yield return null;
                }
                R("PAN " + (side > 0 ? "right" : "left") + "-edge peakRmsL=" + bl.ToString("0.0000") + " peakRmsR=" + br.ToString("0.0000"));
                yield return Wait(0.6f);
            }

            // 5) nhạc nhỏ xuống khi tối thượng
            yield return Wait(1.5f);
            float v0 = music.volume;
            Sfx.Play("ult_cast", 0.9f);
            yield return Wait(0.3f);
            float v1 = music.volume;
            yield return Wait(3f);
            R("DUCK music vol before=" + v0.ToString("0.000") + " during=" + v1.ToString("0.000") + " after=" + music.volume.ToString("0.000"));

            // 6) Pause: lọc thấp nhạc
            Sfx.SetMuffled(true);
            yield return Wait(0.6f);
            float cutP = lp.cutoffFrequency, volP = music.volume;
            Sfx.SetMuffled(false);
            yield return Wait(0.6f);
            R("MUFFLE paused cutoff=" + cutP.ToString("0") + " vol=" + volP.ToString("0.000") + " resumed cutoff=" + lp.cutoffFrequency.ToString("0") + " vol=" + music.volume.ToString("0.000"));

            // 7) phép: tiếng niệm riêng
            log.Clear();
            bool cast = false;
            yield return watch(0.4f, () => { if (!cast) { cast = true; Sfx.Spell(SpellId.DragonFlame, pc.transform.position); } });
            R("SPELL : " + string.Join(" ", log.ToArray()));
            GameInput.Override = null;
        }

        /// <summary>
        /// Bản 3.19c: đo thời gian khung hình thật (tốc độ 1x) khi bot đánh boss nặng hiệu ứng nhất. SW_ARG2 = các màn (mặc định 40,50), SW_ARG = giây mỗi màn (20).
        /// Ghi trung bình / p95 / p99 / tệ nhất, số khung > 33 ms, số lần GC và bộ nhớ managed tăng.
        /// </summary>
        IEnumerator PerfCheck()
        {
            var gm = GameManager.I;
            gm.NewGame();
            var p = gm.Progress;
            for (int l = 1; l <= 50; l++) p.MarkCleared(l);
            p.level = 50; p.gold = 9999999;
            foreach (SpellDef d in Spells.Active) { p.learnedIds.Add((int)d.id); p.learnedRanks.Add(Spells.MaxRank); }
            SpellId[] eq = { SpellId.Tempest, SpellId.FlameNova, SpellId.Heal, SpellId.BlackHole };
            p.Normalize(gm.Config, gm.Items);
            for (int i = 0; i < eq.Length; i++) gm.EquipSpell((int)eq[i], i);
            bot = new PlayBot(BotProfile.Get("good"));
            GameInput.Override = bot;
            var lvList = new List<int>();
            foreach (string s in Env("SW_ARG2", "40,50").Split(',')) { int v; if (int.TryParse(s, out v)) lvList.Add(v); }
            float secs = EnvF("SW_ARG", 20f);
            foreach (int lv in lvList)
            {
                yield return EnterLevel(lv);
                if (pc == null) continue;
                pc.AddInvulnerable(secs + 10f); pc.InfiniteMana = true;
                Time.timeScale = 1f;
                var ft = new List<float>(4096); var spikes = new System.Text.StringBuilder(); float tStart = Time.realtimeSinceStartup;
                int gc0 = System.GC.CollectionCount(0);
                long mem0 = System.GC.GetTotalMemory(false);
                float end = Time.realtimeSinceStartup + secs, last = Time.realtimeSinceStartup;
                yield return null;
                while (Time.realtimeSinceStartup < end)
                {
                    bot.Tick();
                    float now = Time.realtimeSinceStartup;
                    float ms = (now - last) * 1000f; ft.Add(ms); last = now;
                    if (ms > 33.3f) spikes.Append(" " + (now - tStart).ToString("0.0") + "s:" + ms.ToString("0") + "ms");
                    yield return null;
                }
                ft.Sort();
                float sum = 0f; int slow = 0; foreach (float x in ft) { sum += x; if (x > 33.3f) slow++; }
                R("PERF lv " + lv + " frames=" + ft.Count + " avg=" + (sum / ft.Count).ToString("0.00") + "ms p95=" + ft[(int)(ft.Count * 0.95f)].ToString("0.00") + " p99=" + ft[(int)(ft.Count * 0.99f)].ToString("0.00")
                  + " max=" + ft[ft.Count - 1].ToString("0.0") + " >33ms=" + slow + " gc0=" + (System.GC.CollectionCount(0) - gc0) + " managedDelta=" + ((System.GC.GetTotalMemory(false) - mem0) / 1024) + "KB"
                  + " objects=" + FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Length + " sprites");
                if (spikes.Length > 0) R("PERF spikes lv " + lv + ":" + spikes);
            }
            GameInput.Override = null;
        }
        /// <summary>Bản 3.19d: màn đăng nhập + loading - chụp ô đăng nhập (Khách), tạo tài khoản, chụp thanh loading giữa chừng, đo thời gian; mở lại (đã nhớ tài khoản) và chụp.</summary>
        /// <summary>Settings có nút Exit Game kèm hộp hỏi lại; Esc / đóng thì hộp hỏi đóng trước.</summary>
        IEnumerator GuestExitTest()
        {
            yield return Wait(2f);
            HomeScreen hs = FindFirstObjectByType<HomeScreen>();
            var settings = (SettingsPanel)F(hs, "settings");
            settings.Show(); yield return Wait(0.8f);
            Shot("guest_03_settings");
            Call(settings, "OnExit"); yield return Wait(0.8f);
            var ec = (ConfirmDialog)F(settings, "exitConfirm");
            R("EXIT confirmOpen=" + ec.IsOpen + " settingsOpen=" + settings.IsOpen);
            Shot("guest_04_exit_confirm");
            settings.Hide(); yield return Wait(0.6f);
            R("EXIT after Esc-like hide confirmOpen=" + ec.IsOpen + " settingsOpen=" + settings.IsOpen);
            settings.Hide(); yield return Wait(0.6f);
        }

        IEnumerator TitleTest()
        {
            if (Accounts.LoggedIn) Accounts.Logout();
            yield return Wait(1f);
            var ts = TitleScreen.Open();
            yield return Wait(1.2f);
            Shot("title_01_form");
            var user = (InputField)F(ts, "user"); var pass = (InputField)F(ts, "pass");
            user.text = "ab"; pass.text = "x";
            ts.GetType().GetMethod("OnRegister", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(ts, null);
            yield return Wait(0.3f);
            R("TITLE bad register msg=\"" + ((Text)F(ts, "message")).text + "\" loggedIn=" + Accounts.LoggedIn);
            Shot("title_02_error");
            string name = "hero_" + UnityEngine.Random.Range(1000, 9999);
            user.text = name; pass.text = "secret1";
            float t0 = Time.realtimeSinceStartup;
            ts.GetType().GetMethod("OnRegister", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(ts, null);
            bool shot = false;
            while (TitleScreen.IsOpen && Time.realtimeSinceStartup - t0 < 20f)
            {
                var pct = (Text)F(ts, "loadPct");
                if (!shot && pct != null && pct.text.Length > 0 && int.Parse(pct.text.TrimEnd('%')) >= 45) { Shot("title_03_loading"); shot = true; R("TITLE loading at " + pct.text + " label=" + ((Text)F(ts, "loadLabel")).text + " after " + (Time.realtimeSinceStartup - t0).ToString("0.00") + "s"); }
                yield return null;
            }
            R("TITLE closed=" + !TitleScreen.IsOpen + " after " + (Time.realtimeSinceStartup - t0).ToString("0.00") + "s account=" + Accounts.Current);
            int clips = 0, ready = 0; foreach (var c in Resources.LoadAll<AudioClip>("Audio")) { if (c.loadType == AudioClipLoadType.Streaming) continue; clips++; if (c.loadState == AudioDataLoadState.Loaded) ready++; }
            R("TITLE preloaded audio " + ready + "/" + clips);
            yield return Wait(1f);
            Shot("title_04_home");
            ts = TitleScreen.Open();
            yield return Wait(1.2f);
            Shot("title_05_signed");
            ts.GetType().GetMethod("OnLogout", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(ts, null);
            yield return Wait(0.5f);
            R("TITLE after logout loggedIn=" + Accounts.LoggedIn + " formVisible=" + ((GameObject)F(ts, "formPanel")).activeSelf);
            Shot("title_06_loggedout");
            user = (InputField)F(ts, "user"); pass = (InputField)F(ts, "pass");
            user.text = name; pass.text = "wrong";
            ts.GetType().GetMethod("OnLogin", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(ts, null);
            yield return Wait(0.2f);
            R("TITLE wrong pass loggedIn=" + Accounts.LoggedIn);
            pass.text = "secret1";
            ts.GetType().GetMethod("OnLogin", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(ts, null);
            t0 = Time.realtimeSinceStartup;
            while (TitleScreen.IsOpen && Time.realtimeSinceStartup - t0 < 20f) yield return null;
            R("TITLE relogin closed=" + !TitleScreen.IsOpen + " in " + (Time.realtimeSinceStartup - t0).ToString("0.00") + "s account=" + Accounts.Current);
        }
        /// <summary>Bản 3.19i: Training - hình nộm quay mặt theo người chơi; bật "No spell cooldown" thì phép đang chờ hồi ngay.</summary>
        IEnumerator TrainingTest()
        {
            var gm = GameManager.I;
            gm.NewGame();
            gm.StartTraining();
            float t0 = Time.realtimeSinceStartup;
            while ((pc = PlayerController.Instance) == null || FindFirstObjectByType<TrainingPanel>() == null) { if (Time.realtimeSinceStartup - t0 > 20f) { R("training did not start"); yield break; } yield return null; }
            yield return Wait(1f);
            var waves = FindFirstObjectByType<WaveManager>();
            var e = waves.SpawnTraining(EnemyType.Melee, false, true, gm.Levels.Get(1));
            yield return Wait(0.5f);
            Vector3 ep = e.transform.position;
            pc.transform.position = new Vector3(ep.x + 2.5f, pc.transform.position.y, 0f);
            yield return Wait(0.4f);
            float faceRight = e.FacingDir;
            Shot("train_dummy_right");
            pc.transform.position = new Vector3(ep.x - 2.5f, pc.transform.position.y, 0f);
            yield return Wait(0.4f);
            float faceLeft = e.FacingDir;
            Shot("train_dummy_left");
            R("TRAIN dummy facing: player right -> " + faceRight + ", player left -> " + faceLeft);
            var sc = FindFirstObjectByType<SpellController>();
            var cd = (float[])sc.GetType().GetField("cooldownEnd", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(sc);
            var p = gm.Progress;
            pc.NoSpellCooldown = false; pc.AddMana(9999f);
            p.spellSlots[0] = (int)SpellId.SlashWave;
            sc.TryCast(0);
            yield return Wait(0.3f);
            float before = cd[0] - Time.time;
            var tp = FindFirstObjectByType<TrainingPanel>();
            // bấm nút "No spell cooldown" thật (tìm theo chữ trên nút)
            Button btn = null;
            foreach (var b in tp.GetComponentsInChildren<Button>(true)) { var tx = b.GetComponentInChildren<Text>(); if (tx != null && tx.text.StartsWith("No spell cooldown")) btn = b; }
            if (btn == null) foreach (var b in FindObjectsByType<Button>(FindObjectsSortMode.None)) { var tx = b.GetComponentInChildren<Text>(); if (tx != null && tx.text.StartsWith("No spell cooldown")) btn = b; }
            if (btn != null) btn.onClick.Invoke();
            yield return null;
            float after = cd[0] - Time.time;
            R("TRAIN cooldown slot0 before toggle=" + before.ToString("0.0") + "s after toggle=" + Mathf.Max(0f, after).ToString("0.0") + "s noCd=" + pc.NoSpellCooldown + " button=" + (btn != null));
        }
        /// <summary>Bản 3.19j: 8 Mastery mới (trước chỉ "đánh thêm 1 lần") - niệm từng phép ở rank tối đa, đo đúng hiệu ứng.</summary>
        IEnumerator MasteryTest()
        {
            var gm = GameManager.I;
            gm.NewGame();
            var p = gm.Progress;
            for (int l = 1; l <= 49; l++) p.MarkCleared(l);
            p.level = 60;
            p.learnedIds.Clear(); p.learnedRanks.Clear();
            foreach (SpellDef d in Spells.Active) { p.learnedIds.Add((int)d.id); p.learnedRanks.Add(Spells.MaxRank); }
            si = new ScriptInput(); GameInput.Override = si;
            yield return EnterLevel(12);
            if (pc == null) yield break;
            EnemyAI(false);
            var sc = FindFirstObjectByType<SpellController>();
            var cdF = sc.GetType().GetField("cooldownEnd", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var cd = (float[])cdF.GetValue(sc);
            pc.AddInvulnerable(600f);
            SpellId[] ids = { SpellId.SlashWave, SpellId.Quake, SpellId.ChainLightning, SpellId.MeteorFall, SpellId.StunBolt, SpellId.ThousandCuts, SpellId.DragonFlame, SpellId.Tsunami };
            foreach (SpellId id in ids)
            {
                var e = dm.Opponent;
                if (e == null || e.Dying) { R("opponent gone"); break; }
                e.Health.Heal(e.Health.Max);
                Place(-2.5f, id == SpellId.Tsunami ? 2.5f : 3f);
                yield return Wait(2.5f);
                pc.InfiniteMana = false;
                pc.AddMana(9999f);
                pc.Health.Heal(pc.Health.Max); pc.Health.Damage(Mathf.RoundToInt(pc.Health.Max * 0.4f));    // để đo hồi máu
                float hp0 = pc.Health.Current, mana0 = pc.Mana, ex0 = e.transform.position.x, px0 = pc.transform.position.x;
                cd[(int)SpellId.Heal] = Time.time + 10f;                     // phép khác đang chờ để đo Meteor giảm hồi chiêu
                float otherCd0 = cd[(int)SpellId.Heal] - Time.time;
                sc.ResetCooldowns(); cd[(int)SpellId.Heal] = Time.time + 10f;
                p.spellSlots[0] = (int)id; sc.TryCast(0);
                float manaAfterCast = pc.Mana;
                yield return Wait(id == SpellId.Tsunami ? 4.5f : (id == SpellId.ThousandCuts ? 1.6f : 1.4f));
                var info = new List<StatusInfo>(); e.CollectStatus(info);
                string st = ""; foreach (var s in info) st += s.label + " ";
                R("MASTERY " + id + " | hp " + hp0.ToString("0") + "->" + pc.Health.Current + " | mana after cast " + manaAfterCast.ToString("0") + " -> " + pc.Mana.ToString("0")
                  + " | atk buff " + F(pc, "atkBuffPct") + " | shield " + F(pc, "shieldAmount") + " | enemy status [" + st.Trim() + "] moveMult " + e.MoveMult.ToString("0.00")
                  + " | enemy dist " + Mathf.Abs(ex0 - px0).ToString("0.0") + "->" + Mathf.Abs(e.transform.position.x - pc.transform.position.x).ToString("0.0")
                  + " | other cd 10.0->" + Mathf.Max(0f, cd[(int)SpellId.Heal] - Time.time).ToString("0.0"));
            }
            GameInput.Override = null;
        }
        /// <summary>Bản 3.19k: chạy bộ tạo âm thanh NGAY TRONG Unity (Assets/Editor/Audio), so từng byte với file đang dùng; kiểm tra phân nhóm mixer.</summary>
        IEnumerator AudioGenTest()
        {
            Type gen = Type.GetType("AudioGen, Assembly-CSharp-Editor"), win = Type.GetType("ShadowWarrior.AudioGenWindow, Assembly-CSharp-Editor");
            R("AGEN types generator=" + (gen != null) + " window=" + (win != null));
            if (gen == null || win == null) yield break;
            string dir = Path.Combine(Path.GetTempPath(), "sw_audiogen_test");
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            var sw = System.Diagnostics.Stopwatch.StartNew();
            gen.GetMethod("Run").Invoke(null, new object[] { dir, true });
            { var rr = new System.Random(7); R("AGEN random7 " + rr.NextDouble().ToString("R") + " " + rr.NextDouble().ToString("R") + " " + rr.NextDouble().ToString("R")); }
            R("AGEN run " + sw.Elapsed.TotalSeconds.ToString("0.0") + "s");
            int same = 0, total = 0, maxDiff = 0; var diff = new List<string>();
            foreach (string p in Directory.GetFiles(dir, "*.wav"))
            {
                total++;
                string q = "Assets/Resources/Audio/" + Path.GetFileName(p);
                byte[] a = File.ReadAllBytes(p), b = File.Exists(q) ? File.ReadAllBytes(q) : new byte[0];
                bool eq = a.Length == b.Length;
                if (eq) for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) { eq = false; break; }
                if (eq) { same++; continue; }
                {
                    int md = 0; if (a.Length == b.Length) for (int i = 44; i + 1 < a.Length; i += 2) md = Mathf.Max(md, Mathf.Abs(BitConverter.ToInt16(a, i) - BitConverter.ToInt16(b, i)));
                    diff.Add(Path.GetFileNameWithoutExtension(p) + (a.Length != b.Length ? "(len)" : ":" + md));
                }
                if (a.Length == b.Length) for (int i = 44; i + 1 < a.Length; i += 2) maxDiff = Mathf.Max(maxDiff, Mathf.Abs(BitConverter.ToInt16(a, i) - BitConverter.ToInt16(b, i)));
            }
            R("AGEN identical " + same + "/" + total + " maxSampleDiff=" + maxDiff + "/32767 diff=[" + string.Join(",", diff.GetRange(0, Mathf.Min(130, diff.Count)).ToArray()) + "]");
            Directory.Delete(dir, true);
            var ch = (List<string>)win.GetMethod("Generate").Invoke(null, new object[] { true }); R("AGEN Generate button changed " + ch.Count + " file(s): " + string.Join(",", ch.ToArray()));
            var counts = new Dictionary<string, int>();
            foreach (var c in Resources.LoadAll<AudioClip>("Audio")) { string g = Sfx.GroupNameOf(c.name); int n; counts.TryGetValue(g, out n); counts[g] = n + 1; }
            var sb = new System.Text.StringBuilder(); foreach (var kv in counts) sb.Append(kv.Key + "=" + kv.Value + " ");
            R("AGEN groups " + sb + "| mixer: " + ((string)win.GetMethod("MixerReport").Invoke(null, null)).Replace("\n", " "));
        }
        IEnumerator WatchSfx(AudioSource[] srcs, float sec, Action act, List<string> log)
        {
            var lastT = new Dictionary<AudioSource, float>();
            var lastClip = new Dictionary<AudioSource, AudioClip>();
            float end = Time.realtimeSinceStartup + sec;
            while (Time.realtimeSinceStartup < end)
            {
                if (act != null) act();
                foreach (var a in srcs)
                {
                    bool on = a.isPlaying && a.clip != null;
                    float pt; AudioClip pc0;
                    bool had = lastT.TryGetValue(a, out pt); lastClip.TryGetValue(a, out pc0);
                    if (on && (!had || pc0 != a.clip || a.time + 0.001f < pt))      // vừa bắt đầu (mới phát / đổi clip / tua lại đầu)
                        log.Add(a.clip.name + "@" + a.panStereo.ToString("0.00"));
                    if (on) { lastT[a] = a.time; lastClip[a] = a.clip; } else { lastT.Remove(a); lastClip.Remove(a); }
                }
                yield return null;
                if (si != null) si.EndFrame();
            }
        }

        static float Rms(float[] x) { double s = 0; for (int i = 0; i < x.Length; i++) s += x[i] * x[i]; return (float)Math.Sqrt(s / x.Length); }

        /// <summary>
        /// Bản 3.19: người chơi đứng yên (bất tử) để đối thủ đánh; chụp mỗi 0.2s (SW_ARG = số ảnh, mặc định 30) ở các màn SW_ARG2 (mặc định 1,4).
        /// Có trang bị 4 phép + đầy mana để kiểm tra icon phép sẵn sàng. Ghi độ cao chân / đỉnh hình đối thủ so với người chơi.
        /// </summary>
        IEnumerator EnemyAttackShots()
        {
            var gm = GameManager.I;
            gm.NewGame();
            var p = gm.Progress;
            for (int l = 1; l <= 30; l++) p.MarkCleared(l);
            p.level = 40;
            SpellId[] learn = { SpellId.AquaLance, SpellId.Heal, SpellId.Flood, SpellId.SlashWave };
            for (int i = 0; i < learn.Length; i++) { p.gold = 999999; gm.BuyScroll((int)learn[i]); gm.UseScroll((int)learn[i]); }
            p.Normalize(gm.Config, gm.Items);
            for (int i = 0; i < learn.Length; i++) gm.EquipSpell((int)learn[i], i);
            si = new ScriptInput(); GameInput.Override = si;
            var lvList = new List<int>();
            foreach (string s in Env("SW_ARG2", "1,4").Split(',')) { int v; if (int.TryParse(s, out v)) lvList.Add(v); }
            int shots = EnvI("SW_ARG", 30);
            foreach (int lv in lvList)
            {
                yield return EnterLevel(lv);
                if (pc == null) continue;
                pc.AddInvulnerable(120f);
                pc.AddMana(999f);
                R("ENEMYATK lv " + lv + " slots " + string.Join(",", p.spellSlots.ConvertAll(x => x.ToString()).ToArray()) + " unlocked " + p.SpellSlotsUnlocked);
                for (int k = 0; k < shots; k++)
                {
                    yield return Wait(0.2f);
                    pc.AddMana(999f);
                    if (dm != null) SF(dm, "timeLeft", 99f);
                    Shot("eatk_" + lv + "_" + k.ToString("00"));
                    var e = dm != null ? dm.Opponent : null;
                    if (e == null) continue;
                    float top = -99f;
                    foreach (var r in e.visual.GetComponentsInChildren<SpriteRenderer>()) if (r.enabled && r.sprite != null) top = Mathf.Max(top, r.bounds.max.y);
                    float ptop = -99f;
                    foreach (var r in pc.visual.GetComponentsInChildren<SpriteRenderer>()) if (r.enabled && r.sprite != null) ptop = Mathf.Max(ptop, r.bounds.max.y);
                    R("eatk " + lv + "_" + k.ToString("00") + " anim=" + F(e, "currentAnim") + " ey=" + e.transform.position.y.ToString("0.00") + " etop=" + top.ToString("0.00")
                      + " py=" + pc.transform.position.y.ToString("0.00") + " ptop=" + ptop.ToString("0.00") + " eh=" + e.height.ToString("0.00") + " escale=" + e.transform.lossyScale.y.ToString("0.00"));
                }
            }
            GameInput.Override = null;
        }

        /// <summary>
        /// Bản 3.19: kiểm tra 3 bộ đồ mới (mặc đủ 5 món từng bộ, ghi chỉ số thưởng bộ, chụp Backpack) và tài khoản cục bộ
        /// (tạo / đăng xuất / đăng nhập sai / đăng nhập đúng, tiến trình đi theo tài khoản; chụp Settings + hộp đăng nhập).
        /// </summary>
        IEnumerator Sets319()
        {
            var gm = GameManager.I;
            gm.NewGame();
            var p = gm.Progress;
            for (int l = 1; l <= 50; l++) p.MarkCleared(l);
            p.level = 50; p.gold = 999999;
            string[] sets = { "zephyr", "thornguard", "wraith" };
            string[][] ids = {
                new[] { "zephyr_dagger", "zephyr_helm", "zephyr_armor", "zephyr_legs", "zephyr_boots" },
                new[] { "thornguard_gloves", "thornguard_helm", "thornguard_armor", "thornguard_legs", "thornguard_boots" },
                new[] { "wraith_sword", "wraith_helm", "wraith_armor", "wraith_legs", "wraith_boots" } };
            foreach (string[] arr in ids) foreach (string id in arr) { ItemData it = gm.Items.Find(id); if (it == null) R("MISSING item " + id); else if (!p.Owns(id)) p.ownedItems.Add(id); }
            gm.GoHome();
            yield return Wait(2.5f);
            HomeScreen hs = FindFirstObjectByType<HomeScreen>();
            if (hs == null) { R("no HomeScreen"); yield break; }
            for (int s = 0; s < 3; s++)
            {
                foreach (string id in ids[s]) gm.EquipItem(gm.Items.Find(id));
                EquipBonus b = p.Bonus(gm.Config, gm.Items);
                int[] c = p.SetCounts(gm.Items);
                ItemData w = gm.Items.Find(ids[s][0]);
                R("SET " + sets[s] + " count=" + c[5 + s] + " tier=" + w.tier + " rarity=" + w.rarity + " atk=" + w.atk + " price=" + w.price
                  + " evade=" + b.evadeChance + " dodgeMana=" + b.dodgeMana + " counter=" + b.dodgeCounter + " haste=" + b.dodgeHaste + " slash=" + b.dodgeSlash
                  + " thorns=" + b.thornsPct + " retaliate=" + b.blockRetaliate + " perfHeal=" + b.perfectHeal + " postBlock=" + b.postBlockBonus
                  + " crit=" + b.crit + " critMult=" + b.critMult + " critMana=" + b.critMana + " sureCrit=" + b.sureCritEvery + " def=" + b.def + " move=" + b.moveMult);
                HomePanel bp = (HomePanel)F(hs, "backpack");
                SF(bp, "selectedItem", ids[s][2]);
                bp.Show(); yield return Wait(0.9f);
                Call(bp, "Refresh"); yield return Wait(0.4f);
                Shot("set_" + sets[s]);
                bp.Hide(); yield return Wait(0.5f);
            }
            // tài khoản cục bộ
            string msg;
            int lvGuest = p.level;
            bool ok1 = Accounts.Register("tester_" + UnityEngine.Random.Range(1000, 9999), "pass1234", out msg);
            string user = Accounts.Current;
            R("ACCOUNT register=" + ok1 + " user=" + user + " level=" + gm.Progress.level + " (guest had " + lvGuest + ") msg=" + msg);
            HomePanel st = (HomePanel)F(hs, "settings");
            st.Show(); yield return Wait(0.9f); Shot("acc_settings_loggedin");
            Accounts.Logout();
            R("ACCOUNT logout loggedIn=" + Accounts.LoggedIn + " guestLevel=" + gm.Progress.level);
            st.Hide(); yield return Wait(0.4f); st.Show(); yield return Wait(0.9f); Shot("acc_settings_guest");
            bool bad = Accounts.Login(user, "wrong", out msg);
            bool good = Accounts.Login(user, "pass1234", out msg);
            R("ACCOUNT wrongPass=" + bad + " rightPass=" + good + " level=" + gm.Progress.level + " msg=" + msg);
            Accounts.Logout();
            st.Hide(); yield return Wait(0.4f);
            st.Show(); yield return Wait(0.6f);
            Canvas cv = FindFirstObjectByType<Canvas>();
            ClickLabel(cv.transform, "Log in"); yield return Wait(0.8f);
            Shot("acc_login_dialog");
            hs.OnAccountChanged();
            yield return Wait(0.5f);
        }

        // ------------------------------------------------------------ tiện ích
        IEnumerator EnterLevel(int level)
        {
            var gm = GameManager.I;
            GameplayController prev = FindFirstObjectByType<GameplayController>();
            gm.StartLevel(level);
            float t = Time.realtimeSinceStartup;
            while (true)
            {
                gcur = FindFirstObjectByType<GameplayController>();
                if (gcur != null && gcur != prev && PlayerController.Instance != null)
                {
                    dm = FindFirstObjectByType<DuelManager>();
                    if (dm != null && dm.Opponent != null && dm.Fighting) break;
                }
                if (Time.realtimeSinceStartup - t > 40f) { R("level " + level + " did not start"); yield break; }
                yield return null;
            }
            pc = PlayerController.Instance;
        }

        /// <summary>Chờ n khung hình, xoá các phím bấm 1 lần sau khung đầu.</summary>
        IEnumerator Frames(int n)
        {
            for (int i = 0; i < n; i++) { yield return null; if (si != null) si.EndFrame(); }
        }

        void EnemyAI(bool on)
        {
            var b = dm.Opponent.GetComponent<DuelBrain>();
            if (b != null) b.Active = on;
            if (dm.Opponent.Brain != null) { if (on) dm.Opponent.Brain.Resume(); else dm.Opponent.Brain.Halt(); }
        }

        void Place(float px, float gap)
        {
            pc.Teleport(px, 1);
            dm.Opponent.TeleportTo(px + gap);
        }

        // Chụp một dải khung hình: mỗi `every` khung lấy 1 ô cắt quanh điểm giữa 2 đấu sĩ.
        class StripJob { public Texture2D tex; public int cols, rows, cw, ch, n; public string name; }
        const int RW = 1600, RH = 900;

        StripJob NewStrip(string name, int count, int cols = 6, int cw = 320, int ch = 260)
        {
            int rows = Mathf.CeilToInt(count / (float)cols);
            var j = new StripJob { name = name, cols = cols, rows = rows, cw = cw, ch = ch };
            j.tex = new Texture2D(cols * cw, rows * ch, TextureFormat.RGB24, false);
            var px = new Color32[cols * cw * rows * ch];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(20, 20, 24, 255);
            j.tex.SetPixels32(px);
            return j;
        }

        void Grab(StripJob j, float focusX, float focusY)
        {
            if (j.n >= j.cols * j.rows) return;
            Camera cam = Camera.main;
            var rt = RenderTexture.GetTemporary(RW, RH, 24);
            var old = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            Vector3 vp = cam.WorldToViewportPoint(new Vector3(focusX, focusY, 0f));
            int cx = Mathf.Clamp(Mathf.RoundToInt(vp.x * RW) - j.cw / 2, 0, RW - j.cw);
            int cy = Mathf.Clamp(Mathf.RoundToInt(vp.y * RH) - j.ch / 2, 0, RH - j.ch);
            RenderTexture.active = rt;
            int col = j.n % j.cols, row = j.n / j.cols;
            // ReadPixels: gốc toạ độ nguồn ở góc dưới-trái trên D3D khi đọc từ RT -> dùng trực tiếp
            j.tex.ReadPixels(new Rect(cx, cy, j.cw, j.ch), col * j.cw, (j.rows - 1 - row) * j.ch);
            RenderTexture.active = null;
            cam.targetTexture = old;
            RenderTexture.ReleaseTemporary(rt);
            j.n++;
        }

        void Save(StripJob j)
        {
            j.tex.Apply();
            File.WriteAllBytes(Path.Combine(OutDir, j.name + ".png"), j.tex.EncodeToPNG());
            Destroy(j.tex);
            R("strip " + j.name + " frames=" + j.n);
        }

        float MidX { get { return (pc.transform.position.x + dm.Opponent.transform.position.x) * 0.5f; } }
        float focusYOff;
        float FocusY { get { return ArenaBounds.GroundY(GameManager.I.Config) + 1.25f + focusYOff; } }

        /// <summary>Chạy `total` khung hình, cứ `every` khung chụp 1 ô. act(i) được gọi trước mỗi khung để bấm phím.</summary>
        IEnumerator Record(string name, int total, int every, Action<int> act, bool followPlayer = false, int cols = 6, int cw = 320, int ch = 260)
        {
            var j = NewStrip(name, Mathf.CeilToInt(total / (float)every), cols, cw, ch);
            for (int i = 0; i < total; i++)
            {
                if (act != null) act(i);
                yield return null;
                if (i % every == 0) Grab(j, followPlayer ? pc.transform.position.x + 0.6f : MidX, FocusY);
                if (si != null) si.EndFrame();
            }
            Save(j);
            si.Release();
        }

        readonly HashSet<int> seenArrows = new HashSet<int>();
        int arrowShots;
        /// <summary>Bản 3.19m: mũi tên mới bắn ra ở đâu so với cung thủ và người chơi, có trúng không; dấu báo đòn nào đang hiện.</summary>
        void ArrowLog()
        {
            var pl = PlayerController.Instance; if (pl == null) return;
            foreach (var a in FindObjectsByType<ArrowProjectile>(FindObjectsSortMode.None))
            {
                if (!seenArrows.Add(a.GetInstanceID())) continue;
                float near = 99f; EnemyController who = null;
                foreach (var e in EnemyController.All) if (e != null && (e.type == EnemyType.Archer || e.IsBoss)) { float d = Mathf.Abs(e.transform.position.x - a.transform.position.x); if (d < near) { near = d; who = e; } }
                Bounds b = pl.ColliderBounds;
                R("ARROW at " + a.transform.position.ToString("0.00") + " from shooter dx=" + near.ToString("0.00") + (who != null ? " above its feet " + (a.transform.position.y - who.transform.position.y).ToString("0.00") : "") + " | player body y " + b.min.y.ToString("0.00") + ".." + b.max.y.ToString("0.00"));
            }
            foreach (var mk in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
                if ((mk.name == "TelegraphMark" || mk.name == "TelegraphAim") && mk.transform.parent != null && !(mk.GetComponentInParent<EnemyController>() != null && mk.GetComponentInParent<EnemyController>().IsBoss)) R("WARNING MARK STILL SHOWN on " + mk.transform.parent.name);
            if (arrowShots < 6 && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                foreach (var a in FindObjectsByType<ArrowProjectile>(FindObjectsSortMode.None))
                    if (Mathf.Abs(a.transform.position.x - pl.transform.position.x) < 2.2f) { Shot("arrow_" + arrowShots); arrowShots++; break; }
        }

        IEnumerator SurvivalDiag()
        {
            var gm = GameManager.I;
            bot = new PlayBot(BotProfile.Get(Env("SW_PROFILE", "average")));
            GameInput.Override = bot;
            float spd = EnvF("SW_SPEED", 4f);
            gm.StartSurvival();
            float t0 = Time.realtimeSinceStartup;
            GameplayController gc = null;
            while ((gc = FindFirstObjectByType<GameplayController>()) == null || PlayerController.Instance == null) { if (Time.realtimeSinceStartup - t0 > 30f) { R("survival did not start"); yield break; } yield return null; }
            float gameT = 0f, nextLog = 0f;
            int shots = 0;
            while (F(gc, "state").ToString() == "Running" && Time.realtimeSinceStartup - t0 < EnvF("SW_ARG", 120f))
            {
                if (Mathf.Approximately(Time.timeScale, GameSettings.Pace)) Time.timeScale = spd;
                if (Env("SW_ARG2", "") != "stand") bot.Tick();      // stand: đứng yên cho cung thủ bắn, giết quái cận chiến để không bị vây
                else
                {
                    var sp = PlayerController.Instance;
                    if (sp.Health.Current < sp.Health.Max) { R("HIT, lost " + (sp.Health.Max - sp.Health.Current)); sp.Health.Heal(sp.Health.Max); }
                    for (int i = 0; i < EnemyController.All.Count; i++) { var en = EnemyController.All[i]; if (en != null && !en.Dying && en.type != EnemyType.Archer) en.TakeDamage(9999); }
                }
                gameT += Time.deltaTime;
                ArrowLog();
                if (gameT >= nextLog)
                {
                    nextLog = gameT + 6f;
                    var p = PlayerController.Instance;
                    var wm = FindFirstObjectByType<WaveManager>();
                    var sb = new System.Text.StringBuilder();
                    sb.Append("t=" + gameT.ToString("0") + " wave=" + (wm != null ? wm.CurrentWave : -1) + " P x=" + p.transform.position.x.ToString("0.0") + " hp=" + p.Health.Current + " face=" + p.Facing + " atk=" + p.IsAttacking + " | ");
                    for (int i = 0; i < EnemyController.All.Count; i++)
                    {
                        var e = EnemyController.All[i];
                        if (e == null) continue;
                        sb.Append(e.type + "@" + e.transform.position.x.ToString("0.0") + "," + e.transform.position.y.ToString("0.0") + " hp" + (e.Health != null ? e.Health.Current : -1) + (e.Dying ? " dying" : "") + (e.IsHidden ? " hidden" : "") + "; ");
                    }
                    R(sb.ToString());
                    if (shots < 4 && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null) { Shot("surv_" + shots); shots++; }
                }
                yield return null;
            }
            Time.timeScale = 1f;
            GameInput.Override = null;
        }
        // Kiểm tra chức năng Home sau khi làm lại giao diện: thẻ "Fight" vào đúng màn kế tiếp, mở/đóng từng bảng không lỗi.
        IEnumerator HomeCheck()
        {
            var gm = GameManager.I;
            gm.NewGame();
            for (int l = 1; l <= 6; l++) gm.Progress.MarkCleared(l);
            gm.Progress.statPoints = 4;
            gm.SaveNow();
            gm.GoHome();
            yield return Wait(2.5f);
            HomeScreen hs = FindFirstObjectByType<HomeScreen>();
            if (hs == null) { R("no HomeScreen"); yield break; }
            foreach (string pn in new[] { "character", "backpack", "spellTree", "gems", "shop", "settings" })
            {
                HomePanel hp = (HomePanel)F(hs, pn);
                hp.Show(); yield return Wait(0.6f);
                bool open = hp.IsOpen;
                hp.Hide(); yield return Wait(0.5f);
                R("panel " + pn + " open=" + open + " closed=" + !hp.IsOpen);
            }
            Text sb = (Text)F(hs, "statBadge");
            R("statBadge active=" + sb.transform.parent.gameObject.activeSelf + " text=" + sb.text);
            R("nextCard: " + ((Text)F(hs, "nextTitle")).text + " | " + ((Text)F(hs, "nextWho")).text);
            Shot("home_check");
            Call(hs, "OnNextDuel");
            float t0 = Time.realtimeSinceStartup;
            while (FindFirstObjectByType<DuelManager>() == null && Time.realtimeSinceStartup - t0 < 20f) yield return null;
            R("OnNextDuel -> level " + gm.SelectedLevel + " duel=" + (FindFirstObjectByType<DuelManager>() != null));
        }
        // ------------------------------------------------------------ đo sức mạnh từng loại vũ khí
        /// <summary>
        /// Mỗi bậc (SW_ARG = "1,3,5") và mỗi loại vũ khí (SW_ARG2 = "Sword,Dagger,..." hoặc bỏ trống = cả 7): dựng nhân vật chuẩn
        /// (level, điểm cộng, giáp của bậc đó, không phép) rồi cho bot đánh 3 màn của chương (thường, Elite, thường) SW_ATTEMPTS lần.
        /// In: tỉ lệ thắng, thời gian hạ 1 hiệp, sát thương gây / nhận mỗi giây.
        /// </summary>
        IEnumerator Bench()
        {
            var gm = GameManager.I;
            BotProfile prof = BotProfile.Get(Env("SW_PROFILE", "average"));
            speed = EnvF("SW_SPEED", 6f);
            int reps = EnvI("SW_ATTEMPTS", 2);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            var tiers = new System.Collections.Generic.List<int>();
            foreach (string s in Env("SW_ARG", "1,3,5").Split(',')) { int v; if (int.TryParse(s, out v)) tiers.Add(v); }
            var kinds = new System.Collections.Generic.List<WeaponKind>();
            foreach (string s in Env("SW_ARG2", "Sword,Dagger,Spear,Greatsword,Staff,Kusarigama,Gloves").Split(','))
                kinds.Add((WeaponKind)Enum.Parse(typeof(WeaponKind), s.Trim(), true));
            string[] armorSlots = { "helm", "armor", "legs", "boots" };
            foreach (int tier in tiers)
                foreach (WeaponKind kind in kinds)
                {
                    int bas = (tier - 1) * 10;
                    gm.NewGame();
                    var p = gm.Progress;
                    for (int l = 1; l <= bas + 9; l++) p.MarkCleared(l);
                    p.level = bas + 5 + tier; p.gold = 9999999; p.statPoints = (p.level - 1) * gm.Config.statPointsPerLevel;
                    int guard = 0;
                    while (p.statPoints > 0 && guard++ < 900) gm.UpgradeStat(StatOrder[p.PointsSpent % StatOrder.Length]);
                    string set = ItemCatalog.SetNames[tier - 1].ToLower();
                    var ids = new System.Collections.Generic.List<string> { set + "_" + (kind == WeaponKind.Sword ? "sword" : kind.ToString().ToLower()) };
                    foreach (string a in armorSlots) ids.Add(set + "_" + a);
                    foreach (string id in ids)
                    {
                        ItemData it = gm.Items.Find(id);
                        if (it == null && id == ids[0])
                        {
                            // bản 3.19j: không phải bậc nào cũng có đủ 7 loại vũ khí trong bộ (vd bậc 3 Nightfall không có kiếm / giáo / gậy / găng)
                            // -> lấy vũ khí cùng loại có bậc gần nhất rồi quy ATK về bậc đang đo (so loại vũ khí, không so món đồ)
                            ItemData best = null;
                            foreach (ItemData c in gm.Items.items)
                                if (c.slot == ItemSlot.Weapon && c.weaponKind == kind && !c.bossDrop && !c.standalone && (best == null || Mathf.Abs(c.tier - tier) < Mathf.Abs(best.tier - tier))) best = c;
                            if (best != null)
                            {
                                ItemData refW = null;
                                foreach (ItemData c in gm.Items.items) if (c.slot == ItemSlot.Weapon && c.tier == best.tier && c.weaponKind == WeaponKind.Sword && !c.bossDrop && !c.standalone) refW = c;
                                ItemData refT = null;
                                foreach (ItemData c in gm.Items.items) if (c.slot == ItemSlot.Weapon && c.tier == tier && c.weaponKind == WeaponKind.Sword && !c.bossDrop && !c.standalone) refT = c;
                                if (refW != null && refT != null && refW.atk > 0) best.atk = Mathf.RoundToInt(best.atk * (float)refT.atk / refW.atk);
                                it = best;
                                R("bench: " + id + " missing -> using " + best.id + " (tier " + best.tier + ", atk scaled to " + best.atk + ")");
                            }
                        }
                        if (it == null) { R("bench: missing item " + id); continue; }
                        if (!p.Owns(it.id)) gm.BuyItem(it);
                        gm.EquipItem(it);
                    }
                    bot = new PlayBot(prof);
                    GameInput.Override = bot;
                    int wins = 0, n = 0, rounds = 0; float time = 0f; long dealt = 0, taken = 0; int atk = 0;
                    foreach (int lv in new[] { bas + 4, bas + 5, bas + 7 })
                        for (int r = 0; r < reps; r++)
                        {
                            yield return PlayLevel(lv, "bench " + kind + " t" + tier);
                            if (last == null || !last.finished) continue;
                            n++; if (last.won) wins++;
                            rounds += last.pw + last.ew; time += last.gameTime; dealt += last.dealt; taken += last.taken;
                            if (PlayerController.Instance != null) atk = PlayerController.Instance.Atk;
                        }
                    R(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                        "BENCH tier{0} {1,-10} win {2}/{3} | atk {4,3} | dps {5,5:0.0} | taken/s {6,5:0.00} | sec/round {7,5:0.0} | trade {8,5:0.0}",
                        tier, kind, wins, n, atk, dealt / Mathf.Max(0.1f, time), taken / Mathf.Max(0.1f, time), time / Mathf.Max(1, rounds), dealt / (float)Mathf.Max(1, taken)));
                }
            GameInput.Override = null;
        }

        // ------------------------------------------------------------ phép thường: dùng lần lượt từng phép (rank 3), chụp 3 khung hình mỗi phép
        // SW_ARG = danh sách tên phép cách nhau dấu phẩy (bỏ trống = tất cả phép thường)
        IEnumerator SpellCapture()
        {
            var gm = GameManager.I;
            gm.NewGame();
            var p = gm.Progress;
            for (int l = 1; l <= 49; l++) p.MarkCleared(l);
            p.level = 60;
            p.learnedIds.Clear(); p.learnedRanks.Clear();
            foreach (SpellDef d in Spells.Active) { p.learnedIds.Add((int)d.id); p.learnedRanks.Add(Spells.MaxRank); }
            si = new ScriptInput(); GameInput.Override = si;
            yield return EnterLevel(EnvI("SW_FROM", 45));
            if (pc == null) yield break;
            EnemyAI(false);
            var sc = FindFirstObjectByType<SpellController>();
            pc.AddInvulnerable(600f); pc.InfiniteMana = true;
            var ids = new System.Collections.Generic.List<int>();
            string only = Env("SW_ARG", "");
            if (only.Length > 0) { foreach (string s in only.Split(',')) ids.Add((int)(SpellId)Enum.Parse(typeof(SpellId), s.Trim(), true)); }
            else for (int id = 0; id < Spells.All.Length; id++) if (Spells.IsActive(id) && Spells.Get(id).tier < 5) ids.Add(id);
            float[] at = { 0.25f, 0.7f, 1.4f };
            // SW_BASE=1: chụp thêm ảnh nền ngay trước khi niệm (đo độ che màn hình) + tắt combo để banner / hiệu ứng combo không lẫn vào
            bool baseShot = Env("SW_BASE", "0") == "1";
            var combo = FindFirstObjectByType<ComboSystem>();
            foreach (int id in ids)
            {
                if (dm.Opponent == null || dm.Opponent.Dying) { R("opponent gone before " + (SpellId)id); break; }
                Place(-2.5f, 2.4f);
                yield return Wait(baseShot ? 2.6f : 0.6f);
                p.spellSlots[0] = id;
                sc.ResetCooldowns();
                pc.AddMana(9999f);
                SF(dm, "timeLeft", 170f); pc.AddInvulnerable(600f); if (pc.Health.Current < pc.Health.Max) pc.Health.Heal(pc.Health.Max);   // trận không hết giờ / nhân vật không chết giữa chừng
                if (baseShot)
                {
                    if (combo != null) SF(combo, "nextCombo", Time.time + 9999f);
                    dm.Opponent.ElementMarkUntil = 0f;
                    Shot("sp_" + ((SpellId)id).ToString().ToLower() + "_b", 1280, 720);
                }
                sc.TryCast(0);
                float tPrev = 0f;
                for (int k = 0; k < at.Length; k++)
                {
                    yield return Wait(at[k] - tPrev); tPrev = at[k];
                    Shot("sp_" + ((SpellId)id).ToString().ToLower() + "_" + k, 1280, 720);
                }
                yield return Wait(2.2f);
                R("SPELL " + (SpellId)id + " ok");
                if (dm.Opponent != null && !dm.Opponent.Dying) dm.Opponent.Health.Heal(dm.Opponent.Health.Max);
            }
            GameInput.Override = null;
        }

        // ------------------------------------------------------------ phép tối thượng: dùng lần lượt cả 10 phép rank 3, chụp ảnh giữa phép
        /// <summary>Phép tối thượng (bậc 5) theo thứ tự id; SW_ARG = danh sách tên để chỉ chụp vài phép.</summary>
        static System.Collections.Generic.List<int> UltIds()
        {
            var l = new System.Collections.Generic.List<int>();
            string only = Env("SW_ARG", "");
            if (only.Length > 0) { foreach (string s in only.Split(',')) l.Add((int)(SpellId)Enum.Parse(typeof(SpellId), s.Trim(), true)); return l; }
            for (int id = 0; id < Spells.All.Length; id++) if (Spells.IsActive(id) && Spells.Get(id).tier >= 5) l.Add(id);
            return l;
        }

        IEnumerator Ultimates()
        {
            var gm = GameManager.I;
            gm.NewGame();
            var p = gm.Progress;
            for (int l = 1; l <= 49; l++) p.MarkCleared(l);
            p.level = 60;
            p.learnedIds.Clear(); p.learnedRanks.Clear();
            foreach (SpellDef d in Spells.Active) { p.learnedIds.Add((int)d.id); p.learnedRanks.Add(Spells.MaxRank); }
            si = new ScriptInput(); GameInput.Override = si;
            int lv = EnvI("SW_FROM", 45);
            yield return EnterLevel(lv);
            if (pc == null) yield break;
            EnemyAI(false);
            var sc = FindFirstObjectByType<SpellController>();
            pc.AddInvulnerable(300f); pc.InfiniteMana = true;
            Place(-2.5f, 3.2f);
            foreach (int id in UltIds())
            {
                if (dm.Opponent == null || dm.Opponent.Dying) { R("opponent gone before " + (SpellId)id); break; }
                p.spellSlots[0] = id;
                sc.ResetCooldowns();
                pc.AddMana(9999f);
                {   // dọn vật thể còn sót của phép trước (cờ War Banner sống 10s từng lọt vào ảnh Phoenix Rebirth)
                    var us = FindFirstObjectByType<UltimateSpells>();
                    if (us != null)
                    {
                        us.StopAllCoroutines();
                        var liveObjs = (System.Collections.Generic.List<GameObject>)F(us, "live");
                        foreach (var go in liveObjs) if (go != null) Destroy(go);
                        liveObjs.Clear();
                    }
                    foreach (var fx in FindObjectsByType<PaintFx>(FindObjectsSortMode.None)) Destroy(fx.gameObject);
                }
                yield return null;          // Destroy chỉ có hiệu lực cuối khung hình: chờ 1 khung trước khi chụp ảnh nền
                SF(dm, "timeLeft", 170f); pc.AddInvulnerable(300f); if (pc.Health.Current < pc.Health.Max) pc.Health.Heal(pc.Health.Max);
                int hp0 = dm.Opponent.Health.Current;
                bool baseShot = Env("SW_BASE", "0") == "1";
                string un = "ult_" + ((SpellId)id).ToString().ToLower();
                if (baseShot)
                {
                    var combo = FindFirstObjectByType<ComboSystem>();
                    if (combo != null) SF(combo, "nextCombo", Time.time + 9999f);
                    dm.Opponent.ElementMarkUntil = 0f;
                    Shot(un + "_b", 1280, 720);
                }
                sc.TryCast(0);
                if (baseShot)
                {
                    yield return Wait(0.3f); Shot(un + "_0", 1280, 720);
                    yield return Wait(0.6f); Shot(un + "_1", 1280, 720);
                    yield return Wait(0.9f); Shot(un + "_2", 1280, 720);
                    yield return Wait(4.5f);      // phép tối thượng kéo dài: chờ tắt hẳn trước phép kế
                }
                else
                {
                    yield return Wait(0.9f);
                    Shot(un);
                    yield return Wait(2.6f);
                }
                int hp1 = dm.Opponent != null ? dm.Opponent.Health.Current : 0;
                R("ULT " + (SpellId)id + " dmg=" + (hp0 - hp1) + " playerHp=" + pc.Health.Current + "/" + pc.Health.Max);
                if (dm.Opponent != null && !dm.Opponent.Dying) dm.Opponent.Health.Heal(dm.Opponent.Health.Max);
                if (dm.Opponent != null) Place(-2.5f, 3.2f);
            }
            GameInput.Override = null;
        }

        // ------------------------------------------------------------ vũ khí huyền thoại: mỗi món đánh 1 màn bằng bot
        IEnumerator Legends()
        {
            var gm = GameManager.I;
            BotProfile prof = BotProfile.Get(Env("SW_PROFILE", "average"));
            speed = EnvF("SW_SPEED", 6f);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            string[] armorSlots = { "helm", "armor", "legs", "boots" };
            foreach (ItemData it in gm.Items.items)
            {
                if (!it.id.StartsWith("lg_")) continue;
                int tier = it.tier, bas = (tier - 1) * 10;
                gm.NewGame();
                var p = gm.Progress;
                for (int l = 1; l <= bas + 9; l++) p.MarkCleared(l);
                p.level = bas + 5 + tier; p.gold = 9999999; p.statPoints = (p.level - 1) * gm.Config.statPointsPerLevel;
                int guard = 0;
                while (p.statPoints > 0 && guard++ < 900) gm.UpgradeStat(StatOrder[p.PointsSpent % StatOrder.Length]);
                string set = ItemCatalog.SetNames[tier - 1].ToLower();
                foreach (string a in armorSlots) { ItemData ar = gm.Items.Find(set + "_" + a); if (ar != null) { gm.BuyItem(ar); gm.EquipItem(ar); } }
                gm.BuyItem(it); gm.EquipItem(it);
                bot = new PlayBot(prof);
                GameInput.Override = bot;
                yield return PlayLevel(bas + 5, "legend " + it.id);
                if (last != null && last.finished)
                    R(string.Format(System.Globalization.CultureInfo.InvariantCulture, "LEGEND {0,-18} {1} {2}-{3} dps {4,5:0.0} taken/s {5,5:0.00}", it.id, last.won ? "WIN " : "LOSE",
                        last.pw, last.ew, last.dealt / Mathf.Max(0.1f, last.gameTime), last.taken / Mathf.Max(0.1f, last.gameTime)));
            }
            GameInput.Override = null;
        }

        // ------------------------------------------------------------ Boss Rush: bot đánh liên tiếp 5 boss, máu mang sang
        IEnumerator BossRushRun()
        {
            var gm = GameManager.I;
            BotProfile prof = BotProfile.Get(Env("SW_PROFILE", "good"));
            speed = EnvF("SW_SPEED", 6f);
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            gm.NewGame();
            var p = gm.Progress;
            for (int l = 1; l <= 50; l++) p.MarkCleared(l);
            p.level = EnvI("SW_ARG", 58); p.gold = 9999999; p.statPoints = (p.level - 1) * gm.Config.statPointsPerLevel;
            int guard = 0;
            while (p.statPoints > 0 && guard++ < 900) gm.UpgradeStat(StatOrder[p.PointsSpent % StatOrder.Length]);
            foreach (string id in new[] { "eclipse_sword", "eclipse_helm", "eclipse_armor", "eclipse_legs", "eclipse_boots" }) { ItemData it = gm.Items.Find(id); gm.BuyItem(it); gm.EquipItem(it); }
            bot = new PlayBot(prof); GameInput.Override = bot;
            GameplayController prev = FindFirstObjectByType<GameplayController>();
            gm.StartBossRush();
            for (int stage = 0; stage < 5; stage++)
            {
                float t0 = Time.realtimeSinceStartup;
                GameplayController gc = null; DuelManager dmx = null;
                while (true)
                {
                    gc = FindFirstObjectByType<GameplayController>();
                    if (gc != null && gc != prev && PlayerController.Instance != null) { dmx = FindFirstObjectByType<DuelManager>(); if (dmx != null && dmx.Opponent != null && dmx.Fighting) break; }
                    if (Time.realtimeSinceStartup - t0 > 40f) { R("rush stage " + stage + " did not start"); yield break; }
                    yield return null;
                }
                prev = gc;
                var pcx = PlayerController.Instance;
                R("RUSH stage " + (stage + 1) + "/" + gm.RushLevels.Count + " vs " + dmx.OpponentName + " startHp " + pcx.Health.Current + "/" + pcx.Health.Max);
                string st = "Running";
                bot.ResetCounters();
                while (true)
                {
                    st = F(gc, "state").ToString();
                    if (st != "Running") break;
                    if (Mathf.Approximately(Time.timeScale, GameSettings.Pace) && speed > 1f) Time.timeScale = speed;
                    bot.Tick();
                    if (Time.realtimeSinceStartup - t0 > 300f) { R("rush TIMEOUT"); yield break; }
                    yield return null;
                }
                Time.timeScale = 1f;
                R("RUSH result " + st + " endHp " + pcx.Health.Current + "/" + pcx.Health.Max + " best=" + p.bossRushBest + " clears=" + p.bossRushClears + " gold=" + p.gold);
                yield return new WaitForSecondsRealtime(0.5f);
                if (st != "Won" || !gm.BossRush || gm.RushStage + 1 >= gm.RushLevels.Count) break;
                gm.ContinueBossRush(pcx.Health.Current / (float)Mathf.Max(1, pcx.Health.Max));
            }
            GameInput.Override = null;
        }

        // ------------------------------------------------------------ combo phép: dùng từng cặp phép, kiểm tra combo nổ đúng
        IEnumerator ComboTest()
        {
            var gm = GameManager.I;
            gm.NewGame();
            var p = gm.Progress;
            for (int l = 1; l <= 49; l++) p.MarkCleared(l);
            p.level = 60;
            p.learnedIds.Clear(); p.learnedRanks.Clear();
            foreach (SpellDef d in Spells.Active) { p.learnedIds.Add((int)d.id); p.learnedRanks.Add(Spells.MaxRank); }
            si = new ScriptInput(); GameInput.Override = si;
            yield return EnterLevel(EnvI("SW_FROM", 25));
            if (pc == null) yield break;
            EnemyAI(false);
            var sc = FindFirstObjectByType<SpellController>();
            pc.AddInvulnerable(600f); pc.InfiniteMana = true;
            ComboId last = ComboId.Resonance; bool got = false;
            System.Action<ComboId> hook = c => { last = c; got = true; };
            ComboSystem.Triggered += hook;
            object[][] tests =
            {
                new object[] { SpellId.FrostZone, SpellId.FlameNova, ComboId.SteamBurst },
                new object[] { SpellId.FlameNova, SpellId.FrostZone, ComboId.ThermalShock },
                new object[] { SpellId.FrostZone, SpellId.StunBolt, ComboId.Shatter },
                new object[] { SpellId.FlameNova, SpellId.ChainLightning, ComboId.Overload },
                new object[] { SpellId.Quake, SpellId.FlameNova, ComboId.Firestorm },
                new object[] { SpellId.GravityWell, SpellId.StunBolt, ComboId.Conduction },
                new object[] { SpellId.FrostZone, SpellId.Quake, ComboId.GlacierCrush },
                new object[] { SpellId.ShadowStep, SpellId.SpearOfLight, ComboId.Eclipse },
                new object[] { SpellId.SacredRain, SpellId.VenomKunai, ComboId.Twilight },
                new object[] { SpellId.VenomKunai, SpellId.ShadowStep, ComboId.NightChain },
                new object[] { SpellId.SacredRain, SpellId.SpearOfLight, ComboId.Execution },
                new object[] { SpellId.AtkBuff, SpellId.StunBolt, ComboId.Empower },
                new object[] { SpellId.SacredRain, SpellId.StunBolt, ComboId.Resonance },
            };
            int ok = 0, n = 0;
            foreach (object[] tc in tests)
            {
                if (dm.Opponent == null || dm.Opponent.Dying) { R("opponent gone"); break; }
                dm.Opponent.Health.Heal(dm.Opponent.Health.Max);
                Place(-2.5f, 3f);
                yield return Wait(5.6f);                 // dấu cũ hết hạn, hết hồi combo
                got = false;
                p.spellSlots[0] = (int)(SpellId)tc[0]; sc.ResetCooldowns(); sc.TryCast(0);
                yield return Wait(0.7f);
                bool early = got;
                if (n == 0) Shot("combo_mark");
                got = false;
                if ((ComboId)tc[2] == ComboId.Execution) dm.Opponent.ApplyStun(1.5f);      // Execution = phép lớn lên đối thủ đang choáng: choáng chủ động (trước dựa vào khựng 0.35s trùng giờ -> lúc được lúc không)
                p.spellSlots[0] = (int)(SpellId)tc[1]; sc.ResetCooldowns(); sc.TryCast(0);
                yield return Wait(0.4f);
                Shot("combo_" + ((ComboId)tc[2]).ToString().ToLower());
                yield return Wait(0.8f);
                bool pass = got && last == (ComboId)tc[2] && !early;
                n++; if (pass) ok++;
                R("COMBO " + tc[0] + " -> " + tc[1] + " expect " + tc[2] + " got " + (got ? last.ToString() : "none") + (early ? " (fired on 1st spell!)" : "") + (pass ? "  OK" : "  FAIL"));
            }
            ComboSystem.Triggered -= hook;
            R("COMBOS " + ok + "/" + n + " ok, found=" + p.combosFound.Count);
            gm.GoHome(); yield return Wait(3f);
            HomeScreen hs = FindFirstObjectByType<HomeScreen>();
            if (hs != null)
            {
                HomePanel tree = (HomePanel)F(hs, "spellTree");
                tree.Show(); yield return Wait(0.8f);
                tree.GetType().GetMethod("ToggleNotes", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(tree, null);
                yield return Wait(0.8f); Shot("combo_notes");
            }
            GameInput.Override = null;
        }

        // ------------------------------------------------------------ danh sách vũ khí theo bậc + chuyển save có vũ khí đã bỏ
        IEnumerator WeaponCheck()
        {
            var gm = GameManager.I;
            for (int t = 1; t <= 5; t++)
            {
                var sb = new System.Text.StringBuilder("TIER " + t + ":");
                foreach (ItemData it in gm.Items.items)
                    if (it.slot == ItemSlot.Weapon && it.tier == t && !it.standalone && !it.bossDrop)
                        sb.Append("  " + it.id + "(" + it.displayName + ", atk " + it.atk + (it.trait != WeaponTrait.None ? ", " + it.trait : "") + ")");
                R(sb.ToString());
            }
            var p = new PlayerProgress();
            p.ownedItems.AddRange(new[] { "sun_sword", "iron_spear", "eclipse_dagger", "nightfall_sword", "iron_sword", "crimson_helm" });
            p.equippedWeapon = "sun_sword";
            p.sockItem.Add("sun_sword"); p.sockIdx.Add(0); p.sockGem.Add(0); p.sockLvl.Add(2);
            p.Normalize(gm.Config, gm.Items);
            R("MIGRATE owned=" + string.Join(",", p.ownedItems.ToArray()) + " equipped=" + p.equippedWeapon + " sock=" + (p.sockItem.Count > 0 ? p.sockItem[0] : "none"));
            yield break;
        }

        // ------------------------------------------------------------ rèn đồ: thử rèn nhiều lần, kiểm tra cấp / chỉ số / giá bán, chụp bảng Forge
        IEnumerator ForgeTest()
        {
            var gm = GameManager.I;
            gm.NewGame();
            var p = gm.Progress;
            p.gold = 5000000;
            ItemData w = gm.Items.Find("crimson_sword"), a = gm.Items.Find("crimson_armor");
            gm.BuyItem(w); gm.EquipItem(w); gm.BuyItem(a); gm.EquipItem(a);
            int atk0 = p.Atk(gm.Config, gm.Items);
            int[] counts = new int[5]; int maxSeen = 0, tries = 0;
            while (p.ForgeLevel(w.id) < Forge.MaxLevel && tries < 400) { counts[(int)gm.ForgeItem(w)]++; tries++; maxSeen = Mathf.Max(maxSeen, p.ForgeLevel(w.id)); }
            for (int i = 0; i < 6; i++) gm.ForgeItem(a);
            int atk1 = p.Atk(gm.Config, gm.Items);
            R("FORGE weapon reached +" + p.ForgeLevel(w.id) + " in " + tries + " tries  success=" + counts[0] + " fail=" + counts[1] + " drop=" + counts[2] + "  ATK " + atk0 + " -> " + atk1 + "  baseAtk " + w.atk + " -> " + Forge.Stat(w.atk, p.ForgeLevel(w.id)));
            R("FORGE armor +" + p.ForgeLevel(a.id) + " def " + a.def + "->" + Forge.Stat(a.def, p.ForgeLevel(a.id)) + " hp " + a.hp + "->" + Forge.Stat(a.hp, p.ForgeLevel(a.id)) + "  sellPrice " + p.SellPrice(a, gm.Config) + "  gold left " + p.gold);
            var costs = new System.Text.StringBuilder("FORGE cost crimson_sword:"); for (int l = 0; l < Forge.MaxLevel; l++) costs.Append(" " + Forge.Cost(w, l));
            R(costs.ToString());
            ItemData e = gm.Items.Find("eclipse_sword"); var c2 = new System.Text.StringBuilder("FORGE cost eclipse_sword:"); for (int l = 0; l < Forge.MaxLevel; l++) c2.Append(" " + Forge.Cost(e, l));
            R(c2.ToString());
            // ảnh bảng Forge
            p.SetForgeLevel(w.id, 6);
            gm.SaveNow();
            gm.GoHome(); yield return Wait(3f);
            HomeScreen hs = FindFirstObjectByType<HomeScreen>();
            if (hs != null)
            {
                HomePanel bp = (HomePanel)F(hs, "backpack");
                bp.Show(); yield return Wait(0.6f);
                bp.GetType().GetField("selectedItem", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(bp, w.id);
                bp.Refresh(); yield return Wait(0.5f); Shot("forge_backpack");
                ForgePanel fp = (ForgePanel)bp.GetType().GetField("forge").GetValue(bp);
                fp.Open(w.id); yield return Wait(0.6f); Shot("forge_panel");
                fp.GetType().GetMethod("OnForge", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(fp, null);
                yield return Wait(1.2f); Shot("forge_result");
                // sau mỗi lần rèn nút Forge phải bấm được tiếp (lỗi cũ: bị khoá)
                for (int k = 0; k < 3; k++)
                {
                    Button fbtn = null;
                    foreach (Button b in FindObjectsByType<Button>(FindObjectsSortMode.None))
                    {
                        Text tx = b.GetComponentInChildren<Text>();
                        if (tx != null && tx.text == "Forge" && b.gameObject.activeInHierarchy) fbtn = b;
                    }
                    R("forge again #" + k + ": level=" + gm.Progress.ForgeLevel(w.id) + " button=" + (fbtn == null ? "missing" : (fbtn.interactable ? "ENABLED" : "DISABLED")));
                    if (fbtn == null || !fbtn.interactable) break;
                    fbtn.onClick.Invoke();
                    yield return Wait(1.2f);
                }
                Shot("forge_again");
            }
        }

        // ------------------------------------------------------------ ảnh các màn hình phụ: Survival, Training, kết quả boss (chọn cuộn), Boss Rush
        IEnumerator UiCapture2()
        {
            var gm = GameManager.I;
            gm.NewGame();
            var p = gm.Progress;
            for (int l = 1; l <= 29; l++) p.MarkCleared(l);
            p.level = 32; p.gold = 30000;
            foreach (string id in new[] { "nightfall_greatsword", "nightfall_armor", "nightfall_helm", "nightfall_legs", "nightfall_boots" }) { ItemData it = gm.Items.Find(id); gm.BuyItem(it); gm.EquipItem(it); }
            p.SetForgeLevel("nightfall_greatsword", 7);
            si = new ScriptInput(); GameInput.Override = si;
            // kết quả thắng boss lần đầu (chọn cuộn phép)
            yield return EnterLevel(30);
            pc.AddInvulnerable(60f);
            yield return Wait(1.5f); Shot("ui2_boss_fight");
            var gc = FindFirstObjectByType<GameplayController>();
            gc.GetType().GetMethod("OnDuelEnd", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(gc, new object[] { true });
            yield return Wait(1.5f); Shot("ui2_boss_result");
            // Survival
            gm.StartSurvival(); yield return Wait(6f); Shot("ui2_survival");
            yield return Wait(8f); Shot("ui2_survival_b");
            // Training
            gm.StartTraining(); yield return Wait(4f); Shot("ui2_training");
            // Boss Rush: kết quả sau trận đầu
            gm.StartBossRush(); yield return Wait(5f); Shot("ui2_rush_fight");
            gc = FindFirstObjectByType<GameplayController>();
            if (gc != null) gc.GetType().GetMethod("OnDuelEnd", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(gc, new object[] { true });
            yield return Wait(1.5f); Shot("ui2_rush_result");
            GameInput.Override = null;
            gm.GoHome(); yield return Wait(3f); Shot("ui2_home_after");
        }

        static float SheetH(Transform t)
        {
            foreach (var r in t.GetComponentsInChildren<SpriteRenderer>()) if (r.name == "Sheet" && r.enabled && r.sprite != null) return r.bounds.size.y;
            return 0f;
        }

        IEnumerator BossShots()
        {
            var gm = GameManager.I;
            gm.NewGame();
            for (int l = 1; l <= 50; l++) gm.Progress.MarkCleared(l);
            GameSettings.ApplyPreset(2);      // chụp ở mức đồ họa cao nhất (tia sáng sân, camera trận)
            si = new ScriptInput(); GameInput.Override = si;
            // SW_ARG2 = danh sách màn boss cần chụp, ví dụ "20,50" (mặc định cả 5)
            var lvList = new System.Collections.Generic.List<int>();
            foreach (string s in (System.Environment.GetEnvironmentVariable("SW_ARG2") ?? "").Split(',')) { int v; if (int.TryParse(s, out v)) lvList.Add(v); }
            if (lvList.Count == 0) lvList.AddRange(new[] { 10, 20, 30, 40, 50 });
            foreach (int lv in lvList)
            {
                yield return EnterLevel(lv);
                if (pc == null) continue;
                pc.AddInvulnerable(60f);
                // SW_ARG = số ảnh mỗi boss (mặc định 14, cách nhau 1.1 giây); giữa chừng hạ máu boss để thấy chiêu của giai đoạn 2 / 3
                int shots = 14; int.TryParse(System.Environment.GetEnvironmentVariable("SW_ARG") ?? "", out shots); if (shots <= 0) shots = 14;
                for (int k = 0; k < shots; k++)
                {
                    yield return Wait(1.1f);
                    Shot("boss_" + lv + "_" + k.ToString("00"));
                    if (dm != null && dm.Opponent != null)
                    {
                        float eh = SheetH(dm.Opponent.transform), ph = SheetH(pc.transform);
                        R("boss " + lv + " shot " + k + " hidden=" + dm.Opponent.IsHidden + " x=" + dm.Opponent.transform.position.x.ToString("0.0") + " px=" + pc.transform.position.x.ToString("0.0") + " hp=" + dm.Opponent.Health.Current
                          + " sheetH boss=" + eh.ToString("0.00") + " player=" + ph.ToString("0.00") + " ratio=" + (ph > 0f ? eh / ph : 0f).ToString("0.00") + " anim=" + F(dm.Opponent, "currentAnim"));
                    }
                    var h = dm != null && dm.Opponent != null ? dm.Opponent.Health : null;
                    if (h != null && k == shots / 3) h.Damage(Mathf.Max(0, h.Current - (int)(h.Max * 0.45f)));
                    if (h != null && k == shots * 2 / 3) h.Damage(Mathf.Max(0, h.Current - (int)(h.Max * 0.25f)));
                }
            }
            GameInput.Override = null;
        }
        // ------------------------------------------------------------ chụp toàn bộ màn hình UI
        IEnumerator Wait(float s) { yield return new WaitForSecondsRealtime(s); }

        static void ClickLabel(Transform root, string label)
        {
            foreach (Button b in root.GetComponentsInChildren<Button>(false))
            {
                Text t = b.GetComponentInChildren<Text>();
                if (t != null && t.text.Trim() == label && b.interactable) { b.onClick.Invoke(); return; }
            }
        }

        IEnumerator UiCapture()
        {
            var gm = GameManager.I; var p = gm.Progress;
            gm.NewGame(); p = gm.Progress;
            // dựng save giữa game
            for (int l = 1; l <= 24; l++) { p.MarkCleared(l); if (l != 23) p.SetStars(l, 1 + (l * 7) % 3); }   // 23: save cũ chưa có sao
            p.level = 26; p.gold = 60000; p.statPoints = 9;
            foreach (ItemData it in gm.Items.items)
            {
                if (it.bossDrop || it.tier > 3) continue;
                if (it.id == "nightfall_dagger" || it.id == "nightfall_armor" || it.id == "nightfall_helm" || it.id == "crimson_legs" || it.id == "u_phantomgreaves" ||
                    it.id == "u_moonpetal" || it.id == "u_thornmail" || it.id == "crimson_spear" || it.id == "iron_staff" || it.id == "nightfall_kusarigama")
                { gm.BuyItem(it); }
            }
            string[] wear = { "nightfall_dagger", "nightfall_armor", "nightfall_helm", "crimson_legs", "u_phantomgreaves" };
            foreach (string id in wear) { ItemData it = gm.Items.Find(id); if (it != null) gm.EquipItem(it); }
            SpellId[] learn = { SpellId.Heal, SpellId.SlashWave, SpellId.AtkBuff, SpellId.StunBolt, SpellId.Quake, SpellId.Haste, SpellId.ShadowStep, SpellId.Regeneration };
            foreach (SpellId s in learn) { p.gold = 60000; if (gm.BuyScroll((int)s)) gm.UseScroll((int)s); }
            p.gold = 60000; if (gm.BuyScroll((int)SpellId.SlashWave)) gm.UseScroll((int)SpellId.SlashWave);
            gm.EquipSpell((int)SpellId.Heal, 0); gm.EquipSpell((int)SpellId.SlashWave, 1); gm.EquipSpell((int)SpellId.StunBolt, 2);
            for (int g = 0; g < Gems.Count; g++) p.AddGem(g, 1 + g % 3, 2 + g % 4);
            // bản 3.13: save cũ có phép đã gỡ -> hoàn Gold, gỡ khỏi ô phép (mong đợi +14000x2 +1400 = 29400)
            {
                int g0 = p.gold;
                p.learnedIds.Add((int)SpellId.Phoenix); p.learnedRanks.Add(2); p.AddScroll((int)SpellId.ManaBloom, 1); p.spellSlots[3] = (int)SpellId.Phoenix;
                p.Normalize(gm.Config, gm.Items);
                R("MIGRATE gold+" + (p.gold - g0) + " knowsPhoenix=" + p.Knows((int)SpellId.Phoenix) + " bloomScrolls=" + p.ScrollCount((int)SpellId.ManaBloom) + " slot3=" + p.spellSlots[3]
                  + " active=" + Spells.Active.Length + " canBuyRemoved=" + gm.BuyScroll((int)SpellId.Overdrive));
            }
            p.gold = 12345;
            gm.SaveNow();
            gm.GoHome();
            yield return Wait(2.5f);
            HomeScreen hs = FindFirstObjectByType<HomeScreen>();
            if (hs == null) { R("no HomeScreen"); yield break; }
            Shot("ui_01_home");
            Call(hs, "OpenModeSelect"); yield return Wait(0.8f); Shot("ui_02_mode");
            Call(hs, "CloseModeSelect"); yield return Wait(0.5f);
            Call(hs, "OpenLevelSelection"); yield return Wait(0.8f); Shot("ui_03_levels");
            Call(hs, "CloseLevelSelection"); yield return Wait(0.5f);
            string[] panels = { "character", "backpack", "spellTree", "gems", "settings" };
            int n = 4;
            foreach (string pn in panels)
            {
                HomePanel hp = (HomePanel)F(hs, pn);
                hp.Show(); yield return Wait(0.9f);
                Shot("ui_" + (n++).ToString("00") + "_" + pn);
                if (pn == "backpack")
                {
                    Transform root = hs.transform.root;
                    Canvas cv = FindFirstObjectByType<Canvas>();
                    foreach (string tab in new[] { "Armor", "Spell Book" })      // "Gems" trùng tên nút Gems ở Home (mở nhầm bảng Gems đè lên các ảnh sau)
                    {
                        ClickLabel(cv.transform, tab); yield return Wait(0.6f);
                        Shot("ui_" + (n++).ToString("00") + "_backpack_" + tab.Replace(" ", ""));
                    }
                }
                if (pn == "settings")
                {
                    Call(hp, "ShowTab", true); yield return Wait(0.5f);
                    Shot("ui_" + (n++).ToString("00") + "_settings_graphics");
                    // thử chuyển sang Low rồi trả lại để chắc không lỗi khi áp tuỳ chọn
                    int q0 = GameSettings.Quality;
                    GameSettings.ApplyPreset(0); yield return Wait(0.3f);
                    R("graphics preset Low: quality=" + QualitySettings.names[QualitySettings.GetQualityLevel()] + " fx=" + GameSettings.Effects + " bg=" + GameSettings.BgMotion + " density=" + GameSettings.EffectDensity);
                    GameSettings.ApplyPreset(q0);
                    Call(hp, "ShowTab", false);
                }
                if (pn == "gems")
                {
                    Canvas cv = FindFirstObjectByType<Canvas>();
                    ClickLabel(cv.transform, "Combine"); yield return Wait(0.6f);
                    Shot("ui_" + (n++).ToString("00") + "_gems_combine");
                }
                hp.Hide(); yield return Wait(0.5f);
            }
            ShopPanel shop = (ShopPanel)F(hs, "shop");
            foreach (ShopTab tab in new[] { ShopTab.Weapon, ShopTab.Armor, ShopTab.Scroll, ShopTab.Gem, ShopTab.Gold })
            {
                shop.Open(tab); yield return Wait(0.8f);
                Shot("ui_" + (n++).ToString("00") + "_shop_" + tab);
            }
            shop.Hide(); yield return Wait(0.4f);

            // trong trận
            si = new ScriptInput(); GameInput.Override = si;
            yield return EnterLevel(25);
            if (pc != null)
            {
                yield return Wait(0.6f);
                pc.AddAtkBuff(0.15f, 8f); pc.AddHaste(8f); pc.StartTwin(0.4f, 8f, false); pc.AddShield(50f, 8f);
                dm.Opponent.ApplySlow(0.6f, 5f); dm.Opponent.ApplyBleed(5, 5f);
                yield return Wait(0.4f);
                Shot("ui_" + (n++).ToString("00") + "_duel_hud");
                Call(gcur, "SetPaused", true); yield return Wait(0.5f);
                Shot("ui_" + (n++).ToString("00") + "_pause");
                Call(gcur, "SetPaused", false); yield return Wait(0.3f);
                EnemyAI(false);
                dm.Opponent.Health.Damage(dm.Opponent.Health.Current - 1);
                Place(pc.transform.position.x, 1.3f);
                for (int r = 0; r < 2; r++)
                {
                    float t0 = Time.realtimeSinceStartup;
                    while (!dm.Fighting && Time.realtimeSinceStartup - t0 < 10f) yield return null;
                    yield return Wait(0.4f);
                    EnemyAI(false);
                    if (dm.Opponent.Health.Current > 1) dm.Opponent.Health.Damage(dm.Opponent.Health.Current - 1);
                    Place(pc.transform.position.x, 1.3f);
                    yield return Frames(5);
                    si.PressAttack(); yield return Frames(40);
                    if (r == 0)
                    {
                        yield return Wait(0.5f); Shot("ui_ko_early");
                        R("ko: enemyHP=" + dm.Opponent.Health.Current + " fighting=" + dm.Fighting + " timeScale=" + Time.timeScale.ToString("0.00"));
                        yield return Wait(0.7f); Shot("ui_" + (n++).ToString("00") + "_ko_banner");
                        R("ko+1.2: fighting=" + dm.Fighting + " timeScale=" + Time.timeScale.ToString("0.00"));
                    }
                    t0 = Time.realtimeSinceStartup;
                    while (dm.Fighting && Time.realtimeSinceStartup - t0 < 8f) yield return null;
                }
                yield return Wait(2.5f);
                Shot("ui_" + (n++).ToString("00") + "_result");
            }
            GameInput.Override = null;
        }
        // ------------------------------------------------------------ chân dung đối thủ + độ khó
        IEnumerator PortraitCapture()
        {
            var gm = GameManager.I;
            gm.NewGame();
            var p = gm.Progress;
            for (int l = 1; l <= 50; l++) { p.MarkCleared(l); p.SetStars(l, 1 + (l * 5) % 3); }
            for (int l = 1; l <= 14; l++) p.MarkClearedAt(l, 1);
            p.level = 60; p.difficulty = 0;
            p.clearedLevels.Remove(50); p.clearedLevels.Remove(44); p.clearedLevels.Remove(45);   // Hard còn khoá, Normal đang ở màn 44
            gm.SaveNow();
            gm.GoHome();
            yield return Wait(2.5f);
            HomeScreen hs = FindFirstObjectByType<HomeScreen>();
            if (hs == null) { R("no HomeScreen"); yield break; }
            Shot("pt_01_home");
            Call(hs, "OpenLevelSelection"); yield return Wait(0.9f); Shot("pt_02_levels_normal_ch5");
            SF(hs, "selectedChapter", 1); Call(hs, "RefreshLevelSelection"); yield return Wait(0.4f); Shot("pt_03_levels_normal_ch1");
            SF(hs, "selectedChapter", 3); Call(hs, "RefreshLevelSelection"); yield return Wait(0.4f); Shot("pt_04_levels_normal_ch3");
            Call(hs, "CloseLevelSelection"); yield return Wait(0.5f);
            // mở Hard
            p.MarkCleared(44); p.MarkCleared(45); p.MarkCleared(50);
            gm.SetDifficulty(1);
            R("difficulty now " + Difficulty.Selected + " hellUnlocked=" + p.DifficultyUnlocked(2));
            yield return Wait(0.8f); Shot("pt_05_home_hard");
            Call(hs, "OpenLevelSelection"); yield return Wait(0.9f); Shot("pt_06_levels_hard");
            Call(hs, "CloseLevelSelection"); yield return Wait(0.5f);
            // vào trận: mini-boss chương 2 (màn 15 Hard), chụp màn VS rồi HUD
            si = new ScriptInput(); GameInput.Override = si;
            foreach (int lv in new[] { 15, 10 })
            {
                GameplayController prev = FindFirstObjectByType<GameplayController>();
                gm.StartLevel(lv);
                float t = Time.realtimeSinceStartup;
                VersusIntro vi = null;
                while (vi == null && Time.realtimeSinceStartup - t < 30f) { vi = FindFirstObjectByType<VersusIntro>(); yield return null; }
                if (vi == null) { R("no VersusIntro at level " + lv); continue; }
                yield return new WaitForSecondsRealtime(0.75f);
                if (vi != null)
                {
                    var cg = vi.GetComponent<CanvasGroup>();
                    var cv = vi.GetComponentInParent<Canvas>();
                    R("versus t=" + F(vi, "t") + " alpha=" + (cg != null ? cg.alpha : -1f) + " active=" + vi.gameObject.activeInHierarchy + " canvas=" + (cv != null ? cv.name + " order=" + cv.sortingOrder + " enabled=" + cv.enabled : "none") +
                      " rect=" + ((RectTransform)vi.transform).rect);
                }
                Shot("pt_" + lv + "_versus");
                var dm0 = FindFirstObjectByType<DuelManager>();
                t = Time.realtimeSinceStartup;
                while (dm0 != null && !dm0.Fighting && Time.realtimeSinceStartup - t < 10f) yield return null;
                yield return Wait(0.5f);
                Shot("pt_" + lv + "_hud");
                var dmx = FindFirstObjectByType<DuelManager>();
                R("level " + lv + " opponent=" + (dmx != null ? dmx.OpponentName + " hp=" + dmx.Opponent.Health.Max + " atk=" + dmx.Opponent.Atk : "?"));
                gm.GoHome(); yield return Wait(2.5f);
            }
            GameInput.Override = null;
        }

        // ------------------------------------------------------------ bản 3.19r: đo từng mức đồ họa
        /// <summary>
        /// Mỗi preset Low / Medium / High: vào màn SW_ARG (mặc định 23, mưa chương 3), bot đánh, đo thời gian khung hình thật (cửa sổ Editor, tắt VSync)
        /// và thời gian vẽ cảnh ở đúng độ phân giải của preset (vẽ camera vào ảnh 1280x720 / 1600x900 / 1920x1080, chờ GPU vẽ xong).
        /// Ảnh: gfx_&lt;preset&gt;.png.
        /// </summary>
        /// <summary>Thời gian vẽ camera vào ảnh w x h (ms / lần, lấy lần đo tốt nhất trong 5 lượt 200 lần, mỗi lượt chờ GPU xong).</summary>
        static float DrawCost(Camera cam, int w, int h)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = Mathf.Max(1, QualitySettings.antiAliasing);
            var old = cam.targetTexture; Rect oldRect = cam.rect;
            var one = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            cam.rect = new Rect(0f, 0f, 1f, 1f); cam.targetTexture = rt;
            RenderTexture.active = rt;
            float best = float.MaxValue;
            for (int pass = 0; pass < 5; pass++)
            {
                cam.Render(); one.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); one.Apply();
                var sw = System.Diagnostics.Stopwatch.StartNew();
                for (int i = 0; i < 200; i++) cam.Render();
                one.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); one.Apply();      // chờ GPU vẽ xong
                sw.Stop();
                best = Mathf.Min(best, (float)sw.Elapsed.TotalMilliseconds / 200f);
            }
            RenderTexture.active = null; cam.targetTexture = old; cam.rect = oldRect;
            rt.Release(); UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(one);
            return best;
        }

        IEnumerator GfxBench()
        {
            var gm = GameManager.I;
            int level = EnvI("SW_ARG", 23);
            gm.NewGame();
            for (int l = 1; l < level; l++) gm.Progress.MarkCleared(l);
            int[,] res = { { 1280, 720 }, { 1600, 900 }, { 1920, 1080 } };
            for (int q = 0; q < 3; q++)
            {
                GameSettings.ApplyPreset(q);
                GameSettings.VSync = false; GameSettings.FpsCap = 3; GameSettings.ApplyGraphics();
                GameplayController prev = FindFirstObjectByType<GameplayController>();
                gm.StartLevel(level);
                float t0 = Time.realtimeSinceStartup;
                DuelManager d = null;
                while (Time.realtimeSinceStartup - t0 < 40f)
                {
                    var g = FindFirstObjectByType<GameplayController>();
                    if (g != null && g != prev) { d = FindFirstObjectByType<DuelManager>(); if (d != null && d.Fighting) break; }
                    yield return null;
                }
                if (d == null || !d.Fighting) { R("gfx " + q + ": duel did not start"); continue; }
                bot = new PlayBot(BotProfile.Get("average")); GameInput.Override = bot;
                // khung hình thật trong 6 giây bot đánh (có phép, tia, hạt...)
                int frames = 0; float tStart = Time.realtimeSinceStartup, worst = 0f, lastT = tStart;
                int maxSprites = 0;
                while (Time.realtimeSinceStartup - tStart < 6f)
                {
                    if ((frames & 31) == 0) { SF(d, "timeLeft", 99f); if (PlayerController.Instance != null) PlayerController.Instance.AddInvulnerable(2f); }
                    bot.Tick();
                    yield return null;
                    float now = Time.realtimeSinceStartup;
                    worst = Mathf.Max(worst, now - lastT); lastT = now; frames++;
                    if ((frames & 15) == 0)
                    {
                        int n = 0;
                        foreach (var sr in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)) if (sr.enabled && sr.gameObject.activeInHierarchy) n++;
                        maxSprites = Mathf.Max(maxSprites, n);
                    }
                }
                float liveMs = (Time.realtimeSinceStartup - tStart) * 1000f / Mathf.Max(1, frames);
                // vẽ cảnh ở độ phân giải của preset
                Camera cam = Camera.main;
                int w = res[q, 0], h = res[q, 1];
                float drawMs = DrawCost(cam, w, h), drawFull = DrawCost(cam, 1920, 1080);
                R(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    "GFX {0,-6} res {1}x{2} effects={3} bgMotion={4} unityQ={5} msaa={6} | live {7:0.00} ms/frame ({8:0} fps) | draw at res {9:0.000} ms, same scene 1080p {10:0.000} ms | sprites max {11}",
                    GameSettings.QualityNames[q], w, h, GameSettings.EffectNames[GameSettings.Effects], GameSettings.BgMotion, QualitySettings.names[QualitySettings.GetQualityLevel()],
                    QualitySettings.antiAliasing, liveMs, 1000f / liveMs, drawMs, drawFull, maxSprites));
                Shot("gfx_" + GameSettings.QualityNames[q]);
                GameInput.Override = null;
                gm.GoHome(); yield return Wait(2.5f);
            }
        }

        // ------------------------------------------------------------ bản 3.19p: chụp bộ đòn của từng vũ khí
        /// <summary>
        /// Mỗi vũ khí (SW_WEAPON = danh sách, mặc định cả 7): combo đến đòn kết, lao đâm, quét chân, chém lùi, chém trên không, vật,
        /// niệm phép tấn công (Slash Wave) và phép buff (ATK Buff). Ảnh: mv_&lt;vũ khí&gt;_&lt;đòn&gt;.png, mỗi ô cách 2 khung (60 fps).
        /// </summary>
        IEnumerator MovesCapture()
        {
            var gm = GameManager.I;
            int level = EnvI("SW_ARG", 8);
            string list = Env("SW_WEAPON", "Sword,Dagger,Spear,Greatsword,Staff,Kusarigama,Gloves");
            string only = Env("SW_ARG2", "");      // vd "combo,cast_atk": chỉ chụp các đòn này
            if (Env("SW_KEEPSAVE", "0") != "1") gm.NewGame();
            for (int l = 1; l < level; l++) gm.Progress.MarkCleared(l);
            bool first = true;
            foreach (string wname in list.Split(','))
            {
                WeaponKind k = (WeaponKind)Enum.Parse(typeof(WeaponKind), wname.Trim(), true);
                if (!first) { GameInput.Override = null; Time.captureFramerate = 0; gm.GoHome(); yield return Wait(2.5f); }
                first = false;
                gm.Progress.gold = 999999;
                foreach (ItemData it in gm.Items.items)
                    if (it.slot == ItemSlot.Weapon && it.weaponKind == k && !it.bossDrop && !it.standalone) { gm.Progress.gold = 999999; if (!gm.Progress.Owns(it.id)) gm.BuyItem(it); gm.EquipItem(it); break; }
                string tag = "mv_" + k.ToString().ToLower() + "_";
                Time.captureFramerate = 60;
                si = new ScriptInput();
                GameInput.Override = si;
                yield return EnterLevel(level);
                if (pc == null) yield break;
                EnemyAI(false);
                pc.AddInvulnerable(600f); pc.InfiniteMana = true;
                float x0 = pc.transform.position.x + 2.5f;
                int combo = pc.Style.comboLen;
                Func<string, bool> want = n => only.Length == 0 || ("," + only + ",").Contains("," + n + ",");

                if (want("combo"))
                {
                    Place(x0, 1.35f); dm.Opponent.Health.Heal(99999);
                    yield return Frames(30);
                    // bấm liên tục (như người chơi bấm dồn) cho tới khi đủ số đòn của combo: đếm số lần bắt đầu đòn mới
                    int started = 0; bool wasAtk = false;
                    yield return Record(tag + "combo", combo * 34 + 60, 2, i =>
                    {
                        bool atk = pc.IsAttacking;
                        if (atk && !wasAtk) started++;
                        wasAtk = atk;
                        if (started < combo) si.PressAttack();
                    }, false, 12, 260, 250);
                }
                if (want("lunge"))
                {
                    Place(x0 - 1.5f, 3.0f); dm.Opponent.Health.Heal(99999);
                    yield return Frames(40);
                    yield return Record(tag + "lunge", 44, 2, i => { si.right = i < 3; if (i == 1) si.PressAttack(); }, false, 11, 340, 250);
                }
                if (want("sweep"))
                {
                    Place(x0, 1.35f); dm.Opponent.Health.Heal(99999);
                    yield return Frames(40);
                    yield return Record(tag + "sweep", 40, 2, i => { si.down = i < 6; if (i == 2) si.PressAttack(); }, false, 10, 260, 250);
                }
                if (want("backslash"))
                {
                    Place(x0, 1.35f); dm.Opponent.Health.Heal(99999);
                    yield return Frames(50);
                    yield return Record(tag + "backslash", 40, 2, i => { si.left = i < 3; if (i == 1) si.PressAttack(); }, false, 10, 300, 300);
                }
                if (want("air"))
                {
                    Place(x0, 1.6f); dm.Opponent.Health.Heal(99999);
                    yield return Frames(50);
                    focusYOff = 1.1f;
                    yield return Record(tag + "air", 56, 2, i => { if (i == 1) si.PressJump(); if (i == 20) si.PressAttack(); }, false, 14, 260, 440);
                    focusYOff = 0f;
                }
                if (want("throw"))
                {
                    Place(x0, 0.9f); dm.Opponent.Health.Heal(99999);
                    yield return Frames(50);
                    yield return Record(tag + "throw", 52, 2, i => { si.right = i < 3; if (i == 1) si.PressAttack(); }, false, 13, 300, 260);
                    yield return Frames(60);
                }
                var sc = FindFirstObjectByType<SpellController>();
                var pp = gm.Progress;
                string[] casts = { "cast_atk:SlashWave", "cast_buff:AtkBuff" };
                foreach (string cs in casts)
                {
                    string[] p = cs.Split(':');
                    if (!want(p[0]) || sc == null) continue;
                    int sid = (int)(SpellId)Enum.Parse(typeof(SpellId), p[1], true);
                    if (!pp.learnedIds.Contains(sid)) { pp.learnedIds.Add(sid); pp.learnedRanks.Add(Spells.MaxRank); }
                    pp.spellSlots[0] = sid;
                    Place(x0, 2.6f); dm.Opponent.Health.Heal(99999);
                    yield return Frames(50);
                    sc.ResetCooldowns(); pc.AddMana(9999f);
                    var scc = sc;
                    yield return Record(tag + p[0], 48, 2, i => { if (i == 1) scc.TryCast(0); }, false, 12, 320, 280);
                    yield return Frames(30);
                }
            }
            Time.captureFramerate = 0;
            GameInput.Override = null;
        }

        /// <summary>Bản 3.19q: chụp đòn của đối thủ / boss từng màn (SW_ARG2 = danh sách màn). Người chơi đứng yên bất tử, đối thủ tự đánh.</summary>
        IEnumerator EnemyMovesCapture()
        {
            var gm = GameManager.I;
            string list = Env("SW_ARG2", "1,3,7,13,21,22,31,32,10,20,30,40,50");
            int frames = EnvI("SW_ARG", 240);
            if (Env("SW_KEEPSAVE", "0") != "1") gm.NewGame();
            for (int l = 1; l < 50; l++) gm.Progress.MarkCleared(l);
            bool first = true;
            foreach (string ls in list.Split(','))
            {
                int level = int.Parse(ls.Trim());
                if (!first) { GameInput.Override = null; Time.captureFramerate = 0; gm.GoHome(); yield return Wait(2.5f); }
                first = false;
                Time.captureFramerate = 60;
                si = new ScriptInput();
                GameInput.Override = si;
                yield return EnterLevel(level);
                if (pc == null || dm == null || dm.Opponent == null) { R("emoves: level " + level + " no opponent"); continue; }
                EnemyAI(false);
                pc.AddInvulnerable(600f);
                float x0 = pc.transform.position.x + 1.5f;
                Place(x0, dm.Opponent.IsBoss ? 2.2f : 1.6f);
                yield return Frames(30);
                EnemyAI(true);
                string tag = "em_L" + level + "_" + dm.Opponent.type.ToString().ToLower();
                var op = dm.Opponent;
                yield return Record(tag, frames, 3, i => { if (i % 40 == 0 && op != null && op.Health != null) op.Health.Heal(99999); }, false, 14, 300, 260);
                EnemyAI(false);
                R("emoves: " + tag + " done");
            }
            Time.captureFramerate = 0;
            GameInput.Override = null;
        }

        // ------------------------------------------------------------ chụp hoạt ảnh gameplay
        IEnumerator AnimCapture()
        {
            var gm = GameManager.I;
            int level = EnvI("SW_ARG", 8);
            string weapon = Env("SW_WEAPON", "");
            if (Env("SW_KEEPSAVE", "0") != "1") gm.NewGame();
            for (int l = 1; l < level; l++) gm.Progress.MarkCleared(l);
            if (weapon.Length > 0)
            {
                WeaponKind k = (WeaponKind)Enum.Parse(typeof(WeaponKind), weapon, true);
                gm.Progress.gold = 999999;
                foreach (ItemData it in gm.Items.items)
                    if (it.slot == ItemSlot.Weapon && it.weaponKind == k && !it.bossDrop && !it.standalone) { gm.Progress.gold = 999999; if (!gm.Progress.Owns(it.id)) gm.BuyItem(it); gm.EquipItem(it); break; }
            }
            string tag = (weapon.Length > 0 ? weapon.ToLower() : "sword") + "_";
            Time.captureFramerate = 60;
            si = new ScriptInput();
            GameInput.Override = si;
            yield return EnterLevel(level);
            if (pc == null) yield break;
            EnemyAI(false);
            float x0 = pc.transform.position.x + 2.5f;

            // 0) SW_ARG2 = danh sách phép buff (vd "Haste,AtkBuff"): niệm trước rồi quay chạy / nhảy để xem hiệu ứng bám theo nhân vật
            string pre = Env("SW_ARG2", "");
            if (pre.Length > 0)
            {
                var sc0 = FindFirstObjectByType<SpellController>();
                var pp = gm.Progress;
                pc.AddInvulnerable(120f); pc.InfiniteMana = true;
                Place(x0 - 3f, 6f);
                yield return Frames(20);
                foreach (string s in pre.Split(','))
                {
                    int sid = (int)(SpellId)Enum.Parse(typeof(SpellId), s.Trim(), true);
                    if (!pp.learnedIds.Contains(sid)) { pp.learnedIds.Add(sid); pp.learnedRanks.Add(Spells.MaxRank); }
                    pp.spellSlots[0] = sid; sc0.ResetCooldowns(); pc.AddMana(9999f); sc0.TryCast(0);
                    yield return Frames(40);
                }
                yield return Record(tag + "buffrun", 60, 3, i => { si.right = i < 44; if (i == 20) si.PressJump(); }, true);
            }

            // 1) đi bộ + đứng
            Place(x0 - 2f, 5f);
            yield return Frames(20);
            yield return Record(tag + "walk", 48, 4, i => { si.right = i < 36; }, true);

            // 2) combo thường đến đòn kết
            Place(x0, 1.35f);
            yield return Frames(30);
            yield return Record(tag + "combo", 132, 4, i => { if (i % 20 == 0) si.PressAttack(); }, false, 11, 300, 250);

            // 2b) combo khi có phép Twin Shadow
            Place(x0, 1.35f);
            yield return Frames(40);
            pc.StartTwin(0.4f, 6f, false);
            yield return Record(tag + "twin", 72, 3, i => { if (i % 20 == 0) si.PressAttack(); }, false, 12, 300, 250);

            // 3) lao đâm
            Place(x0 - 1.5f, 3.0f);
            yield return Frames(40);
            yield return Record(tag + "lunge", 48, 3, i => { si.right = i < 3; if (i == 1) si.PressAttack(); }, false, 8, 380, 250);

            // 4) quét chân
            Place(x0, 1.35f);
            yield return Frames(40);
            yield return Record(tag + "sweep", 48, 3, i => { si.down = i < 6; if (i == 2) si.PressAttack(); }, false, 8);

            // 5) chém lùi
            Place(x0, 1.35f);
            yield return Frames(60);
            yield return Record(tag + "backslash", 48, 3, i => { si.left = i < 3; if (i == 1) si.PressAttack(); }, false, 8);

            // 6) nhảy + chém trên không
            Place(x0, 1.6f);
            yield return Frames(60);
            focusYOff = 1.1f;
            yield return Record(tag + "air", 66, 2, i => { if (i == 1) si.PressJump(); if (i == 20) si.PressAttack(); }, false, 11, 280, 440);
            focusYOff = 0f;

            // 7) đối thủ tấn công, người chơi đỡ rồi ăn đòn
            Place(x0, 1.5f);
            yield return Frames(30);
            EnemyAI(true);
            yield return Record(tag + "enemy_vs_block", 180, 5, i => { si.block = i < 110; }, false, 9, 340, 250);
            EnemyAI(false);
            yield return Frames(60);

            // 8) K.O.
            if (!dm.Opponent.Dying && dm.Fighting)
            {
                Place(x0, 1.35f);
                yield return Frames(30);
                dm.Opponent.Health.Damage(dm.Opponent.Health.Current - 1);
                yield return Record(tag + "ko", 120, 4, i => { if (i == 2) si.PressAttack(); }, false, 10, 340, 250);
            }
            Time.captureFramerate = 0;
            GameInput.Override = null;
        }
    }
}
#endif
