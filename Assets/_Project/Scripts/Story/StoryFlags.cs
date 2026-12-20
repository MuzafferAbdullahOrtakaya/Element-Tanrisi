// Dosya: Assets/_Project/Scripts/Story/StoryFlags.cs
// Objeye eklenmez. GameManager.Instance.Flags üzerinden kullanılır.
// Görev: Hikayenin ilerleyişini konseptten bağımsız tutar.
//  - Bayrak (flag): açık/kapalı bilgi. Ör: "kapi_acildi", "ahmet_ile_konusuldu"
//  - Sayaç (counter): tam sayı. Ör: "toplanan_not", "sigorta_acilan"
// İsimlendirme önerisi: küçük harf, Türkçe karakter yok, alt çizgi. Ör: "bolum1_jenerator_tamir"
using System;
using System.Collections.Generic;

namespace GameCore
{
    public class StoryFlags
    {
        private readonly HashSet<string> flags = new HashSet<string>();
        private readonly Dictionary<string, int> counters = new Dictionary<string, int>();

        /// <summary>Bir bayrak veya sayaç değiştiğinde adını verir. Clear() sonrası null gelir.</summary>
        public event Action<string> Changed;

        public bool Has(string flag)
        {
            return !string.IsNullOrEmpty(flag) && flags.Contains(flag);
        }

        public void Set(string flag, bool value = true)
        {
            if (string.IsNullOrEmpty(flag)) return;

            bool changed = value ? flags.Add(flag) : flags.Remove(flag);
            if (changed) Changed?.Invoke(flag);
        }

        public int GetCounter(string key)
        {
            if (string.IsNullOrEmpty(key)) return 0;
            return counters.TryGetValue(key, out int value) ? value : 0;
        }

        public void SetCounter(string key, int value)
        {
            if (string.IsNullOrEmpty(key)) return;
            if (counters.TryGetValue(key, out int old) && old == value) return;

            counters[key] = value;
            Changed?.Invoke(key);
        }

        public void AddCounter(string key, int amount = 1)
        {
            SetCounter(key, GetCounter(key) + amount);
        }

        public void Clear()
        {
            flags.Clear();
            counters.Clear();
            Changed?.Invoke(null);
        }

        public void WriteTo(SaveData data)
        {
            data.flags.Clear();
            data.flags.AddRange(flags);

            data.counters.Clear();
            foreach (KeyValuePair<string, int> pair in counters)
            {
                data.counters.Add(new SaveData.Counter { key = pair.Key, value = pair.Value });
            }
        }

        public void ReadFrom(SaveData data)
        {
            flags.Clear();
            counters.Clear();

            if (data.flags != null)
            {
                foreach (string flag in data.flags)
                {
                    if (!string.IsNullOrEmpty(flag)) flags.Add(flag);
                }
            }

            if (data.counters != null)
            {
                foreach (SaveData.Counter counter in data.counters)
                {
                    if (!string.IsNullOrEmpty(counter.key)) counters[counter.key] = counter.value;
                }
            }

            Changed?.Invoke(null);
        }
    }
}
