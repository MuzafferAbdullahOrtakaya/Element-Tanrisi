// Dosya: Assets/_Project/Scripts/Visuals/KiyafetCesidi.cs
// Obje: kalabalıktaki halk karakterleri (Halk_Erkek / Halk_Kadin örnekleri; kurulum aracı ekler).
// Aynı modelden çoğaltılan halkın hepsi aynı renk giyinmesin diye kumaş, bordür ve kuşak rengini
// karaktere özgü tohumla antik boyalardan (yün, aşı boyası, kökboya, zeytin, çivit...) seçer.
// Malzemeyi kopyalamaz: MaterialPropertyBlock ile yalnızca _BaseColor'ı değiştirir (bellek ve RTX 2050 dostu).
// Malzeme adları KarakterAraci'nin "<Karakter>_<Yuva>" kuralına uyar (ör. Halk_Erkek_Kumas).
using UnityEngine;

namespace GameCore
{
    public class KiyafetCesidi : MonoBehaviour
    {
        [SerializeField] private int tohum;

        // sRGB; SetColor doğrusal renk uzayına kendisi çevirir
        private static readonly Color[] Kumaslar =
        {
            new Color(0.80f, 0.74f, 0.62f),   // boyanmamış yün
            new Color(0.86f, 0.83f, 0.75f),   // keten
            new Color(0.70f, 0.53f, 0.30f),   // aşı boyası
            new Color(0.56f, 0.22f, 0.16f),   // kökboya kırmızısı
            new Color(0.46f, 0.46f, 0.29f),   // zeytin
            new Color(0.36f, 0.43f, 0.52f),   // soluk çivit
            new Color(0.47f, 0.35f, 0.24f),   // kahve
            new Color(0.78f, 0.60f, 0.32f),   // soluk safran
            new Color(0.34f, 0.32f, 0.30f),   // koyu gri yün
            new Color(0.62f, 0.40f, 0.36f),   // gülkurusu
        };

        private static readonly Color[] Bordurler =
        {
            new Color(0.40f, 0.14f, 0.10f),
            new Color(0.25f, 0.27f, 0.36f),
            new Color(0.55f, 0.42f, 0.22f),
            new Color(0.30f, 0.30f, 0.18f),
            new Color(0.20f, 0.15f, 0.12f),
        };

        public void TohumAyarla(int yeniTohum)
        {
            tohum = yeniTohum;
        }

        private void Start()
        {
            System.Random rng = new System.Random(tohum);
            Color kumas = Kumaslar[rng.Next(Kumaslar.Length)];
            Color bordur = Bordurler[rng.Next(Bordurler.Length)];
            Color kusak = Kumaslar[rng.Next(Kumaslar.Length)] * 0.8f;
            kusak.a = 1f;
            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string ad = mats[i].name;
                    Color renk;
                    if (ad.EndsWith("_Kumas")) renk = kumas;
                    else if (ad.EndsWith("_Bordur")) renk = bordur;
                    else if (ad.EndsWith("_Kusak")) renk = kusak;
                    else continue;
                    r.GetPropertyBlock(mpb, i);
                    mpb.SetColor("_BaseColor", renk);
                    r.SetPropertyBlock(mpb, i);
                }
            }
        }
    }
}
