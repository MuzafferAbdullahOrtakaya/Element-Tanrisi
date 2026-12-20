// Dosya: Assets/_Project/Scripts/Core/SystemsBootstrap.cs
// Objeye eklenmez. Oyun hangi sahneden başlarsa başlasın, ilk sahne yüklenmeden önce
// Resources/_Systems prefabını bir kez oluşturur ve sahne geçişlerinde yok olmamasını sağlar.
// Böylece editörde herhangi bir test sahnesinde doğrudan Play'e basılabilir.
using UnityEngine;

namespace GameCore
{
    public static class SystemsBootstrap
    {
        // Assets/_Project/Resources/_Systems.prefab
        private const string PrefabPath = "_Systems";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void CreateSystems()
        {
            if (GameManager.Instance != null) return;

            GameObject prefab = Resources.Load<GameObject>(PrefabPath);
            if (prefab == null)
            {
                Debug.LogError("SystemsBootstrap: 'Assets/_Project/Resources/_Systems.prefab' bulunamadı. KURULUM.md adım 4'e bakın.");
                return;
            }

            GameObject instance = Object.Instantiate(prefab);
            instance.name = "_Systems";
            Object.DontDestroyOnLoad(instance);
        }
    }
}
