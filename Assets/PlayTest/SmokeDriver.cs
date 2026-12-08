#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowWarrior
{
    /// <summary>Trình điều khiển test (chỉ có trong bản sao): SW_MODE = campaign | modes | ... (xem SmokeCustom.cs)</summary>
    public partial class SmokeDriver : MonoBehaviour
    {
        static int errors;
        static string reportPath;

        static string Env(string k, string def) { string v = Environment.GetEnvironmentVariable(k); return string.IsNullOrEmpty(v) ? def : v; }
        static int EnvI(string k, int def) { int v; return int.TryParse(Env(k, ""), out v) ? v : def; }
        static float EnvF(string k, float def) { float v; return float.TryParse(Env(k, ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v) ? v : def; }

        // Test chạy câm (không phát tiếng ra loa): tiếng vẫn được phát / ghi log như thường, chỉ tắt đầu ra.
        // run.ps1 -sound đặt SW_SOUND=1 khi cần nghe.
        static readonly bool Silent = Environment.GetEnvironmentVariable("SW_SOUND") != "1";
        float nextMute;

        void LateUpdate()
        {
            if (!Silent || Time.unscaledTime < nextMute) return;
            nextMute = Time.unscaledTime + 0.5f;
            AudioListener.volume = 0f;
#if SW_FMOD
            FMODUnity.RuntimeManager.MuteAllEvents(true);
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Environment.GetEnvironmentVariable("SW_SMOKE") != "1") return;
            if (FindFirstObjectByType<SmokeDriver>() != null) return;
            reportPath = Env("SW_REPORT", Path.Combine(Application.dataPath, "../smoke_report.txt"));
            File.WriteAllText(reportPath, "");
            Application.logMessageReceived += (c, st, t) =>
            {
                if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert)
                {
                    errors++;
                    if (errors < 40) File.AppendAllText(reportPath, "ERR " + c + "\n" + st + "\n");
                }
            };
            var go = new GameObject("SmokeDriver");
            DontDestroyOnLoad(go);
            go.AddComponent<SmokeDriver>();
        }

        static void R(string s) { File.AppendAllText(reportPath, s + "\n"); Debug.Log("SMOKE: " + s); }

        static string OutDir { get { string d = Path.Combine(Application.dataPath, "../captures"); Directory.CreateDirectory(d); return d; } }

        static object F(object o, string n) { return o.GetType().GetField(n, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance).GetValue(o); }
        static void SF(object o, string n, object v) { o.GetType().GetField(n, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance).SetValue(o, v); }
        static object Call(object o, string n, params object[] a) { return o.GetType().GetMethod(n, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance).Invoke(o, a); }

        /// Chụp cả cảnh + mọi Canvas (chuyển tạm sang ScreenSpaceCamera) ra PNG.
        public static void Shot(string name, int w = 1920, int h = 1080)
        {
            // chạy không đồ họa (-batchmode -nographics): ReadPixels làm Unity crash -> bỏ qua chụp
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            var rt = new RenderTexture(w, h, 24);
            Camera cam = Camera.main;
            GameObject tmp = null;
            if (cam == null) { tmp = new GameObject("ShotCam"); cam = tmp.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; }
            var canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            var modes = new RenderMode[canvases.Length];
            var orders = new int[canvases.Length];
            for (int i = 0; i < canvases.Length; i++)
            {
                modes[i] = canvases[i].renderMode;
                orders[i] = canvases[i].sortingOrder;
                if (!canvases[i].isRootCanvas || modes[i] != RenderMode.ScreenSpaceOverlay) continue;
                canvases[i].renderMode = RenderMode.ScreenSpaceCamera;
                canvases[i].worldCamera = cam;
                canvases[i].planeDistance = cam.nearClipPlane + 1f + (100 - orders[i]) * 0.001f;
                // Overlay luôn nằm trên mọi sprite; ở chế độ Camera canvas bị xếp chung với sprite -> đẩy thứ tự lên cao
                canvases[i].sortingOrder = Mathf.Min(32000, 20000 + orders[i]);
            }
            // batchmode có cửa sổ khác 16:9 -> CameraAspectLock để viền đen; ảnh chụp đã đúng 16:9 nên dùng cả khung
            Rect oldRect = cam.rect;
            cam.rect = new Rect(0f, 0f, 1f, 1f);
            var old = cam.targetTexture;
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = old;
            cam.rect = oldRect;
            for (int i = 0; i < canvases.Length; i++)
                if (canvases[i].isRootCanvas && modes[i] == RenderMode.ScreenSpaceOverlay) { canvases[i].renderMode = modes[i]; canvases[i].sortingOrder = orders[i]; }
            File.WriteAllBytes(Path.Combine(OutDir, name + ".png"), tex.EncodeToPNG());
            Destroy(tex); rt.Release();
            if (tmp != null) Destroy(tmp);
        }

        IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(2.5f);
            // bot chạy tua nhanh: bỏ giới hạn 60 fps của game để mỗi khung hình không quá thưa
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            string mode = Env("SW_MODE", "campaign");
            R("MODE " + mode);
            switch (mode)
            {
                case "campaign": yield return Campaign(); break;
                case "modes": yield return OtherModes(); break;
                default: yield return Custom(mode); break;
            }
            Finish();
        }

        void Finish()
        {
            R("DONE errors=" + errors);
            UnityEditor.EditorApplication.Exit(errors > 0 ? 2 : 0);
        }

        // ================================================================== bot chơi campaign
        PlayBot bot;
        float speed = 6f;

        class MatchResult { public bool finished, won; public int pw, ew; public float gameTime, realTime; public string opp = ""; public int oppHp, dealt, taken; }
        MatchResult last;

        IEnumerator Campaign()
        {
            var gm = GameManager.I;
            BotProfile prof = BotProfile.Get(Env("SW_PROFILE", "average"));
            WeaponKind kind = (WeaponKind)Enum.Parse(typeof(WeaponKind), Env("SW_WEAPON", "Sword"), true);
            int from = EnvI("SW_FROM", 1), to = EnvI("SW_TO", 50);
            speed = EnvF("SW_SPEED", 6f);
            int maxAttempts = EnvI("SW_ATTEMPTS", 10);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            if (Env("SW_KEEPSAVE", "0") != "1") gm.NewGame();
            // SW_DIFF=1/2: chơi Campaign ở Hard / Hell (mở khoá bằng cách đánh dấu đã thắng các mức dưới)
            int diff = Mathf.Clamp(EnvI("SW_DIFF", 0), 0, 2);
            for (int dd = 0; dd < diff; dd++) for (int l = 1; l <= 50; l++) gm.Progress.MarkClearedAt(l, dd);
            if (diff > 0) for (int l = 1; l < from; l++) gm.Progress.MarkClearedAt(l, diff);   // bắt đầu giữa chừng ở Hard / Hell
            gm.Progress.difficulty = diff;
            R("difficulty=" + Difficulty.Names[diff]);
            R("campaign profile=" + prof.name + " weapon=" + kind + " levels " + from + ".." + to + " speed=" + speed);
            bot = new PlayBot(prof);
            GameInput.Override = bot;
            float t0 = Time.realtimeSinceStartup;
            int matches = 0, losses = 0;
            for (int level = from; level <= to; level++)
            {
                int attempts = 0;
                bool stuck = false;
                bool replay = Env("SW_REPLAY", "0") == "1";
                while (replay || !gm.IsClearedNow(level))
                {
                    string prep = Prepare(kind);
                    yield return PlayLevel(level, prep);
                    matches++; attempts++;
                    if (last == null || !last.finished) { R("ABORT level " + level); stuck = true; break; }
                    if (replay) { if (!last.won) losses++; if (attempts >= maxAttempts) break; continue; }
                    if (!gm.IsClearedNow(level))
                    {
                        losses++;
                        if (attempts >= maxAttempts) { R("STUCK at level " + level + " after " + attempts + " attempts"); stuck = true; break; }
                        if (attempts % 3 == 0 && level > 1)
                        {
                            // cày lại màn trước để lấy thêm EXP / Gold như người chơi thật
                            Prepare(kind);
                            yield return PlayLevel(level - 1, "grind");
                            matches++;
                        }
                    }
                }
                if (stuck) break;
            }
            var p = gm.Progress;
            R("SUMMARY matches=" + matches + " losses=" + losses + " playerLv=" + p.level + " gold=" + p.gold + " cleared=" + p.clearedLevels.Count + " stars=" + StarTotal(p) +
              " real=" + (Time.realtimeSinceStartup - t0).ToString("0") + "s");
            GameInput.Override = null;
        }

        static int clashCount, comboCount;
        static int StarTotal(PlayerProgress p) { int s = 0; for (int c = 1; c <= 5; c++) s += p.ChapterStars(c); return s; }
        static bool clashHooked;

        IEnumerator PlayLevel(int level, string note)
        {
            var gm = GameManager.I;
            if (!clashHooked) { clashHooked = true; PlayerController.Clashed += _ => clashCount++; ComboSystem.Triggered += _ => comboCount++; }
            last = new MatchResult();
            GameplayController prev = FindFirstObjectByType<GameplayController>();
            gm.StartLevel(level);
            float tReal = Time.realtimeSinceStartup;
            GameplayController gc = null;
            DuelManager dm = null;
            while (true)
            {
                gc = FindFirstObjectByType<GameplayController>();
                if (gc != null && gc != prev && PlayerController.Instance != null)
                {
                    dm = FindFirstObjectByType<DuelManager>();
                    if (dm != null && dm.Opponent != null) break;
                }
                if (Time.realtimeSinceStartup - tReal > 40f) { R("level " + level + ": scene did not start"); yield break; }
                yield return null;
            }
            var pc = PlayerController.Instance;
            int pHp = pc.Health.Max, pAtk = pc.Atk, pDef = pc.Def;
            last.opp = dm.OpponentName;
            last.oppHp = dm.Opponent.Health.Max;
            int oAtk = dm.Opponent.Atk, oDef = dm.Opponent.Def;
            bot.ResetCounters();
            clashCount = 0; comboCount = 0;
            int prevPHp = pc.Health.Current, prevEHp = dm.Opponent.Health.Current;
            float gameT = 0f;
            int frames = 0;
            string st = "Running";
            while (true)
            {
                st = F(gc, "state").ToString();
                if (st != "Running") break;
                if (Mathf.Approximately(Time.timeScale, GameSettings.Pace) && speed > 1f) Time.timeScale = speed;
                bot.Tick();
                if (dm.Fighting)
                {
                    gameT += Time.deltaTime; frames++;
                    int ph = pc.Health.Current, eh = dm.Opponent != null && dm.Opponent.Health != null ? dm.Opponent.Health.Current : 0;
                    if (ph < prevPHp) last.taken += prevPHp - ph;
                    if (eh < prevEHp) last.dealt += prevEHp - eh;
                    prevPHp = ph; prevEHp = eh;
                }
                if (Time.realtimeSinceStartup - tReal > 420f) { R("level " + level + ": TIMEOUT (real 420s)"); yield break; }
                yield return null;
            }
            Time.timeScale = 1f;
            last.finished = true;
            last.won = st == "Won";
            last.pw = dm.PlayerWins; last.ew = dm.EnemyWins;
            last.gameTime = gameT; last.realTime = Time.realtimeSinceStartup - tReal;
            var ex = gm.LastExtra;
            string extra = "";
            if (ex != null)
            {
                if (ex.scrollChoices != null && ex.scrollChoices.Length > 0) { int sid = ex.scrollChoices[0]; gm.ClaimBossScroll(sid); extra += " scroll=" + Spells.Get(sid).name; }
                if (!string.IsNullOrEmpty(ex.weaponName)) extra += " weapon=" + ex.weaponName;
                if (ex.levelsGained > 0) extra += " lvUp+" + ex.levelsGained;
                if (!string.IsNullOrEmpty(ex.gemText)) extra += " gems=" + ex.gemText;
            }
            var p = gm.Progress;
            R(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "L{0,2} {1} {2}-{3} t={4,5:0.0}s fps={5,4:0} | P lv{6} hp{7} atk{8} def{9} | {10} hp{11} atk{12} def{13} | dealt {14} taken {15} | bot press{16} def{17} spell{18} sweep{19} throw{20} clash{24} combo{25} kite{26} | stars{27} gold {21}{22} [{23}]",
                level, last.won ? "WIN " : "LOSE", last.pw, last.ew, gameT, frames / Mathf.Max(0.01f, last.realTime), p.level, pHp, pAtk, pDef,
                last.opp, last.oppHp, oAtk, oDef, last.dealt, last.taken, bot.presses, bot.defends, bot.spells, bot.sweeps, bot.throws, p.gold, extra, note, clashCount, comboCount, bot.kites, p.GetStars(level)));
            yield return new WaitForSecondsRealtime(0.2f);
        }

        // ---------- "người chơi" nâng cấp giữa các trận ----------
        static readonly StatKind[] StatOrder = { StatKind.ATK, StatKind.HP, StatKind.ATK, StatKind.DEF, StatKind.HP, StatKind.Mana };
        static readonly SpellId[] WishList =
        {
            SpellId.Heal, SpellId.SlashWave, SpellId.AtkBuff, SpellId.StunBolt, SpellId.Quake, SpellId.Regeneration, SpellId.IronSkin,
            SpellId.ShadowStep, SpellId.FlameNova, SpellId.Haste, SpellId.Purify, SpellId.FrostZone, SpellId.GravityWell, SpellId.ManaSurge,
            SpellId.ChainLightning, SpellId.SpearOfLight, SpellId.Barrier, SpellId.BattleCry, SpellId.LifeSiphon, SpellId.RepelPulse,
            SpellId.BloodPact, SpellId.VenomKunai, SpellId.AsuraForm, SpellId.Tempest, SpellId.PhoenixRebirth, SpellId.AbsoluteZero
        };

        string Prepare(WeaponKind kind)
        {
            var gm = GameManager.I; var p = gm.Progress; var db = gm.Items;
            var sb = new StringBuilder();
            int guard = 0;
            while (p.statPoints > 0 && guard++ < 600) gm.UpgradeStat(StatOrder[p.PointsSpent % StatOrder.Length]);

            // vũ khí: món ATK cao nhất đúng loại (kiếm thì tính cả vũ khí boss) đang có hoặc mua nổi
            ItemData cur = db.Find(p.equippedWeapon), best = cur;
            // vũ khí khác kiếm chỉ có từ bậc 2: trước đó dùng kiếm tốt nhất mua nổi như người chơi thật (không đánh tay không)
            if (kind != WeaponKind.Sword && (cur == null || cur.weaponKind == WeaponKind.Sword))
            {
                bool hasKind = false;
                foreach (ItemData it in db.items)
                    if (it.slot == ItemSlot.Weapon && it.weaponKind == kind && !it.id.StartsWith("u_") && (p.Owns(it.id) || (!it.bossDrop && p.TierUnlocked(it.tier) && p.gold >= it.price))) { hasKind = true; break; }
                if (!hasKind)
                {
                    foreach (ItemData it in db.items)
                    {
                        if (it.slot != ItemSlot.Weapon || it.weaponKind != WeaponKind.Sword || it.id.StartsWith("u_") || it.bossDrop) continue;
                        if (!(p.Owns(it.id) || (p.TierUnlocked(it.tier) && p.gold >= it.price))) continue;
                        if (best == null || it.atk > best.atk) best = it;
                    }
                    if (best != null && best != cur)
                    {
                        if (!p.Owns(best.id)) gm.BuyItem(best);
                        if (p.Owns(best.id)) { gm.EquipItem(best); sb.Append(" +" + best.id); }
                    }
                    cur = db.Find(p.equippedWeapon); best = cur;
                }
            }
            // đang cầm kiếm tạm: vũ khí đúng loại luôn được ưu tiên dù ATK thấp hơn (dao găm / găng ATK thấp nhưng đánh nhiều lần)
            if (kind != WeaponKind.Sword && cur != null && cur.weaponKind == WeaponKind.Sword) best = null;
            foreach (ItemData it in db.items)
            {
                if (it.slot != ItemSlot.Weapon || it.id.StartsWith("u_")) continue;    // vũ khí bộ (kể cả odachi / găng... là món "standalone") + huyền thoại; bỏ món độc nhất u_
                bool kindOk = it.weaponKind == kind || (kind == WeaponKind.Sword && it.weaponKind == WeaponKind.Boss);
                if (!kindOk) continue;
                bool can = p.Owns(it.id) || (!it.bossDrop && p.TierUnlocked(it.tier) && p.gold >= it.price);
                if (!can) continue;
                // so ATK có tính cấp rèn (không bán món đã rèn cao để lấy món chỉ hơn chút)
                if (best == null || Forge.Stat(it.atk, p.ForgeLevel(it.id)) > Forge.Stat(best.atk, p.ForgeLevel(best.id))) best = it;
            }
            if (best != null && best != cur)
            {
                if (!p.Owns(best.id)) gm.BuyItem(best);
                if (p.Owns(best.id)) { gm.EquipItem(best); sb.Append(" +" + best.id); if (cur != null && !cur.bossDrop) gm.SellItem(cur); }
            }
            // để dành tiền cho vũ khí tốt hơn (đã mở bậc nhưng chưa đủ tiền) trước khi mua giáp / phép
            int reserve = 0;
            ItemData have = db.Find(p.equippedWeapon);
            foreach (ItemData it in db.items)
            {
                if (it.slot != ItemSlot.Weapon || it.id.StartsWith("u_") || it.bossDrop || it.weaponKind != kind) continue;
                if (p.Owns(it.id) || !p.TierUnlocked(it.tier)) continue;
                if (have != null && it.atk <= have.atk) continue;
                reserve = Mathf.Max(reserve, it.price);
            }
            // giáp: mỗi ô lấy món bậc cao nhất mua nổi
            ItemSlot[] armor = { ItemSlot.Armor, ItemSlot.Helmet, ItemSlot.Pants, ItemSlot.Boots };
            foreach (ItemSlot s in armor)
            {
                ItemData c = db.Find(p.EquippedId(s)), b = c;
                foreach (ItemData it in db.items)
                {
                    if (it.slot != s || it.standalone) continue;
                    bool can = p.Owns(it.id) || (p.TierUnlocked(it.tier) && p.gold >= it.price + reserve);
                    if (!can) continue;
                    if (b == null || it.tier > b.tier) b = it;
                }
                if (b != null && b != c)
                {
                    if (!p.Owns(b.id)) gm.BuyItem(b);
                    if (p.Owns(b.id)) { gm.EquipItem(b); sb.Append(" +" + b.id); if (c != null) gm.SellItem(c); }
                }
            }
            // phép: dùng cuộn đang có, mua thêm khi dư tiền
            bool changed = true;
            while (changed)
            {
                changed = false;
                foreach (SpellDef d in Spells.Active)
                    if (p.ScrollCount((int)d.id) > 0 && p.CanLearn((int)d.id) && gm.UseScroll((int)d.id)) { changed = true; sb.Append(" learn:" + d.name + p.SpellRank((int)d.id)); }
            }
            foreach (SpellId id in WishList)
            {
                SpellDef d = Spells.Get(id);
                if (p.Knows((int)id) || d.shopPrice <= 0 || !p.CanLearn((int)id)) continue;
                if (p.gold < d.shopPrice * 1.5f + reserve) continue;
                if (gm.BuyScroll((int)id) && gm.UseScroll((int)id)) sb.Append(" buy:" + d.name);
            }
            // rèn đồ đang mặc khi dư Gold (giữ lại tiền mua đồ / phép): tối đa +6
            for (int round = 0; round < 12; round++)
            {
                bool any = false;
                for (int s = 0; s < ItemCatalog.SlotCount; s++)
                {
                    ItemData it = db.Find(p.EquippedId((ItemSlot)s));
                    if (it == null || p.ForgeLevel(it.id) >= 6) continue;
                    int cost = Forge.Cost(it, p.ForgeLevel(it.id));
                    if (p.gold < cost * 3 + 1500) continue;
                    ForgeResult fr = gm.ForgeItem(it);
                    sb.Append(" forge:" + it.id + (fr == ForgeResult.Success ? "+" : (fr == ForgeResult.FailDrop ? "v" : "x")) + p.ForgeLevel(it.id));
                    any = true;
                }
                if (!any) break;
            }
            // gắn ô phép: mỗi hệ 1 phép bậc cao nhất (hồi máu, tấn công, khống chế, buff)
            SpellSchool[] pri = { SpellSchool.Heal, SpellSchool.Attack, SpellSchool.Control, SpellSchool.Buff };
            int slot = 0;
            var used = new HashSet<int>();
            for (int k = 0; k < pri.Length && slot < p.SpellSlotsUnlocked; k++)
            {
                SpellDef bestS = null;
                foreach (SpellDef d in Spells.Active)
                    if (d.school == pri[k] && p.Knows((int)d.id) && !used.Contains((int)d.id) && d.id != SpellId.ManaSurge && (bestS == null || d.tier > bestS.tier)) bestS = d;
                if (bestS == null) continue;
                used.Add((int)bestS.id);
                if (p.spellSlots[slot] != (int)bestS.id) gm.EquipSpell((int)bestS.id, slot);
                slot++;
            }
            // ngọc: khảm ngọc đang có vào ô trống
            for (int s = 0; s < ItemCatalog.SlotCount; s++)
            {
                ItemData it = db.Find(p.EquippedId((ItemSlot)s));
                if (it == null) continue;
                for (int idx = 0; idx < Gems.Sockets(it); idx++)
                {
                    int g0, l0;
                    if (p.SocketOf(it.id, idx, out g0, out l0)) continue;
                    bool done = false;
                    for (int lv = 3; lv >= 1 && !done; lv--)
                        for (int g = 0; g < Gems.Count && !done; g++)
                            if (p.GemCount(g, lv) > 0 && p.SocketGem(it, idx, g, lv)) { done = true; sb.Append(" gem:" + Gems.Label(g, lv)); }
                }
            }
            gm.SaveNow();
            return sb.ToString().Trim();
        }

        // ================================================================== Survival + Training bằng bot
        IEnumerator OtherModes()
        {
            var gm = GameManager.I;
            bot = new PlayBot(BotProfile.Get(Env("SW_PROFILE", "average")));
            GameInput.Override = bot;
            speed = EnvF("SW_SPEED", 6f);
            // Survival
            gm.StartSurvival();
            float t0 = Time.realtimeSinceStartup;
            GameplayController gc = null;
            while ((gc = FindFirstObjectByType<GameplayController>()) == null || PlayerController.Instance == null) { if (Time.realtimeSinceStartup - t0 > 30f) { R("survival did not start"); yield break; } yield return null; }
            float gameT = 0f;
            while (F(gc, "state").ToString() == "Running" && Time.realtimeSinceStartup - t0 < 240f)
            {
                if (Mathf.Approximately(Time.timeScale, GameSettings.Pace)) Time.timeScale = speed;
                bot.Tick();
                gameT += Time.deltaTime;
                yield return null;
            }
            Time.timeScale = 1f;
            var wm = FindFirstObjectByType<WaveManager>();
            R("SURVIVAL state=" + F(gc, "state") + " wave=" + (wm != null ? wm.CurrentWave : -1) + " gameTime=" + gameT.ToString("0") + "s presses=" + bot.presses + " spells=" + bot.spells);
            yield return new WaitForSecondsRealtime(1f);
            // Training
            gm.StartTraining();
            t0 = Time.realtimeSinceStartup;
            GameplayController gc2 = null;
            while ((gc2 = FindFirstObjectByType<GameplayController>()) == null || gc2 == gc || PlayerController.Instance == null) { if (Time.realtimeSinceStartup - t0 > 30f) { R("training did not start"); yield break; } yield return null; }
            bot.ResetCounters();
            clashCount = 0; comboCount = 0;
            float tt = 0f;
            while (tt < 20f) { bot.Tick(); tt += Time.deltaTime; yield return null; }
            R("TRAINING ok presses=" + bot.presses + " spells=" + bot.spells + " enemies=" + EnemyController.All.Count);
            GameInput.Override = null;
            gm.GoHome();
            yield return new WaitForSecondsRealtime(2f);
        }
    }
}
#endif
