// Dosya: Assets/_Project/Scripts/Core/GameManager.cs
// Eklenecek obje: _Systems prefabının kök objesi (Assets/_Project/Resources/_Systems.prefab)
// Görev: Oyun durumu (menü, oynanış, duraklatma, diyalog...), hikaye bayrakları, oynama süresi,
// yeni oyun / devam et / kaydet / ana menüye dön / çık akışları.
using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameCore
{
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Sahneler (Build Profiles listesinde olmalı)")]
        [Tooltip("Ana menü sahnesinin adı.")]
        [SerializeField] private string mainMenuScene = "MainMenu";
        [Tooltip("Yeni Oyun'da açılacak ilk oynanış sahnesi.")]
        [SerializeField] private string firstGameplayScene = "TestOdasi";
        [Tooltip("Yeni Oyun'da oyuncunun doğacağı SpawnPoint kimliği.")]
        [SerializeField] private string firstSpawnId = "Baslangic";

        [Header("Kayıt")]
        [Tooltip("Açıksa oyuncu her yeni oynanış sahnesine girdiğinde otomatik kayıt alınır.")]
        [SerializeField] private bool autoSaveOnSceneEnter = true;
        [Tooltip("Açıksa bir hikaye bayrağı değişince (ör. element açıldı) oyun kendini kaydeder.")]
        [SerializeField] private bool autoSaveOnFlagChange = true;

        public GameState State { get; private set; } = GameState.Boot;
        public StoryFlags Flags { get; } = new StoryFlags();
        public float PlayTime { get; private set; }
        public string MainMenuScene => mainMenuScene;

        /// <summary>Durumun en son değiştiği kare. Aynı tuşun iki sistemi birden tetiklemesini önlemek için.</summary>
        public int StateChangedFrame { get; private set; } = -1;

        /// <summary>(önceki durum, yeni durum)</summary>
        public event Action<GameState, GameState> StateChanged;
        public event Action GameSaved;

        private GameState stateBeforePause = GameState.Playing;
        private bool savePending;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Flags.Changed += OnFlagsChanged;
        }

        private void OnDestroy()
        {
            Flags.Changed -= OnFlagsChanged;
            if (Instance == this) Instance = null;
        }

        private void OnFlagsChanged(string key)
        {
            // null: Clear/ReadFrom (yeni oyun, kayıt yükleme) - kaydetmeye gerek yok.
            if (key != null && autoSaveOnFlagChange) savePending = true;
        }

        private void Start()
        {
            // Oyun editörde doğrudan bir sahneden başlatıldıysa durumu o sahneye göre ayarla.
            if (State == GameState.Boot)
            {
                OnSceneReady(SceneManager.GetActiveScene().name);
            }
        }

        private void Update()
        {
            if (State == GameState.Playing || State == GameState.Dialogue || State == GameState.Cutscene)
            {
                PlayTime += Time.unscaledDeltaTime;
            }

            if (savePending && State == GameState.Playing)
            {
                savePending = false;
                SaveGame();
            }

            InputReader input = InputReader.Instance;
            if (input != null && input.PausePressed && Time.frameCount != StateChangedFrame)
            {
                if (State == GameState.Playing || State == GameState.Dialogue) Pause();
                else if (State == GameState.Paused) Resume();
            }
        }

        // ---------------- Durum ----------------

        public void SetState(GameState newState)
        {
            if (newState == State) return;

            GameState oldState = State;
            State = newState;
            StateChangedFrame = Time.frameCount;
            Time.timeScale = newState == GameState.Paused ? 0f : 1f;
            StateChanged?.Invoke(oldState, newState);
        }

        public void Pause()
        {
            if (State != GameState.Playing && State != GameState.Dialogue) return;
            stateBeforePause = State;
            SetState(GameState.Paused);
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            SetState(stateBeforePause);
        }

        /// <summary>Timeline/ara sahne başlarken çağırın (Signal veya UnityEvent ile).</summary>
        public void BeginCutscene()
        {
            if (State == GameState.Playing) SetState(GameState.Cutscene);
        }

        /// <summary>Ara sahne bitince çağırın.</summary>
        public void EndCutscene()
        {
            if (State == GameState.Cutscene) SetState(GameState.Playing);
        }

        /// <summary>SceneLoader, yeni sahne hazır olunca çağırır.</summary>
        public void OnSceneReady(string sceneName)
        {
            bool isMenu = sceneName == mainMenuScene;
            SetState(isMenu ? GameState.MainMenu : GameState.Playing);

            if (!isMenu && autoSaveOnSceneEnter)
            {
                SaveGame();
            }
        }

        // ---------------- Akışlar ----------------

        public void NewGame()
        {
            if (SceneLoader.Instance == null)
            {
                Debug.LogError("GameManager: SceneLoader yok. _Systems prefabını kontrol edin.", this);
                return;
            }

            Flags.Clear();
            PlayTime = 0f;
            SceneLoader.Instance.LoadScene(firstGameplayScene, firstSpawnId);
        }

        /// <summary>Kayıt varsa yükler ve true döner.</summary>
        public bool ContinueGame()
        {
            if (SceneLoader.Instance == null) return false;

            SaveData data = SaveSystem.Load();
            if (data == null || string.IsNullOrEmpty(data.sceneName)) return false;

            Flags.ReadFrom(data);
            PlayTime = data.playTime;

            if (data.hasPlayerPosition)
            {
                SceneLoader.Instance.LoadSceneAtPosition(data.sceneName, data.playerPosition, data.playerYaw);
            }
            else
            {
                SceneLoader.Instance.LoadScene(data.sceneName, null);
            }
            return true;
        }

        /// <summary>Oyuncu ölünce Health > On Death'ten çağrılabilir: son kayda döner, kayıt yoksa ana menüye.</summary>
        public void ReloadLastSave()
        {
            if (!ContinueGame()) ReturnToMainMenu();
        }

        public bool SaveGame()
        {
            if (State == GameState.Boot || State == GameState.MainMenu || State == GameState.Loading) return false;

            SaveData data = new SaveData
            {
                sceneName = SceneManager.GetActiveScene().name,
                playTime = PlayTime,
                savedAtUtc = DateTime.UtcNow.ToString("o")
            };

            PlayerMotor player = PlayerMotor.Current;
            Health playerHealth = player != null ? player.GetComponent<Health>() : null;
            if (playerHealth != null && playerHealth.IsDead) return false; // ölüyken kayıt alma

            if (player != null)
            {
                data.hasPlayerPosition = true;
                data.playerPosition = player.transform.position;
                data.playerYaw = player.transform.eulerAngles.y;
            }

            Flags.WriteTo(data);

            bool ok = SaveSystem.Save(data);
            if (ok) GameSaved?.Invoke();
            return ok;
        }

        public void ReturnToMainMenu()
        {
            if (SceneLoader.Instance == null) return;
            SceneLoader.Instance.LoadScene(mainMenuScene, null);
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
