using System.Collections.Generic;
using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>Quả cầu năng lượng đuổi theo Player. Player đánh trúng sẽ phá được.</summary>
    public class HomingOrb : MonoBehaviour
    {
        static readonly List<HomingOrb> all = new List<HomingOrb>();

        int atk;
        float dmgMult, speed, life, slowMult = 1f, slowSeconds, turn = 1.6f;
        Vector2 dir;
        PlayerController target;
        float born;

        public static HomingOrb Spawn(Vector3 pos, Vector2 initialDir, int attackerAtk, float damageMult, float moveSpeed,
                                      PlayerController player, Color color, float lifetime = 6f, float size = 0.55f)
        {
            var go = new GameObject("Orb");
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            // quả cầu năng lượng vẽ tay (p_orb, trắng -> nhuộm màu); thiếu ảnh thì dùng chấm sáng cũ
            Sprite orb = FxArt.Get("p_orb");
            sr.sprite = orb != null ? orb : Vfx.Dot;
            sr.color = orb != null ? Color.Lerp(color, Color.white, 0.2f) : color;
            sr.sortingOrder = 40;
            go.transform.localScale = Vector3.one * size * (orb != null ? 1.7f : 1f);
            var o = go.AddComponent<HomingOrb>();
            o.atk = attackerAtk;
            o.dmgMult = damageMult;
            o.speed = moveSpeed;
            o.dir = initialDir.normalized;
            o.target = player;
            o.life = lifetime;
            o.born = Time.time;
            return o;
        }

        public HomingOrb SetSlow(float mult, float seconds) { slowMult = mult; slowSeconds = seconds; return this; }
        public HomingOrb SetTurn(float t) { turn = t; return this; }

        void OnEnable() { all.Add(this); }
        void OnDisable() { all.Remove(this); }

        /// <summary>Gọi khi Player vung đòn: phá mọi quả cầu trong vùng.</summary>
        public static void HitAll(Vector2 center, Vector2 size)
        {
            for (int i = all.Count - 1; i >= 0; i--)
            {
                HomingOrb o = all[i];
                if (o == null) continue;
                Vector2 p = o.transform.position;
                if (Mathf.Abs(p.x - center.x) <= size.x * 0.5f + 0.3f && Mathf.Abs(p.y - center.y) <= size.y * 0.5f + 0.3f)
                    o.Pop(true);
            }
        }

        public static void ClearAll()
        {
            for (int i = all.Count - 1; i >= 0; i--) if (all[i] != null) Destroy(all[i].gameObject);
            all.Clear();
        }

        void Pop(bool byPlayer)
        {
            Color oc = GetComponent<SpriteRenderer>().color;
            Vfx.Burst(transform.position, 8, oc, 3f, 0.3f, 0.12f);
            PaintFx.Play("p_impact", transform.position, 1.2f, 0.25f, 41).Grow(0.3f, 1.1f).Fade(0.02f, 0.3f).Tint(oc);
            if (byPlayer) Sfx.PlayVaried("hit", 0.5f);
            Destroy(gameObject);
        }

        void Update()
        {
            if (target == null || target.IsDead || Time.time - born > life) { Pop(false); return; }
            Vector3 aim = target.transform.position + new Vector3(0f, 1f, 0f);
            Vector2 want = ((Vector2)(aim - transform.position)).normalized;
            dir = Vector2.Lerp(dir, want, turn * Time.deltaTime).normalized;
            transform.position += (Vector3)(dir * speed * Time.deltaTime);
            transform.localScale = Vector3.one * (transform.localScale.x + Mathf.Sin(Time.time * 18f) * 0.002f);
            transform.Rotate(0f, 0f, 300f * Time.deltaTime);      // xoáy năng lượng quay tròn

            Bounds b = target.ColliderBounds;
            if (b.Contains(new Vector3(transform.position.x, transform.position.y, b.center.z)))
            {
                HitResult r = target.TakeHit(atk, transform.position.x - dir.x, null, dmgMult);
                if (r == HitResult.Ignored) return;
                if (r == HitResult.Damaged && slowSeconds > 0f) target.ApplySlow(slowMult, slowSeconds);
                Pop(false);
            }
        }
    }
}
