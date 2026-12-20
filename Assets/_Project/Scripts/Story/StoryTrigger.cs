// Dosya: Assets/_Project/Scripts/Story/StoryTrigger.cs
// Eklenecek obje: Sahnede Box Collider (Is Trigger açık) olan boş bir obje. Oyuncu içine girince tetiklenir.
// Görev: Koşul uygunsa bayrak açar, diyalog başlatır, UnityEvent çalıştırır (kapı açma, düşman çıkarma, müzik...).
// "Once Flag" doluysa olay kalıcı olarak bir kez olur (kayıttan sonra da tekrarlanmaz).
// Not: SpawnPoint'leri tetikleyici kutuların içine koymayın; ışınlanınca tetiklenmez.
using UnityEngine;
using UnityEngine.Events;

namespace GameCore
{
    [RequireComponent(typeof(Collider))]
    public class StoryTrigger : MonoBehaviour
    {
        [Tooltip("Tetiklenince açılır ve tekrar tetiklenmeyi engeller. Boşsa her girişte tetiklenir.")]
        [SerializeField] private string onceFlag;
        [SerializeField] private FlagCondition condition = new FlagCondition();
        [SerializeField] private string[] setFlags;
        [SerializeField] private DialogueData dialogue;
        [SerializeField] private UnityEvent onTriggered = new UnityEvent();

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player")) Fire();
        }

        /// <summary>Elle de çağrılabilir (ör. bir düşman ölünce UnityEvent ile).</summary>
        public void Fire()
        {
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.State != GameState.Playing) return;

            StoryFlags flags = gm != null ? gm.Flags : null;
            if (!string.IsNullOrEmpty(onceFlag) && flags != null && flags.Has(onceFlag)) return;
            if (condition != null && !condition.IsMet(flags)) return;

            if (flags != null)
            {
                if (!string.IsNullOrEmpty(onceFlag)) flags.Set(onceFlag);
                if (setFlags != null)
                {
                    foreach (string flag in setFlags) flags.Set(flag);
                }
            }

            onTriggered.Invoke();

            if (dialogue != null && DialogueManager.Instance != null)
            {
                DialogueManager.Instance.StartDialogue(dialogue);
            }
        }

        private void OnDrawGizmos()
        {
            BoxCollider box = GetComponent<BoxCollider>();
            if (box == null) return;

            Gizmos.color = new Color(1f, 0.5f, 0f, 0.25f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(box.center, box.size);
        }
    }
}
