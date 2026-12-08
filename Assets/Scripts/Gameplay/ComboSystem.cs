using System.Collections;
using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>
    /// Combo phép: mỗi phép có nguyên tố để lại dấu trên đối thủ (5s, có icon nguyên tố trên đầu). Phép kế tiếp chạm dấu -> phản ứng (SpellCombos).
    /// Mỗi combo có hiệu ứng riêng (ComboFx) + banner icon và tên giữa màn hình (ComboBanner).
    /// Gắn cùng GameObject với SpellController; SpellController.Cast gọi BeforeCast ngay trước khi phép tác dụng.
    /// </summary>
    public class ComboSystem : MonoBehaviour
    {
        PlayerController player;
        SpellController spells;
        float nextCombo;

        /// <summary>Phát ra khi một combo kích hoạt (HUD, thống kê, công cụ test).</summary>
        public static event System.Action<ComboId> Triggered;

        public void Init(PlayerController p, SpellController s) { player = p; spells = s; }

        EnemyController Target()
        {
            EnemyController best = null;
            float bd = 14f;
            for (int i = 0; i < EnemyController.All.Count; i++)
            {
                EnemyController e = EnemyController.All[i];
                if (e == null || e.Dying || e.IsHidden) continue;
                float dx = e.transform.position.x - player.transform.position.x;
                float dd = Mathf.Abs(dx) + (dx * player.Facing < 0f ? 1.5f : 0f);
                if (dd < bd) { bd = dd; best = e; }
            }
            return best;
        }

        static Vector3 Chest(EnemyController e) { return e.transform.position + new Vector3(0f, e.height * 0.55f, 0f); }

        /// <summary>Gọi ngay trước khi phép d tác dụng: kiểm tra combo, đặt hệ số sát thương cho phép này, cập nhật dấu.</summary>
        public void BeforeCast(SpellDef d, int rank)
        {
            SpellElement el = SpellCombos.ElementOf(d.id);
            EnemyController e = Target();
            if (e == null) return;
            bool attackLike = el != SpellElement.None;
            ComboDef combo = null;
            SpellElement mark = Time.time < e.ElementMarkUntil ? e.ElementMark : SpellElement.None;
            if (Time.time >= nextCombo)
            {
                if (attackLike) combo = SpellCombos.React(mark, el);
                bool big = d.school == SpellSchool.Attack ? d.coeff >= 2f : d.tier >= 5 && d.coeff >= 1.5f;
                if (combo == null && attackLike && big && (e.IsStunned || e.IsDown)) combo = SpellCombos.Get(ComboId.Execution);
                if (combo == null && attackLike && player.AtkBuffActive) combo = SpellCombos.Get(ComboId.Empower);
            }
            if (combo != null)
            {
                nextCombo = Time.time + SpellCombos.ComboCooldown;
                e.ElementMarkUntil = 0f;            // phản ứng tiêu hao dấu
                Apply(combo, d, rank, e, mark, el);
            }
            else if (attackLike)
            {
                e.ElementMark = el;
                e.ElementMarkUntil = Time.time + SpellCombos.MarkSeconds;
                ElementMarker.Show(e);
            }
        }

        void Apply(ComboDef c, SpellDef d, int rank, EnemyController e, SpellElement mark, SpellElement cast)
        {
            float k = Spells.RankEffect(rank);
            Vector3 pp = player.transform.position;
            switch (c.id)
            {
                case ComboId.SteamBurst:
                    player.SetSpellBoost(1.8f, false, 3f);
                    e.ApplyStun(e.IsBoss ? 0.3f : 0.6f);
                    ComboFx.SteamBurst(e);
                    break;
                case ComboId.ThermalShock:
                    player.SetSpellBoost(1.6f, false, 3f);
                    e.ApplySlow(0.5f, 3f);
                    ComboFx.ThermalShock(e);
                    break;
                case ComboId.Shatter:
                    StartCoroutine(ComboFx.Shatter(e, () => { BonusHit(e, 1.5f, rank); e.ApplyStun(e.IsBoss ? 0.5f : 1f); }));
                    break;
                case ComboId.Overload:
                    BonusHit(e, 1.5f, rank);
                    e.Knockback(pp.x, e.IsBoss ? 0.6f : 2f);
                    ComboFx.Overload(e);
                    break;
                case ComboId.Firestorm:
                    e.ApplyBleed(Mathf.Max(1, Mathf.RoundToInt(player.Atk * 0.6f * k)), 4f);
                    StartCoroutine(ComboFx.Firestorm(e, 3f));
                    break;
                case ComboId.Conduction:
                    StartCoroutine(ComboFx.Conduction(e, () => BonusHit(e, 0.6f, rank)));
                    break;
                case ComboId.GlacierCrush:
                    StartCoroutine(ComboFx.GlacierCrush(pp, e, player.Facing, () =>
                    {
                        BonusHit(e, 1.2f, rank);
                        if (e.IsBoss) e.ApplyStun(0.6f); else e.Knockdown(pp.x);
                    }));
                    break;
                case ComboId.Eclipse:
                    player.SetSpellBoost(1.2f, true, 3f);
                    StartCoroutine(ComboFx.Eclipse(e));
                    break;
                case ComboId.Twilight:
                    player.Heal(Mathf.Max(1, Mathf.RoundToInt(player.Health.Max * 0.10f)));
                    player.AddMana(15f);
                    StartCoroutine(ComboFx.Twilight(player.transform, e));
                    break;
                case ComboId.NightChain:
                    player.AddMana(spells.ManaOf(d) * 0.4f);
                    spells.CutCooldown(d.id, 0.3f);
                    StartCoroutine(ComboFx.NightChain(player.transform, e));
                    break;
                case ComboId.Execution:
                    player.SetSpellBoost(1.5f, false, 3f);
                    ComboFx.Execution(e, player.Facing);
                    break;
                case ComboId.Empower:
                    player.SetSpellBoost(1.25f, false, 3f);
                    StartCoroutine(ComboFx.Empower(player.transform));
                    break;
                case ComboId.Electrocute:
                    player.SetSpellBoost(1.5f, false, 3f);
                    StartCoroutine(ComboFx.Electrocute(e, () => { if (e != null && !e.Dying) e.ApplyStun(e.IsBoss ? 0.4f : 0.8f); }));
                    break;
                case ComboId.FlashFreeze:
                    player.SetSpellBoost(1.3f, false, 3f);
                    e.ApplyStun(e.IsBoss ? 0.6f : 1.5f);
                    ComboFx.FlashFreeze(e);
                    break;
                default:
                    player.SetSpellBoost(1.15f, false, 3f);
                    ComboFx.Resonance(e, mark, cast);
                    break;
            }
            ComboBanner.Show(c);
            HitFx.HitStop(c.id == ComboId.Execution ? 0.16f : 0.07f);
            Discover(c);
            if (Triggered != null) Triggered(c.id);
        }

        void BonusHit(EnemyController e, float coeff, int rank)
        {
            if (e == null || e.Dying) return;
            e.TakeDamage(player.SpellDamage(coeff, rank, e.Def, e.IsElite || e.IsBoss), float.NaN, true);
        }

        /// <summary>Lần đầu kích hoạt combo: ghi vào sổ + thưởng Gold.</summary>
        void Discover(ComboDef c)
        {
            GameManager gm = GameManager.I;
            if (gm == null || gm.Training) return;
            var p = gm.Progress;
            if (p.combosFound.Contains((int)c.id)) return;
            p.combosFound.Add((int)c.id);
            p.gold += SpellCombos.DiscoverGold;
            gm.SaveNow();
            ComboBanner.Discovered(c);
            Sfx.Play("ui_levelup", 0.7f);
        }
    }

    /// <summary>Icon nguyên tố nổi trên đầu đối thủ khi đang có dấu; nhấp nháy khi sắp hết.</summary>
    public class ElementMarker : MonoBehaviour
    {
        EnemyController e;
        SpriteRenderer sr, glow;
        SpellElement shown = SpellElement.None;
        float pop;

        public static void Show(EnemyController e)
        {
            var m = e.GetComponent<ElementMarker>();
            if (m == null) { m = e.gameObject.AddComponent<ElementMarker>(); m.Build(e); }
            m.pop = 1f;
            m.shown = SpellElement.None;
            Sfx.Play("ui_tab", 0.4f, 1.4f);
        }

        void Build(EnemyController en)
        {
            e = en;
            var g = new GameObject("MarkGlow");
            g.transform.SetParent(transform, false);
            glow = g.AddComponent<SpriteRenderer>();
            glow.sprite = Vfx.Dot; glow.sortingOrder = 43;
            var go = new GameObject("ElementMark");
            go.transform.SetParent(transform, false);
            sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 44;
        }

        void LateUpdate()
        {
            if (e == null || sr == null) return;
            bool on = !e.Dying && !e.IsHidden && Time.time < e.ElementMarkUntil && e.ElementMark != SpellElement.None;
            sr.enabled = glow.enabled = on;
            if (!on) return;
            if (shown != e.ElementMark)
            {
                shown = e.ElementMark;
                sr.sprite = Icons.Get(SpellCombos.ElementIcon(shown));
            }
            float left = e.ElementMarkUntil - Time.time;
            pop = Mathf.MoveTowards(pop, 0f, Time.deltaTime * 4f);
            float s = 0.22f * (1f + 0.5f * pop);
            // bám theo đỉnh hình thật của đối thủ
            float targetY = e.transform.position.y + BodyBounds.HeadY(e) * Mathf.Max(0.01f, transform.lossyScale.y) + 0.45f;
            markY = markY < -999f ? targetY : Mathf.Lerp(markY, targetY, 1f - Mathf.Exp(-12f * Time.deltaTime));
            Vector3 pos = new Vector3(e.transform.position.x, markY + 0.06f * Mathf.Sin(Time.time * 4f), 0f);
            sr.transform.position = pos; glow.transform.position = pos;
            sr.transform.localScale = Vector3.one * s / Mathf.Max(0.01f, transform.lossyScale.x);
            float blink = left < 1.5f ? (0.55f + 0.45f * Mathf.Sin(Time.time * 18f)) : 1f;
            sr.color = new Color(1f, 1f, 1f, blink);
            Color c = SpellCombos.ElementColor(shown); c.a = 0.45f * blink;
            glow.color = c;
            glow.transform.localScale = Vector3.one * 0.8f * (1f + 0.15f * Mathf.Sin(Time.time * 6f)) / Mathf.Max(0.01f, transform.lossyScale.x);
        }

        float markY = -9999f;
    }
}
