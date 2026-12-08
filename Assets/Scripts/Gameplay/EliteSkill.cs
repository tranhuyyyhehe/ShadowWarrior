using System.Collections;
using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>
    /// Skill riêng của Elite (đấu 1v1, từ chương 2). Mỗi Elite có 1 skill, dùng theo hồi chiêu,
    /// luôn có báo hiệu trước và cách chống rõ ràng; bị choáng / quật ngã giữa chừng thì skill bị huỷ.
    /// </summary>
    public class EliteSkill : MonoBehaviour
    {
        EnemyController e;
        PlayerController p;
        DuelBrain brain;
        EliteSkillId id;
        float skill, nextUse;
        bool casting;
        int rageUses;

        public EliteSkillId Id { get { return id; } }

        public void Setup(EnemyController enemy, PlayerController player, DuelBrain b, EliteSkillId skillId, float aiSkill)
        {
            e = enemy; p = player; brain = b; id = skillId; skill = aiSkill;
            nextUse = Time.time + 5f;
        }

        float Cooldown { get { return Mathf.Lerp(10f, 7f, skill) + Random.Range(0f, 2f); } }
        float Dx { get { return p.transform.position.x - e.transform.position.x; } }
        float Dir { get { return Dx >= 0f ? 1f : -1f; } }
        float Dist { get { return Mathf.Abs(Dx); } }
        float GroundY { get { return ArenaBounds.GroundY(e.Cfg); } }
        bool PlayerAirborne { get { return p.transform.position.y - GroundY > 0.35f; } }
        bool Broken { get { return e == null || e.Dying || e.IsDown || e.IsStunned || brain == null || !brain.Active; } }

        void Label(string s, Color c)
        {
            FloatingText.Spawn(e.transform.position + new Vector3(0f, e.height + 0.5f, 0f), s, c, true);
        }

        void Update()
        {
            if (casting || e == null || p == null || brain == null || !brain.Active) return;
            if (e.Dying || p.IsDead || p.IsDown || e.IsDown || e.IsStunned || brain.Attacking || e.IsAttacking) return;
            // Blood Rage: tự kích khi máu thấp (tối đa 2 lần / hiệp)
            if (id == EliteSkillId.BloodRage)
            {
                if (e.HpRatio < 0.5f && !e.Enraged && rageUses < 2 && Time.time >= nextUse) StartCoroutine(Run(BloodRage()));
                return;
            }
            if (Time.time < nextUse) return;
            bool ok;
            switch (id)
            {
                case EliteSkillId.ShadowDash: ok = Dist > 2.2f && Dist < 7f; break;
                case EliteSkillId.ShurikenVolley: ok = Dist > 2.6f; break;
                case EliteSkillId.LeapSlam: ok = Dist > 2.0f; break;
                case EliteSkillId.SoulDrain: ok = e.HpRatio < 0.75f; break;
                case EliteSkillId.ParryStance: ok = Dist < 2.4f; break;
                default: ok = true; break;
            }
            if (!ok) return;
            IEnumerator r = null;
            switch (id)
            {
                case EliteSkillId.ShadowDash: r = ShadowDash(); break;
                case EliteSkillId.GroundSpikes: r = GroundSpikes(); break;
                case EliteSkillId.ShurikenVolley: r = Shuriken(); break;
                case EliteSkillId.ParryStance: r = Parry(); break;
                case EliteSkillId.LeapSlam: r = LeapSlam(); break;
                case EliteSkillId.SoulDrain: r = SoulDrain(); break;
                case EliteSkillId.BlinkStrike: r = Blink(); break;
            }
            if (r != null) StartCoroutine(Run(r));
        }

        IEnumerator Run(IEnumerator body)
        {
            casting = true;
            brain.Busy = true;
            e.BlockHeld = false; e.CrouchHeld = false;
            yield return StartCoroutine(body);
            if (e != null) { e.HideTelegraph(); e.DamageInterceptor = null; }
            if (brain != null) brain.Busy = false;
            casting = false;
            nextUse = Time.time + Cooldown;
        }

        /// <summary>Chờ, huỷ nếu Elite bị choáng / quật ngã.</summary>
        IEnumerator Wait(float s, System.Action<bool> broken)
        {
            float end = Time.time + s;
            while (Time.time < end) { if (Broken) { broken(true); yield break; } yield return null; }
            broken(false);
        }

        // ---------------------------------------------------------------- 1. lướt bóng
        IEnumerator ShadowDash()
        {
            e.Face(Dir);
            Label("Shadow Dash", new Color(0.7f, 0.55f, 1f, 1f));
            e.ShowTelegraph(0.55f, AttackHeight.Mid);
            e.PlayMove("Thrust", 0.6f, 0.9f);
            bool br = false; yield return Wait(0.55f, b => br = b); if (br) yield break;
            float from = e.transform.position.x, dir = Dir;
            float to = p.transform.position.x + dir * 1.3f;
            bool hit = false;
            PaintFx.Play("void", e.transform.position + Vector3.up * 1f, 2.2f, 0.4f, 21).Grow(1f, 0.2f).Spin(600f).Fade(0.03f, 0.4f).Tint(new Color(0.75f, 0.6f, 1f, 1f));
            PaintFx.Play("p_wave", e.transform.position + Vector3.up * 1f, e.height * 0.9f, 0.3f, 32).Flip(dir).Move(new Vector3(dir * 14f, 0f, 0f)).Grow(new Vector2(0.6f, 0.9f), new Vector2(1.3f, 1f)).Fade(0.02f, 0.4f).Tint(new Color(0.75f, 0.6f, 1f, 1f));
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.22f)
            {
                float x = Mathf.Lerp(from, to, t);
                e.TeleportTo(x);
                Vfx.Spawn(Vfx.Dot, e.transform.position + Vector3.up * 1f, new Color(0.5f, 0.35f, 0.8f, 0.6f), 0.5f, 0.25f, Vector2.zero, 0f, 0.3f, 20);
                if (!hit && (x - p.transform.position.x) * dir >= 0f)
                {
                    hit = true; e.HitPlayer(1.3f, AttackHeight.Mid, false);
                    e.SwingFx(AttackHeight.Mid, new Color(0.75f, 0.6f, 1f, 1f), 1.3f);
                }
                yield return null;
            }
            e.Face(-dir);
            e.SetRecovery(0.5f);    // hở sau khi lướt
        }

        // ---------------------------------------------------------------- 2. gai đất
        IEnumerator GroundSpikes()
        {
            e.Face(Dir);
            Label("Ground Spikes", new Color(1f, 0.45f, 0.3f, 1f));
            e.PlayMove("Heavy", 0.7f, 0.5f);
            e.ShowTelegraph(0.4f, AttackHeight.Low);
            float zx = p.transform.position.x;
            var zone = new GameObject("SpikeZone");
            zone.transform.position = new Vector3(zx, GroundY + 0.02f, 0f);
            var sr = zone.AddComponent<SpriteRenderer>();
            Sprite runeSp = FxArt.Get("p_rune");
            sr.sprite = runeSp != null ? runeSp : Vfx.Dot; sr.sortingOrder = 9;
            zone.transform.localScale = runeSp != null ? new Vector3(2.1f, 0.6f, 1f) : new Vector3(1.9f, 0.45f, 1f);
            for (float t = 0f; t < 0.85f; t += Time.deltaTime)
            {
                sr.color = new Color(1f, 0.25f, 0.15f, 0.25f + 0.45f * Mathf.PingPong(t * 6f, 1f));
                yield return null;
            }
            Destroy(zone);
            for (int i = 0; i < 6; i++)
            {
                var fx = Vfx.Spawn(Vfx.Streak, new Vector3(zx + Random.Range(-0.8f, 0.8f), GroundY + 0.3f, 0f), new Color(0.75f, 0.6f, 0.5f, 1f), 0.9f, 0.35f, new Vector2(0f, 9f), 0f, 1f, 30);
                fx.faceVelocity = true;
            }
            Vfx.Dust(new Vector3(zx, GroundY, 0f), 10, 3f, 1f);
            for (int i = -1; i <= 1; i++)
                PaintFx.Play("p_thorn", new Vector3(zx + i * 0.6f, GroundY - 0.05f, 0f), i == 0 ? 1.9f : 1.3f, 0.7f, 30, 0.03f).Flip(i)
                    .Grow(new Vector2(0.9f, 0.1f), new Vector2(1f, 1f)).Fade(0.02f, 0.6f).Tint(new Color(1f, 0.6f, 0.45f, 1f));
            PaintFx.Play("p_crack", new Vector3(zx, GroundY + 0.03f, 0f), 0.8f, 0.9f, 10).Grow(new Vector2(0.5f, 0.5f), new Vector2(1.2f, 0.7f)).Fade(0.02f, 0.6f).Tint(new Color(1f, 0.45f, 0.25f, 1f));
            Sfx.Play("hit_heavy", 0.8f, 0.9f);
            if (Mathf.Abs(p.transform.position.x - zx) < 1.0f && !PlayerAirborne) e.HitPlayer(1.25f, AttackHeight.Low, true);
            e.SetRecovery(0.35f);
        }

        // ---------------------------------------------------------------- 3. phi tiêu (đòn cao: ngồi để né)
        IEnumerator Shuriken()
        {
            e.Face(Dir);
            Label("Shuriken Volley", new Color(0.8f, 0.85f, 1f, 1f));
            e.ShowTelegraph(0.45f, AttackHeight.High);
            e.PlayMove("Attack2", 0.5f, 0.6f);
            bool br = false; yield return Wait(0.45f, b => br = b); if (br) yield break;
            float dir = Dir;
            for (int i = 0; i < 3; i++)
            {
                StartCoroutine(Star(dir));
                yield return new WaitForSeconds(0.2f);
            }
            e.SetRecovery(0.4f);
        }

        IEnumerator Star(float dir)
        {
            var go = new GameObject("Shuriken");
            var sr = go.AddComponent<SpriteRenderer>();
            Sprite star = FxArt.Get("p_shuriken");
            sr.sprite = star != null ? star : Vfx.Streak; sr.sortingOrder = 36; sr.color = new Color(0.85f, 0.9f, 1f, 1f);
            go.transform.localScale = star != null ? Vector3.one * 0.55f : new Vector3(0.35f, 0.35f, 1f);
            Vector3 pos = e.transform.position + new Vector3(dir * 0.6f, e.height * 0.78f, 0f);
            float travelled = 0f;
            while (travelled < 12f && go != null)
            {
                float step = 13f * Time.deltaTime;
                pos.x += dir * step; travelled += step;
                go.transform.position = pos;
                go.transform.Rotate(0f, 0f, 1500f * Time.deltaTime);
                if (p != null && Mathf.Abs(p.transform.position.x - pos.x) < 0.35f)
                {
                    e.HitPlayer(0.55f, AttackHeight.High, false);   // ngồi = né (đòn cao)
                    PaintFx.Play("p_impact", pos, 0.9f, 0.2f, 37).Grow(0.3f, 1.1f).Fade(0.02f, 0.3f).Tint(new Color(0.85f, 0.9f, 1f, 1f));
                    break;
                }
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        // ---------------------------------------------------------------- 4. cuồng nộ
        IEnumerator BloodRage()
        {
            rageUses++;
            Label("Blood Rage!", new Color(1f, 0.2f, 0.15f, 1f));
            e.PlayMove("Heavy", 0.6f, 0.5f);
            Vfx.RingWave(e.transform.position + Vector3.up, new Color(1f, 0.15f, 0.1f, 1f), 0.5f, 5f, 0.4f);
            PaintFx.Play("p_enrage", e.transform.position + Vector3.up * e.height * 0.55f, e.height * 1.5f, 0.6f, 30).Grow(0.3f, 1.6f).Spin(90f).Fade(0.03f, 0.45f).Tint(new Color(1f, 0.25f, 0.15f, 1f));
            PaintFx.Play("aura_fire", e.transform.position, e.height * 1.5f, 7f, 7, 0.06f).Follow(e.transform, new Vector3(0f, -0.1f, 0f)).Grow(0.9f, 1f).Fade(0.02f, 0.92f).Pulse(0.04f).Tint(new Color(1f, 0.35f, 0.3f, 0.55f));
            Sfx.Play("buff", 1f, 0.6f);
            if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.2f, 0.15f);
            e.Enrage(1.35f, 1.3f, 7f);
            e.HealPct(0.06f);
            yield return new WaitForSeconds(0.6f);
            // hào quang đỏ trong lúc nổi giận
            StartCoroutine(RageAura());
        }

        IEnumerator RageAura()
        {
            while (e != null && e.Enraged && !e.Dying)
            {
                Vfx.Spawn(Vfx.Dot, e.transform.position + new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.3f, e.height), 0f), new Color(1f, 0.2f, 0.1f, 0.7f), 0.18f, 0.5f, Vector2.up * 1.2f, 0f, 0.3f, 25);
                yield return new WaitForSeconds(0.08f);
            }
        }

        // ---------------------------------------------------------------- 5. thế phản đòn
        IEnumerator Parry()
        {
            e.Face(Dir);
            Label("Parry Stance", new Color(0.5f, 0.85f, 1f, 1f));
            bool countered = false;
            e.DamageInterceptor = dmg =>
            {
                if (countered) return true;
                countered = true;
                Vfx.Sparks(e.transform.position + new Vector3(e.FacingDir * 0.5f, e.height * 0.55f, 0f), 14, new Color(0.6f, 0.9f, 1f, 1f), 8f, (int)e.FacingDir);
                Sfx.Play("block", 1f, 0.8f);
                return true;
            };
            e.PlayAnimPublic("Block", true);
            e.Film(new Color(0.55f, 0.88f, 1f, 1f), 1.5f);      // màng khiên bám người thay bong bóng
            float end = Time.time + 1.5f;
            while (Time.time < end && !countered)
            {
                if (Broken) yield break;
                e.Face(Dir);
                e.PlayAnimPublic("Block", false);
                if (Random.value < 0.4f) Vfx.Spawn(Vfx.Dot, e.transform.position + new Vector3(e.FacingDir * 0.4f, Random.Range(0.4f, e.height), 0f), new Color(0.5f, 0.85f, 1f, 0.8f), 0.15f, 0.3f, Vector2.zero, 0f, 0.3f, 30);
                yield return null;
            }
            e.DamageInterceptor = null;
            e.Film(Color.clear, 0f);
            if (countered)
            {
                PaintFx.Play("p_impact", e.transform.position + new Vector3(e.FacingDir * 0.5f, e.height * 0.55f, 0f), 1.8f, 0.25f, 34).Grow(0.3f, 1.2f).Fade(0.02f, 0.3f).Tint(new Color(0.6f, 0.9f, 1f, 1f));
                Label("Counter!", new Color(0.5f, 0.85f, 1f, 1f));
                e.PlayMove("Attack1", 0.35f, 0.4f);
                yield return new WaitForSeconds(0.14f);
                e.SwingFx(AttackHeight.Mid, new Color(0.6f, 0.9f, 1f, 1f), 1.3f);
                e.HitPlayer(1.3f, AttackHeight.Mid, false);
                p.ApplyStunSeconds(0.6f);
                e.SetRecovery(0.3f);
            }
        }

        // ---------------------------------------------------------------- 6. nhảy bổ (đòn thấp)
        IEnumerator LeapSlam()
        {
            e.Face(Dir);
            Label("Leap Slam", new Color(1f, 0.7f, 0.3f, 1f));
            e.ShowTelegraph(0.5f, AttackHeight.Low);
            bool br = false; yield return Wait(0.5f, b => br = b); if (br) yield break;
            float from = e.transform.position.x, dir = Dir;
            float to = p.transform.position.x - dir * 0.9f;
            float y0 = e.transform.position.y;
            e.PlayMove("Heavy", 0.6f, 0.75f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.45f)
            {
                e.TeleportTo(Mathf.Lerp(from, to, t));
                Vector3 pos = e.transform.position; pos.y = y0 + Mathf.Sin(t * Mathf.PI) * 2.2f; e.transform.position = pos;
                yield return null;
            }
            Vector3 land = e.transform.position; land.y = y0; e.transform.position = land;
            Vfx.RingWave(land + Vector3.up * 0.1f, new Color(1f, 0.6f, 0.3f, 1f), 0.4f, 4f, 0.35f);
            Vfx.Dust(land, 14, 4f, 1f);
            PaintFx.Play("shockwave", land + new Vector3(0f, -0.45f, 0f), 2.6f, 0.7f, 30, 0.2f).Grow(new Vector2(0.4f, 0.4f), new Vector2(1.3f, 1f)).Fade(0.03f, 0.5f);
            PaintFx.Play("p_impact", land + Vector3.up * 0.4f, 2f, 0.3f, 31).Grow(0.3f, 1.2f).Fade(0.02f, 0.3f).Tint(new Color(1f, 0.75f, 0.45f, 1f));
            Sfx.Play("hit_heavy", 1f, 0.7f);
            if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.25f, 0.2f);
            if (Mathf.Abs(p.transform.position.x - land.x) < 1.8f && !PlayerAirborne) e.HitPlayer(1.4f, AttackHeight.Low, true);
            e.SetRecovery(0.55f);
        }

        // ---------------------------------------------------------------- 7. hút hồn (đánh trúng để ngắt)
        IEnumerator SoulDrain()
        {
            e.Face(Dir);
            Label("Soul Drain", new Color(0.4f, 1f, 0.6f, 1f));
            bool interrupted = false;
            System.Action<EnemyController> onHurt = x => interrupted = true;
            e.Damaged += onHurt;
            var go = new GameObject("DrainBeam");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Vfx.Streak; sr.sortingOrder = 34;
            float end = Time.time + 1.6f;
            while (Time.time < end && !interrupted && !Broken)
            {
                e.PlayAnimPublic("Block", false);
                Vector3 a = e.transform.position + new Vector3(0f, e.height * 0.6f, 0f), b = p.transform.position + Vector3.up * 1.1f;
                go.transform.position = (a + b) * 0.5f;
                go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
                go.transform.localScale = new Vector3(Vector3.Distance(a, b), 0.12f + 0.06f * Mathf.Sin(Time.time * 30f), 1f);
                sr.color = new Color(0.4f, 1f, 0.55f, 0.75f);
                if (Random.value < 0.08f)
                {
                    Vector3 v = (a - b) / 0.45f;
                    PaintFx.Play("p_soul", b, 0.8f, 0.45f, 35).Rotate(Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg).Move(v).Grow(0.7f, 1f).Fade(0.1f, 0.7f).Tint(new Color(0.5f, 1f, 0.65f, 0.9f));
                }
                yield return null;
            }
            e.Damaged -= onHurt;
            Destroy(go);
            if (interrupted)
            {
                Label("Interrupted!", Color.white);
                e.Stun(0.9f);
                yield break;
            }
            if (Broken) yield break;
            e.HealPct(0.14f);
            e.HitPlayer(0.45f, AttackHeight.Mid, false);
            Vfx.Burst(e.transform.position + Vector3.up, 14, new Color(0.4f, 1f, 0.55f, 1f), 3f, 0.5f, 0.12f);
            Sfx.Play("heal", 0.9f, 0.8f);
        }

        // ---------------------------------------------------------------- 8. dịch chuyển ra sau lưng
        IEnumerator Blink()
        {
            Label("Blink Strike", new Color(0.85f, 0.6f, 1f, 1f));
            Vfx.Burst(e.transform.position + Vector3.up, 14, new Color(0.25f, 0.15f, 0.35f, 1f), 3f, 0.4f, 0.14f);
            PaintFx.Play("p_portal", e.transform.position + new Vector3(0f, -0.1f, 0f), e.height * 1.3f, 0.5f, 29, 0.02f).Grow(new Vector2(0.9f, 1f), new Vector2(0.1f, 1f)).Fade(0.03f, 0.6f).Tint(new Color(0.8f, 0.55f, 1f, 1f));
            e.PlayAnimPublic("Idle", true);
            bool br = false; yield return Wait(0.35f, b => br = b); if (br) yield break;
            float side = e.transform.position.x < p.transform.position.x ? 1f : -1f;      // ra phía bên kia người chơi
            e.TeleportTo(p.transform.position.x + side * 1.15f);
            Vfx.Burst(e.transform.position + Vector3.up, 14, new Color(0.25f, 0.15f, 0.35f, 1f), 3f, 0.4f, 0.14f);
            PaintFx.Play("p_portal", e.transform.position + new Vector3(0f, -0.1f, 0f), e.height * 1.3f, 0.5f, 29, 0.02f).Grow(new Vector2(0.1f, 1f), new Vector2(0.9f, 1f)).Fade(0.03f, 0.6f).Tint(new Color(0.8f, 0.55f, 1f, 1f));
            e.Face(-side);
            e.ShowTelegraph(0.4f, AttackHeight.Mid);
            e.PlayMove("Attack1", 0.55f, 0.75f);
            yield return Wait(0.4f, b => br = b); if (br) yield break;
            if (Mathf.Abs(p.transform.position.x - e.transform.position.x) < 1.9f) e.HitPlayer(1.3f, AttackHeight.Mid, false);
            e.SetRecovery(0.4f);
        }
    }
}
