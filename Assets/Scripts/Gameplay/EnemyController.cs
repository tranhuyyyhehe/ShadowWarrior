using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShadowWarrior
{
    [RequireComponent(typeof(Health))]
    public class EnemyController : MonoBehaviour
    {
        public static readonly List<EnemyController> All = new List<EnemyController>();

        public EnemyType type;
        public Transform visual;
        public float height = 2f;
        public float width = 1f;
        const float BossHurtWidth = 2f;
        public bool artFacesRight = true;
        public float attackSeconds = 0.667f;
        public float deathSeconds = 0.75f;
        public float hitSeconds = 0.33f;

        int baseAtk;
        /// <summary>Hệ số công tạm thời (boss cuồng nộ theo giai đoạn - Balance.EnrageAtk).</summary>
        public float AtkMult = 1f;
        public int Atk { get { return Mathf.Max(1, Mathf.RoundToInt(baseAtk * AtkMult)); } private set { baseAtk = value; } }
        public int Def { get; private set; }

        /// <summary>Đặt thẳng chỉ số đấu tay đôi (boss bản 3.12 tính từ quái chuẩn của màn, không qua chuỗi hệ số wave).</summary>
        public void SetDuelStats(int hp, int atk, int def)
        {
            health.Init(Mathf.Max(1, Mathf.RoundToInt(hp * Balance.EnemyHpScale)));     // thang số mới (máu quái x0.45)
            baseAtk = Mathf.Max(1, atk);
            Def = Mathf.Max(0, def);
            AtkMult = 1f;
            if (bar != null) bar.SetVisible(false);
        }
        public bool IsElite { get; private set; }
        public EliteMod Mod { get; private set; }
        public bool IsSummon { get; set; }
        public int BossId { get; private set; }
        public bool IsBoss { get { return type == EnemyType.Boss; } }
        public bool IsHidden { get; set; }
        public bool IsDummy { get; private set; }
        public float DamageTakenMult = 1f;
        public float WeakenUntil;                 // ngọc Opal: địch gây ít sát thương hơn
        public float Absorb;                      // khiên hấp thụ sát thương (boss 4)
        /// <summary>Dấu nguyên tố do phép của Player để lại (combo phép).</summary>
        public SpellElement ElementMark;
        public float ElementMarkUntil;

        public bool Dying { get { return dying; } }
        public Health Health { get { return health; } }
        public PlayerController Player { get { return player; } }
        public GameConfig Cfg { get { return cfg; } }
        public float FacingDir { get { return facingDir; } }
        public AttackTelegraph Telegraph { get { return telegraph; } }
        public float HpRatio { get { return health != null && health.Max > 0 ? (float)health.Current / health.Max : 0f; } }
        public BossBrain Brain { get { return brain; } }
        public bool Stunned { get { return Time.time < stunUntil; } }
        public float MoveMult { get { return (Time.time < slowEnd ? slowMult : 1f) * speedMult; } }
        public bool InRecovery { get { return Time.time >= hitMoment && Time.time < attackEnd; } }

        public event Action<EnemyController> Died;
        public event Action<EnemyController> Damaged;

        // ---------- Đấu 1v1 ----------
        [NonSerialized] public bool DuelRevivable;   // chết ở hiệp chưa cuối: không huỷ, chờ hồi sinh
        [NonSerialized] public bool BlockHeld;       // DuelBrain đang giữ đỡ
        [NonSerialized] public bool CrouchHeld;      // DuelBrain đang ngồi
        float downUntil, getUpUntil;
        public DuelBrain Duel { get; private set; }
        public bool IsDown { get { return Time.time < getUpUntil; } }
        public bool IsCrouching { get { return CrouchHeld && !IsDown && !dying; } }
        public bool IsBlockingNow { get { return BlockHeld && !IsDown && !dying && Time.time >= stunUntil; } }
        public bool IsStunned { get { return Time.time < stunUntil; } }
        public bool IsAttacking { get { return Time.time < attackEnd; } }
        public float NextAttackTime { get { return nextAttackTime; } set { nextAttackTime = value; } }
        public void AttachDuelBrain(DuelBrain b) { Duel = b; }

        /// <summary>Đối thủ đỡ được đòn của Player không (đỡ đứng: cao/giữa, đỡ ngồi: thấp/giữa; phải đỡ từ phía trước).</summary>
        public bool TryBlock(float fromX, AttackHeight h)
        {
            if (!IsBlockingNow) return false;
            bool front = (fromX - transform.position.x) * facingDir > 0f;
            if (!front) return false;
            if (h == AttackHeight.Low && !CrouchHeld) return false;
            if (h == AttackHeight.High && CrouchHeld) return false;
            if (Duel != null) Duel.OnBlocked();
            return true;
        }

        /// <summary>Bị quét chân / vật ngã: nằm đất rồi đứng dậy. Boss miễn.</summary>
        public void Knockdown(float fromX)
        {
            if (dying || IsBoss || IsDown || health == null || health.IsDead) return;
            float now = Time.time;
            downUntil = now + cfg.knockdownSeconds;
            getUpUntil = downUntil + cfg.getUpSeconds;
            stunUntil = getUpUntil;
            attackEnd = 0f;
            BlockHeld = false; CrouchHeld = false;
            CancelAttackStates();
            knockDir = transform.position.x >= fromX ? 1f : -1f;
            knockRemain = Mathf.Max(knockRemain, 0.6f);
            currentAnim = "Knockdown";
            if (motion != null) motion.OnState("Knockdown", true);
            if (rig != null && rig.IsReady) rig.Play("Knockdown", true, 0.4f);
            Vfx.Dust(transform.position, 12, 3f, 0.8f);
        }

        /// <summary>Lớp màng bám sát hình đối thủ (khiên Elite...) - xem FighterRig.Film. seconds &lt;= 0: tắt.</summary>
        public void Film(Color c, float seconds) { if (rig == null) return; if (seconds > 0f) rig.Film(c, seconds); else rig.ClearFilm(); }

        /// <summary>Bị Player vật qua đầu, rơi xuống phía sau Player.</summary>
        public void BeThrown(float landX)
        {
            if (dying || IsBoss) return;
            Vfx.Burst(transform.position + Vector3.up * height * 0.6f, 10, new Color(1f, 1f, 1f, 0.8f), 3f, 0.3f, 0.1f);
            // hướng bay = từ chỗ cũ sang chỗ đáp; ngã tiếp theo hướng đó (đẩy ra xa người chơi).
            float dir = landX >= transform.position.x ? 1f : -1f;
            transform.position = new Vector3(landX, transform.position.y, 0f);
            Knockdown(landX - dir);
        }

        /// <summary>Tăng máu/công cho trận 1v1.</summary>
        public void ScaleForDuel(float hpMult, float atkMult)
        {
            health.Init(Mathf.Max(1, Mathf.RoundToInt(health.Max * hpMult)));
            baseAtk = Mathf.Max(1, Mathf.RoundToInt(baseAtk * atkMult));
            if (bar != null) bar.SetVisible(false);
        }

        /// <summary>Đầu hiệp mới: hồi đầy máu, xoá trạng thái.</summary>
        public void ReviveForRound(float x, float face)
        {
            dying = false;
            var col = GetComponent<Collider2D>();
            if (col != null) col.enabled = true;
            transform.position = new Vector3(x, transform.position.y, 0f);
            health.Init(health.Max);
            stunUntil = 0f; attackEnd = 0f; downUntil = 0f; getUpUntil = 0f; slowEnd = 0f; bleedEnd = 0f; knockRemain = 0f;
            stunImmuneUntil = 0f; ccImmuneUntil = 0f; staggerChain = 0; Absorb = 0f; DamageTakenMult = 1f; WeakenUntil = 0f;
            BlockHeld = false; CrouchHeld = false;
            CancelAttackStates();
            nextAttackTime = Time.time + 0.8f;
            Face(face);
            if (bar != null) bar.SetVisible(false);
            currentAnim = "";
            PlayAnim("Idle", true);
            if (brain != null) brain.ResetForRound();
        }

        Health health;
        WorldHealthBar bar;
        PlayerController player;
        ArrowProjectile arrowPrefab;
        AttackCoordinator coordinator;
        Animator animator;
        FighterRig rig;
        HitFlash flash;
        VisualMotion motion;
        AttackTelegraph telegraph;
        BossBrain brain;
        GameConfig cfg;
        string currentAnim = "";
        float hitMoment, speed, cooldown, attackRange, stopDistance, nextAttackTime, stunUntil, attackEnd;
        float facingDir = 1f;
        float stunImmunity, stunImmuneUntil, ccImmuneUntil;
        float slowMult = 1f, slowEnd, speedMult = 1f;
        float bleedDps, bleedEnd, bleedNext;
        float knockRemain, knockDir;
        float teleportReady;
        bool immuneWhileAttacking, canBeStunned, initialized, dying;
        float atkMult = 1f;

        // Rusher
        enum RState { None, Windup, Dash, Rest }
        RState rstate = RState.None;
        float rEnd, rDir, rRemain;
        bool rHit;

        public void Init(EnemySpawn sp, LevelData lv, GameConfig config, PlayerController target, ArrowProjectile arrow, AttackCoordinator attackCoordinator)
        {
            cfg = config;
            player = target;
            arrowPrefab = arrow;
            coordinator = attackCoordinator;
            health = GetComponent<Health>();
            animator = GetComponent<Animator>();
            flash = GetComponent<HitFlash>();
            motion = GetComponent<VisualMotion>();
            telegraph = GetComponent<AttackTelegraph>();
            if (telegraph == null) telegraph = gameObject.AddComponent<AttackTelegraph>();
            telegraph.Setup(height, flash);

            float hpM = 1f, atkM = 1f, defM = 1f;
            Color tint = new Color(0, 0, 0, 0);
            EnemyTypeStats s;
            int bHP, bATK, bDEF;
            switch (type)
            {
                case EnemyType.Archer: s = cfg.archer; bHP = lv.archerHP; bATK = lv.archerATK; bDEF = lv.archerDEF; break;
                case EnemyType.Caster:
                    s = cfg.archer; bHP = lv.archerHP; bATK = lv.archerATK; bDEF = lv.archerDEF;
                    hpM = 0.7f; atkM = 1f; defM = 0.5f; tint = new Color(0.7f, 0.35f, 1f, 0.35f);
                    break;
                case EnemyType.Boss:
                    s = cfg.boss; bHP = lv.bossHP; bATK = lv.bossATK; bDEF = lv.bossDEF; BossId = lv.bossId;
                    break;
                case EnemyType.Rusher:
                    s = cfg.melee; bHP = lv.meleeHP; bATK = lv.meleeATK; bDEF = lv.meleeDEF;
                    hpM = 0.8f; atkM = 1.1f; defM = 0.8f; tint = new Color(1f, 0.5f, 0.1f, 0.35f);
                    break;
                case EnemyType.Shield:
                    s = cfg.melee; bHP = lv.meleeHP; bATK = lv.meleeATK; bDEF = lv.meleeDEF;
                    hpM = 1.3f; atkM = 0.9f; defM = 1.3f; tint = new Color(0.3f, 0.55f, 1f, 0.35f);
                    break;
                // ---- 5 loại mới: cùng bảng chỉ số cận chiến, khác hệ số + màu ----
                case EnemyType.Spearman:
                    s = cfg.melee; bHP = lv.meleeHP; bATK = lv.meleeATK; bDEF = lv.meleeDEF;
                    hpM = 1f; atkM = 1.05f; defM = 1f; tint = new Color(0.2f, 0.85f, 0.75f, 0.35f);
                    break;
                case EnemyType.Ronin:
                    s = cfg.melee; bHP = lv.meleeHP; bATK = lv.meleeATK; bDEF = lv.meleeDEF;
                    hpM = 1.15f; atkM = 1.12f; defM = 1.1f; tint = new Color(0.95f, 0.85f, 0.6f, 0.3f);
                    break;
                case EnemyType.Monk:
                    s = cfg.melee; bHP = lv.meleeHP; bATK = lv.meleeATK; bDEF = lv.meleeDEF;
                    hpM = 1.05f; atkM = 0.9f; defM = 1.15f; tint = new Color(1f, 0.7f, 0.2f, 0.35f);
                    break;
                case EnemyType.Reaper:
                    s = cfg.melee; bHP = lv.meleeHP; bATK = lv.meleeATK; bDEF = lv.meleeDEF;
                    hpM = 0.9f; atkM = 1f; defM = 0.85f; tint = new Color(0.6f, 0.3f, 0.9f, 0.4f);
                    break;
                case EnemyType.Brawler:
                    s = cfg.melee; bHP = lv.meleeHP; bATK = lv.meleeATK; bDEF = lv.meleeDEF;
                    hpM = 1.1f; atkM = 0.85f; defM = 1f; tint = new Color(1f, 0.3f, 0.2f, 0.35f);
                    break;
                default: s = cfg.melee; bHP = lv.meleeHP; bATK = lv.meleeATK; bDEF = lv.meleeDEF; break;
            }

            IsElite = sp != null && sp.elite && !IsBoss;
            IsMiniBoss = IsElite && sp.miniBoss;
            Mod = IsElite ? sp.mod : EliteMod.None;
            if (IsElite)
            {
                hpM *= 2.2f; atkM *= 1.25f; defM *= 1.2f;
                tint = EliteTint(Mod);
                transform.localScale = Vector3.one * 1.15f;
                if (type == EnemyType.Shield) hpM *= 0.7f;          // Iron Guard vốn đã trâu (x1.3 máu, đỡ nhiều): Elite không nhân đủ x2.2 nữa (0.8 -> 0.7, Elite hút máu từng kẹt bot ở màn 29)
                if (Mod == EliteMod.Armored) defM *= 1.12f;     // 1.3 cũ + khiên + Elite làm DEF gấp đôi: kiếm đánh không kịp giờ
                if (Mod == EliteMod.Swift) speedMult = 1.4f;
                if (IsMiniBoss) { hpM *= 0.75f; atkM *= 0.82f;   // mini-boss đã cộng hệ số Elite + loại quái; bản 3.12 hạ máu x0.9 -> x0.8 để luôn yếu hơn boss chương
                    transform.localScale = Vector3.one * 1.28f; }
            }
            if (type == EnemyType.Ronin && !IsElite) transform.localScale = Vector3.one * 1.08f;
            Atk = Mathf.Max(1, Mathf.RoundToInt(bATK * atkM));
            Def = Mathf.Max(0, Mathf.RoundToInt(bDEF * defM));
            speed = s.speed;
            cooldown = s.cooldown * (Mod == EliteMod.Swift ? 0.75f : 1f);
            attackRange = s.attackRange;
            canBeStunned = s.canBeStunned && !IsBoss;
            stunImmunity = s.stunImmunitySeconds;
            immuneWhileAttacking = s.immuneToStunWhileAttacking;
            stopDistance = type == EnemyType.Caster ? 7f : cfg.archerStopDistance;
            if (type == EnemyType.Shield) transform.localScale = Vector3.one * (IsElite ? 1.25f : 1.08f);
            health.Init(Mathf.Max(1, Mathf.RoundToInt(bHP * hpM * (IsBoss ? cfg.bossHpMult : cfg.enemyHpMult) * Balance.EnemyHpScale)));
            health.Changed += OnHealthChanged;
            health.Died += OnHealthDied;
            if (flash != null && tint.a > 0f) flash.SetTint(tint);

            if (IsBoss)
            {
                // boss cùng cỡ người chơi - lấy khung va chạm từ GameConfig (prefab cũ còn 3.4 x 2)
                height = s.height; width = s.width;
                var box = GetComponent<BoxCollider2D>();
                // vùng nhận đòn giữ rộng như cũ (2.0): đòn người chơi dò va chạm theo collider, co lại thì trượt nhiều (bot thua Duelist 7 lần)
                if (box != null) { box.size = new Vector2(BossHurtWidth, height); box.offset = new Vector2(0f, height * 0.5f); }
                var cap = GetComponent<CapsuleCollider2D>();
                if (cap != null) { cap.size = new Vector2(BossHurtWidth, height); cap.offset = new Vector2(0f, height * 0.5f); }
            }
            bar = gameObject.AddComponent<WorldHealthBar>();
            // thanh máu ngay trên đỉnh đầu nhìn thấy (0.75 x height) thay vì trên khung va chạm (treo cao ~0.8 ô so với đầu), gọn hơn một chút
            bar.Setup(Mathf.Clamp(width * 0.85f, 0.8f, 1.05f), height * BodyBounds.VisibleHead + 0.3f);
            nextAttackTime = Time.time + UnityEngine.Random.Range(0f, 0.6f);
            teleportReady = Time.time + 2f;
            initialized = true;
            RigStyle rs = RigStyle.Grunt; RigWeapon rw = RigWeapon.GruntSword;
            switch (type)
            {
                case EnemyType.Archer: rs = RigStyle.Archer; rw = RigWeapon.Bow; break;
                case EnemyType.Rusher: rs = RigStyle.Rusher; rw = RigWeapon.Dagger; break;
                case EnemyType.Shield: rs = RigStyle.Shield; rw = RigWeapon.ShieldSword; break;
                case EnemyType.Caster: rs = RigStyle.Caster; rw = RigWeapon.CasterStaff; break;
                case EnemyType.Spearman: rw = RigWeapon.Spear; break;
                case EnemyType.Ronin: rw = RigWeapon.Greatsword; break;
                case EnemyType.Monk: rw = RigWeapon.Staff; break;
                case EnemyType.Reaper: rw = RigWeapon.Kusarigama; break;
                case EnemyType.Brawler: rw = RigWeapon.Gloves; break;
                case EnemyType.Boss: rs = RigStyle.Boss; rw = BossId == 2 ? RigWeapon.Dagger : (BossId == 3 ? RigWeapon.Bow : (BossId == 4 ? RigWeapon.CasterStaff : (BossId == 5 ? RigWeapon.Greatsword : RigWeapon.Cleaver))); break;
            }
            rig = FighterRig.Attach(gameObject, visual, rs, rw, height, BossId, IsWeaponType(type));
            rig.onHit = delegate (int i) { if (Duel != null) Duel.OnRigHit(i); else if (i == 0) OnAttackHit(); };
            if (motion != null) motion.rig = rig;      // rig dựng dáng các đòn có trong bảng đòn của quái
            PlayAnim("Idle", true);

            if (IsBoss)
            {
                brain = gameObject.AddComponent<BossBrain>();
                brain.Setup(this, lv, arrowPrefab);
            }
        }

        /// <summary>Training: hình nộm đứng yên, tự hồi máu, không đánh trả.</summary>
        public void MakeDummy()
        {
            IsDummy = true;
            health.Init(999999);
            if (bar != null) bar.SetVisible(false);
            Def = Mathf.Max(Def, 4);
            if (player != null) Face(player.transform.position.x >= transform.position.x ? 1f : -1f);
        }

        public bool IsMiniBoss { get; private set; }

        /// <summary>5 loại quái mới dùng vũ khí giống người chơi (giáo, odachi, gậy, xích liềm, găng).</summary>
        public static bool IsWeaponType(EnemyType t) { return t == EnemyType.Spearman || t == EnemyType.Ronin || t == EnemyType.Monk || t == EnemyType.Reaper || t == EnemyType.Brawler; }

        public static Color EliteTint(EliteMod m)
        {
            switch (m)
            {
                case EliteMod.Swift: return new Color(0.3f, 0.95f, 1f, 0.42f);
                case EliteMod.Armored: return new Color(0.75f, 0.8f, 0.9f, 0.5f);
                case EliteMod.Vampiric: return new Color(0.9f, 0.1f, 0.2f, 0.45f);
                case EliteMod.Explosive: return new Color(1f, 0.65f, 0.1f, 0.5f);
            }
            return new Color(1f, 0.85f, 0.2f, 0.4f);
        }

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        void OnHealthChanged(Health h)
        {
            if (bar != null) bar.SetRatio(h.Max > 0 ? (float)h.Current / h.Max : 0f);
        }

        void OnHealthDied(Health h)
        {
            if (dying) return;
            dying = true;
            var col = GetComponent<Collider2D>();
            if (col != null) col.enabled = false;
            if (bar != null) bar.SetVisible(false);
            if (telegraph != null) telegraph.Cancel();
            BlockHeld = false; CrouchHeld = false;
            currentAnim = "";
            PlayAnim("Death", true);
            Sfx.PlayVariedAt("enemy_die", transform.position, 0.8f);
            if (DuelRevivable) { if (Died != null) Died(this); return; }   // 1v1: chờ hiệp sau
            if (Mod == EliteMod.Explosive && Duel == null) Explode();
            if (Died != null) Died(this);
            Destroy(gameObject, deathSeconds);
        }

        void Explode()
        {
            Vector3 c = transform.position;
            int atk = Atk;
            PlayerController p = player;
            WarnZone.Circle(c, 2.3f, 1f, new Color(1f, 0.4f, 0.1f, 0.5f), () =>
            {
                Vfx.Burst(c + Vector3.up * 0.5f, 26, new Color(1f, 0.55f, 0.15f, 1f), 7f, 0.6f, 0.2f);
                Vfx.RingWave(c, new Color(1f, 0.6f, 0.2f, 0.9f), 0.5f, 4.6f, 0.4f);
                Sfx.PlayAt("hit_heavy", transform.position, 0.9f);
                if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.2f, 0.18f);
                if (p != null && !p.IsDead && Mathf.Abs(p.transform.position.x - c.x) <= 2.3f && p.transform.position.y - c.y < 1.6f)
                    p.TakeHit(atk, c.x, null, 1f);
            });
        }

        // ---------- Sát thương & hiệu ứng ----------

        public void TakeDamage(int amount) { TakeDamage(amount, float.NaN, false, false); }

        public void TakeDamage(int amount, float fromX, bool noStun = false, bool crit = false)
        {
            TakeDamage(amount, fromX, noStun, crit, AttackHeight.Mid, false);
        }

        public void TakeDamage(int amount, float fromX, bool noStun, bool crit, AttackHeight hitHeight, bool knockdown)
        {
            if (health == null || dying || IsHidden) return;
            amount = Mathf.Max(1, Mathf.RoundToInt(amount * Balance.PlayerDamageScale));      // thang số mới (máu quái x0.45 nên sát thương x0.45)
            if (DamageInterceptor != null && DamageInterceptor(amount)) return;
            if (!float.IsNaN(fromX) && type == EnemyType.Shield && hitHeight != AttackHeight.Low && !Stunned && !InRecovery && !IsDown)
            {
                bool front = (fromX - transform.position.x) * facingDir > 0f;
                if (front)
                {
                    amount = Mathf.Max(1, Mathf.RoundToInt(amount * 0.3f));
                    Vfx.Sparks(transform.position + new Vector3(facingDir * 0.5f, height * 0.5f, 0f), 5, new Color(0.7f, 0.85f, 1f, 1f), 6f, (int)facingDir);
                    Sfx.PlayVariedAt("block", transform.position, 0.6f);
                }
            }
            amount = Mathf.Max(1, Mathf.RoundToInt(amount * DamageTakenMult));
            if (Absorb > 0f)
            {
                float take = Mathf.Min(Absorb, amount);
                Absorb -= take;
                amount -= Mathf.RoundToInt(take);
                if (flash != null) flash.PlayColor(new Color(0.4f, 0.7f, 1f, 0.7f), 0.15f);
                if (brain != null) brain.OnHurt();
                if (amount <= 0) return;
            }
            health.Damage(amount);
            DamageMeter.Add(amount);
            FloatingText.Spawn(transform.position + new Vector3(UnityEngine.Random.Range(-0.3f, 0.3f), height + 0.1f, 0f), amount.ToString(), crit ? new Color(1f, 0.8f, 0.15f, 1f) : Color.white, crit);
            if (Damaged != null) Damaged(this);
            if (brain != null) brain.OnHurt();
            if (Duel != null) Duel.OnHurt();
            if (health.IsDead) return;
            if (flash != null) flash.Play(cfg.flashSeconds);
            if (knockdown && !IsBoss && !float.IsNaN(fromX)) { Knockdown(fromX); return; }
            if (noStun) return;
            bool attacking = Time.time < attackEnd || rstate != RState.None;
            bool immune = Time.time < stunImmuneUntil || (immuneWhileAttacking && attacking);
            if (canBeStunned && !immune && !IsDown)
            {
                stunUntil = Time.time + cfg.hitStunSeconds * (IsElite ? (Duel != null ? 0.75f : 0.5f) : 1f) * (Duel != null ? 1.15f : 1f);
                stunImmuneUntil = stunUntil + stunImmunity;
                attackEnd = 0f;
                BlockHeld = false; CrouchHeld = false;
                CancelAttackStates();
                PlayAnim("Hit", true);
                // 1v1: chống bị khoá choáng tới chết. Sau vài lần khựng liên tiếp đối thủ gồng lại:
                // vẫn mất máu nhưng không bị ngắt đòn trong một lúc, và phản công ngay.
                if (Duel != null && !IsBoss)
                {
                    float now = Time.time;
                    if (now - lastStagger > 1.2f) staggerChain = 0;
                    if (now - lastStagger > 0.2f) { staggerChain++; lastStagger = now; }      // vũ khí 2 nhát/đòn chỉ tính 1
                    if (staggerChain >= Duel.PoiseHits)
                    {
                        staggerChain = 0;
                        stunImmuneUntil = stunUntil + Duel.PoiseSeconds;
                        Duel.OnPoiseBreak();
                        Vfx.RingWave(transform.position + new Vector3(0f, height * 0.55f, 0f), new Color(1f, 0.92f, 0.6f, 0.9f), 1.4f, 0.5f, 0.3f);
                        if (flash != null) flash.PlayColor(new Color(1f, 0.92f, 0.6f, 0.7f), 0.3f);
                    }
                }
            }
        }
        int staggerChain;
        float lastStagger = -9f;

        /// <summary>Sát thương theo thời gian / hiệu ứng: không khựng, không bị Shield giảm.</summary>
        public void TakeDot(int amount)
        {
            if (health == null || dying || IsHidden) return;
            int dot = Mathf.Max(1, Mathf.RoundToInt(amount * Balance.PlayerDamageScale));
            health.Damage(dot);
            DamageMeter.Add(dot);
            FloatingText.Spawn(transform.position + new Vector3(0f, height + 0.1f, 0f), dot.ToString(), new Color(1f, 0.4f, 0.3f, 1f), false);
            if (flash != null) flash.PlayColor(new Color(1f, 0.3f, 0.2f, 0.45f), 0.1f);
        }

        void CancelAttackStates()
        {
            rstate = RState.None;
            if (telegraph != null) telegraph.Cancel();
            if (Duel != null) Duel.OnInterrupted();
        }

        public void Stagger(float seconds)
        {
            if (dying || IsBoss) return;
            stunUntil = Time.time + seconds;
            attackEnd = 0f;
            CancelAttackStates();
            PlayAnim("Hit", true);
        }

        /// <summary>Choáng do phép/vũ khí. Boss miễn dịch; Elite chỉ chịu một nửa thời gian.</summary>
        public bool ApplyStun(float seconds)
        {
            if (dying || IsBoss || Time.time < ccImmuneUntil) return false;
            if (IsElite) seconds *= 0.5f;
            stunUntil = Mathf.Max(stunUntil, Time.time + seconds);
            ccImmuneUntil = stunUntil + 1f;
            attackEnd = 0f;
            CancelAttackStates();
            PlayAnim("Hit", true);
            if (flash != null) flash.PlayColor(new Color(1f, 0.95f, 0.4f, 0.6f), 0.2f);
            return true;
        }

        public void ApplySlow(float mult, float seconds, bool full = false)
        {
            if (dying) return;
            if (IsBoss && !full) mult = 1f - (1f - mult) * 0.5f;
            slowMult = mult;
            slowEnd = Time.time + seconds;
        }

        public void ApplyBleed(int dps, float seconds)
        {
            bleedDps = dps;
            bleedEnd = Time.time + seconds;
            bleedNext = Time.time + 0.5f;
        }

        public void Knockback(float fromX, float distance)
        {
            if (dying) return;
            float d = IsBoss ? Mathf.Min(distance, 1f) : (IsElite ? Mathf.Min(distance, 2f) : distance);
            knockDir = transform.position.x >= fromX ? 1f : -1f;
            knockRemain = d;
        }

        void TickStatus()
        {
            if (Time.time < bleedEnd && Time.time >= bleedNext)
            {
                bleedNext = Time.time + 0.5f;
                TakeDot(Mathf.Max(1, Mathf.RoundToInt(bleedDps * 0.5f)));
            }
            if (knockRemain > 0f)
            {
                float step = Mathf.Min(knockRemain, 14f * Time.deltaTime);
                knockRemain -= step;
                var cam = Camera.main;
                float x = transform.position.x + knockDir * step;
                if (cam != null) x = Mathf.Clamp(x, ArenaBounds.Left(cam) + 0.5f, ArenaBounds.Right(cam) + (Duel != null || DuelRevivable ? -0.5f : 3f));
                transform.position = new Vector3(x, transform.position.y, 0f);
            }
        }

        void TickDown()
        {
            if (Time.time >= downUntil && currentAnim == "Knockdown")
            {
                currentAnim = "GetUp";
                if (motion != null) motion.OnState("GetUp", true);
                if (rig != null && rig.IsReady) rig.Play("GetUp", true, cfg.getUpSeconds);
            }
        }

        // ---------- AI ----------

        void Update()
        {
            if (!initialized || dying || health.IsDead || player == null || player.IsDead) return;
            TickStatus();
            if (IsDown) { TickDown(); return; }
            if (IsDummy)
            {
                if (health.Current < health.Max * 0.5f) health.Heal(health.Max);
                if (Time.time >= stunUntil) PlayAnim("Idle", false);
                // hình nộm luôn quay mặt về phía người chơi
                float fd = player.transform.position.x >= transform.position.x ? 1f : -1f;
                if (fd != facingDir && Mathf.Abs(player.transform.position.x - transform.position.x) > 0.15f) Face(fd);
                return;
            }
            if (brain != null) return;                // boss: BossBrain điều khiển
            if (Duel != null) return;                 // 1v1: DuelBrain điều khiển
            if (Time.time < stunUntil) return;

            if (rstate != RState.None) { UpdateRusher(); return; }
            if (Time.time < attackEnd) return;

            float dx = player.transform.position.x - transform.position.x;
            float dir = dx >= 0f ? 1f : -1f;
            float dist = Mathf.Abs(dx);
            Face(dir);

            // Vừa sinh ra (hoặc bị hất) ngoài mép màn hình: đi hẳn vào sân rồi mới giao chiến
            float inward;
            // (bị Player đứng chắn ngay mép sân thì giao chiến luôn tại chỗ, không đứng chờ)
            if (OutsideArena(out inward) && !BlockedByPlayer(inward)) { MoveTo(inward); return; }

            switch (type)
            {
                case EnemyType.Archer:
                    if (dist > stopDistance) MoveTo(dir);
                    else if (!TryBeginAttack()) PlayAnim("Idle", false);
                    break;
                case EnemyType.Caster:
                    if (dist < 3f && Time.time >= teleportReady) { Teleport(); break; }
                    if (dist > stopDistance) MoveTo(dir);
                    else if (!TryBeginAttack()) PlayAnim("Idle", false);
                    break;
                case EnemyType.Rusher:
                    if (dist > 6f) MoveTo(dir);
                    else if (Time.time >= nextAttackTime && PlayerInVerticalReach() && (coordinator == null || coordinator.TryBegin(this, 2.6f)))
                        BeginRush(dir);
                    else if (dist > 2.5f) MoveTo(dir);
                    else PlayAnim("Idle", false);
                    break;
                default:
                    if (dist > attackRange * 0.9f) MoveTo(dir);
                    else if (dist <= attackRange && PlayerInVerticalReach() && TryBeginAttack()) { }
                    else PlayAnim("Idle", false);
                    break;
            }
        }

        void Teleport()
        {
            var cam = Camera.main;
            if (cam == null) return;
            teleportReady = Time.time + 4f;
            float px = player.transform.position.x;
            float side = px < transform.position.x ? 1f : -1f;
            float nx = Mathf.Clamp(px + side * 6.5f, ArenaBounds.Left(cam) + 1f, ArenaBounds.Right(cam) - 1f);
            if (Mathf.Abs(nx - px) < 4f) nx = Mathf.Clamp(px - side * 6.5f, ArenaBounds.Left(cam) + 1f, ArenaBounds.Right(cam) - 1f);
            Vfx.Burst(transform.position + Vector3.up, 14, new Color(0.75f, 0.4f, 1f, 1f), 4f, 0.4f, 0.14f);
            transform.position = new Vector3(nx, transform.position.y, 0f);
            Vfx.Burst(transform.position + Vector3.up, 14, new Color(0.75f, 0.4f, 1f, 1f), 4f, 0.4f, 0.14f);
            nextAttackTime = Time.time + 0.6f;
        }

        void BeginRush(float dir)
        {
            rstate = RState.Windup;
            rDir = dir;
            rEnd = Time.time + 0.5f;
            rHit = false;
            nextAttackTime = Time.time + 99f;
            facingDir = dir;
            if (telegraph != null) telegraph.Begin(0.5f, false, dir, false);
            PlayAnim("Attack", true);
        }

        void UpdateRusher()
        {
            switch (rstate)
            {
                case RState.Windup:
                    if (Time.time >= rEnd) { rstate = RState.Dash; rRemain = 5f; PlayAnim("Walk", true); Sfx.PlayVariedAt("dodge", transform.position, 0.6f); }
                    break;
                case RState.Dash:
                {
                    float step = Mathf.Min(rRemain, 4.4f * MoveMult * Time.deltaTime);
                    rRemain -= step;
                    transform.position += new Vector3(rDir * step, 0f, 0f);
                    Vfx.DustTrail(transform.position, -(int)rDir);
                    if (!rHit && Mathf.Abs(player.transform.position.x - transform.position.x) < 0.9f && PlayerInVerticalReach())
                    {
                        HitResult r = player.TakeHit(Atk, transform.position.x, this, 1.2f);
                        if (r != HitResult.Ignored) { rHit = true; if (Mod == EliteMod.Vampiric) Heal(Atk * 0.3f * Balance.EnemyHpScale); }
                    }
                    if (rRemain <= 0f)
                    {
                        rstate = RState.Rest;
                        rEnd = Time.time + 1.5f;
                        hitMoment = Time.time;
                        attackEnd = rEnd;               // hở: Player đánh vào được +20% sát thương
                        PlayAnim("Idle", true);
                    }
                    break;
                }
                case RState.Rest:
                    if (Time.time >= rEnd) { rstate = RState.None; nextAttackTime = Time.time + 0.8f; }
                    break;
            }
        }

        void Heal(float amount)
        {
            health.Heal(Mathf.Max(1, Mathf.RoundToInt(amount)));
        }

        // ---- dùng cho skill Elite ----
        /// <summary>Hồi % máu tối đa.</summary>
        public void HealPct(float pct) { if (health != null && !dying) Heal(health.Max * pct); }
        float rageEnd, rageAtkBase;
        /// <summary>Nổi giận: tăng ATK và tốc chạy trong thời gian ngắn.</summary>
        public void Enrage(float atkMul, float speedMul, float seconds)
        {
            if (Time.time >= rageEnd) { rageAtkBase = Atk; Atk = Mathf.Max(1, Mathf.RoundToInt(Atk * atkMul)); speedMult *= speedMul; StartCoroutine(EndRage(speedMul)); }
            rageEnd = Time.time + seconds;
        }
        System.Collections.IEnumerator EndRage(float speedMul)
        {
            while (Time.time < rageEnd && !dying) yield return null;
            Atk = Mathf.RoundToInt(rageAtkBase); speedMult /= speedMul;
        }
        public bool Enraged { get { return Time.time < rageEnd; } }

        /// <summary>Các trạng thái đang có trên đối thủ (HUD vẽ thành thẻ dưới thanh máu).</summary>
        public void CollectStatus(System.Collections.Generic.List<StatusInfo> o)
        {
            if (dying || health == null) return;
            float now = Time.time;
            if (now < stunUntil && !IsDown) o.Add(new StatusInfo("STUN", new Color(1f, 0.9f, 0.4f), stunUntil - now, true));
            if (IsDown) o.Add(new StatusInfo("DOWN", new Color(1f, 0.8f, 0.5f), getUpUntil - now, true));
            if (now < slowEnd) o.Add(new StatusInfo("SLOW", new Color(0.6f, 0.8f, 1f), slowEnd - now, true));
            if (now < bleedEnd) o.Add(new StatusInfo("BLEED", new Color(1f, 0.4f, 0.4f), bleedEnd - now, true));
            if (now < WeakenUntil) o.Add(new StatusInfo("WEAK", new Color(0.8f, 0.7f, 1f), WeakenUntil - now, true));
            if (DamageTakenMult > 1.01f) o.Add(new StatusInfo("EXPOSED", new Color(1f, 0.6f, 0.9f), 1f, true));
            if (now < rageEnd) o.Add(new StatusInfo("RAGE", new Color(1f, 0.35f, 0.25f), rageEnd - now));
            if (now < stunImmuneUntil && Duel != null && now >= stunUntil) o.Add(new StatusInfo("STEADY", new Color(1f, 0.92f, 0.6f), stunImmuneUntil - now));
            if (Absorb > 0f) o.Add(new StatusInfo("SHIELD", new Color(0.5f, 0.8f, 1f), 1f));
            if (now < ElementMarkUntil && ElementMark != SpellElement.None)
                o.Add(new StatusInfo(SpellCombos.ElementNameUpper(ElementMark), SpellCombos.ElementColor(ElementMark), ElementMarkUntil - now, true));
        }
        /// <summary>Chặn sát thương đến (trả true = bỏ qua đòn, dùng cho thế phản đòn của Elite).</summary>
        public Func<int, bool> DamageInterceptor;
        /// <summary>
        /// Quái tầm xa phải bước hẳn vào khung hình rồi mới dừng lại bắn. Trước đây nếu Player đứng gần mép sân thì
        /// cung thủ vừa sinh ra đã "đủ gần" nên đứng bắn từ ngoài màn hình, nơi Player không với tới.
        /// </summary>
        /// <summary>Đang ở ngoài khung hình (chưa vào sân): đòn vũ khí của Player không tính, tránh "canh cửa" chém quái khi chưa thấy mặt.</summary>
        public bool OffScreen
        {
            get
            {
                if (Duel != null || DuelRevivable) return false;
                var cam = Camera.main;
                if (cam == null) return false;
                float x = transform.position.x;
                return x > ArenaBounds.Right(cam) + 0.6f || x < ArenaBounds.Left(cam) - 0.6f;      // gần như khuất hẳn
            }
        }

        bool OutsideArena(out float inward)
        {
            inward = 0f;
            var cam = Camera.main;
            if (cam == null) return false;
            float x = transform.position.x;
            if (x > ArenaBounds.Right(cam) - 1.1f) { inward = -1f; return true; }
            if (x < ArenaBounds.Left(cam) + 1.1f) { inward = 1f; return true; }
            return false;
        }

        /// <summary>Dịch chuyển tức thời trong sân.</summary>
        public void TeleportTo(float x)
        {
            var cam = Camera.main;
            if (cam != null) x = Mathf.Clamp(x, ArenaBounds.Left(cam) + width * 0.5f, ArenaBounds.Right(cam) - width * 0.5f);
            if (rig != null && Mathf.Abs(x - transform.position.x) > 0.8f) rig.SpawnGhost(0.35f, 0.55f);
            transform.position = new Vector3(x, transform.position.y, 0f);
        }

        bool PlayerInVerticalReach()
        {
            return player.transform.position.y - transform.position.y <= height;
        }

        /// <summary>Player đang đứng chắn ngay trước mặt theo hướng định đi.</summary>
        bool BlockedByPlayer(float dir)
        {
            return player != null && Mathf.Abs(player.transform.position.x - transform.position.x) < 0.75f
                && Mathf.Abs(player.transform.position.y - transform.position.y) < height * 0.6f
                && Mathf.Sign(player.transform.position.x - transform.position.x) == dir;
        }

        void MoveTo(float dir)
        {
            if (BlockedByPlayer(dir)) { PlayAnim("Idle", false); return; }
            transform.position += new Vector3(dir * speed * MoveMult * Time.deltaTime, 0f, 0f);
            PlayAnim("Walk", false);
        }

        public float BaseSpeed { get { return speed; } }

        public void Face(float dir)
        {
            facingDir = dir;
            if (visual == null) return;
            if (motion != null) { motion.SetFacing(dir * (artFacesRight ? 1f : -1f)); return; }
            Vector3 s = visual.localScale;
            s.x = Mathf.Abs(s.x) * dir * (artFacesRight ? 1f : -1f);
            visual.localScale = s;
        }

        /// <summary>Báo trước đòn. Chỉ chiêu của boss mới hiện lên màn hình; normalAttack = đòn thường của boss, cũng không hiện.</summary>
        public void ShowTelegraph(float seconds, bool ranged, bool normalAttack = false)
        {
            if (telegraph != null) telegraph.Begin(seconds, ranged, facingDir, IsBoss && !normalAttack);
        }

        public void HideTelegraph() { if (telegraph != null) telegraph.Cancel(); }

        public void SetRecovery(float seconds)
        {
            hitMoment = Time.time;
            attackEnd = Time.time + seconds;
        }

        public void ClearRecovery() { attackEnd = 0f; }

        public HitResult HitPlayer(float mult)
        {
            return HitPlayer(mult, AttackHeight.Mid, false);
        }

        public HitResult HitPlayer(float mult, AttackHeight h, bool knockdown)
        {
            if (player == null || player.IsDead) return HitResult.Ignored;
            if (Time.time < WeakenUntil) mult *= 0.6f;
            HitResult r = player.TakeHit(Atk, transform.position.x, this, mult, h, knockdown);
            if (r != HitResult.Ignored && Mod == EliteMod.Vampiric) Heal(Atk * 0.3f * Balance.EnemyHpScale);
            return r;
        }

        public void PlayAnimPublic(string state, bool restart) { PlayAnim(state, restart); }

        /// <summary>Màu vệt chém theo độ cao đòn, khớp với dấu cảnh báo: cao = tím (cúi né), thấp = đỏ (đỡ thấp / nhảy), giữa = cam sáng.</summary>
        public static Color SwingColor(AttackHeight h)
        {
            if (GameSettings.ColorBlind) return h == AttackHeight.High ? new Color(0.55f, 0.75f, 1f, 1f) : (h == AttackHeight.Low ? new Color(1f, 0.75f, 0.2f, 1f) : new Color(1f, 0.95f, 0.85f, 1f));
            return h == AttackHeight.High ? new Color(0.8f, 0.5f, 1f, 1f) : (h == AttackHeight.Low ? new Color(1f, 0.35f, 0.25f, 1f) : new Color(1f, 0.72f, 0.45f, 1f));
        }

        /// <summary>
        /// Vệt chém vẽ tay (slash_white nhuộm màu) phía trước khi quái / boss vung đòn, kể cả khi trượt:
        /// đòn cao chém chéo lên, đòn thấp quét sát đất. scale: boss / đòn nặng to hơn.
        /// </summary>
        public void SwingFx(AttackHeight h, Color c, float scale = 1f)
        {
            int d = facingDir >= 0f ? 1 : -1;
            // hạ thấp vệt chém - ảnh slash_white dồn nét lên nửa trên khung nên trước đây đòn giữa hiện ngang đầu nhân vật,
            // đòn cao bay hẳn qua đầu. Giờ: giữa = ngang ngực/bụng, cao = ngang vai/đầu, thấp = sát mắt cá.
            float y = h == AttackHeight.Low ? 0.22f : (h == AttackHeight.High ? height * 0.64f : height * 0.4f);
            float ang = h == AttackHeight.Low ? -14f : (h == AttackHeight.High ? 22f : -6f);
            Vector3 p = transform.position + new Vector3(d * (0.75f + 0.25f * scale), y, 0f);
            float size = Mathf.Max(1f, height * 0.62f) * Mathf.Min(scale, 1.6f);
            Sfx.EnemySwing(IsBoss ? Mathf.Max(scale, 1.4f) : scale, transform.position, rig != null ? rig.weapon : RigWeapon.GruntSword);      // đối thủ vung đòn có tiếng vù; theo vũ khí
            PaintFx.Play("slash_white", p, size, 0.28f, 31).Flip(-d).Rotate(d > 0 ? ang : -ang)
                .Grow(new Vector2(0.55f, 0.75f), new Vector2(1.1f, 1f)).Fade(0.03f, 0.35f).Tint(c);
            if (scale >= 1.3f)      // đòn nặng: thêm luồng gió mảnh phía sau vệt
                PaintFx.Play("slash_white", p - new Vector3(d * 0.25f, 0f, 0f), size * 0.8f, 0.22f, 30).Flip(-d).Rotate(d > 0 ? ang + 10f : -ang - 10f)
                    .Grow(0.5f, 0.95f).Fade(0.05f, 0.3f).Tint(new Color(1f, 1f, 1f, 0.55f));
        }

        /// <summary>Phát đòn với thời lượng cố định (DuelBrain). anim: Attack/Attack1/Attack2/Thrust/Sweep/Heavy/Rising...</summary>
        public void PlayMove(string anim, float duration, float hitFrac)
        {
            currentAnim = anim;
            if (motion != null) motion.OnState(anim, true);
            if (rig == null || !rig.IsReady) return;
            if (anim == "Attack1" || anim == "Attack2" || anim == "Attack") rig.PlayAttack(anim == "Attack2" ? 2 : 1, duration, hitFrac);
            else
            {
                // đòn theo hướng - controller hẹn giờ trúng = hitFrac -> khung trúng trong bảng đòn hiện đúng lúc đó
                if (hitFrac > 0f) rig.NextMove(0, hitFrac);
                rig.Play(anim, true, duration);
            }
        }

        /// <summary>Đặt khung đòn đang ra (để Player đánh trúng khi đối thủ hở sau đòn được +20%).</summary>
        public void SetAttackWindow(float hitAt, float end) { hitMoment = hitAt; attackEnd = end; }

        public void ShowTelegraph(float seconds, AttackHeight h)
        {
            if (telegraph != null) telegraph.Begin(seconds, h, facingDir, IsBoss);
        }

        public void Stun(float seconds)
        {
            stunUntil = Mathf.Max(stunUntil, Time.time + seconds);
            attackEnd = 0f;
            CancelAttackStates();
            PlayAnim("Hit", true);
        }

        /// <summary>Đi theo hướng, giữ trong sân (1v1).</summary>
        public void Walk(float dir, float speedScale, bool backwards)
        {
            float x = transform.position.x + dir * speed * speedScale * MoveMult * Time.deltaTime;
            var cam = Camera.main;
            if (cam != null) x = Mathf.Clamp(x, ArenaBounds.Left(cam) + width * 0.5f, ArenaBounds.Right(cam) - width * 0.5f);
            transform.position = new Vector3(x, transform.position.y, 0f);
            PlayAnim("Walk", false);
        }

        bool TryBeginAttack()
        {
            if (Time.time < nextAttackTime) return false;
            if (coordinator != null && !coordinator.TryBegin(this, attackSeconds)) return false;
            nextAttackTime = Time.time + cooldown;
            attackEnd = Time.time + attackSeconds;
            hitMoment = Time.time + hitSeconds;
            if (telegraph != null) telegraph.Begin(hitSeconds, type == EnemyType.Archer || type == EnemyType.Caster, facingDir, false);
            PlayAnim("Attack", true);
            return true;
        }

        public void OnAttackHit()
        {
            if (telegraph != null) telegraph.Cancel();
            if (brain != null || type == EnemyType.Rusher) return;
            if (dying || health == null || health.IsDead || Time.time >= attackEnd || Time.time < stunUntil) return;
            if (player == null || player.IsDead) return;

            if (type == EnemyType.Archer)
            {
                if (arrowPrefab == null) { Debug.LogWarning("[ShadowWarrior] Cung thủ thiếu prefab mũi tên."); return; }
                Vector3 pos = transform.position + new Vector3(facingDir * 0.6f, height * ArrowProjectile.ChestRatio, 0f);
                ArrowProjectile a = Instantiate(arrowPrefab, pos, Quaternion.identity);
                a.Init(facingDir, cfg.arrowSpeed, Atk, player);
                Sfx.PlayVariedAt("arrow", transform.position, 0.7f);
                return;
            }
            if (type == EnemyType.Caster)
            {
                Vector3 pos = transform.position + new Vector3(facingDir * 0.6f, height * ArrowProjectile.ChestRatio, 0f);
                HomingOrb.Spawn(pos, new Vector2(facingDir, 0.1f), Atk, 0.8f, 4f, player, new Color(0.75f, 0.4f, 1f, 1f), 6f, 0.5f).SetSlow(0.7f, 2f);
                Sfx.PlayVariedAt("arrow", transform.position, 0.6f);
                return;
            }

            SwingFx(AttackHeight.Mid, IsElite ? new Color(1f, 0.8f, 0.35f, 1f) : SwingColor(AttackHeight.Mid), type == EnemyType.Shield ? 1.2f : 1f);
            float dist = Mathf.Abs(player.transform.position.x - transform.position.x);
            if (dist > attackRange * 1.15f || !PlayerInVerticalReach()) return;
            float mult = type == EnemyType.Shield ? 0.8f : 1f;
            HitResult r = player.TakeHit(Atk, transform.position.x, this, mult);
            if (r != HitResult.Ignored)
            {
                nextAttackTime += cfg.attackRestAfterHitSeconds;
                if (Mod == EliteMod.Vampiric) Heal(Atk * 0.3f * Balance.EnemyHpScale);
                if (type == EnemyType.Shield && r == HitResult.Damaged) player.ApplyStunSeconds(0.4f);
            }
        }

        void PlayAnim(string state, bool restart)
        {
            if (rig != null && rig.IsReady)
            {
                if (!restart && state == currentAnim) return;
                currentAnim = state;
                if (motion != null) motion.OnState(state, restart);
                if (state == "Attack") rig.PlayAttack(1, attackSeconds, hitSeconds / Mathf.Max(0.05f, attackSeconds));
                else rig.Play(state, restart, state == "Death" ? deathSeconds : (state == "Hit" ? 0.3f : -1f));
                return;
            }
            if (animator == null || animator.runtimeAnimatorController == null) return;
            if (!restart && state == currentAnim) return;
            currentAnim = state;
            if (motion != null) motion.OnState(state, restart);
            animator.Play(state, 0, 0f);
        }
    }
}
