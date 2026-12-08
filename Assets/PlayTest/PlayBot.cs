#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>Tay nghề của bot (mô phỏng người chơi).</summary>
    public class BotProfile
    {
        public string name;
        public float react;       // giây phản xạ trước đòn được báo hiệu
        public float blockRate;   // xác suất có phản ứng phòng thủ
        public float readRate;    // xác suất xử lý đúng đòn cao / thấp
        public float pressGap;    // khoảng cách giữa 2 lần bấm đánh
        public float spellRate;   // xác suất dùng phép mỗi lần xét
        public float daze;        // số lần "ngẩn người" mỗi giây

        public static BotProfile Get(string n)
        {
            switch ((n ?? "").ToLower())
            {
                case "novice": return new BotProfile { name = "novice", react = 0.34f, blockRate = 0.28f, readRate = 0.2f, pressGap = 0.2f, spellRate = 0.45f, daze = 0.22f };
                case "good": return new BotProfile { name = "good", react = 0.15f, blockRate = 0.85f, readRate = 0.85f, pressGap = 0.08f, spellRate = 1f, daze = 0.03f };
                default: return new BotProfile { name = "average", react = 0.23f, blockRate = 0.55f, readRate = 0.55f, pressGap = 0.12f, spellRate = 0.8f, daze = 0.1f };
            }
        }
    }

    /// <summary>Bot chơi thử: chỉ đọc thông tin người chơi nhìn thấy được và bấm phím qua GameInput.</summary>
    public class PlayBot : IInputSource
    {
        public readonly BotProfile prof;
        public int presses, defends, spells, jumps, sweeps, throws, lunges, kites;
        float kiteChance { get { return 0.25f + 0.5f * prof.readRate; } }   // novice 0.35, average 0.53, good 0.68

        bool left, right, down, block, jump, attack;
        int spell = -1;

        public bool Left { get { return left; } }
        public bool Right { get { return right; } }
        public bool Down { get { return down; } }
        public bool Block { get { return block; } }
        public bool JumpDown { get { return jump; } }
        public bool AttackDown { get { return attack; } }
        public bool SpellDown(int slot) { return spell == slot; }

        readonly Dictionary<int, bool> zoneSeen = new Dictionary<int, bool>();
        float zoneReactAt;
        SpellController sc;
        float nextPress, nextSpellCheck, dazeUntil;
        // phòng thủ
        bool tgWas, pending, willDefend, reads;
        float lastTgLeft, reactAt, defendUntil;
        int defendMode;      // 0 không, 1 đỡ đứng, 2 đỡ ngồi, 3 ngồi né, 4 nhảy

        public PlayBot(BotProfile p) { prof = p; }

        public void ResetCounters() { presses = defends = spells = jumps = sweeps = throws = lunges = kites = 0; }

        void Clear() { left = right = down = block = jump = attack = false; spell = -1; }
        void Toward(int dir) { if (dir > 0) right = true; else left = true; }
        void Away(int dir) { if (dir > 0) left = true; else right = true; }

        static EnemyController Target(PlayerController p)
        {
            if (p.DuelMode && p.Opponent != null) return p.Opponent.Dying ? null : p.Opponent;
            EnemyController best = null;
            float bd = 999f;
            for (int i = 0; i < EnemyController.All.Count; i++)
            {
                EnemyController e = EnemyController.All[i];
                if (e == null || e.Dying || e.IsHidden) continue;
                float d = Mathf.Abs(e.transform.position.x - p.transform.position.x);
                if (d < bd) { bd = d; best = e; }
            }
            return best;
        }

        public void Tick()
        {
            Clear();
            PlayerController p = PlayerController.Instance;
            if (p == null || p.IsDead || !p.InputEnabled || Time.timeScale <= 0f) { defendMode = 0; pending = false; tgWas = false; return; }
            if (sc == null) sc = UnityEngine.Object.FindFirstObjectByType<SpellController>();
            GameConfig cfg = GameManager.I.Config;
            EnemyController e = Target(p);
            if (e == null) return;
            float now = Time.time;
            float dx = e.transform.position.x - p.transform.position.x;
            float dist = Mathf.Abs(dx);
            int dir = dx >= 0f ? 1 : -1;

            if (now < dazeUntil) return;
            if (UnityEngine.Random.value < prof.daze * Time.deltaTime) { dazeUntil = now + UnityEngine.Random.Range(0.3f, 0.7f); return; }

            // ---------------- né vùng cảnh báo trên mặt đất ----------------
            WarnZone danger = null;
            for (int i = 0; i < WarnZone.Active.Count; i++)
            {
                WarnZone z = WarnZone.Active[i];
                if (z == null) continue;
                if (Mathf.Abs(p.transform.position.x - z.transform.position.x) < z.HalfWidth + 0.35f && (danger == null || z.TimeLeft < danger.TimeLeft)) danger = z;
            }
            if (danger != null)
            {
                bool heed;
                if (!zoneSeen.TryGetValue(danger.GetInstanceID(), out heed))
                {
                    heed = UnityEngine.Random.value < 0.35f + prof.readRate * 0.65f;
                    zoneSeen[danger.GetInstanceID()] = heed;
                    zoneReactAt = now + prof.react;
                }
                if (heed && now >= zoneReactAt)
                {
                    float off = p.transform.position.x - danger.transform.position.x;
                    int outDir = off >= 0f ? 1 : -1;
                    if (Mathf.Abs(off) < 0.2f) outDir = -dir;
                    if (outDir > 0) right = true; else left = true;
                    float toEdge = danger.HalfWidth + 0.35f - Mathf.Abs(off);
                    if (p.IsGrounded && danger.TimeLeft < 0.32f && toEdge > 5f * danger.TimeLeft) { jump = true; jumps++; }
                    return;
                }
            }

            // ---------------- phòng thủ ----------------
            AttackTelegraph tg = e.Telegraph;
            bool tgOn = tg != null && tg.IsActive && (tg.IsRanged || dist < 3.8f);
            float tgLeft = tgOn ? tg.TimeLeft : 0f;
            bool fresh = tgOn && (!tgWas || tgLeft > lastTgLeft + 0.05f);
            tgWas = tgOn; lastTgLeft = tgLeft;
            if (fresh)
            {
                pending = true;
                reactAt = now + prof.react * UnityEngine.Random.Range(0.8f, 1.3f);
                willDefend = UnityEngine.Random.value < prof.blockRate;
                reads = UnityEngine.Random.value < prof.readRate;
            }
            if (pending && now >= reactAt)
            {
                pending = false;
                if (tgOn && willDefend)
                {
                    AttackHeight h = tg.Height;
                    if (h == AttackHeight.Low) defendMode = reads ? (UnityEngine.Random.value < 0.3f ? 4 : 2) : 1;
                    else if (h == AttackHeight.High) defendMode = reads && UnityEngine.Random.value < 0.5f ? 3 : 1;
                    else defendMode = 1;
                    defendUntil = now + tgLeft + 0.18f;
                    defends++;
                    if (defendMode == 4 && p.IsGrounded) { jump = true; jumps++; }
                    // thế phản đòn nếu có phép Counter Stance
                    int cs = SlotOf(SpellId.CounterStance);
                    if (cs >= 0 && Ready(cs) && UnityEngine.Random.value < 0.6f) { spell = cs; spells++; }
                }
            }
            if (defendMode != 0)
            {
                if (now >= defendUntil) defendMode = 0;
                else
                {
                    if (defendMode == 1) block = true;
                    else if (defendMode == 2) { block = true; down = true; }
                    else if (defendMode == 3) down = true;
                    return;
                }
            }

            // ---------------- phép ----------------
            if (spell < 0 && now >= nextSpellCheck && p.CanCast)
            {
                nextSpellCheck = now + 0.35f;
                TrySpells(p, e, dist);
            }

            // ---------------- tấn công ----------------
            float range = cfg.playerAttackRange * p.Bonus.rangeMult;
            float engage = Mathf.Max(0.95f, range * 0.85f + e.width * 0.5f);
            if (!p.DuelMode && p.Facing != dir) { Toward(dir); return; }      // Survival: quay mặt về địch

            if (e.IsDown)
            {
                if (dist < 1.4f) Away(dir);
                return;
            }
            if (dist > engage)
            {
                Toward(dir);
                float lungeReach = engage + p.Style.thrustStep * 0.8f;
                if (p.IsGrounded && dist < lungeReach && dist > engage + 0.4f && now >= nextPress && UnityEngine.Random.value < 0.25f)
                {
                    attack = true; presses++; lunges++;
                    nextPress = now + prof.pressGap * 2f;
                }
                return;
            }
            if (now < nextPress) return;
            float r = UnityEngine.Random.value;
            // xích liềm: bị áp sát thì lùi lại cho đúng tầm xích (người chơi thật sẽ "thả diều" như vậy);
            // bot giỏi lùi thường xuyên hơn bot người mới
            if (p.Style.closeRange > 0f && dist < p.Style.closeRange + e.width * 0.5f && p.IsGrounded && r < kiteChance)
            {
                Away(dir); kites++;
                nextPress = now + 0.22f;
                return;
            }
            if (e.IsBlockingNow)
            {
                if (!e.CrouchHeld && r < 0.5f) { down = true; attack = true; sweeps++; }
                else if (!e.IsBoss && dist < p.Style.throwRange && r < 0.85f) { Toward(dir); attack = true; throws++; }
                else { nextPress = now + 0.25f; return; }
            }
            else
            {
                if (r < 0.08f) { down = true; attack = true; sweeps++; }
                else if (r < 0.12f && dist < 1.0f) { Away(dir); attack = true; }
                else attack = true;
            }
            presses++;
            nextPress = now + prof.pressGap;
        }

        int SlotOf(SpellId id)
        {
            if (sc == null) return -1;
            for (int i = 0; i < Spells.SlotCount; i++)
            {
                SpellDef d = sc.IsUnlocked(i) ? sc.SpellAt(i) : null;
                if (d != null && d.id == id) return i;
            }
            return -1;
        }

        bool Ready(int slot) { return sc != null && sc.CooldownRemaining(slot) <= 0f && sc.HasEnoughMana(slot); }

        void TrySpells(PlayerController p, EnemyController e, float dist)
        {
            if (sc == null) return;
            float hp = (float)p.Health.Current / Mathf.Max(1, p.Health.Max);
            float mana = p.MaxMana > 0 ? p.Mana / p.MaxMana : 0f;
            for (int i = 0; i < Spells.SlotCount; i++)
            {
                if (!sc.IsUnlocked(i)) continue;
                SpellDef d = sc.SpellAt(i);
                if (d == null || !Ready(i)) continue;
                if (!Want(d, hp, mana, dist, e)) continue;
                if (UnityEngine.Random.value > prof.spellRate) continue;
                spell = i; spells++;
                return;
            }
        }

        static bool Want(SpellDef d, float hp, float mana, float dist, EnemyController e)
        {
            switch (d.id)
            {
                // hồi máu
                case SpellId.Heal: case SpellId.Regeneration: case SpellId.Purify: return hp < 0.55f;
                case SpellId.Phoenix: return hp < 0.35f;
                case SpellId.Sanctuary: return hp < 0.6f;
                case SpellId.ManaBloom: return hp < 0.75f || mana < 0.35f;
                case SpellId.LifeSiphon: return hp < 0.75f && dist < 5.5f;
                case SpellId.RadiantBurst: return hp < 0.8f && dist < 7.5f;
                case SpellId.SoulLink: return hp < 0.85f && dist < 3f;
                // buff
                case SpellId.ManaSurge: return mana < 0.5f;
                case SpellId.CounterStance: return false;            // dùng trong phần phòng thủ
                case SpellId.BloodPact: return hp > 0.5f && dist < 4f;
                case SpellId.Barrier: case SpellId.IronSkin: return dist < 5f;
                case SpellId.AtkBuff: case SpellId.Haste: case SpellId.BattleCry: case SpellId.Overdrive: case SpellId.TwinShadow: return dist < 4f;
                // tấn công
                case SpellId.Quake: case SpellId.FlameNova: return dist < 2.6f && !e.IsDown;
                case SpellId.SlashWave: case SpellId.SpearOfLight: case SpellId.VenomKunai: case SpellId.AquaLance: return dist < 8f && !e.IsDown;
                case SpellId.MistVeil: return dist < 3.5f;
                case SpellId.Flood: return dist < 12f;
                case SpellId.RepelPulse: return dist < 3f && hp < 0.6f;
                case SpellId.GravityWell: return dist > 2.5f && dist < 7f;
                default: return dist < 9f && !e.IsDown;
            }
        }
    }
}
#endif
