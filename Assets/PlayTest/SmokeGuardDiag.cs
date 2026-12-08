#if UNITY_EDITOR
using System.Collections;
using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>
    /// Đo AI đối thủ có ra đòn không (mode "guarddiag"): vào màn SW_FROM (mặc định 44 = Iron Guard),
    /// thử 3 tình huống: người chơi đứng yên giữa sân / dồn vào góc phải / bấm đánh liên tục.
    /// Mỗi tình huống ghi số đòn AI bắt đầu, số lần trúng / bị đỡ, hoạt ảnh và khoảng cách theo thời gian.
    /// </summary>
    public partial class SmokeDriver
    {
        IEnumerator GuardDiag()
        {
            var gm = GameManager.I;
            gm.NewGame();
            var p = gm.Progress;
            int lv = EnvI("SW_FROM", 44);
            for (int l = 1; l < lv; l++) p.MarkCleared(l);
            p.level = 45;
            p.Normalize(gm.Config, gm.Items);
            si = new ScriptInput(); GameInput.Override = si;
            yield return EnterLevel(lv);
            if (pc == null) yield break;
            var e = dm.Opponent;
            var brain = e.GetComponent<DuelBrain>();
            R("GUARDDIAG lv " + lv + " type=" + e.type + " elite=" + e.IsElite + " scale=" + e.transform.localScale.x.ToString("0.00") + " width=" + e.width.ToString("0.00"));
            var cam = Camera.main;
            float left = ArenaBounds.Left(cam), right = ArenaBounds.Right(cam);
            string[] names = { "idle_mid", "corner_right", "corner_left", "spam_attack" };
            for (int sc = 0; sc < names.Length; sc++)
            {
                si.Release();
                if (sc == 1) { pc.Teleport(right - 0.6f, -1); e.TeleportTo(right - 2.6f); }
                else if (sc == 2) { pc.Teleport(left + 0.6f, 1); e.TeleportTo(left + 2.6f); }
                else { pc.Teleport((left + right) * 0.5f - 1.5f, 1); e.TeleportTo((left + right) * 0.5f + 1.5f); }
                int starts = 0, dmg = 0, blocked = 0; bool was = false;
                int hpPrev = pc.Health.Current; bool hitWas = false;
                float end = Time.time + 12f, nextLog = 0f;
                string trace = "";
                while (Time.time < end)
                {
                    SF(dm, "timeLeft", 99f);
                    pc.AddInvulnerable(0f);
                    if (pc.Health.Current < pc.Health.Max / 3) pc.Health.Heal(pc.Health.Max);
                    if (sc == 3 && Random.value < 0.25f) si.PressAttack();
                    if (pc.Health.Current < hpPrev) dmg += hpPrev - pc.Health.Current;
                    hpPrev = pc.Health.Current;
                    bool hd = brain != null && (bool)F(brain, "hitDone");
                    if (hd && !hitWas && brain.Attacking)
                    {
                        float ddx = pc.transform.position.x - e.transform.position.x;
                        object cu = F(brain, "cur");
                        trace += " {hit " + cu.GetType().GetField("anim").GetValue(cu) + " dx=" + ddx.ToString("0.00") + " ef=" + e.FacingDir.ToString("0") + " hp=" + pc.Health.Current
                            + " inv=" + ((float)F(pc, "invulnEnd") - Time.time).ToString("0.0") + " ifr=" + ((float)F(pc, "iframeEnd") - Time.time).ToString("0.0") + " up=" + ((float)F(pc, "getUpUntil") - Time.time).ToString("0.0") + " sh=" + ((float)F(pc, "shieldAmount")).ToString("0") + "/" + ((float)F(pc, "shieldEnd") - Time.time).ToString("0") + " max=" + pc.Health.Max + " eatk=" + e.Atk + "}";
                    }
                    hitWas = hd;
                    bool now = brain != null && brain.Attacking;
                    if (now && !was) starts++;
                    was = now;
                    if (Time.time >= nextLog)
                    {
                        nextLog = Time.time + 1f;
                        float d = Mathf.Abs(pc.transform.position.x - e.transform.position.x);
                        trace += " [" + F(e, "currentAnim") + " d=" + d.ToString("0.0") + " f=" + e.FacingDir.ToString("0") + (brain != null && brain.Busy ? " BUSY" : "") + (e.IsBlockingNow ? " blk" : "") + "]";
                    }
                    yield return null;
                    si.EndFrame();
                }
                R("  " + names[sc] + ": attacks=" + starts + " playerHpLost=" + dmg + " ex=" + e.transform.position.x.ToString("0.0") + " px=" + pc.transform.position.x.ToString("0.0"));
                R("    " + trace);
            }
            GameInput.Override = null;
        }

        /// <summary>Mode "versus": chụp màn VS với chân dung của mọi loại đối thủ, mini-boss, boss + huy hiệu HUD (kiểm tra hướng nhìn).</summary>
        IEnumerator VersusCheck()
        {
            var gm = GameManager.I;
            gm.NewGame();
            var p = gm.Progress;
            for (int l = 1; l < 44; l++) p.MarkCleared(l);
            p.level = 45;
            p.Normalize(gm.Config, gm.Items);
            si = new ScriptInput(); GameInput.Override = si;
            yield return EnterLevel(44);
            if (pc == null) yield break;
            EnemyAI(false);
            pc.AddInvulnerable(600f);
            yield return Wait(0.5f);
            Shot("vs_hud_lv44", 1280, 720);
            var hud = FindFirstObjectByType<DuelHud>();
            var list = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, Sprite>>();
            foreach (EnemyType t in System.Enum.GetValues(typeof(EnemyType)))
                if (t != EnemyType.Boss) list.Add(new System.Collections.Generic.KeyValuePair<string, Sprite>(t.ToString(), EnemyPortraits.ForType(t)));
            foreach (int lv in new[] { 5, 15, 25, 35, 45, 10, 20, 30, 40, 50 })
            {
                LevelData d = gm.Levels.Get(lv);
                list.Add(new System.Collections.Generic.KeyValuePair<string, Sprite>((d.IsBossLevel ? "boss_" : "mini_") + lv, EnemyPortraits.ForLevel(d)));
            }
            foreach (var kv in list)
            {
                SF(dm, "timeLeft", 99f);
                hud.ShowVersus(kv.Value, kv.Key, new Color(1f, 0.33f, 0.28f, 1f), "CHECK");
                yield return Wait(0.75f);
                Shot("vs_" + kv.Key.ToLower(), 960, 540);
                yield return Wait(1.3f);
                R("VS " + kv.Key + (kv.Value == null ? " (no sprite)" : ""));
            }
            GameInput.Override = null;
        }
    }
}

#endif
