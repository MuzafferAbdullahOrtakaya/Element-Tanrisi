// Dosya: Assets/_Project/Scripts/Dialogue/DialogueManager.cs
// Eklenecek obje: _Systems prefabının kök objesi (AudioSource otomatik eklenir; Play On Awake kapalı olsun)
// Görev: DialogueData'yı satır satır oynatır, daktilo efekti, seslendirme, bitince bayrak açar.
// Diyalog sırasında oyun durumu Dialogue olur ve oyuncu hareket edemez.
using System;
using UnityEngine;

namespace GameCore
{
    [RequireComponent(typeof(AudioSource))]
    [DisallowMultipleComponent]
    public class DialogueManager : MonoBehaviour
    {
        public static DialogueManager Instance { get; private set; }

        [Tooltip("Saniyede görünen harf sayısı.")]
        [SerializeField] private float charactersPerSecond = 40f;

        public event Action<DialogueData.Line> LineStarted;
        public event Action DialogueEnded;

        public bool IsActive => current != null;
        /// <summary>Açık diyalogdaki satırın sırası (0'dan).</summary>
        public int LineIndex => lineIndex;
        /// <summary>Test aracı açar: satırlar oyun zamanıyla kendiliğinden akar.</summary>
        public static bool OtomatikIlerle;
        private float completeTime;
        public int VisibleCharacters { get; private set; }
        public bool IsLineComplete => current == null || VisibleCharacters >= lineLength;

        private DialogueData current;
        private int lineIndex;
        private int lineLength;
        private float charProgress;
        private int startFrame;
        private GameState stateBefore = GameState.Playing;
        private Action onComplete;
        private AudioSource voiceSource;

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
            voiceSource = GetComponent<AudioSource>();
            voiceSource.playOnAwake = false;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Diyaloğu başlatır. Başka diyalog açıksa false döner.</summary>
        public bool StartDialogue(DialogueData data, Action onFinished = null)
        {
            if (data == null || data.lines == null || data.lines.Length == 0 || IsActive) return false;

            current = data;
            lineIndex = -1;
            onComplete = onFinished;
            startFrame = Time.frameCount;

            GameManager gm = GameManager.Instance;
            if (gm != null)
            {
                stateBefore = gm.State == GameState.Cutscene ? GameState.Cutscene : GameState.Playing;
                gm.SetState(GameState.Dialogue);
            }

            NextLine();
            return true;
        }

        /// <summary>Diyaloğu bayrak açmadan keser (sahne değişimi vb.).</summary>
        public void StopDialogue()
        {
            if (!IsActive) return;
            current = null;
            onComplete = null;
            voiceSource.Stop();
            DialogueEnded?.Invoke();
        }

        private void Update()
        {
            if (!IsActive) return;

            GameManager gm = GameManager.Instance;
            if (gm != null && gm.State != GameState.Dialogue) return; // duraklatıldı

            if (VisibleCharacters < lineLength)
            {
                charProgress += charactersPerSecond * (OtomatikIlerle ? Time.deltaTime * 3f : Time.unscaledDeltaTime);
                VisibleCharacters = Mathf.Min(lineLength, Mathf.FloorToInt(charProgress));
                completeTime = 0f;
            }
            else if (OtomatikIlerle)
            {
                completeTime += Time.deltaTime;
                if (completeTime > 0.9f + lineLength * 0.012f)
                {
                    completeTime = 0f;
                    NextLine();
                    return;
                }
            }

            // Diyaloğu başlatan / duraklatmadan dönen tuş satırı atlatmasın.
            if (Time.frameCount == startFrame) return;
            if (gm != null && gm.StateChangedFrame == Time.frameCount) return;

            InputReader input = InputReader.Instance;
            if (input == null || !input.SubmitPressed) return;

            if (VisibleCharacters < lineLength)
            {
                VisibleCharacters = lineLength;
                charProgress = lineLength;
            }
            else
            {
                NextLine();
            }
        }

        private void NextLine()
        {
            lineIndex++;
            if (lineIndex >= current.lines.Length)
            {
                Finish();
                return;
            }

            DialogueData.Line line = current.lines[lineIndex];
            lineLength = line.text != null ? line.text.Length : 0;
            charProgress = 0f;
            VisibleCharacters = 0;

            voiceSource.Stop();
            if (line.voice != null)
            {
                voiceSource.clip = line.voice;
                voiceSource.Play();
            }

            LineStarted?.Invoke(line);
        }

        private void Finish()
        {
            DialogueData finished = current;
            current = null;
            voiceSource.Stop();

            GameManager gm = GameManager.Instance;
            if (gm != null)
            {
                if (finished.setFlagsOnEnd != null)
                {
                    foreach (string flag in finished.setFlagsOnEnd) gm.Flags.Set(flag);
                }
                gm.SetState(stateBefore);
            }

            Action callback = onComplete;
            onComplete = null;
            DialogueEnded?.Invoke();
            callback?.Invoke();
        }
    }
}
