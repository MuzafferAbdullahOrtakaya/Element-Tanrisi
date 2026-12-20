// Dosya: Assets/_Project/Scripts/UI/MainMenuUI.cs
// Eklenecek obje: MainMenu sahnesindeki Canvas. Butonları Inspector'dan bağlayın.
// Görev: Yeni Oyun, Devam Et (kayıt yoksa pasif), Çık.
// DİKKAT: MainMenu sahnesinde EventSystem OLMAMALI; _Systems prefabı kendi EventSystem'ini getirir.
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GameCore
{
    public class MainMenuUI : MonoBehaviour
    {
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button quitButton;

        private void Start()
        {
            YaziTipleri.Agaca(transform);
            bool hasSave = SaveSystem.HasSave();
            if (continueButton != null) continueButton.interactable = hasSave;

            if (newGameButton != null) newGameButton.onClick.AddListener(OnNewGame);
            if (continueButton != null) continueButton.onClick.AddListener(OnContinue);
            if (quitButton != null) quitButton.onClick.AddListener(OnQuit);

            Button first = hasSave && continueButton != null ? continueButton : newGameButton;
            if (first != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(first.gameObject);
            }
        }

        private void OnNewGame()
        {
            if (GameManager.Instance != null) GameManager.Instance.NewGame();
        }

        private void OnContinue()
        {
            if (GameManager.Instance != null) GameManager.Instance.ContinueGame();
        }

        private void OnQuit()
        {
            if (GameManager.Instance != null) GameManager.Instance.QuitGame();
        }
    }
}
