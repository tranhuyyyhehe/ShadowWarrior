using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ShadowWarrior
{
    public enum HitResult { Ignored, Blocked, Damaged }

    [RequireComponent(typeof(Rigidbody2D), typeof(Health), typeof(BoxCollider2D))]
    public class PlayerController : MonoBehaviour
    {
        public Transform visual;

        public static PlayerController Instance { get; private set; }
        int baseAtk, baseDef;
        float atkBuffPct, atkBuffEnd;
        float ironSkinEnd, ironSkinMult = 1f;
        float hasteEnd, slowEnd, slowMult = 1f;
        float invulnEnd, ccImmuneEnd;
        float shieldAmount, shieldEnd;
        float regenEnd, regenPerSec, regenAcc;
        bool shieldUsed, reviveUsed;
        float postBlockEnd, postKillEnd, sunAtkEnd;
        float iframeEnd, knockUntil, knockVx;
        bool spellDiscountReady;
        int hitStreak, hitCounter, gemHits;
        bool diamondReady;
        float gemHasteEnd, gemReduceEnd;
        float dodgeStrikeEnd, dodgeHasteEnd;      // bộ Zephyr

        /// <summary>
        /// Bộ Zephyr: gọi mỗi lần né thành công (ngồi né đòn cao, né trong Mist Veil, né theo tỉ lệ của bộ).
        /// 3 món: +6 Mana, đòn kế trong 2s +30%. 4 món: +25% tốc đánh 2s. 5 món: chém gió trả đòn 80% ATK.
        /// </summary>
        void OnDodge(EnemyController attacker)
        {
            float now = Time.time;
            if (bonus.dodgeMana > 0f) AddMana(bonus.dodgeMana);
            if (bonus.dodgeCounter > 0f) dodgeStrikeEnd = now + 2f;
            if (bonus.dodgeHaste > 0f) dodgeHasteEnd = now + 2f;
            if (bonus.dodgeSlash > 0f && attacker != null && !attacker.Dying && !attacker.IsHidden)
            {
                attacker.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(Atk * bonus.dodgeSlash)), transform.position.x, true);
                Vector3 a = attacker.transform.position + new Vector3(0f, attacker.height * 0.45f, 0f);
                PaintFx.Play("slash_white", a, 1.3f, 0.25f, 32).Flip(Facing < 0f ? 1 : -1).Rotate(Facing > 0f ? 8f : -8f)
                    .Grow(new Vector2(0.5f, 0.7f), new Vector2(1.15f, 1f)).Fade(0.03f, 0.35f).Tint(new Color(0.65f, 1f, 0.85f, 1f));
                Sfx.PlayAt("spell_wind", transform.position, 0.5f, 1.25f);
            }
        }

        // Training Mode
        public bool Invincible, InfiniteMana, NoSpellCooldown;

        // Đấu 1v1: luôn quay mặt về đối thủ, đòn theo hướng tính theo đối thủ
        [NonSerialized] public EnemyController Opponent;
        [NonSerialized] public bool DuelMode;
        bool crouching, crouchBlock;
        PlayerMove curMove = PlayerMove.None;
        MoveSpec curSpec;
        float moveHitTime, stepUntil, stepVx;
        bool moveHitDone;
        int comboStep;
        float downUntil, getUpUntil, downVx;
        public bool IsCrouching { get { return crouching; } }
        public bool IsDown { get { return Time.time < getUpUntil; } }
        public bool IsAttacking { get { return Time.time < attackEndTime; } }
        public bool IsBlocking { get { return isBlocking; } }
        public bool IsGrounded { get { return grounded; } }
        public PlayerMove CurrentMove { get { return Time.time < attackEndTime ? curMove : PlayerMove.None; } }
        /// <summary>Độ cao đòn Player đang ra (để AI chọn cách đỡ/né).</summary>
        public AttackHeight CurrentHeight { get { return curMove == PlayerMove.None ? AttackHeight.Mid : curSpec.height; } }
        public event Action<string> MoveUsed;   // HUD hiện tên đòn
        EquipBonus bonus;
        public EquipBonus Bonus { get { return bonus; } }
        public bool LowHp { get { return health != null && health.Current < health.Max * 0.4f; } }
        public int Atk
        {
            get
            {
                float m = 1f + (Time.time < atkBuffEnd ? atkBuffPct : 0f) + (LowHp ? bonus.lowHpAtk : 0f) + (Time.time < sunAtkEnd ? 0.2f : 0f);
                return Mathf.RoundToInt(baseAtk * m);
            }
        }
        public int Def { get { return baseDef; } }
        public bool IsHasted { get { return Time.time < hasteEnd; } }
        public float MoveMult { get { return (IsHasted ? 1.3f : 1f) * bonus.moveMult * (Time.time < slowEnd ? slowMult : 1f); } }
        public float ShieldLeft { get { return Time.time < shieldEnd ? shieldAmount : 0f; } }
        public bool CcImmune { get { return Time.time < ccImmuneEnd; } }
        public int MaxMana { get; private set; }
        public float Mana { get; private set; }
        public float ManaBonusPerSecond;          // Mana/s từ trang bị (giai đoạn C)
        public int Facing { get; private set; }
        public Health Health { get { return health; } }
        public bool IsDead { get { return health != null && health.IsDead; } }
        public Bounds ColliderBounds { get { return col.bounds; } }

        public event Action<PlayerController> Died;   // phát ra SAU khi chạy xong DEATH

        bool inputEnabled = true;
        public bool InputEnabled
        {
            get { return inputEnabled; }
            set
            {
                inputEnabled = value;
                if (!value && rb != null && !IsDead)
                {
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                    PlayAnim("Idle", false);
                }
            }
        }

        Rigidbody2D rb;
        Health health;
        BoxCollider2D col;
        Animator animator;
        FighterRig rig;
        HitFlash flash;
        VisualMotion motion;
        GameConfig cfg;

        bool grounded;
        bool isBlocking;
        float blockStart = -999f;
                string currentAnim = "";
        int attackIndex = 1;
        bool nextIsAttack2;
        float lastAttackPress = -999f;
        float nextAttackTime;
        float attackEndTime;
        float stunUntil;
        float castEndTime;
        bool warnedNoAnimator;
        bool wasGrounded = true;
        float prevVy;
        float runDustTimer;
        BuffAura atkAura, defAura;

        float ClipSeconds { get { return (float)cfg.animFrames / Mathf.Max(1, cfg.animFps); } }

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            health = GetComponent<Health>();
            col = GetComponent<BoxCollider2D>();
            animator = GetComponent<Animator>();
            flash = GetComponent<HitFlash>();
            motion = GetComponent<VisualMotion>();
            Facing = 1;

            var gm = GameManager.I;
            cfg = gm.Config;
            PlayerProgress prog = gm.Progress;
            baseAtk = prog.Atk(cfg, gm.Items);
            baseDef = prog.Def(cfg, gm.Items);
            Instance = this;
            bonus = prog.Bonus(cfg, gm.Items);
            style = WeaponStyle.For(bonus.kind);
            if (motion != null) motion.weapon = bonus.kind;
            rig = FighterRig.Attach(gameObject, visual, RigStyle.Player, RigDefs.FromKind(bonus.kind), cfg.playerHeight);
            rig.onHit = OnRigHit;
            if (motion != null) motion.rigPoses = rig.Choreo;      // rig dựng dáng từng đòn theo vũ khí
            MaxMana = prog.MaxMana(cfg, gm.Items);
            ManaBonusPerSecond = bonus.manaPerSecond;
            Mana = MaxMana;
            health.Init(prog.MaxHP(cfg, gm.Items));
            health.Died += OnHealthDied;

            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = cfg.playerGravityScale;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            atkAura = MakeAura("AtkAura");
            defAura = MakeAura("DefAura");

            var gfx = new GameObject("GuardFx");
            gfx.layer = gameObject.layer;
            gfx.transform.SetParent(transform, false);
            gfx.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            guardSr = gfx.AddComponent<SpriteRenderer>();
            guardSr.sprite = Vfx.Streak;
            guardSr.sortingOrder = 40;
            guardSr.color = new Color(0.55f, 0.9f, 1f, 0f);
        }

        SpriteRenderer guardSr;

        void UpdateGuardFx()
        {
            if (guardSr == null) return;
            bool on = isBlocking && !IsDead;
            Color c = guardSr.color;
            float target = on ? 0.5f + 0.15f * Mathf.Sin(Time.time * 18f) : 0f;
            c.a = Mathf.MoveTowards(c.a, target, Time.deltaTime * 7f);
            guardSr.color = c;
            if (c.a <= 0.01f) return;
            float h = cfg.playerHeight;
            guardSr.transform.localPosition = new Vector3(Facing * cfg.playerWidth * 0.55f, crouchBlock ? h * 0.3f : h * 0.55f, 0f);
            guardSr.transform.localScale = new Vector3(h * (crouchBlock ? 0.45f : 0.75f), 0.3f, 1f);
        }

        BuffAura MakeAura(string name)
        {
            var go = new GameObject(name);
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            var a = go.AddComponent<BuffAura>();
            a.Init(cfg.playerWidth, cfg.playerHeight, 9);
            return a;
        }

        Vector3 FeetPos { get { return transform.position + new Vector3(0f, 0.05f, 0f); } }
        Vector3 BodyPos { get { return transform.position + new Vector3(0f, cfg.playerHeight * 0.5f, 0f); } }

        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Tính lại chỉ số khi đổi trang bị giữa trận (Training Mode).</summary>
        public void RefreshLoadout()
        {
            var gm = GameManager.I;
            PlayerProgress prog = gm.Progress;
            baseAtk = prog.Atk(cfg, gm.Items);
            baseDef = prog.Def(cfg, gm.Items);
            bonus = prog.Bonus(cfg, gm.Items);
            style = WeaponStyle.For(bonus.kind);
            comboStep = 0;
            if (motion != null) motion.weapon = bonus.kind;
            MaxMana = prog.MaxMana(cfg, gm.Items);
            ManaBonusPerSecond = bonus.manaPerSecond;
            Mana = Mathf.Min(Mana, MaxMana);
            float ratio = health.Max > 0 ? (float)health.Current / health.Max : 1f;
            health.Init(prog.MaxHP(cfg, gm.Items));
            int target = Mathf.Max(1, Mathf.RoundToInt(health.Max * ratio));
            if (health.Max - target > 0) health.Damage(health.Max - target);
        }

        /// <summary>
        /// Hào quang vẽ tay (Resources/FxArt/aura_*): bùng lên trước mặt nhân vật 1 nhịp, rồi (nếu có thời hạn)
        /// giữ một lớp mờ phía sau lưng nhân vật suốt thời gian buff.
        /// </summary>
        void PaintAura(string art, float duration, float heightMul = 1.45f, float lingerAlpha = 0.5f)
        {
            float h = cfg.playerHeight * heightMul;
            PaintFx.Play(art, FeetPos + new Vector3(0f, -0.15f, 0f), h, 0.9f, BehindBody, 0.06f).Follow(transform, new Vector3(0f, -0.1f, 0f))
                .Grow(new Vector2(0.55f, 0.5f), new Vector2(1.1f, 1.08f)).Fade(0.06f, 0.4f);
            if (duration > 0.6f && GameSettings.Effects > 0)      // Effects Minimal: bỏ lớp hào quang kéo dài
                KeepLinger(PaintFx.Play(art, FeetPos, h * 0.95f, duration, 7, 0.06f).Follow(transform, new Vector3(0f, -0.1f, 0f))
                    .Grow(0.9f, 1f).Fade(0.08f / duration, Mathf.Max(0.5f, 1f - 0.6f / duration)).Pulse(0.02f).Tint(new Color(1f, 1f, 1f, lingerAlpha * LingerDim)));
        }

        /// <summary>
        /// Hình vẽ tay đi theo nhân vật: bùng lên 1 nhịp (from -> to), nếu linger > 0 thì giữ một lớp mờ phía sau suốt thời gian buff.
        /// </summary>
        void BodyArt(string art, float heightMul, float pivotY, float yOff, float life, Vector2 from, Vector2 to, float linger = 0f, float lingerAlpha = 0.45f, int order = BehindBody)
        {
            float h = cfg.playerHeight * heightMul;
            Vector3 off = new Vector3(0f, yOff, 0f);
            PaintFx.Play(art, transform.position + off, h, life, order, pivotY).Follow(transform, off).Grow(from, to).Fade(0.06f, 0.5f);
            if (linger > 0.6f && GameSettings.Effects > 0)
                KeepLinger(PaintFx.Play(art, transform.position + off, h * 0.95f, linger, 7, pivotY).Follow(transform, off)
                    .Grow(0.92f, 1f).Fade(0.1f / linger, Mathf.Max(0.5f, 1f - 0.6f / linger)).Pulse(0.02f).Tint(new Color(1f, 1f, 1f, lingerAlpha * LingerDim)));
        }

        /// <summary>Lớp màng bám sát hình nhân vật (khiên, giáp, vòm thánh...) - xem FighterRig.Film.</summary>
        public void Film(Color c, float seconds) { if (rig != null && seconds > 0f) rig.Film(c, seconds); }

        // ---- hiệu ứng kéo dài trong thời gian buff (bớt rối mắt) ----
        // Lúc niệm phép vẫn bùng đầy đủ; trong lúc buff còn hiệu lực chỉ giữ MỘT lớp hình mờ (của buff mới nhất), độ đậm còn ~55%.
        // Thanh trạng thái trên HUD đã cho biết buff nào đang chạy nên không cần chồng nhiều lớp quanh người.
        const float LingerDim = 0.55f;
        // hình bùng lúc niệm buff/hồi máu vẽ SAU lưng nhân vật - nhân vật luôn đọc rõ,
        // hiệu ứng thành viền sáng quanh hình. Màng khiên (Film) vẫn có lớp phủ mỏng phía trước.
        const int BehindBody = 9;
        GameObject lingerFx;

        void KeepLinger(PaintFx fx)
        {
            if (fx == null) return;
            if (lingerFx != null) Destroy(lingerFx);
            lingerFx = fx.gameObject;
        }

        /// <summary>Hiệu ứng hình ảnh riêng của từng phép (mỗi phép một hình vẽ tay khác nhau, kể cả trong cùng một nhánh).</summary>
        public void PlaySpellEffect(SpellId id, float duration)
        {
            Color c = Spells.Get(id).SchoolColor;
            float fy = FeetPos.y - transform.position.y;          // chân nhân vật so với tâm transform
            switch (id)
            {
                // ---------- nhánh Hồi máu ----------
                case SpellId.Heal:            // thập tự xanh lá + lá xoáy
                    BodyArt("fx_healcross", 1.35f, 0.06f, fy - 0.1f, 1.0f, new Vector2(0.4f, 0.4f), new Vector2(1.05f, 1.08f));
                    break;
                case SpellId.Regeneration:    // dây leo xoắn mọc lên, giữ mờ suốt thời gian hồi
                    BodyArt("fx_vines", 1.5f, 0.04f, fy - 0.1f, 1.1f, new Vector2(0.55f, 0.15f), new Vector2(1f, 1.05f), duration, 0.35f);
                    break;
                case SpellId.Purify:          // lốc nước thanh tẩy
                    BodyArt("fx_purify", 1.45f, 0.05f, fy - 0.1f, 1.0f, new Vector2(0.5f, 0.3f), new Vector2(1.05f, 1.1f));
                    break;
                case SpellId.ManaBloom:       // hoa sen nở dưới chân
                    BodyArt("fx_lotus", 0.95f, 0.15f, fy - 0.1f, 1.1f, new Vector2(0.2f, 0.2f), new Vector2(1.1f, 1.05f));
                    PaintFx.Play("arcane", BodyPos, 1.4f, 0.6f, BehindBody).Follow(transform, BodyPos - transform.position).Grow(0.3f, 1f).Spin(150f).Fade(0.05f, 0.45f).Tint(new Color(0.6f, 1f, 0.95f, 0.8f));
                    break;
                case SpellId.LifeSiphon:      // vết rút máu chính do SpellController vẽ; ở người chơi: nhịp sáng đỏ-xanh nhỏ
                    BodyArt("fx_healcross", 0.8f, 0.5f, 1f, 0.6f, new Vector2(0.3f, 0.3f), new Vector2(0.9f, 0.9f));
                    break;
                case SpellId.Sanctuary:       // vòm thánh vàng úp quanh người
                    BodyArt("fx_dome", 1.35f, 0.08f, fy - 0.25f, 0.8f, new Vector2(0.3f, 0.1f), new Vector2(1.05f, 1f));
                    Film(new Color(1f, 0.82f, 0.35f, 1f), duration);
                    break;
                case SpellId.SoulLink:        // hai trái tim nối sợi sáng
                    BodyArt("fx_hearts", 0.9f, 0.5f, 2.1f, 1.2f, new Vector2(0.3f, 0.3f), new Vector2(1.05f, 1.05f));
                    PaintAura("aura_heal", duration, 1.3f, 0.25f);
                    break;
                case SpellId.Phoenix:         // đôi cánh phượng lửa dang sau lưng + cột sáng
                    BodyArt("fx_wings", 1.5f, 0.5f, 1.15f, 1.0f, new Vector2(0.3f, 0.6f), new Vector2(1.05f, 1.02f), 0f, 0.45f, BehindBody);      // 2.1 -> 1.5, không giữ cánh suốt buff
                    Film(new Color(1f, 0.55f, 0.18f, 1f), duration);
                    PaintFx.Play("holypillar", FeetPos + new Vector3(0f, -0.2f, 0f), 3.4f, 0.7f, BehindBody, 0.04f).Grow(new Vector2(0.3f, 1f), new Vector2(0.8f, 1f)).Fade(0.04f, 0.45f).Tint(new Color(1f, 1f, 1f, 0.55f));
                    break;
                // ---------- nhánh Cường hoá ----------
                case SpellId.AtkBuff:         // ấn kiếm lửa vụt lên trên đầu
                    BodyArt("fx_swordsigil", 1.2f, 0.5f, 1.4f, 0.9f, new Vector2(0.5f, 0.2f), new Vector2(0.9f, 1.15f));
                    PaintAura("aura_fire", duration, 1.35f, 0.3f);
                    break;
                case SpellId.IronSkin:        // vỏ giáp lục giác thép bao quanh
                    BodyArt("fx_ironshell", 1.35f, 0.08f, fy - 0.15f, 0.7f, new Vector2(1.3f, 1.3f), new Vector2(1f, 1f));
                    Film(new Color(0.72f, 0.82f, 0.95f, 1f), duration);
                    break;
                case SpellId.Haste:           // gió + lông vũ quét ngược ra sau
                    PaintAura("aura_wind", duration, 1.45f, 0.4f);
                    PaintFx.Play("fx_feathers", BodyPos, 1.4f, 0.55f, BehindBody).Flip(Facing).Move(new Vector3(-Facing * 6f, 0f, 0f)).Grow(0.7f, 1.2f).Fade(0.05f, 0.4f);
                    break;
                case SpellId.Barrier:         // khiên bong bóng
                    // khiên lục giác vẽ riêng (fx_barrier) thay aura_shield dùng chung; giữ mờ suốt thời gian khiên
                    BodyArt("fx_barrier", 1.3f, 0.5f, 1.0f, 0.6f, new Vector2(0.4f, 0.4f), new Vector2(1.05f, 1.05f), duration, 0.28f);
                    Film(new Color(0.35f, 0.7f, 1f, 1f), duration);
                    break;
                case SpellId.ManaSurge:       // tinh thể mana vỡ toả
                    BodyArt("fx_crystal", 1.2f, 0.5f, 1f, 0.7f, new Vector2(0.3f, 0.3f), new Vector2(1.3f, 1.3f));
                    PaintFx.Play("arcane", BodyPos, 1.7f, 0.7f, BehindBody).Follow(transform, BodyPos - transform.position).Grow(0.3f, 1.1f).Spin(-120f).Fade(0.05f, 0.45f);
                    break;
                case SpellId.BattleCry:       // sóng gầm lan rộng
                    PaintFx.Play("fx_roar", BodyPos + new Vector3(Facing * 1.2f, 0.1f, 0f), 1.6f, 0.5f, BehindBody).Flip(Facing).Follow(transform, BodyPos - transform.position + new Vector3(Facing * 1.3f, 0.1f, 0f)).Grow(0.3f, 1.35f).Fade(0.04f, 0.4f).Tint(new Color(1f, 1f, 1f, 0.8f));
                    PaintAura("aura_fire", duration, 1.4f, 0.3f);
                    break;
                case SpellId.Overdrive:       // cột sét đỏ + hào quang lửa lớn
                    BodyArt("fx_redbolt", 1.5f, 0.04f, fy - 0.1f, 0.8f, new Vector2(0.4f, 1f), new Vector2(1f, 1.05f));
                    PaintAura("aura_fire", duration, 1.4f, 0.4f);
                    break;
                case SpellId.BloodPact:       // vòng huyết ấn dưới chân, giọt máu bay lên
                    BodyArt("fx_bloodsigil", 1.2f, 0.3f, fy, 1.0f, new Vector2(0.3f, 0.3f), new Vector2(1.1f, 1.1f), duration, 0.3f);
                    break;
                case SpellId.CounterStance:   // hai lưỡi kiếm chéo loé sáng
                    BodyArt("fx_crossblades", 1.2f, 0.5f, 1.1f, 0.8f, new Vector2(1.5f, 1.5f), new Vector2(1f, 1f));
                    Film(new Color(1f, 0.9f, 0.55f, 1f), duration);
                    break;
                case SpellId.MistVeil:        // sương lam cuộn quanh người (sau lưng), giữ một lớp mờ suốt thời gian né
                    BodyArt("fx_mist", 1.25f, 0.5f, 1.0f, 0.8f, new Vector2(0.5f, 0.5f), new Vector2(1.15f, 1.05f), duration, 0.5f);
                    break;
                case SpellId.TwinShadow:      // bóng tím tách ra
                    PaintFx.Play("fx_shadow", BodyPos, cfg.playerHeight * 1.3f, 0.8f, BehindBody).Flip(-Facing).Follow(transform, BodyPos - transform.position).Grow(0.5f, 1.15f).Fade(0.06f, 0.5f);
                    break;
            }
            switch (id)
            {
                case SpellId.Heal:
                case SpellId.Regeneration:
                case SpellId.ManaBloom:
                    if (flash != null) flash.PlayColor(new Color(0.35f, 1f, 0.5f, 0.8f), 0.45f);
                    Vfx.Petals(transform.position, id == SpellId.ManaBloom ? 10 : 14, id == SpellId.ManaBloom ? new Color(1f, 0.6f, 0.85f, 0.95f) : new Color(0.7f, 1f, 0.75f, 0.95f), new Color(1f, 0.85f, 0.92f, 0.95f), 0.6f, cfg.playerHeight);
                    if (id == SpellId.Regeneration) atkAura.Show(new Color(0.4f, 1f, 0.5f, 0.3f), duration);
                    break;
                case SpellId.Purify:
                    if (flash != null) flash.PlayColor(new Color(0.5f, 0.9f, 1f, 0.8f), 0.45f);
                    Vfx.Burst(BodyPos, 10, new Color(0.6f, 0.9f, 1f, 1f), 3.5f, 0.45f, 0.11f);
                    break;
                case SpellId.LifeSiphon:
                case SpellId.SoulLink:
                    if (flash != null) flash.PlayColor(new Color(1f, 0.4f, 0.55f, 0.75f), 0.4f);
                    Vfx.Burst(BodyPos, 8, new Color(1f, 0.5f, 0.6f, 1f), 3f, 0.4f, 0.11f);
                    break;
                case SpellId.Sanctuary:
                    if (flash != null) flash.PlayColor(new Color(1f, 0.85f, 0.4f, 0.75f), 0.4f);
                    break;
                case SpellId.AtkBuff:
                case SpellId.BattleCry:
                case SpellId.Overdrive:
                case SpellId.BloodPact:
                    if (flash != null) flash.PlayColor(new Color(1f, 0.3f, 0.2f, 0.75f), 0.35f);
                    atkAura.Show(id == SpellId.BloodPact ? new Color(0.8f, 0.05f, 0.1f, 0.45f) : new Color(1f, 0.25f, 0.18f, 0.4f), duration);
                    Vfx.Burst(BodyPos, 9, id == SpellId.BloodPact ? new Color(0.85f, 0.08f, 0.12f, 1f) : new Color(1f, 0.4f, 0.25f, 1f), 3.5f, 0.45f, 0.14f);
                    break;
                case SpellId.IronSkin:
                case SpellId.Barrier:
                case SpellId.CounterStance:
                    if (flash != null) flash.PlayColor(id == SpellId.CounterStance ? new Color(1f, 0.85f, 0.4f, 0.75f) : new Color(0.3f, 0.6f, 1f, 0.75f), 0.35f);
                    Vfx.Burst(BodyPos, 9, new Color(0.45f, 0.75f, 1f, 1f), 3.2f, 0.4f, 0.12f);
                    break;
                case SpellId.Haste:
                case SpellId.ManaSurge:
                case SpellId.TwinShadow:
                    defAura.Show(id == SpellId.TwinShadow ? new Color(0.65f, 0.45f, 1f, 0.3f) : new Color(0.5f, 1f, 0.7f, 0.3f), duration);
                    Vfx.Burst(BodyPos, 10, id == SpellId.ManaSurge ? new Color(0.5f, 0.75f, 1f, 1f) : (id == SpellId.TwinShadow ? new Color(0.7f, 0.5f, 1f, 1f) : new Color(0.6f, 1f, 0.8f, 1f)), 4f, 0.5f, 0.12f);
                    break;
                case SpellId.Phoenix:
                    Vfx.Burst(BodyPos, 10, new Color(1f, 0.6f, 0.2f, 1f), 3.5f, 0.5f, 0.12f);
                    break;
                default:
                    if (flash != null) flash.PlayColor(new Color(c.r, c.g, c.b, 0.6f), 0.3f);
                    Vfx.Burst(BodyPos, 10, c, 3.5f, 0.4f, 0.12f);
                    break;
            }
        }

        void OnHealthDied(Health h)
        {
            inputEnabled = false;
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            isBlocking = false;
            PlayAnim("Death", true);
            StartCoroutine(DeathRoutine());
        }

        IEnumerator DeathRoutine()
        {
            yield return new WaitForSeconds(ClipSeconds);
            if (Died != null) Died(this);
        }

        // ---------- Điều khiển ----------
        // mọi phím đọc qua GameInput (bàn phím/chuột, hoặc nguồn thay thế như bot chơi thử)
        static bool KeyLeft { get { return GameInput.Left; } }
        static bool KeyRight { get { return GameInput.Right; } }
        static bool KeyDown { get { return GameInput.Down; } }
        static bool KeyAttack { get { return GameInput.AttackDown; } }
        static bool KeyBlock { get { return GameInput.Block; } }

        void Update()
        {
            if (Time.timeScale <= 0f || IsDead) return;
            TickRegen();
            grounded = CheckGrounded();
            float now = Time.time;

            // Nằm đất / đứng dậy: không điều khiển được
            if (now < getUpUntil)
            {
                isBlocking = false; crouching = false;
                float dvx = now < downUntil - cfg.knockdownSeconds * 0.5f ? downVx : 0f;
                rb.linearVelocity = new Vector2(dvx, rb.linearVelocity.y);
                if (now >= downUntil && currentAnim != "GetUp")
                {
                    currentAnim = "GetUp";
                    if (motion != null) motion.OnState("GetUp", true);
                    if (rig != null && rig.IsReady) rig.Play("GetUp", true, cfg.getUpSeconds);
                }
                wasGrounded = grounded;
                prevVy = rb.linearVelocity.y;
                return;
            }
            if (!inputEnabled) return;

            bool stunned = now < stunUntil;
            bool attacking = now < attackEndTime;
            if (!attacking) curMove = PlayerMove.None;

            float h = 0f;
            if (KeyRight) h += 1f;
            if (KeyLeft) h -= 1f;

            bool canAct = !stunned;

            // Đối mặt đối thủ khi đấu 1v1 (không quay giữa đòn)
            if (DuelMode && Opponent != null && !attacking && !stunned)
            {
                float d = Opponent.transform.position.x - transform.position.x;
                if (Mathf.Abs(d) > 0.05f) SetFacing(d > 0f ? 1 : -1);
            }
            bool fwd = h * Facing > 0.1f, back = h * Facing < -0.1f;

            // Ngồi: giữ S trên đất
            crouching = canAct && grounded && !attacking && KeyDown;

            // Đỡ: giữ chuột phải (đứng: chặn đòn cao/giữa; ngồi: chặn đòn thấp/giữa)
            bool wasBlocking = isBlocking;
            isBlocking = canAct && grounded && !attacking && KeyBlock;
            crouchBlock = isBlocking && crouching;
            if (isBlocking && !wasBlocking) blockStart = now;

            // Đánh: 1 nút, đòn đổi theo hướng bấm
            // bỏ nhảy -> bỏ luôn Air Slash (chỉ dùng được khi đang trên không); bị hất lên không thì chờ chạm đất mới đánh
            if (canAct && grounded && !isBlocking && KeyAttack && now >= nextAttackTime)
            {
                if (KeyDown) StartMove(PlayerMove.Sweep, now);
                else if (fwd && CanThrow()) StartMove(PlayerMove.Throw, now);
                else if (fwd) StartMove(PlayerMove.Thrust, now);
                else if (back) StartMove(PlayerMove.BackSlash, now);
                else
                {
                    if (now - lastAttackPress > cfg.attackComboResetSeconds) comboStep = 0;
                    if (comboStep >= style.comboLen - 1) { comboStep = 0; lastAttackPress = now; StartMove(PlayerMove.Finisher, now); }
                    else { StartAttack(now, comboStep % 2 == 0 ? 1 : 2); comboStep++; }
                }
                crouching = false;
            }
            attacking = now < attackEndTime;
            if (attacking && curMove != PlayerMove.None && !moveHitDone && now >= moveHitTime)
            {
                moveHitDone = true;
                DoMoveHit(0);
            }
            if (attacking && curMove != PlayerMove.None && moveHit2Time > 0f && now >= moveHit2Time)
            {
                moveHit2Time = 0f;
                DoMoveHit(1);
            }

            // Vận tốc ngang
            float vx = 0f;
            if (now < knockUntil) vx = knockVx;
            else if (stunned) vx = 0f;
            else if (attacking && now < stepUntil) vx = stepVx;
            else if (attacking && !grounded) vx = rb.linearVelocity.x;
            else if (attacking || isBlocking || crouching) vx = 0f;
            else
            {
                vx = h * cfg.playerMoveSpeed * MoveMult * (DuelMode && back ? 0.8f : 1f);
                if (h != 0f && !DuelMode) SetFacing(h > 0f ? 1 : -1);
                if (h != 0f && DuelMode && Opponent == null) SetFacing(h > 0f ? 1 : -1);
            }
            rb.linearVelocity = new Vector2(vx, rb.linearVelocity.y);

            if (grounded && !stunned && !isBlocking && Mathf.Abs(vx) > 0.1f)
            {
                runDustTimer -= Time.deltaTime;
                if (runDustTimer <= 0f)
                {
                    runDustTimer = 0.14f;
                    Vfx.DustTrail(FeetPos + new Vector3(-Facing * 0.25f, 0f, 0f), -(int)Mathf.Sign(vx));
                }
            }
            else runDustTimer = 0f;

            if (grounded && !wasGrounded)
            {
                if (prevVy < -3f) { Vfx.Dust(FeetPos, 8, 2.6f, 0.9f); Sfx.PlayVariedAt("land", transform.position, Mathf.Clamp01(-prevVy / 14f) * 0.6f); }
            }

            // Chọn animation
            string anim;
            if (stunned) anim = "Hit";
            else if (attacking) anim = curMove != PlayerMove.None ? curSpec.anim : (attackIndex == 2 ? "Attack2" : "Attack1");
            else if (crouching) anim = "Crouch";
            else if (isBlocking) anim = "Block";
            else if (now < castEndTime) anim = "Cast";
            else if (Mathf.Abs(vx) > 0.01f) anim = "Run";
            else anim = "Idle";
            PlayAnim(anim, false);
            if (animator != null && !attacking) animator.speed = 1f;

            wasGrounded = grounded;
            prevVy = rb.linearVelocity.y;
        }

        float AttackSpeedNow(float now)
        {
            return (IsHasted ? 1f / 0.75f : 1f) * (now < postKillEnd ? 1f + bonus.postKillSpeed : 1f) * (now < gemHasteEnd ? 1.3f : 1f)
                 * (now < dodgeHasteEnd ? 1f + bonus.dodgeHaste : 1f);      // Zephyr 4 món: sau khi né +25% tốc đánh 2s
        }

        WeaponStyle style = WeaponStyle.For(WeaponKind.Sword);
        float moveHit2Time, throwReadyAt;
        public WeaponStyle Style { get { return style; } }

        bool CanThrow()
        {
            if (!DuelMode || Opponent == null || Opponent.Dying || Opponent.IsBoss || Opponent.IsDown) return false;
            if (Time.time < throwReadyAt) return false;
            float dx = Mathf.Abs(Opponent.transform.position.x - transform.position.x);
            return dx < style.throwRange + Opponent.width * 0.3f && Opponent.transform.position.y - transform.position.y < 0.4f;
        }

        /// <summary>Bắt đầu một đòn theo hướng: tự hẹn giờ trúng đòn, có bước lao/lùi. Thông số đổi theo vũ khí (WeaponStyle).</summary>
        void StartMove(PlayerMove m, float now)
        {
            curMove = m;
            curSpec = MoveSpec.Of(m);
            switch (m)
            {
                case PlayerMove.Thrust: curSpec.stepX = style.thrustStep; curSpec.range *= style.thrustRange; break;
                case PlayerMove.Sweep: curSpec.range *= style.sweepRange; break;
                case PlayerMove.Throw: curSpec.dmg *= style.throwDmg; throwReadyAt = now + (style.throwRange > 2f ? 3f : 1.5f); break;
                case PlayerMove.Finisher: if (style.finisherKnockdown) { curSpec.knockdown = true; curSpec.knockback = 0f; } break;
            }
            float speed = AttackSpeedNow(now);
            float dur = Mathf.Clamp(curSpec.duration * style.moveDur * Mathf.Pow(Mathf.Max(0.3f, bonus.cooldownMult), 0.6f) / speed, 0.2f, 1.2f);
            attackEndTime = now + dur;
            swingStart = now; swingDur = dur;
            nextAttackTime = now + dur * 0.92f;
            moveHitTime = now + dur * curSpec.hitFrac;
            moveHit2Time = style.hits >= 2 && m != PlayerMove.Throw ? now + dur * Mathf.Min(0.9f, curSpec.hitFrac + 0.2f) : 0f;
            moveHitDone = false;
            float stepT = Mathf.Max(0.06f, dur * curSpec.hitFrac);
            stepUntil = curSpec.stepX != 0f ? now + stepT : 0f;
            stepVx = curSpec.stepX * Facing / stepT;
            if (curSpec.hop > 0f && grounded) rb.linearVelocity = new Vector2(rb.linearVelocity.x, curSpec.hop);
            if (m == PlayerMove.Finisher) attackIndex = 1;
            currentAnim = curSpec.anim;
            if (motion != null) motion.OnState(curSpec.anim, true);
            // báo cho rig đúng lúc trúng của đòn (vũ khí đánh 2 nhát có nhát thứ 2) để khung trúng hiện khớp từng nhát
            if (rig != null) rig.NextMove(0, curSpec.hitFrac, moveHit2Time > 0f ? Mathf.Min(0.9f, curSpec.hitFrac + 0.2f) : -1f);
            if (rig != null && rig.IsReady) rig.Play(curSpec.anim, true, dur);
            Sfx.Swing(bonus.kind, m == PlayerMove.Finisher || m == PlayerMove.Throw, 0.55f, transform.position);
            if (MoveUsed != null) MoveUsed(MoveName(m));
        }

        public static string MoveName(PlayerMove m)
        {
            switch (m)
            {
                case PlayerMove.Finisher: return "Finisher";
                case PlayerMove.Thrust: return "Lunge";
                case PlayerMove.BackSlash: return "Rising Retreat";
                case PlayerMove.Sweep: return "Low Sweep";
                case PlayerMove.Throw: return "Throw";
            }
            return "";
        }

        void DoMoveHit(int index)
        {
            if (curMove == PlayerMove.Throw) { DoThrow(); return; }
            // vũ khí đánh 2 nhát: nhát 1 mạnh hơn (dao găm giữ nguyên nhát đầu vì ATK dao đã thấp)
            float pass = style.hits >= 2 ? (index == 0 ? (bonus.kind == WeaponKind.Dagger ? 1f : 0.7f) : 0.6f) : 1f;
            if (index == 1)
            {
                HitPass(pass * curSpec.dmg, curSpec.range, curSpec.height, false, 0f, !grounded);
                return;
            }
            if (curMove == PlayerMove.Sweep)
                HitFx.Slash(FeetPos + new Vector3(Facing * 0.9f, 0.25f, 0f), Facing, -4f, 2.0f, 0.12f, new Color(0.7f, 0.95f, 1f, 0.9f), 0.18f);
            else if (curMove == PlayerMove.Thrust)
                HitFx.Slash(BodyPos + new Vector3(Facing * 1.1f, 0f, 0f), Facing, 0f, 2.2f, 0.1f, new Color(0.7f, 0.95f, 1f, 0.9f), 0.16f);
            HitPass(pass * curSpec.dmg, curSpec.range, curSpec.height, curSpec.knockdown, curSpec.knockback, !grounded);
        }

        void DoThrow()
        {
            EnemyController e = Opponent;
            if (e == null || e.Dying || e.IsBoss || e.IsDown || Mathf.Abs(e.transform.position.x - transform.position.x) > style.throwRange + 0.65f)
            {
                Sfx.PlayVariedAt("dodge", transform.position, 0.5f);
                return;
            }
            if (style.throwRange > 2f)   // xích quấn kéo lại trước khi quật
                Vfx.RingWave(e.transform.position + new Vector3(0f, e.height * 0.5f, 0f), new Color(0.75f, 0.8f, 0.85f, 1f), 0.3f, 1.3f, 0.25f);
            int dmg = Mathf.Max(1, Mathf.CeilToInt(CombatMath.Damage(Atk, e.Def) * curSpec.dmg));
            float landX = transform.position.x - Facing * 1.7f;      // 1.2 cũ: hai hình bóng (tóc, khăn) dính chồng lên nhau sau khi quật
            var cam = Camera.main;
            if (cam != null)
            {
                float lo = ArenaBounds.Left(cam) + 0.8f, hi = ArenaBounds.Right(cam) - 0.8f;
                landX = Mathf.Clamp(landX, lo, hi);
                // sát mép sân, phía sau không đủ chỗ: quật xuống phía trước mặt thay vì dồn đối thủ dính vào lưng
                if (Mathf.Abs(landX - transform.position.x) < 1.5f) landX = Mathf.Clamp(transform.position.x + Facing * 1.7f, lo, hi);
            }
            e.BeThrown(landX);
            e.TakeDamage(dmg, transform.position.x, true, false, AttackHeight.Mid, true);
            HitFx.Impact(e.transform.position + new Vector3(0f, e.height * 0.3f, 0f), -Facing, bonus.kind, false, true);
            Vfx.Dust(e.transform.position, 14, 3.5f, 1f);
            Sfx.PlayAt("hit_heavy", transform.position, 1f, 0.85f);
            if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.22f, 0.18f);
            GainMana(cfg.manaOnHitPct * 1.5f);
            hitStreak++;
            hitCounter++;
        }

        void GainMana(float pctOfMax)
        {
            if (MaxMana <= 0 || pctOfMax <= 0f) return;
            // Mana chỉ nạp khi đánh trúng / bị đánh / đỡ; giày và hiệu ứng bộ tăng lượng nhận
            AddMana(MaxMana * pctOfMax * PlayerProgress.ManaGainMult(ManaBonusPerSecond, bonus.manaRegenMult));
        }

        /// <summary>Bị quét chân / vật: nằm đất rồi đứng dậy (miễn sát thương trong lúc đó).</summary>
        public void Knockdown(float fromX)
        {
            if (IsDead || CcImmune || Time.time < getUpUntil) return;
            float now = Time.time;
            downUntil = now + cfg.knockdownSeconds;
            getUpUntil = downUntil + cfg.getUpSeconds;
            downVx = (transform.position.x >= fromX ? 1f : -1f) * 2.5f;
            attackEndTime = 0f; curMove = PlayerMove.None;
            isBlocking = false; crouching = false; stunUntil = 0f;
            currentAnim = "Knockdown";
            if (motion != null) motion.OnState("Knockdown", true);
            if (rig != null && rig.IsReady) rig.Play("Knockdown", true, 0.4f);
            Vfx.Dust(FeetPos, 12, 3f, 0.8f);
            Sfx.PlayAt("hit_heavy", transform.position, 0.7f, 0.8f);
        }

        /// <summary>Đặt lại trạng thái đầu hiệp (Duel).</summary>
        public void ResetForRound(float x, int facing, float manaRatio)
        {
            transform.position = new Vector3(x, transform.position.y, 0f);
            rb.linearVelocity = Vector2.zero;
            SetFacing(facing);
            attackEndTime = 0f; curMove = PlayerMove.None; comboStep = 0;
            stunUntil = 0f; knockUntil = 0f; downUntil = 0f; getUpUntil = 0f; iframeEnd = 0f;
            isBlocking = false; crouching = false;
            slowEnd = 0f; atkBuffEnd = 0f; ironSkinEnd = 0f; hasteEnd = 0f; shieldEnd = 0f; regenEnd = 0f; invulnEnd = 0f; counterUntil = 0f; linkEnd = 0f; twinUntil = 0f; mistEnd = 0f;
            if (rig != null) rig.GhostTrail(0f);
            shieldUsed = false;
            health.Init(health.Max);
            Mana = Mathf.Clamp(MaxMana * manaRatio, 0f, MaxMana);
            currentAnim = "";
            PlayAnim("Idle", true);
        }

        /// <summary>Phép chỉ dùng được khi còn sống, nhận input và không bị khựng.</summary>
        public bool CanCast { get { return !IsDead && inputEnabled && Time.time >= stunUntil; } }

        public void PlayCast()
        {
            castEndTime = Time.time + ClipSeconds;
            PlayAnim("Cast", true);
        }

        /// <summary>Dáng niệm theo loại phép - phép đánh / khống chế chĩa vũ khí tới, buff / hồi máu giơ vũ khí lên; màu theo hệ phép.</summary>
        public void PlayCast(SpellDef d)
        {
            if (rig != null && d != null) rig.NextCast(d.school == SpellSchool.Attack || d.school == SpellSchool.Control, d.SchoolColor, d.tier >= 5);
            PlayCast();
        }

        public void Heal(int amount) { health.Heal(amount); }

        public void AddAtkBuff(float pct, float seconds) { atkBuffPct = pct; atkBuffEnd = Time.time + seconds; }
        /// <summary>Buff ATK không ghi đè buff mạnh hơn đang có (dùng cho buff gia hạn liên tục như War Banner).</summary>
        public void AddAtkBuffAtLeast(float pct, float seconds)
        {
            if (Time.time < atkBuffEnd && atkBuffPct > pct) { atkBuffEnd = Mathf.Max(atkBuffEnd, Time.time + seconds); return; }
            atkBuffPct = pct; atkBuffEnd = Mathf.Max(Time.time < atkBuffEnd ? atkBuffEnd : 0f, Time.time + seconds);
        }
        public void AddIronSkin(float reduce, float seconds) { ironSkinMult = 1f - reduce; ironSkinEnd = Time.time + seconds; }
        public void AddHaste(float seconds) { hasteEnd = Time.time + seconds; }
        public void AddShield(float amount, float seconds) { shieldAmount = amount; shieldEnd = Time.time + seconds; }
        public void AddInvulnerable(float seconds) { invulnEnd = Time.time + seconds; }

        // ---- trạng thái cho các phép mới ----
        float counterUntil, linkEnd, linkPct;
        /// <summary>Phát ra khi thế phản đòn chặn được 1 đòn (kẻ đánh có thể null).</summary>
        public event Action<EnemyController> Countered;
        public void StartCounter(float seconds) { counterUntil = Time.time + seconds; }
        public bool CounterActive { get { return Time.time < counterUntil; } }
        /// <summary>Hút máu tạm thời từ đòn đánh thường (phép Soul Link).</summary>
        public void AddSoulLink(float pct, float seconds) { linkPct = pct; linkEnd = Time.time + seconds; }
        // Mist Veil: sương mù - mỗi đòn có "chance" bị né hoàn toàn, mỗi lần né hồi Mana
        float mistEnd, mistChance, mistMana;
        public void AddMist(float chance, float seconds, float manaPerEvade) { mistChance = chance; mistEnd = Time.time + seconds; mistMana = manaPerEvade; }
        public bool MistActive { get { return Time.time < mistEnd; } }

        // ---- phép tối thượng ----
        float mirrorEnd, mirrorPct, spellReviveEnd, spellReviveHeal;
        /// <summary>Gương phản chiếu: trả lại pct sát thương nhận vào cho kẻ đánh.</summary>
        public void AddMirror(float pct, float seconds) { mirrorPct = pct; mirrorEnd = Time.time + seconds; }
        /// <summary>Trong thời gian này, lần đầu bị hạ sẽ hồi sinh với healPct máu.</summary>
        public void AddSpellRevive(float healPct, float seconds) { spellReviveHeal = healPct; spellReviveEnd = Time.time + seconds; }
        public bool MirrorActive { get { return Time.time < mirrorEnd; } }

        // ---- nội tại vũ khí huyền thoại ----
        int thunderCount;
        bool guardianReady;
        readonly Dictionary<EnemyController, int> venomStacks = new Dictionary<EnemyController, int>();
        readonly Dictionary<EnemyController, float> venomUntil = new Dictionary<EnemyController, float>();

        /// <summary>Gọi khi đỡ được đòn hoặc đụng kiếm: nội tại Guardian sẵn sàng.</summary>
        void OnGuardTrigger()
        {
            if (bonus.trait != WeaponTrait.Guardian || guardianReady) return;
            guardianReady = true;
            atkAura.Show(new Color(1f, 0.85f, 0.35f, 0.45f), 2f);
        }

        /// <summary>Hiệu ứng nội tại vũ khí sau mỗi đòn trúng.</summary>
        void LegendaryOnHit(EnemyController e, int dmgOut)
        {
            if (e == null) return;
            Vector3 chest = e.transform.position + new Vector3(0f, e.height * 0.55f, 0f);
            switch (bonus.trait)
            {
                case WeaponTrait.Frostbite:
                    if (UnityEngine.Random.value < 0.25f)
                    {
                        e.ApplySlow(0.6f, 2f);
                        WeaponFx.Frost(chest);
                    }
                    break;
                case WeaponTrait.Thunderclap:
                    if (++thunderCount >= 5 && !e.Dying)
                    {
                        thunderCount = 0;
                        WeaponFx.Lightning(chest);
                        e.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(CombatMath.Damage(Atk, e.Def) * 0.8f)), float.NaN, true);
                    }
                    break;
                case WeaponTrait.Venom:
                {
                    int st;
                    float until;
                    if (!venomStacks.TryGetValue(e, out st) || !venomUntil.TryGetValue(e, out until) || Time.time > until) st = 0;
                    st = Mathf.Min(5, st + 1);
                    venomStacks[e] = st; venomUntil[e] = Time.time + 4f;
                    e.ApplyBleed(Mathf.Max(1, Mathf.RoundToInt(Atk * 0.06f * st)), 4f);
                    WeaponFx.Venom(chest, st);
                    break;
                }
                case WeaponTrait.Phantom:
                    if (UnityEngine.Random.value < 0.18f && !e.Dying) StartCoroutine(PhantomStrike(e, Mathf.Max(1, dmgOut / 2)));
                    break;
                case WeaponTrait.Arcane:
                    AddMana(3f);
                    break;
            }
        }

        System.Collections.IEnumerator PhantomStrike(EnemyController e, int dmg)
        {
            if (rig != null) rig.SpawnGhost(0.35f, 0.6f);
            yield return new WaitForSeconds(0.12f);
            if (e == null || e.Dying) yield break;
            Vector3 chest = e.transform.position + new Vector3(0f, e.height * 0.55f, 0f);
            WeaponFx.Phantom(chest, Facing);
            e.TakeDamage(dmg, transform.position.x, true);
        }

        /// <summary>Các buff / debuff đang có hiệu lực (HUD vẽ thành thẻ trạng thái).</summary>
        public void CollectStatus(System.Collections.Generic.List<StatusInfo> o)
        {
            float now = Time.time;
            if (now < stunUntil && !IsDead) o.Add(new StatusInfo("STUN", new Color(1f, 0.9f, 0.4f), stunUntil - now, true));
            if (now < slowEnd) o.Add(new StatusInfo("SLOW", new Color(0.6f, 0.8f, 1f), slowEnd - now, true));
            if (now < invulnEnd) o.Add(new StatusInfo("IMMUNE", new Color(1f, 1f, 1f), invulnEnd - now));
            if (now < counterUntil) o.Add(new StatusInfo("PARRY", new Color(1f, 0.85f, 0.3f), counterUntil - now));
            if (now < shieldEnd && shieldAmount > 0f) o.Add(new StatusInfo("SHIELD", new Color(0.5f, 0.8f, 1f), shieldEnd - now));
            if (now < atkBuffEnd) o.Add(new StatusInfo("ATK+", new Color(1f, 0.5f, 0.35f), atkBuffEnd - now));
            if (now < ironSkinEnd) o.Add(new StatusInfo("DEF+", new Color(0.55f, 0.75f, 1f), ironSkinEnd - now));
            if (now < hasteEnd || now < gemHasteEnd) o.Add(new StatusInfo("HASTE", new Color(0.55f, 1f, 0.7f), Mathf.Max(hasteEnd, gemHasteEnd) - now));
            if (now < regenEnd) o.Add(new StatusInfo("REGEN", new Color(0.5f, 1f, 0.5f), regenEnd - now));
            if (now < linkEnd) o.Add(new StatusInfo("DRAIN", new Color(1f, 0.45f, 0.6f), linkEnd - now));
            if (now < twinUntil) o.Add(new StatusInfo("TWIN", new Color(0.75f, 0.6f, 1f), twinUntil - now));
            if (now < mistEnd) o.Add(new StatusInfo("MIST", new Color(0.6f, 0.85f, 1f), mistEnd - now));
            if (now < postKillEnd && bonus.postKillSpeed > 0f) o.Add(new StatusInfo("SPEED", new Color(0.7f, 0.6f, 1f), postKillEnd - now));
            if (now < ccImmuneEnd) o.Add(new StatusInfo("STEADY", new Color(0.9f, 0.9f, 0.9f), ccImmuneEnd - now));
        }

        // Phép Twin Shadow: bóng song sinh lặp lại mỗi đòn vũ khí
        float twinUntil, twinPct;
        bool twinMana;
        public void StartTwin(float pct, float seconds, bool restoreMana)
        {
            twinPct = pct; twinUntil = Time.time + seconds; twinMana = restoreMana;
            if (rig != null) rig.GhostTrail(seconds);
        }

        IEnumerator TwinEcho(EnemyController e, int dealt, AttackHeight h)
        {
            yield return new WaitForSeconds(0.16f);
            if (e == null || e.Dying || e.IsHidden || IsDead) yield break;
            int dmg = Mathf.Max(1, Mathf.RoundToInt(dealt * twinPct));
            e.TakeDamage(dmg, transform.position.x, true, false, h, false);
            Vector3 hp = e.transform.position + new Vector3(-Facing * 0.15f, e.height * UnityEngine.Random.Range(0.4f, 0.7f), 0f);
            HitFx.Slash(hp, Facing, UnityEngine.Random.Range(-40f, 40f), 1.5f, 0.11f, new Color(0.7f, 0.5f, 1f, 0.95f), 0.14f);
            Vfx.Sparks(hp, 5, new Color(0.75f, 0.6f, 1f, 1f), 6f, Facing);
            Sfx.PlayVariedAt("hit", transform.position, 0.45f);
            if (twinMana) AddMana(2f);
        }
        float SoulLink { get { return Time.time < linkEnd ? linkPct : 0f; } }
        /// <summary>Dịch chuyển tức thời (phép Shadow Step / Thousand Cuts), giữ trong sàn đấu.</summary>
        public void Teleport(float x, int face)
        {
            var cam = Camera.main;
            if (cam != null) x = Mathf.Clamp(x, ArenaBounds.Left(cam) + 0.5f, ArenaBounds.Right(cam) - 0.5f);
            if (rig != null && Mathf.Abs(x - transform.position.x) > 0.8f) rig.SpawnGhost(0.35f, 0.55f);
            Vector3 p = transform.position; p.x = x; transform.position = p;
            if (rb != null) rb.position = p;
            if (face != 0) Facing = face;
        }
        public void StartRegen(float totalHeal, float seconds) { regenPerSec = totalHeal / Mathf.Max(0.1f, seconds); regenEnd = Time.time + seconds; regenAcc = 0f; }

        public void ApplySlow(float mult, float seconds)
        {
            if (CcImmune) return;
            slowMult = Mathf.Min(slowMult < 1f && Time.time < slowEnd ? slowMult : 1f, mult);
            slowEnd = Time.time + seconds;
        }

        /// <summary>Purify: xoá hiệu ứng xấu và miễn khống chế một lúc.</summary>
        public void Purify(float immuneSeconds)
        {
            slowEnd = 0f;
            ccImmuneEnd = Time.time + immuneSeconds;
            stunUntil = 0f;
        }

        void TickRegen()
        {
            if (Time.time >= regenEnd || IsDead) return;
            regenAcc += regenPerSec * Time.deltaTime;
            int whole = Mathf.FloorToInt(regenAcc);
            if (whole > 0) { health.Heal(whole); regenAcc -= whole; }
        }

        public void ApplyStunSeconds(float seconds)
        {
            if (CcImmune || IsDead) return;
            stunUntil = Mathf.Max(stunUntil, Time.time + seconds);
            attackEndTime = 0f;
            isBlocking = false;
            PlayAnim("Hit", true);
        }

        /// <summary>Gọi khi giết được một quái.</summary>
        public void NotifyKill()
        {
        }

        // ---- combo phép: hệ số sát thương cho phép vừa dùng (ComboSystem) ----
        float spellBoost = 1f, spellBoostEnd;
        bool spellIgnoreDef;
        public void SetSpellBoost(float mult, bool ignoreDef, float seconds) { spellBoost = mult; spellIgnoreDef = ignoreDef; spellBoostEnd = Time.time + seconds; }
        public bool AtkBuffActive { get { return Time.time < atkBuffEnd && atkBuffPct > 0f; } }

        public int SpellDamage(float coeff, int rank, int targetDef, bool eliteOrBoss = false)
        {
            if (Time.time < spellBoostEnd)
            {
                coeff *= spellBoost;
                if (spellIgnoreDef) targetDef = 0;
            }
            float raw = Mathf.Floor(Atk * coeff * Spells.RankEffect(rank) * bonus.spellDmgMult * (bonus.trait == WeaponTrait.Arcane ? 1.15f : 1f) * (eliteOrBoss ? 1f + bonus.eliteBossDmg : 1f));
            return CombatMath.Damage(raw, targetDef, 0.5f);      // phép xuyên 50% giáp, giảm theo tỉ lệ như đòn thường
        }

        public void AddMana(float amount) { Mana = Mathf.Min(MaxMana, Mana + amount); }

        /// <summary>Trừ Mana cho phép: áp giảm giá Sun 5 món, Training vô hạn Mana.</summary>
        public bool SpendSpellMana(float amount)
        {
            if (InfiniteMana) { AfterSpell(false); return true; }
            float cost = spellDiscountReady ? amount * 0.7f : amount;
            if (Mana < cost) return false;
            Mana -= cost;
            AfterSpell(spellDiscountReady);
            return true;
        }

        public float SpellCostNow(float amount) { return InfiniteMana ? 0f : (spellDiscountReady ? amount * 0.7f : amount); }

        void AfterSpell(bool usedDiscount)
        {
            spellDiscountReady = false;
            if (!bonus.sunBuff) return;
            sunAtkEnd = Time.time + 3f;
            if (!usedDiscount) spellDiscountReady = true;
        }

        void StartAttack(float now, int index)
        {
            curMove = PlayerMove.None;
            curSpec = MoveSpec.Of(index == 2 ? PlayerMove.Combo2 : PlayerMove.Combo1);
            attackIndex = index;
            nextIsAttack2 = index == 1;
            lastAttackPress = now;
            stepUntil = 0f;
            float speed = AttackSpeedNow(now);
            nextAttackTime = now + cfg.attackCooldown * bonus.cooldownMult / speed;
            float cd = cfg.attackCooldown * bonus.cooldownMult / speed;
            float dur = Mathf.Clamp(cd * 0.92f, 0.16f, 1.2f);
            attackEndTime = now + dur;
            swingStart = now; swingDur = dur;
            currentAnim = attackIndex == 2 ? "Attack2" : "Attack1";
            if (motion != null) motion.OnState(currentAnim, true);
            if (rig != null) rig.NextMove(comboStep);      // mỗi nhịp combo một đòn riêng
            if (rig != null) rig.PlayAttack(attackIndex, dur);
            Sfx.Swing(bonus.kind, false, 0.45f, transform.position);
        }

        void LateUpdate()
        {
            UpdateGuardFx();
            if (rig != null) { RigWeapon rw = RigDefs.FromKind(bonus.kind); if (rig.weapon != rw) rig.SetWeapon(rw); }
            var cam = Camera.main;
            if (cam == null) return;
            float half = cfg.playerWidth * 0.5f;
            float min = ArenaBounds.Left(cam) + half;
            float max = ArenaBounds.Right(cam) - half;
            Vector3 p = transform.position;
            float cx = Mathf.Clamp(p.x, min, max);
            if (!Mathf.Approximately(cx, p.x)) transform.position = new Vector3(cx, p.y, p.z);
        }

        bool CheckGrounded()
        {
            Vector2 center = (Vector2)transform.position + new Vector2(0f, -0.05f);
            Vector2 size = new Vector2(cfg.playerWidth * 0.9f, 0.2f);
            return Physics2D.OverlapBox(center, size, 0f, 1 << Layers.Ground) != null;
        }

        void SetFacing(int dir)
        {
            Facing = dir;
            if (motion != null) { motion.SetFacing(dir); return; }
            if (visual != null)
            {
                Vector3 s = visual.localScale;
                s.x = Mathf.Abs(s.x) * dir;
                visual.localScale = s;
            }
        }

        void PlayAnim(string state, bool restart)
        {
            if (rig != null && rig.IsReady)
            {
                if (!restart && state == currentAnim) return;
                currentAnim = state;
                if (motion != null) motion.OnState(state, restart);
                rig.Play(state, restart, state == "Death" || state == "Cast" ? ClipSeconds : (state == "Hit" ? 0.3f : -1f));
                return;
            }
            if (animator == null)
            {
                if (!warnedNoAnimator)
                {
                    warnedNoAnimator = true;
                    Debug.LogWarning("[ShadowWarrior] Player thiếu Animator. Chạy Shadow Warrior > Rebuild Project.");
                }
                return;
            }
            if (!restart && state == currentAnim) return;
            currentAnim = state;
            if (motion != null) motion.OnState(state, restart);
            animator.Play(state, 0, 0f);
        }

        /// <summary>Rig phát tín hiệu mỗi đòn trúng trong clip (0,1,2...).</summary>
        void OnRigHit(int i)
        {
            if (IsDead || !inputEnabled || Time.time >= attackEndTime + 0.05f || Time.time < stunUntil || !grounded) return;
            switch (bonus.kind)
            {
                case WeaponKind.Dagger: HitPass(i == 0 ? 1f : 0.6f); break;
                case WeaponKind.Gloves: HitPass(i < 2 ? 0.45f : 0.55f); break;
                default: HitPass(1f); break;
            }
        }

        readonly HashSet<EnemyController> seenBuf = new HashSet<EnemyController>();

        void HitPass(float passMult) { HitPass(passMult, 1f, AttackHeight.Mid, false, 0f, false); }

        void HitPass(float passMult, float rangeMult, AttackHeight height, bool knockdown, float knockback, bool air)
        {
            float range = cfg.playerAttackRange * bonus.rangeMult * rangeMult;
            bool both = style.bothSides;
            float boxH = height == AttackHeight.Low ? cfg.playerHeight * 0.55f : (bonus.kind == WeaponKind.Spear ? cfg.playerHeight * 0.7f : cfg.playerHeight);
            float cy = height == AttackHeight.Low ? boxH * 0.5f : cfg.playerHeight * 0.5f;
            if (air) { boxH = cfg.playerHeight * 1.3f; cy = 0f; }
            // gậy đánh cả 2 phía nhưng tầm phía trước phải đủ
            Vector2 center = (Vector2)transform.position + new Vector2(both ? Facing * range * 0.15f : Facing * range * 0.5f, cy);
            Vector2 boxSize = new Vector2(both ? range * 1.7f : range, boxH);
            Collider2D[] hits = Physics2D.OverlapBoxAll(center, boxSize, 0f, 1 << Layers.Enemy);
            var seen = seenBuf;
            seen.Clear();
            bool anyHit = false;
            // xích liềm: vẽ sợi xích căng ra tới hết tầm + đầu liềm ở cuối
            if (style.closeRange > 0f && curMove != PlayerMove.Throw)
            {
                float cyFx = height == AttackHeight.Low ? 0.3f : (air ? cfg.playerHeight * 0.3f : cfg.playerHeight * 0.6f);
                Vector3 mid = transform.position + new Vector3(Facing * range * 0.5f, cyFx, 0f);
                HitFx.Slash(mid, Facing, 0f, range, 0.045f, new Color(0.85f, 0.9f, 0.95f, 0.9f), 0.16f);
                SwingArc.Spawn(transform.position + new Vector3(Facing * (range - 0.55f), cyFx, 0f), Facing, 0.6f, 80f, -80f, new Color(0.8f, 0.95f, 1f, 1f), 0.16f);
            }
            for (int i = 0; i < hits.Length; i++)
            {
                EnemyController e = hits[i].GetComponentInParent<EnemyController>();
                if (e == null || !seen.Add(e) || e.IsHidden || e.OffScreen || e.Dying || e.IsDown) continue;
                // né / đỡ của đối thủ
                if (height == AttackHeight.High && e.IsCrouching)
                {
                    FloatingText.Spawn(e.transform.position + new Vector3(0f, e.height * 0.7f, 0f), "Dodge", new Color(0.8f, 0.9f, 1f, 1f), false);
                    continue;
                }
                if (e.TryBlock(transform.position.x, height))
                {
                    int chip = Mathf.Max(1, Mathf.RoundToInt(CombatMath.Damage(Atk, e.Def) * passMult * style.dmgScale * (style.guardBreak ? 0.4f : 0.2f)));
                    e.TakeDamage(chip, transform.position.x, true, false, height, false);
                    if (style.guardBreak && !e.IsBoss && !e.Dying)
                    {
                        e.BlockHeld = false; e.CrouchHeld = false;
                        e.Stun(0.45f);
                        FloatingText.Spawn(e.transform.position + new Vector3(0f, e.height * 0.8f, 0f), "Guard Break", new Color(1f, 0.75f, 0.3f, 1f), true);
                        if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.12f, 0.1f);
                    }
                    Vfx.Sparks(e.transform.position + new Vector3(-Facing * 0.4f, e.height * (height == AttackHeight.Low ? 0.25f : 0.6f), 0f), 8, new Color(1f, 0.9f, 0.55f, 1f), 7f, -Facing);
                    Sfx.PlayVariedAt("block", transform.position, 0.8f);
                    GainMana(cfg.manaOnBlockPct);
                    HitFx.HitStop(0.03f);
                    continue;
                }
                anyHit = true;
                float mult = passMult * style.dmgScale;
                // vũ khí tầm xa: đối thủ áp sát thì đầu liềm không kịp văng đủ lực
                if (style.closeRange > 0f && Mathf.Abs(e.transform.position.x - transform.position.x) - e.width * 0.5f < style.closeRange) mult *= style.closeDmg;
                bool weak = e.InRecovery;
                if (weak) mult *= 1.2f;
                if (bonus.postBlockBonus > 0f && Time.time < postBlockEnd) { mult *= 1f + bonus.postBlockBonus; postBlockEnd = 0f; }
                if (bonus.eliteBossDmg > 0f && (e.IsElite || e.IsBoss)) mult *= 1f + bonus.eliteBossDmg;
                hitStreak++;
                if (bonus.sixthHit && hitStreak % 6 == 0)
                {
                    mult *= 1.4f;
                    Vfx.RingWave(e.transform.position + new Vector3(0f, e.height * 0.6f, 0f), new Color(0.7f, 0.5f, 1f, 1f), 0.3f, 1.3f, 0.25f);
                }
                if (bonus.trait == WeaponTrait.ExecuteBonus && e.HpRatio < 0.3f) mult *= 1.25f;
                if (bonus.trait == WeaponTrait.Frostbite && e.MoveMult < 0.95f) mult *= 1.15f;
                if (bonus.trait == WeaponTrait.Berserk) mult *= 1f + Mathf.Min(0.4f, (1f - health.Current / (float)Mathf.Max(1, health.Max)) * 0.5f);
                if (guardianReady)
                {
                    guardianReady = false; mult *= 1.35f;
                    health.Heal(Mathf.Max(1, Mathf.RoundToInt(health.Max * 0.03f)));
                    WeaponFx.Guardian(e.transform.position + new Vector3(0f, e.height * 0.6f, 0f));
                }
                if (bonus.trait == WeaponTrait.Momentum) mult *= 1f + 0.05f * Mathf.Min(6, hitStreak - 1);      // mỗi đòn liên tiếp +5%, tối đa +30%
                if (bonus.trait == WeaponTrait.Opener && e.HpRatio > 0.7f) mult *= 1.35f;                       // mở màn: đối thủ còn trên 70% máu
                if (bonus.executePct > 0f && e.HpRatio < 0.3f) mult *= 1f + bonus.executePct;
                if (diamondReady)
                {
                    diamondReady = false; mult *= 2.5f;
                    Vfx.RingWave(e.transform.position + new Vector3(0f, e.height * 0.6f, 0f), new Color(0.65f, 0.95f, 1f, 1f), 0.3f, 1.5f, 0.3f);
                }
                if (bonus.dodgeCounter > 0f && Time.time < dodgeStrikeEnd) { mult *= 1f + bonus.dodgeCounter; dodgeStrikeEnd = 0f; }     // Zephyr 3 món
                bool wasCrit = Roll(bonus.crit) || (bonus.sureCritEvery > 0 && hitStreak % bonus.sureCritEvery == 0);              // Wraith 5 món
                if (wasCrit)
                {
                    mult *= bonus.critMult > 0f ? bonus.critMult : 2f;
                    if (bonus.critMana > 0f) AddMana(bonus.critMana);                                                               // Wraith 4 món
                    if (bonus.critHealPct > 0f) health.Heal(Mathf.Max(1, Mathf.RoundToInt(health.Max * bonus.critHealPct)));
                    Vfx.RingWave(e.transform.position + new Vector3(0f, e.height * 0.6f, 0f), new Color(1f, 0.7f, 0.15f, 1f), 0.25f, 1.1f, 0.2f);
                }
                int dmgOut = Mathf.Max(1, Mathf.CeilToInt(CombatMath.Damage(Atk, e.Def) * mult));
                e.TakeDamage(dmgOut, transform.position.x, false, wasCrit, height, knockdown);
                float hy = height == AttackHeight.Low ? 0.25f : (height == AttackHeight.High ? 0.75f : 0.55f);
                HitFx.Impact(e.transform.position + new Vector3(-Facing * 0.2f, e.height * hy + UnityEngine.Random.Range(-0.15f, 0.15f), 0f), Facing, bonus.kind, wasCrit, weak || knockdown);
                if (knockback > 0f && !e.Dying) e.Knockback(transform.position.x, knockback);
                if (Time.time < twinUntil && !e.Dying) StartCoroutine(TwinEcho(e, dmgOut, height));
                switch (bonus.kind)
                {
                    case WeaponKind.Greatsword:
                        if (!e.IsBoss) e.Stagger(0.35f);
                        break;
                    case WeaponKind.Kusarigama:
                        if (curMove == PlayerMove.Finisher) PullToward(e);       // chỉ đòn kết mới giật đối thủ lại
                        else if (!e.IsBoss && !e.Dying && knockback <= 0f) e.Knockback(transform.position.x, 0.5f);   // đòn thường hất nhẹ ra để giữ khoảng cách
                        break;
                }
                Sfx.Hit(bonus.kind, weak || knockdown || style.guardBreak, wasCrit, 0.9f, e.transform.position);
                if (weak) Vfx.RingWave(e.transform.position + new Vector3(0f, e.height * 0.6f, 0f), new Color(1f, 0.85f, 0.3f, 1f), 0.3f, 1.2f, 0.25f);
                float ls = bonus.lifesteal + (LowHp ? bonus.lowHpLifesteal : 0f) + SoulLink;
                if (ls > 0f) health.Heal(Mathf.Max(1, Mathf.RoundToInt(dmgOut * ls * Balance.HealFromDamage)));
                hitCounter++;
                GemOnHit(e);
                LegendaryOnHit(e, dmgOut);
                if (bonus.tenHitHeal > 0f && hitCounter % 10 == 0)
                {
                    health.Heal(Mathf.Max(1, Mathf.RoundToInt(health.Max * bonus.tenHitHeal)));
                    Vfx.Petals(transform.position, 10, new Color(1f, 0.5f, 0.55f, 0.95f), new Color(1f, 0.8f, 0.85f, 0.95f), 0.5f, cfg.playerHeight);
                }
                switch (bonus.trait)
                {
                    case WeaponTrait.Stun10: if (UnityEngine.Random.value < 0.10f) e.ApplyStun(0.5f); break;
                    case WeaponTrait.Bleed: e.ApplyBleed(Mathf.Max(1, Mathf.RoundToInt(Atk * 0.2f)), 3f); break;
                    case WeaponTrait.RangeMana: Mana = Mathf.Min(MaxMana, Mana + 2f); break;
                    case WeaponTrait.LifestealStun: if (UnityEngine.Random.value < 0.08f) e.ApplyStun(0.5f); break;
                }
            }
            if (anyHit) GainMana(cfg.manaOnHitPct);
            // Crimson 3 món: đòn kết combo trúng đích hồi máu
            if (anyHit && curMove == PlayerMove.Finisher && bonus.finisherHealPct > 0f)
            {
                int heal = Mathf.Max(1, Mathf.RoundToInt(health.Max * bonus.finisherHealPct));
                health.Heal(heal);
                FloatingText.Spawn(BodyPos + Vector3.up * 0.8f, "+" + heal, new Color(0.45f, 1f, 0.5f, 1f), false);
            }
            HomingOrb.HitAll(center, boxSize);
        }

        static bool Roll(float p) { return p > 0f && UnityEngine.Random.value < p; }

        void GemOnHit(EnemyController e)
        {
            if (bonus.diamondN > 0 && ++gemHits >= bonus.diamondN) { gemHits = 0; diamondReady = true; }
            if (bonus.manaOnHit > 0f) AddMana(bonus.manaOnHit);
            if (Roll(bonus.bleedChance)) e.ApplyBleed(Mathf.Max(1, Mathf.RoundToInt(Atk * 0.25f)), 3f);
            if (Roll(bonus.slowChance)) e.ApplySlow(0.7f, 2f);
            if (Roll(bonus.stunChance)) e.ApplyStun(0.5f);
            if (Roll(bonus.hasteChance)) gemHasteEnd = Time.time + 3f;
            if (Roll(bonus.weakenChance)) e.WeakenUntil = Time.time + 4f;
            if (Roll(bonus.bombChance)) StartCoroutine(Bomb(e.transform.position + new Vector3(0f, e.height * 0.4f, 0f)));
        }

        IEnumerator Bomb(Vector3 pos)
        {
            Vfx.Burst(pos, 8, new Color(0.3f, 1f, 0.7f, 1f), 3f, 0.4f, 0.1f);
            yield return new WaitForSeconds(2f);
            Vfx.RingWave(pos, new Color(0.3f, 1f, 0.7f, 0.9f), 0.35f, 3.2f, 0.4f);
            Sfx.PlayAt("hit_heavy", transform.position, 0.7f);
            Collider2D[] hits = Physics2D.OverlapCircleAll(pos, 1.5f, 1 << Layers.Enemy);
            var seen = new HashSet<EnemyController>();
            for (int i = 0; i < hits.Length; i++)
            {
                EnemyController e = hits[i].GetComponentInParent<EnemyController>();
                if (e == null || !seen.Add(e) || e.IsHidden) continue;
                e.TakeDamage(Mathf.Max(1, Mathf.CeilToInt(CombatMath.Damage(Atk, e.Def) * 1.5f)), pos.x, true);
            }
        }

        /// <summary>Kusarigama: xích kéo kẻ địch lại gần (boss chỉ bị kéo nhẹ).</summary>
        void PullToward(EnemyController e)
        {
            float dx = transform.position.x - e.transform.position.x;
            float dist = Mathf.Abs(dx);
            float pull = Mathf.Min(Mathf.Max(0f, dist - 1.0f), e.IsBoss ? 0.3f : 1.6f);
            if (pull <= 0f) return;
            e.transform.position += new Vector3(Mathf.Sign(dx) * pull, 0f, 0f);
            Vfx.RingWave(e.transform.position + new Vector3(0f, e.height * 0.5f, 0f), new Color(0.75f, 0.8f, 0.85f, 1f), 0.25f, 1.0f, 0.2f);
        }

        float swingStart, swingDur, lastClash;
        /// <summary>Lần đụng kiếm gần nhất (HUD / thống kê).</summary>
        public static event System.Action<Vector3> Clashed;

        /// <summary>
        /// Đụng kiếm: nếu Player đang ở giữa đòn chém (30% - 75% thời lượng, tức là lưỡi kiếm đang vung tới) và kẻ đánh đứng trước mặt,
        /// trong tầm vũ khí -> hai lưỡi chạm nhau: cả hai bật lùi, toé lửa, khựng hình. Không áp dụng cho đòn không đỡ được, đòn vật, boss dùng chiêu.
        /// </summary>
        bool TryClash(EnemyController attacker, float attackerX, bool unblockable)
        {
            if (attacker == null || unblockable || !grounded || attackEndTime <= Time.time || swingDur <= 0f) return false;
            if (curMove == PlayerMove.Throw || Time.time - lastClash < 0.6f) return false;
            float u = (Time.time - swingStart) / swingDur;
            if (u < 0.3f || u > 0.75f) return false;
            float dx = attackerX - transform.position.x;
            if (dx * Facing <= 0f) return false;
            if (Mathf.Abs(dx) > cfg.playerAttackRange * bonus.rangeMult * 1.15f + attacker.width * 0.5f) return false;
            lastClash = Time.time;
            Vector3 p = new Vector3((transform.position.x + attackerX) * 0.5f, transform.position.y + cfg.playerHeight * 0.6f, 0f);
            Vfx.Sparks(p, 18, new Color(1f, 0.92f, 0.55f, 1f), 10f, -Facing);
            Vfx.Sparks(p, 18, new Color(1f, 0.92f, 0.55f, 1f), 10f, Facing);
            HitFx.Flash(p, 1.8f, Color.white, 0.1f);
            Vfx.RingWave(p, new Color(1f, 0.95f, 0.75f, 1f), 0.3f, 2.2f, 0.25f);
            HitFx.HitStop(0.09f);
            if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.15f, 0.12f);
            Sfx.PlayAt("block", transform.position, 1f, 1.15f);
            Sfx.PlayAt("perfect", transform.position, 0.55f, 0.8f);
            FloatingText.Spawn(p + Vector3.up * 0.5f, "Clash!", new Color(1f, 0.9f, 0.5f, 1f), true);
            knockVx = (transform.position.x >= attackerX ? 1f : -1f) * 0.6f / 0.12f; knockUntil = Time.time + 0.12f;
            if (!attacker.Dying) attacker.Knockback(transform.position.x, attacker.IsBoss ? 0.25f : 0.6f);
            attackEndTime = Time.time; nextAttackTime = Time.time + 0.12f;
            GainMana(cfg.manaOnBlockPct);
            OnGuardTrigger();
            if (Clashed != null) Clashed(p);
            return true;
        }

        /// <summary>Điểm vào duy nhất khi Player bị đánh.</summary>
        public HitResult TakeHit(int attackerAtk, float attackerX, EnemyController attacker = null, float dmgMult = 1f)
        {
            return TakeHit(attackerAtk, attackerX, attacker, dmgMult, AttackHeight.Mid, false);
        }

        public HitResult TakeHit(int attackerAtk, float attackerX, EnemyController attacker, float dmgMult, AttackHeight height, bool knockdown, bool unblockable = false)
        {
            if (IsDead) return HitResult.Ignored;
            if (Invincible || Time.time < invulnEnd || Time.time < iframeEnd) return HitResult.Ignored;     // Training / Phoenix / hồi sinh
            if (Time.time < getUpUntil) return HitResult.Ignored;                                        // đang nằm đất / đứng dậy

            // Thế phản đòn (phép Counter Stance): chặn trọn đòn kế tiếp rồi đánh trả
            if (Time.time < counterUntil)
            {
                counterUntil = 0f;
                FloatingText.Spawn(BodyPos + Vector3.up * 0.6f, "Counter!", new Color(1f, 0.85f, 0.3f, 1f), true);
                Sfx.PlayAt("block", transform.position, 1f, 0.8f);
                Vfx.Sparks(BodyPos + new Vector3(Facing * 0.4f, 0.3f, 0f), 14, new Color(1f, 0.85f, 0.3f, 1f), 8f, Facing);
                if (Countered != null) Countered(attacker);
                return HitResult.Blocked;
            }

            // Đụng kiếm (Clash): hai đòn chém trúng cùng lúc thì bật nhau ra, không ai mất máu
            if (TryClash(attacker, attackerX, unblockable)) return HitResult.Blocked;

            // Mist Veil: né trong sương (không áp dụng khi đang bị choáng)
            if (Time.time < mistEnd && Time.time >= stunUntil && UnityEngine.Random.value < mistChance)
            {
                FloatingText.Spawn(BodyPos + Vector3.up * 0.6f, "Evade", new Color(0.6f, 0.9f, 1f, 1f), false);
                Sfx.PlayVariedAt("dodge", transform.position, 0.55f);
                if (mistMana > 0f) AddMana(mistMana);
                if (rig != null) rig.SpawnGhost(0.3f, 0.45f);
                OnDodge(attacker);
                return HitResult.Ignored;
            }

            // Ngồi né đòn cao
            if (height == AttackHeight.High && crouching && grounded)
            {
                FloatingText.Spawn(BodyPos + Vector3.up * 0.6f, "Dodge", new Color(0.7f, 0.95f, 1f, 1f), false);
                Sfx.PlayVariedAt("dodge", transform.position, 0.5f);
                OnDodge(attacker);
                return HitResult.Ignored;
            }

            // Bộ Zephyr: tỉ lệ né mọi đòn (trừ đòn không đỡ được, đang choáng)
            if (!unblockable && Time.time >= stunUntil && Roll(bonus.evadeChance))
            {
                FloatingText.Spawn(BodyPos + Vector3.up * 0.6f, "Evade", new Color(0.65f, 1f, 0.85f, 1f), false);
                Sfx.PlayVariedAt("dodge", transform.position, 0.55f);
                if (rig != null) rig.SpawnGhost(0.3f, 0.45f);
                OnDodge(attacker);
                return HitResult.Ignored;
            }

            // thang số mới - máu người chơi ~x2 nên đòn quái x2 (nhân sau công thức giáp để DEF giữ nguyên giá trị)
            int dmg = Mathf.Max(1, Mathf.RoundToInt(CombatMath.Damage(attackerAtk, Def) * dmgMult * Balance.EnemyDamageScale));
            if (Time.time < ironSkinEnd) dmg = Mathf.Max(1, Mathf.RoundToInt(dmg * ironSkinMult));
            bool fromFront = (attackerX - transform.position.x) * Facing >= 0f;

            // Ngọc giáp: chỉ kích hoạt khi bị đánh
            if (Roll(bonus.blockChance))
            {
                Vfx.RingWave(transform.position + new Vector3(0f, cfg.playerHeight * 0.55f, 0f), new Color(0.95f, 0.95f, 1f, 1f), 0.3f, 1.5f, 0.3f);
                Sfx.PlayVariedAt("block", transform.position, 0.9f);
                return HitResult.Blocked;
            }
            if (Roll(bonus.shieldChance)) { gemReduceEnd = Time.time + 4f; Film(new Color(1f, 0.65f, 0.3f, 1f), 4f); }
            if (Time.time < gemReduceEnd) dmg = Mathf.Max(1, dmg / 2);
            if (Roll(bonus.regenChance)) { StartRegen(health.Max * 0.12f, 4f); atkAura.Show(new Color(0.6f, 1f, 0.4f, 0.4f), 4f); }
            if (attacker != null && Time.time < mirrorEnd && !attacker.Dying)
            {
                attacker.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(dmg * mirrorPct / Balance.EnemyDamageScale)), transform.position.x, true);
                WeaponFx.Mirror(transform.position + new Vector3(Facing * 0.5f, cfg.playerHeight * 0.55f, 0f), Facing);
            }
            if (attacker != null && Roll(bonus.reflectChance))
            {
                attacker.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(dmg * 0.6f / Balance.EnemyDamageScale)), transform.position.x, true);
                Vfx.Sparks(transform.position + new Vector3(Facing * 0.5f, cfg.playerHeight * 0.55f, 0f), 6, new Color(0.7f, 0.4f, 1f, 1f), 6f, Facing);
            }
            // bộ Thornguard 2 món: phản 15% sát thương nhận (kể cả khi đỡ, tính trên sát thương trước khi giảm)
            if (attacker != null && bonus.thornsPct > 0f && !attacker.Dying)
            {
                attacker.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(dmg * bonus.thornsPct / Balance.EnemyDamageScale)), transform.position.x, true);
                Vfx.Sparks(transform.position + new Vector3(Facing * 0.5f, cfg.playerHeight * 0.55f, 0f), 5, new Color(0.75f, 0.95f, 0.5f, 1f), 5f, Facing);
            }

            // Đỡ đứng chặn đòn cao/giữa; đỡ ngồi chặn đòn thấp/giữa
            bool blockOk = !unblockable && isBlocking && fromFront && (height != AttackHeight.Low || crouchBlock) && (height != AttackHeight.High || !crouchBlock);
            if (blockOk)
            {
                GainMana(cfg.manaOnBlockPct);
                if (bonus.postKillSpeed > 0f) postKillEnd = Time.time + 3f;     // Nightfall 4 món: đỡ được đòn -> +tốc đánh 3s
                // Thornguard 3 món: đỡ được đòn thì đánh trả ngay 50% ATK
                if (bonus.blockRetaliate > 0f && attacker != null && !attacker.Dying)
                {
                    attacker.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(Atk * bonus.blockRetaliate)), transform.position.x, true);
                    Vfx.Sparks(attacker.transform.position + new Vector3(-Facing * 0.3f, attacker.height * 0.5f, 0f), 8, new Color(0.75f, 0.95f, 0.5f, 1f), 7f, Facing);
                }
                if (Time.time - blockStart <= bonus.perfectWindow && attacker != null && attacker.type != EnemyType.Boss)
                {
                    if (bonus.perfectHeal > 0f) health.Heal(Mathf.Max(1, Mathf.RoundToInt(health.Max * bonus.perfectHeal)));     // Thornguard 4 món
                    postBlockEnd = Time.time + 2f; OnGuardTrigger();
                    Sfx.PlayAt("perfect", transform.position, 0.9f);
                    Vfx.RingWave(transform.position + new Vector3(Facing * 0.6f, cfg.playerHeight * 0.55f, 0f), new Color(1f, 0.95f, 0.6f, 1f), 0.3f, 1.4f, 0.3f);
                    attacker.Stagger(0.5f);
                    return HitResult.Blocked;
                }
                Sfx.PlayVariedAt("block", transform.position, 0.9f);
                dmg = Mathf.Max(1, Mathf.FloorToInt(dmg * bonus.blockTakes + 0.5f));
                postBlockEnd = Time.time + 2f; OnGuardTrigger();
                Absorb(ref dmg);
                if (TryRevive(dmg)) return HitResult.Blocked;
                health.Damage(dmg);
                CheckLowHpShield();
                Vector3 gp = transform.position + new Vector3(Facing * 0.55f, cfg.playerHeight * (crouchBlock ? 0.35f : 0.55f), 0f);
                Vfx.Sparks(gp, 8, new Color(1f, 0.9f, 0.55f, 1f), 7f, Facing);
                HitFx.Flash(gp, 0.6f, new Color(0.8f, 0.95f, 1f, 1f), 0.1f);
                HitFx.Slash(gp, Facing, 90f, 1.2f, 0.1f, new Color(0.75f, 0.92f, 1f, 0.9f), 0.12f);
                if (motion != null) motion.Punch(new Vector2(0.06f, -0.05f));
                knockVx = -Facing * 0.22f / 0.1f; knockUntil = Time.time + 0.1f;      // bị đẩy lùi nhẹ
                HitFx.HitStop(0.03f);
                return HitResult.Blocked;                  // không khựng
            }

            Absorb(ref dmg);
            hitStreak = 0;
            comboStep = 0;
            GainMana(cfg.manaOnHurtPct);
            if (TryRevive(dmg)) return HitResult.Damaged;
            health.Damage(dmg);
            CheckLowHpShield();
            iframeEnd = Time.time + (DuelMode ? 0.22f : cfg.playerHitIFrames);
            if (!IsDead && knockdown && !CcImmune)
            {
                FloatingText.Spawn(BodyPos + Vector3.up * 0.8f, dmg.ToString(), new Color(1f, 0.35f, 0.3f, 1f), false);
                Sfx.PlayVariedAt("hurt", transform.position, 0.9f);
                Sfx.PlayAt("hit_heavy", transform.position, 0.75f, 0.9f);          // bị hạ gục: va mạnh
                HitFx.Hurt(BodyPos, -Facing);
                if (flash != null) flash.Play(cfg.flashSeconds);
                if (CameraShake.Instance != null) CameraShake.Instance.Shake(cfg.shakeSeconds * 1.5f, cfg.shakeMagnitude * 1.3f);
                Knockdown(attackerX);
                return HitResult.Damaged;
            }
            knockVx = (transform.position.x >= attackerX ? 1f : -1f) * cfg.playerKnockDistance / 0.12f;
            knockUntil = Time.time + 0.12f;
            FloatingText.Spawn(BodyPos + Vector3.up * 0.8f, dmg.ToString(), new Color(1f, 0.35f, 0.3f, 1f), false);
            Sfx.PlayVariedAt("hurt", transform.position, 0.9f);
            Sfx.PlayVariedAt("hit_taken", transform.position, 0.75f);              // tiếng va của đòn trúng người
            HitFx.Hurt(BodyPos, -Facing);
            if (flash != null) flash.Play(cfg.flashSeconds);
            if (CameraShake.Instance != null) CameraShake.Instance.Shake(cfg.shakeSeconds, cfg.shakeMagnitude);
            if (!IsDead && cfg.playerCanBeStunned && !CcImmune && dmg > 0)
            {
                stunUntil = Time.time + cfg.hitStunSeconds;
                attackEndTime = 0f;
                isBlocking = false;
                PlayAnim("Hit", true);
            }
            return HitResult.Damaged;
        }

        void Absorb(ref int dmg)
        {
            if (Time.time >= shieldEnd || shieldAmount <= 0f) return;
            float take = Mathf.Min(shieldAmount, dmg);
            shieldAmount -= take;
            dmg -= Mathf.RoundToInt(take);
            Vfx.Burst(BodyPos, 6, new Color(0.5f, 0.8f, 1f, 1f), 3f, 0.3f, 0.1f);
        }

        bool TryRevive(int dmg)
        {
            if (health.Current - dmg > 0) return false;
            bool spellRev = Time.time < spellReviveEnd;
            if (!spellRev && (!bonus.revive || reviveUsed)) return false;
            float healPct = 0.3f;
            if (spellRev) { spellReviveEnd = 0f; healPct = spellReviveHeal; FloatingText.Spawn(BodyPos + Vector3.up * 0.8f, "Reborn!", new Color(1f, 0.7f, 0.3f, 1f), true); }
            else reviveUsed = true;
            health.Damage(Mathf.Max(0, health.Current - 1));
            health.Heal(Mathf.Max(1, Mathf.RoundToInt(health.Max * healPct)) - 1);
            AddInvulnerable(2f);
            Sfx.PlayAt("heal", transform.position, 1f, 0.7f);
            atkAura.Show(new Color(0.8f, 0.5f, 1f, 0.5f), 2f);
            Vfx.Burst(BodyPos, 26, new Color(0.8f, 0.55f, 1f, 1f), 5f, 0.7f, 0.16f);
            Vfx.RingWave(FeetPos, new Color(0.8f, 0.55f, 1f, 0.9f), 0.4f, 3.2f, 0.6f);
            return true;
        }

        void CheckLowHpShield()
        {
            if (!bonus.lowHpShield || shieldUsed || IsDead) return;
            if (health.Current < health.Max * 0.3f)
            {
                shieldUsed = true;
                AddShield(health.Max * 0.25f, 8f);
                Film(new Color(0.75f, 0.5f, 1f, 1f), 4f);
            }
        }
    }
}
