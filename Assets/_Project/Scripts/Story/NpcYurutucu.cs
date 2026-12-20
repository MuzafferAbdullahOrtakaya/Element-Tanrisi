// Dosya: Assets/_Project/Scripts/Story/NpcYurutucu.cs
// Obje: Bölüm sahnesindeki yürüyen her karakter (kurulum aracı ekler).
// Karakteri verilen noktalara yürütür/koşturur; InsanAnimator hızı konumdan okuyup adım animasyonunu kendisi oynatır.
// Fizik yok: karakter düz zeminde XZ düzleminde ilerler, yükseklik hedef noktadan alınır.
using System.Collections.Generic;
using UnityEngine;

namespace GameCore
{
    public class NpcYurutucu : MonoBehaviour
    {
        [SerializeField] private float yurumeHizi = 1.5f;
        [SerializeField] private float kosmaHizi = 4.6f;
        [SerializeField] private float donusHizi = 420f;

        // Kalabalık kaçınması: döngüde dolaşan halk (KalabalikYolu) birbirinin ve oyuncunun içinden geçmesin.
        // Sahne akışındaki karakterler (Git/tek seferlik yol) kaçınmaz: işaretli noktalarına tam varırlar.
        private const float KacinmaYaricapi = 0.85f;
        private static readonly List<NpcYurutucu> hepsi = new List<NpcYurutucu>();
        private static Transform oyuncu;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void StatikleriSifirla()
        {
            hepsi.Clear();
            oyuncu = null;
        }

        private readonly List<Vector3> yol = new List<Vector3>();
        private int yolIndex;
        private bool dongu;
        private float hiz;
        private Vector3? bakisNoktasi;
        private float bekleme;
        private CharacterController controller;

        public bool Vardi => yolIndex >= yol.Count;
        public bool Hareketli => !Vardi;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
        }

        private void OnEnable()
        {
            if (!hepsi.Contains(this)) hepsi.Add(this);
        }

        private void OnDisable()
        {
            hepsi.Remove(this);
        }

        /// <summary>Yakındaki karakterlerden (ve oyuncudan) uzaklaştıran itme; yalnız döngüde dolaşan halk kullanır.</summary>
        private Vector3 KacinmaItmesi(Vector3 pos)
        {
            Vector3 itme = Vector3.zero;
            for (int i = 0; i < hepsi.Count; i++)
            {
                NpcYurutucu o = hepsi[i];
                if (o == null || o == this) continue;
                itme += Itme(pos, o.transform.position);
            }
            if (oyuncu == null)
            {
                GameObject go = GameObject.FindGameObjectWithTag("Player");
                if (go != null) oyuncu = go.transform;
            }
            if (oyuncu != null) itme += Itme(pos, oyuncu.position);
            return itme;
        }

        private static Vector3 Itme(Vector3 pos, Vector3 diger)
        {
            Vector3 d = pos - diger;
            d.y = 0f;
            float m = d.magnitude;
            if (m >= KacinmaYaricapi || Mathf.Abs(pos.y - diger.y) > 1.5f) return Vector3.zero;
            if (m < 0.001f) return Vector3.right * KacinmaYaricapi;
            return d / m * (KacinmaYaricapi - m);
        }

        /// <summary>Tek noktaya yürür (kos: koşar).</summary>
        public void Git(Vector3 nokta, bool kos = false)
        {
            yol.Clear();
            yol.Add(nokta);
            yolIndex = 0;
            dongu = false;
            hiz = kos ? kosmaHizi : yurumeHizi;
            bakisNoktasi = null;
        }

        /// <summary>Noktalar arasında gidip gelir (dongu) ya da yolu bir kez yürür.</summary>
        public void Dolas(Vector3[] noktalar, bool kos, bool tekrar = true, float baslangicBekleme = 0f)
        {
            yol.Clear();
            yol.AddRange(noktalar);
            yolIndex = 0;
            dongu = tekrar;
            hiz = kos ? kosmaHizi : yurumeHizi;
            bekleme = baslangicBekleme;
            bakisNoktasi = null;
        }

        public void HizAyarla(float yeniHiz)
        {
            hiz = yeniHiz;
        }

        public void Dur()
        {
            yol.Clear();
            yolIndex = 0;
        }

        /// <summary>Yerinde verilen noktaya döner.</summary>
        public void Don(Vector3 nokta)
        {
            bakisNoktasi = nokta;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (bekleme > 0f)
            {
                bekleme -= dt;
                return;
            }

            if (yolIndex < yol.Count)
            {
                Vector3 hedef = yol[yolIndex];
                Vector3 pos = transform.position;
                Vector3 fark = hedef - pos;
                fark.y = 0f;
                float mesafe = fark.magnitude;
                if (mesafe < 0.08f)
                {
                    yolIndex++;
                    if (yolIndex >= yol.Count && dongu && yol.Count > 1)
                    {
                        yolIndex = 0;
                        bekleme = Random.Range(0.3f, 1.6f);
                    }
                    return;
                }

                Vector3 yon = fark / mesafe;
                float hizCarpani = 1f;
                if (dongu)
                {
                    Vector3 itme = KacinmaItmesi(pos);
                    if (itme.sqrMagnitude > 0.0001f)
                    {
                        Vector3 yan = new Vector3(yon.z, 0f, -yon.x);              // sağ
                        float yanItme = Vector3.Dot(itme, yan);
                        float geriItme = Vector3.Dot(itme, yon);
                        // karşıdan gelene çarpacaksa hep aynı yana (sağa) kayar; öndekine yetişince yavaşlar
                        if (Mathf.Abs(yanItme) < 0.05f && geriItme < 0f) yanItme = 0.25f;
                        yon = (yon + yan * yanItme * 3.2f).normalized;
                        if (geriItme < 0f) hizCarpani = Mathf.Clamp(1f + geriItme * 2.2f, 0.3f, 1f);
                    }
                }
                float adim = Mathf.Min(mesafe, hiz * hizCarpani * dt);
                Vector3 yeni = pos + yon * adim;
                yeni.y = Mathf.MoveTowards(pos.y, hedef.y, 2f * dt);
                if (controller != null && controller.enabled)
                {
                    controller.enabled = false;
                    transform.position = yeni;
                    controller.enabled = true;
                }
                else
                {
                    transform.position = yeni;
                }
                Quaternion istenen = Quaternion.LookRotation(yon, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, istenen, donusHizi * dt);
                return;
            }

            if (bakisNoktasi.HasValue)
            {
                Vector3 yon = bakisNoktasi.Value - transform.position;
                yon.y = 0f;
                if (yon.sqrMagnitude > 0.0004f)
                {
                    Quaternion istenen = Quaternion.LookRotation(yon.normalized, Vector3.up);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, istenen, donusHizi * 0.6f * dt);
                }
            }
        }
    }
}
