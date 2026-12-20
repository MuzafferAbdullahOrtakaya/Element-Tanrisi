// Dosya: Assets/_Project/Scripts/Scenes/SceneLoader.cs
// Eklenecek obje: _Systems prefabının kök objesi. "Fader" alanına SystemsCanvas > Fader objesini sürükleyin.
// Görev: Kararma > sahneyi arka planda yükle > oyuncuyu SpawnPoint'e / kayıtlı konuma koy >
// kamerayı hizala > aydınlanma. Sahneler Build Profiles listesinde olmalı.
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameCore
{
    [DisallowMultipleComponent]
    public class SceneLoader : MonoBehaviour
    {
        public static SceneLoader Instance { get; private set; }

        [SerializeField] private ScreenFader fader;

        public bool IsLoading { get; private set; }
        public event Action<string> SceneReady;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void LoadScene(string sceneName, string spawnId = null)
        {
            Begin(sceneName, spawnId, false, Vector3.zero, 0f);
        }

        public void LoadSceneAtPosition(string sceneName, Vector3 position, float yaw)
        {
            Begin(sceneName, null, true, position, yaw);
        }

        private void Begin(string sceneName, string spawnId, bool usePosition, Vector3 position, float yaw)
        {
            if (IsLoading)
            {
                Debug.LogWarning($"SceneLoader: Zaten yükleniyor, '{sceneName}' isteği yok sayıldı.");
                return;
            }
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"SceneLoader: '{sceneName}' sahnesi bulunamadı. File > Build Profiles > Scene List'e ekleyin.");
                return;
            }
            StartCoroutine(LoadRoutine(sceneName, spawnId, usePosition, position, yaw));
        }

        private IEnumerator LoadRoutine(string sceneName, string spawnId, bool usePosition, Vector3 position, float yaw)
        {
            IsLoading = true;

            if (DialogueManager.Instance != null) DialogueManager.Instance.StopDialogue();

            GameManager gm = GameManager.Instance;
            if (gm != null) gm.SetState(GameState.Loading);

            if (fader != null) yield return fader.FadeOut();

            // Single mod eski sahneyi kapatır ve kullanılmayan varlıkları bellekten atar (4 GB VRAM için önemli).
            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            while (!operation.isDone) yield return null;

            // Yeni sahnedeki Awake/Start metotları çalışsın.
            yield return null;

            PlacePlayer(spawnId, usePosition, position, yaw);

            IsLoading = false;
            if (gm != null) gm.OnSceneReady(sceneName);
            SceneReady?.Invoke(sceneName);

            if (fader != null) yield return fader.FadeIn();
        }

        private static void PlacePlayer(string spawnId, bool usePosition, Vector3 position, float yaw)
        {
            PlayerMotor player = PlayerMotor.Current;
            if (player == null) return;

            if (usePosition)
            {
                player.Teleport(position, yaw);
            }
            else if (!string.IsNullOrEmpty(spawnId))
            {
                SpawnPoint spawn = SpawnPoint.Find(spawnId);
                if (spawn != null)
                {
                    player.Teleport(spawn.transform.position, spawn.transform.eulerAngles.y);
                }
                else
                {
                    Debug.LogWarning($"SceneLoader: '{spawnId}' kimlikli SpawnPoint bulunamadı; oyuncu sahnedeki yerinde kaldı.");
                }
            }

            IsometricCameraFollow cameraFollow = FindAnyObjectByType<IsometricCameraFollow>();
            if (cameraFollow != null) cameraFollow.SetTarget(player.transform, true);
        }
    }
}
