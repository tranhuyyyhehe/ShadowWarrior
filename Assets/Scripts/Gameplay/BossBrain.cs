using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>Bộ não 5 boss: chọn và chạy kỹ năng riêng, đổi giai đoạn theo máu.</summary>
    public class BossBrain : MonoBehaviour
    {
        public delegate EnemyController AddSpawner(EnemyType t, Vector3 pos, int hp, int atk, int def, Color tint);
        public AddSpawner spawnAdd;
        public int Phase { get; private set; }
        public int PhaseCount { get; private set; }
        public float[] Thresholds { get; private set; }
        public event Action<int> PhaseChanged;

        EnemyController e;
        LevelData lv;
        PlayerController p;
        ArrowProjectile arrowPrefab;
        Camera cam;
        int id;
        float groundY;
        float restScale = 1f;
        float nextSummon, nextClone, nextRain, nextBarrier, nextCata, nextDrain;
        int hurtCount;
        bool stopped;
        float lastPhaseTime;

        float Spd { get { return id == 5 && Phase >= 3 ? 1.25f : 1f; } }
        float PX { get { return p.transform.position.x; } }
        float PY { get { return p.transform.position.y; } }
        float Dist { get { return Mathf.Abs(PX - transform.position.x); } }
        float DirToPlayer { get { return PX >= transform.position.x ? 1f : -1f; } }

        public void Setup(EnemyController enemy, LevelData level, ArrowProjectile arrow)
        {
            e = enemy;
            lv = level;
            id = Mathf.Clamp(level.bossId, 1, 5);
            p = e.Player;
            arrowPrefab = arrow;
            cam = Camera.main;
            groundY = ArenaBounds.GroundY(e.Cfg);
            Thresholds = id == 5 ? new[] { 0.66f, 0.33f } : new[] { 0.5f };
            PhaseCount = Thresholds.Length + 1;
            Phase = 1;
            nextSummon = Time.time + 6f;
            nextClone = Time.time + 12f;
            nextRain = Time.time + 8f;
            nextBarrier = Time.time + 6f;
            nextCata = Time.time + 14f;
            nextDrain = Time.time + 8f;
            Color[] tints =
            {
                new Color(0.85f, 0.25f, 0.2f, 0.28f), new Color(0.5f, 0.6f, 1f, 0.28f), new Color(0.35f, 0.9f, 0.45f, 0.28f),
                new Color(0.75f, 0.4f, 1f, 0.3f), new Color(1f, 0.8f, 0.2f, 0.32f)
            };
            var fl = GetComponent<HitFlash>();
            if (fl != null) fl.SetTint(tints[id - 1]);
            fxCol = new Color(tints[id - 1].r, tints[id - 1].g, tints[id - 1].b, 1f);
            if (GameSettings.ColorBlind) fxCol = new Color(1f, 0.75f, 0.2f, 1f);
            rig = GetComponent<FighterRig>();
            gameObject.AddComponent<BossAura>().Init(e, this, id);
            StartCoroutine(Run());
        }

        Color fxCol = Color.white;
        FighterRig rig;
        float Chest { get { return e.height * 0.55f; } }
        Vector3 BowPos { get { return transform.position + new Vector3(e.FacingDir * 0.7f, e.height * ArrowProjectile.ChestRatio, 0f); } }

        SpriteRenderer MainSr()
        {
            if (e.visual == null) return null;
            var rs = e.visual.GetComponentsInChildren<SpriteRenderer>();
            for (int i = 0; i < rs.Length; i++) if (rs[i].enabled && rs[i].sprite != null && rs[i].name == "Sheet") return rs[i];
            return null;
        }

        public void OnHurt() { hurtCount++; }

        // hình hiệu ứng sống lâu do coroutine quản lý (bong bóng khiên, mặt trời đen, vùng làm chậm): dọn khi chiêu bị ngắt
        readonly List<GameObject> tempFx = new List<GameObject>();

        void ClearTempFx()
        {
            for (int i = 0; i < tempFx.Count; i++) if (tempFx[i] != null) Destroy(tempFx[i]);
            tempFx.Clear();
        }

        void OnDestroy() { ClearTempFx(); }

        /// <summary>1v1: dừng mọi kỹ năng (giữa hai hiệp).</summary>
        public void Halt()
        {
            StopAllCoroutines();
            stopped = true;
            ClearTempFx();
            if (e != null) { SetVisible(true); e.HideTelegraph(); e.ClearRecovery(); }
        }

        /// <summary>1v1: đầu hiệp mới — về giai đoạn 1, chờ Resume().</summary>
        public void ResetForRound()
        {
            Halt();
            Phase = 1;
            restScale = 1f;
            hurtCount = 0;
            float t = Time.time;
            nextSummon = t + 6f; nextClone = t + 12f; nextRain = t + 8f; nextBarrier = t + 6f; nextCata = t + 14f; nextDrain = t + 8f;
            if (e != null) { e.Absorb = 0f; e.DamageTakenMult = 1f; e.AtkMult = 1f; }
        }

        public void Resume()
        {
            if (e == null || e.Dying) return;
            StopAllCoroutines();
            stopped = false;
            StartCoroutine(Run());
        }

        void Update()
        {
            if (e == null) return;
            if (e.Dying && !stopped) { stopped = true; StopAllCoroutines(); ClearTempFx(); SetVisible(true); return; }
            if (stopped || p == null) return;
            CheckPhase();
        }

        void CheckPhase()
        {
            float r = e.HpRatio;
            int np = 1;
            for (int i = 0; i < Thresholds.Length; i++) if (r <= Thresholds[i]) np = i + 2;
            if (np <= Phase) return;
            Phase = np;
            e.AtkMult = Balance.EnrageAtk(id, Phase);      // cuồng nộ: công tăng theo giai đoạn
            restScale = id == 1 ? 0.75f : (id == 5 ? Mathf.Lerp(1f, 0.7f, (Phase - 1) / 2f) : 0.85f);
            Vfx.RingWave(transform.position + Vector3.up, new Color(1f, 0.4f, 0.3f, 1f), 0.8f, 7f, 0.7f);
            Vfx.Burst(transform.position + Vector3.up * 1.5f, 30, new Color(1f, 0.5f, 0.3f, 1f), 7f, 0.8f, 0.2f);
            BossFx.PhaseBurst(Ground(transform.position.x), id, fxCol);
            if (id == 1) BossFx.Roar(transform.position + Vector3.up * Chest, fxCol);
            Sfx.Play("hit_heavy", 1f, 0.6f);
            if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.4f, 0.22f);
            if (PhaseChanged != null) PhaseChanged(Phase);
        }

        // ---------- tiện ích ----------

        float ClampX(float x)
        {
            if (cam == null) return x;
            return Mathf.Clamp(x, ArenaBounds.Left(cam) + 1.2f, ArenaBounds.Right(cam) - 1.2f);
        }

        Vector3 Ground(float x) { return new Vector3(x, groundY, 0f); }

        static WaitForSeconds W(float s) { return new WaitForSeconds(s); }

        // chỉ tắt / bật lại những hình đang hiện; không đụng tới các phần người nộm đã bị ẩn khi dùng bộ ảnh
        readonly System.Collections.Generic.List<SpriteRenderer> hiddenByMe = new System.Collections.Generic.List<SpriteRenderer>();

        void SetVisible(bool v)
        {
            e.IsHidden = !v;
            if (e.visual == null) return;
            if (!v)
            {
                var rs = e.visual.GetComponentsInChildren<SpriteRenderer>(true);
                for (int i = 0; i < rs.Length; i++)
                    if (rs[i].enabled) { rs[i].enabled = false; hiddenByMe.Add(rs[i]); }
            }
            else
            {
                for (int i = 0; i < hiddenByMe.Count; i++) if (hiddenByMe[i] != null) hiddenByMe[i].enabled = true;
                hiddenByMe.Clear();
            }
        }

        void FaceP() { e.Face(DirToPlayer); }

        IEnumerator Approach(float range, float maxT)
        {
            float t = 0f;
            while (Dist > range && t < maxT && !p.IsDead)
            {
                float d = DirToPlayer;
                e.Face(d);
                float x = ClampX(transform.position.x + d * e.BaseSpeed * Spd * e.MoveMult * Time.deltaTime);
                transform.position = new Vector3(x, transform.position.y, 0f);
                e.PlayAnimPublic("Walk", false);
                t += Time.deltaTime;
                yield return null;
            }
        }

        IEnumerator Rest(float s)
        {
            s *= restScale;
            e.SetRecovery(s);
            e.PlayAnimPublic("Idle", true);
            yield return W(s);
            e.ClearRecovery();
        }

        bool InReach(float reach)
        {
            float dx = PX - transform.position.x;
            return Mathf.Abs(dx) <= reach && dx * e.FacingDir >= -0.4f && PY - transform.position.y <= e.height * 0.65f;
        }

        IEnumerator Swing(float telegraph, float reach, float mult)
        {
            FaceP();
            e.ShowTelegraph(telegraph, false, true);      // đòn thường: không báo trước
            yield return W(telegraph);
            e.PlayAnimPublic("Attack", true);
            yield return W(0.12f);
            e.SwingFx(AttackHeight.Mid, Color.Lerp(fxCol, Color.white, 0.25f), 1.5f);
            if (InReach(reach)) e.HitPlayer(mult);
            Vfx.Dust(transform.position, 5, 2f, 0.6f);
        }

        IEnumerator Dash(float dirSign, float distance, float speed, float hitMult, float hitWidth)
        {
            float remain = distance;
            bool hit = false;
            e.PlayAnimPublic(hitMult > 0f ? "Lunge" : (id == 3 ? "Run" : "Walk"), true);
            while (remain > 0f)
            {
                float step = Mathf.Min(remain, speed * Time.deltaTime);
                float nx = transform.position.x + dirSign * step;
                float cx = ClampX(nx);
                bool wall = Mathf.Abs(cx - nx) > 0.001f;
                transform.position = new Vector3(cx, transform.position.y, 0f);
                remain -= step;
                Vfx.DustTrail(transform.position, -(int)dirSign);
                if (hitMult > 0f) BossFx.ChargeTrail(transform.position, dirSign, e.height, fxCol);
                if (hitMult > 0f && !hit && Mathf.Abs(PX - cx) < hitWidth && PY - transform.position.y <= e.height * 0.6f)
                    hit = e.HitPlayer(hitMult) != HitResult.Ignored;
                if (wall) { dashHitWall = true; yield break; }
                yield return null;
            }
        }
        bool dashHitWall;

        // ---------- vòng lặp ----------

        IEnumerator Run()
        {
            yield return W(0.8f);
            while (e != null && !e.Dying && !p.IsDead)
            {
                if (p.IsDown) { e.PlayAnimPublic("Idle", false); yield return W(0.15f); continue; }   // không đánh người đang nằm
                FaceP();
                switch (id)
                {
                    case 1: yield return B1(); break;
                    case 2: yield return B2(); break;
                    case 3: yield return B3(); break;
                    case 4: yield return B4(); break;
                    default: yield return B5(); break;
                }
                yield return null;
            }
        }

        // ---------- Boss 1: Brute ----------

        IEnumerator B1()
        {
            if (spawnAdd != null && Phase >= 2 && Time.time >= nextSummon && CountAdds() < 4) { yield return Summon(); yield break; }
            float r = UnityEngine.Random.value;
            if (Dist > 4.5f)
            {
                if (r < 0.55f) yield return Charge(); else yield return Approach(2.3f, 2.5f);
                yield break;
            }
            if (Dist > 2.4f) { yield return Approach(2.1f, 1.2f); }
            if (Phase >= 2 && r < 0.35f) yield return GroundSlam(3f);
            else { yield return Swing(0.6f, 2.6f, 1.6f); yield return Rest(0.9f); }
        }

        IEnumerator Charge()
        {
            FaceP();
            float d = e.FacingDir;
            e.ShowTelegraph(0.8f, false);
            WarnZone.Rect(transform.position + new Vector3(d * 3.5f, 0f, 0f), new Vector2(7f, 0.5f), 0.8f, new Color(1f, 0.25f, 0.15f, 0.4f));
            e.PlayAnimPublic("Lunge", true);
            yield return W(0.8f);
            dashHitWall = false;
            yield return Dash(d, 7f, 11f * Spd, 1.4f, 1.3f);
            if (dashHitWall)
            {
                if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.3f, 0.2f);
                Sfx.Play("hit_heavy", 1f, 0.7f);
                Vfx.Burst(transform.position + Vector3.up * 1.5f, 18, new Color(1f, 0.9f, 0.6f, 1f), 5f, 0.5f, 0.16f);
                BossFx.SmokePuff(transform.position + new Vector3(d * 0.8f, 1f, 0f), 4, new Color(0.8f, 0.76f, 0.7f, 0.6f), 1.2f);
                e.DamageTakenMult = 1.3f;
                e.SetRecovery(1.5f);
                e.PlayAnimPublic("Hit", true);
                yield return W(1.5f);
                e.DamageTakenMult = 1f;
                e.ClearRecovery();
            }
            else yield return Rest(0.7f);
        }

        IEnumerator GroundSlam(float radius)
        {
            FaceP();
            e.ShowTelegraph(0.9f, false);
            WarnZone.Circle(Ground(transform.position.x), radius, 0.9f, new Color(1f, 0.2f, 0.15f, 0.45f));
            yield return W(0.4f);
            e.PlayAnimPublic("Slam", true);
            yield return W(0.5f);
            BossFx.GroundSlam(Ground(transform.position.x + e.FacingDir * 0.8f), radius, id == 5 ? fxCol : new Color(1f, 0.8f, 0.5f, 1f));
            Vfx.Dust(transform.position, 14, 4f, 1f);
            Sfx.Play("hit_heavy", 1f, 0.8f);
            if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.25f, 0.18f);
            if (Dist <= radius && PY - groundY < 1.3f) e.HitPlayer(1.3f, AttackHeight.Low, true);
            yield return Rest(1.0f);
        }

        int CountAdds()
        {
            int n = 0;
            for (int i = 0; i < EnemyController.All.Count; i++)
                if (EnemyController.All[i] != null && EnemyController.All[i].IsSummon && !EnemyController.All[i].Dying) n++;
            return n;
        }

        IEnumerator Summon()
        {
            nextSummon = Time.time + 20f;
            e.ShowTelegraph(0.7f, true);
            Vfx.RingWave(Ground(transform.position.x), new Color(0.8f, 0.3f, 0.9f, 1f), 0.6f, 5f, 0.6f);
            e.PlayAnimPublic("Raise", true);
            for (int i = 0; i < 2; i++) BossFx.SummonPortal(Ground(ClampX(transform.position.x + (i == 0 ? -2.2f : 2.2f))), new Color(0.8f, 0.3f, 0.9f, 1f));
            yield return W(0.35f);
            BossFx.Roar(transform.position + Vector3.up * Chest, fxCol);
            Sfx.Play("windup", 0.8f, 0.6f);
            yield return W(0.35f);
            if (spawnAdd != null)
                for (int i = 0; i < 2; i++)
                {
                    float x = ClampX(transform.position.x + (i == 0 ? -2.2f : 2.2f));
                    var a = spawnAdd(EnemyType.Melee, Ground(x), lv.meleeHP, lv.meleeATK, lv.meleeDEF, new Color(0.9f, 0.3f, 0.3f, 0.3f));
                    Vfx.Burst(Ground(x) + Vector3.up, 10, new Color(0.8f, 0.3f, 0.9f, 1f), 4f, 0.4f, 0.14f);
                }
            yield return Rest(0.8f);
        }

        // ---------- Boss 2: Duelist ----------

        IEnumerator B2()
        {
            if (spawnAdd != null && Phase >= 2 && Time.time >= nextClone) { yield return Afterimage(); yield break; }
            float r = UnityEngine.Random.value;
            if (Dist > 3.5f)
            {
                if (r < 0.6f) yield return DashSlash(); else yield return Approach(2.2f, 2f);
                yield break;
            }
            if (r < 0.45f) yield return TripleFlurry();
            else if (r < 0.7f) yield return DashSlash();
            else yield return Smoke();
        }

        IEnumerator DashSlash()
        {
            FaceP();
            float side = transform.position.x >= PX ? 1f : -1f;
            float dest = ClampX(PX - side * 1.4f);
            e.ShowTelegraph(0.5f, false);
            WarnZone.Circle(Ground(dest), 1.2f, 0.5f, new Color(0.5f, 0.6f, 1f, 0.45f));
            e.PlayAnimPublic("Lunge", true);
            yield return W(0.5f);
            Vfx.Burst(transform.position + Vector3.up, 10, new Color(0.6f, 0.7f, 1f, 1f), 5f, 0.3f, 0.12f);
            Vector3 dashFrom = transform.position;
            if (rig != null) rig.SpawnGhost(0.4f, 0.6f);
            SetVisible(false);
            yield return W(0.1f);
            transform.position = new Vector3(dest, transform.position.y, 0f);
            SetVisible(true);
            FaceP();
            BossFx.DashSlash(dashFrom, transform.position, Chest, id == 5 ? fxCol : new Color(0.6f, 0.75f, 1f, 1f));
            Sfx.PlayVaried("arrow", 0.6f);
            e.PlayAnimPublic("Attack", true);
            yield return W(0.12f);
            if (Dist <= 2.2f && PY - groundY < 2f) e.HitPlayer(1.2f);
            Vfx.Sparks(transform.position + Vector3.up * 1.2f, 8, new Color(0.7f, 0.8f, 1f, 1f), 8f, (int)e.FacingDir);
            yield return Rest(0.8f);
        }

        IEnumerator TripleFlurry()
        {
            float[] mult = { 0.9f, 0.9f, 1.3f };
            float[] tele = { 0.42f, 0.38f, 0.5f };          // đòn trên / dưới / giữa đổi liên tục: cho người chơi đủ thời gian đọc
            AttackHeight[] hts = { AttackHeight.Mid, AttackHeight.Low, AttackHeight.High };
            for (int i = 0; i < 3 && !p.IsDead; i++)
            {
                FaceP();
                float d = e.FacingDir;
                if (Dist > 1.6f)
                {
                    transform.position = new Vector3(ClampX(transform.position.x + d * 0.9f), transform.position.y, 0f);
                    Vfx.DustTrail(transform.position, -(int)d);
                }
                e.ShowTelegraph(tele[i], hts[i]);
                yield return W(tele[i]);
                e.PlayAnimPublic(hts[i] == AttackHeight.Low ? "Sweep" : "Attack", true);
                yield return W(0.1f);
                if (InReach(2.3f)) e.HitPlayer(mult[i], hts[i], false);
                Vfx.Sparks(transform.position + new Vector3(d * 0.8f, 1.2f, 0f), 6, new Color(0.7f, 0.8f, 1f, 1f), 8f, (int)d);
            }
            yield return Rest(1.0f);
        }

        IEnumerator Smoke()
        {
            Vfx.Burst(transform.position + Vector3.up, 24, new Color(0.45f, 0.45f, 0.55f, 0.9f), 3f, 0.8f, 0.3f);
            BossFx.SmokeBomb(transform.position, e.height);
            yield return W(0.12f);
            SetVisible(false);
            yield return W(0.63f);
            float side = transform.position.x >= PX ? -1f : 1f;
            transform.position = new Vector3(ClampX(PX + side * 3.5f), transform.position.y, 0f);
            Vfx.Burst(transform.position + Vector3.up, 24, new Color(0.45f, 0.45f, 0.55f, 0.9f), 3f, 0.8f, 0.3f);
            BossFx.SmokeBomb(transform.position, e.height);
            yield return W(0.75f);
            SetVisible(true);
            FaceP();
            yield return Rest(0.4f);
        }

        IEnumerator Afterimage()
        {
            nextClone = Time.time + 25f;
            Vfx.RingWave(Ground(transform.position.x), new Color(0.5f, 0.6f, 1f, 1f), 0.6f, 5f, 0.5f);
            yield return W(0.5f);
            if (spawnAdd != null)
                for (int i = 0; i < 2; i++)
                {
                    float x = ClampX(transform.position.x + (i == 0 ? -2.5f : 2.5f));
                    int hp = Mathf.Max(1, Mathf.RoundToInt(lv.bossHP * 0.2f));
                    int atk = Mathf.Max(1, Mathf.RoundToInt(lv.bossATK * 0.4f));
                    spawnAdd(EnemyType.Melee, Ground(x), hp, atk, lv.bossDEF, new Color(0.3f, 0.35f, 0.9f, 0.55f));
                    BossFx.CloneSplit(MainSr(), transform.position, Ground(x), new Color(0.45f, 0.55f, 1f, 1f));
                }
            yield return Rest(0.6f);
        }

        // ---------- Boss 3: Marksman ----------

        IEnumerator B3()
        {
            if (Phase >= 2 && Time.time >= nextRain) { yield return ArrowRain(); yield break; }
            float r = UnityEngine.Random.value;
            if (Dist < 3.5f && r < 0.7f) { yield return BackstepShot(); yield break; }
            if (Dist > 9f) { yield return Approach(8f, 2f); yield break; }
            if (r < 0.45f) yield return Volley();
            else if (r < 0.75f) yield return TrapSeeds();
            else yield return BackstepShot();
        }

        void Fire(float angleDeg, float speed, float mult, Color c, int[] volley = null)
        {
            if (arrowPrefab == null) return;
            Vector3 pos = transform.position + new Vector3(e.FacingDir * 0.6f, e.height * ArrowProjectile.ChestRatio, 0f);
            ArrowProjectile a = Instantiate(arrowPrefab, pos, Quaternion.identity);
            float baseAng = Mathf.Atan2(PY + 0.9f - pos.y, PX - pos.x) * Mathf.Rad2Deg + angleDeg;
            Vector2 v = new Vector2(Mathf.Cos(baseAng * Mathf.Deg2Rad), Mathf.Sin(baseAng * Mathf.Deg2Rad)) * speed;
            a.InitVector(v, e.Atk, p, mult, c);
            a.SetGround(groundY);
            a.SetVolley(volley);
        }

        float AimAngle()
        {
            Vector3 pos = BowPos;
            return Mathf.Atan2(PY + 0.9f - pos.y, PX - pos.x) * Mathf.Rad2Deg;
        }

        IEnumerator Volley()
        {
            FaceP();
            e.ShowTelegraph(0.7f, true);
            yield return W(0.7f);
            e.PlayAnimPublic("Shoot", true);
            Sfx.PlayVaried("arrow", 0.8f);
            BossFx.BowFlash(BowPos, e.FacingDir, AimAngle(), 5, 12f, id == 5 ? fxCol : new Color(0.5f, 1f, 0.55f, 1f));
            int[] volley = new int[1];
            for (int i = -2; i <= 2; i++) Fire(i * 12f, 9f, id == 5 ? 0.3f : 0.7f, id == 5 ? fxCol : new Color(0.5f, 1f, 0.55f, 1f), volley);
            yield return Rest(1.0f);
        }

        IEnumerator BackstepShot()
        {
            FaceP();
            float away = -DirToPlayer;
            dashHitWall = false;
            e.Face(away);                       // quay lưng chạy lùi ra xa rồi mới xoay lại bắn
            if (rig != null) rig.SpawnGhost(0.3f, 0.45f);
            yield return Dash(away, 3.5f, 14f, 0f, 0f);
            FaceP();
            e.ShowTelegraph(0.4f, true);
            yield return W(0.4f);
            e.PlayAnimPublic("Shoot", true);
            Sfx.PlayVaried("arrow", 0.8f);
            BossFx.BowFlash(BowPos, e.FacingDir, AimAngle(), 1, 0f, new Color(1f, 0.9f, 0.4f, 1f));
            Fire(0f, 12f, 1.0f, new Color(1f, 0.9f, 0.4f, 1f));
            yield return Rest(0.6f);
        }

        IEnumerator TrapSeeds()
        {
            FaceP();
            e.ShowTelegraph(0.5f, true);
            yield return W(0.5f);
            e.PlayAnimPublic("Cast", true);
            float[] offs = { 0f, -2.6f, 2.6f };
            for (int i = 0; i < 3; i++)
            {
                float x = ClampX(PX + offs[i]);
                BossFx.SeedArc(BowPos, Ground(x), 0.9f, new Color(0.5f, 1f, 0.5f, 1f));
                WarnZone.Circle(Ground(x), 1.0f, 1.0f, new Color(0.3f, 0.9f, 0.3f, 0.5f), () =>
                {
                    BossFx.Thorns(Ground(x), 1.0f, new Color(0.4f, 1f, 0.4f, 1f));
                    Sfx.PlayVaried("hit", 0.5f);
                    if (e != null && !e.Dying && p != null && !p.IsDead && Mathf.Abs(p.transform.position.x - x) <= 1.0f && p.transform.position.y - groundY < 1.2f)
                    {
                        if (e.HitPlayer(1.2f) == HitResult.Damaged) p.ApplySlow(0.6f, 2f);
                    }
                });
            }
            yield return Rest(0.8f);
        }

        IEnumerator ArrowRain()
        {
            nextRain = Time.time + 22f;
            FaceP();
            e.ShowTelegraph(0.6f, true);
            e.PlayAnimPublic("Raise", true);
            yield return W(0.45f);
            BossFx.BowFlash(BowPos + Vector3.up * 0.5f, e.FacingDir, e.FacingDir > 0f ? 62f : 118f, 7, 7f, new Color(0.6f, 1f, 0.6f, 1f));
            Sfx.PlayVaried("arrow", 0.9f);
            yield return W(0.15f);

            float left = cam != null ? ArenaBounds.Left(cam) + 1.5f : -7f;
            float right = cam != null ? ArenaBounds.Right(cam) - 1.5f : 7f;
            int slots = 6;
            for (int wave = 0; wave < 3 && !p.IsDead; wave++)
            {
                int safe = UnityEngine.Random.Range(0, slots);
                for (int s = 0; s < slots; s++)
                {
                    if (s == safe) continue;
                    float x = Mathf.Lerp(left, right, s / (float)(slots - 1));
                    WarnZone.Rect(Ground(x), new Vector2(1.6f, 6f), 1.0f, new Color(0.3f, 0.9f, 0.4f, 0.4f), () =>
                    {
                        BossFx.ArrowVolley(x, groundY, 0.7f, 8, new Color(0.75f, 1f, 0.75f, 1f));
                        Sfx.PlayVaried("arrow", 0.4f);
                        if (e != null && !e.Dying && p != null && !p.IsDead && Mathf.Abs(p.transform.position.x - x) <= 0.8f)
                            e.HitPlayer(1.0f);
                    });
                }
                yield return W(0.9f);
            }
            yield return Rest(1.0f);
        }

        // ---------- Boss 4: Caster ----------

        IEnumerator B4()
        {
            float r = UnityEngine.Random.value;
            if (Dist < 3f && r < 0.7f) { yield return TeleportAway(); yield break; }
            if (Time.time >= nextBarrier && e.Absorb <= 0f && r < 0.5f) { yield return Barrier(); yield break; }
            if (r < 0.3f) yield return OrbBarrage();
            else if (r < 0.65f) yield return Meteor(Phase >= 2 ? 2 : 1);
            else yield return SlowZone();
            if (Phase >= 2 && UnityEngine.Random.value < 0.5f) yield return TeleportAway();
        }

        IEnumerator TeleportAway()
        {
            float side = transform.position.x >= PX ? 1f : -1f;
            float nx = ClampX(PX + side * 6.5f);
            if (Mathf.Abs(nx - PX) < 4f) nx = ClampX(PX - side * 6.5f);
            BossFx.TeleportColumn(Ground(transform.position.x), e.height, new Color(0.75f, 0.4f, 1f, 1f));
            if (rig != null) rig.SpawnGhost(0.4f, 0.6f);
            SetVisible(false);
            yield return W(0.25f);
            transform.position = new Vector3(nx, transform.position.y, 0f);
            SetVisible(true);
            BossFx.TeleportColumn(Ground(transform.position.x), e.height, new Color(0.75f, 0.4f, 1f, 1f));

            FaceP();
            yield return Rest(0.3f);
        }

        IEnumerator OrbBarrage()
        {
            FaceP();
            e.ShowTelegraph(0.7f, true);
            yield return W(0.7f);
            e.PlayAnimPublic("Cast", true);
            for (int i = 0; i < 4 && !p.IsDead; i++)
            {
                Vector3 pos = transform.position + new Vector3(UnityEngine.Random.Range(-1.2f, 1.2f), e.height * 0.6f + UnityEngine.Random.Range(0f, 1.2f), 0f);
                BossFx.CastGlyph(pos, id == 5 ? fxCol : new Color(0.8f, 0.5f, 1f, 1f), 1.2f);
                HomingOrb.Spawn(pos, new Vector2(e.FacingDir, 0.6f), e.Atk, 0.7f, 3.5f, p, id == 5 ? fxCol : new Color(0.75f, 0.4f, 1f, 1f), 7f, 0.6f).SetTurn(2f);
                Sfx.PlayVaried("arrow", 0.5f);
                yield return W(0.25f);
            }
            yield return Rest(1.2f);
        }

        IEnumerator Barrier()
        {
            nextBarrier = Time.time + 18f;
            e.PlayAnimPublic("Cast", true);
            e.Absorb = e.Health.Max * 0.15f;
            Vfx.RingWave(Ground(transform.position.x), new Color(0.4f, 0.7f, 1f, 1f), 0.6f, 4f, 0.5f);
            Sfx.Play("shield", 0.9f);
            StartCoroutine(ExpireBarrier());
            yield return Rest(0.6f);
        }

        IEnumerator ExpireBarrier()
        {
            // bong bóng khiên bao quanh người, vỡ khi hết giờ hoặc bị đánh thủng
            var go = new GameObject("BarrierBubble");
            tempFx.Add(go);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = BossFx.Bubble;
            sr.sortingOrder = 23;
            BossFx.RuneCircle(Ground(transform.position.x), 1.8f, 0.7f, new Color(0.45f, 0.75f, 1f, 1f), 200f);
            float end = Time.time + 6f;
            while (Time.time < end && e != null && !e.Dying && e.Absorb > 0f && !stopped)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 6f);
                go.transform.position = transform.position + Vector3.up * e.height * 0.5f;
                go.transform.localScale = new Vector3(e.height * 1.05f, e.height * 1.25f, 1f) * (1f + 0.03f * pulse);
                sr.color = new Color(0.45f, 0.75f, 1f, e.IsHidden ? 0f : 0.45f + 0.2f * pulse);
                yield return null;
            }
            Vfx.Burst(go.transform.position, 18, new Color(0.6f, 0.85f, 1f, 1f), 6f, 0.4f, 0.12f);
            Vfx.RingWave(go.transform.position, new Color(0.6f, 0.85f, 1f, 1f), 1f, 4f, 0.3f);
            Destroy(go);
            if (e != null) e.Absorb = 0f;
        }

        IEnumerator SlowZone()
        {
            FaceP();
            e.ShowTelegraph(0.6f, true);
            yield return W(0.6f);
            e.PlayAnimPublic("Cast", true);
            float cx = ClampX(PX);
            BossFx.CastGlyph(transform.position + new Vector3(e.FacingDir * 0.9f, e.height * 0.75f, 0f), id == 5 ? fxCol : new Color(0.7f, 0.5f, 1f, 1f));
            WarnZone.Circle(Ground(cx), 2f, 0.8f, new Color(0.6f, 0.4f, 1f, 0.4f), () => StartCoroutine(SlowZoneLive(cx)));
            yield return Rest(0.8f);
        }

        IEnumerator SlowZoneLive(float cx)
        {
            var go = new GameObject("SlowZone");
            go.transform.position = Ground(cx);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Vfx.Dot;
            sr.color = new Color(0.55f, 0.35f, 0.95f, 0.35f);
            sr.sortingOrder = 8;
            go.transform.localScale = new Vector3(4f, 1.4f, 1f);
            GameObject circle = BossFx.RuneCircle(Ground(cx), 4f, 5.2f, new Color(0.75f, 0.55f, 1f, 0.9f), 35f);
            tempFx.Add(go); tempFx.Add(circle);
            float end = Time.time + 5f;
            while (Time.time < end && !stopped && p != null && !p.IsDead)
            {
                if (Mathf.Abs(PX - cx) <= 2f && PY - groundY < 1.2f) p.ApplySlow(0.6f, 0.4f);
                // sương tím bốc lên chậm trong vùng
                for (int k = 0; k < 2; k++)
                    Vfx.Spawn(Vfx.Dot, Ground(cx + UnityEngine.Random.Range(-1.8f, 1.8f)), new Color(0.7f, 0.5f, 1f, 0.7f), UnityEngine.Random.Range(0.08f, 0.16f),
                        UnityEngine.Random.Range(0.8f, 1.3f), new Vector2(0f, UnityEngine.Random.Range(0.5f, 1.1f)), 0f, 0.3f, 22);
                yield return W(0.2f);
            }
            if (circle != null) Destroy(circle);
            Destroy(go);
        }

        IEnumerator Meteor(int volleys)
        {
            FaceP();
            e.ShowTelegraph(0.6f, true);
            e.PlayAnimPublic("Raise", true);
            BossFx.CastGlyph(transform.position + Vector3.up * (e.height + 0.7f), new Color(1f, 0.5f, 0.15f, 1f), 1.6f);
            yield return W(0.6f);

            for (int v = 0; v < volleys && !p.IsDead; v++)
            {
                float[] offs = { -2.6f, 0f, 2.6f };
                for (int i = 0; i < 3; i++)
                {
                    float x = ClampX(PX + offs[i] + UnityEngine.Random.Range(-0.6f, 0.6f));
                    BossFx.MeteorFall(Ground(x), 1.2f, -e.FacingDir);
                    WarnZone.Circle(Ground(x), 1.5f, 1.2f, new Color(1f, 0.35f, 0.1f, 0.5f), () =>
                    {
                        BossFx.MeteorImpact(Ground(x), 1.5f);
                        Vfx.Burst(Ground(x) + Vector3.up * 0.5f, 20, new Color(1f, 0.55f, 0.15f, 1f), 6f, 0.5f, 0.2f);
                        Vfx.RingWave(Ground(x), new Color(1f, 0.6f, 0.2f, 1f), 0.5f, 3.2f, 0.35f);
                        Sfx.PlayVaried("hit_heavy", 0.7f);
                        if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.12f, 0.1f);
                        if (e != null && !e.Dying && p != null && !p.IsDead && Mathf.Abs(p.transform.position.x - x) <= 1.5f && p.transform.position.y - groundY < 1.6f)
                            e.HitPlayer(1.7f);
                    });
                }
                if (v < volleys - 1) yield return W(1.0f);
            }
            yield return Rest(1.2f);
        }

        // ---------- Boss 5: Final ----------

        IEnumerator B5()
        {
            if (Phase >= 3 && Time.time >= nextCata) { yield return Cataclysm(); yield break; }
            if (Phase >= 3 && Time.time >= nextDrain && Dist < 7f) { yield return SoulDrain(); yield break; }
            float r = UnityEngine.Random.value;
            if (Dist > 5f)
            {
                if (r < 0.3f) yield return Volley();
                else if (Phase >= 2 && r < 0.55f) yield return Meteor(1);
                else if (Phase >= 2 && r < 0.75f) yield return OrbBarrage();
                else if (r < 0.9f) yield return DashSlash();
                else yield return Approach(2.4f, 2f);
                yield break;
            }
            if (Dist > 2.6f) yield return Approach(2.2f, 1f);
            if (r < 0.35f) { yield return Swing(0.6f, 2.6f, 1.6f); yield return Rest(0.8f); }
            else if (r < 0.6f) yield return TripleFlurry();
            else if (Phase >= 2 && r < 0.8f) yield return GroundSlam(3f);
            else if (Phase >= 2) yield return SlowZone();
            else yield return DashSlash();
        }

        IEnumerator SoulDrain()
        {
            nextDrain = Time.time + 16f;
            FaceP();
            e.ShowTelegraph(0.6f, true);
            yield return W(0.6f);
            e.PlayAnimPublic("Cast", true);
            float end = Time.time + 3f;
            int tick = 0;
            BossFx.RuneCircle(Ground(transform.position.x), 6f, 3f, new Color(0.9f, 0.2f, 0.5f, 0.55f), -50f);
            while (Time.time < end && !p.IsDead)
            {
                bool inRange = Dist <= 6f;
                if (inRange)
                    for (int k = 0; k < 2; k++) BossFx.SoulWisp(p.transform.position + Vector3.up, transform, Chest);
                if (tick % 5 == 0 && inRange)
                {
                    e.HitPlayer(0.3f);
                    e.Health.Heal(Mathf.Max(1, Mathf.RoundToInt(e.Health.Max * 0.01f)));
                    Vfx.Burst(p.transform.position + Vector3.up, 6, new Color(0.8f, 0.2f, 0.5f, 1f), 3f, 0.4f, 0.12f);
                    Vfx.RingWave(transform.position + Vector3.up * Chest, new Color(0.9f, 0.25f, 0.55f, 0.9f), 1.6f, 0.4f, 0.3f);
                }
                tick++;
                yield return W(0.1f);
            }
            yield return Rest(1.0f);
        }

        IEnumerator Cataclysm()
        {
            nextCata = Time.time + 30f;
            FaceP();
            hurtCount = 0;
            e.ShowTelegraph(4f, false);
            e.PlayAnimPublic("Raise", true);
            float radius = cam != null ? cam.orthographicSize * cam.aspect + 1f : 10f;
            WarnZone zone = WarnZone.Circle(Ground(transform.position.x), radius, 4f, new Color(1f, 0.15f, 0.1f, 0.35f));
            Sfx.Play("spell_dark", 1f, 0.6f);
            float end = Time.time + 4f;
            bool broken = false;
            var fl = GetComponent<HitFlash>();
            // mặt trời đen lớn dần trên đầu + năng lượng tụ về
            var sun = new GameObject("DarkSun");
            tempFx.Add(sun);
            var sunCore = sun.AddComponent<SpriteRenderer>();
            sunCore.sprite = Vfx.Dot; sunCore.sortingOrder = 27; sunCore.color = new Color(0.02f, 0.01f, 0.02f, 1f);
            var haloGo = new GameObject("Halo");
            haloGo.transform.SetParent(sun.transform, false);
            var halo = haloGo.AddComponent<SpriteRenderer>();
            halo.sprite = Vfx.Ring; halo.sortingOrder = 26; halo.color = new Color(1f, 0.25f, 0.1f, 0.9f);
            haloGo.transform.localScale = Vector3.one * 0.62f;
            float nextGather = 0f;
            while (Time.time < end)
            {
                if (fl != null) fl.PlayColor(new Color(1f, 0.3f, 0.2f, 0.5f), 0.1f);
                float k = 1f - (end - Time.time) / 4f;
                sun.transform.position = transform.position + Vector3.up * (e.height + 1.4f + k * 0.6f);
                sun.transform.localScale = Vector3.one * Mathf.Lerp(0.5f, 3.4f, k) * (1f + 0.04f * Mathf.Sin(Time.time * 30f));
                if (Time.time >= nextGather)
                {
                    nextGather = Time.time + Mathf.Lerp(0.07f, 0.02f, k);
                    BossFx.Gather(sun.transform, 0f, radius * 0.7f, new Color(1f, 0.35f, 0.15f, 0.95f));
                }
                if (hurtCount >= 5) { broken = true; break; }
                yield return null;
            }
            Vector3 sunPos = sun.transform.position;
            Destroy(sun);
            e.HideTelegraph();
            if (zone != null) Destroy(zone.gameObject);
            if (broken)
            {
                Vfx.Burst(transform.position + Vector3.up * 1.5f, 24, new Color(1f, 0.9f, 0.5f, 1f), 6f, 0.6f, 0.18f);
                Vfx.Burst(sunPos, 30, new Color(0.05f, 0.03f, 0.04f, 1f), 9f, 0.7f, 0.25f);
                Vfx.RingWave(sunPos, new Color(1f, 0.9f, 0.6f, 1f), 0.5f, 6f, 0.4f);
                Sfx.Play("perfect", 1f);
                e.DamageTakenMult = 1.3f;
                e.SetRecovery(2f);
                e.PlayAnimPublic("Hit", true);
                yield return W(2f);
                e.DamageTakenMult = 1f;
                e.ClearRecovery();
            }
            else
            {
                e.PlayAnimPublic("Slam", true);
                Vfx.RingWave(Ground(transform.position.x), new Color(1f, 0.3f, 0.2f, 1f), 1f, radius * 2f, 0.5f);
                BossFx.CataclysmBlast(Ground(transform.position.x), radius);
                Sfx.Play("hit_heavy", 1f, 0.5f);
                if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.4f, 0.3f);
                e.HitPlayer(2.0f);
                yield return Rest(1.5f);
            }
        }
    }
}
