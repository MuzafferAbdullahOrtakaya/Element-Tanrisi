// Dosya: Assets/_Project/Scripts/Visuals/AtesParilti.cs
// Eklenecek obje: Yanan evin pencere ve kapı boşlukları (M_Pencere_Ates_Isik malzemeli MeshRenderer).
// Görev: İçerideki yangının parıltısını gürültüyle titretir. Malzemeye dokunmaz; MaterialPropertyBlock ile _BaseColor'u oynatır.
using UnityEngine;

namespace GameCore
{
    [RequireComponent(typeof(Renderer))]
    public class AtesParilti : MonoBehaviour
    {
        [Tooltip("Parlaklığın en fazla ne kadar oynayacağı (0.3 = %30).")]
        [SerializeField] private float titreme = 0.3f;
        [SerializeField] private float hiz = 3.2f;

        private static readonly int RenkId = Shader.PropertyToID("_BaseColor");

        private Renderer rend;
        private MaterialPropertyBlock blok;
        private Color temelRenk = Color.white;
        private float seed;

        private void Awake()
        {
            rend = GetComponent<Renderer>();
            blok = new MaterialPropertyBlock();
            Material m = rend.sharedMaterial;
            if (m != null && m.HasProperty(RenkId)) temelRenk = m.GetColor(RenkId);
            seed = Random.value * 100f;
        }

        private void Update()
        {
            float t = Time.time * hiz;
            float n = Mathf.PerlinNoise(seed, t) * 0.7f + Mathf.PerlinNoise(seed + 7f, t * 2.7f) * 0.3f;
            float k = 1f + (n - 0.5f) * 2f * titreme;
            blok.SetColor(RenkId, temelRenk * k);
            rend.SetPropertyBlock(blok);
        }
    }
}
