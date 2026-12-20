// Dosya: Assets/_Project/Scripts/Visuals/GokYazisi.cs
// Obje: Bölüm 1 sahnesindeki "GokYazisi" objesi (kurulum aracı ekler; harf, alev, kıvılcım malzemelerini ve ışığı bağlar).
// "LYKIAY" adı gökte ateşten harflerle doğar: harfler Marcellus yazı tipinin dış hatlarından kurulan meshlerdir
// (GokYazisiHarfleri.cs), üzerlerinde sıcak damarlar akar, yüzeylerinden alev ve kıvılcım fışkırır.
// Harfler sırayla aşağıdan yükselerek belirir, titrer, sonunda yukarı doğru kıvılcımlara dağılıp söner.
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace GameCore
{
    public class GokYazisi : MonoBehaviour
    {
        [SerializeField] private string metin = "LYKIAY";
        [Tooltip("Harf yüzeyi: toplamalı (ışık gibi) malzeme; dokusu yukarı akan ateş damarları.")]
        [SerializeField] private Material harfMalzemesi;
        [Tooltip("Harflerden çıkan alevler (4x4 alev atlası).")]
        [SerializeField] private Material alevMalzemesi;
        [Tooltip("Harflerden saçılan kıvılcımlar.")]
        [SerializeField] private Material kivilcimMalzemesi;
        [SerializeField] private Light isik;
        [Tooltip("Eski TextMeshPro yazısı (varsa gizlenir).")]
        [SerializeField] private TextMeshPro yazi;
        [Tooltip("Büyük harflerin dünyadaki yüksekliği (metre).")]
        [SerializeField] private float harfYuksekligi = 5f;
        [Tooltip("Harfler arası boşluk (em).")]
        [SerializeField] private float harfAraligi = 0.16f;
        [SerializeField] private Color ustRenk = new Color(1f, 0.8f, 0.38f);
        [SerializeField] private Color altRenk = new Color(1f, 0.24f, 0.03f);
        [SerializeField] private float parlaklik = 2.2f;
        [Tooltip("Her harften saniyede çıkan alev sayısı.")]
        [SerializeField] private float alevYogunlugu = 60f;
        [SerializeField] private float kivilcimYogunlugu = 14f;
        [SerializeField] private float isikSiddeti = 40f;

        private class Harf
        {
            public Transform t;
            public MeshRenderer mr;
            public Vector3 temel;
            public Vector3[] ornekler;
            public float alevBirikim;
            public float kivilcimBirikim;
            public float gorunurluk;
        }

        private readonly List<Harf> harfler = new List<Harf>();
        private ParticleSystem alev;
        private ParticleSystem kivilcim;
        private MaterialPropertyBlock mpb;
        private Transform kok;
        private float zaman;
        private float sure;
        private bool oynuyor;
        private bool kuruldu;

        public bool Oynuyor => oynuyor;

        private void Awake()
        {
            if (yazi == null) yazi = GetComponentInChildren<TextMeshPro>(true);
            if (yazi != null) yazi.gameObject.SetActive(false);
            if (isik != null) isik.intensity = 0f;
            Kur();
            if (kok != null) kok.gameObject.SetActive(false);
        }

        /// <summary>Yazıyı gösterir; toplam süre sonunda kendiliğinden kaybolur.</summary>
        public void Oynat(float toplamSure = 7f)
        {
            Kur();
            if (kok == null) return;
            kok.gameObject.SetActive(true);
            zaman = 0f;
            sure = Mathf.Max(3f, toplamSure);
            oynuyor = true;
            foreach (Harf h in harfler)
            {
                h.gorunurluk = 0f;
                h.alevBirikim = 0f;
                h.kivilcimBirikim = 0f;
                h.t.localPosition = h.temel;
                h.t.localScale = Vector3.zero;
            }
            if (alev != null)
            {
                alev.Clear();
                alev.Play();
            }
            if (kivilcim != null)
            {
                kivilcim.Clear();
                kivilcim.Play();
            }
        }

        // ------------------------------------------------------------------ kurulum

        private void Kur()
        {
            if (kuruldu) return;
            kuruldu = true;
            mpb = new MaterialPropertyBlock();
            GameObject kg = new GameObject("Harfler");
            kok = kg.transform;
            kok.SetParent(transform, false);

            float olcek = harfYuksekligi / GokYazisiHarfleri.BuyukHarf;
            float genislik = 0f;
            int sayi = 0;
            foreach (char c in metin)
            {
                GokYazisiHarfleri.Al(c, out float ilr, out _, out _);
                genislik += ilr;
                sayi++;
            }
            genislik += harfAraligi * Mathf.Max(0, sayi - 1);
            float x = -genislik * 0.5f;
            foreach (char c in metin)
            {
                bool var = GokYazisiHarfleri.Al(c, out float ilerleme, out float[] nk, out int[] uc);
                if (var && nk != null && nk.Length >= 6 && uc != null && uc.Length >= 3)
                    harfler.Add(HarfKur(c, x, olcek, nk, uc));
                x += ilerleme + harfAraligi;
            }
            // Harfler taban çizgisi y = 0'dan yukarı kurulur; yazının ortası objenin konumunda dursun.
            kok.localPosition = new Vector3(0f, -harfYuksekligi * 0.5f, 0f);

            alev = Partikul("Alev", alevMalzemesi, false);
            kivilcim = Partikul("Kivilcim", kivilcimMalzemesi, true);
        }

        private Harf HarfKur(char c, float x0, float olcek, float[] nk, int[] uc)
        {
            int vs = nk.Length / 2;
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < vs; i++)
            {
                minX = Mathf.Min(minX, nk[2 * i]);
                maxX = Mathf.Max(maxX, nk[2 * i]);
                minY = Mathf.Min(minY, nk[2 * i + 1]);
                maxY = Mathf.Max(maxY, nk[2 * i + 1]);
            }
            Vector3 merkez = new Vector3((x0 + (minX + maxX) * 0.5f) * olcek, (minY + maxY) * 0.5f * olcek, 0f);
            Vector3[] v = new Vector3[vs];
            Color[] renkler = new Color[vs];
            Vector2[] uv = new Vector2[vs];
            for (int i = 0; i < vs; i++)
            {
                Vector3 p = new Vector3((x0 + nk[2 * i]) * olcek, nk[2 * i + 1] * olcek, 0f);
                v[i] = p - merkez;
                float h = Mathf.Clamp01(nk[2 * i + 1] / GokYazisiHarfleri.BuyukHarf);
                Color r = Color.Lerp(altRenk, ustRenk, Mathf.SmoothStep(0f, 1f, h));
                r.a = 1f;
                renkler[i] = r;
                uv[i] = new Vector2(p.x, p.y) / Mathf.Max(0.01f, harfYuksekligi) * 0.8f;
            }
            Mesh m = new Mesh();
            m.name = "GokHarf_" + c;
            m.vertices = v;
            m.colors = renkler;
            m.uv = uv;
            m.triangles = uc;
            m.RecalculateBounds();

            GameObject go = new GameObject("Harf_" + c);
            go.transform.SetParent(kok, false);
            go.transform.localPosition = merkez;
            go.AddComponent<MeshFilter>().sharedMesh = m;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = harfMalzemesi;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return new Harf { t = go.transform, mr = mr, temel = merkez, ornekler = Ornekle(v, uc, 220, vs) };
        }

        /// <summary>Üçgen alanına göre dağılmış örnek noktalar (alevler harfin her yerinden eşit yoğunlukta çıksın).</summary>
        private static Vector3[] Ornekle(Vector3[] v, int[] tri, int adet, int tohum)
        {
            int tc = tri.Length / 3;
            float[] birikimli = new float[tc];
            float toplam = 0f;
            for (int i = 0; i < tc; i++)
            {
                Vector3 a = v[tri[3 * i]], b = v[tri[3 * i + 1]], c = v[tri[3 * i + 2]];
                toplam += Vector3.Cross(b - a, c - a).magnitude * 0.5f;
                birikimli[i] = toplam;
            }
            Vector3[] s = new Vector3[adet];
            System.Random r = new System.Random(1234 + tohum);
            for (int k = 0; k < adet; k++)
            {
                float hedef = (float)r.NextDouble() * toplam;
                int lo = 0, hi = tc - 1;
                while (lo < hi)
                {
                    int orta = (lo + hi) / 2;
                    if (birikimli[orta] < hedef) lo = orta + 1;
                    else hi = orta;
                }
                Vector3 a = v[tri[3 * lo]], b = v[tri[3 * lo + 1]], c = v[tri[3 * lo + 2]];
                float u = (float)r.NextDouble(), w = (float)r.NextDouble();
                if (u + w > 1f)
                {
                    u = 1f - u;
                    w = 1f - w;
                }
                s[k] = a + (b - a) * u + (c - a) * w;
            }
            return s;
        }

        private ParticleSystem Partikul(string ad, Material mat, bool kivilcimMi)
        {
            if (mat == null) return null;
            GameObject go = new GameObject(ad);
            go.transform.SetParent(transform, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = kivilcimMi ? 800 : 2000;
            main.startSpeed = 0f;
            main.startLifetime = kivilcimMi ? new ParticleSystem.MinMaxCurve(1.2f, 2.4f) : new ParticleSystem.MinMaxCurve(0.45f, 0.9f);

            ParticleSystem.EmissionModule em = ps.emission;
            em.enabled = false;
            ParticleSystem.ShapeModule sh = ps.shape;
            sh.enabled = false;

            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
            vel.y = kivilcimMi ? new ParticleSystem.MinMaxCurve(1.5f, 3.6f) : new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            if (kivilcimMi)
            {
                g.SetKeys(
                    new[] { new GradientColorKey(new Color(1f, 0.92f, 0.65f), 0f), new GradientColorKey(new Color(1f, 0.45f, 0.12f), 0.6f), new GradientColorKey(new Color(0.8f, 0.15f, 0.03f), 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.6f), new GradientAlphaKey(0f, 1f) });
            }
            else
            {
                g.SetKeys(
                    new[] { new GradientColorKey(new Color(1f, 0.95f, 0.8f), 0f), new GradientColorKey(new Color(1f, 0.55f, 0.22f), 0.45f), new GradientColorKey(new Color(0.55f, 0.1f, 0.02f), 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.75f, 0.6f), new GradientAlphaKey(0f, 1f) });
            }
            col.color = g;

            ParticleSystem.SizeOverLifetimeModule sz = ps.sizeOverLifetime;
            sz.enabled = true;
            AnimationCurve egri = kivilcimMi
                ? AnimationCurve.Linear(0f, 1f, 1f, 0.3f)
                : new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.35f));
            sz.size = new ParticleSystem.MinMaxCurve(1f, egri);

            ParticleSystem.NoiseModule nz = ps.noise;
            nz.enabled = true;
            nz.strength = kivilcimMi ? 0.9f : 0.35f;
            nz.frequency = 0.6f;
            nz.scrollSpeed = 0.6f;

            if (!kivilcimMi)
            {
                ParticleSystem.TextureSheetAnimationModule ts = ps.textureSheetAnimation;
                ts.enabled = true;
                ts.mode = ParticleSystemAnimationMode.Grid;
                ts.numTilesX = 4;
                ts.numTilesY = 4;
                ts.animation = ParticleSystemAnimationType.WholeSheet;
                ts.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 1f));
                ts.cycleCount = 1;
            }

            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (kivilcimMi)
            {
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.velocityScale = 0.05f;
                r.lengthScale = 1.4f;
            }
            else
            {
                r.renderMode = ParticleSystemRenderMode.Billboard;
            }
            return ps;
        }

        // ------------------------------------------------------------------ oynatma

        private void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam != null)
            {
                Vector3 yon = transform.position - cam.transform.position;
                yon.y = 0f;
                if (yon.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(yon.normalized, Vector3.up);
            }
            if (!oynuyor || kok == null) return;

            float dt = Time.deltaTime;
            zaman += dt;
            float bitisBaslangici = sure - 2.2f;
            int harfSayisi = Mathf.Max(1, harfler.Count);
            float nabiz = 1f + 0.16f * Mathf.Sin(zaman * 5.3f) + (Mathf.PerlinNoise(7.3f, zaman * 6f) - 0.5f) * 0.3f;

            for (int i = 0; i < harfler.Count; i++)
            {
                Harf h = harfler[i];
                float baslangic = 0.15f + i * 0.2f;
                float g = Mathf.Clamp01((zaman - baslangic) / 0.7f);
                float cikis = 1f - Mathf.Pow(1f - g, 3f);
                float tasma = Mathf.Sin(g * Mathf.PI) * 0.18f;
                float olcek = Mathf.Lerp(0.15f, 1f, cikis) + tasma;
                float yukselis = (1f - cikis) * -2.2f;
                float alfa = cikis;
                float titre = (Mathf.PerlinNoise(i * 3.1f, zaman * 2.3f) - 0.5f) * 0.12f;
                float dagilma = 0f;

                if (zaman > bitisBaslangici)
                {
                    float d = Mathf.Clamp01((zaman - bitisBaslangici - (harfSayisi - 1 - i) * 0.08f) / 1.4f);
                    float e = d * d;
                    dagilma = d;
                    yukselis += e * 3.5f;
                    alfa *= 1f - d;
                    olcek *= 1f + e * 0.6f;
                    titre += (i - harfSayisi * 0.5f) * e * 0.5f;
                }

                h.gorunurluk = alfa;
                h.t.localPosition = h.temel + new Vector3(titre, yukselis, 0f);
                h.t.localScale = Vector3.one * Mathf.Max(0.0001f, olcek);

                float kendiNabzi = nabiz * (1f + (Mathf.PerlinNoise(i * 1.7f + 3f, zaman * 4f) - 0.5f) * 0.25f);
                float p = parlaklik * kendiNabzi;
                mpb.SetColor("_BaseColor", new Color(p, p, p, alfa));
                mpb.SetVector("_BaseMap_ST", new Vector4(1f, 1f, i * 0.37f, -zaman * 0.45f));
                h.mr.SetPropertyBlock(mpb);

                // alevler ve kıvılcımlar harf yüzeyinden
                float alevOrani = alevYogunlugu * alfa * (1f + dagilma * 2.5f);
                float kivilcimOrani = cikis > 0.01f ? kivilcimYogunlugu * (alfa + dagilma * 4f) : 0f;
                h.alevBirikim += alevOrani * dt;
                h.kivilcimBirikim += kivilcimOrani * dt;
                int alevAdet = Mathf.Min(12, (int)h.alevBirikim);
                int kivAdet = Mathf.Min(8, (int)h.kivilcimBirikim);
                h.alevBirikim -= (int)h.alevBirikim;
                h.kivilcimBirikim -= (int)h.kivilcimBirikim;
                Yay(h, alev, alevAdet, false);
                Yay(h, kivilcim, kivAdet, true);
            }

            float giris = Mathf.Clamp01(zaman / 1.2f);
            float cikisI = zaman > bitisBaslangici ? 1f - Mathf.Clamp01((zaman - bitisBaslangici) / 2f) : 1f;
            if (isik != null) isik.intensity = isikSiddeti * giris * cikisI * nabiz;

            if (zaman >= sure)
            {
                oynuyor = false;
                kok.gameObject.SetActive(false);
                if (isik != null) isik.intensity = 0f;
                if (alev != null) alev.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                if (kivilcim != null) kivilcim.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private void Yay(Harf h, ParticleSystem ps, int adet, bool kivilcimMi)
        {
            if (ps == null || adet <= 0 || h.ornekler == null || h.ornekler.Length == 0) return;
            float boy = harfYuksekligi;
            for (int k = 0; k < adet; k++)
            {
                Vector3 nokta = h.t.TransformPoint(h.ornekler[Random.Range(0, h.ornekler.Length)]);
                ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams();
                ep.position = nokta;
                ep.applyShapeToPosition = false;
                if (kivilcimMi)
                {
                    ep.velocity = new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0.4f, 1.6f), Random.Range(-0.8f, 0.8f));
                    ep.startSize = Random.Range(0.03f, 0.07f) * boy;
                    ep.startLifetime = Random.Range(1.1f, 2.3f);
                }
                else
                {
                    ep.velocity = new Vector3(0f, Random.Range(0.3f, 0.9f), 0f);
                    ep.startSize = Random.Range(0.17f, 0.32f) * boy;
                    ep.startLifetime = Random.Range(0.45f, 0.85f);
                    ep.rotation = Random.Range(-14f, 14f);
                }
                ep.startColor = Color.white;
                ps.Emit(ep, 1);
            }
        }
    }
}
