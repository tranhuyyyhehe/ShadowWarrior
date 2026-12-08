using UnityEngine;

namespace ShadowWarrior
{
    public class ArrowProjectile : MonoBehaviour
    {
        /// <summary>Độ cao bắn so với height: ngang ngực hình nhìn thấy (đầu thật chỉ ở 0.75 x height, xem BodyBounds).</summary>
        public const float ChestRatio = 0.45f;

        Vector2 vel;
        int atk;
        float dmgMult = 1f, slowMult = 1f, slowSeconds;
        float gravity;
        float groundY = -999f;
        PlayerController target;

        public void Init(float direction, float arrowSpeed, int attackerAtk, PlayerController player)
        {
            float dir = direction >= 0f ? 1f : -1f;
            InitVector(new Vector2(dir * arrowSpeed, 0f), attackerAtk, player, 1f);
        }

        public void InitVector(Vector2 velocity, int attackerAtk, PlayerController player, float damageMult, Color? tint = null)
        {
            vel = velocity;
            atk = attackerAtk;
            target = player;
            dmgMult = damageMult;
            float ang = Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, ang);
            transform.localScale = new Vector3(0.6f, 0.12f, 1f);
            var sr = GetComponentInChildren<SpriteRenderer>();
            // mũi tên vẽ tay (p_arrow: trắng phát sáng, có vệt đuôi) thay cho que màu
            Sprite art = FxArt.Get("p_arrow");
            if (sr != null && art != null)
            {
                sr.sprite = art;
                // Hình của prefab Arrow nằm ngay trên object gốc, nên đặt localPosition = 0 là dời cả mũi tên về giữa màn hình (0,0)
                // -> tên bay cao quá đầu nhân vật và gần như không bao giờ trúng. Chỉ chỉnh khi hình là object con.
                if (sr.transform != transform)
                {
                    sr.transform.localScale = Vector3.one;
                    sr.transform.localPosition = Vector3.zero;
                }
                transform.localScale = Vector3.one * 0.5f;
                sr.color = tint.HasValue ? Color.Lerp(tint.Value, Color.white, 0.25f) : new Color(1f, 0.85f, 0.6f, 1f);
            }
            else if (tint.HasValue && sr != null) sr.color = tint.Value;
        }

        public void SetSlow(float mult, float seconds) { slowMult = mult; slowSeconds = seconds; }
        public void SetGround(float y) { groundY = y; }

        int[] volley;
        /// <summary>Loạt tên bắn cùng lúc: cả loạt chỉ trúng 1 mũi (đứng gần không bị dính cả 5 mũi một lúc).</summary>
        public void SetVolley(int[] hits) { volley = hits; }

        void Update()
        {
            transform.position += (Vector3)(vel * Time.deltaTime);

            var cam = Camera.main;
            if (cam != null)
            {
                float x = transform.position.x;
                if (x < ArenaBounds.Left(cam) - 3f || x > ArenaBounds.Right(cam) + 3f || transform.position.y < groundY - 1.5f && groundY > -900f)
                {
                    Destroy(gameObject);
                    return;
                }
            }

            if (target == null || target.IsDead) return;
            if (volley != null && volley[0] > 0) return;
            Bounds b = target.ColliderBounds;
            Vector3 p = transform.position;
            if (Mathf.Abs(p.x - b.center.x) <= b.extents.x && Mathf.Abs(p.y - b.center.y) <= b.extents.y)
            {
                HitResult r = target.TakeHit(atk, p.x - Mathf.Sign(vel.x == 0f ? 1f : vel.x), null, dmgMult);
                if (r != HitResult.Ignored)
                {
                    if (volley != null) volley[0]++;
                    if (r == HitResult.Damaged && slowSeconds > 0f) target.ApplySlow(slowMult, slowSeconds);
                    Destroy(gameObject);   // né (bất tử) thì mũi tên bay xuyên qua
                }
            }
        }
    }
}
