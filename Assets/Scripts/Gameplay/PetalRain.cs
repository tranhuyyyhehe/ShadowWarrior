using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>Cánh hoa rơi chậm làm nền cho Home / Gameplay.</summary>
    public class PetalRain : MonoBehaviour
    {
        public float interval = 0.55f;
        public int sortingOrder = -50;
        public Color colorA = new Color(1f, 0.78f, 0.86f, 0.55f);
        public Color colorB = new Color(1f, 0.92f, 0.95f, 0.5f);

        float next;
        Camera cam;

        void Start()
        {
            cam = Camera.main;
            // Rải sẵn một ít để mới vào màn đã có hoa.
            if (GameSettings.BgMotion) for (int i = 0; i < GameSettings.Scale(8); i++) SpawnOne(true);
        }

        void Update()
        {
            if (Time.timeScale <= 0f || !GameSettings.BgMotion) return;
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            next -= Time.deltaTime;
            if (next > 0f) return;
            next = interval * Random.Range(0.6f, 1.4f) / GameSettings.EffectDensity;
            SpawnOne(false);
        }

        void SpawnOne(bool anywhere)
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            float hh = cam.orthographicSize;
            float hw = hh * cam.aspect;
            Vector3 c = cam.transform.position;
            float x = c.x + Random.Range(-hw, hw);
            float y = anywhere ? c.y + Random.Range(-hh, hh) : c.y + hh + 0.3f;
            Color col = Color.Lerp(colorA, colorB, Random.value);
            float life = (y - (c.y - hh)) / 0.9f;
            var p = Vfx.Spawn(Vfx.Petal, new Vector3(x, y, 0f), col, Random.Range(0.12f, 0.22f), Mathf.Max(1f, life),
                new Vector2(Random.Range(-0.3f, 0.1f), Random.Range(-1.1f, -0.6f)), 0f, 1f, sortingOrder);
            p.spin = Random.Range(-120f, 120f);
            p.swayAmp = Random.Range(0.3f, 0.8f);
            p.swayFreq = Random.Range(1f, 2.2f);
            p.swayPhase = Random.value * 6.28f;
        }
    }
}
