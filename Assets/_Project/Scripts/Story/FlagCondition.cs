// Dosya: Assets/_Project/Scripts/Story/FlagCondition.cs
// Objeye eklenmez. Interactable, StoryTrigger ve SceneDoor bileşenlerinin Inspector'ında
// "Koşul" alanı olarak görünür.
// Görev: "Şu bayraklar açıksa ve şunlar kapalıysa" koşulunu tek yerde değerlendirir.
using System;
using UnityEngine;

namespace GameCore
{
    [Serializable]
    public class FlagCondition
    {
        [Tooltip("Bu bayrakların HEPSİ açık olmalı. Boş bırakılabilir.")]
        public string[] requiredFlags = Array.Empty<string>();

        [Tooltip("Bu bayraklardan HİÇBİRİ açık olmamalı. Boş bırakılabilir.")]
        public string[] forbiddenFlags = Array.Empty<string>();

        public bool IsMet(StoryFlags flags)
        {
            if (requiredFlags != null)
            {
                for (int i = 0; i < requiredFlags.Length; i++)
                {
                    string flag = requiredFlags[i];
                    if (string.IsNullOrEmpty(flag)) continue;
                    if (flags == null || !flags.Has(flag)) return false;
                }
            }

            if (forbiddenFlags != null && flags != null)
            {
                for (int i = 0; i < forbiddenFlags.Length; i++)
                {
                    if (flags.Has(forbiddenFlags[i])) return false;
                }
            }

            return true;
        }
    }
}
