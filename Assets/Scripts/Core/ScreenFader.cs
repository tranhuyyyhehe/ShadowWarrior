using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShadowWarrior
{
    /// <summary>Màn đen mờ dần khi chuyển scene (chạy bằng thời gian thật).</summary>
    public class ScreenFader : MonoBehaviour
    {
        static ScreenFader instance;

        public static ScreenFader I
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("ScreenFader");
                    instance = go.AddComponent<ScreenFader>();
                }
                return instance;
            }
        }

        public float fadeOut = 0.25f;
        public float fadeIn = 0.35f;

        CanvasGroup group;
        bool busy;

        void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            DontDestroyOnLoad(gameObject);

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5000;
            group = gameObject.AddComponent<CanvasGroup>();
            var imgGo = new GameObject("Black");
            imgGo.transform.SetParent(transform, false);
            var img = imgGo.AddComponent<Image>();
            img.color = Color.black;
            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            SetAlpha(0f);
        }

        void SetAlpha(float a)
        {
            group.alpha = a;
            group.blocksRaycasts = a > 0.01f;
        }

        /// <summary>Bắt đầu game từ màn đen rồi sáng dần.</summary>
        public void FadeFromBlack()
        {
            StopAllCoroutines();
            busy = false;
            StartCoroutine(Fade(1f, 0f, fadeIn));
        }

        public void Load(string scene)
        {
            if (busy) return;
            StartCoroutine(LoadRoutine(scene));
        }

        IEnumerator LoadRoutine(string scene)
        {
            busy = true;
            yield return Fade(group.alpha, 1f, fadeOut);
            SceneManager.LoadScene(scene);
            yield return null;
            yield return Fade(1f, 0f, fadeIn);
            busy = false;
        }

        IEnumerator Fade(float from, float to, float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                SetAlpha(Mathf.Lerp(from, to, Mathf.Clamp01(t / seconds)));
                yield return null;
            }
            SetAlpha(to);
        }
    }
}
