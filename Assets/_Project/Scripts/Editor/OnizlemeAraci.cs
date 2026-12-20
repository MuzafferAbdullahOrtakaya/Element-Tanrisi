// Dosya: Assets/_Project/Scripts/Editor/OnizlemeAraci.cs
// Objeye eklenmez. Editör test araçlarının ortak görüntü alma yardımcısı.
// Main Camera görüntüsünü (ekran üstü arayüz dahil) proje klasöründeki Onizleme/ içine PNG kaydeder.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class OnizlemeAraci
{
    public const int Width = 1600;
    public const int Height = 900;

    public static string Yakala(string name, Camera cam = null)
    {
        if (cam == null) cam = Camera.main;
        if (cam == null && Camera.allCamerasCount > 0) cam = Camera.allCameras[0];
        if (cam == null) return "(kamera yok)";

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
            string path = Path.Combine(Klasor(), name + ".png");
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

    /// <summary>
    /// Editör arka plandayken (ekran kapalı vb.) Unity oyun döngüsünü durdurabiliyor. Test araçları her
    /// editör güncellemesinde bunu çağırır: oyun duraklatılır ve tek kare ilerletilir. Kare süresi sabit (1/30 sn).
    /// </summary>
    public static void KareIlerlet()
    {
        if (!UnityEditor.EditorApplication.isPlaying) return;
        if (Time.captureDeltaTime <= 0f) Time.captureDeltaTime = 1f / 30f;
        if (!UnityEditor.EditorApplication.isPaused) UnityEditor.EditorApplication.isPaused = true;
        // Oyun penceresi çizilmezken deri (skinned) modeller "görünmez" sayılıp bükülmüyor; testte hep bükülsün.
        foreach (SkinnedMeshRenderer smr in Resources.FindObjectsOfTypeAll<SkinnedMeshRenderer>())
        {
            if (smr == null || !smr.gameObject.scene.IsValid()) continue;
            if (!smr.updateWhenOffscreen) smr.updateWhenOffscreen = true;
        }
        UnityEditor.EditorApplication.Step();
    }

    public static void KareIlerletmeyiBitir()
    {
        Time.captureDeltaTime = 0f;
        if (UnityEditor.EditorApplication.isPlaying) UnityEditor.EditorApplication.isPaused = false;
    }

    public static string Klasor()
    {
        string dir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Onizleme");
        Directory.CreateDirectory(dir);
        return dir;
    }

    public static void EditorGunlugunuKopyala()
    {
        try
        {
            // Unity Hub bu projeyi günlüğü proje klasörüne (Logs/Editor.log) yazacak şekilde açıyor.
            string logPath = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Logs", "Editor.log");
            if (!File.Exists(logPath)) logPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Unity", "Editor", "Editor.log");
            if (!File.Exists(logPath)) return;
            using (FileStream stream = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                long start = Math.Max(0L, stream.Length - 300000L);
                stream.Seek(start, SeekOrigin.Begin);
                using (FileStream output = new FileStream(Path.Combine(Klasor(), "editor_log_son.txt"), FileMode.Create, FileAccess.Write))
                {
                    stream.CopyTo(output);
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("OnizlemeAraci: editör günlüğü kopyalanamadı: " + e.Message);
        }
    }
}
