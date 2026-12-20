// Dosya: Assets/_Project/Scripts/Tools/TestKaydedici.cs
// Objeye elle eklenmez. Unity menüsünde "Oyun > Test Kaydı (Play'de otomatik)" işaretliyken Play'e basınca
// editör bu bileşeni kendisi ekler (Editor/TestKaydiAraci.cs). Sadece editörde derlenir, oyunun build'ine girmez.
// Canlı değildir; oynanan bölümü sonradan incelemek için kaydeder:
//   - Saniyede 4 kare oyun görüntüsü, HUD dahil (kare_0001.jpg ...)
//   - Oyunun sesi, AudioListener çıkışı, 15 saniyelik parçalar (ses_01.wav ...)
//   - Olaylar: kılıç, isabet, hasar, ölüm, kaçınma, element, hata ve uyarılar (olaylar.txt)
//   - Her karede durum satırı: fps, en uzun kare süresi, can, konum, canlı düşman (durum.csv)
// Hepsi <proje>/TestKayitlari/<tarih_saat>/kayit.zip içinde toplanır (olaylar.txt ve durum.csv dışarıda da kalır).
// Bir kayıt en fazla 120 sn sürer; en yeni 5 kayıt saklanır, daha eskiler silinir.
#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace GameCore
{
    public class TestKaydedici : MonoBehaviour
    {
        public const float FramesPerSecond = 4f;
        public const int FrameWidth = 960;
        public const float MaxSeconds = 120f;
        public const float AudioChunkSeconds = 15f;
        public const int KeepSessions = 5;
        private const int MaxWarningLines = 100;

        public static TestKaydedici Active { get; private set; }

        public string Folder { get; private set; }

        private readonly Stopwatch clock = new Stopwatch();
        private readonly ConcurrentQueue<string> threadedLines = new ConcurrentQueue<string>();
        private readonly List<float> audioSamples = new List<float>();
        private readonly object audioLock = new object();
        private readonly HashSet<Object> hookedEnemies = new HashSet<Object>();
        private readonly List<Health> enemyHealths = new List<Health>();
        private readonly List<Action> unhooks = new List<Action>();

        private bool recording;
        private int frameIndex;
        private int audioIndex;
        private int pendingWrites;
        private int sampleRate;
        private float smoothedDt = 1f / 60f;
        private float maxFrameTime;
        private float nextScan;
        private float nextAudioFlush;
        private float peakAudio;
        private RenderTexture fullTarget;
        private RenderTexture smallTarget;
        private StreamWriter eventsWriter;
        private StreamWriter stateWriter;
        private TestSesKaydedici audioTap;
        private GameObject hookedPlayer;
        private Health playerHealth;

        private int swings, hits, playerDamage, enemyDeaths, dodges, elements;
        private int errors, warnings;

        private float Now => (float)clock.Elapsed.TotalSeconds;

        public static void Begin()
        {
            if (Active != null) return;
            GameObject go = new GameObject("TestKaydedici");
            DontDestroyOnLoad(go);
            go.AddComponent<TestKaydedici>();
        }

        private void Awake()
        {
            Active = this;
            string root = Path.Combine(Path.GetDirectoryName(Application.dataPath), "TestKayitlari");
            Directory.CreateDirectory(root);
            CleanupOld(root);
            Folder = Path.Combine(root, DateTime.Now.ToString("yyyyMMdd_HHmmss"));
            Directory.CreateDirectory(Folder);

            eventsWriter = new StreamWriter(Path.Combine(Folder, "olaylar.txt"), false, new UTF8Encoding(false));
            stateWriter = new StreamWriter(Path.Combine(Folder, "durum.csv"), false, new UTF8Encoding(false));
            stateWriter.WriteLine("kare;zaman_sn;fps;en_uzun_kare_ms;timeScale;oyun_durumu;oyuncu_x;oyuncu_z;oyuncu_can;canli_dusman");

            sampleRate = AudioSettings.outputSampleRate;
            clock.Start();
            recording = true;
            nextAudioFlush = AudioChunkSeconds;
            Application.logMessageReceivedThreaded += OnLog;

            Event("Kayit basladi. Ekran " + Screen.width + "x" + Screen.height + ", ses " + sampleRate + " Hz, Unity " + Application.unityVersion);
            Debug.Log("TestKaydedici: kayıt başladı -> " + Folder);
            HookObjects();
            StartCoroutine(CaptureLoop());
        }

        private void Update()
        {
            if (!recording) return;

            float dt = Time.unscaledDeltaTime;
            if (dt > maxFrameTime) maxFrameTime = dt;
            smoothedDt = Mathf.Lerp(smoothedDt, dt, 0.1f);

            DrainThreadedLines();

            float t = Now;
            if (t >= nextScan)
            {
                nextScan = t + 1f;
                HookObjects();
            }
            if (t >= nextAudioFlush)
            {
                nextAudioFlush = t + AudioChunkSeconds;
                FlushAudio();
            }
            if (t >= MaxSeconds)
            {
                Event("En fazla sure doldu (" + MaxSeconds.ToString("0") + " sn), kayit durdu.");
                StopRecording();
            }
        }

        private void OnDisable()
        {
            StopRecording();
        }

        private void OnDestroy()
        {
            if (Active == this) Active = null;
        }

        // ------------------------------------------------------------ kareler

        private IEnumerator CaptureLoop()
        {
            WaitForEndOfFrame endOfFrame = new WaitForEndOfFrame();
            float next = 0f;
            while (recording)
            {
                yield return endOfFrame;
                if (!recording) yield break;
                float t = Now;
                if (t < next) continue;
                next = t + 1f / FramesPerSecond;
                CaptureFrame(t);
            }
        }

        private void CaptureFrame(float t)
        {
            int width = Screen.width;
            int height = Screen.height;
            if (width < 16 || height < 16) return;

            if (fullTarget == null || fullTarget.width != width || fullTarget.height != height)
            {
                ReleaseTargets();
                fullTarget = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                int smallHeight = Mathf.Max(16, Mathf.RoundToInt(FrameWidth * (float)height / width));
                smallTarget = new RenderTexture(FrameWidth, smallHeight, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            }

            ScreenCapture.CaptureScreenshotIntoRenderTexture(fullTarget);
            // Ekran görüntüsü bazı grafik API'lerinde (DirectX) ters gelir; küçültürken düzeltilir.
            if (SystemInfo.graphicsUVStartsAtTop) Graphics.Blit(fullTarget, smallTarget, new Vector2(1f, -1f), new Vector2(0f, 1f));
            else Graphics.Blit(fullTarget, smallTarget);

            int index = ++frameIndex;
            WriteState(index, t);
            maxFrameTime = 0f;

            if (!SystemInfo.supportsAsyncGPUReadback) return;
            int w = smallTarget.width;
            int h = smallTarget.height;
            var format = smallTarget.graphicsFormat;
            string path = Path.Combine(Folder, "kare_" + index.ToString("0000") + ".jpg");
            Interlocked.Increment(ref pendingWrites);
            AsyncGPUReadback.Request(smallTarget, 0, TextureFormat.RGBA32, request =>
            {
                if (request.hasError)
                {
                    Interlocked.Decrement(ref pendingWrites);
                    return;
                }
                byte[] pixels = request.GetData<byte>().ToArray();
                Task.Run(() =>
                {
                    try
                    {
                        byte[] jpg = ImageConversion.EncodeArrayToJPG(pixels, format, (uint)w, (uint)h, 0, 75);
                        File.WriteAllBytes(path, jpg);
                    }
                    catch (Exception e)
                    {
                        threadedLines.Enqueue("KARE YAZILAMADI (" + Path.GetFileName(path) + "): " + e.Message);
                    }
                    finally
                    {
                        Interlocked.Decrement(ref pendingWrites);
                    }
                });
            });
        }

        private void WriteState(int index, float t)
        {
            Vector3 p = hookedPlayer != null ? hookedPlayer.transform.position : Vector3.zero;
            string state = GameManager.Instance != null ? GameManager.Instance.State.ToString() : "-";
            string health = playerHealth != null ? F(playerHealth.Current, "0") : "-";
            int alive = 0;
            foreach (Health e in enemyHealths)
            {
                if (e != null && !e.IsDead) alive++;
            }
            stateWriter.WriteLine(index + ";" + F(t, "0.00") + ";" + F(1f / Mathf.Max(smoothedDt, 0.0001f), "0") + ";"
                                  + F(maxFrameTime * 1000f, "0") + ";" + F(Time.timeScale, "0.00") + ";" + state + ";"
                                  + F(p.x, "0.0") + ";" + F(p.z, "0.0") + ";" + health + ";" + alive);
        }

        private void ReleaseTargets()
        {
            if (fullTarget != null) { fullTarget.Release(); Destroy(fullTarget); fullTarget = null; }
            if (smallTarget != null) { smallTarget.Release(); Destroy(smallTarget); smallTarget = null; }
        }

        // ------------------------------------------------------------ ses

        // Ses iş parçacığından çağrılır (TestSesKaydedici). Tek kanala indirerek biriktirir.
        internal void OnAudioSamples(float[] data, int channels)
        {
            if (!recording || channels <= 0) return;
            lock (audioLock)
            {
                for (int i = 0; i + channels <= data.Length; i += channels)
                {
                    float sum = 0f;
                    for (int c = 0; c < channels; c++) sum += data[i + c];
                    audioSamples.Add(sum / channels);
                }
            }
        }

        private void AttachAudioTap()
        {
            AudioListener listener = null;
            Camera cam = Camera.main;
            if (cam != null) listener = cam.GetComponent<AudioListener>();
            if (listener == null)
            {
                foreach (AudioListener l in Resources.FindObjectsOfTypeAll<AudioListener>())
                {
                    if (l != null && l.isActiveAndEnabled && l.gameObject.scene.IsValid()) { listener = l; break; }
                }
            }
            if (listener == null) return;
            audioTap = listener.gameObject.AddComponent<TestSesKaydedici>();
            audioTap.Owner = this;
            Event("Ses dinleniyor: " + listener.gameObject.name);
        }

        private void FlushAudio()
        {
            float[] samples;
            lock (audioLock)
            {
                samples = audioSamples.ToArray();
                audioSamples.Clear();
            }
            if (samples.Length == 0) return;

            float peak = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float a = Mathf.Abs(samples[i]);
                if (a > peak) peak = a;
            }
            if (peak > peakAudio) peakAudio = peak;

            int index = ++audioIndex;
            string name = "ses_" + index.ToString("00") + ".wav";
            Event(name + " yazildi: " + F(samples.Length / (float)Mathf.Max(1, sampleRate), "0.0") + " sn, tepe seviye " + Decibel(peak));
            string path = Path.Combine(Folder, name);
            int rate = sampleRate;
            Interlocked.Increment(ref pendingWrites);
            Task.Run(() =>
            {
                try { WriteWav(path, samples, rate); }
                catch (Exception e) { threadedLines.Enqueue("SES YAZILAMADI: " + e.Message); }
                finally { Interlocked.Decrement(ref pendingWrites); }
            });
        }

        private static void WriteWav(string path, float[] samples, int rate)
        {
            using (FileStream stream = new FileStream(path, FileMode.Create, FileAccess.Write))
            using (BinaryWriter writer = new BinaryWriter(stream))
            {
                int dataBytes = samples.Length * 2;
                writer.Write(Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + dataBytes);
                writer.Write(Encoding.ASCII.GetBytes("WAVE"));
                writer.Write(Encoding.ASCII.GetBytes("fmt "));
                writer.Write(16);
                writer.Write((short)1);      // PCM
                writer.Write((short)1);      // tek kanal
                writer.Write(rate);
                writer.Write(rate * 2);      // bayt/sn
                writer.Write((short)2);      // blok
                writer.Write((short)16);     // bit
                writer.Write(Encoding.ASCII.GetBytes("data"));
                writer.Write(dataBytes);
                for (int i = 0; i < samples.Length; i++)
                {
                    float s = samples[i];
                    if (s > 1f) s = 1f;
                    else if (s < -1f) s = -1f;
                    writer.Write((short)(s * 32767f));
                }
            }
        }

        // ------------------------------------------------------------ olaylar

        private void HookObjects()
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null && player != hookedPlayer) HookPlayer(player);

            foreach (SimpleEnemy enemy in Resources.FindObjectsOfTypeAll<SimpleEnemy>())
            {
                if (enemy == null || !enemy.gameObject.scene.IsValid()) continue;
                if (!hookedEnemies.Add(enemy)) continue;
                HookEnemy(enemy);
            }

            if (audioTap == null) AttachAudioTap();
        }

        private void HookPlayer(GameObject player)
        {
            hookedPlayer = player;
            PlayerMeleeAttack melee = player.GetComponent<PlayerMeleeAttack>();
            if (melee != null)
            {
                Action<int, float> onSwung = (combo, duration) => { swings++; Event("Kilic savurma, kombo " + (combo + 1)); };
                Action<int> onHit = count => { hits += count; Event("ISABET: " + count + " dusman"); };
                melee.Swung += onSwung;
                melee.Hit += onHit;
                unhooks.Add(() => { if (melee != null) { melee.Swung -= onSwung; melee.Hit -= onHit; } });
            }

            PlayerMotor motor = player.GetComponent<PlayerMotor>();
            if (motor != null)
            {
                Action onDodged = () => { dodges++; Event("Kacinma"); };
                motor.Dodged += onDodged;
                unhooks.Add(() => { if (motor != null) motor.Dodged -= onDodged; });
            }

            PlayerElementPowers powers = player.GetComponent<PlayerElementPowers>();
            if (powers != null)
            {
                Action<ElementType> onUsed = element => { elements++; Event("Element gucu: " + element); };
                powers.Used += onUsed;
                unhooks.Add(() => { if (powers != null) powers.Used -= onUsed; });
            }

            playerHealth = player.GetComponent<Health>();
            Health health = playerHealth;
            if (health != null)
            {
                Action<DamageInfo> onDamaged = info => { playerDamage++; Event("Oyuncu hasar aldi, can " + F(health.Current, "0") + "/" + F(health.Max, "0")); };
                Action onDied = () => Event("OYUNCU OLDU");
                health.Damaged += onDamaged;
                health.Died += onDied;
                unhooks.Add(() => { if (health != null) { health.Damaged -= onDamaged; health.Died -= onDied; } });
            }
            Event("Oyuncu bulundu: " + player.name + " " + player.transform.position.ToString("F1"));
        }

        private void HookEnemy(SimpleEnemy enemy)
        {
            string name = enemy.name;
            Health health = enemy.GetComponent<Health>();
            if (health != null)
            {
                enemyHealths.Add(health);
                Action<DamageInfo> onDamaged = info => Event(name + " hasar aldi, can " + F(health.Current, "0"));
                Action onDied = () => { enemyDeaths++; Event(name + " OLDU"); };
                health.Damaged += onDamaged;
                health.Died += onDied;
                unhooks.Add(() => { if (health != null) { health.Damaged -= onDamaged; health.Died -= onDied; } });
            }
            Action<float> onWindUp = duration => Event(name + " saldiriya hazirlaniyor");
            Action onStruck = () => Event(name + " vurdu");
            enemy.WindUpStarted += onWindUp;
            enemy.Struck += onStruck;
            unhooks.Add(() => { if (enemy != null) { enemy.WindUpStarted -= onWindUp; enemy.Struck -= onStruck; } });
        }

        // Unity günlüğü başka iş parçacıklarından da gelebilir; satırlar kuyruğa alınır.
        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Log) return;
            string stamp = "[" + Now.ToString("000.00", CultureInfo.InvariantCulture) + "] ";
            if (type == LogType.Warning)
            {
                if (Interlocked.Increment(ref warnings) > MaxWarningLines) return;
                threadedLines.Enqueue(stamp + "UYARI: " + condition);
                return;
            }
            Interlocked.Increment(ref errors);
            string line = stamp + "HATA (" + type + "): " + condition;
            if (!string.IsNullOrEmpty(stackTrace)) line += "\n    " + stackTrace.Trim().Replace("\n", "\n    ");
            threadedLines.Enqueue(line);
        }

        private void DrainThreadedLines()
        {
            if (eventsWriter == null) return;
            while (threadedLines.TryDequeue(out string line)) eventsWriter.WriteLine(line);
        }

        private void Event(string text)
        {
            if (eventsWriter == null) return;
            eventsWriter.WriteLine("[" + Now.ToString("000.00", CultureInfo.InvariantCulture) + "] " + text);
        }

        // ------------------------------------------------------------ bitiş

        public void StopRecording()
        {
            if (!recording) return;
            recording = false;
            Application.logMessageReceivedThreaded -= OnLog;
            foreach (Action unhook in unhooks)
            {
                try { unhook(); } catch (Exception) { }
            }
            unhooks.Clear();
            if (audioTap != null) audioTap.Owner = null;

            FlushAudio();
            AsyncGPUReadback.WaitAllRequests();
            DateTime deadline = DateTime.Now.AddSeconds(8);
            while (Volatile.Read(ref pendingWrites) > 0 && DateTime.Now < deadline) Thread.Sleep(10);

            DrainThreadedLines();
            Event("OZET: sure " + F(Now, "0.0") + " sn, kare " + frameIndex + ", kilic " + swings + ", isabet " + hits
                  + ", oyuncu hasar " + playerDamage + ", olen dusman " + enemyDeaths + ", kacinma " + dodges
                  + ", element " + elements + ", hata " + errors + ", uyari " + warnings + ", ses tepe " + Decibel(peakAudio));
            eventsWriter.Dispose();
            eventsWriter = null;
            stateWriter.Dispose();
            stateWriter = null;
            ReleaseTargets();

            string zipPath = BuildZip();
            Debug.Log("TestKaydedici: kayıt bitti -> " + zipPath);
        }

        private string BuildZip()
        {
            string zipPath = Path.Combine(Folder, "kayit.zip");
            try
            {
                string[] files = Directory.GetFiles(Folder);
                Array.Sort(files, StringComparer.Ordinal);
                using (FileStream stream = new FileStream(zipPath, FileMode.Create, FileAccess.Write))
                using (ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Create))
                {
                    foreach (string file in files)
                    {
                        string name = Path.GetFileName(file);
                        bool jpg = name.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase);
                        ZipArchiveEntry entry = zip.CreateEntry(name, jpg ? System.IO.Compression.CompressionLevel.NoCompression : System.IO.Compression.CompressionLevel.Optimal);
                        using (Stream target = entry.Open())
                        using (FileStream source = File.OpenRead(file))
                        {
                            source.CopyTo(target);
                        }
                    }
                }
                // Yüzlerce küçük dosya OneDrive'ı yormasın: kareler ve sesler sadece zip içinde kalır.
                foreach (string file in files)
                {
                    string name = Path.GetFileName(file);
                    if (name.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
                        File.Delete(file);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("TestKaydedici: zip yapılamadı, dosyalar klasörde kaldı: " + e.Message);
            }
            return zipPath;
        }

        // Sadece bu aracın açtığı (yyyyMMdd_HHmmss adlı) klasörleri siler; en yeni KeepSessions-1 tanesi kalır.
        private static void CleanupOld(string root)
        {
            try
            {
                List<string> sessions = new List<string>();
                foreach (string dir in Directory.GetDirectories(root))
                {
                    if (IsSessionName(Path.GetFileName(dir))) sessions.Add(dir);
                }
                sessions.Sort(StringComparer.Ordinal);
                int remove = sessions.Count - (KeepSessions - 1);
                for (int i = 0; i < remove; i++) Directory.Delete(sessions[i], true);
            }
            catch (Exception e)
            {
                Debug.LogWarning("TestKaydedici: eski kayıtlar silinemedi: " + e.Message);
            }
        }

        private static bool IsSessionName(string name)
        {
            if (name == null || name.Length != 15 || name[8] != '_') return false;
            for (int i = 0; i < name.Length; i++)
            {
                if (i != 8 && !char.IsDigit(name[i])) return false;
            }
            return true;
        }

        private static string Decibel(float peak)
        {
            return peak > 0.00001f ? F(20f * Mathf.Log10(peak), "0.0") + " dB" : "sessiz";
        }

        private static string F(float value, string format)
        {
            return value.ToString(format, CultureInfo.InvariantCulture);
        }
    }
}
#endif
