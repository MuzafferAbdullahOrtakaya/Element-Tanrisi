// Dosya: Assets/_Project/Scripts/UI/ScreenFader.cs
// Eklenecek obje: _Systems > SystemsCanvas > Fader (tam ekran siyah Image). CanvasGroup otomatik eklenir.
// Fader, SystemsCanvas'ın EN ALTTAKİ çocuğu olmalı ki her şeyin üstünde çizilsin.
// Görev: Ekranı karartır / aydınlatır. Zaman durmuşken de çalışır.
using System.Collections;
using UnityEngine;

namespace GameCore
{
    [RequireComponent(typeof(CanvasGroup))]
    public class ScreenFader : MonoBehaviour
    {
        [SerializeField] private float defaultDuration = 0.35f;
        [Tooltip("Oyun açılışında siyahtan aydınlansın mı?")]
        [SerializeField] private bool fadeInOnStart = true;

        private CanvasGroup group;
        private int fadeVersion;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = fadeInOnStart ? 1f : 0f;
            group.blocksRaycasts = fadeInOnStart;
            group.interactable = false;
        }

        private void Start()
        {
            if (fadeInOnStart) StartCoroutine(FadeIn());
        }

        public IEnumerator FadeOut(float duration = -1f)
        {
            return FadeTo(1f, duration < 0f ? defaultDuration : duration);
        }

        public IEnumerator FadeIn(float duration = -1f)
        {
            return FadeTo(0f, duration < 0f ? defaultDuration : duration);
        }

        public IEnumerator FadeTo(float targetAlpha, float duration)
        {
            int version = ++fadeVersion; // Yeni bir kararma başlarsa eskisi kendiliğinden durur.
            group.blocksRaycasts = true;

            float start = group.alpha;
            float time = 0f;
            while (time < duration)
            {
                if (version != fadeVersion) yield break;
                time += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(start, targetAlpha, time / duration);
                yield return null;
            }

            if (version != fadeVersion) yield break;
            group.alpha = targetAlpha;
            group.blocksRaycasts = targetAlpha > 0.01f;
        }
    }
}
