// Dosya: Assets/_Project/Scripts/Scenes/SpawnPoint.cs
// Eklenecek obje: Oynanış sahnesinde boş bir obje (ör. "Spawn_Baslangic"). Mavi ok, bakış yönüdür.
// Görev: Sahneye girişte oyuncunun konacağı noktayı kimlikle işaretler.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameCore
{
    public class SpawnPoint : MonoBehaviour
    {
        private static readonly List<SpawnPoint> All = new List<SpawnPoint>();

        [SerializeField] private string id = "Baslangic";
        public string Id => id;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            All.Clear();
        }

        private void OnEnable()
        {
            All.Add(this);
        }

        private void OnDisable()
        {
            All.Remove(this);
        }

        public static SpawnPoint Find(string spawnId)
        {
            for (int i = 0; i < All.Count; i++)
            {
                if (string.Equals(All[i].id, spawnId, StringComparison.Ordinal)) return All[i];
            }
            return null;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.3f, 0.6f, 1f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.1f, 0.4f);
            Gizmos.DrawLine(transform.position + Vector3.up * 0.1f, transform.position + Vector3.up * 0.1f + transform.forward);
        }
    }
}
