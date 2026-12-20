// Dosya: Assets/_Project/Scripts/UI/PauseMenuUI.cs
// Eklenecek obje: _Systems > SystemsCanvas > PauseMenu (her zaman aktif kalan boş obje).
// "Panel" alanı: içinde butonlar olan, başta kapalı çocuk obje.
// Görev: Esc / Start ile açılan menü: Devam, Kaydet, Ana Menü, Çık.
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GameCore
{
    public class PauseMenuUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button saveButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private Button quitButton;

        private GameManager gm;

        private void Start()
        {
            YaziTipleri.Agaca(transform);
            gm = GameManager.Instance;
            if (gm != null) gm.StateChanged += OnStateChanged;

            if (resumeButton != null) resumeButton.onClick.AddListener(() => { if (gm != null) gm.Resume(); });
            if (saveButton != null) saveButton.onClick.AddListener(() => { if (gm != null) gm.SaveGame(); });
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(() => { if (gm != null) gm.ReturnToMainMenu(); });
            if (quitButton != null) quitButton.onClick.AddListener(() => { if (gm != null) gm.QuitGame(); });

            if (panel != null) panel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (gm != null) gm.StateChanged -= OnStateChanged;
        }

        private void OnStateChanged(GameState oldState, GameState newState)
        {
            bool show = newState == GameState.Paused;
            if (panel != null) panel.SetActive(show);

            // Gamepad ile gezinmek için ilk butonu seç.
            if (show && resumeButton != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
            }
        }
    }
}
