// Dosya: Assets/_Project/Scripts/Combat/ElementType.cs
// Objeye eklenmez. Hasar türleri ve Lykiay'ın element güçleri.
using UnityEngine;

namespace GameCore
{
    public enum ElementType
    {
        None,    // Kılıç / fiziksel
        Ates,
        Su,
        Toprak,
        Hava
    }

    public struct DamageInfo
    {
        public float amount;
        public ElementType element;
        public Vector3 sourcePosition;
        public GameObject source;

        public DamageInfo(float amount, ElementType element, Vector3 sourcePosition, GameObject source)
        {
            this.amount = amount;
            this.element = element;
            this.sourcePosition = sourcePosition;
            this.source = source;
        }
    }
}
