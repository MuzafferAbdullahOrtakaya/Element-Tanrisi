// Dosya: Assets/_Project/Scripts/Interaction/Interactable.cs
// Eklenecek obje: Etkileşilecek her obje (kapı, NPC, sandık, not...). Objede veya çocuğunda
// bir Collider olmalı ve o collider "Interactable" katmanında olmalı.
// Görev: Ekranda "[E] İncele" gösterilir; basılınca bayrak açar, diyalog başlatır, UnityEvent çalıştırır.
// Kalıcı tek kullanım için: "Set Flags On Use" içine bir bayrak yazın ve aynı bayrağı
// Condition > Forbidden Flags içine de yazın. Böylece kayıttan sonra da tekrar açılmaz.
using UnityEngine;
using UnityEngine.Events;

namespace GameCore
{
    [DisallowMultipleComponent]
    public class Interactable : MonoBehaviour
    {
        [Header("Metin")]
        [SerializeField] private string promptText = "İncele";
        [Tooltip("Yazının çıkacağı nokta. Boşsa obje konumu + Prompt Offset.")]
        [SerializeField] private Transform promptAnchor;
        [SerializeField] private Vector3 promptOffset = new Vector3(0f, 1.8f, 0f);

        [Header("Koşul")]
        [SerializeField] private FlagCondition condition = new FlagCondition();
        [Tooltip("Bu oturumda sadece bir kez kullanılabilir (kalıcı değil, üstteki nota bakın).")]
        [SerializeField] private bool singleUse;

        [Header("Sonuç")]
        [SerializeField] private string[] setFlagsOnUse;
        [SerializeField] private DialogueData dialogue;
        [SerializeField] private UnityEvent onInteract = new UnityEvent();

        [Header("Vurgu (isteğe bağlı)")]
        [Tooltip("Odaklanınca açılan obje: ışık halkası, kontur vb.")]
        [SerializeField] private GameObject highlight;

        private bool usedThisSession;

        /// <summary>Etkileşim yapıldığında (bölüm yöneticileri dinler).</summary>
        public event System.Action<Interactable> Used;

        /// <summary>İstem metnini değiştirir (ör. "Kapıyı omuzla" → "Tekme at").</summary>
        public void SetPrompt(string text) { promptText = text; }

        /// <summary>Tek kullanımlık etkileşimi yeniden kullanılabilir yapar.</summary>
        public void ResetUse() { usedThisSession = false; }

        public string PromptText => promptText;
        public Vector3 PromptWorldPosition => promptAnchor != null ? promptAnchor.position : transform.position + promptOffset;

        public bool CanInteract
        {
            get
            {
                if (!isActiveAndEnabled) return false;
                if (singleUse && usedThisSession) return false;
                GameManager gm = GameManager.Instance;
                return condition == null || condition.IsMet(gm != null ? gm.Flags : null);
            }
        }

        private void Awake()
        {
            if (highlight != null) highlight.SetActive(false);
        }

        public void Interact(PlayerInteractor by)
        {
            if (!CanInteract) return;
            usedThisSession = true;

            GameManager gm = GameManager.Instance;
            if (gm != null && setFlagsOnUse != null)
            {
                foreach (string flag in setFlagsOnUse) gm.Flags.Set(flag);
            }

            onInteract.Invoke();
            Used?.Invoke(this);

            if (dialogue != null && DialogueManager.Instance != null)
            {
                DialogueManager.Instance.StartDialogue(dialogue);
            }
        }

        public void SetHighlighted(bool value)
        {
            if (highlight != null) highlight.SetActive(value);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(PromptWorldPosition, 0.15f);
        }
    }
}
