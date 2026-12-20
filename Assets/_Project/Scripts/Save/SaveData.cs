// Dosya: Assets/_Project/Scripts/Save/SaveData.cs
// Objeye eklenmez. Kayıt dosyasına JSON olarak yazılan veri.
// Yeni alan eklerken 'version' sayısını artırın ki eski kayıtlar ayırt edilebilsin.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameCore
{
    [Serializable]
    public class SaveData
    {
        [Serializable]
        public struct Counter
        {
            public string key;
            public int value;
        }

        public int version = 1;
        public string sceneName;
        public bool hasPlayerPosition;
        public Vector3 playerPosition;
        public float playerYaw;
        public float playTime;
        public string savedAtUtc;
        public List<string> flags = new List<string>();
        public List<Counter> counters = new List<Counter>();
    }
}
