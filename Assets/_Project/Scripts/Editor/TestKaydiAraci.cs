// Dosya: Assets/_Project/Scripts/Editor/TestKaydiAraci.cs
// Objeye eklenmez. "Editor" klasöründe olduğu için sadece Unity editöründe çalışır, oyuna girmez.
// Menüler:
//   Oyun > Test Kaydı (Play'de otomatik) : işaretliyken her Play'de TestKaydedici çalışır
//                                          (saniyede 4 kare, oyun sesi, olaylar; en fazla 120 sn).
//   Oyun > Test Kayıtları Klasörünü Aç  : <proje>/TestKayitlari klasörünü açar.
// Kayıtlar canlı değildir; oynanan bölüm Play bitince kayit.zip olarak incelenir.
using System.IO;
using GameCore;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class TestKaydiAraci
{
    private const string MenuPath = "Oyun/Test Kaydı (Play'de otomatik)";
    private const string FolderMenuPath = "Oyun/Test Kayıtları Klasörünü Aç";
    private const string PrefKey = "GameCore.TestKaydi.Acik";

    static TestKaydiAraci()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        EditorApplication.delayCall += () => Menu.SetChecked(MenuPath, Enabled);
    }

    private static bool Enabled => EditorPrefs.GetBool(PrefKey, true);

    [MenuItem(MenuPath)]
    private static void Toggle()
    {
        EditorPrefs.SetBool(PrefKey, !Enabled);
        Menu.SetChecked(MenuPath, Enabled);
        Debug.Log(Enabled
            ? "Test kaydı açık: her Play'de kayıt alınır (TestKayitlari klasörü)."
            : "Test kaydı kapalı.");
    }

    [MenuItem(MenuPath, true)]
    private static bool ToggleValidate()
    {
        Menu.SetChecked(MenuPath, Enabled);
        return true;
    }

    [MenuItem(FolderMenuPath)]
    private static void OpenFolder()
    {
        string dir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "TestKayitlari");
        Directory.CreateDirectory(dir);
        EditorUtility.RevealInFinder(dir);
    }

    private static void OnPlayModeChanged(PlayModeStateChange change)
    {
        if (change == PlayModeStateChange.EnteredPlayMode && Enabled) TestKaydedici.Begin();
    }
}
