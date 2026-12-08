using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>
    /// Camera đấu 1v1 "thở" theo trận như game đối kháng - hai bên áp sát thì thu gần tối đa 8%, lùi xa thì trả về khung gốc;
    /// tâm khung trôi nhẹ về giữa hai đấu sĩ; nhảy cao thì nâng khung lên một chút. Chỉ thu gần (không bao giờ lộ mép ảnh nền),
    /// mép dưới giữ cố định để nền đất không trôi. Biên sân (ArenaBounds) khoá theo khung gốc nên không đổi luật chơi.
    /// Nhường hoàn toàn cho camera K.O. (KoCamera) khi nó chạy; dời camera bằng độ lệch nên cộng được với rung màn hình.
    /// </summary>
    public class DuelCamera : MonoBehaviour
    {
        Camera cam;
        PlayerController player;
        DuelManager duel;
        float size0, groundY;
        Vector3 pos0;
        Vector3 applied;          // độ lệch vị trí đang cộng vào camera
        float zoom = 1f;          // 1 = khung gốc, < 1 = thu gần
        Vector2 centerOff;

        public const float MaxZoomIn = 0.92f;

        static DuelCamera current;
        float punchAmt, punchStart = -9f, punchLen = 0.5f, punchX;

        /// <summary>Thu gần thêm `amount` (0.05 = 5%) về phía `at` rồi trả lại trong `seconds` giây (theo thời gian thật).</summary>
        public static void Punch(Vector3 at, float amount, float seconds)
        {
            if (current == null || !GameSettings.ScreenShake) return;
            current.punchAmt = amount; current.punchX = at.x;
            current.punchStart = Time.unscaledTime; current.punchLen = Mathf.Max(0.1f, seconds);
        }

        float PunchNow()
        {
            float t = (Time.unscaledTime - punchStart) / punchLen;
            if (t < 0f || t >= 1f) return 0f;
            return punchAmt * (t < 0.15f ? Mathf.SmoothStep(0f, 1f, t / 0.15f) : 1f - Mathf.SmoothStep(0f, 1f, (t - 0.15f) / 0.85f));
        }

        public static DuelCamera Attach(Camera cam, PlayerController p, DuelManager dm, float groundY)
        {
            if (cam == null || !cam.orthographic) return null;
            var old = cam.GetComponent<DuelCamera>();
            if (old != null) Destroy(old);
            var dc = cam.gameObject.AddComponent<DuelCamera>();
            dc.cam = cam; dc.player = p; dc.duel = dm; dc.groundY = groundY;
            current = dc;
            dc.size0 = cam.orthographicSize;
            dc.pos0 = cam.transform.position;
            float hw = dc.size0 * cam.aspect;
            ArenaBounds.SetBase(dc.pos0.x - hw, dc.pos0.x + hw);
            return dc;
        }

        void OnDestroy()
        {
            ArenaBounds.ClearBase();
            if (cam != null && !KoCamera.Active) { cam.transform.position -= applied; cam.orthographicSize = size0; }
        }

        void LateUpdate()
        {
            if (cam == null || KoCamera.Active) return;
            float dt = Time.unscaledDeltaTime;
            if (Time.timeScale <= 0f) return;                         // Pause: đứng yên
            EnemyController e = duel != null ? duel.Opponent : null;
            float targetZoom = 1f;
            Vector2 targetOff = Vector2.zero;
            if (player != null && e != null && !e.Dying && !player.IsDead && GameSettings.ScreenShake)      // tắt "Screen shake" (người dễ say chuyển động) thì khung đứng yên
            {
                Vector3 a = player.transform.position, b = e.transform.position;
                float dist = Mathf.Abs(a.x - b.x);
                targetZoom = Mathf.Lerp(MaxZoomIn, 1f, Mathf.InverseLerp(2.2f, 7.5f, dist));
                float sz = size0 * targetZoom, hw0 = size0 * cam.aspect, hw = sz * cam.aspect;
                float mid = (a.x + b.x) * 0.5f;
                float marginX = hw0 - hw;
                targetOff.x = Mathf.Clamp((mid - pos0.x) * 0.6f, -marginX, marginX);
                // giữ mép dưới cố định (nền đất không trôi), nhảy cao thì nâng khung trong phần dư phía trên
                float drop = -(size0 - sz);
                float air = Mathf.Max(a.y, b.y) - groundY;
                float lift = Mathf.Clamp((air - 1.6f) * 0.3f, 0f, 2f * (size0 - sz));
                targetOff.y = drop + lift;
            }
            float k = 1f - Mathf.Exp(-dt * 2.6f);
            zoom = Mathf.Lerp(zoom, targetZoom, k);
            centerOff = Vector2.Lerp(centerOff, targetOff, k);
            // cú thu nhanh của phép tối thượng cộng lên trên (không làm trễ nhịp "thở" bình thường)
            float pz = PunchNow();
            float zNow = Mathf.Max(MaxZoomIn - 0.06f, zoom - pz);
            Vector2 off = centerOff;
            if (pz > 0f) off.x = Mathf.Lerp(centerOff.x, punchX - pos0.x, Mathf.Clamp01(pz / Mathf.Max(0.001f, punchAmt)) * 0.35f);
            // ràng buộc lại theo mức thu gần hiện tại (không lộ mép nền dù đang chuyển dần)
            float s = size0 * zNow;
            float mx = (size0 - s) * cam.aspect, my = size0 - s;
            float zmx = (size0 - size0 * zoom) * cam.aspect, zmy = size0 - size0 * zoom;
            centerOff.x = Mathf.Clamp(centerOff.x, -zmx, zmx);
            centerOff.y = Mathf.Clamp(centerOff.y, -zmy, zmy);
            off.x = Mathf.Clamp(off.x, -mx, mx);
            off.y = Mathf.Clamp(pz > 0f ? centerOff.y - (size0 * zoom - s) : centerOff.y, -my, my);      // mép dưới vẫn giữ cố định khi thu thêm
            cam.orthographicSize = s;
            Vector3 want = new Vector3(off.x, off.y, 0f);
            cam.transform.position += want - applied;
            applied = want;
        }
    }
}
