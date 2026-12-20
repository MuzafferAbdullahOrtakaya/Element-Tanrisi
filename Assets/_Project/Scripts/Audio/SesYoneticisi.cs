// Dosya: Assets/_Project/Scripts/Audio/SesYoneticisi.cs
// Obje: Bölüm sahnesindeki "_Ses" objesi (kurulum aracı ekler ve sesleri bağlar).
// Ortam sesi (iki kanal arası yumuşak geçiş), müzik, efektler; karakter adımları ve dövüş seslerini kendisi dinler.
// Seslerin hepsi Blender/sesler.py ile kodla üretildi (lisans sorunu yok).
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GameCore
{
    public class SesYoneticisi : MonoBehaviour
    {
        public static SesYoneticisi Instance { get; private set; }

        [System.Serializable]
        public class Ses
        {
            public string ad;
            public AudioClip[] klipler;
            [Range(0f, 1f)] public float ses = 0.8f;
            public float perdeOynama = 0.08f;
        }

        [SerializeField] private Ses[] efektler = new Ses[0];
        [SerializeField] private AudioClip[] ortamlar = new AudioClip[0];
        [SerializeField] private AudioClip[] muzikler = new AudioClip[0];
        [SerializeField] private float adimSesi = 0.35f;

        private AudioSource ortamA, ortamB, muzik;
        private bool ortamAKullaniliyor = true;
        private readonly Dictionary<string, Ses> sozluk = new Dictionary<string, Ses>();
        private readonly List<AudioSource> havuz = new List<AudioSource>();
        private readonly HashSet<InsanAnimator> dinlenenler = new HashSet<InsanAnimator>();
        private readonly HashSet<Health> dinlenenCanlar = new HashSet<Health>();
        private Coroutine ortamGecis, muzikGecis;
        private Transform dinleyici;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            Instance = this;
            foreach (Ses s in efektler)
            {
                if (s != null && !string.IsNullOrEmpty(s.ad)) sozluk[s.ad] = s;
            }
            ortamA = Kanal("OrtamA", true);
            ortamB = Kanal("OrtamB", true);
            muzik = Kanal("Muzik", true);
            for (int i = 0; i < 16; i++) havuz.Add(Kanal("Efekt" + i, false));
        }

        private void Start()
        {
            KarakterleriDinle();
        }

        private AudioSource Kanal(string ad, bool dongu)
        {
            GameObject go = new GameObject(ad);
            go.transform.SetParent(transform, false);
            AudioSource a = go.AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.loop = dongu;
            a.spatialBlend = 0f;
            a.volume = 0f;
            a.dopplerLevel = 0f;
            return a;
        }

        /// <summary>Sahnedeki bütün insan karakterlerin adım ve dövüş olaylarını dinlemeye başlar (yeni eklenenler için tekrar çağrılabilir).</summary>
        public void KarakterleriDinle()
        {
            foreach (InsanAnimator a in SahnedekiHepsi<InsanAnimator>())
            {
                if (a == null || dinlenenler.Contains(a)) continue;
                dinlenenler.Add(a);
                InsanAnimator kopya = a;
                a.Adim += ayak => Adim(kopya);
            }
            foreach (Health h in SahnedekiHepsi<Health>())
            {
                if (h == null || dinlenenCanlar.Contains(h)) continue;
                dinlenenCanlar.Add(h);
                Health kopya = h;
                h.Damaged += info => Cal("vurus", kopya.transform.position + Vector3.up, 0.9f);
                h.Died += () => Cal("dusus", kopya.transform.position, 0.9f);
            }
            foreach (PlayerMeleeAttack p in SahnedekiHepsi<PlayerMeleeAttack>())
            {
                PlayerMeleeAttack kopya = p;
                p.Swung += (i, d) => Cal("savurma", kopya.transform.position + Vector3.up, 0.7f);
            }
        }

        /// <summary>Sahnedeki (kapalılar dahil) bütün bileşenler; prefab varlıkları hariç.</summary>
        public static List<T> SahnedekiHepsi<T>() where T : Component
        {
            List<T> liste = new List<T>();
            foreach (T c in Resources.FindObjectsOfTypeAll<T>())
            {
                if (c != null && c.gameObject.scene.IsValid()) liste.Add(c);
            }
            return liste;
        }

        private void Adim(InsanAnimator a)
        {
            if (a == null || !a.isActiveAndEnabled) return;
            bool oyuncu = a.CompareTag("Player");
            float uzaklik = 0f;
            if (!oyuncu && Camera.main != null)
            {
                Vector3 odak = PlayerMotor.Current != null ? PlayerMotor.Current.transform.position : Camera.main.transform.position;
                uzaklik = Vector3.Distance(odak, a.transform.position);
                if (uzaklik > 16f) return;
            }
            float carpan = oyuncu ? 1f : Mathf.Lerp(0.55f, 0.1f, uzaklik / 16f);
            Cal("adim", a.transform.position, adimSesi * carpan * Mathf.Lerp(0.8f, 1.25f, Mathf.Clamp01(a.Speed / 5f)));
        }

        /// <summary>Adı verilen efekti çalar. konum: hafif sağ-sol için (ses çoğunlukla 2B).</summary>
        public void Cal(string ad, Vector3? konum = null, float carpan = 1f)
        {
            if (!sozluk.TryGetValue(ad, out Ses s) || s.klipler == null || s.klipler.Length == 0) return;
            AudioClip klip = s.klipler[Random.Range(0, s.klipler.Length)];
            if (klip == null) return;
            AudioSource a = BosKanal();
            if (a == null) return;
            a.clip = klip;
            a.volume = Mathf.Clamp01(s.ses * carpan);
            a.pitch = 1f + Random.Range(-s.perdeOynama, s.perdeOynama);
            a.panStereo = 0f;
            Camera cam = Camera.main;
            if (konum.HasValue && cam != null)
            {
                Vector3 yerel = cam.transform.InverseTransformPoint(konum.Value);
                a.panStereo = Mathf.Clamp(yerel.x / 12f, -0.6f, 0.6f);
            }
            a.Play();
        }

        private AudioSource BosKanal()
        {
            AudioSource enEski = null;
            foreach (AudioSource a in havuz)
            {
                if (!a.isPlaying) return a;
                if (enEski == null || a.time > enEski.time) enEski = a;
            }
            return enEski;
        }

        /// <summary>Ortam sesini değiştirir (ad: klip adı, null: sustur).</summary>
        public void Ortam(string ad, float ses = 0.6f, float sure = 2f)
        {
            AudioClip klip = Bul(ortamlar, ad);
            if (ortamGecis != null) StopCoroutine(ortamGecis);
            ortamGecis = StartCoroutine(OrtamGecisi(klip, ses, sure));
        }

        private IEnumerator OrtamGecisi(AudioClip klip, float hedefSes, float sure)
        {
            AudioSource eski = ortamAKullaniliyor ? ortamA : ortamB;
            AudioSource yeni = ortamAKullaniliyor ? ortamB : ortamA;
            if (klip != null && eski.clip == klip && eski.isPlaying)
            {
                yeni = eski;
                eski = null;
            }
            else
            {
                ortamAKullaniliyor = !ortamAKullaniliyor;
                yeni.clip = klip;
                yeni.volume = 0f;
                if (klip != null)
                {
                    yeni.time = Random.Range(0f, Mathf.Max(0f, klip.length - 1f));
                    yeni.Play();
                }
            }
            float bas = yeni.volume;
            float eskiBas = eski != null ? eski.volume : 0f;
            float t = 0f;
            while (t < sure)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / Mathf.Max(0.01f, sure));
                if (klip != null) yeni.volume = Mathf.Lerp(bas, hedefSes, k);
                if (eski != null) eski.volume = Mathf.Lerp(eskiBas, 0f, k);
                yield return null;
            }
            if (eski != null)
            {
                eski.volume = 0f;
                eski.Stop();
            }
            if (klip == null)
            {
                yeni.volume = 0f;
                yeni.Stop();
            }
        }

        public void Muzik(string ad, float ses = 0.5f, float sure = 3f)
        {
            AudioClip klip = Bul(muzikler, ad);
            if (muzikGecis != null) StopCoroutine(muzikGecis);
            muzikGecis = StartCoroutine(MuzikGecisi(klip, ses, sure));
        }

        private IEnumerator MuzikGecisi(AudioClip klip, float hedef, float sure)
        {
            float bas = muzik.volume;
            float t = 0f;
            if (muzik.isPlaying && muzik.clip != klip)
            {
                while (t < sure * 0.5f)
                {
                    t += Time.unscaledDeltaTime;
                    muzik.volume = Mathf.Lerp(bas, 0f, t / (sure * 0.5f));
                    yield return null;
                }
                muzik.Stop();
                bas = 0f;
                t = 0f;
            }
            if (klip == null) yield break;
            if (muzik.clip != klip || !muzik.isPlaying)
            {
                muzik.clip = klip;
                muzik.Play();
            }
            while (t < sure)
            {
                t += Time.unscaledDeltaTime;
                muzik.volume = Mathf.Lerp(bas, hedef, t / sure);
                yield return null;
            }
            muzik.volume = hedef;
        }

        private static AudioClip Bul(AudioClip[] liste, string ad)
        {
            if (string.IsNullOrEmpty(ad)) return null;
            foreach (AudioClip c in liste)
            {
                if (c != null && c.name == ad) return c;
            }
            return null;
        }
    }
}
