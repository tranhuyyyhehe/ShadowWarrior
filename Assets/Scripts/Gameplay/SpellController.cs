using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>Phím 1-4: dùng phép trong 4 ô. Kiểm tra mở ô, Mana, hồi chiêu rồi áp hiệu ứng.</summary>
    public class SpellController : MonoBehaviour
    {
        PlayerController player;
        GameConfig cfg;
        PlayerProgress progress;
        readonly float[] cooldownEnd = new float[64];
        readonly float[] cooldownLen = new float[64];

        public event Action<int> NotEnoughMana;


        public void Init(PlayerController p)
        {
            player = p;
            cfg = GameManager.I.Config;
            progress = GameManager.I.Progress;
            player.Countered += OnCountered;
            ult = GetComponent<UltimateSpells>();
            if (ult == null) ult = gameObject.AddComponent<UltimateSpells>();
            ult.Init(p, cfg);
            combo = GetComponent<ComboSystem>();
            if (combo == null) combo = gameObject.AddComponent<ComboSystem>();
            combo.Init(p, this);
        }

        ComboSystem combo;

        /// <summary>Giảm thời gian hồi còn lại của phép id đi frac (combo Night Chain).</summary>
        public void CutCooldown(SpellId id, float frac)
        {
            int i = (int)id;
            float rem = cooldownEnd[i] - Time.time;
            if (rem > 0f) cooldownEnd[i] = Time.time + rem * (1f - frac);
        }

        UltimateSpells ult;

        void OnDestroy() { if (player != null) player.Countered -= OnCountered; }

        /// <summary>Counter Stance chặn được đòn: đánh trả kẻ vừa đánh.</summary>
        void OnCountered(EnemyController attacker)
        {
            EnemyController e = attacker != null && !attacker.Dying ? attacker : Nearest(4f);
            if (e == null) return;
            int rank = Mathf.Max(1, progress.SpellRank((int)SpellId.CounterStance));
            SpellDef d = Spells.Get(SpellId.CounterStance);
            Bolt(P + new Vector3(0f, 1f, 0f), Chest(e), new Color(1f, 0.85f, 0.3f, 1f));
            Hit(d, e, d.coeff, rank);
            e.ApplyStun((e.IsBoss ? 0.7f : 1.2f) * Spells.RankEffect(rank));
            if (rank >= Spells.MaxRank) player.Heal(Mathf.RoundToInt(player.Health.Max * 0.15f));   // Mastery
            if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.15f, 0.14f);
        }

        public bool IsUnlocked(int slot) { return progress != null && slot < progress.SpellSlotsUnlocked; }

        public SpellDef SpellAt(int slot)
        {
            if (progress == null || slot < 0 || slot >= progress.spellSlots.Count) return null;
            int id = progress.spellSlots[slot];
            if (id < 0 || !progress.Knows(id)) return null;
            return Spells.Get(id);
        }

        public float CooldownRemaining(int slot)
        {
            SpellDef d = SpellAt(slot);
            return d == null ? 0f : Mathf.Max(0f, cooldownEnd[(int)d.id] - Time.time);
        }

        public float CooldownTotal(int slot)
        {
            SpellDef d = SpellAt(slot);
            return d == null ? 1f : Mathf.Max(0.1f, CooldownOf(d));
        }

        float CooldownOf(SpellDef d)
        {
            return d.cooldown * Spells.RankCooldown(progress.SpellRank((int)d.id)) * player.Bonus.spellCdMult;
        }

        /// <summary>Mana của phép theo rank đang có (rank 3 rẻ hơn).</summary>
        public float ManaOf(SpellDef d) { return d.mana * Spells.RankMana(progress.SpellRank((int)d.id)); }

        /// <summary>Hồi xong mọi phép (đầu mỗi hiệp đấu 1v1).</summary>
        public void ResetCooldowns()
        {
            for (int i = 0; i < cooldownEnd.Length; i++) cooldownEnd[i] = 0f;
        }

        public bool HasEnoughMana(int slot)
        {
            SpellDef d = SpellAt(slot);
            return d != null && player != null && (player.InfiniteMana || player.Mana >= player.SpellCostNow(ManaOf(d)));
        }

        void Update()
        {
            if (player == null || Time.timeScale <= 0f) return;
            for (int i = 0; i < Spells.SlotCount; i++)
                if (GameInput.SpellDown(i)) TryCast(i);
        }

        public void TryCast(int slot)
        {
            if (!player.CanCast || !IsUnlocked(slot)) return;
            SpellDef d = SpellAt(slot);
            if (d == null) return;
            int idx = (int)d.id;
            if (Time.time < cooldownEnd[idx]) return;
            if (!player.SpendSpellMana(ManaOf(d)))
            {
                if (NotEnoughMana != null) NotEnoughMana(slot);
                return;
            }
            int rank = progress.SpellRank(idx);
            cooldownEnd[idx] = player.NoSpellCooldown ? 0f : Time.time + CooldownOf(d);
            CastCircle(d);
            Cast(d, rank);
            player.PlayCast(d);
        }

        /// <summary>Vòng phù chú vẽ tay nằm trên mặt đất dưới chân mỗi lần niệm phép, nhuộm theo màu hệ phép (phép tối thượng: vòng to hơn).</summary>
        void CastCircle(SpellDef d)
        {
            bool ult = d.tier >= 5;
            Color c = Color.Lerp(d.SchoolColor, Color.white, 0.45f);
            float w = ult ? 3.8f : 2.6f;
            PaintFx.Play("runecircle", P + new Vector3(0f, 0.04f, 0f), w, ult ? 1.1f : 0.7f, 6)
                .Grow(new Vector2(0.35f, 0.09f), new Vector2(1f, 0.26f)).Fade(0.08f, 0.5f).Tint(new Color(c.r, c.g, c.b, 0.8f));
            // vòng đứng mờ phía sau lưng khi niệm (nhỏ + mờ hơn, chỉ là dấu hiệu "đang niệm")
            PaintFx.Play("runecircle", P + new Vector3(-player.Facing * 0.15f, 1.1f, 0f), ult ? 2.6f : 1.9f, ult ? 0.8f : 0.5f, 7)
                .Grow(0.4f, 1f).Spin(ult ? 140f : 200f).Fade(0.1f, 0.4f).Tint(new Color(c.r, c.g, c.b, 0.38f));
            SpellFx.Gather(d, P + new Vector3(0f, 1.05f, 0f), player.Facing);      // hạt màu hệ hút vào tay: báo trước phép sắp bung
        }

        // ---------- hiệu ứng ----------

        List<EnemyController> Targets()
        {
            var l = new List<EnemyController>();
            for (int i = 0; i < EnemyController.All.Count; i++)
            {
                EnemyController e = EnemyController.All[i];
                if (e != null && !e.Dying && !e.IsHidden) l.Add(e);
            }
            return l;
        }

        Vector3 P { get { return player.transform.position; } }

        /// <summary>Sát thương phép: không bị khiên đỡ (phép đánh từ trên xuống / xuyên khiên). knockdown = quật ngã (trừ boss).</summary>
        int Hit(SpellDef d, EnemyController e, float coeff, int rank, float mult = 1f, bool knockdown = false)
        {
            if (e == null || e.Dying) return 0;
            int dmg = player.SpellDamage(coeff * mult, rank, e.Def, e.IsElite || e.IsBoss);
            if (knockdown) e.TakeDamage(dmg, P.x, true, false, AttackHeight.Low, true);
            else e.TakeDamage(dmg, float.NaN, true);
            SpellFx.OnHit(d, e, coeff * mult, P.x);      // lớp trúng + tiếng va theo hệ của phép
            return dmg;
        }

        readonly HashSet<EnemyController> exposed = new HashSet<EnemyController>();

        /// <summary>Đối thủ nhận thêm sát thương trong một khoảng thời gian (Mastery của Binding Chains).</summary>
        IEnumerator Expose(EnemyController e, float mult, float seconds)
        {
            if (e == null || exposed.Contains(e)) yield break;
            exposed.Add(e);
            e.DamageTakenMult *= mult;
            FloatingText.Spawn(e.transform.position + new Vector3(0f, e.height + 0.4f, 0f), "Exposed", new Color(0.6f, 0.8f, 1f, 1f), false);
            yield return new WaitForSeconds(seconds);
            if (e != null) e.DamageTakenMult /= mult;
            exposed.Remove(e);
        }

        /// <summary>Quật ngã đối thủ thường, boss thì choáng.</summary>
        static void Topple(EnemyController e, float fromX, float bossStun)
        {
            if (e == null || e.Dying) return;
            if (e.IsBoss) e.ApplyStun(bossStun); else e.Knockdown(fromX);
        }

        readonly HashSet<int> masteryShown = new HashSet<int>();
        void MasteryText(string s, float y = 2.6f) { FloatingText.Spawn(P + new Vector3(0f, y, 0f), s, new Color(1f, 0.85f, 0.35f, 1f), false); }

        /// <summary>Hiệu ứng Mastery riêng từng phép (rank tối đa), chạy sau phép gốc.</summary>
        IEnumerator Mastery(SpellDef d, int rank)
        {
            int maxHp = player.Health.Max;
            EnemyController e;
            switch (d.id)
            {
                // ---- Attack ----
                // các Mastery trước chỉ "đánh thêm 1 lần" (sóng 2, dư chấn, 2 tia sét, thiên thạch 2, tia choáng 2) -> mỗi phép một hiệu ứng riêng
                case SpellId.SlashWave:      // gió cắt: đẩy lùi + chảy máu
                    yield return new WaitForSeconds(0.3f);
                    e = Nearest(12f);
                    if (e != null)
                    {
                        e.Knockback(P.x, e.IsBoss ? 0.8f : 1.6f);
                        e.ApplyBleed(Mathf.Max(1, Mathf.RoundToInt(player.Atk * 0.25f * Spells.RankEffect(rank))), 4f);
                        Vfx.Sparks(Chest(e), 10, new Color(1f, 0.35f, 0.35f, 1f), 7f, player.Facing);
                        MasteryText("Bleeding wind");
                    }
                    break;
                case SpellId.Quake:          // da đá: khiên chặn sát thương
                    player.AddShield(maxHp * 0.15f, 5f);
                    Vfx.RingWave(P + Vector3.up * 0.9f, new Color(0.85f, 0.72f, 0.5f, 0.7f), 0.4f, 1.6f, 0.35f);
                    MasteryText("Stone skin");
                    break;
                case SpellId.ChainLightning: // dòng điện chạy ngược: hoàn nửa Mana
                    yield return new WaitForSeconds(0.65f);
                    player.AddMana(ManaOf(d) * 0.5f);
                    Vfx.Burst(P + Vector3.up * 1.1f, 10, new Color(0.6f, 0.85f, 1f, 1f), 3f, 0.4f, 0.1f);
                    MasteryText("+" + Mathf.RoundToInt(ManaOf(d) * 0.5f) + " Mana");
                    break;
                case SpellId.ShadowRain:
                    yield return new WaitForSeconds(3.1f);
                    e = Nearest(14f);
                    if (e != null)
                    {
                        Vfx.Spawn(Vfx.Streak, Chest(e) + new Vector3(0f, 5f, 0f), new Color(0.75f, 0.45f, 1f, 1f), 1.4f, 0.3f, new Vector2(0f, -30f), 0f, 1f, 34).faceVelocity = true;
                        yield return new WaitForSeconds(0.15f);
                        Hit(d, e, 1.5f, rank); Topple(e, P.x, 0.6f);
                    }
                    break;
                case SpellId.FlameNova:
                    foreach (var t in Targets())
                        if (Mathf.Abs(t.transform.position.x - P.x) <= 3.2f) t.ApplyBleed(Mathf.Max(1, Mathf.RoundToInt(player.Atk * 0.40f * Spells.RankEffect(rank))), 4f);
                    break;
                case SpellId.SpearOfLight:
                    foreach (var t in Targets())
                    {
                        float dx = (t.transform.position.x - P.x) * player.Facing;
                        if (dx >= -0.4f && dx <= 10.5f) Topple(t, P.x, 0.6f);
                    }
                    break;
                case SpellId.MeteorFall:     // sao rơi thúc giục: các phép khác hồi nhanh 3s
                    yield return new WaitForSeconds(0.9f);
                    for (int j = 0; j < cooldownEnd.Length; j++)
                        if (j != (int)d.id && cooldownEnd[j] > Time.time) cooldownEnd[j] = Mathf.Max(Time.time, cooldownEnd[j] - 3f);
                    MasteryText("Cooldowns -3s");
                    break;
                // ---- Buff ----
                case SpellId.AtkBuff: player.AddHaste(6f); break;
                case SpellId.IronSkin: player.Purify(6f); break;
                case SpellId.Haste: player.AddAtkBuff(0.15f, 6f + 1.5f * (rank - 1)); break;
                case SpellId.Barrier: player.AddMana(25f); break;
                case SpellId.ManaSurge: player.Heal(Mathf.RoundToInt(maxHp * 0.12f)); break;
                case SpellId.BattleCry:
                    foreach (var t in Targets()) if (Mathf.Abs(t.transform.position.x - P.x) <= 4f) t.ApplyStun(t.IsBoss ? 0.5f : 0.8f);
                    Vfx.RingWave(P + Vector3.up, new Color(1f, 0.7f, 0.3f, 0.55f), 0.5f, 4f, 0.35f);
                    break;
                case SpellId.Overdrive: player.AddInvulnerable(1.5f); break;
                // BloodPact và CounterStance xử lý ngay trong phép gốc
                // ---- Heal ----
                case SpellId.Heal: player.Purify(2f); break;
                case SpellId.Regeneration: player.AddIronSkin(0.15f, 6f); break;
                case SpellId.Purify: player.AddInvulnerable(1f); break;
                case SpellId.Phoenix: player.AddAtkBuff(0.25f, 6f); break;
                case SpellId.ManaBloom: player.AddMana(15f * Spells.RankEffect(rank)); break;
                case SpellId.LifeSiphon: e = Nearest(6f); if (e != null) e.ApplyStun(e.IsBoss ? 0.4f : 0.8f); break;
                case SpellId.Sanctuary: player.AddAtkBuff(0.20f, 8f); break;
                case SpellId.SoulLink: player.AddHaste(8f); break;
                case SpellId.RadiantBurst: e = Nearest(8f); if (e != null) e.ApplyStun(e.IsBoss ? 0.5f : 1f); break;
                // ---- Control ----
                case SpellId.StunBolt:       // tê liệt: hết choáng vẫn chậm 50% thêm 3s
                    e = Nearest(12f);
                    if (e != null) { e.ApplySlow(0.5f, 4.2f); MasteryText("Paralyzed"); }
                    break;
                case SpellId.FrostZone:
                    yield return new WaitForSeconds(4f);
                    e = Nearest(12f);
                    if (e != null)
                    {
                        Vfx.Burst(Chest(e), 18, new Color(0.75f, 0.95f, 1f, 1f), 5f, 0.5f, 0.12f);
                        Hit(d, e, 1.0f, rank); e.ApplyStun(e.IsBoss ? 0.6f : 1.2f);
                    }
                    break;
                case SpellId.RepelPulse:
                    foreach (var t in Targets()) if (Mathf.Abs(t.transform.position.x - P.x) <= 5f) { if (t.IsBoss) t.ApplyStun(0.5f); else t.Knockdown(P.x); }
                    break;
                case SpellId.BindingChains: e = Nearest(14f); if (e != null) StartCoroutine(Expose(e, 1.2f, 4f)); break;
                case SpellId.GravityWell: foreach (var t in Targets()) if (Mathf.Abs(t.transform.position.x - P.x) <= 7f) t.ApplyStun(t.IsBoss ? 0.5f : 1f); break;
                case SpellId.ThunderSnare:
                    yield return new WaitForSeconds(0.5f);
                    for (int n = 0; n < 2; n++)
                    {
                        e = Nearest(14f); if (e == null) break;
                        Bolt(e.transform.position + new Vector3(UnityEngine.Random.Range(-0.6f, 0.6f), e.height + 5f, 0f), Chest(e), new Color(0.8f, 0.85f, 1f, 1f));
                        Hit(d, e, d.coeff, rank);
                        yield return new WaitForSeconds(0.15f);
                    }
                    break;
                case SpellId.TimeRift: player.AddHaste(5f); break;
                case SpellId.ShadowStep: player.AddAtkBuff(0.30f, 3f); break;
                case SpellId.VenomKunai: yield return new WaitForSeconds(0.5f); e = Nearest(12f); if (e != null) e.ApplyStun(e.IsBoss ? 0.5f : 1f); break;
                // ThousandCuts: hồi máu mỗi nhát - xử lý ngay trong phép gốc
            }
        }

        /// <summary>Đối thủ gần nhất (ưu tiên phía trước mặt) trong tầm; null nếu không có.</summary>
        EnemyController Nearest(float range)
        {
            EnemyController best = null;
            float bd = range;
            var ts = Targets();
            for (int i = 0; i < ts.Count; i++)
            {
                float dx = ts[i].transform.position.x - P.x;
                float dd = Mathf.Abs(dx) + (dx * player.Facing < 0f ? 1.5f : 0f);
                if (dd < bd) { bd = dd; best = ts[i]; }
            }
            return best;
        }

        Vector3 Chest(EnemyController e) { return e.transform.position + new Vector3(0f, e.height * 0.55f, 0f); }

        void Cast(SpellDef d, int rank)
        {
            float r = Spells.RankEffect(rank);
            float dur;
            int maxHp = player.Health.Max;
            bool mastery = rank >= Spells.MaxRank;
            const float dm = 1f;
            Sfx.Spell(d.id, player.transform.position);
            if (combo != null) combo.BeforeCast(d, rank);
            // tên phép tối thượng tự đổi màu vàng khi đã Mastery (không thêm chữ thứ hai đè lên tên);
            // phép thường chỉ hiện chữ "Mastery!" ở lần dùng đầu mỗi trận - lặp lại mỗi lần niệm chỉ gây rối mắt.
            if (UltimateSpells.Handles(d.id)) { ult.Cast(d, rank); return; }
            if (mastery) { StartCoroutine(Mastery(d, rank)); if (masteryShown.Add((int)d.id)) MasteryText("Mastery!"); }
            switch (d.id)
            {
                case SpellId.SlashWave: StartCoroutine(SlashWave(d, rank)); break;
                case SpellId.Quake: Quake(d, rank); break;
                case SpellId.ChainLightning: StartCoroutine(ChainLightning(d, rank)); break;
                case SpellId.ShadowRain: StartCoroutine(ShadowRain(d, rank)); break;
                case SpellId.AtkBuff:
                    dur = 6f * dm;
                    player.AddAtkBuff(0.15f * r, dur);
                    player.PlaySpellEffect(d.id, dur); break;
                case SpellId.IronSkin:
                    dur = 6f * dm;
                    player.AddIronSkin(Mathf.Min(0.5f, 0.25f * r), dur);
                    player.PlaySpellEffect(d.id, dur); break;
                case SpellId.Haste:
                    dur = (6f + 1.5f * (rank - 1)) * dm;
                    player.AddHaste(dur);
                    player.PlaySpellEffect(d.id, dur); break;
                case SpellId.Barrier:
                    dur = 8f * dm;
                    player.AddShield(maxHp * 0.25f * r, dur);
                    player.PlaySpellEffect(d.id, dur); break;
                case SpellId.BloodPact:
                    dur = 6f * dm;
                    if (!mastery) player.Health.Damage(Mathf.Min(player.Health.Current - 1, Mathf.RoundToInt(player.Health.Current * 0.10f)));
                    player.AddAtkBuff(0.40f * r, dur);
                    player.AddHaste(dur);
                    Vfx.Burst(P + Vector3.up, 16, new Color(0.9f, 0.1f, 0.15f, 1f), 4f, 0.5f, 0.12f);
                    player.PlaySpellEffect(SpellId.BloodPact, dur); break;
                case SpellId.TwinShadow:
                    dur = (mastery ? 11f : 8f) * dm;
                    player.StartTwin(0.40f * r, dur, mastery);
                    Vfx.Burst(P + Vector3.up, 18, new Color(0.62f, 0.45f, 1f, 1f), 4f, 0.5f, 0.13f);
                    Vfx.RingWave(P + Vector3.up * 0.9f, new Color(0.65f, 0.5f, 1f, 0.9f), 0.4f, 2.2f, 0.35f);
                    player.PlaySpellEffect(SpellId.TwinShadow, dur); break;
                case SpellId.CounterStance:
                    dur = 2.5f * dm;
                    player.StartCounter(dur);
                    Vfx.RingWave(P + Vector3.up * 0.8f, new Color(1f, 0.85f, 0.3f, 1f), 1.5f, 0.6f, 0.35f);
                    player.PlaySpellEffect(SpellId.CounterStance, dur); break;
                case SpellId.SoulLink:
                    player.AddSoulLink(0.30f * r, 8f);
                    player.AddShield(maxHp * 0.15f * r, 8f);
                    player.PlaySpellEffect(SpellId.SoulLink, 8f); break;
                case SpellId.RadiantBurst: RadiantBurst(d, rank, maxHp); break;
                case SpellId.ShadowStep: ShadowStep(d, rank); break;
                case SpellId.VenomKunai: StartCoroutine(VenomKunai(d, rank)); break;
                case SpellId.ThousandCuts: StartCoroutine(ThousandCuts(d, rank)); break;
                case SpellId.Heal:
                    player.Heal(Mathf.Max(20, Mathf.RoundToInt(maxHp * 0.18f * r)));
                    player.PlaySpellEffect(d.id, 0f); break;
                case SpellId.Regeneration:
                    player.StartRegen(maxHp * 0.30f * r, 6f);
                    player.PlaySpellEffect(d.id, 6f); break;
                case SpellId.Purify:
                    player.Heal(Mathf.RoundToInt(maxHp * 0.15f * r));
                    player.Purify(3f);
                    player.PlaySpellEffect(d.id, 3f); break;
                case SpellId.Phoenix:
                    player.Heal(Mathf.RoundToInt(maxHp * Mathf.Min(1f, 0.60f * r)));
                    player.AddInvulnerable(2f);
                    player.PlaySpellEffect(d.id, 2f); break;
                case SpellId.StunBolt: StunBolt(d, rank); break;
                case SpellId.FrostZone: StartCoroutine(FrostZone(d, rank)); break;
                case SpellId.RepelPulse: Repel(d, rank); break;
                case SpellId.BindingChains: Chains(d, rank); break;
                case SpellId.FlameNova: FlameNova(d, rank); break;
                case SpellId.SpearOfLight: StartCoroutine(SpearOfLight(d, rank)); break;
                case SpellId.MeteorFall: StartCoroutine(Meteor(d, rank)); break;
                case SpellId.ManaSurge:
                    player.AddMana(30f * r);
                    player.PlaySpellEffect(d.id, 0f); break;
                case SpellId.BattleCry:
                    player.AddAtkBuff(0.25f * r, 8f * dm);
                    player.AddIronSkin(Mathf.Min(0.4f, 0.15f * r), 8f * dm);
                    player.PlaySpellEffect(d.id, 8f * dm); break;
                case SpellId.Overdrive:
                    player.AddAtkBuff(0.40f * r, 8f * dm);
                    player.AddHaste(8f * dm);
                    player.PlaySpellEffect(d.id, 8f * dm); break;
                case SpellId.ManaBloom:
                    player.Heal(Mathf.Max(15, Mathf.RoundToInt(maxHp * 0.12f * r)));
                    player.AddMana(15f * r);
                    player.PlaySpellEffect(d.id, 0f); break;
                case SpellId.LifeSiphon: LifeSiphon(d, rank); break;
                case SpellId.Sanctuary:
                    player.AddShield(maxHp * 0.40f * r, 8f);
                    player.Purify(3f);
                    player.PlaySpellEffect(d.id, 8f); break;
                case SpellId.GravityWell: GravityWell(d, rank); break;
                case SpellId.ThunderSnare: ThunderSnare(d, rank); break;
                case SpellId.TimeRift: StartCoroutine(TimeRift(d, rank)); break;
                // ---- nhánh Nước ----
                case SpellId.AquaLance: StartCoroutine(AquaLance(d, rank)); break;
                case SpellId.MistVeil:
                    dur = mastery ? 8f : 5f;
                    player.AddMist(mastery ? 0.45f : 0.35f, dur, 6f);
                    player.PlaySpellEffect(d.id, dur); break;
                case SpellId.Flood: StartCoroutine(Flood(d, rank)); break;
            }
        }

        IEnumerator SlashWave(SpellDef d, int rank)
        {
            float dir = player.Facing;
            var go = new GameObject("SlashWave");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Vfx.Streak;
            sr.color = new Color(1f, 0.55f, 0.35f, 0.95f);
            sr.sortingOrder = 35;
            go.transform.localScale = new Vector3(1.6f * dir, 1.1f, 1f);
            Vector3 pos = P + new Vector3(dir * 0.8f, 1f, 0f);
            go.transform.position = pos;
            sr.color = new Color(1f, 0.55f, 0.35f, 0.35f);       // lõi mờ, hình chính là ảnh vẽ tay
            PaintFx.Play("fx_slashwave", pos, 2.4f, 0.68f, 36).Flip(dir).Move(new Vector3(dir * 14f, 0f, 0f)).Grow(0.65f, 1.15f).Fade(0.06f, 0.6f);
            var hit = new HashSet<EnemyController>();
            float travelled = 0f;
            while (travelled < 9f)
            {
                float step = 14f * Time.deltaTime;
                pos.x += dir * step;
                travelled += step;
                go.transform.position = pos;
                Vfx.Spawn(Vfx.Dot, pos, new Color(1f, 0.6f, 0.4f, 0.6f), 0.25f, 0.2f, Vector2.zero, 0f, 0.2f, 30);
                var ts = Targets();
                for (int i = 0; i < ts.Count; i++)
                {
                    EnemyController e = ts[i];
                    if (hit.Contains(e)) continue;
                    if (Mathf.Abs(e.transform.position.x - pos.x) <= 0.9f && pos.y - e.transform.position.y <= e.height + 0.3f)
                    {
                        hit.Add(e);
                        Hit(d, e, d.coeff, rank);
                        Sfx.PlayVaried("hit", 0.7f);
                    }
                }
                yield return null;
            }
            Destroy(go);
        }

        void Quake(SpellDef d, int rank)
        {
            Vfx.RingWave(P + new Vector3(0f, 0.05f, 0f), new Color(1f, 0.75f, 0.4f, 1f), 0.6f, 5f, 0.4f);
            Vfx.Dust(P, 16, 4f, 1f);
            PaintFx.Play("fx_quake", P + new Vector3(player.Facing * 1.1f, -0.45f, 0f), 2.3f, 0.85f, 34, 0.05f).Grow(new Vector2(0.6f, 0.2f), new Vector2(1.15f, 1.05f)).Fade(0.03f, 0.55f);      // đá trồi vẽ riêng
            Sfx.Play("hit_heavy", 1f, 0.7f);
            if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.25f, 0.18f);
            var ts = Targets();
            for (int i = 0; i < ts.Count; i++)
            {
                EnemyController e = ts[i];
                if (Mathf.Abs(e.transform.position.x - P.x) > 3f || e.transform.position.y - P.y > 1.2f) continue;
                // động đất quật ngã (boss: đẩy lùi + choáng)
                Hit(d, e, d.coeff, rank, 1f, !e.IsBoss);
                if (e.IsBoss) { e.Knockback(P.x, 1.5f); e.ApplyStun(0.6f); }
            }
        }

        /// <summary>Tia sét gấp khúc: nhiều đoạn lệch ngẫu nhiên, lõi trắng + quầng màu, có nhánh phụ và chớp sáng ở điểm trúng.</summary>
        void Bolt(Vector3 a, Vector3 b, Color c)
        {
            float dist = Vector3.Distance(a, b);
            if (dist < 0.05f) return;
            int segs = Mathf.Clamp(Mathf.RoundToInt(dist / 0.7f), 3, 10);
            Vector3 dir = (b - a) / dist;
            Vector3 perp = new Vector3(-dir.y, dir.x, 0f);
            float jitter = Mathf.Min(0.34f, dist * 0.14f);
            Color core = Color.Lerp(c, Color.white, 0.65f);
            Vector3 prev = a;
            for (int i = 1; i <= segs; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, i / (float)segs);
                if (i < segs) p += perp * UnityEngine.Random.Range(-jitter, jitter);
                BoltSeg(prev, p, new Color(c.r, c.g, c.b, 0.4f), 0.5f, 35);
                BoltSeg(prev, p, core, 0.17f, 36);
                if (i < segs && UnityEngine.Random.value < 0.3f)
                {
                    Vector3 bd = (dir + perp * UnityEngine.Random.Range(-1.3f, 1.3f)).normalized;
                    BoltSeg(p, p + bd * UnityEngine.Random.Range(0.35f, 0.85f), new Color(c.r, c.g, c.b, 0.85f), 0.09f, 36);
                }
                prev = p;
            }
            HitFx.Flash(b, 0.9f, core, 0.14f);
            // tia giáng từ trên trời xuống (dy lớn): thêm tia sét vẽ tay cao, mọc từ điểm trúng lên
            if (a.y - b.y > 2.5f) PaintStrike(b, c);
        }

        /// <summary>Tia sét vẽ tay (Resources/FxArt/lightning) đánh xuống điểm p, nhấp nháy rồi tắt.</summary>
        static void PaintStrike(Vector3 p, Color c)
        {
            Color tint = Color.Lerp(c, Color.white, 0.82f);
            PaintFx.Play("lightning", p + new Vector3(0f, -0.9f, 0f), 5.2f, 0.32f, 37, 0.04f)
                .Flip(UnityEngine.Random.value < 0.5f ? -1f : 1f).Grow(new Vector2(0.85f, 0.9f), new Vector2(1f, 1.05f)).Fade(0.02f, 0.45f).Flicker(0.45f).Tint(tint);
        }

        static void BoltSeg(Vector3 a, Vector3 b, Color c, float thick, int order)
        {
            var go = new GameObject("Bolt");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Vfx.Streak;
            sr.color = c;
            sr.sortingOrder = order;
            go.transform.position = (a + b) * 0.5f;
            float d = Vector3.Distance(a, b) * 1.18f;      // chờm nhẹ để các đoạn liền nhau
            go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
            go.AddComponent<FxFlash>().Setup(sr, c, new Vector2(d, thick), new Vector2(d, thick * 0.3f), 0.2f);
        }

        /// <summary>4 tia nhảy giữa các địch; hết địch mới thì tia dội lại vào mục tiêu đầu (1v1: cả 4 tia trúng đối thủ).</summary>
        IEnumerator ChainLightning(SpellDef d, int rank)
        {
            EnemyController first = Nearest(9f);
            Sfx.Play("hit_heavy", 0.8f, 1.5f);
            if (first == null) yield break;
            // 4 tia sét liên tiếp vào đối thủ: tia đầu từ tay, các tia sau giáng từ trên trời
            Vector3 from = P + new Vector3(0f, 1.2f, 0f);
            float mult = 1f;
            for (int n = 0; n < 4 && first != null && !first.Dying; n++)
            {
                Vector3 to = Chest(first);
                Bolt(from, to, new Color(0.6f, 0.85f, 1f, 1f));
                if (n == 0) PaintStrike(to, new Color(0.6f, 0.85f, 1f, 1f));
                Hit(d, first, d.coeff, rank, mult);
                first.ApplySlow(0.75f, 1.2f);
                mult *= 0.85f;
                from = to + new Vector3(UnityEngine.Random.Range(-1.2f, 1.2f), 4f, 0f);
                yield return new WaitForSeconds(0.12f);
            }
        }

        IEnumerator ShadowRain(SpellDef d, int rank)
        {
            float cx = P.x + player.Facing * 3.5f;
            float gy = ArenaBounds.GroundY(cfg);
            var zone = new GameObject("ShadowRainZone");
            zone.transform.position = new Vector3(cx, gy, 0f);
            var sr = zone.AddComponent<SpriteRenderer>();
            sr.sprite = Vfx.Dot;
            sr.color = new Color(0.4f, 0.2f, 0.6f, 0.4f);
            sr.sortingOrder = 8;
            zone.transform.localScale = new Vector3(5f, 1.6f, 1f);
            PaintFx.Play("void", new Vector3(cx, gy + 4.2f, 0f), 3.6f, 3.3f, 30).Follow(zone.transform, new Vector3(0f, 4.2f, 0f)).Grow(new Vector2(0.4f, 0.25f), new Vector2(1.5f, 0.55f)).Spin(0f).Fade(0.08f, 0.8f).Pulse(0.04f);
            for (int tick = 0; tick < 6; tick++)
            {
                // mưa bám theo đối thủ gần nhất (1v1 đối thủ không bước ra khỏi vùng được)
                EnemyController tgt = Nearest(14f);
                if (tgt != null) cx = Mathf.MoveTowards(cx, tgt.transform.position.x, 3f);
                zone.transform.position = new Vector3(cx, gy, 0f);
                for (int k = 0; k < 6; k++)
                {
                    var fx = Vfx.Spawn(Vfx.Streak, new Vector3(cx + UnityEngine.Random.Range(-2.4f, 2.4f), gy + 4.3f, 0f),
                        new Color(0.7f, 0.4f, 1f, 1f), 0.7f, 0.18f, new Vector2(0f, -24f), 0f, 1f, 30);
                    fx.faceVelocity = true;
                }
                var ts = Targets();
                for (int i = 0; i < ts.Count; i++)
                    if (Mathf.Abs(ts[i].transform.position.x - cx) <= 2.5f) Hit(d, ts[i], d.coeff, rank);
                yield return new WaitForSeconds(0.5f);
            }
            Destroy(zone);
        }

        void StunBolt(SpellDef d, int rank)
        {
            EnemyController best = null;
            float bd = 10f;
            var ts = Targets();
            for (int i = 0; i < ts.Count; i++)
            {
                float dx = ts[i].transform.position.x - P.x;
                float dd = Mathf.Abs(dx) + (dx * player.Facing < 0f ? 3f : 0f);
                if (dd < bd) { bd = dd; best = ts[i]; }
            }
            Sfx.Play("hit_heavy", 0.7f, 1.6f);
            if (best == null) return;
            Bolt(P + new Vector3(0f, 1.2f, 0f), best.transform.position + new Vector3(0f, best.height * 0.55f, 0f), new Color(1f, 0.95f, 0.4f, 1f));
            // quả cầu điện riêng (fx_stunbolt) nổ lách tách trên người đối thủ (sét giáng "lightning" để dành cho Chain Lightning)
            PaintFx.Play("fx_stunbolt", best.transform.position + new Vector3(0f, best.height * 0.5f, 0f), 2.2f, 0.45f, 37).Grow(0.4f, 1.15f).Spin(140f).Fade(0.02f, 0.4f).Flicker(0.4f);
            Hit(d, best, d.coeff, rank);
            best.ApplyStun(1.2f * Spells.RankEffect(rank));
        }

        IEnumerator FrostZone(SpellDef d, int rank)
        {
            EnemyController tgt = Nearest(12f);
            float cx = tgt != null ? tgt.transform.position.x : P.x + player.Facing * 2f;
            float gy = ArenaBounds.GroundY(cfg);
            var zone = new GameObject("FrostZone");
            zone.transform.position = new Vector3(cx, gy, 0f);
            var sr = zone.AddComponent<SpriteRenderer>();
            sr.sprite = Vfx.Dot;
            sr.color = new Color(0.5f, 0.85f, 1f, 0.4f);
            sr.sortingOrder = 8;
            zone.transform.localScale = new Vector3(4f, 1.3f, 1f);
            float mult = Mathf.Max(0.2f, 1f - 0.5f * Spells.RankEffect(rank));
            float end = Time.time + 4f, nextDmg = Time.time + 1f;
            PaintFx.Play("fx_frostzone", new Vector3(cx, gy - 0.35f, 0f), 2.2f, 0.9f, 9, 0.06f).Grow(new Vector2(0.4f, 0.2f), new Vector2(1.05f, 1.05f)).Fade(0.05f, 0.55f);
            while (Time.time < end)
            {
                // vùng băng bám theo đối thủ đầu tiên, gây 0.4x ATK mỗi giây
                if (tgt != null && !tgt.Dying) cx = Mathf.MoveTowards(cx, tgt.transform.position.x, 6f * 0.25f);
                zone.transform.position = new Vector3(cx, gy, 0f);
                bool tick = Time.time >= nextDmg;
                if (tick)
                {
                    nextDmg += 1f;
                    PaintFx.Play("fx_frostzone", new Vector3(cx + UnityEngine.Random.Range(-1.2f, 1.2f), gy - 0.25f, 0f), 1.1f, 0.55f, 9, 0.06f)
                        .Flip(UnityEngine.Random.value < 0.5f ? -1f : 1f).Grow(0.4f, 1f).Fade(0.06f, 0.5f);
                }
                var ts = Targets();
                for (int i = 0; i < ts.Count; i++)
                    if (Mathf.Abs(ts[i].transform.position.x - cx) <= 2f)
                    {
                        ts[i].ApplySlow(ts[i].IsBoss ? Mathf.Max(mult, 0.75f) : mult, 0.5f);
                        if (tick) Hit(d, ts[i], d.coeff, rank);
                    }
                if (UnityEngine.Random.value < 0.5f)
                    Vfx.Spawn(Vfx.Dot, new Vector3(cx + UnityEngine.Random.Range(-2f, 2f), gy + 0.1f, 0f), new Color(0.8f, 0.95f, 1f, 0.8f), 0.12f, 0.5f, new Vector2(0f, 0.8f), 0f, 0.3f, 12);
                yield return new WaitForSeconds(0.25f);
            }
            Destroy(zone);
        }

        void Repel(SpellDef d, int rank)
        {
            Vfx.RingWave(P + Vector3.up * 0.5f, new Color(0.7f, 0.9f, 1f, 0.6f), 0.6f, 5f, 0.35f);
            Sfx.Play("hit_heavy", 0.9f, 1.1f);
            PaintFx.Play("fx_repel", P + new Vector3(0f, 1.0f, 0f), 3.2f, 0.5f, 9).Grow(new Vector2(0.3f, 0.3f), new Vector2(1.35f, 1.35f)).Fade(0.04f, 0.45f).Tint(new Color(0.75f, 0.9f, 1f, 1f));
            Vfx.RingWave(P + new Vector3(0f, 1.0f, 0f), new Color(0.85f, 0.95f, 1f, 0.6f), 0.4f, 3.2f, 0.35f);
            if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.15f, 0.12f);
            var ts = Targets();
            for (int i = 0; i < ts.Count; i++)
            {
                if (Mathf.Abs(ts[i].transform.position.x - P.x) > 5f) continue;
                Hit(d, ts[i], 0.9f, rank);
                ts[i].Knockback(P.x, ts[i].IsBoss ? 1.5f : 4f);
                ts[i].ApplyStun(0.8f * Spells.RankEffect(rank));
            }
        }

        void FlameNova(SpellDef d, int rank)
        {
            Color fire = new Color(1f, 0.5f, 0.2f, 1f);
            Vfx.RingWave(P + new Vector3(0f, 0.6f, 0f), new Color(fire.r, fire.g, fire.b, 0.6f), 0.5f, 4.5f, 0.4f);
            Vfx.Burst(P + Vector3.up, 10, fire, 4f, 0.45f, 0.12f);
            // vòng lửa riêng (fx_flamenova) nở quanh người, sau lưng nhân vật
            PaintFx.Play("fx_flamenova", P + new Vector3(0f, 0.95f, 0f), 3.4f, 0.6f, 9, 0.05f).Grow(0.25f, 1.25f).Spin(35f).Fade(0.04f, 0.45f);
            if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.18f, 0.14f);
            Sfx.Play("hit_heavy", 0.8f, 0.9f);
            var ts = Targets();
            for (int i = 0; i < ts.Count; i++)
            {
                EnemyController e = ts[i];
                if (Mathf.Abs(e.transform.position.x - P.x) > 3f || e.transform.position.y - P.y > 1.6f) continue;
                Hit(d, e, d.coeff, rank);
                e.ApplyBleed(Mathf.Max(1, Mathf.RoundToInt(player.Atk * 0.25f * Spells.RankEffect(rank))), 3f);
            }
        }

        IEnumerator SpearOfLight(SpellDef d, int rank)
        {
            float dir = player.Facing;
            Vector3 origin = P + new Vector3(dir * 0.6f, 1.1f, 0f);
            var go = new GameObject("LightSpear");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Vfx.Streak;
            sr.color = new Color(1f, 0.95f, 0.6f, 0.95f);
            sr.sortingOrder = 36;
            go.transform.position = origin + new Vector3(dir * 5f, 0f, 0f);
            go.transform.localScale = new Vector3(10f * dir, 0.5f, 1f);
            sr.color = new Color(1f, 0.95f, 0.6f, 0.4f);
            // giáo ánh sáng vẽ tay (fx_lightspear) phóng thẳng ra trước
            PaintFx.Play("fx_lightspear", origin + new Vector3(dir * 2.2f, 0f, 0f), 1.05f, 0.42f, 37).Flip(dir).Move(new Vector3(dir * 16f, 0f, 0f)).Grow(new Vector2(0.7f, 1f), new Vector2(1.1f, 1f)).Fade(0.03f, 0.55f);
            Sfx.Play("hit_heavy", 0.8f, 1.4f);
            var ts = Targets();
            for (int i = 0; i < ts.Count; i++)
            {
                EnemyController e = ts[i];
                float dx = (e.transform.position.x - P.x) * dir;
                if (dx < -0.4f || dx > 10.5f || e.transform.position.y - P.y > 1.8f) continue;
                Hit(d, e, d.coeff, rank);
                PaintFx.Play("fx_sunburst", Chest(e), 1.8f, 0.4f, 37).Grow(0.3f, 1.15f).Spin(80f).Fade(0.04f, 0.4f);
            }
            float t = 0f;
            while (t < 0.25f)
            {
                t += Time.deltaTime;
                sr.color = new Color(1f, 0.95f, 0.6f, 0.95f * (1f - t / 0.25f));
                go.transform.localScale = new Vector3(10f * dir, 0.5f * (1f - t / 0.4f), 1f);
                yield return null;
            }
            Destroy(go);
        }

        IEnumerator Meteor(SpellDef d, int rank)
        {
            float cx = P.x + player.Facing * 4f;
            float bd = 99f;
            var ts = Targets();
            for (int i = 0; i < ts.Count; i++)
            {
                float dd = Mathf.Abs(ts[i].transform.position.x - P.x);
                if (dd < bd) { bd = dd; cx = ts[i].transform.position.x; }
            }
            float gy = ArenaBounds.GroundY(cfg);
            var mark = new GameObject("MeteorMark");
            mark.transform.position = new Vector3(cx, gy, 0f);
            var msr = mark.AddComponent<SpriteRenderer>();
            msr.sprite = Vfx.Dot;
            msr.color = new Color(1f, 0.4f, 0.2f, 0.35f);
            msr.sortingOrder = 8;
            mark.transform.localScale = new Vector3(5f, 1.4f, 1f);
            Sfx.Play("buff", 0.9f, 0.6f);
            float t = 0f;
            // thiên thạch vẽ tay lao chéo từ trên phải xuống điểm rơi trong 0.8s
            PaintFx.Play("fx_meteor", new Vector3(cx + 6f, gy + 8.2f, 0f), 3.0f, 0.8f, 36).Move(new Vector3(-6f / 0.8f, -7.8f / 0.8f, 0f)).Grow(0.7f, 1.05f).Fade(0.08f, 0.95f);
            while (t < 0.8f) { t += Time.deltaTime; yield return null; }
            Destroy(mark);
            Vfx.RingWave(new Vector3(cx, gy + 0.1f, 0f), new Color(1f, 0.6f, 0.25f, 0.6f), 0.6f, 4.5f, 0.4f);
            PaintFx.Play("fireburst", new Vector3(cx, gy - 0.3f, 0f), 3.8f, 0.75f, 9, 0.08f).Grow(0.3f, 1.12f).Fade(0.04f, 0.5f);
            PaintFx.Play("shockwave", new Vector3(cx, gy - 0.6f, 0f), 2.8f, 0.8f, 9, 0.2f).Grow(new Vector2(0.5f, 0.5f), new Vector2(1.5f, 1.1f)).Fade(0.04f, 0.55f);
            Vfx.Burst(new Vector3(cx, gy + 0.3f, 0f), 14, new Color(1f, 0.55f, 0.2f, 1f), 5f, 0.6f, 0.15f);
            Vfx.Dust(new Vector3(cx, gy, 0f), 14, 4f, 1f);
            Sfx.Play("hit_heavy", 1f, 0.55f);
            if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.22f, 0.2f);
            ts = Targets();
            for (int i = 0; i < ts.Count; i++)
            {
                if (Mathf.Abs(ts[i].transform.position.x - cx) > 2.5f) continue;
                Hit(d, ts[i], d.coeff, rank, 1f, !ts[i].IsBoss);
                if (ts[i].IsBoss) ts[i].ApplyStun(0.8f);
            }
        }

        void LifeSiphon(SpellDef d, int rank)
        {
            Color c = new Color(0.45f, 1f, 0.55f, 1f);
            // vòng sóng nhỏ, mờ: chỉ làm nền cho dòng rút sinh lực vẽ tay (vòng trơn to 8 đơn vị trước đây lấn át cả cảnh)
            Vfx.RingWave(P + Vector3.up * 0.6f, new Color(c.r, c.g, c.b, 0.45f), 0.4f, 3.2f, 0.35f);
            Sfx.Play("heal", 0.9f, 0.9f);
            // hút mạnh đối thủ chính (tầm 6), các địch khác trong tầm 4 bị hút nhẹ hơn; hồi 70% sát thương gây ra
            // hút máu đối thủ trong tầm 6, hồi 70% sát thương gây ra
            int total = 0;
            EnemyController main = Nearest(6f);
            if (main != null)
            {
                total = Hit(d, main, d.coeff, rank);
                Bolt(main.transform.position + new Vector3(0f, main.height * 0.5f, 0f), P + Vector3.up, c);
                // dòng rút sinh lực vẽ tay (đỏ -> xanh) nằm giữa đối thủ và người chơi, đầu đỏ phía đối thủ
                Vector3 a = main.transform.position + new Vector3(0f, main.height * 0.5f, 0f), bq = P + Vector3.up;
                float len = Mathf.Max(1.5f, Mathf.Abs(a.x - bq.x));
                PaintFx.Play("fx_drain", (a + bq) * 0.5f, len * 0.7f, 0.8f, 36).Flip(a.x < bq.x ? 1f : -1f).Grow(new Vector2(0.4f, 0.8f), new Vector2(1.05f, 1f)).Fade(0.05f, 0.5f);
            }
            if (total > 0) player.Heal(Mathf.Max(1, Mathf.RoundToInt(total * 0.7f * Balance.HealFromDamage)));
            player.PlaySpellEffect(d.id, 0f);
        }

        void GravityWell(SpellDef d, int rank)
        {
            Color c = new Color(0.6f, 0.5f, 1f, 1f);
            Vfx.RingWave(P + Vector3.up * 0.6f, new Color(c.r, c.g, c.b, 0.6f), 5f, 0.8f, 0.45f);
            Sfx.Play("hit_heavy", 0.8f, 0.7f);
            PaintFx.Play("fx_gravity", P + Vector3.up * 1f, 3.8f, 0.8f, 9).Grow(1.3f, 0.25f).Spin(-420f).Fade(0.06f, 0.55f);
            var ts = Targets();
            for (int i = 0; i < ts.Count; i++)
            {
                EnemyController e = ts[i];
                float dx = e.transform.position.x - P.x;
                if (Mathf.Abs(dx) > 7f) continue;
                float pull = Mathf.Min((e.IsBoss ? 1f : 2.5f) * Spells.RankEffect(rank), Mathf.Abs(dx) - 1.8f);      // dừng cách người chơi 1.8 (1.0 cũ: hai hình bóng chồng lên nhau)
                if (pull > 0.2f) e.Knockback(e.transform.position.x + Mathf.Sign(dx), pull);
                e.ApplySlow(0.6f, 2f);
                Hit(d, e, 0.7f, rank);
                Vfx.Burst(e.transform.position + Vector3.up, 6, c, 3f, 0.4f, 0.1f);
            }
        }

        void ThunderSnare(SpellDef d, int rank)
        {
            StartCoroutine(Snare(d, rank));
        }

        /// <summary>3 sét: mỗi tia vào 1 địch khác nhau; thiếu địch thì các tia còn lại đánh tiếp đối thủ gần nhất.</summary>
        IEnumerator Snare(SpellDef d, int rank)
        {
            // 3 tia sét giáng xuống đối thủ, tia đầu làm choáng
            EnemyController e = Nearest(14f);
            Sfx.Play("hit_heavy", 0.9f, 1.6f);
            if (e == null) yield break;
            e.ApplyStun((e.IsBoss ? 0.8f : 1.5f) * Spells.RankEffect(rank));
            for (int n = 0; n < 3 && e != null && !e.Dying; n++)
            {
                Vector3 top = e.transform.position + new Vector3(UnityEngine.Random.Range(-0.6f, 0.6f), e.height + 5f, 0f);
                Bolt(top, e.transform.position + new Vector3(0f, e.height * 0.5f, 0f), new Color(0.8f, 0.85f, 1f, 1f));
                Hit(d, e, d.coeff, rank);
                yield return new WaitForSeconds(0.15f);
            }
        }

        IEnumerator TimeRift(SpellDef d, int rank)
        {
            Color c = new Color(0.75f, 0.6f, 1f, 1f);
            Vfx.RingWave(P + Vector3.up * 0.6f, c, 0.6f, 16f, 0.7f);
            Sfx.Play("buff", 1f, 0.5f);
            // khe thời gian giam đối thủ: chậm 60% (boss 30%), nhận thêm 15% sát thương
            var marked = new List<EnemyController>();
            EnemyController tgt = Nearest(16f);
            if (tgt != null)
                PaintFx.Play("void", tgt.transform.position + Vector3.up * 1.4f, 4.6f, 5f, 6).Follow(tgt.transform, Vector3.up * 1.4f).Grow(0.3f, 1f).Spin(-60f).Fade(0.06f, 0.85f).Tint(new Color(0.8f, 0.75f, 1f, 0.85f));
            float end = Time.time + 5f;
            while (Time.time < end)
            {
                if (tgt != null && !tgt.Dying)
                {
                    if (!marked.Contains(tgt)) { marked.Add(tgt); tgt.DamageTakenMult *= 1.15f; }
                    tgt.ApplySlow(tgt.IsBoss ? 0.7f : 0.4f, 0.5f);
                }
                if (UnityEngine.Random.value < 0.6f)
                    Vfx.Spawn(Vfx.Dot, new Vector3(UnityEngine.Random.Range(-8f, 8f), UnityEngine.Random.Range(0.5f, 4f), 0f), new Color(0.8f, 0.7f, 1f, 0.7f), 0.12f, 0.6f, Vector2.up * 0.5f, 0f, 0.3f, 12);
                yield return new WaitForSeconds(0.25f);
            }
            for (int i = 0; i < marked.Count; i++)
                if (marked[i] != null) marked[i].DamageTakenMult /= 1.15f;
        }

        // ---------- phép mới cho đấu tay đôi ----------

        void RadiantBurst(SpellDef d, int rank, int maxHp)
        {
            Color c = new Color(1f, 0.95f, 0.65f, 1f);
            player.Heal(Mathf.RoundToInt(maxHp * 0.20f * Spells.RankEffect(rank)));
            Vfx.RingWave(P + Vector3.up * 0.8f, c, 0.6f, 5f, 0.4f);
            Sfx.Play("heal", 1f, 1.2f);
            // mặt trời toả sáng quanh người chơi (hồi máu) rồi giáng cột sáng + mặt trời lên đối thủ
            PaintFx.Play("fx_sunburst", P + Vector3.up * 1.1f, 2.6f, 0.7f, 36).Grow(0.3f, 1.2f).Spin(40f).Fade(0.05f, 0.45f);
            EnemyController e = Nearest(8f);
            if (e == null) return;
            PaintFx.Play("holypillar", e.transform.position + new Vector3(0f, -0.3f, 0f), 6.4f, 0.8f, 36, 0.04f).Grow(new Vector2(0.3f, 1f), new Vector2(1.15f, 1.02f)).Fade(0.04f, 0.5f);
            PaintFx.Play("fx_sunburst", Chest(e), 3.4f, 0.6f, 37).Grow(0.2f, 1.3f).Spin(-60f).Fade(0.04f, 0.4f);
            Vfx.Burst(Chest(e), 14, c, 5f, 0.5f, 0.12f);
            Hit(d, e, d.coeff, rank);
        }

        void ShadowStep(SpellDef d, int rank)
        {
            EnemyController e = Nearest(12f);
            Sfx.Play("dodge", 1f, 0.8f);
            if (e == null) return;
            Vector3 from = P;
            // ra sau lưng đối thủ (phía đối diện với người chơi)
            int side = P.x < e.transform.position.x ? 1 : -1;
            Vfx.Burst(P + Vector3.up, 12, new Color(0.25f, 0.15f, 0.35f, 1f), 3f, 0.4f, 0.12f);
            PaintFx.Play("fx_shadowstep", P + Vector3.up * 1f, 2.6f, 0.45f, 34).Grow(1f, 0.2f).Spin(200f).Fade(0.03f, 0.4f);
            player.Teleport(e.transform.position.x + side * 1.1f, -side);
            PaintFx.Play("fx_shadowstep", P + Vector3.up * 1f, 2.6f, 0.45f, 34).Grow(0.2f, 1.15f).Spin(-200f).Fade(0.03f, 0.4f);
            Vfx.Burst(P + Vector3.up, 12, new Color(0.25f, 0.15f, 0.35f, 1f), 3f, 0.4f, 0.12f);
            player.PlayCast(d);
            Hit(d, e, d.coeff, rank);
            e.ApplyStun((e.IsBoss ? 0.35f : 0.6f) * Spells.RankEffect(rank));
            Vfx.Spawn(Vfx.Streak, (from + P) * 0.5f + Vector3.up, new Color(0.6f, 0.4f, 0.9f, 0.6f), Mathf.Abs(P.x - from.x) * 0.5f, 0.15f, Vector2.zero, 0f, 0.25f, 30);
        }

        IEnumerator VenomKunai(SpellDef d, int rank)
        {
            float dir = player.Facing;
            var go = new GameObject("VenomKunai");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Vfx.Streak;
            sr.color = new Color(0.55f, 1f, 0.35f, 1f);
            sr.sortingOrder = 35;
            go.transform.localScale = new Vector3(0.7f * dir, 0.18f, 1f);
            Vector3 pos = P + new Vector3(dir * 0.6f, 1.1f, 0f);
            Sfx.Play("dodge", 0.9f, 1.4f);
            float travelled = 0f;
            while (travelled < 11f)
            {
                float step = 18f * Time.deltaTime;
                pos.x += dir * step; travelled += step;
                go.transform.position = pos;
                if (UnityEngine.Random.value < 0.5f) Vfx.Spawn(Vfx.Dot, pos, new Color(0.5f, 1f, 0.3f, 0.6f), 0.12f, 0.25f, Vector2.zero, 0f, 0.2f, 30);
                var ts = Targets();
                for (int i = 0; i < ts.Count; i++)
                {
                    EnemyController e = ts[i];
                    if (Mathf.Abs(e.transform.position.x - pos.x) > 0.6f || pos.y - e.transform.position.y > e.height + 0.3f) continue;
                    Hit(d, e, d.coeff, rank);
                    e.ApplyBleed(Mathf.Max(1, Mathf.RoundToInt(player.Atk * 0.25f * Spells.RankEffect(rank))), 5f);
                    e.ApplySlow(0.7f, 3f);
                    FloatingText.Spawn(e.transform.position + new Vector3(0f, e.height + 0.3f, 0f), "Poisoned", new Color(0.55f, 1f, 0.35f, 1f), false);
                    PaintFx.Play("fx_kunai", e.transform.position + new Vector3(0f, e.height * 0.55f, 0f), 1.9f, 0.9f, 35).Flip(player.Facing).Grow(0.4f, 1.1f).Fade(0.04f, 0.5f);      // kunai độc vẽ riêng
                    PaintFx.Play("poison", e.transform.position + new Vector3(0f, e.height * 0.4f, 0f), 1.8f, 4.5f, 33).Follow(e.transform, new Vector3(0f, e.height * 0.4f, 0f)).Grow(0.8f, 1f).Fade(0.08f, 0.8f).Pulse(0.05f).Tint(new Color(1f, 1f, 1f, 0.45f));
                    Destroy(go);
                    yield break;
                }
                yield return null;
            }
            Destroy(go);
        }

        IEnumerator ThousandCuts(SpellDef d, int rank)
        {
            EnemyController e = Nearest(12f);
            if (e == null) yield break;
            player.AddInvulnerable(1.4f);
            e.ApplyStun(e.IsBoss ? 0.8f : 1.3f);
            Color c = new Color(0.75f, 0.6f, 1f, 1f);
            for (int n = 0; n < 6 && e != null && !e.Dying; n++)
            {
                int side = n % 2 == 0 ? 1 : -1;
                Vector3 a = P;
                player.Teleport(e.transform.position.x + side * 1.0f, -side);
                Vfx.Spawn(Vfx.Streak, (a + P) * 0.5f + Vector3.up, new Color(c.r, c.g, c.b, 0.7f), Mathf.Max(0.5f, Mathf.Abs(P.x - a.x) * 0.5f), 0.12f, Vector2.zero, 0f, 0.2f, 34);
                // mỗi nhát: một vệt chém vẽ tay xéo ngẫu nhiên trên người đối thủ (nhuộm tím bóng tối)
                PaintFx.Play("fx_thousandcuts", Chest(e), 1.7f, 0.3f, 37).Flip(-side).Rotate(UnityEngine.Random.Range(-50f, 50f)).Grow(0.6f, 1.1f).Fade(0.04f, 0.4f);
                Hit(d, e, d.coeff, rank);
                if (rank >= Spells.MaxRank) player.Heal(Mathf.Max(1, Mathf.RoundToInt(player.Health.Max * 0.015f)));      // Mastery: mỗi nhát hút 1.5% máu tối đa
                Sfx.PlayVaried("hit", 0.7f);
                yield return new WaitForSeconds(0.16f);
            }
            if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.2f, 0.16f);
        }

        void Chains(SpellDef d, int rank)
        {
            Vfx.RingWave(P + Vector3.up * 0.5f, new Color(0.7f, 0.4f, 1f, 0.5f), 0.6f, 4f, 0.4f);
            Sfx.Play("hit_heavy", 1f, 0.6f);
            // xích trói đối thủ
            EnemyController e = Nearest(14f);
            if (e == null) return;
            if (e.IsBoss) { e.ApplyStun(1f); e.ApplySlow(0.4f, 3f, true); }
            else e.ApplyStun(2f * Spells.RankEffect(rank));
            Hit(d, e, d.coeff, rank);
            Vector3 a = P + Vector3.up, b = Chest(e);
            float ang = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg, len = Vector3.Distance(a, b);
            // xích vẽ tay cao 0.55 tỉ lệ 512x279 -> rộng ~1.83 x cao; kéo giãn cho đủ dài
            PaintFx.Play("chain", (a + b) * 0.5f, 0.7f, 0.45f, 35).Rotate(ang).Grow(new Vector2(len / (0.7f * 1.83f) * 0.3f, 1f), new Vector2(len / (0.7f * 1.83f), 1f)).Fade(0.04f, 0.5f);
            float hold = e.IsBoss ? 1f : 2f * Spells.RankEffect(rank);
            PaintFx.Play("chain", b, 0.8f, hold, 36).Follow(e.transform, b - e.transform.position).Rotate(28f).Grow(1.6f, 1f).Fade(0.06f, 0.85f);
            PaintFx.Play("chain", b + Vector3.down * 0.35f, 0.8f, hold, 36).Follow(e.transform, b - e.transform.position + Vector3.down * 0.35f).Rotate(-24f).Grow(1.6f, 1f).Fade(0.06f, 0.85f);
            Vfx.Burst(e.transform.position + Vector3.up, 8, new Color(0.7f, 0.4f, 1f, 1f), 3f, 0.4f, 0.12f);
        }

        // ------------------------------------------------------------ nhánh Nước
        static float Rnd(float a, float b) { return UnityEngine.Random.Range(a, b); }
        static readonly Color WaterCol = new Color(0.55f, 0.85f, 1f, 1f);

        /// <summary>Nước bắn tung dưới chân (ảnh vẽ tay fx_splash), vẽ sau nhân vật.</summary>
        static void Splash(Vector3 feet, float size, float life = 0.5f)
        {
            PaintFx.Play("fx_splash", feet + new Vector3(0f, -0.15f, 0f), size, life, 9, 0.04f).Grow(new Vector2(0.6f, 0.4f), new Vector2(1.05f, 1.05f)).Fade(0.04f, 0.45f);
        }

        /// <summary>Aqua Lance: giáo nước vẽ tay bay thẳng, trúng đối thủ đầu tiên thì vỡ tung (1.5x ATK, chậm 20% trong 3s).</summary>
        IEnumerator AquaLance(SpellDef d, int rank)
        {
            float dir = player.Facing;
            bool mastery = rank >= Spells.MaxRank;
            Vector3 pos = P + new Vector3(dir * 0.7f, 1.05f, 0f);
            PaintFx lance = PaintFx.Play("fx_waterlance", pos, 0.75f, 1.2f, 35).Flip(dir).Fade(0.04f, 0.9f);
            float travelled = 0f;
            EnemyController target = null;
            while (travelled < 10f && target == null)
            {
                float step = 17f * Time.deltaTime;
                pos.x += dir * step; travelled += step;
                if (lance != null) lance.transform.position = pos;
                if (UnityEngine.Random.value < 0.5f)
                    Vfx.Spawn(Vfx.Dot, pos - new Vector3(dir * Rnd(0.4f, 1.2f), Rnd(-0.15f, 0.15f), 0f), new Color(0.6f, 0.9f, 1f, 0.7f), Rnd(0.05f, 0.1f), 0.35f, new Vector2(-dir * 0.6f, -1.2f), 0f, 0.2f, 30);
                var ts = Targets();
                for (int i = 0; i < ts.Count; i++)
                    if (Mathf.Abs(ts[i].transform.position.x - pos.x) <= 0.8f && pos.y - ts[i].transform.position.y <= ts[i].height + 0.3f) { target = ts[i]; break; }
                if (target == null) yield return null;
            }
            if (lance != null) Destroy(lance.gameObject);
            if (target == null) yield break;
            Hit(d, target, d.coeff, rank);
            target.ApplySlow(0.8f, 3f);
            Splash(target.transform.position, 1.5f);
            Vfx.Burst(Chest(target), 8, WaterCol, 4f, 0.4f, 0.1f);
            Sfx.PlayVaried("water_splash", 0.9f);
            Sfx.PlayVaried("hit2", 0.5f);
            if (!mastery) yield break;
            yield return new WaitForSeconds(0.15f);
            if (target == null || target.Dying) yield break;
            Hit(d, target, 0.6f, rank);
            Sfx.Play("water_splash", 0.8f, 0.85f);
            Splash(target.transform.position, 2f, 0.55f);
        }

        /// <summary>
        /// Flood: nước dâng ngập sân 6s (ảnh vẽ tay fx_flood xếp nối ngang sân, 2 lớp: lớp sau đậm, lớp trước mỏng ngang ống chân).
        /// Mỗi giây đối thủ đứng dưới đất nhận 0.3x ATK và bị chậm; người chơi rút 4 Mana từ nước. Mastery: nước rút thì phun trào.
        /// </summary>
        IEnumerator Flood(SpellDef d, int rank)
        {
            const float Dur = 6f, Rise = 0.6f;
            bool mastery = rank >= Spells.MaxRank;
            Camera cam = Camera.main;
            float gy = ArenaBounds.GroundY(cfg);
            float left = cam != null ? ArenaBounds.Left(cam) - 1f : -12f, right = cam != null ? ArenaBounds.Right(cam) + 1f : 12f;
            Sprite sp = FxArt.Get("fx_flood", 0f);
            var root = new GameObject("Flood");
            var back = new List<SpriteRenderer>();
            var front = new List<SpriteRenderer>();
            if (sp != null)
            {
                float aspect = sp.rect.width / sp.rect.height;
                // lớp sau (sau nhân vật) cao 0.95, lớp trước (trước nhân vật, mờ) cao 0.55 - chỉ ngập tới ống chân, không che người
                for (int layer = 0; layer < 2; layer++)
                {
                    float h = layer == 0 ? FloodBackH : FloodFrontH, w = h * aspect * 0.97f;
                    int n = Mathf.CeilToInt((right - left) / w) + 2;
                    for (int i = 0; i < n; i++)
                    {
                        var go = new GameObject("Water" + layer);
                        go.transform.SetParent(root.transform, false);
                        go.transform.position = new Vector3(left - w + i * w, gy - 0.3f, 0f);
                        var sr = go.AddComponent<SpriteRenderer>();
                        sr.sprite = sp; sr.flipX = i % 2 == 1;
                        sr.sortingOrder = layer == 0 ? 8 : 15;
                        go.transform.localScale = new Vector3(h, h, 1f);
                        (layer == 0 ? back : front).Add(sr);
                    }
                }
            }
            Splash(P, 1.4f);
            float t0 = Time.time, nextTick = Time.time + 1f, nextRipple = 0.7f;
            while (Time.time < t0 + Dur && player != null && !player.IsDead)
            {
                float t = Time.time - t0;
                float level = Mathf.Clamp01(t / Rise) * Mathf.Clamp01((Dur - t) / Rise);
                float k = 1f - (1f - level) * (1f - level);
                // nước trong hơn, thấp hơn, ngả xanh ngọc dịu
                for (int i = 0; i < back.Count; i++)
                {
                    back[i].transform.localScale = new Vector3(FloodBackH, FloodBackH * k, 1f);
                    back[i].color = new Color(0.78f, 0.93f, 0.98f, 0.55f * k);
                }
                for (int i = 0; i < front.Count; i++)
                {
                    front[i].transform.localScale = new Vector3(FloodFrontH, FloodFrontH * k, 1f);
                    front[i].color = new Color(0.85f, 0.97f, 1f, 0.26f * k);
                }
                // gợn nước quanh chân người đang đứng trong nước
                if (t >= nextRipple && k > 0.6f)
                {
                    nextRipple = t + 0.55f;
                    Ripple(P, 0.9f);
                    var rs = Targets();
                    for (int i = 0; i < rs.Count; i++) if (rs[i].transform.position.y - gy < 0.5f) Ripple(rs[i].transform.position, 1.1f);
                }
                // sóng lăn nhẹ: hai lớp trôi ngược chiều nhau
                float sway = Mathf.Sin(t * 1.3f) * 0.3f;
                for (int i = 0; i < back.Count; i++) { Vector3 p = back[i].transform.position; back[i].transform.position = new Vector3(p.x + (sway - prevFloodSway) , gy - 0.3f + 0.03f * Mathf.Sin(t * 2.1f + i), 0f); }
                for (int i = 0; i < front.Count; i++) { Vector3 p = front[i].transform.position; front[i].transform.position = new Vector3(p.x - (sway - prevFloodSway) * 1.4f, gy - 0.32f + 0.025f * Mathf.Sin(t * 2.6f + i), 0f); }
                prevFloodSway = sway;
                if (UnityEngine.Random.value < 0.3f * k)
                    Vfx.Spawn(Vfx.Dot, new Vector3(Rnd(left, right), gy - 0.2f, 0f), new Color(0.7f, 0.95f, 1f, 0.7f), Rnd(0.04f, 0.09f), 0.8f, new Vector2(0f, 0.6f), 0f, 0.3f, 16);
                if (Time.time >= nextTick)
                {
                    nextTick += 1f;
                    player.AddMana(4f);
                    var ts = Targets();
                    // tiếng nước róc rách nối liền suốt lúc ngập (clip 1.4s phát mỗi giây), nhỏ dần khi nước rút
                    if (Dur - t > 1f) Sfx.Play("water_flow", 0.4f * k, UnityEngine.Random.Range(0.92f, 1.06f));
                    bool splashed = false;
                    for (int i = 0; i < ts.Count; i++)
                    {
                        EnemyController e = ts[i];
                        if (e.transform.position.y - gy > 1.2f) continue;          // đang nhảy cao: không chạm nước
                        Hit(d, e, d.coeff, rank);
                        e.ApplySlow(e.IsBoss ? 0.85f : 0.7f, 1.1f);
                        Splash(e.transform.position, 1.1f, 0.45f);
                        if (!splashed) { Sfx.PlayVaried("water_splash", 0.45f); splashed = true; }
                    }
                }
                yield return null;
            }
            prevFloodSway = 0f;
            Destroy(root);
            if (!mastery || player == null || player.IsDead) yield break;
            var es = Targets();
            Sfx.Play("water_splash", 1f, 0.7f);
            Sfx.Play("hit_heavy", 0.6f, 0.8f);
            for (int i = 0; i < es.Count; i++)
            {
                EnemyController e = es[i];
                Hit(d, e, 1.2f, rank);
                e.ApplyStun(e.IsBoss ? 0.5f : 1f);
                Splash(e.transform.position, 2.4f, 0.6f);
                Vfx.Burst(Chest(e), 10, WaterCol, 5f, 0.45f, 0.11f);
            }
            if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.15f, 0.12f);
        }
        float prevFloodSway;
        const float FloodBackH = 0.72f, FloodFrontH = 0.42f;

        /// <summary>Gợn nước dẹt lan ra dưới chân (vòng sáng mảnh, nằm ngang mặt nước).</summary>
        static void Ripple(Vector3 feet, float size)
        {
            PaintFx.Play("p_ring", new Vector3(feet.x, ArenaBounds.GroundY(GameManager.I.Config) - 0.14f, 0f), size, 0.75f, 16, 0.02f)
                .Grow(new Vector2(0.35f, 0.08f), new Vector2(1.25f, 0.26f)).Fade(0.05f, 0.6f).Tint(new Color(0.82f, 0.96f, 1f, 0.6f));
        }
    }
}
