// Dosya: Assets/_Project/Scripts/UI/HUDController.cs
// Eklenecek obje: _Systems > SystemsCanvas > HUD (her zaman aktif kalan boş obje)
// Görev: Etkileşim yazısı ("[E] İncele"), oyuncu can çubuğu, seçili element, "Kaydedildi" bildirimi,
// ekran ortası mesajı (HUDController.ShowMessage) ve hasar alınca kırmızı ekran parlaması.
// HUD sadece Playing durumunda görünür. Canvas: Screen Space - Overlay.
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameCore
{
    public class HUDController : MonoBehaviour
    {
        [Header("Kök")]
        [Tooltip("Durum Playing değilken gizlenecek grup (can, element).")]
        [SerializeField] private CanvasGroup gameplayGroup;

        [Header("Etkileşim yazısı")]
        [SerializeField] private RectTransform promptRoot;
        [SerializeField] private TMP_Text promptText;
        [SerializeField] private string keyHint = "[E]";
        [SerializeField] private Vector2 screenOffset = new Vector2(0f, 20f);

        [Header("Can ve element")]
        [Tooltip("Image Type = Filled olan can çubuğu.")]
        [SerializeField] private Image healthFill;
        [SerializeField] private TMP_Text elementText;

        [Header("Kayıt bildirimi")]
        [SerializeField] private CanvasGroup savedToast;
        [SerializeField] private float toastDuration = 1.5f;

        [Header("Orta mesaj ve hasar parlaması")]
        [SerializeField] private CanvasGroup centerMessageGroup;
        [SerializeField] private TMP_Text centerMessageText;
        [Tooltip("Tam ekran kırmızı Image (alfa 0 başlar).")]
        [SerializeField] private Image damageFlash;
        [SerializeField] private float damageFlashAlpha = 0.35f;

        private static HUDController instance;
        private float messageTimer;
        private float messageDuration;
        private float flash;

        private GameManager gm;
        private Interactable focus;
        private Camera cam;
        private float toastTimer;
        private Health playerHealth;
        private PlayerElementPowers playerPowers;
        private PlayerMotor trackedPlayer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
        }

        /// <summary>Ekranın ortasında mesaj gösterir (ör. "Lykiay düştü..."). Süre gerçek zamanlıdır.</summary>
        public static void ShowMessage(string text, float duration)
        {
            if (instance == null) return;
            instance.messageDuration = Mathf.Max(0.5f, duration);
            instance.messageTimer = instance.messageDuration;
            if (instance.centerMessageText != null) instance.centerMessageText.text = text;
        }

        private void Awake()
        {
            instance = this;
        }

        private void Start()
        {
            YaziTipleri.Agaca(transform);
            gm = GameManager.Instance;
            PlayerInteractor.FocusChanged += OnFocusChanged;
            if (gm != null)
            {
                gm.GameSaved += OnGameSaved;
                gm.StateChanged += OnStateChanged;
            }

            if (promptRoot != null) promptRoot.gameObject.SetActive(false);
            if (savedToast != null) savedToast.alpha = 0f;
            if (centerMessageGroup != null) centerMessageGroup.alpha = 0f;
            SetFlash(0f);
            ApplyVisibility();
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
            PlayerInteractor.FocusChanged -= OnFocusChanged;
            if (gm != null)
            {
                gm.GameSaved -= OnGameSaved;
                gm.StateChanged -= OnStateChanged;
            }
            Unbind();
        }

        private void OnStateChanged(GameState oldState, GameState newState)
        {
            ApplyVisibility();
        }

        private void ApplyVisibility()
        {
            if (gameplayGroup == null) return;
            bool show = gm == null || gm.State == GameState.Playing;
            gameplayGroup.alpha = show ? 1f : 0f;
        }

        private void OnFocusChanged(Interactable interactable)
        {
            focus = interactable;
            if (promptRoot != null) promptRoot.gameObject.SetActive(focus != null);
            if (focus != null && promptText != null) promptText.text = keyHint + " " + focus.PromptText;
        }

        private void OnGameSaved()
        {
            toastTimer = toastDuration;
        }

        private void LateUpdate()
        {
            BindPlayerIfChanged();

            if (focus != null && promptRoot != null)
            {
                if (cam == null) cam = Camera.main;
                if (cam != null)
                {
                    Vector3 screen = cam.WorldToScreenPoint(focus.PromptWorldPosition);
                    if (screen.z > 0f) promptRoot.position = new Vector2(screen.x, screen.y) + screenOffset;
                }
            }

            if (savedToast != null)
            {
                toastTimer -= Time.unscaledDeltaTime;
                savedToast.alpha = Mathf.Clamp01(toastTimer / 0.3f);
            }

            if (centerMessageGroup != null)
            {
                messageTimer -= Time.unscaledDeltaTime;
                float elapsed = messageDuration - messageTimer;
                float fadeIn = Mathf.Clamp01(elapsed / 0.4f);
                float fadeOut = Mathf.Clamp01(messageTimer / 0.5f);
                centerMessageGroup.alpha = messageTimer > 0f ? Mathf.Min(fadeIn, fadeOut) : 0f;
            }

            if (flash > 0f)
            {
                flash = Mathf.Max(0f, flash - Time.unscaledDeltaTime * 1.5f);
                SetFlash(flash);
            }
        }

        // Oyuncu her sahnede yeniden oluşur; değişince yeniden bağlan.
        private void BindPlayerIfChanged()
        {
            PlayerMotor current = PlayerMotor.Current;
            if (current == trackedPlayer) return;

            Unbind();
            trackedPlayer = current;
            if (current == null) return;

            playerHealth = current.GetComponent<Health>();
            playerPowers = current.GetComponent<PlayerElementPowers>();
            if (playerHealth != null)
            {
                playerHealth.Changed += UpdateHealth;
                playerHealth.Damaged += OnPlayerDamaged;
            }
            if (playerPowers != null) playerPowers.SelectedChanged += UpdateElement;

            UpdateHealth();
            UpdateElement(playerPowers != null ? playerPowers.SelectedElement : ElementType.None);
        }

        private void Unbind()
        {
            if (playerHealth != null)
            {
                playerHealth.Changed -= UpdateHealth;
                playerHealth.Damaged -= OnPlayerDamaged;
            }
            if (playerPowers != null) playerPowers.SelectedChanged -= UpdateElement;
            playerHealth = null;
            playerPowers = null;
        }

        private void OnPlayerDamaged(DamageInfo info)
        {
            flash = 1f;
            SetFlash(flash);
        }

        private void SetFlash(float amount)
        {
            if (damageFlash == null) return;
            Color c = damageFlash.color;
            c.a = amount * damageFlashAlpha;
            damageFlash.color = c;
        }

        private void UpdateHealth()
        {
            if (healthFill != null) healthFill.fillAmount = playerHealth != null ? playerHealth.Normalized : 1f;
        }

        private void UpdateElement(ElementType element)
        {
            if (elementText == null) return;
            switch (element)
            {
                case ElementType.Ates: elementText.text = "Ateş"; break;
                case ElementType.Su: elementText.text = "Su"; break;
                case ElementType.Toprak: elementText.text = "Toprak"; break;
                case ElementType.Hava: elementText.text = "Hava"; break;
                default: elementText.text = string.Empty; break;
            }
        }
    }
}
