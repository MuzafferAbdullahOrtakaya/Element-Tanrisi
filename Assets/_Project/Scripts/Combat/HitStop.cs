// Dosya: Assets/_Project/Scripts/Combat/HitStop.cs
// Objeye eklenmez. Kodun her yerinden çağrılır: HitStop.Request(0.06f);
// Görev: Vuruş anında oyunu çok kısa süre neredeyse durdurur ("vuruş hissi").
// Sadece Playing durumunda çalışır; duraklatma menüsüyle çakışmaz.
using UnityEngine;

namespace GameCore
{
    public static class HitStop
    {
        private const float SlowScale = 0.05f;

        private static Runner runner;
        private static float until;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            runner = null;
            until = 0f;
        }

        /// <summary>Oyunu verilen gerçek süre (sn) boyunca yavaşlatır. Üst üste çağrılırsa en uzunu geçerli olur.</summary>
        public static void Request(float duration)
        {
            if (duration <= 0f) return;
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.State != GameState.Playing) return;

            if (runner == null)
            {
                GameObject go = new GameObject("HitStop");
                go.hideFlags = HideFlags.HideInHierarchy;
                Object.DontDestroyOnLoad(go);
                runner = go.AddComponent<Runner>();
            }

            until = Mathf.Max(until, Time.unscaledTime + duration);
            Time.timeScale = SlowScale;
            runner.enabled = true;
        }

        private class Runner : MonoBehaviour
        {
            private void Update()
            {
                if (Time.unscaledTime < until) return;

                // Bu arada duraklatıldıysa (timeScale 0) veya başka bir sistem değiştirdiyse dokunma.
                if (Mathf.Approximately(Time.timeScale, SlowScale)) Time.timeScale = 1f;
                enabled = false;
            }
        }
    }
}
