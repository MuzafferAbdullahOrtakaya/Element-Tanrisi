// Dosya: Assets/_Project/Scripts/Scenes/SceneDoor.cs
// Eklenecek obje: Başka sahneye geçiren kapı/geçit objesi.
// Kullanım 1: Aynı objeye Interactable ekleyin, On Interact listesine bu objeyi sürükleyip SceneDoor.Use seçin.
// Kullanım 2: "Use On Trigger Enter" açın, objeye Is Trigger işaretli bir Collider ekleyin; oyuncu girince geçer.
using UnityEngine;

namespace GameCore
{
    public class SceneDoor : MonoBehaviour
    {
        [Tooltip("Gidilecek sahnenin adı (Build Profiles'daki ad ile birebir).")]
        [SerializeField] private string targetScene;
        [Tooltip("Hedef sahnedeki SpawnPoint kimliği.")]
        [SerializeField] private string targetSpawnId = "Baslangic";
        [SerializeField] private bool useOnTriggerEnter;
        [SerializeField] private FlagCondition condition = new FlagCondition();

        public void Use()
        {
            GameManager gm = GameManager.Instance;
            if (condition != null && !condition.IsMet(gm != null ? gm.Flags : null)) return;
            if (SceneLoader.Instance == null) return;

            SceneLoader.Instance.LoadScene(targetScene, targetSpawnId);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!useOnTriggerEnter || !other.CompareTag("Player")) return;

            GameManager gm = GameManager.Instance;
            if (gm != null && gm.State != GameState.Playing) return;

            Use();
        }
    }
}
