// Dosya: Assets/_Project/Scripts/Player/PlayerInteractor.cs
// Eklenecek obje: Sahnedeki "Player" objesi
// Görev: Yakındaki en uygun Interactable'ı bulur, HUD'a bildirir, E / A tuşunda etkileşir.
// Interactable objelerin collider'ı "Interactable" katmanında olmalı (Interactable Mask ayarı).
using System;
using UnityEngine;

namespace GameCore
{
    [DisallowMultipleComponent]
    public class PlayerInteractor : MonoBehaviour
    {
        /// <summary>Odaktaki nesne değişince (null = yok). HUD dinler.</summary>
        public static event Action<Interactable> FocusChanged;

        [SerializeField] private float radius = 1.6f;
        [SerializeField] private LayerMask interactableMask = ~0;
        [Tooltip("Arama sıklığı (sn). Her kare aramaya gerek yok.")]
        [SerializeField] private float scanInterval = 0.1f;
        [SerializeField] private Vector3 scanOffset = new Vector3(0f, 0.8f, 0f);
        [Tooltip("0 = sadece mesafe, 1 = baktığı yön çok önemli.")]
        [Range(0f, 1f)] [SerializeField] private float facingWeight = 0.5f;

        private readonly Collider[] hits = new Collider[16];
        private float nextScanTime;

        public Interactable Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            FocusChanged = null;
        }

        private void OnDisable()
        {
            SetFocus(null);
        }

        private void Update()
        {
            GameManager gm = GameManager.Instance;
            bool canAct = gm == null || gm.State == GameState.Playing;
            if (!canAct)
            {
                SetFocus(null);
                return;
            }

            if (Time.time >= nextScanTime)
            {
                nextScanTime = Time.time + scanInterval;
                SetFocus(FindBest());
            }
            else if (Current != null && !Current.CanInteract)
            {
                SetFocus(null);
            }

            // Diyalog aynı karede bittiyse E tuşu yeniden diyalog başlatmasın.
            bool sameFrameAsStateChange = gm != null && gm.StateChangedFrame == Time.frameCount;
            InputReader input = InputReader.Instance;
            if (Current != null && !sameFrameAsStateChange && input != null && input.InteractPressed)
            {
                Current.Interact(this);
                nextScanTime = 0f;
            }
        }

        private Interactable FindBest()
        {
            Vector3 origin = transform.position + scanOffset;
            int count = Physics.OverlapSphereNonAlloc(origin, radius, hits, interactableMask, QueryTriggerInteraction.Collide);

            Interactable best = null;
            float bestScore = float.MaxValue;
            Vector3 forward = transform.forward;

            for (int i = 0; i < count; i++)
            {
                Interactable candidate = hits[i].GetComponentInParent<Interactable>();
                if (candidate == null || !candidate.CanInteract) continue;

                Vector3 toTarget = candidate.transform.position - transform.position;
                toTarget.y = 0f;
                float distance = toTarget.magnitude;
                float facing = distance > 0.001f ? Vector3.Dot(forward, toTarget / distance) : 1f;
                float score = distance * (1f + facingWeight * (1f - facing));

                if (score < bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            return best;
        }

        private void SetFocus(Interactable interactable)
        {
            if (interactable == Current) return;

            if (Current != null) Current.SetHighlighted(false);
            Current = interactable;
            if (Current != null) Current.SetHighlighted(true);

            FocusChanged?.Invoke(Current);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position + scanOffset, radius);
        }
    }
}
