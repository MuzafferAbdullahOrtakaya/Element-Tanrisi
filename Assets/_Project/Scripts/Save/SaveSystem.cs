// Dosya: Assets/_Project/Scripts/Save/SaveSystem.cs
// Objeye eklenmez. GameManager tarafından çağrılır.
// Görev: Tek kayıt yuvasını JSON olarak diske yazar/okur.
// Konum (Windows): %USERPROFILE%\AppData\LocalLow\<Şirket>\<Ürün>\kayit_0.json
using System;
using System.IO;
using UnityEngine;

namespace GameCore
{
    public static class SaveSystem
    {
        private const string FileName = "kayit_0.json";

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        public static bool HasSave()
        {
            return File.Exists(FilePath);
        }

        public static bool Save(SaveData data)
        {
            if (data == null) return false;

            string path = FilePath;
            string tempPath = path + ".tmp";
            try
            {
                // Önce geçici dosyaya yaz, sonra yer değiştir: yazma yarıda kesilirse eski kayıt bozulmaz.
                File.WriteAllText(tempPath, JsonUtility.ToJson(data, true));
                if (File.Exists(path)) File.Delete(path);
                File.Move(tempPath, path);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"SaveSystem: Kayıt yazılamadı ({path}): {e.Message}");
                return false;
            }
        }

        public static SaveData Load()
        {
            string path = FilePath;
            if (!File.Exists(path)) return null;

            try
            {
                return JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            }
            catch (Exception e)
            {
                Debug.LogError($"SaveSystem: Kayıt okunamadı ({path}): {e.Message}");
                return null;
            }
        }

        public static void Delete()
        {
            try
            {
                if (File.Exists(FilePath)) File.Delete(FilePath);
            }
            catch (Exception e)
            {
                Debug.LogError($"SaveSystem: Kayıt silinemedi: {e.Message}");
            }
        }
    }
}
