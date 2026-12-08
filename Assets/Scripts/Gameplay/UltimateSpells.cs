using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>
    /// 10 phép tối thượng (hàng 5 của cây phép, bản 2.8). Gắn cùng GameObject với SpellController;
    /// SpellController.Cast gọi Ultimate.Cast(d, rank) cho các phép này.
    /// </summary>
    public class UltimateSpells : MonoBehaviour
    {
        PlayerController player;
        GameConfig cfg;
        readonly List<GameObject> live = new List<GameObject>();

        public void Init(PlayerController p, GameConfig c) { player = p; cfg = c; }

        void OnDestroy() { for (int i = 0; i < live.Count; i++) if (live[i] != null) Destroy(live[i]); }

        Vector3 P { get { return player.transform.position; } }
        float GroundY { get { return ArenaBounds.GroundY(cfg); } }
        static float R(float a, float b) { return Random.Range(a, b); }

        public static bool Handles(SpellId id) { return (id >= SpellId.Tempest && id <= SpellId.BlackHole) || id == SpellId.Tsunami; }

        EnemyController Nearest(float range)
        {
            EnemyController best = null;
            float bd = range;
            for (int i = 0; i < EnemyController.All.Count; i++)
            {
                EnemyController e = EnemyController.All[i];
                if (e == null || e.Dying || e.IsHidden) continue;
                float dx = e.transform.position.x - P.x;
                float dd = Mathf.Abs(dx) + (dx * player.Facing < 0f ? 1.5f : 0f);
                if (dd < bd) { bd = dd; best = e; }
            }
            return best;
        }

        static Vector3 Chest(EnemyController e) { return e.transform.position + new Vector3(0f, e.height * 0.55f, 0f); }

        int Hit(SpellDef d, EnemyController e, float coeff, int rank, bool knockdown = false)
        {
            if (e == null || e.Dying) return 0;
            int dmg = player.SpellDamage(coeff, rank, e.Def, e.IsElite || e.IsBoss);
            if (knockdown && !e.IsBoss) e.TakeDamage(dmg, P.x, true, false, AttackHeight.Low, true);
            else e.TakeDamage(dmg, float.NaN, true);
            SpellFx.OnHit(d, e, coeff, P.x);
            return dmg;
        }

        public void Cast(SpellDef d, int rank)
        {
            bool mastery = rank >= Spells.MaxRank;
            float r = Spells.RankEffect(rank);
            int maxHp = player.Health.Max;
            UltimateBanner(d, mastery);
            switch (d.id)
            {
                case SpellId.Tempest: StartCoroutine(Tempest(d, rank, mastery)); break;
                case SpellId.DragonFlame:
                    StartCoroutine(Dragon(d, rank, player.Facing, 1f));
                    if (mastery)      // phúc rồng - hồi 15% máu + 25% ATK 5s
                    {
                        player.Heal(Mathf.RoundToInt(player.Health.Max * 0.15f));
                        player.AddAtkBuffAtLeast(0.25f, 5f);
                        PaintFx.Play("aura_fire", P + new Vector3(0f, -0.15f, 0f), 2.2f, 1.2f, 9, 0.06f).Follow(player.transform, new Vector3(0f, -0.15f, 0f)).Grow(0.6f, 1.05f).Fade(0.06f, 0.5f).Tint(new Color(1f, 0.85f, 0.5f, 0.8f));
                    }
                    break;
                case SpellId.MirrorAegis:
                    player.AddIronSkin(0.5f, 6f);
                    player.AddMirror(0.6f * r, 6f);
                    if (mastery) player.AddAtkBuff(0.2f, 6f);
                    player.PlaySpellEffect(SpellId.Barrier, 6f);
                    player.Film(new Color(0.88f, 0.96f, 1f, 1f), 6f);      // màng gương bạc bám người thay bong bóng to
                    break;
                case SpellId.AsuraForm:
                    player.AddAtkBuff(0.45f * r, 8f);
                    player.AddHaste(8f);
                    player.AddSoulLink(0.12f * r, 8f);
                    if (mastery) { player.AddInvulnerable(1.5f); player.StartTwin(0.35f, 8f, false); }
                    StartCoroutine(AsuraAura(8f));
                    player.PlaySpellEffect(SpellId.Overdrive, 8f);
                    break;
                case SpellId.WarBanner: StartCoroutine(Banner(d, rank, mastery)); break;
                case SpellId.PhoenixRebirth:
                    player.Heal(Mathf.RoundToInt(maxHp * 0.25f * r));
                    player.AddSpellRevive(mastery ? 0.8f : 0.5f, 15f);
                    StartCoroutine(PhoenixWings(15f));
                    player.PlaySpellEffect(SpellId.Phoenix, 2f);
                    // khác Phoenix Blessing: mặt trời tái sinh vàng trắng bùng sau lưng
                    PaintFx.Play("fx_sunburst", P + Vector3.up * 1.2f, 2.4f, 0.9f, 9).Grow(0.2f, 1.1f).Spin(30f).Fade(0.05f, 0.45f).Tint(new Color(1f, 1f, 1f, 0.6f));
                    break;
                case SpellId.SacredRain: StartCoroutine(SacredRain(d, rank, mastery)); break;
                case SpellId.AbsoluteZero: StartCoroutine(AbsoluteZero(d, rank, mastery)); break;
                case SpellId.PhantomBlades: StartCoroutine(PhantomBlades(d, rank, mastery)); break;
                case SpellId.BlackHole: StartCoroutine(BlackHole(d, rank, mastery)); break;
                case SpellId.Tsunami: StartCoroutine(TsunamiCast(d, rank, mastery)); break;
            }
        }

        /// <summary>Phép tối thượng: chữ tên phép to + vệt sáng ngang màn hình + khựng hình ngắn.</summary>
        void UltimateBanner(SpellDef d, bool mastered)
        {
            Color c = d.SchoolColor;
            Sfx.Play("ult_cast", 0.85f);       // mọi phép tối thượng có tiếng dâng năng lượng + nổ trầm + ngân
            // đã Mastery -> tên màu vàng (thay cho chữ "Mastery!" riêng hay đè lên tên)
            FloatingText.Spawn(P + new Vector3(0f, 2.8f, 0f), d.name, mastered ? new Color(1f, 0.85f, 0.35f, 1f) : Color.Lerp(c, Color.white, 0.45f), false);
            // vệt sáng ngang + vòng sóng: nhỏ, mờ và nằm SAU nhân vật
            FxObj.Make(Vfx.Streak, P + new Vector3(0f, 1.2f, 0f), new Color(c.r, c.g, c.b, 0.35f), new Vector3(2f, 1f, 1f), new Vector3(12f, 0.1f, 1f), 0.35f, 8, 0.03f, 0.2f);
            FxObj.Make(Vfx.Ring, P + new Vector3(0f, 1f, 0f), new Color(c.r, c.g, c.b, 0.5f), Vector3.one * 0.5f, Vector3.one * 2.8f, 0.35f, 8, 0.02f, 0.2f);
            HitFx.HitStop(0.06f);
            if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.15f, 0.12f);
            SpellFx.Super(d, P + Vector3.up);      // nền tối + camera thu vào người niệm như "super move"
        }

        // ------------------------------------------------------------ Attack
        IEnumerator Tempest(SpellDef d, int rank, bool mastery)
        {
            EnemyController e = Nearest(16f);
            if (e == null) yield break;
            // mây giông tụ trên đầu đối thủ
            var cloud = FxObj.Make(BossFx.Smoke, Chest(e) + new Vector3(0f, 4.5f, 0f), new Color(0.42f, 0.44f, 0.6f, 0.9f), new Vector3(2f, 0.8f, 1f), new Vector3(5f, 1.6f, 1f), 3.2f, 29, 0.15f, 0.85f);
            cloud.follow = e.transform; cloud.followOffset = new Vector3(0f, e.height + 3.5f, 0f);
            // lốc giông + sét vẽ riêng (fx_tempest) phủ lên đối thủ
            PaintFx.Play("fx_tempest", e.transform.position + new Vector3(0f, -0.3f, 0f), 4.6f, 3.2f, 30, 0.03f).Follow(e.transform, new Vector3(0f, -0.3f, 0f))
                .Grow(new Vector2(0.6f, 0.7f), new Vector2(1.05f, 1f)).Fade(0.08f, 0.85f);
            yield return new WaitForSeconds(0.3f);
            for (int n = 0; n < 8 && e != null && !e.Dying; n++)
            {
                WeaponFx.Bolt(e.transform.position + new Vector3(R(-1f, 1f), e.height + 3.5f, 0f), Chest(e) + new Vector3(R(-0.3f, 0.3f), R(-0.4f, 0.3f), 0f), new Color(0.6f, 0.85f, 1f, 1f));
                PaintFx.Strike(Chest(e) + new Vector3(R(-0.3f, 0.3f), 0f, 0f), new Color(0.6f, 0.85f, 1f, 1f), 5.6f);
                Hit(d, e, d.coeff, rank);
                e.ApplySlow(0.7f, 0.6f);
                Vfx.Sparks(Chest(e), 6, new Color(0.8f, 0.9f, 1f, 1f), 7f, Random.value < 0.5f ? 1 : -1);
                if (n % 2 == 0) Sfx.PlayVaried("spell_lightning", 0.55f);
                if (n == 7 && mastery) e.ApplyStun(e.IsBoss ? 0.6f : 1f);
                yield return new WaitForSeconds(0.3f);
            }
        }

        /// <summary>
        /// Rồng lửa vẽ tay (FxArt/fx_dragon: rồng phương Đông cả thân, đầu bên phải) bay uốn lượn ngang qua sân,
        /// đốt mọi đối thủ đầu rồng đi qua, đuôi rơi lửa. Thiếu ảnh thì dùng quả cầu lửa như bản cũ.
        /// </summary>
        IEnumerator Dragon(SpellDef d, int rank, int dir, float mult)
        {
            Camera cam = Camera.main;
            Sprite body = FxArt.Get("fx_dragon");
            float h = 3.4f;                                                     // chiều cao thân rồng (đơn vị thế giới)
            float w = body != null ? h * body.rect.width / body.rect.height : 3.4f;
            float left = cam != null ? ArenaBounds.Left(cam) - w : -14f, right = cam != null ? ArenaBounds.Right(cam) + w : 14f;
            float x = dir > 0 ? left : right, end = dir > 0 ? right + w : left - w;   // x = vị trí ĐẦU rồng
            float baseY = GroundY + 1.6f;
            var go = new GameObject("FireDragon");
            live.Add(go);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = body != null ? body : (FxArt.Get("meteor") != null ? FxArt.Get("meteor") : BossFx.Flame);
            sr.sortingOrder = 34; sr.color = Color.white; sr.flipX = dir < 0;
            float sc = body != null ? h / (body.rect.height / body.pixelsPerUnit) : 3.4f;
            var hit = new HashSet<EnemyController>();
            Sfx.Play("spell_fire", 1f, 0.8f);
            Sfx.Play("boss_roar", 0.55f, 1.3f);
            float t = 0f, nextTrail = 0f;
            while ((dir > 0 && x < end) || (dir < 0 && x > end))
            {
                float dt = Time.deltaTime;
                t += dt;
                x += dir * 14f * dt;
                float y = baseY + Mathf.Sin(t * 6f) * 0.35f;
                // tâm ảnh lùi về sau đầu rồng nửa thân; nghiêng nhẹ theo đường lượn, thân phập phồng như đang uốn
                go.transform.position = new Vector3(x - dir * w * 0.42f, y, 0f);
                go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Cos(t * 6f) * 6f * dir);
                go.transform.localScale = new Vector3(sc * (1f + 0.03f * Mathf.Sin(t * 11f)), sc * (1f + 0.04f * Mathf.Sin(t * 9f + 1f)), 1f);
                sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t / 0.15f));
                if (Time.time >= nextTrail)
                {
                    nextTrail = Time.time + 0.06f;
                    // lửa rơi dọc thân + tàn lửa bay lên
                    float bx = x - dir * R(0.2f, 0.95f) * w;
                    PaintFx.Play("fireburst", new Vector3(bx, y - R(0.2f, 0.9f), 0f), R(1f, 1.7f), 0.5f, 33).Flip(-dir).Grow(0.7f, 0.3f).Fade(0.05f, 0.35f).Move(new Vector3(0f, R(-1.2f, 0.6f), 0f));
                    Vfx.Spawn(Vfx.Dot, new Vector3(bx, y + R(-0.8f, 0.8f), 0f), new Color(1f, 0.8f, 0.3f, 1f), R(0.06f, 0.12f), 0.6f, new Vector2(R(-1f, 1f), R(1f, 3f)), -3f, 0.2f, 35);
                }
                for (int i = 0; i < EnemyController.All.Count; i++)
                {
                    EnemyController e = EnemyController.All[i];
                    if (e == null || e.Dying || hit.Contains(e) || Mathf.Abs(e.transform.position.x - x) > 1.1f) continue;
                    hit.Add(e);
                    Hit(d, e, d.coeff * mult, rank);
                    e.ApplyBleed(Mathf.Max(1, Mathf.RoundToInt(player.Atk * 0.5f * Spells.RankEffect(rank))), 4f);
                    PaintFx.Play("fireburst", e.transform.position + new Vector3(0f, -0.3f, 0f), 2.8f, 0.6f, 9, 0.1f).Grow(0.3f, 1.12f).Fade(0.04f, 0.45f);
                    if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.15f, 0.15f);
                }
                yield return null;
            }
            Destroy(go);
        }
        // ------------------------------------------------------------ Nước
        IEnumerator TsunamiCast(SpellDef d, int rank, bool mastery)
        {
            int dir = player.Facing;
            if (!mastery) { StartCoroutine(Tsunami(d, rank, dir, 1f, 3.3f, true)); yield break; }
            yield return Tsunami(d, rank, dir, 1f, 3.3f, true);
            // Mastery "Undertow" - nước rút kéo đối thủ về sát người chơi rồi choáng
            EnemyController e = Nearest(30f);
            if (e == null || e.Dying) yield break;
            float gap = e.transform.position.x - P.x;
            float pull = Mathf.Abs(gap) - 1.5f;
            if (pull > 0.2f)
            {
                Vfx.Spawn(Vfx.Streak, (e.transform.position + P) * 0.5f + Vector3.up * 0.4f, new Color(0.45f, 0.78f, 1f, 0.7f), Mathf.Abs(gap) * 0.5f, 0.35f, Vector2.zero, 0f, 0.4f, 30);
                e.Knockback(e.transform.position.x + Mathf.Sign(gap) * 2f, pull);
            }
            yield return new WaitForSeconds(0.35f);
            if (e != null && !e.Dying) e.ApplyStun(e.IsBoss ? 0.6f : 1.2f);
        }

        /// <summary>
        /// Sóng thần vẽ tay (FxArt/fx_tsunami, ngọn sóng cuộn về bên phải) dâng lên sau lưng người chơi rồi quét ngang sân.
        /// Sóng nằm SAU nhân vật (lớp 9) để không che hình đánh nhau. Trúng: 2.4x ATK, đối thủ thường bị cuốn theo sóng tới mép sân rồi quật ngã;
        /// boss bị đẩy lùi 2 và choáng 0.8s. carry = false (sóng phụ của Mastery): chỉ gây sát thương.
        /// </summary>
        IEnumerator Tsunami(SpellDef d, int rank, int dir, float mult, float h, bool carry)
        {
            Camera cam = Camera.main;
            Sprite body = FxArt.Get("fx_tsunami", 0.04f);
            float w = body != null ? h * body.rect.width / body.rect.height : 3f;
            float left = cam != null ? ArenaBounds.Left(cam) : -12f, right = cam != null ? ArenaBounds.Right(cam) : 12f;
            float x = P.x - dir * 1.2f;                              // x = mép trước (ngọn sóng), bắt đầu ngay sau lưng
            float wall = dir > 0 ? right - 2f : left + 2f;           // cách mép camera 2: nằm ngã vẫn thấy rõ, không lấp sau ô phép       // đối thủ bị cuốn tới đây
            float end = dir > 0 ? right + w : left - w;
            var go = new GameObject("Tsunami");
            live.Add(go);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = body != null ? body : Vfx.Dot;
            sr.sortingOrder = 9; sr.flipX = dir < 0;
            if (body == null) sr.color = new Color(0.3f, 0.6f, 1f, 0.6f);
            var hit = new HashSet<EnemyController>();
            var carried = new List<EnemyController>();
            Sfx.Play("water_wave", carry ? 1f : 0.7f, carry ? 1f : 1.15f);
            float t = 0f, nextSpray = 0f;
            const float Speed = 12f;
            while ((dir > 0 && x < end) || (dir < 0 && x > end))
            {
                float dt = Time.deltaTime;
                t += dt;
                x += dir * Speed * dt;
                float rise = Mathf.Clamp01(t / 0.35f);                // sóng dâng lên từ mặt đất trong 0.35s
                float hh = h * (0.35f + 0.65f * rise);
                go.transform.position = new Vector3(x - dir * w * 0.5f, GroundY - 0.25f + 0.05f * Mathf.Sin(t * 9f), 0f);
                go.transform.localScale = body != null ? new Vector3(hh * (1f + 0.03f * Mathf.Sin(t * 7f)), hh, 1f) : new Vector3(w, hh, 1f);
                sr.color = new Color(1f, 1f, 1f, 0.92f * Mathf.Clamp01(t / 0.15f));
                if (Time.time >= nextSpray)
                {
                    nextSpray = Time.time + 0.06f;
                    Vfx.Spawn(Vfx.Dot, new Vector3(x - dir * R(0f, 0.6f), GroundY + hh * R(0.55f, 0.95f), 0f), new Color(0.75f, 0.95f, 1f, 0.8f), R(0.05f, 0.11f), 0.5f,
                        new Vector2(dir * R(1f, 3f), R(1f, 3.5f)), -9f, 0.25f, 10);
                }
                for (int i = 0; i < EnemyController.All.Count; i++)
                {
                    EnemyController e = EnemyController.All[i];
                    if (e == null || e.Dying || hit.Contains(e)) continue;
                    if ((e.transform.position.x - x) * dir > 0.4f) continue;     // ngọn sóng chưa tới
                    hit.Add(e);
                    Hit(d, e, d.coeff * mult, rank);
                    Sfx.PlayVaried("water_splash", 0.8f);
                    PaintFx.Play("fx_splash", e.transform.position + new Vector3(0f, -0.15f, 0f), 1.7f, 0.5f, 9, 0.04f).Grow(new Vector2(0.6f, 0.4f), new Vector2(1.05f, 1.05f)).Fade(0.04f, 0.45f);
                    if (!carry) continue;
                    if (e.IsBoss) { e.Knockback(P.x, 2f); e.ApplyStun(0.8f); }
                    else { carried.Add(e); e.ApplyStun(1.2f); }
                    if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.15f, 0.12f);
                }
                // đối thủ bị cuốn: trôi theo ngọn sóng cho tới mép sân
                for (int i = carried.Count - 1; i >= 0; i--)
                {
                    EnemyController e = carried[i];
                    if (e == null || e.Dying) { carried.RemoveAt(i); continue; }
                    float tx = x - dir * 0.7f;
                    if ((tx - wall) * dir >= 0f)
                    {
                        e.transform.position = new Vector3(wall, e.transform.position.y, e.transform.position.z);
                        e.Knockdown(wall - dir);
                        PaintFx.Play("fx_splash", e.transform.position + new Vector3(0f, -0.15f, 0f), 2.2f, 0.55f, 9, 0.04f).Grow(new Vector2(0.6f, 0.4f), new Vector2(1.05f, 1.05f)).Fade(0.04f, 0.45f);
                        Sfx.Play("hit_heavy", 0.8f, 0.8f);
                        Sfx.Play("water_splash", 0.9f, 0.8f);
                        carried.RemoveAt(i);
                        continue;
                    }
                    if ((tx - e.transform.position.x) * dir > 0f) e.transform.position = new Vector3(tx, e.transform.position.y, e.transform.position.z);
                }
                yield return null;
            }
            for (int i = 0; i < carried.Count; i++) if (carried[i] != null && !carried[i].Dying) carried[i].Knockdown(carried[i].transform.position.x - dir);
            Destroy(go);
        }

        // ------------------------------------------------------------ Buff
        IEnumerator MirrorShell(float seconds)
        {
            var go = new GameObject("MirrorShell");
            live.Add(go);
            var sr = go.AddComponent<SpriteRenderer>();
            Sprite shield = FxArt.Get("fx_mirror", 0.04f);      // vòm pha lê gương vẽ riêng
            sr.sprite = shield != null ? shield : BossFx.Bubble; sr.sortingOrder = 24;
            float end = Time.time + seconds;
            while (Time.time < end && player != null && !player.IsDead)
            {
                float k = 0.5f + 0.5f * Mathf.Sin(Time.time * 7f);
                bool painted = shield != null;
                go.transform.position = painted ? P + Vector3.down * 0.1f : P + Vector3.up * 1f;
                go.transform.localScale = (painted ? new Vector3(2.9f, 2.9f, 1f) : new Vector3(1.9f, 2.4f, 1f)) * (1f + 0.04f * k);
                Color c = painted ? Color.Lerp(new Color(0.85f, 0.97f, 1f, 0.55f), new Color(1f, 1f, 1f, 0.8f), k) : Color.Lerp(new Color(0.75f, 0.95f, 1f, 0.35f), new Color(1f, 1f, 1f, 0.55f), k);
                if (end - Time.time < 1f) c.a *= end - Time.time;
                sr.color = c;
                yield return null;
            }
            Destroy(go);
        }

        IEnumerator AsuraAura(float seconds)
        {
            float end = Time.time + seconds, next = 0f, pulse = 0f;
            // bóng Asura sáu tay vẽ riêng (fx_asura) dựng lên sau lưng lúc biến hình, rồi nhịp mờ mỗi 2.5s
            PaintFx.Play("fx_asura", P + new Vector3(0f, -0.25f, 0f), 3.6f, 1.5f, 8, 0.03f).Follow(player.transform, new Vector3(0f, -0.25f, 0f))
                .Grow(new Vector2(0.5f, 0.3f), new Vector2(1.05f, 1.05f)).Fade(0.05f, 0.6f);
            while (Time.time < end && player != null && !player.IsDead)
            {
                if (Time.time >= pulse)
                {
                    pulse = Time.time + 2.5f;
                    if (Time.time > end - seconds + 1f)
                        PaintFx.Play("fx_asura", P + new Vector3(0f, -0.25f, 0f), 3.2f, 1.2f, 8, 0.03f).Follow(player.transform, new Vector3(0f, -0.25f, 0f))
                            .Grow(0.95f, 1.08f).Fade(0.3f, 0.6f).Tint(new Color(1f, 1f, 1f, 0.35f));
                }
                if (Time.time >= next)
                {
                    next = Time.time + 0.14f;      // 0.05 cũ = 20 ngọn lửa / giây quanh người
                    Vector3 q = P + new Vector3(R(-0.4f, 0.4f), R(0.2f, 1.7f), 0f);
                    var f = FxObj.Make(BossFx.Flame, q, new Color(1f, R(0.15f, 0.35f), 0.1f, 0.5f), new Vector3(0.2f, 0.2f, 1f), new Vector3(0.1f, 0.55f, 1f), 0.4f, 26, 0.1f, 0.3f);
                    f.vel = new Vector3(0f, 1.6f, 0f);
                }
                yield return null;
            }
        }

        IEnumerator PhoenixWings(float seconds)
        {
            float end = Time.time + seconds, next = 0f;
            while (Time.time < end && player != null && !player.IsDead)
            {
                if (Time.time >= next)
                {
                    next = Time.time + 0.35f;      // cánh hoa lửa thưa hẳn (0.12 cũ x 2 bên suốt 15 s)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        if (Random.value < 0.5f) continue;
                        Vector3 q = P + new Vector3(s * R(0.3f, 1f), R(1f, 1.8f), 0f);
                        var p = Vfx.Spawn(Vfx.Petal, q, new Color(1f, R(0.45f, 0.75f), 0.15f, 0.8f), R(0.1f, 0.18f), 0.7f, new Vector2(s * R(0.4f, 1.2f), R(0.3f, 1f)), 0f, 0.3f, 26);
                        p.spin = R(-200f, 200f);
                    }
                }
                yield return null;
            }
        }

        IEnumerator Banner(SpellDef d, int rank, bool mastery)
        {
            // cắm sau lưng người chơi, lá cờ bay về phía sau
            float side = player.Facing >= 0 ? -1f : 1f;
            float x = P.x + side * 0.9f, gy = GroundY;
            var root = new GameObject("WarBanner");
            live.Add(root);
            root.transform.position = new Vector3(x, gy, 0f);
            // cờ chiến nobori vẽ tay (FxArt/fx_banner), cắm xuống đất, phấp phới; thiếu ảnh thì dựng cờ đơn giản như cũ
            Transform flag;
            Sprite bannerArt = FxArt.Get("fx_banner", 0.02f);
            if (bannerArt != null)
            {
                var fg = new GameObject("Banner"); fg.transform.SetParent(root.transform, false);
                var fs = fg.AddComponent<SpriteRenderer>(); fs.sprite = bannerArt; fs.sortingOrder = 5; fs.flipX = side < 0f;      // sau nhân vật
                float bs = 4.4f / (bannerArt.rect.height / bannerArt.pixelsPerUnit);
                fg.transform.localScale = new Vector3(bs, bs, 1f);
                flag = fg.transform;
                // cán cờ nằm ở ~8% mép trái ảnh: dời ảnh sang phải để chân cán đúng chỗ cắm (x của người chơi)
                float poleOff = (0.5f - 0.08f) * bannerArt.rect.width / bannerArt.pixelsPerUnit * bs;
                StartCoroutine(BannerPlant(fg.transform, bs, poleOff * side));
            }
            else
            {
                MakeBar(root.transform, new Vector3(0f, 1.6f, 0f), new Vector3(0.12f, 3.2f, 1f), new Color(0.15f, 0.1f, 0.08f, 1f), 20);
                flag = MakeBar(root.transform, new Vector3(0.5f, 2.6f, 0f), new Vector3(0.95f, 1.2f, 1f), new Color(0.75f, 0.1f, 0.1f, 1f), 21);
            }
            var ring = PaintFx.Play("runecircle", new Vector3(x, gy + 0.03f, 0f), 8f, 10.2f, 6).Grow(new Vector2(0.3f, 0.08f), new Vector2(1f, 0.24f)).Fade(0.02f, 0.92f).Tint(new Color(1f, 0.75f, 0.45f, 0.42f)).gameObject;
            live.Add(ring);
            PaintFx.Play("aura_fire", new Vector3(x, gy - 0.1f, 0f), 3.0f, 0.8f, 9, 0.06f).Grow(new Vector2(0.4f, 0.3f), new Vector2(1.2f, 1.1f)).Fade(0.04f, 0.45f).Tint(new Color(1f, 0.85f, 0.5f, 1f));
            Vfx.Dust(root.transform.position, 12, 3f, 0.8f);
            Sfx.Play("boss_slam", 0.6f, 1.3f);
            Sfx.Play("gong", 0.5f, 1.3f);
            float end = Time.time + 10f, tick = 0f, burn = Time.time + 2f;
            while (Time.time < end && player != null && !player.IsDead)
            {
                if (bannerArt == null) flag.localScale = new Vector3(0.95f * (0.92f + 0.08f * Mathf.Sin(Time.time * 6f)), 1.2f, 1f);
                bool near = Mathf.Abs(P.x - x) <= 4f;
                if (Time.time >= tick)
                {
                    tick = Time.time + 1f;
                    if (near)
                    {
                        player.AddAtkBuffAtLeast(0.30f * Spells.RankEffect(rank), 1.2f);
                        player.Heal(Mathf.Max(1, Mathf.RoundToInt(player.Health.Max * 0.02f)));
                        player.AddMana(3f);
                        Vfx.Spawn(Vfx.Dot, P + Vector3.up * 0.3f, new Color(1f, 0.75f, 0.3f, 0.8f), 0.3f, 0.6f, new Vector2(0f, 2f), 0f, 0.3f, 26);
                    }
                }
                if (mastery && Time.time >= burn)
                {
                    burn = Time.time + 2f;
                    for (int i = 0; i < EnemyController.All.Count; i++)
                    {
                        EnemyController e = EnemyController.All[i];
                        if (e == null || e.Dying || Mathf.Abs(e.transform.position.x - x) > 4f) continue;
                        Hit(d, e, 0.5f, rank);
                        PaintFx.Play("fireburst", e.transform.position + new Vector3(0f, -0.25f, 0f), 2.1f, 0.5f, 9, 0.1f).Grow(0.35f, 1.1f).Fade(0.04f, 0.4f);
                    }
                }
                yield return null;
            }
            Destroy(root);
        }

        /// <summary>Cờ cắm xuống: rơi từ trên, nảy nhẹ khi chạm đất, sau đó phấp phới (co giãn ngang + nghiêng nhẹ quanh chân cột).</summary>
        IEnumerator BannerPlant(Transform t, float s, float xOff)
        {
            float t0 = Time.time;
            while (t != null)
            {
                float k = Time.time - t0;
                if (k < 0.18f) t.localPosition = new Vector3(xOff, Mathf.Lerp(3f, 0f, k / 0.18f), 0f);
                else t.localPosition = new Vector3(xOff, 0f, 0f);
                float land = k < 0.18f ? 0f : Mathf.Max(0f, 1f - (k - 0.18f) / 0.35f);
                float sway = Mathf.Sin(Time.time * 3.1f);
                t.localScale = new Vector3(s * (1f + 0.035f * Mathf.Sin(Time.time * 5.3f)), s * (1f - 0.12f * land * Mathf.Sin((k - 0.18f) * 30f)), 1f);
                t.localRotation = Quaternion.Euler(0f, 0f, 1.6f * sway);
                yield return null;
            }
        }

        static Transform MakeBar(Transform parent, Vector3 pos, Vector3 scale, Color c, int order)
        {
            var go = new GameObject("Bar");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PlaceholderSprites.Square; sr.color = c; sr.sortingOrder = order;
            return go.transform;
        }

        // ------------------------------------------------------------ Heal
        IEnumerator SacredRain(SpellDef d, int rank, bool mastery)
        {
            Sfx.Play("heal", 0.9f, 0.8f);
            if (mastery) player.Purify(8f);
            float end = Time.time + 8f, tick = 0f, drop = 0f;
            while (Time.time < end && player != null && !player.IsDead)
            {
                if (Time.time >= drop)
                {
                    drop = Time.time + 0.035f;
                    var s = Vfx.Spawn(Vfx.Streak, new Vector3(P.x + R(-6f, 6f), GroundY + 7f, 0f), new Color(1f, 0.95f, 0.7f, R(0.3f, 0.55f)), 0.32f, 0.45f, new Vector2(-1f, -18f), 0f, 1f, 30);
                    s.faceVelocity = true;
                }
                if (Time.time >= tick)
                {
                    tick = Time.time + 1f;
                    player.Heal(Mathf.Max(1, Mathf.RoundToInt(player.Health.Max * 0.04f * Spells.RankEffect(rank))));
                    Vfx.RingWave(P + Vector3.up * 0.1f, new Color(1f, 0.95f, 0.6f, 0.8f), 0.4f, 2f, 0.4f);
                    EnemyController e = Nearest(8f);
                    if (e != null)
                    {
                        Hit(d, e, d.coeff, rank); Vfx.Burst(Chest(e), 8, new Color(1f, 0.95f, 0.6f, 1f), 3f, 0.4f, 0.1f);
                        // cột mưa sáng vẽ tay (fx_sacredrain) giáng xuống đối thủ
                        PaintFx.Play("fx_sacredrain", e.transform.position + new Vector3(0f, -0.2f, 0f), 4.4f, 0.7f, 36, 0.02f).Grow(new Vector2(0.6f, 0.85f), new Vector2(1f, 1.05f)).Fade(0.05f, 0.5f);
                    }
                    // mưa sáng rơi trên đầu người chơi mỗi nhịp hồi máu
                    PaintFx.Play("fx_sacredrain", P + new Vector3(R(-0.5f, 0.5f), -0.2f, 0f), 4.8f, 0.95f, 8, 0.02f).Grow(new Vector2(0.8f, 0.9f), new Vector2(1.1f, 1.05f)).Fade(0.08f, 0.55f).Tint(new Color(1f, 1f, 1f, 0.7f));
                    PaintFx.Play("aura_heal", P + new Vector3(0f, -0.15f, 0f), 2.1f, 0.7f, 9, 0.06f).Follow(player.transform, new Vector3(0f, -0.15f, 0f)).Grow(0.5f, 1.05f).Fade(0.06f, 0.45f).Tint(new Color(1f, 1f, 0.8f, 0.8f));
                }
                yield return null;
            }
        }

        // ------------------------------------------------------------ Control
        IEnumerator AbsoluteZero(SpellDef d, int rank, bool mastery)
        {
            EnemyController e = Nearest(14f);
            if (e == null) yield break;
            float hold = (e.IsBoss ? 1.2f : 2.5f) * Mathf.Min(1.3f, Spells.RankEffect(rank));
            e.ApplyStun(hold);
            Sfx.Play("spell_ice", 1f, 0.8f);
            // khối băng: hình chữ nhật xanh nhạt bọc người + các mảnh tinh thể nhô ra
            var ice = new GameObject("IceBlock");
            live.Add(ice);
            var sr = ice.AddComponent<SpriteRenderer>();
            sr.sprite = PlaceholderSprites.Square; sr.sortingOrder = 40;
            bool paintedIce = FxArt.Has("iceburst");
            if (paintedIce)
            {
                sr.enabled = false;
                // khối băng giam vẽ riêng (fx_absolutezero) thay cho iceburst + aura_shield dùng chung
                PaintFx.Play("fx_absolutezero", e.transform.position + new Vector3(0f, -0.25f, 0f), e.height * 1.25f, hold, 41, 0.04f).Follow(e.transform, new Vector3(0f, -0.25f, 0f))
                    .Grow(new Vector2(0.7f, 0.2f), new Vector2(1.05f, 1f)).Fade(0.06f, 0.9f).Tint(new Color(1f, 1f, 1f, 0.82f));
            }
            for (int i = 0; i < (paintedIce ? 0 : 6); i++)
            {
                var sh = new GameObject("Crystal"); sh.transform.SetParent(ice.transform, false);
                var ss = sh.AddComponent<SpriteRenderer>(); ss.sprite = BossFx.Shard; ss.sortingOrder = 41; ss.color = new Color(0.85f, 0.97f, 1f, 0.9f);
                sh.transform.localPosition = new Vector3(R(-0.45f, 0.45f), R(-0.3f, 0.45f), 0f);
                sh.transform.localRotation = Quaternion.Euler(0f, 0f, R(-60f, 60f));
                sh.transform.localScale = new Vector3(0.25f, 0.35f, 1f);
            }
            float end = Time.time + hold, t0 = Time.time;
            while (Time.time < end && e != null && !e.Dying)
            {
                float grow = Mathf.Clamp01((Time.time - t0) / 0.25f);
                ice.transform.position = e.transform.position + new Vector3(0f, e.height * 0.5f, 0f);
                ice.transform.localScale = new Vector3(e.width * 1.5f, e.height * 1.1f, 1f) * grow;
                sr.color = new Color(0.65f, 0.9f, 1f, 0.42f + 0.06f * Mathf.Sin(Time.time * 8f));
                if (Random.value < 0.3f) Vfx.Spawn(Vfx.Dot, ice.transform.position + new Vector3(R(-0.6f, 0.6f), R(-1f, 1f), 0f), new Color(0.9f, 1f, 1f, 0.8f), 0.06f, 0.6f, new Vector2(0f, 0.4f), 0f, 0.3f, 42);
                yield return null;
            }
            if (e != null && !e.Dying)
            {
                Vector3 c = Chest(e);
                for (int i = 0; i < 14; i++)
                {
                    float a = R(0f, 6.28f);
                    var f = FxObj.Make(BossFx.Shard, c, new Color(0.8f, 0.96f, 1f, 1f), Vector3.one * R(0.2f, 0.4f), Vector3.one * 0.08f, 0.6f, 42, 0.02f, 0.5f);
                    f.vel = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * R(4f, 8f); f.gravity = -10f; f.spin = R(-500f, 500f);
                }
                FxObj.Make(Vfx.Ring, c, new Color(0.75f, 0.95f, 1f, 0.6f), Vector3.one * 0.5f, Vector3.one * 2.6f, 0.3f, 9, 0.02f, 0.2f);
                PaintFx.Play("iceburst", e.transform.position + new Vector3(0f, -0.3f, 0f), 3.2f, 0.5f, 42, 0.08f).Grow(0.8f, 1.25f).Fade(0.02f, 0.35f);
                Sfx.Play("spell_ice", 1f, 1.2f);
                Sfx.Play("hit_heavy", 0.8f, 1.2f);
                Hit(d, e, d.coeff, rank);
                if (mastery) StartCoroutine(Expose(e, 1.25f, 4f));
                if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.2f, 0.16f);
            }
            Destroy(ice);
        }

        IEnumerator Expose(EnemyController e, float mult, float seconds)
        {
            if (e == null) yield break;
            e.DamageTakenMult *= mult;
            yield return new WaitForSeconds(seconds);
            if (e != null) e.DamageTakenMult /= mult;
        }

        IEnumerator PhantomBlades(SpellDef d, int rank, bool mastery)
        {
            var blades = new List<Transform>();
            for (int i = 0; i < 3; i++)
            {
                var go = new GameObject("PhantomBlade");
                live.Add(go);
                var sr = go.AddComponent<SpriteRenderer>();
                Sprite sl = FxArt.Get("slash_white");
                sr.sprite = sl != null ? sl : BossFx.Shard; sr.color = sl != null ? new Color(0.7f, 0.5f, 1f, 0.95f) : new Color(0.65f, 0.45f, 1f, 0.95f); sr.sortingOrder = 33;
                go.transform.localScale = sl != null ? Vector3.one * 1.1f : new Vector3(0.35f, 0.9f, 1f);
                blades.Add(go.transform);
            }
            Sfx.Play("teleport", 0.8f, 0.8f);
            // quạt kiếm ma vẽ riêng (fx_phantomblades) bung ra sau lưng lúc niệm
            PaintFx.Play("fx_phantomblades", P + new Vector3(0f, 1.6f, 0f), 2.8f, 0.9f, 8).Grow(new Vector2(0.4f, 0.6f), new Vector2(1.1f, 1.05f)).Fade(0.06f, 0.55f);
            float end = Time.time + 8f, next = Time.time + 0.6f;
            int turn = 0;
            while (Time.time < end && player != null && !player.IsDead)
            {
                for (int i = 0; i < blades.Count; i++)
                {
                    float a = Time.time * 3.2f + i * 2.094f;
                    Vector3 q = P + new Vector3(Mathf.Cos(a) * 1.2f, 1.1f + Mathf.Sin(a) * 0.5f, 0f);
                    blades[i].position = q;
                    blades[i].rotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                    if (Random.value < 0.3f) Vfx.Spawn(Vfx.Dot, q, new Color(0.6f, 0.4f, 1f, 0.5f), 0.1f, 0.25f, Vector2.zero, 0f, 0.2f, 32);
                }
                if (Time.time >= next)
                {
                    next = Time.time + 0.6f;
                    EnemyController e = Nearest(3.5f);
                    if (e != null)
                    {
                        Transform b = blades[turn++ % blades.Count];
                        HitFx.Slash(Chest(e), e.transform.position.x >= b.position.x ? 1 : -1, R(-40f, 40f), 2.2f, 0.1f, new Color(0.7f, 0.5f, 1f, 0.95f), 0.15f);
                        PaintFx.Play("fx_phantomblades", Chest(e), 1.5f, 0.35f, 37).Rotate(e.transform.position.x >= b.position.x ? -90f : 90f).Grow(0.5f, 1.1f).Fade(0.03f, 0.45f);
                        Hit(d, e, d.coeff, rank);
                        Sfx.PlayVaried("swing_light", 0.45f);
                    }
                }
                yield return null;
            }
            for (int i = 0; i < blades.Count; i++)
            {
                if (blades[i] == null) continue;
                Vector3 q = blades[i].position;
                Vfx.Burst(q, 12, new Color(0.7f, 0.45f, 1f, 1f), 5f, 0.4f, 0.12f);
                if (mastery)
                {
                    EnemyController e = Nearest(5f);
                    if (e != null) { WeaponFx.Bolt(q, Chest(e), new Color(0.7f, 0.5f, 1f, 1f)); Hit(d, e, 1.0f, rank); }
                }
                Destroy(blades[i].gameObject);
            }
            if (mastery) Sfx.Play("spell_dark", 0.9f, 1.2f);
        }

        IEnumerator BlackHole(SpellDef d, int rank, bool mastery)
        {
            EnemyController e = Nearest(14f);
            if (e == null) yield break;
            Vector3 c = Chest(e) + new Vector3(0f, 0.3f, 0f);
            var core = new GameObject("BlackHole");
            live.Add(core);
            core.transform.position = c;
            Sprite voidSp = FxArt.Get("fx_blackhole");      // hố đen vẽ riêng (lõi đen + đĩa bồi tụ tím), trước dùng chung ảnh "void"
            var sr = core.AddComponent<SpriteRenderer>(); sr.sprite = voidSp != null ? voidSp : Vfx.Dot; sr.color = voidSp != null ? Color.white : new Color(0.02f, 0f, 0.04f, 1f); sr.sortingOrder = 37;
            var ringGo = new GameObject("Rim"); ringGo.transform.SetParent(core.transform, false);
            var rs = ringGo.AddComponent<SpriteRenderer>(); rs.sprite = Vfx.Ring; rs.color = new Color(0.7f, 0.4f, 1f, 0.9f); rs.sortingOrder = 36;
            ringGo.transform.localScale = Vector3.one * 0.68f;
            if (voidSp != null)
            {
                rs.enabled = false;
                // lõi đen ở giữa xoáy + vòng phù chú tím quay ngược phía sau
                var dark = new GameObject("Core"); dark.transform.SetParent(core.transform, false);
                var ds = dark.AddComponent<SpriteRenderer>(); ds.sprite = Vfx.Dot; ds.color = new Color(0.01f, 0f, 0.02f, 0.95f); ds.sortingOrder = 38;
                dark.transform.localScale = Vector3.one * 0.12f;
                PaintFx.Play("runecircle", c, 3.4f, 2.2f, 9).Grow(0.3f, 1f).Spin(-90f).Fade(0.08f, 0.8f).Tint(new Color(0.75f, 0.5f, 1f, 0.55f));
            }
            Sfx.Play("spell_dark", 1f, 0.6f);
            float stun = e.IsBoss ? 1.2f : 2f;
            e.ApplyStun(stun);
            float end = Time.time + 2f, next = Time.time + 0.4f, t0 = Time.time;
            int hits = 0;
            while (Time.time < end)
            {
                float k = Mathf.Clamp01((Time.time - t0) / 0.3f);
                core.transform.localScale = Vector3.one * ((voidSp != null ? 2.1f : 2.0f) * k + 0.08f * Mathf.Sin(Time.time * 20f));
                if (voidSp != null) core.transform.rotation = Quaternion.Euler(0f, 0f, 8f * Mathf.Sin(Time.time * 3f));     // đĩa nghiêng: chỉ lắc nhẹ, không quay tròn
                else core.transform.Rotate(0f, 0f, 360f * Time.deltaTime);
                // hạt bị hút vào
                for (int n = 0; n < 2; n++)
                {
                    float a = R(0f, 6.28f), rad = R(2.5f, 4f);
                    SeekFx.Spawn(c + new Vector3(Mathf.Cos(a) * rad, Mathf.Sin(a) * rad * 0.7f, 0f), core.transform, Vector3.zero, new Color(0.65f, 0.4f, 1f, 0.9f), R(0.08f, 0.15f), R(0.3f, 0.5f), 0f);
                }
                if (e != null && !e.Dying)
                {
                    float dx = c.x - e.transform.position.x;
                    if (Mathf.Abs(dx) > 0.15f && !e.IsBoss) e.transform.position += new Vector3(Mathf.Sign(dx) * Mathf.Min(Mathf.Abs(dx), 3f * Time.deltaTime), 0f, 0f);
                    if (Time.time >= next && hits < 5) { next = Time.time + 0.4f; hits++; Hit(d, e, d.coeff, rank); }
                }
                yield return null;
            }
            // sụp đổ: loé sáng rồi nổ
            FxObj.Make(Vfx.Dot, c, new Color(0.9f, 0.8f, 1f, 1f), Vector3.one * 2.5f, Vector3.one * 0.2f, 0.18f, 38, 0.01f, 0.2f);
            yield return new WaitForSeconds(0.15f);
            FxObj.Make(Vfx.Ring, c, new Color(0.75f, 0.5f, 1f, 0.6f), Vector3.one * 0.4f, Vector3.one * 4.5f, 0.4f, 9, 0.02f, 0.2f);
            PaintFx.Play("arcane", c, 3.2f, 0.5f, 39).Grow(0.3f, 1.25f).Spin(300f).Fade(0.02f, 0.35f).Tint(new Color(0.8f, 0.55f, 1f, 1f));
            Vfx.Burst(c, 16, new Color(0.7f, 0.45f, 1f, 1f), 7f, 0.5f, 0.14f);
            Sfx.Play("boss_slam", 0.9f, 1.1f);
            if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.3f, 0.25f);
            if (e != null && !e.Dying)
            {
                Hit(d, e, 1.5f, rank, mastery);
                if (mastery && e.IsBoss) e.ApplyStun(1f);
            }
            Destroy(core);
        }
    }
}
