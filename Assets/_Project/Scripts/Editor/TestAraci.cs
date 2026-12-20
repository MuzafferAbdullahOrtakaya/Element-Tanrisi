// Dosya: Assets/_Project/Scripts/Editor/TestAraci.cs
// Objeye eklenmez. "Editor" klasöründe olduğu için sadece Unity editöründe çalışır, oyuna girmez.
// Menüler:
//   Oyun > Önizleme Kaydet : Main Camera görüntüsünü (HUD dahil) proje klasöründeki Onizleme/ içine PNG kaydeder.
//   Oyun > Otomatik Test   : Play'e girer, oyuncuyu eşkıyaların yanına taşır, birkaç kılıç savurur,
//                            ekran görüntüleri alır, sonucu Onizleme/test_raporu.txt dosyasına yazar ve Play'den çıkar.
// Onizleme/ klasörü Assets dışında olduğu için Unity onu içe aktarmaz; ekip ekran görüntüsü için de kullanabilir.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using GameCore;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class TestAraci
{
    private const string ActiveKey = "GameCore.TestAraci.Aktif";
    private const string BackgroundKey = "GameCore.TestAraci.ArkaPlan";
    private const int Width = 1600;
    private const int Height = 900;

    private static bool running;
    private static int step;
    private static double startTime;
    private static double nextSwingTime;
    private static int swings;
    private static int hits;
    private static int errorCount;
    private static bool swingShotTaken;
    private static bool fightShotTaken;
    private static readonly StringBuilder report = new StringBuilder();
    private static readonly List<string> logLines = new List<string>();
    private static PlayerMeleeAttack hookedAttack;

    static TestAraci()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        if (SessionState.GetBool(ActiveKey, false) && EditorApplication.isPlaying) Begin();
    }

    // ------------------------------------------------------------------ Menüler

    [MenuItem("Oyun/Önizleme Kaydet")]
    private static void SavePreview()
    {
        string path = Capture("onizleme_" + DateTime.Now.ToString("HHmmss"));
        CopyEditorLog();
        Debug.Log("TestAraci: önizleme kaydedildi: " + path);
    }

    [MenuItem("Oyun/Otomatik Test")]
    private static void StartAutoTest()
    {
        if (EditorApplication.isPlaying) return;
        SessionState.SetBool(ActiveKey, true);
        SessionState.SetBool(BackgroundKey, PlayerSettings.runInBackground);
        // Editör arkadayken de oyun dönmeye devam etsin.
        PlayerSettings.runInBackground = true;
        EditorApplication.isPlaying = true;
    }

    // ------------------------------------------------------------------ Test akışı

    private static void OnPlayModeChanged(PlayModeStateChange change)
    {
        if (!SessionState.GetBool(ActiveKey, false)) return;
        if (change == PlayModeStateChange.EnteredPlayMode)
        {
            Begin();
        }
        else if (change == PlayModeStateChange.EnteredEditMode)
        {
            PlayerSettings.runInBackground = SessionState.GetBool(BackgroundKey, false);
            SessionState.EraseBool(ActiveKey);
            SessionState.EraseBool(BackgroundKey);
            running = false;
            EditorApplication.update -= Tick;
        }
    }

    private static void Begin()
    {
        if (running) return;
        running = true;
        step = 0;
        swings = 0;
        hits = 0;
        errorCount = 0;
        swingShotTaken = false;
        fightShotTaken = false;
        hookedAttack = null;
        report.Length = 0;
        logLines.Clear();
        startTime = EditorApplication.timeSinceStartup;
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        Line("Otomatik test basladi: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  Unity " + Application.unityVersion);
    }

    private static void Tick()
    {
        if (!running || !EditorApplication.isPlaying) return;
        double t = EditorApplication.timeSinceStartup - startTime;

        try
        {
            switch (step)
            {
                case 0:
                    if (t < 1.5) return;
                    Shot("test_1_baslangic");
                    State("Baslangic");
                    step++;
                    break;

                case 1:
                    if (t < 2.0) return;
                    MovePlayerNearEnemies();
                    step++;
                    break;

                case 2:
                    if (t < 3.6) return;
                    Shot("test_2_eskiyalar");
                    State("Eskiyalar yaklasti");
                    nextSwingTime = t + 0.4;
                    step++;
                    break;

                case 3:
                    if (t >= nextSwingTime && t < 7.6)
                    {
                        if (TrySwing()) nextSwingTime = t + 0.5;
                        else nextSwingTime = t + 0.1;
                    }
                    if (!swingShotTaken && swings > 0 && t >= nextSwingTime - 0.36)
                    {
                        swingShotTaken = true;
                        Shot("test_3_kilic");
                    }
                    if (!fightShotTaken && t >= 6.0)
                    {
                        fightShotTaken = true;
                        Shot("test_4_dovus");
                    }
                    if (t >= 8.2) step++;
                    break;

                case 4:
                    Shot("test_5_son");
                    State("Son");
                    Finish();
                    break;
            }
        }
        catch (Exception e)
        {
            Line("TEST ARACI HATASI: " + e);
            Finish();
        }

        if (running && t > 30.0)
        {
            Line("Zaman asimi.");
            Finish();
        }
    }

    private static void Finish()
    {
        if (!running) return;
        running = false;
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= OnLog;
        if (hookedAttack != null) hookedAttack.Hit -= OnPlayerHit;

        Line("");
        Line("Kilic savurma: " + swings + ", isabet: " + hits);
        Line("Hata/istisna sayisi: " + errorCount);
        Line("Gunluk (uyari ve hatalar):");
        foreach (string l in logLines) Line(l);

        string path = Path.Combine(OutputDir(), "test_raporu.txt");
        File.WriteAllText(path, report.ToString(), new UTF8Encoding(false));
        CopyEditorLog();
        Debug.Log("TestAraci: otomatik test bitti, rapor: " + path);
        EditorApplication.isPlaying = false;
    }

    private static void MovePlayerNearEnemies()
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player == null) { Line("Oyuncu bulunamadi."); return; }

        PlayerMotor motor = player.GetComponent<PlayerMotor>();
        Vector3 target = new Vector3(3.2f, 0.05f, 1.4f);
        GameObject enemy = GameObject.Find("Eskiya_1");
        float yaw = 45f;
        if (enemy != null)
        {
            Vector3 d = enemy.transform.position - target;
            yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }
        if (motor != null) motor.Teleport(target, yaw);
        else player.transform.position = target;

        hookedAttack = player.GetComponent<PlayerMeleeAttack>();
        if (hookedAttack != null) hookedAttack.Hit += OnPlayerHit;
        Line("Oyuncu eskiyalarin yanina tasindi: " + target);
    }

    private static void OnPlayerHit(int count)
    {
        hits += Mathf.Max(1, count);
    }

    private static bool TrySwing()
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player == null) return false;
        PlayerMotor motor = player.GetComponent<PlayerMotor>();
        PlayerMeleeAttack attack = player.GetComponent<PlayerMeleeAttack>();
        if (motor == null || attack == null || InputReader.Instance == null) return false;
        if (!motor.CanAct || motor.IsDodging || attack.IsAttacking) return false;

        MethodInfo swing = typeof(PlayerMeleeAttack).GetMethod("Swing", BindingFlags.NonPublic | BindingFlags.Instance);
        if (swing == null) { Line("Swing metodu bulunamadi."); return false; }
        swing.Invoke(attack, null);
        swings++;
        return true;
    }

    private static void State(string title)
    {
        Line("");
        Line("[" + title + "] frame " + Time.frameCount + ", oyun zamani " + Time.time.ToString("0.00") + " s, timeScale " + Time.timeScale.ToString("0.00"));
        if (GameManager.Instance != null) Line("  Oyun durumu: " + GameManager.Instance.State);

        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            Health h = player.GetComponent<Health>();
            Line("  Oyuncu: konum " + player.transform.position.ToString("F1") + (h != null ? ", can " + h.Current.ToString("0") + "/" + h.Max.ToString("0") : ""));
        }

        FieldInfo modeField = typeof(SimpleEnemy).GetField("mode", BindingFlags.NonPublic | BindingFlags.Instance);
        for (int i = 1; i <= 3; i++)
        {
            GameObject e = GameObject.Find("Eskiya_" + i);
            if (e == null) { Line("  Eskiya_" + i + ": yok (oldu ve silindi ya da hic yok)"); continue; }
            Health h = e.GetComponent<Health>();
            SimpleEnemy ai = e.GetComponent<SimpleEnemy>();
            object mode = ai != null && modeField != null ? modeField.GetValue(ai) : null;
            Line("  " + e.name + ": konum " + e.transform.position.ToString("F1")
                 + (h != null ? ", can " + h.Current.ToString("0") + "/" + h.Max.ToString("0") : "")
                 + (mode != null ? ", durum " + mode : ""));
        }
    }

    private static void Shot(string name)
    {
        string path = Capture(name);
        Line("Goruntu: " + Path.GetFileName(path));
    }

    private static void OnLog(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Log) return;
        bool isError = type == LogType.Error || type == LogType.Exception || type == LogType.Assert;
        if (isError) errorCount++;
        if (logLines.Count >= 60) return;
        string entry = "  " + type + ": " + condition;
        if (isError && !string.IsNullOrEmpty(stackTrace)) entry += "\n    " + stackTrace.Replace("\n", "\n    ");
        logLines.Add(entry);
    }

    private static void Line(string text)
    {
        report.AppendLine(text);
    }

    // ------------------------------------------------------------------ Görüntü alma

    private static string Capture(string name)
    {
        Camera cam = Camera.main;
        if (cam == null && Camera.allCamerasCount > 0) cam = Camera.allCameras[0];
        if (cam == null) return "(kamera yok)";

        // Ekran-üstü (overlay) arayüz kameraya çizilmez; görüntüye girmesi için geçici olarak kameraya bağlanır.
        List<Canvas> switched = new List<Canvas>();
        foreach (Canvas canvas in Resources.FindObjectsOfTypeAll<Canvas>())
        {
            if (canvas == null || !canvas.gameObject.scene.IsValid() || !canvas.isActiveAndEnabled || !canvas.isRootCanvas) continue;
            if (canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = cam.nearClipPlane + 0.05f;
            switched.Add(canvas);
        }

        RenderTexture rt = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        RenderTexture previousTarget = cam.targetTexture;
        RenderTexture previousActive = RenderTexture.active;
        Texture2D texture = null;
        try
        {
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            texture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            texture.Apply();
            string path = Path.Combine(OutputDir(), name + ".png");
            File.WriteAllBytes(path, texture.EncodeToPNG());
            return path;
        }
        finally
        {
            cam.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            RenderTexture.ReleaseTemporary(rt);
            if (texture != null) UnityEngine.Object.DestroyImmediate(texture);
            foreach (Canvas canvas in switched)
            {
                if (canvas == null) continue;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = null;
            }
        }
    }

    private static string OutputDir()
    {
        string dir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Onizleme");
        Directory.CreateDirectory(dir);
        return dir;
    }

    // Editör günlüğünün son kısmını Onizleme/ içine kopyalar (pencere kapalıyken hata okumak için).
    private static void CopyEditorLog()
    {
        try
        {
            string logPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Unity", "Editor", "Editor.log");
            if (!File.Exists(logPath)) return;
            using (FileStream stream = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                long start = Math.Max(0L, stream.Length - 300000L);
                stream.Seek(start, SeekOrigin.Begin);
                using (FileStream output = new FileStream(Path.Combine(OutputDir(), "editor_log_son.txt"), FileMode.Create, FileAccess.Write))
                {
                    stream.CopyTo(output);
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("TestAraci: editör günlüğü kopyalanamadı: " + e.Message);
        }
    }
}
