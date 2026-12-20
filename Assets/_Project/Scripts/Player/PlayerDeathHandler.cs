// Dosya: Assets/_Project/Scripts/Player/PlayerDeathHandler.cs
// Eklenecek obje: Player (Health ile aynı obje).
// Görev: Oyuncu ölünce ekranda mesaj gösterir, kısa bir süre sonra son kayda döner
// (kayıt yoksa ana menüye). Health > Destroy Delay On Death oyuncuda -1 olmalı.
using System.Collections;
using UnityEngine;

namespace GameCore
{
    [RequireComponent(typeof(Health))]
    public class PlayerDeathHandler : MonoBehaviour
    {
        [SerializeField] private string message = "Lykiay düştü...";
        [Tooltip("Mesajdan sonra son kayda dönmeden önce beklenecek gerçek süre (sn).")]
        [SerializeField] private float reloadDelay = 2.8f;

        private Health health;

        private void Awake()
        {
            health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            health.Died += OnDied;
        }

        private void OnDisable()
        {
            health.Died -= OnDied;
        }

        private void OnDied()
        {
            HUDController.ShowMessage(message, reloadDelay);
            IsometricCameraFollow cam = Camera.main != null ? Camera.main.GetComponent<IsometricCameraFollow>() : null;
            if (cam != null) cam.AddShake(0.6f);
            StartCoroutine(ReloadAfterDelay());
        }

        private IEnumerator ReloadAfterDelay()
        {
            yield return new WaitForSecondsRealtime(reloadDelay);

            GameManager gm = GameManager.Instance;
            if (gm == null) yield break;
            // Bu arada menüye dönüldüyse veya sahne değiştiyse bir şey yapma.
            if (gm.State == GameState.MainMenu || gm.State == GameState.Loading) yield break;
            if (gm.State == GameState.Paused) gm.Resume();
            gm.ReloadLastSave();
        }
    }
}
