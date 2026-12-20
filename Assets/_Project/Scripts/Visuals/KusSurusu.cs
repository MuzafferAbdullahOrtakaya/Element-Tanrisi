// Dosya: Assets/_Project/Scripts/Visuals/KusSurusu.cs
// Obje: _Bolum1Sahne/_Gunduz/KusSurusu (kurulum aracı ekler; gündüz grubu kapanınca kuşlar da kaybolur).
// Pazar meydanının üstünde daireler çizen küçük bir kuş sürüsü: kanat çırpar, arada süzülür, dönüşe yatar.
// Kuşların gölgesi taş zeminde gezer: meydan canlı görünür. Model yok: gövde ve kanatlar kodla üretilen
// birkaç üçgendir (RTX 2050 için önemsiz maliyet). Sahne akışını etkilemez, çarpışması yoktur.
using UnityEngine;

namespace GameCore
{
    public class KusSurusu : MonoBehaviour
    {
        [SerializeField] private int adet = 7;
        [SerializeField] private float yaricap = 5.5f;
        [SerializeField] private float yukseklik = 4.2f;
        [SerializeField] private float boyut = 0.85f;
        [SerializeField] private Color renk = new Color(0.15f, 0.14f, 0.13f);
        [SerializeField] private int tohum = 7;

        private struct Kus
        {
            public Transform kok, solKanat, sagKanat;
            public float faz, hiz, r, h, cirpmaHizi, suzulmeFazi;
        }

        private Kus[] kuslar;
        private Material malzeme;
        private static Mesh govdeMesh, kanatMesh;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void StatikleriSifirla()
        {
            govdeMesh = null;
            kanatMesh = null;
        }

        private void Awake()
        {
            Kur();
        }

        private void Kur()
        {
            if (kuslar != null) return;
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            malzeme = new Material(lit != null ? lit : Shader.Find("Standard"));
            malzeme.SetColor("_BaseColor", renk);
            malzeme.SetFloat("_Smoothness", 0.15f);
            malzeme.SetFloat("_Cull", 0f);
            if (govdeMesh == null) govdeMesh = GovdeMesh();
            if (kanatMesh == null) kanatMesh = KanatMesh();
            System.Random rng = new System.Random(tohum);
            kuslar = new Kus[adet];
            for (int i = 0; i < adet; i++)
            {
                Kus k = new Kus();
                k.kok = new GameObject("Kus_" + i).transform;
                k.kok.SetParent(transform, false);
                k.kok.localScale = Vector3.one * boyut * (0.85f + 0.3f * (float)rng.NextDouble());
                Parca("Govde", k.kok, govdeMesh);
                k.solKanat = Parca("Kanat_Sol", k.kok, kanatMesh);
                k.sagKanat = Parca("Kanat_Sag", k.kok, kanatMesh);
                k.sagKanat.localScale = new Vector3(-1f, 1f, 1f);
                k.faz = (float)rng.NextDouble() * Mathf.PI * 2f;
                k.hiz = 0.32f + 0.12f * (float)rng.NextDouble();
                k.r = yaricap * (0.65f + 0.5f * (float)rng.NextDouble());
                k.h = yukseklik + 1.6f * (float)rng.NextDouble();
                k.cirpmaHizi = 9f + 3f * (float)rng.NextDouble();
                k.suzulmeFazi = (float)rng.NextDouble() * 10f;
                kuslar[i] = k;
            }
            Debug.Log("KusSurusu: " + adet + " kuş, merkez " + transform.position + ", yükseklik " + yukseklik);
        }

        private Transform Parca(string ad, Transform ust, Mesh mesh)
        {
            GameObject go = new GameObject(ad);
            go.transform.SetParent(ust, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = malzeme;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            r.receiveShadows = false;
            return go.transform;
        }

        private void Update()
        {
            if (kuslar == null) return;
            float t = Time.time;
            Vector3 merkez = transform.position;
            for (int i = 0; i < kuslar.Length; i++)
            {
                Kus k = kuslar[i];
                float a = k.faz + t * k.hiz;
                float r = k.r + Mathf.Sin(t * 0.37f + k.faz) * 1.0f;
                Vector3 p = merkez + new Vector3(Mathf.Cos(a) * r, k.h + Mathf.Sin(t * 0.8f + k.faz * 2f) * 0.6f, Mathf.Sin(a) * r * 0.8f);
                Vector3 ileri = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a) * 0.8f).normalized;
                k.kok.position = p;
                k.kok.rotation = Quaternion.LookRotation(ileri, Vector3.up) * Quaternion.Euler(0f, 0f, -24f);  // dönüşe yatış
                // çırp-süzül döngüsü: 2.5 sn çırpar, 1.5 sn kanat açık süzülür
                float dongu = Mathf.Repeat(t + k.suzulmeFazi, 4f);
                float aci = dongu < 2.5f ? Mathf.Sin(t * k.cirpmaHizi) * 38f : 6f;
                k.solKanat.localRotation = Quaternion.Euler(0f, 0f, aci);
                k.sagKanat.localRotation = Quaternion.Euler(0f, 0f, -aci);
            }
        }

        private static Mesh GovdeMesh()
        {
            Mesh m = new Mesh { name = "Kus_Govde" };
            m.vertices = new[]
            {
                new Vector3(0f, 0f, 0.2f), new Vector3(0.045f, 0f, 0f), new Vector3(0f, 0.04f, 0.02f),
                new Vector3(-0.045f, 0f, 0f), new Vector3(0f, -0.03f, 0.01f), new Vector3(0f, 0f, -0.16f),
                new Vector3(0.06f, 0f, -0.22f), new Vector3(-0.06f, 0f, -0.22f)
            };
            m.triangles = new[]
            {
                0, 1, 2, 0, 2, 3, 0, 4, 1, 0, 3, 4,
                5, 2, 1, 5, 3, 2, 5, 1, 4, 5, 4, 3,
                5, 6, 7
            };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh KanatMesh()
        {
            // sol kanat: omuzdan dışa (yerel +x), uç geriye süpürülmüş
            Mesh m = new Mesh { name = "Kus_Kanat" };
            m.vertices = new[]
            {
                new Vector3(0.03f, 0f, 0.07f), new Vector3(0.03f, 0f, -0.06f),
                new Vector3(0.2f, 0.01f, 0.02f), new Vector3(0.34f, 0.015f, -0.08f)
            };
            m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private void OnDestroy()
        {
            if (malzeme != null) Destroy(malzeme);
        }
    }
}
