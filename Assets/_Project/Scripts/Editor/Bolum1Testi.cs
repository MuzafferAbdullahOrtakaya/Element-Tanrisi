// Dosya: Assets/_Project/Scripts/Editor/Bolum1Testi.cs
// Objeye eklenmez (Editor klasörü). Menü: Oyun > Bölüm 1 Testi > (Baştan / Pazardan / Kılıçtan / Yangından / Yanan Evden / Finalden)
// Bölüm 1 sahnesini açar, Play'e girer ve bölümü kendi kendine oynatır (Bolum1Yonetici test modu: oyuncu
// hedeflere kendisi yürür, etkileşimleri yapar, kavgada vurur, diyaloglar kendisi ilerler).
// Her kontrol noktasında Onizleme/b1_<ad>.png görüntüsü alınır; sonunda Onizleme/bolum1_test_raporu.txt yazılır.
// Editör arka plandayken de çalışsın diye oyun kare kare ilerletilir (OnizlemeAraci.KareIlerlet).
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using GameCore;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class Bolum1Testi
{
    private const string AktifAnahtar = "GameCore.Bolum1Testi.Aktif";
    private const string SahnePath = "Assets/_Project/Scenes/Bolum1_SuSatiyorum.unity";
    private const int CekimGecikmesi = 18;
    private const int EnFazlaKare = 40000;

    private static bool calisiyor;
    private static int kare;
    private static DateTime baslangic;
    private static readonly List<KeyValuePair<string, int>> bekleyenler = new List<KeyValuePair<string, int>>();
    private static readonly StringBuilder rapor = new StringBuilder();
    private static readonly List<string> hatalar = new List<string>();
    private static int bittiKaresi = -1;
    private static string sonDurum = "";
    private static int sonDurumKaresi;

    static Bolum1Testi()
    {
        EditorApplication.playModeStateChanged += OyunDurumu;
        if (SessionState.GetBool(AktifAnahtar, false) && EditorApplication.isPlaying) Basla();
    }

    [MenuItem("Oyun/Bölüm 1 Testi/Baştan")] private static void T0() => Calistir(0);
    [MenuItem("Oyun/Bölüm 1 Testi/Pazardan")] private static void T2() => Calistir(2);
    [MenuItem("Oyun/Bölüm 1 Testi/Kılıçtan")] private static void T3() => Calistir(3);
    [MenuItem("Oyun/Bölüm 1 Testi/Yangından")] private static void T4() => Calistir(4);
    [MenuItem("Oyun/Bölüm 1 Testi/Yanan Evden")] private static void T5() => Calistir(5);
    [MenuItem("Oyun/Bölüm 1 Testi/Finalden")] private static void T6() => Calistir(6);

    private static void Calistir(int sahne)
    {
        if (EditorApplication.isPlaying) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!File.Exists(Path.Combine(Path.GetDirectoryName(Application.dataPath), SahnePath)))
        {
            Debug.LogError("Bolum1Testi: sahne yok, önce Oyun > Test Sahnesini Kur.");
            return;
        }
        EditorSceneManager.OpenScene(SahnePath);
        PlayerPrefs.SetInt(Bolum1Yonetici.TestAnahtari, 1);
        PlayerPrefs.SetInt(Bolum1Yonetici.SahneAnahtari, sahne);
        PlayerPrefs.Save();
        SessionState.SetBool(AktifAnahtar, true);
        foreach (string f in Directory.GetFiles(OnizlemeAraci.Klasor(), "b1_*.png"))
        {
            try { File.Delete(f); } catch (Exception) { }
        }
        EditorApplication.isPlaying = true;
    }

    private static void OyunDurumu(PlayModeStateChange d)
    {
        if (!SessionState.GetBool(AktifAnahtar, false)) return;
        if (d == PlayModeStateChange.EnteredPlayMode)
        {
            Basla();
        }
        else if (d == PlayModeStateChange.EnteredEditMode)
        {
            Temizle();
        }
    }

    private static void Basla()
    {
        if (calisiyor) return;
        calisiyor = true;
        kare = 0;
        bittiKaresi = -1;
        sonDurum = "";
        sonDurumKaresi = 0;
        baslangic = DateTime.Now;
        bekleyenler.Clear();
        hatalar.Clear();
        rapor.Length = 0;
        rapor.AppendLine("Bölüm 1 otomatik test - " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        Time.captureDeltaTime = 1f / 20f;
        Bolum1Yonetici.KontrolNoktasi += KontrolNoktasi;
        Application.logMessageReceived += Gunluk;
        EditorApplication.update += Tik;
    }

    private static void Temizle()
    {
        calisiyor = false;
        EditorApplication.update -= Tik;
        Bolum1Yonetici.KontrolNoktasi -= KontrolNoktasi;
        Application.logMessageReceived -= Gunluk;
        PlayerPrefs.DeleteKey(Bolum1Yonetici.TestAnahtari);
        PlayerPrefs.DeleteKey(Bolum1Yonetici.SahneAnahtari);
        PlayerPrefs.Save();
        SessionState.EraseBool(AktifAnahtar);
        Time.captureDeltaTime = 0f;
    }

    private static void Gunluk(string mesaj, string yigin, LogType tur)
    {
        if (tur != LogType.Error && tur != LogType.Exception && tur != LogType.Assert) return;
        if (hatalar.Count >= 60) return;
        string ilk = yigin;
        if (!string.IsNullOrEmpty(ilk))
        {
            int n = ilk.IndexOf('\n');
            if (n > 0) ilk = ilk.Substring(0, n);
        }
        hatalar.Add("[" + kare + "] " + tur + ": " + mesaj + " @ " + ilk);
    }

    private static void KontrolNoktasi(string ad)
    {
        rapor.AppendLine(string.Format("kare {0,6}  {1,6:0.0} sn  {2}", kare, kare / 20f, ad));
        bekleyenler.Add(new KeyValuePair<string, int>(ad, kare + CekimGecikmesi));
    }

    private static void Tik()
    {
        if (!calisiyor) return;
        if (!EditorApplication.isPlaying) return;
        kare++;
        OnizlemeAraci.KareIlerlet();

        for (int i = bekleyenler.Count - 1; i >= 0; i--)
        {
            if (kare < bekleyenler[i].Value) continue;
            string ad = bekleyenler[i].Key;
            bekleyenler.RemoveAt(i);
            try
            {
                OnizlemeAraci.Yakala("b1_" + ad);
            }
            catch (Exception e)
            {
                hatalar.Add("görüntü alınamadı " + ad + ": " + e.Message);
            }
        }

        if (Bolum1Yonetici.Durum != sonDurum)
        {
            sonDurum = Bolum1Yonetici.Durum;
            sonDurumKaresi = kare;
        }
        bool takildi = kare - sonDurumKaresi > 2400;
        if (Bolum1Yonetici.Bitti && bittiKaresi < 0) bittiKaresi = kare;
        bool bitti = bittiKaresi >= 0 && kare > bittiKaresi + CekimGecikmesi + 2 && bekleyenler.Count == 0;
        if (bitti || takildi || kare > EnFazlaKare)
        {
            if (takildi)
            {
                rapor.AppendLine("TAKILDI: '" + sonDurum + "' sonrası 2400 kare ilerleme yok.");
                OnizlemeAraci.Yakala("b1_takildi");
            }
            if (kare > EnFazlaKare) rapor.AppendLine("ZAMAN AŞIMI");
            Bitir(bitti);
        }
    }

    private static void Bitir(bool basarili)
    {
        rapor.AppendLine();
        rapor.AppendLine(basarili ? "SONUÇ: bölüm sonuna kadar oynandı." : "SONUÇ: bölüm sonuna gelinmedi.");
        rapor.AppendLine("Toplam kare: " + kare + " (" + (kare / 20f).ToString("0") + " sn oyun süresi), gerçek süre: " + (DateTime.Now - baslangic).TotalSeconds.ToString("0") + " sn");
        rapor.AppendLine("Hatalar (" + hatalar.Count + "):");
        foreach (string h in hatalar) rapor.AppendLine("  " + h);
        File.WriteAllText(Path.Combine(OnizlemeAraci.Klasor(), "bolum1_test_raporu.txt"), rapor.ToString());
        OnizlemeAraci.EditorGunlugunuKopyala();
        OnizlemeAraci.KareIlerletmeyiBitir();
        calisiyor = false;
        EditorApplication.update -= Tik;
        EditorApplication.isPlaying = false;
    }
}
