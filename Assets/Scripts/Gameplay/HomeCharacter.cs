using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>Nhân vật ở Home: Idle đầy đủ / nhẹ / đứng yên theo GameSettings.HomeIdle.</summary>
    public class HomeCharacter : MonoBehaviour
    {
        static HomeCharacter instance;
        Animator animator;
        VisualMotion motion;

        void Awake() { instance = this; animator = GetComponent<Animator>(); motion = GetComponent<VisualMotion>(); }
        void Start() { Apply(); }
        void OnDestroy() { if (instance == this) instance = null; }

        public static void ApplyAll() { if (instance != null) instance.Apply(); }

        void Apply()
        {
            int mode = GameSettings.HomeIdle;
            if (animator != null) animator.speed = mode == 0 ? 1f : (mode == 1 ? 0.45f : 0f);
            if (motion != null) motion.idleAmount = mode == 0 ? 1f : (mode == 1 ? 0.35f : 0f);
        }
    }
}
