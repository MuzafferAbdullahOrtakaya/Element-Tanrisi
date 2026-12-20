// Dosya: Assets/_Project/Scripts/Editor/DerlemeIsareti.cs
// Objeye eklenmez. Her derlemeden (domain reload) sonra <proje>/Onizleme/derleme_tamam.txt dosyasına saat yazar.
// Uzaktan çalışırken "kod derlendi mi, yeni kod mu çalışıyor?" sorusunun cevabı bu dosyanın tarihidir.
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class DerlemeIsareti
{
    static DerlemeIsareti()
    {
        try
        {
            string klasor = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Onizleme");
            Directory.CreateDirectory(klasor);
            File.WriteAllText(Path.Combine(klasor, "derleme_tamam.txt"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        }
        catch (Exception)
        {
            // önemsiz: yalnızca uzaktan takip için
        }
    }
}
