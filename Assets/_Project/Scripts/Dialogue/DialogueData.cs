// Dosya: Assets/_Project/Scripts/Dialogue/DialogueData.cs
// Objeye eklenmez. Project penceresinde sağ tık > Create > Oyun > Diyalog ile varlık oluşturulur.
// Halit (senaryo) satırları buraya yazar, Mehmet seslendirme kliplerini "Voice" alanına sürükler.
// Önerilen klasör: Assets/_Project/Data/Dialogues/  Ad örneği: B1_Anka_Okul.asset
using System;
using UnityEngine;

namespace GameCore
{
    [CreateAssetMenu(fileName = "YeniDiyalog", menuName = "Oyun/Diyalog", order = 0)]
    public class DialogueData : ScriptableObject
    {
        [Serializable]
        public class Line
        {
            [Tooltip("Konuşan kişinin adı. Boşsa iç ses / anlatıcı gibi görünür.")]
            public string speaker;
            [TextArea(2, 6)] public string text;
            [Tooltip("İsteğe bağlı seslendirme klibi.")]
            public AudioClip voice;
        }

        public Line[] lines = Array.Empty<Line>();

        [Tooltip("Diyalog sonunda açılacak hikaye bayrakları.")]
        public string[] setFlagsOnEnd = Array.Empty<string>();
    }
}
