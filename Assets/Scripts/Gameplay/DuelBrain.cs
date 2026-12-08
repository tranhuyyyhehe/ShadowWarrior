using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>
    /// AI đối thủ đấu 1v1 (quái thường/elite): giữ khoảng cách, ra combo, đỡ/ngồi né theo đòn của Player,
    /// quét chân khi Player đỡ đứng quá nhiều, vật khi Player cứ đỡ sát người. Mỗi loại có tính cách riêng.
    /// </summary>
    public class DuelBrain : MonoBehaviour
    {
        struct Atk
        {
            public string anim;
            public float dur, hitFrac, mult, reach, step;
            public AttackHeight h;
            public bool knockdown, throwMove, stun;
        }

        EnemyController e;
        PlayerController p;
        GameConfig cfg;
        float skill;              // 0 (dễ) .. 1 (khó)
        bool active;

        // đòn đang ra
        bool attacking, hitDone;
        Atk cur;
        float atkStart, atkEnd, hitAt, stepUntil, stepVx;
        int comboLeft;

        // phòng thủ
        float guardUntil;
        bool playerWasAttacking;
        float reactAt = -1f;
        AttackHeight reactHeight;
        int playerBlockCount;
        float playerBlockSince = -1f;

        // di chuyển
        float decideAt, moveDir, backOffUntil, idleUntil;
        float aggression = 0.5f;

        GameObject guardFx;
        SpriteRenderer guardSr;

        public void Setup(EnemyController enemy, PlayerController player, float aiSkill)
        {
            e = enemy;
            p = player;
            cfg = e.Cfg;
            skill = Mathf.Clamp01(aiSkill);
            e.AttachDuelBrain(this);
            switch (e.type)
            {
                case EnemyType.Rusher: aggression = 0.8f; break;
                case EnemyType.Shield: aggression = 0.35f; break;
                case EnemyType.Brawler: aggression = 0.85f; break;
                case EnemyType.Ronin: aggression = 0.42f; break;
                case EnemyType.Reaper: aggression = 0.45f; break;
                case EnemyType.Spearman: case EnemyType.Monk: aggression = 0.5f; break;
                default: aggression = 0.55f; break;
            }
            if (e.IsElite) aggression += 0.1f;
            BuildGuardFx();
        }

        public bool Active { get { return active; } set { active = value; if (!value) { StopAll(); } } }
        /// <summary>Skill Elite đang thi triển: AI thường tạm nghỉ.</summary>
        [System.NonSerialized] public bool Busy;
        /// <summary>AI thường có đang ra đòn không (skill Elite chờ đòn xong mới dùng).</summary>
        public bool Attacking { get { return attacking; } }

        void BuildGuardFx()
        {
            guardFx = new GameObject("GuardFx");
            guardFx.transform.SetParent(transform, false);
            guardSr = guardFx.AddComponent<SpriteRenderer>();
            guardSr.sprite = Vfx.Streak;
            guardSr.sortingOrder = 40;
            guardSr.color = new Color(0.55f, 0.85f, 1f, 0f);
            guardFx.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            guardFx.transform.localScale = new Vector3(e.height * 0.75f, 0.3f, 1f);
        }

        void StopAll()
        {
            attacking = false; comboLeft = 0;
            if (e != null) { e.BlockHeld = false; e.CrouchHeld = false; e.HideTelegraph(); }
            reactAt = -1f;
        }

        // ---------- sự kiện từ EnemyController ----------
        public void OnRigHit(int i) { }

        public void OnBlocked()
        {
            // đỡ được thì có cơ hội phản đòn nhanh
            if (Random.value < 0.25f + skill * 0.45f) { guardUntil = Mathf.Min(guardUntil, Time.time + 0.12f); e.NextAttackTime = Time.time + 0.15f; }
        }

        public void OnHurt()
        {
            guardUntil = 0f;
            e.BlockHeld = false; e.CrouchHeld = false;
            if (Random.value < 0.35f) backOffUntil = Time.time + Random.Range(0.25f, 0.6f);
        }

        /// <summary>Số lần khựng liên tiếp trước khi đối thủ gồng lại: đầu game 7 (hơn 2 combo), cuối game 4.</summary>
        public int PoiseHits { get { return skill < 0.25f ? 7 : (skill < 0.5f ? 6 : (skill < 0.75f ? 5 : 4)); } }
        /// <summary>Thời gian không bị ngắt đòn sau khi gồng lại.</summary>
        public float PoiseSeconds { get { return Mathf.Lerp(0.5f, 0.9f, skill); } }

        /// <summary>Vừa gồng lại sau chuỗi đòn: phản công ngay khi hết khựng.</summary>
        public void OnPoiseBreak()
        {
            e.NextAttackTime = Time.time;
            backOffUntil = 0f; idleUntil = 0f;
        }

        public void OnInterrupted()
        {
            attacking = false;
            comboLeft = 0;
        }

        // ---------- vòng lặp ----------
        float Dx { get { return p.transform.position.x - transform.position.x; } }
        float Dist { get { return Mathf.Abs(Dx); } }
        float Dir { get { return Dx >= 0f ? 1f : -1f; } }
        /// <summary>Khoảng cách khi hai thân người chạm nhau (DuelManager không cho đứng gần hơn).</summary>
        float Body { get { return DuelManager.MinSeparation(cfg, e); } }
        /// <summary>Tầm đòn thực tế: đòn ngắn hơn khoảng chạm thân (găng, khiên) vẫn trúng người đứng sát.</summary>
        float HitReach(float r) { return Mathf.Max(r, Body + 0.3f); }
        float Reach
        {
            get
            {
                switch (e.type)
                {
                    case EnemyType.Rusher: return 1.35f;
                    case EnemyType.Shield: return 1.45f;
                    case EnemyType.Spearman: return 2.05f;     // giáo: đâm xa
                    case EnemyType.Ronin: return 1.8f;         // odachi dài
                    case EnemyType.Monk: return 1.65f;
                    case EnemyType.Reaper: return 2.7f;        // xích liềm: tầm rất xa
                    case EnemyType.Brawler: return 1.1f;       // găng: phải áp sát
                    default: return 1.55f;
                }
            }
        }

        void Update()
        {
            UpdateGuardFx();
            if (!active || e == null || p == null || e.Dying || p.IsDead || e.Health == null || e.Health.IsDead) return;
            if (e.IsDown || e.IsStunned) { attacking = false; e.BlockHeld = false; e.CrouchHeld = false; return; }
            if (Busy) { attacking = false; return; }          // skill Elite đang chạy
            float now = Time.time;

            if (attacking) { TickAttack(now); return; }

            WatchPlayer(now);

            // đang giữ thế thủ
            if (now < guardUntil)
            {
                e.Face(Dir);
                e.PlayAnimPublic(e.CrouchHeld ? "Crouch" : "Block", false);
                return;
            }
            if (e.BlockHeld || e.CrouchHeld) { e.BlockHeld = false; e.CrouchHeld = false; }

            if (p.IsDown)
            {
                // không đánh người đang nằm: lùi giữ khoảng cách
                e.Face(Dir);
                if (Dist < 2.2f) e.Walk(-Dir, 1.2f, true); else e.PlayAnimPublic("Idle", false);
                return;
            }

            e.Face(Dir);
            float reach = Reach;

            if (now < backOffUntil) { e.Walk(-Dir, 1.4f, true); return; }
            // Chain Reaper: bị áp sát thì lùi lại cho đúng tầm xích
            if (e.type == EnemyType.Reaper && Dist < 1.5f && Random.value < 0.05f + skill * 0.05f) { backOffUntil = now + Random.Range(0.3f, 0.55f); return; }

            // đã sát người thì coi như trong tầm (trước đây tầm 1.45 x 0.85 của Iron Guard ngắn hơn khoảng chạm thân 1.28 -> đi mãi không đánh)
            if (Dist > Mathf.Max(reach * 0.85f, Body + 0.1f))
            {
                // Rusher lao tới đâm từ xa
                bool lunger = e.type == EnemyType.Rusher || e.type == EnemyType.Spearman || e.type == EnemyType.Brawler;
                if (lunger && Dist < (e.type == EnemyType.Spearman ? 4.2f : 3.6f) && now >= e.NextAttackTime && Random.value < 0.02f + skill * 0.03f)
                {
                    Begin(Lunge(), now);
                    return;
                }
                if (now < idleUntil) { e.PlayAnimPublic("Idle", false); return; }
                e.Walk(Dir, 1.7f + aggression * 0.6f, false);
                if (Random.value < 0.004f * (1f - aggression)) idleUntil = now + Random.Range(0.2f, 0.5f);
                return;
            }

            // trong tầm
            if (now >= e.NextAttackTime)
            {
                ChooseAttack(now);
                return;
            }
            // chờ hồi đòn: giữ khoảng
            if (Dist < 0.95f && Random.value < 0.04f) backOffUntil = now + 0.2f;
            e.PlayAnimPublic("Idle", false);
        }

        /// <summary>Theo dõi Player ra đòn để đỡ/ngồi né (phản xạ theo độ khó).</summary>
        void WatchPlayer(float now)
        {
            bool pa = p.IsAttacking;
            if (pa && !playerWasAttacking && Dist < 3.2f)
            {
                float chance = 0.18f + skill * 0.5f + (e.type == EnemyType.Shield ? 0.2f : 0f) + (e.type == EnemyType.Monk ? 0.15f : 0f) + (e.IsElite ? 0.08f : 0f);
                if (Random.value < chance)
                {
                    reactAt = now + Mathf.Lerp(0.2f, 0.06f, skill);
                    reactHeight = p.CurrentHeight;
                    // đọc sai độ cao khi kém
                    if (Random.value > 0.45f + skill * 0.5f) reactHeight = AttackHeight.Mid;
                }
            }
            playerWasAttacking = pa;

            if (reactAt > 0f && now >= reactAt)
            {
                reactAt = -1f;
                if (p.IsAttacking || Dist < 2.4f)
                {
                    if (reactHeight == AttackHeight.High && Random.value < 0.6f) { e.CrouchHeld = true; e.BlockHeld = false; }      // ngồi né đòn cao
                    else if (reactHeight == AttackHeight.Low) { e.CrouchHeld = true; e.BlockHeld = true; }                             // đỡ thấp
                    else { e.CrouchHeld = false; e.BlockHeld = true; }
                    guardUntil = now + Random.Range(0.35f, 0.6f);
                }
            }

            // Player đỡ lâu → đếm để đổi chiến thuật (quét chân / vật)
            if (p.IsBlocking) { if (playerBlockSince < 0f) playerBlockSince = now; }
            else if (playerBlockSince >= 0f) { if (now - playerBlockSince > 0.3f) playerBlockCount++; playerBlockSince = -1f; }
        }

        // ---------- đòn đánh ----------
        static Atk A(string anim, float dur, float hitFrac, float mult, float reach, AttackHeight h)
        {
            return new Atk { anim = anim, dur = dur, hitFrac = hitFrac, mult = mult, reach = reach, h = h };
        }

        Atk Lunge()
        {
            Atk a = A("Thrust", 0.62f, 0.55f, 1.15f, 1.6f, AttackHeight.Mid);
            a.step = Mathf.Clamp(Dist - 0.9f, 0.5f, 2.6f);
            return a;
        }

        float SpeedK { get { return Mathf.Lerp(1.15f, 0.85f, skill) * (e.Mod == EliteMod.Swift ? 0.8f : 1f) * TypeSpeed; } }
        float TypeSpeed
        {
            get
            {
                switch (e.type)
                {
                    case EnemyType.Rusher: return 0.88f;
                    case EnemyType.Shield: return 1.12f;
                    case EnemyType.Ronin: return 1.22f;      // chém chậm, nặng
                    case EnemyType.Brawler: return 0.82f;    // đấm rất nhanh
                    case EnemyType.Reaper: return 1.08f;
                    case EnemyType.Monk: return 0.95f;
                    default: return 1f;
                }
            }
        }

        void ChooseAttack(float now)
        {
            float r = Random.value;
            bool playerTurtles = p.IsBlocking || playerBlockCount >= 2;
            bool close = Dist < 1.3f;

            // vật khi Player đỡ sát người (không đỡ được)
            if (close && p.IsGrounded && !p.IsDown && playerTurtles && r < 0.35f + skill * 0.25f)
            {
                Atk t = A("Throw", 0.7f, 0.5f, 1.4f, 1.3f, AttackHeight.Mid);
                t.throwMove = true; t.knockdown = true;
                playerBlockCount = 0;
                Begin(t, now);
                return;
            }
            // quét chân khi Player đỡ đứng
            if (p.IsBlocking && !p.IsCrouching && r < 0.55f)
            {
                Atk s = A("Sweep", 0.62f, 0.5f, 0.9f, 1.4f, AttackHeight.Low);
                s.knockdown = true;
                Begin(s, now);
                return;
            }

            switch (e.type)
            {
                case EnemyType.Rusher:
                    comboLeft = r < 0.5f + skill * 0.3f ? 2 : 1;
                    if (r < 0.2f) { Atk s = A("Sweep", 0.55f, 0.45f, 0.85f, 1.35f, AttackHeight.Low); s.knockdown = true; Begin(s, now); comboLeft = 0; }
                    else Begin(A("Attack1", 0.42f, 0.45f, 0.75f, 1.35f, AttackHeight.Mid), now);
                    break;
                case EnemyType.Shield:
                    if (r < 0.3f) { Atk b = A("Thrust", 0.65f, 0.5f, 0.9f, 1.4f, AttackHeight.Mid); b.step = 0.5f; b.stun = true; Begin(b, now); }   // húc khiên
                    else if (r < 0.45f) { Atk s = A("Sweep", 0.7f, 0.5f, 0.9f, 1.45f, AttackHeight.Low); s.knockdown = true; Begin(s, now); }
                    else { comboLeft = r < 0.75f ? 1 : 0; Begin(A("Attack1", 0.6f, 0.5f, 1f, 1.45f, AttackHeight.Mid), now); }
                    break;
                case EnemyType.Spearman:
                    // đâm xa (có bước tới), quét thấp tầm dài, thỉnh thoảng đâm hất lên cao
                    if (r < 0.2f) { Atk s = A("Sweep", 0.65f, 0.5f, 0.9f, 2f, AttackHeight.Low); s.knockdown = true; Begin(s, now); }
                    else if (r < 0.32f) Begin(A("Rising", 0.62f, 0.5f, 1f, 1.9f, AttackHeight.High), now);
                    else { Atk t = A("Thrust", 0.6f, 0.55f, 1.05f, 2.15f, AttackHeight.Mid); t.step = Dist > 1.6f ? 0.6f : 0f; comboLeft = r < 0.5f + skill * 0.2f ? 1 : 0; Begin(t, now); }
                    break;
                case EnemyType.Ronin:
                    // chém nặng phá thủ, đòn kết quật ngã
                    if (r < 0.35f) { Atk h = A("Heavy", 0.78f, 0.6f, 1.45f, 1.85f, AttackHeight.Mid); h.knockdown = skill > 0.4f; Begin(h, now); }
                    else if (r < 0.5f) Begin(A("Rising", 0.7f, 0.55f, 1.15f, 1.75f, AttackHeight.High), now);
                    else if (r < 0.62f) { Atk s = A("Sweep", 0.72f, 0.55f, 1f, 1.8f, AttackHeight.Low); s.knockdown = true; Begin(s, now); }
                    else { comboLeft = r < 0.8f ? 1 : 0; Begin(A("Attack1", 0.62f, 0.55f, 1.15f, 1.8f, AttackHeight.Mid), now); }
                    break;
                case EnemyType.Monk:
                    // gậy xoay 2 nhát, quét chân nhiều
                    if (r < 0.3f) { Atk s = A("Sweep", 0.56f, 0.45f, 0.85f, 1.7f, AttackHeight.Low); s.knockdown = true; Begin(s, now); }
                    else { comboLeft = r < 0.55f + skill * 0.3f ? 2 : 1; Begin(A("Attack1", 0.48f, 0.45f, 0.8f, 1.65f, AttackHeight.Mid), now); }
                    break;
                case EnemyType.Reaper:
                    // quăng liềm từ xa (cao / giữa), áp sát thì giật xích kéo lại (choáng ngắn)
                    if (Dist > 1.6f && r < 0.6f) Begin(A(r < 0.3f ? "Attack2" : "Attack1", 0.62f, 0.6f, 0.85f, 2.8f, r < 0.3f ? AttackHeight.High : AttackHeight.Mid), now);
                    else if (r < 0.8f) { Atk t = A("Thrust", 0.6f, 0.55f, 0.75f, 2.6f, AttackHeight.Mid); t.stun = true; Begin(t, now); }
                    else { Atk s = A("Sweep", 0.62f, 0.5f, 0.8f, 2.4f, AttackHeight.Low); s.knockdown = true; Begin(s, now); }
                    break;
                case EnemyType.Brawler:
                    // chuỗi đấm nhanh dài, hay vật
                    if (close && p.IsGrounded && !p.IsDown && r < 0.18f + skill * 0.12f)
                    {
                        Atk t = A("Throw", 0.62f, 0.5f, 1.3f, 1.2f, AttackHeight.Mid); t.throwMove = true; t.knockdown = true; Begin(t, now);
                    }
                    else { comboLeft = r < 0.4f + skill * 0.4f ? 3 : 2; Begin(A("Attack1", 0.36f, 0.45f, 0.6f, 1.15f, AttackHeight.Mid), now); }
                    break;
                default:
                    if (r < 0.15f) { Begin(A("Rising", 0.6f, 0.5f, 1.05f, 1.5f, AttackHeight.High), now); }
                    else if (r < 0.27f) { Atk s = A("Sweep", 0.62f, 0.5f, 0.9f, 1.45f, AttackHeight.Low); s.knockdown = true; Begin(s, now); }
                    else if (r < 0.37f && Dist > 1.1f) Begin(Lunge(), now);
                    else { comboLeft = r < 0.55f + skill * 0.3f ? (skill > 0.55f ? 2 : 1) : 0; Begin(A("Attack1", 0.52f, 0.5f, 0.9f, 1.55f, AttackHeight.Mid), now); }
                    break;
            }
        }

        Atk NextInCombo()
        {
            float r = Random.value;
            if (comboLeft == 1 && r < 0.35f)
            {
                Atk h = A("Heavy", 0.6f, 0.55f, 1.3f, 1.6f, AttackHeight.Mid);
                return h;
            }
            if (r < 0.2f + skill * 0.2f)
            {
                Atk s = A("Sweep", 0.55f, 0.45f, 0.8f, 1.4f, AttackHeight.Low);
                s.knockdown = skill > 0.5f;
                return s;
            }
            if (r < 0.35f + skill * 0.2f) return A("Rising", 0.5f, 0.5f, 0.95f, 1.45f, AttackHeight.High);
            if (e.type == EnemyType.Brawler) return A(r < 0.6f ? "Attack2" : "Attack1", 0.34f, 0.45f, 0.6f, Reach, AttackHeight.Mid);
            return A(r < 0.7f ? "Attack2" : "Attack1", e.type == EnemyType.Rusher ? 0.4f : (e.type == EnemyType.Ronin ? 0.62f : 0.48f), 0.45f, e.type == EnemyType.Ronin ? 1.05f : 0.85f, Reach, AttackHeight.Mid);
        }

        void Begin(Atk a, float now, bool follow = false)
        {
            e.BlockHeld = false; e.CrouchHeld = false;
            guardUntil = 0f;
            float k = SpeedK;
            a.dur *= k;
            // Thời gian lấy đà tối thiểu để người chơi kịp nhìn và phản xạ: đầu game chậm rãi, càng về sau càng gắt.
            // Đòn nối trong combo được nhanh hơn một chút.
            float minWind = Mathf.Lerp(0.42f, 0.25f, skill) * (e.Mod == EliteMod.Swift ? 0.88f : 1f) * (follow ? 0.8f : 1f);
            float wind = a.dur * a.hitFrac;
            if (wind < minWind)
            {
                a.dur += minWind - wind;
                a.hitFrac = minWind / a.dur;
            }
            cur = a;
            attacking = true;
            hitDone = false;
            atkStart = now;
            atkEnd = now + a.dur;
            hitAt = now + a.dur * a.hitFrac;
            stepUntil = a.step > 0f ? hitAt : 0f;
            stepVx = a.step > 0f ? Dir * a.step / Mathf.Max(0.05f, hitAt - now) : 0f;
            e.Face(Dir);
            e.SetAttackWindow(hitAt, atkEnd);
            e.ShowTelegraph(hitAt - now, a.h);
            e.PlayMove(a.anim, a.dur, a.hitFrac);
        }

        void TickAttack(float now)
        {
            if (now < stepUntil)
            {
                float x = transform.position.x + stepVx * Time.deltaTime;
                var cam = Camera.main;
                if (cam != null) x = Mathf.Clamp(x, ArenaBounds.Left(cam) + e.width * 0.5f, ArenaBounds.Right(cam) - e.width * 0.5f);
                // không xuyên qua người Player
                float minGap = 0.75f;
                float px = p.transform.position.x;
                if (Mathf.Abs(px - x) < minGap && Mathf.Sign(px - transform.position.x) == Mathf.Sign(stepVx)) x = px - Mathf.Sign(stepVx) * minGap;
                transform.position = new Vector3(x, transform.position.y, 0f);
            }
            if (!hitDone && now >= hitAt)
            {
                hitDone = true;
                Strike();
            }
            if (now >= atkEnd)
            {
                attacking = false;
                if (comboLeft > 0 && !p.IsDead && !p.IsDown && Dist <= HitReach(Reach) + 0.4f)
                {
                    comboLeft--;
                    Begin(NextInCombo(), now, true);
                    return;
                }
                comboLeft = 0;
                float rest = Mathf.Lerp(0.9f, 0.35f, skill) * (e.type == EnemyType.Shield || e.type == EnemyType.Ronin ? 1.25f : 1f) / (0.7f + aggression * 0.6f);
                e.NextAttackTime = now + rest * Random.Range(0.8f, 1.25f);
                e.ClearRecovery();
                if (Random.value < 0.25f) backOffUntil = now + Random.Range(0.15f, 0.4f);
            }
        }

        void Strike()
        {
            float dx = Dx;
            if (!cur.throwMove) e.SwingFx(cur.h, e.IsElite ? Color.Lerp(EnemyController.SwingColor(cur.h), new Color(1f, 0.85f, 0.3f, 1f), 0.35f) : EnemyController.SwingColor(cur.h), cur.knockdown || cur.mult >= 1.3f ? 1.35f : 1f);
            bool inFront = dx * e.FacingDir >= -0.3f;
            float dy = p.transform.position.y - transform.position.y;
            if (!inFront || Mathf.Abs(dx) > HitReach(cur.reach)) { Whiff(); return; }
            if (cur.h == AttackHeight.Low && dy > 0.45f) { Whiff(); return; }      // Player nhảy qua đòn thấp
            if (dy > e.height * 0.85f) { Whiff(); return; }

            if (cur.throwMove)
            {
                if (p.IsDown || dy > 0.3f) { Whiff(); return; }
                // vật: không đỡ được
                HitResult tr = p.TakeHit(e.Atk, transform.position.x, e, cur.mult, AttackHeight.Mid, false, true);
                if (tr == HitResult.Damaged || tr == HitResult.Blocked)
                {
                    float land = transform.position.x - e.FacingDir * 1.1f;
                    var cam = Camera.main;
                    if (cam != null) land = Mathf.Clamp(land, ArenaBounds.Left(cam) + 0.8f, ArenaBounds.Right(cam) - 0.8f);
                    p.transform.position = new Vector3(land, p.transform.position.y, 0f);
                    p.Knockdown(transform.position.x);
                    Sfx.Play("hit_heavy", 1f, 0.85f);
                    if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.22f, 0.18f);
                }
                return;
            }

            if (cur.h == AttackHeight.Low)
                HitFx.Slash(transform.position + new Vector3(e.FacingDir * 0.9f, 0.25f, 0f), (int)e.FacingDir, -4f, 1.8f, 0.12f, new Color(1f, 0.55f, 0.4f, 0.9f), 0.18f);
            HitResult r = e.HitPlayer(cur.mult, cur.h, cur.knockdown);
            if (r == HitResult.Damaged)
            {
                if (cur.stun && !p.IsDown) p.ApplyStunSeconds(0.45f);
                playerBlockCount = 0;
            }
            else if (r == HitResult.Blocked)
            {
                comboLeft = Random.value < 0.4f + skill * 0.3f ? comboLeft : 0;   // bị đỡ: có thể dừng combo
            }
        }

        void Whiff()
        {
            Sfx.PlayVaried("dodge", 0.35f);
            comboLeft = 0;
        }

        void UpdateGuardFx()
        {
            if (guardSr == null || e == null) return;
            bool on = e.IsBlockingNow && active;
            Color c = guardSr.color;
            float target = on ? 0.55f + 0.15f * Mathf.Sin(Time.time * 18f) : 0f;
            c.a = Mathf.MoveTowards(c.a, target, Time.deltaTime * 6f);
            guardSr.color = c;
            if (c.a > 0.01f)
            {
                float y = e.CrouchHeld ? e.height * 0.3f : e.height * 0.55f;
                guardFx.transform.localPosition = new Vector3(e.FacingDir * (e.width * 0.55f), y, 0f);
                guardFx.transform.localScale = new Vector3(e.height * (e.CrouchHeld ? 0.45f : 0.75f), 0.3f, 1f);
            }
        }
    }
}
