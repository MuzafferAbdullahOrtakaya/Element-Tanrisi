// Dosya: Assets/_Project/Scripts/Story/Bolum1Yonetici.cs
// Obje: Bolum1_SuSatiyorum sahnesindeki "_Bolum1" objesi (Oyun > Test Sahnesini Kur ekler ve bağlar).
// Bölüm 1 "Su Satıyorum"un bütün akışı: anlatım kartları, senaryodaki birebir diyaloglar, görevler,
// ara sahneler (kamera, poz, yürüyüş), ışık geçişleri, yangın ve gökyüzündeki "LYKIAY" yazısı.
// Sahnedeki objeleri adlarıyla bulur: _Bolum1Sahne/_Noktalar, _Karakterler, _Gunduz, _Gece, _Yangin, _Efektler.
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameCore
{
    public class Bolum1Yonetici : MonoBehaviour
    {
        public const string TestAnahtari = "Bolum1_Test";
        public const string SahneAnahtari = "Bolum1_Sahne";
        public const string KokAdi = "_Bolum1Sahne";

        /// <summary>Test aracı dinler: her önemli anda adıyla çağrılır (görüntü alınır).</summary>
        public static event Action<string> KontrolNoktasi;
        public static bool TestModu { get; private set; }
        public static string Durum { get; private set; } = "";
        public static bool Bitti { get; private set; }

        // Alan yeniden yükleme (domain reload) kapalıyken önceki Play'den kalan durum temizlensin.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void StatikleriSifirla()
        {
            Bitti = false;
            Durum = "";
            TestModu = false;
        }

        [SerializeField] private Atmosfer atmosfer;
        [SerializeField] private GokYazisi gokYazisi;
        [SerializeField] private Camera sinemaKamerasi;
        [Tooltip("0 giriş, 1 ev akşam, 2 pazar, 3 kılıç, 4 yangın sokağı, 5 yanan ev içi, 6 final")]
        [SerializeField] private int baslangicSahnesi;

        private Transform kok;
        private GameObject oyuncu;
        private PlayerMotor motor;
        private CharacterController cc;
        private InsanAnimator lykiay;
        private PlayerMeleeAttack yumruk;
        private IsometricCameraFollow kamera;
        private Camera anaKamera;
        private GameManager gm;
        private SesYoneticisi ses;
        private int etkilesimKatmani;
        private Transform kameraOdak;

        // arayüz
        private CanvasGroup siyahGrup, baslikGrup, anlatimGrup, hedefGrup;
        private RectTransform seritUst, seritAlt;
        private TMP_Text baslikYazi, altBaslikYazi, anlatimYazi, hedefYazi;
        private Image anlatimArka;
        private float seritHedef;
        private float seritSimdi;

        private readonly Dictionary<string, InsanPoz> temelPoz = new Dictionary<string, InsanPoz>();

        private class Satir
        {
            public string kim, metin, karakter;
            public InsanPoz poz = InsanPoz.Konusma;
            public Action basla;
        }

        // ================================================================== başlangıç

        private IEnumerator Start()
        {
            yield return null;
            Hazirla();
            TestModu = PlayerPrefs.GetInt(TestAnahtari, 0) == 1;
            int bas = TestModu ? PlayerPrefs.GetInt(SahneAnahtari, 0) : baslangicSahnesi;
            DialogueManager.OtomatikIlerle = TestModu;
            Bitti = false;
            yield return Akis(Mathf.Clamp(bas, 0, 6));
        }

        private void OnDestroy()
        {
            DialogueManager.OtomatikIlerle = false;
        }

        private void Hazirla()
        {
            GameObject kokGo = GameObject.Find(KokAdi);
            kok = kokGo != null ? kokGo.transform : transform;
            oyuncu = GameObject.FindGameObjectWithTag("Player");
            if (oyuncu != null)
            {
                motor = oyuncu.GetComponent<PlayerMotor>();
                cc = oyuncu.GetComponent<CharacterController>();
                lykiay = oyuncu.GetComponent<InsanAnimator>();
                yumruk = oyuncu.GetComponent<PlayerMeleeAttack>();
            }
            anaKamera = Camera.main;
            kamera = anaKamera != null ? anaKamera.GetComponent<IsometricCameraFollow>() : null;
            if (sinemaKamerasi != null) sinemaKamerasi.enabled = false;
            gm = GameManager.Instance;
            ses = SesYoneticisi.Instance;
            etkilesimKatmani = LayerMask.NameToLayer("Interactable");
            if (etkilesimKatmani < 0) etkilesimKatmani = 0;
            kameraOdak = new GameObject("KameraOdak").transform;
            ArayuzKur();
        }

        private IEnumerator Akis(int bas)
        {
            Func<IEnumerator>[] sahneler = { Sahne0_Giris, Sahne1_Ev, Sahne2_Pazar, Sahne3_Kilic, Sahne4_Yangin, Sahne5_YananEv, Sahne6_Final };
            for (int i = bas; i < sahneler.Length; i++)
            {
                yield return sahneler[i]();
            }
            yield return SonKarti();
            Bitti = true;
            Kontrol("bitti");
        }

        // ================================================================== sahne 0: giriş

        private IEnumerator Sahne0_Giris()
        {
            Durum0();
            siyahGrup.alpha = 1f;
            Ortam("ortam_gece_ic", 0.25f, 1f);
            yield return Bekle(0.8f);
            yield return Baslik("BÖLÜM 1", "Su Satıyorum", 4.2f);
            yield return Anlat("Herkesin ailesi çocuklarını düşünürken, bizim ailemin sadece maddi olarak beni kullanması zoruma gidiyor.", true);
            yield return Anlat("16 yaşında ve maddi durumumuz iyi olmasına rağmen her gün belirli bir saatte bana verilen malzemeleri gidip satmam gerekiyor. Satmasam da dayak yiyorum.", true);
            yield return Anlat("Bir gün yine çıktım satmaya, hiç müşteri bulamadım, iyi bir gün değildi. Eve geldiğimde annem ve babam beni bekliyorlardı:", true);
        }

        private void Durum0()
        {
            Goster("Baba", "Anne");
            Grup("_Gunduz", false);
            Grup("_Gece", false);
            Grup("_Yangin", false);
            Grup("_EvIsiklari", true);
        }

        // ================================================================== sahne 1: ev (akşam, gece, sabah)

        private IEnumerator Sahne1_Ev()
        {
            Durum0();
            Atmosfer("EvAksam", 0f);
            Ortam("ortam_gece_ic", 0.35f, 1.5f);
            Muzik(null);
            lykiay.SetSilahli(false);
            lykiay.SetPoz(InsanPoz.Yok);
            Yerlestir("Baba", "Baba_Masa", InsanPoz.Yok);
            Yerlestir("Anne", "Anne_Masa", InsanPoz.Oturan);
            OyuncuIsinla("Ev_Giris");
            KameraOyuncu(0.85f, true);
            yield return Ac(1.6f);

            // Lykiay eve girer
            yield return Ulas("Ev_MasaOnu", 1.1f, "Annenle babanın yanına git");
            Hedef(null);
            yield return OyuncuDon(P("Baba_Masa"));
            A("Baba").Bak(oyuncu.transform);
            A("Anne").Bak(oyuncu.transform);
            KameraArasi(oyuncu.transform.position, P("Baba_Masa"), 0.56f);
            Serit(true);
            Kontrol("01_ev_aksam");
            yield return Konus(
                S("Babam", "Sonunda geldin, ne kadar sattın, elinde kaç altın var?", "Baba"),
                S("Lykiay", "Çok satamadım baba, bugün hiç müşteri yoktu.", "Lykiay", InsanPoz.Uzgun),
                S("Annem", "Beceriksiz bir su satmayı bile beceremiyorsun.", "Anne", InsanPoz.Isaret),
                S("Babam", "Bir işi de becer, hayırsız evlat. Bugün sana yemek yok, çık odana, gözüm görmesin seni.", "Baba", InsanPoz.Bagiran,
                  () => { Kamera()?.AddShake(0.25f); Efekt("masa_vurus", P("Baba_Masa")); }));
            Kontrol("02_ev_azar");
            lykiay.SetPoz(InsanPoz.Uzgun);
            yield return Anlat("İlk defa dayak yememiştim, şimdi diyeceksiniz, sürekli bunu yaşamak insanı üzmez mi? Ama ben alışmıştım, eskisi kadar üzülmüyorum..", false);
            lykiay.SetPoz(InsanPoz.Yok);
            Serit(false);
            KameraOyuncu(0.85f, false);

            // odasına gider
            yield return Ulas("Ev_OdaKapisi", 0.9f, "Odana git");
            Hedef(null);
            yield return Karart(1.0f);
            Atmosfer("EvGece", 0f);
            Grup("_EvIsiklari/Masa_Isik", true);
            OyuncuIsinla("Oda_Dinle");
            lykiay.SetPoz(InsanPoz.Yok);
            lykiay.BakNoktaya(P("Baba_Masa") + Vector3.up * 1.5f);
            Yerlestir("Baba", "Baba_Konusma", InsanPoz.Oturan);
            Yerlestir("Anne", "Anne_Masa", InsanPoz.Oturan);
            A("Baba").Bak(K("Anne").transform);
            A("Anne").Bak(K("Baba").transform);
            KameraArasi(oyuncu.transform.position, P("Baba_Konusma"), 0.58f);
            yield return Ac(1.2f);
            Serit(true);
            yield return Anlat("Odamdan çıktıktan bir, iki saat sonra, annem ve babamın şu konuşmasına şahit oldum:", false);
            Kontrol("03_ev_kulak_misafiri");
            yield return Konus(
                S("Babam", "Bugün gittiğim yerde iyi altın teklif ettiler.", "Baba", InsanPoz.Oturan),
                S("Annem", "Çok güzel, senin adına sevindim, ama bu çocuğu ne yapacağız?", "Anne", InsanPoz.Oturan),
                S("Babam", "Aynı şekilde çalışacak o veleti okula falan vermem ben.", "Baba", InsanPoz.Oturan),
                S("Annem", "Okula ver demedim zaten. Artık buna yemek yapmaktan sıkıldım, bizim çocuğumuz değil zaten, şu yaşına kadar bize yardımcı oldu. Bir çaresine bakalım artık.", "Anne", InsanPoz.Oturan),
                S("Babam", "Halledeceğim ben.", "Baba", InsanPoz.Oturan));
            lykiay.SetPoz(InsanPoz.Korkmus);
            yield return Anlat("Duyduklarıma inanamıyordum. Bu yaşıma kadar beni kullanmışlardı, işlerini görünce de hemen atmak istiyorlardı.", false);
            yield return Karart(1.2f);

            // gece: uyuyamaz
            Grup("_EvIsiklari/Masa_Isik", false);
            K("Baba").SetActive(false);
            K("Anne").SetActive(false);
            lykiay.BakNoktaya(null);
            OyuncuIsinla("Oda_Yatak");
            OyuncuSabitle(true);
            lykiay.SetPoz(InsanPoz.Yatan);
            KameraNokta(P("Oda_Yatak"), 0.7f, true);
            Muzik("muzik_huzun", 0.3f, 4f);
            yield return Ac(1.6f);
            Kontrol("04_ev_gece");
            yield return Anlat("Geceleyin uyuyamadım, burada kalmam ayrı, evden kaçıp sokakta yaşamak ayrı sıkıntıydı.", false);
            yield return Anlat("Hayır o da değil, benim annem ve babam bunlar değilse gerçek annem ve babam nerde, beni neden bıraktılar, acaba şu an ne yapıyorlar?", false);
            lykiay.SetPoz(InsanPoz.Uyuyan);
            yield return Anlat("Derken uyuya kaldım.", false);
            Muzik(null, 0f, 2f);
            yield return Karart(1.6f);

            // sabah: baba uyandırır
            Atmosfer("EvSabah", 0f);
            Ortam("ortam_sabah", 0.35f, 2f);
            Goster("Baba");
            Yerlestir("Baba", "Ev_OdaKapisi", InsanPoz.Yok);
            yield return Ac(1.4f);
            Kontrol("05_ev_sabah");
            Yurut("Baba", "Baba_Yatak", false);
            yield return YurumeBekle("Baba", 4f);
            A("Baba").Bak(oyuncu.transform);
            yield return Konus(
                S("Babam", "Sen hala yatıyor musun? Uyuyan güzel, kalk! Daha çok işin var.", "Baba", InsanPoz.Bagiran,
                  () => Kamera()?.AddShake(0.15f)));
            Yurut("Baba", "Ev_OdaKapisi", false);
            lykiay.SetPoz(InsanPoz.Yok);
            OyuncuSabitle(false);
            OyuncuIsinla("Oda_Kalk");
            lykiay.Hareket(InsanHareketi.Kalkis, 1.1f);
            yield return Bekle(1.2f);
            K("Baba").SetActive(false);
            KameraOyuncu(0.85f, false);
            yield return Anlat("Babam derhal odadan çıktı, bende hazırlanıp tekrar satış yapmaya başladım.", false);

            // testileri al ve çık
            yield return Etkiles("Ev_Testiler", "Testileri al", "Su testilerini al");
            Efekt("testi_al", oyuncu.transform.position);
            Grup("_Setler/Ev/Testiler_Dolu", false);
            OmuzTestisi(true);
            lykiay.SetPoz(InsanPoz.TestiTasiyan);
            yield return Ulas("Ev_Cikis", 1.0f, "Pazara git");
            Hedef(null);
            yield return Karart(1.0f);
        }

        // ================================================================== sahne 2: pazar (gündüz)

        private IEnumerator Sahne2_Pazar()
        {
            Goster("Anka", "Alexander", "Cete_1", "Cete_2", "Musteri_1", "Musteri_2", "Musteri_3");
            Grup("_Gunduz", true);
            Grup("_Gece", false);
            Grup("_Yangin", false);
            Grup("_EvIsiklari", false);
            Atmosfer("Gunduz", 0f);
            Ortam("ortam_pazar", 0.55f, 2f);
            Muzik(null);
            lykiay.SetSilahli(false);
            OmuzTestisi(true);
            lykiay.SetPoz(InsanPoz.TestiTasiyan);
            OyuncuIsinla("Pazar_Giris");
            KameraOyuncu(1f, true);
            Yerlestir("Anka", "Anka_Bekle", InsanPoz.Yok);
            K("Anka").SetActive(false);
            Yerlestir("Alexander", "Alexander_Bekle", InsanPoz.Yok);
            Yerlestir("Cete_1", "Cete1_Bekle", InsanPoz.Yok);
            Yerlestir("Cete_2", "Cete2_Bekle", InsanPoz.Yok);
            K("Alexander").SetActive(false);
            for (int i = 1; i <= 3; i++) Yerlestir("Musteri_" + i, "Musteri_" + i, InsanPoz.Yok);
            KalabalikBaslat("_Gunduz");
            yield return Ac(1.4f);
            Kontrol("06_pazar");

            // su satışı
            for (int i = 1; i <= 3; i++)
            {
                string musteri = "Musteri_" + i;
                yield return Etkiles(musteri, "Su sat", "Su sat (" + (i - 1) + "/3)", 1.0f, K(musteri).transform);
                A(musteri).Bak(oyuncu.transform);
                yield return OyuncuDon(K(musteri).transform.position);
                lykiay.SetPoz(InsanPoz.Konusma);
                A(musteri).SetPoz(InsanPoz.Konusma);
                Efekt("para", K(musteri).transform.position);
                if (i == 1) Kontrol("07_su_satisi");
                yield return Bekle(1.2f);
                lykiay.SetPoz(InsanPoz.TestiTasiyan);
                A(musteri).SetPoz(InsanPoz.Yok);
                A(musteri).Bak(null);
                Yurut(musteri, "Musteri_Gidis_" + i, false);
            }
            Hedef(null);

            // dalga geçen öğrencilerle kavga
            yield return Anlat("Satış yaparken sokakta kavga etmeyi de öğrenmiştim, bana bulaşan ve dalga geçen okul öğrencileriyle kavga ediyordum. Başlarda çok dayak yemiştim, ama artık dayak yiyen onlardı.", false);
            OmuzTestisi(false);
            lykiay.SetPoz(InsanPoz.Yok);
            Yerlestir("Cete_1", "Cete1_Bekle", InsanPoz.Yok);
            Yerlestir("Cete_2", "Cete2_Bekle", InsanPoz.Yok);
            yield return Kavga();
            Hedef(null);
            yield return Anlat("Çocukların aileleri babamı tanıyordu ve ne zaman bunlarla kavga etsem beni babama şikayet ediyorlardı. Eh! Bu durumda benim için iyi bitmiyordu tabiki.", false);

            // Alexander gelir
            CanlariTazele();
            K("Alexander").SetActive(true);
            Yerlestir("Alexander", "Alexander_Bekle", InsanPoz.Yok);
            Yerlestir("Cete_1", "Cete1_Bekle", InsanPoz.Yok);
            Yerlestir("Cete_2", "Cete2_Bekle", InsanPoz.Yok);
            OyuncuIsinla("Lykiay_Karsilasma");
            KameraArasi(P("Lykiay_Karsilasma"), P("Alexander_Dur"), 0.66f);
            yield return Anlat("Okul bitmişti ve benle uğraşıp dalga geçen, sürekli kavga ettiğim grup bana doğru geliyordu. Bu çocukların lideri okulun en popüler ve zengin çocuğuydu.", false);
            Serit(true);
            Yurut("Alexander", "Alexander_Dur", false);
            Yurut("Cete_1", "Cete1_Dur", false);
            Yurut("Cete_2", "Cete2_Dur", false);
            yield return YurumeBekle("Alexander", 8f);
            yield return OyuncuDon(K("Alexander").transform.position);
            foreach (string c in new[] { "Alexander", "Cete_1", "Cete_2" }) A(c).Bak(oyuncu.transform);
            Kontrol("09_alexander");
            yield return Konus(
                S("Alexander", "Hahaha, bizim sulukta iş başında HAHAHA!", "Alexander", InsanPoz.Isaret,
                  () => { A("Cete_1").SetPoz(InsanPoz.Konusma); A("Cete_2").SetPoz(InsanPoz.Konusma); Efekt("kahkaha", K("Alexander").transform.position); }),
                S("Lykiay", "Suluktan dayak yemeyi özledin galiba, teneke kafa.", "Lykiay"));
            A("Cete_1").SetPoz(InsanPoz.Yok);
            A("Cete_2").SetPoz(InsanPoz.Yok);
            // Alexander sinirlenir, saldıracakken Anka seslenir
            A("Alexander").SetPoz(InsanPoz.Yok);
            A("Alexander").DovusModu(4f);
            lykiay.DovusModu(4f);
            Yurut("Alexander", "Alexander_Saldiri", false);
            yield return Bekle(0.8f);
            K("Anka").SetActive(true);
            Yerlestir("Anka", "Anka_Gelis", InsanPoz.Yok);
            yield return Konus(S("Anka", "Alexander, git başkalarıyla uğraş!", "Anka", InsanPoz.Isaret));
            foreach (string c in new[] { "Alexander", "Cete_1", "Cete_2" }) A(c).Bak(K("Anka").transform);
            Yurut("Anka", "Anka_Dur", false);
            Kontrol("10_anka_gelir");
            yield return Anlat("Bu okulun en popüler ve güzel kızı olan Anka, ne yalan söyleyim, Anka'dan hoşlanıyordum, ama hangi kız su satan bir fakire bakar ki.", false);
            foreach (string c in new[] { "Alexander", "Cete_1", "Cete_2" })
            {
                A(c).Bak(null);
                Yurut(c, c + "_Kacis", false);
            }
            yield return YurumeBekle("Anka", 6f);
            A("Anka").Bak(oyuncu.transform);
            lykiay.Bak(K("Anka").transform);
            yield return OyuncuDon(K("Anka").transform.position);
            KameraArasi(oyuncu.transform.position, K("Anka").transform.position, 0.52f);
            Muzik("muzik_anka", 0.32f, 3f);
            Kontrol("11_anka_konusma");
            yield return Konus(
                S("Anka", "Sen Alexander'a bakma, kendini havalı zannediyor.", "Anka"),
                S("Lykiay", "Evet, öyle zannediyor, ama ben alıştım, normal geliyor.", "Lykiay"),
                S("Anka", "O zaman sıkıntı yok, neyse ben seni bölmeyeyim, kolay gelsin.", "Anka"),
                S("Lykiay", "Teşekkür ederim.", "Lykiay"));
            Yurut("Anka", "Anka_Gidis", false);
            foreach (string c in new[] { "Alexander", "Cete_1", "Cete_2" }) K(c).SetActive(false);
            yield return Bekle(2.5f);
            lykiay.Bak(null);
            Serit(false);
            yield return Anlat("Bugünkü satışımı yapmış, eve gelmiştim. Babam yaptığım satıştan memnun kalmıştı, ama duyduklarım yüzünden evi her türlü terk edecektim.", false);
            Muzik(null, 0f, 2f);
            yield return Karart(1.2f);
            K("Anka").SetActive(false);
        }

        private IEnumerator Kavga()
        {
            string[] ogrenciler = { "Cete_1", "Cete_2" };
            Yurut("Cete_1", "Cete1_Kavga", false);
            Yurut("Cete_2", "Cete2_Kavga", false);
            yield return YurumeBekle("Cete_1", 6f);
            foreach (string c in ogrenciler) A(c).Bak(oyuncu.transform);
            Efekt("kahkaha", K("Cete_1").transform.position);
            yield return Bekle(0.6f);
            foreach (string c in ogrenciler)
            {
                Health h = K(c).GetComponent<Health>();
                if (h != null) h.ResetHealth();
                A(c).Dirilt();
                A(c).Bak(null);
                NpcYurutucu y = K(c).GetComponent<NpcYurutucu>();
                if (y != null) y.Dur();
                SimpleEnemy e = K(c).GetComponent<SimpleEnemy>();
                CharacterController ec = K(c).GetComponent<CharacterController>();
                if (ec != null) ec.enabled = true;
                if (e != null) e.enabled = true;
            }
            Hedef("Dalga geçen öğrencileri yere ser");
            Kontrol("08_kavga_basliyor");
            Durum_Oyna();
            float sure = 0f;
            bool goruntu = false;
            while (true)
            {
                int ayakta = 0;
                foreach (string c in ogrenciler)
                {
                    Health h = K(c).GetComponent<Health>();
                    if (h != null && !h.IsDead) ayakta++;
                }
                if (ayakta == 0) break;
                sure += Time.deltaTime;
                if (TestModu)
                {
                    yield return TestVurusu(ogrenciler);
                    if (!goruntu)
                    {
                        goruntu = true;
                        Kontrol("08b_kavga");
                    }
                    continue;
                }
                // oyuncu düşerse sahne kendini yeniden yükler (PlayerDeathHandler); burada yalnızca beklenir
                yield return null;
            }
            Durum_AraSahne();
            Hedef(null);
            yield return Bekle(1.4f);
            Kontrol("08c_kavga_bitti");
            foreach (string c in ogrenciler)
            {
                SimpleEnemy e = K(c).GetComponent<SimpleEnemy>();
                if (e != null) e.enabled = false;
                Health h = K(c).GetComponent<Health>();
                if (h != null) h.ResetHealth();
                A(c).Dirilt();
                A(c).Hareket(InsanHareketi.Kalkis, 1f);
            }
            yield return Bekle(1.1f);
            foreach (string c in ogrenciler) Yurut(c, c.Replace("_", "") + "_Bekle", true);
            yield return Bekle(2.5f);
        }

        private IEnumerator TestVurusu(string[] hedefler)
        {
            foreach (string c in hedefler)
            {
                Health h = K(c).GetComponent<Health>();
                if (h == null || h.IsDead) continue;
                Vector3 hp = K(c).transform.position;
                Vector3 yon = oyuncu.transform.position - hp;
                yon.y = 0f;
                if (yon.sqrMagnitude < 0.01f) yon = Vector3.back;
                motor.Teleport(hp + yon.normalized * 1.0f, Quaternion.LookRotation(-yon.normalized).eulerAngles.y);
                for (int i = 0; i < 3 && !h.IsDead; i++)
                {
                    lykiay.Vurus(i);
                    Efekt("savurma", oyuncu.transform.position);
                    yield return Bekle(0.18f);
                    h.TakeDamage(new DamageInfo { amount = 18f, element = ElementType.None, sourcePosition = oyuncu.transform.position, source = oyuncu });
                    yield return Bekle(0.3f);
                }
                yield break;
            }
            yield return null;
        }

        private void CanlariTazele()
        {
            foreach (string c in new[] { "Cete_1", "Cete_2", "Alexander" })
            {
                GameObject go = K(c);
                if (go == null) continue;
                Health h = go.GetComponent<Health>();
                if (h != null) h.ResetHealth();
                SimpleEnemy e = go.GetComponent<SimpleEnemy>();
                if (e != null) e.enabled = false;
                InsanAnimator a = go.GetComponent<InsanAnimator>();
                if (a != null) a.Dirilt();
            }
        }

        // ================================================================== sahne 3: akşam, kılıç

        private IEnumerator Sahne3_Kilic()
        {
            Goster();
            Grup("_Gunduz", false);
            Grup("_Gece", false);
            Grup("_Yangin", false);
            Grup("_EvIsiklari", true);
            Atmosfer("EvAksam", 0f);
            Ortam("ortam_gece_ic", 0.35f, 2f);
            OmuzTestisi(false);
            lykiay.SetSilahli(false);
            lykiay.SetPoz(InsanPoz.Yok);
            OyuncuSabitle(false);
            OyuncuIsinla("Oda_Kalk");
            KameraOyuncu(0.85f, true);
            Grup("_Setler/Ev/Kilic_Sakli", true);
            yield return Ac(1.4f);
            yield return Anlat("Akşam yemeği yedikten sonra, evde sakladığım ve sürekli talim yaptığım kılıcımı alıp dışarı çıkmıştım.", false);
            yield return Etkiles("Oda_Kilic", "Kılıcı al", "Yatağın altına sakladığın kılıcı al");
            Grup("_Setler/Ev/Kilic_Sakli", false);
            Efekt("kilic_cek", oyuncu.transform.position);
            lykiay.SetSilahli(true);
            Kontrol("12_kilic");
            yield return Ulas("Ev_Cikis", 1.0f, "Dışarı çık");
            Hedef(null);
            yield return Karart(1.0f);
        }

        // ================================================================== sahne 4: yangın (gece sokak)

        private IEnumerator Sahne4_Yangin()
        {
            Goster("Anka_Anne", "Tutan_1", "Tutan_2");
            Grup("_Gunduz", false);
            Grup("_Gece", true);
            Grup("_Yangin", true);
            Grup("_EvIsiklari", false);
            Atmosfer("Gece", 0f);
            OyuncuIsigi(1.2f, new Color(0.75f, 0.8f, 1f));
            Ortam("ortam_gece", 0.5f, 2f);
            Muzik(null);
            lykiay.SetSilahli(true);
            lykiay.SetPoz(InsanPoz.Yok);
            OyuncuIsinla("Gece_Giris");
            KameraOyuncu(1f, true);
            Yerlestir("Anka_Anne", "AnkaAnne_Yer", InsanPoz.Bagiran);
            Yerlestir("Tutan_1", "Tutan_1", InsanPoz.Uzanan);
            Yerlestir("Tutan_2", "Tutan_2", InsanPoz.Uzanan);
            A("Tutan_1").Bak(K("Anka_Anne").transform);
            A("Tutan_2").Bak(K("Anka_Anne").transform);
            A("Anka_Anne").BakNoktaya(P("Ates_Sutunu") + Vector3.up * 4f);
            KalabalikBaslat("_Gece");
            yield return Ac(1.4f);
            yield return Anlat("Bir süre sonra insanlar koşmaya başladı, ellerindeki kovaları su ile doldurup bir yere gidiyorlardı.", false);
            Kontrol("13_gece_kovalar");
            Ortam("ortam_yangin", 0.7f, 6f);
            yield return Ulas("Yangin_Onu", 2.0f, "İnsanların koştuğu yere git");
            Hedef(null);
            Serit(true);
            yield return Sinema("Kam_Yangin_1", "Kam_Yangin_2", 5.5f, false);
            Kontrol("14_yanan_ev");
            yield return Anlat("Gittikleri yere gidip baktım ki bir de ne göreyim! Anka'nın yaşadığı ev cayır cayır yanıyordu ve annesi ateşten kurtulmuş, dışarıda bağırıyordu:", false);
            SinemaKapat();
            KameraArasi(oyuncu.transform.position, P("AnkaAnne_Yer"), 0.6f);
            yield return OyuncuDon(P("AnkaAnne_Yer"));
            lykiay.Bak(K("Anka_Anne").transform);
            yield return Konus(
                S("Anka'nın Annesi", "Kızııım! Kızım! Bırakın beni kızım içeride!", "Anka_Anne", InsanPoz.Bagiran),
                S("Lykiay", "Kızın odası nerede?", "Lykiay"),
                S("Anka'nın Annesi", "Üst katta koridorun sonunda!", "Anka_Anne", InsanPoz.Isaret,
                  () => A("Anka_Anne").Bak(oyuncu.transform)));
            Kontrol("15_anka_annesi");
            lykiay.Bak(null);
            Serit(false);
            KameraOyuncu(1f, false);
            yield return Ulas("AnkaEv_Kapi", 1.0f, "Yanan eve gir");
            Hedef(null);
            yield return Karart(0.9f);
        }

        // ================================================================== sahne 5: yanan evin içi

        private IEnumerator Sahne5_YananEv()
        {
            Goster("Anka");
            Grup("_Gunduz", false);
            Grup("_Gece", false);
            Grup("_Yangin", false);
            Grup("_EvIsiklari", false);
            Atmosfer("YanginIc", 0f);
            OyuncuIsigi(2.2f, new Color(1f, 0.62f, 0.38f));
            Ortam("ortam_yangin", 0.9f, 1.5f);
            Muzik("muzik_gerilim", 0.35f, 3f);
            lykiay.SetSilahli(false);
            lykiay.SetPoz(InsanPoz.Yok);
            OyuncuIsinla("Ic_Giris");
            KameraOyuncu(0.85f, true);
            Yerlestir("Anka", "Ic_Anka", InsanPoz.Yerde);
            AnkaYanik(true);
            KapiKapat();
            yield return Ac(1.0f);
            Kontrol("16_yanan_ev_ici");
            yield return Anlat("Ardından evin kapısından girdim, ateşin sıcaklığını iliklerime kadar hissediyordum.", false);
            yield return Ulas("Ic_Merdiven", 1.6f, "Üst kata çıkmanın yolunu bul");
            Kontrol("17_merdiven");
            yield return Anlat("Evin merdivenleri tahtadan olduğu için yanmış ve çökmüştü. Bunun üzerine sağlam eşyaları bir merdiven gibi kullandım ve üst kata çıktım.", false);
            yield return Etkiles("Ic_Sandik", "Sandığa çık", "Sağlam eşyaları basamak yap");
            yield return Tirman("Ic_SandikUst", 0.8f);
            yield return Etkiles("Ic_Dolap", "Dolaba tırman", "Sağlam eşyaları basamak yap");
            yield return Tirman("Ic_DolapUst", 0.9f);
            yield return Tirman("Ic_UstKat", 1.0f);
            Kontrol("18_ust_kat");
            yield return Ulas("Ic_KapiOnu", 0.9f, "Koridorun sonundaki odaya git");
            yield return OyuncuDon(P("Ic_Kapi"));
            yield return Anlat("Anka'nın odasına gelmiştim, ancak kapıyı açamıyordum.", false);
            yield return Etkiles("Ic_Kapi", "Kapıyı omuzla", "Kapıyı kır", 0.7f);
            yield return OyuncuDon(P("Ic_Kapi"));
            lykiay.Hareket(InsanHareketi.Omuzlama, 0.75f);
            yield return Bekle(0.38f);
            Efekt("kapi_vurus", P("Ic_Kapi"));
            Kamera()?.AddShake(0.35f);
            StartCoroutine(KapiSars());
            yield return Bekle(0.6f);
            Kontrol("19_kapi_omuz");
            yield return Etkiles("Ic_Kapi", "Tekme at", "Kapıyı kır", 0.7f);
            yield return OyuncuDon(P("Ic_Kapi"));
            lykiay.Hareket(InsanHareketi.Tekme, 0.7f);
            yield return Bekle(0.3f);
            Efekt("kapi_kirilma", P("Ic_Kapi"));
            Kamera()?.AddShake(0.6f);
            StartCoroutine(KapiAc());
            Grup("_Efektler/KapiToz", true);
            yield return Bekle(0.9f);
            Kontrol("20_kapi_kirildi");
            yield return Ulas("Ic_AnkaYani", 0.8f, "Anka'ya ulaş");
            yield return OyuncuDon(K("Anka").transform.position);
            Serit(true);
            KameraArasi(oyuncu.transform.position, K("Anka").transform.position, 0.52f);
            Muzik("muzik_huzun", 0.35f, 3f);
            yield return Anlat("Anka'yı gördüğümde yanmış bir şekilde yerde yatıyordu. Yüzü yanmamıştı ama vücudu hiç iyi durumda değildi.", false);
            Kontrol("21_anka_yerde");
            Serit(false);
            yield return Etkiles("Ic_AnkaAl", "Anka'yı kucakla", "Anka'yı kucakla", 0.9f, K("Anka").transform);
            Kucakla(true);
            // Kucaklayınca kameraya döner: Anka'nın bedeni ekranda yatay görünür, taşıma okunur.
            Camera kam = Camera.main;
            if (kam != null) yield return OyuncuDon(kam.transform.position);
            yield return Bekle(0.5f);
            Kontrol("22_kucakta");
            yield return Anlat("Anka'yı kucakladım ve zar zor da olsa evden çıktım.", false);
            motor.SpeedMultiplier = 0.45f;
            KameraOyuncu(0.85f, false);
            yield return Ulas("Ic_Cikis", 1.1f, "Anka'yı dışarı çıkar");
            motor.SpeedMultiplier = 1f;
            Hedef(null);
            yield return Karart(1.4f);
        }

        // ================================================================== sahne 6: final

        private IEnumerator Sahne6_Final()
        {
            OyuncuIsigi(0f, Color.white);
            Goster("Anka", "Anka_Anne", "Anka_Baba", "Seyirci_1", "Seyirci_2", "Seyirci_3", "Seyirci_4", "Seyirci_5");
            Grup("_Gunduz", false);
            Grup("_Gece", false);
            Grup("_Yangin", true);
            Grup("_EvIsiklari", false);
            Atmosfer("Gece", 0f);
            Ortam("ortam_yangin", 0.55f, 2f);
            Muzik("muzik_huzun", 0.4f, 3f);
            lykiay.SetSilahli(false);
            motor.SpeedMultiplier = 1f;
            AnkaYanik(true);
            OyuncuIsinla("Final_Diz");
            OyuncuSabitle(true);
            Kucakla(false);
            lykiay.SetPoz(InsanPoz.DizCokmus);
            AnkaKucakta(true);
            Yerlestir("Anka_Anne", "Final_AnkaAnne", InsanPoz.Uzgun);
            K("Anka_Baba").SetActive(false);
            for (int i = 1; i <= 5; i++)
            {
                Yerlestir("Seyirci_" + i, "Final_Seyirci_" + i, InsanPoz.Korkmus);
                A("Seyirci_" + i).Bak(oyuncu.transform);
            }
            A("Anka_Anne").Bak(K("Anka").transform);
            Serit(true);
            yield return Sinema("Kam_Olum_1", "Kam_Olum_2", 9f, true);
            yield return Ac(2.0f);
            lykiay.Bak(K("Anka").transform);
            A("Anka").Bak(oyuncu.transform);
            Kontrol("23_final_kucak");
            yield return Anlat("Anka kucağımdaydı, gözlerini açmıştı ve ellerimi tutup:", false);
            yield return Konus(
                S("Anka", "Seni o kadar sevdim ki içimdeki ateş evimi de etkiledi. Lütfen bana beni sevip sevmediğini söyle.", "Anka", InsanPoz.KucaktaYatan),
                S("Lykiay", "Seni o kadar seviyorum ki kendi canımı düşünmeden bu kızgın ateşin içine atladım, merak etme, yaşatacaksın!", "Lykiay", InsanPoz.DizCokmus));
            yield return Anlat("Bunun üzerine Anka azıcık güldü ve:", false);
            yield return Konus(S("Anka", "Beni sevdiğini öğrendim ya, artık ölsem de gam yemem.", "Anka", InsanPoz.KucaktaYatan));
            // Anka ölür
            A("Anka").Bak(null);
            A("Anka").BakNoktaya(oyuncu.transform.position + Vector3.down * 2f);
            Muzik(null, 0f, 1.5f);
            Ortam("ortam_yangin", 0.25f, 2f);
            yield return Anlat("...ve Anka avcumun içinde öldü.", false);
            Kontrol("24_anka_oldu");
            yield return Bekle(1.2f);

            // ANKAAAA! - ateş göğe yükselir
            lykiay.Bak(null);
            lykiay.SetPoz(InsanPoz.Bagiran);
            Efekt("gurleme", oyuncu.transform.position);
            Efekt("yukselis", oyuncu.transform.position);
            yield return Konus(S("Lykiay", "Ankaaaaaa!", "Lykiay", InsanPoz.Bagiran,
                () => Kamera()?.AddShake(0.8f)));
            SinemaKapat();
            Grup("_Efektler/AtesSutunu", true);
            Efekt("ates_patlama", P("Ates_Sutunu"));
            for (int i = 1; i <= 5; i++) A("Seyirci_" + i).SetPoz(InsanPoz.YukariBak);
            A("Anka_Anne").SetPoz(InsanPoz.YukariBak);
            yield return Sinema("Kam_Gok_1", "Kam_Gok_2", 8f, false);
            if (gokYazisi != null) gokYazisi.Oynat(7.5f);
            // ateş sütunu göğe çekilip yazıya dönüşür: sütun söner, harfler net okunur
            StartCoroutine(SutunuSondur(0.5f, 1.8f, 0.1f));
            Muzik("muzik_lykiay", 0.55f, 1f);
            yield return Bekle(2.6f);
            Kontrol("25_gokte_lykiay");
            yield return Anlat("Halk öyle bir şaşırmıştı ki, herkes tepeye bakıyordu.", false);
            lykiay.SetPoz(InsanPoz.YukariBak);
            yield return Anlat("Ne oluyor diye bakayım dedim ve içimdeki güçle beraber oluşan \"Lykiay\" yazısını gördüm, fakat birkaç saniye sonra yok olmuştu.", false);
            while (gokYazisi != null && gokYazisi.Oynuyor) yield return null;
            Grup("_Efektler/AtesSutunu", false);
            SinemaKapat();
            KameraArasi(oyuncu.transform.position, P("Final_AnkaBaba_Dur"), 0.62f);
            Muzik("muzik_huzun", 0.35f, 3f);

            // Anka'nın babası gelir
            lykiay.SetPoz(InsanPoz.DizCokmus);
            for (int i = 1; i <= 5; i++) A("Seyirci_" + i).SetPoz(InsanPoz.Uzgun);
            K("Anka_Baba").SetActive(true);
            Yerlestir("Anka_Baba", "Final_AnkaBaba_Gelis", InsanPoz.Yok);
            Yurut("Anka_Baba", "Final_AnkaBaba_Dur", true);
            yield return Anlat("Anka'nın babası tüccardı, bu gece eve gelecekti ve bu korkunç manzarayla karşılaştı.", false);
            yield return YurumeBekle("Anka_Baba", 6f);
            A("Anka_Baba").SetPoz(InsanPoz.Uzgun);
            A("Anka_Baba").Bak(K("Anka").transform);
            yield return Bekle(1.0f);
            // Lykiay Anka'yı yere bırakır, ayağa kalkar
            yield return Karart(0.8f);
            AnkaKucakta(false);
            Yerlestir("Anka", "Final_AnkaYer", InsanPoz.Olu);
            OyuncuSabitle(false);
            OyuncuIsinla("Final_Ayakta");
            lykiay.SetPoz(InsanPoz.Uzgun);
            Yerlestir("Anka_Anne", "Final_AnkaAnne_Diz", InsanPoz.DizCokmus);
            A("Anka_Anne").Bak(K("Anka").transform);
            A("Anka_Baba").Bak(oyuncu.transform);
            KameraArasi(oyuncu.transform.position, P("Final_AnkaBaba_Dur"), 0.6f);
            yield return Ac(1.2f);
            Kontrol("26_aile");
            yield return Konus(
                S("Anka'nın Babası", "Kızımız için canını hiçe saydın, evlat, sana sonsuz teşekkür ederiz. Yarın Anka'nın cenazesini gömeceğiz, eğer gelebilecek durumda olursan seni orada görmek isteriz.", "Anka_Baba", InsanPoz.Uzgun),
                S("Lykiay", "Yarın orada olacağım.", "Lykiay", InsanPoz.Uzgun));
            lykiay.SetPoz(InsanPoz.Yok);
            Serit(false);
            KameraOyuncu(1f, false);
            yield return Ulas("Final_Cikis", 1.5f, "Oradan uzaklaş");
            Hedef(null);
            yield return Karart(2.5f);
        }

        private IEnumerator SonKarti()
        {
            Durum_AraSahne();
            Muzik("muzik_lykiay", 0.4f, 2f);
            yield return Baslik("BÖLÜM 1 SONU", "Sıradaki: Bölüm 2 - Sparta'ya Gidiyorum", 6f);
            Kontrol("27_son");
        }

        // ================================================================== sahne yardımcıları

        private void Kucakla(bool acik)
        {
            GameObject anka = K("Anka");
            if (anka == null) return;
            Carpisma(anka, !acik);
            if (acik)
            {
                lykiay.SetPoz(InsanPoz.Tasiyan);
                A("Anka").SetPoz(InsanPoz.Tasinan);
                temelPoz["Anka"] = InsanPoz.Tasinan;
                // Gelin taşıması: kalçası Lykiay'ın karnının önünde, başı onun soluna doğru ve yukarıda,
                // yüzü Lykiay'a dönük; dizleri sağ kolunun üstünden sarkar.
                Quaternion yon = Quaternion.Euler(0f, 0f, -26f) * Quaternion.Euler(-28f, 0f, 0f) * Quaternion.Euler(0f, 90f, 0f);
                KalcadanYerlestir(anka, yon, new Vector3(0.12f, 0.98f, 0.4f));
            }
            else
            {
                if (anka.transform.parent == oyuncu.transform) anka.transform.SetParent(Bul("_Karakterler"), true);
                if (lykiay.Poz == InsanPoz.Tasiyan) lykiay.SetPoz(InsanPoz.Yok);
            }
        }

        private void AnkaKucakta(bool acik)
        {
            GameObject anka = K("Anka");
            if (anka == null) return;
            Carpisma(anka, !acik);
            if (acik)
            {
                A("Anka").SetPoz(InsanPoz.KucaktaYatan);
                temelPoz["Anka"] = InsanPoz.KucaktaYatan;
                // Diz çökmüş Lykiay'ın kucağında: kalçası dizlerinin önünde yerde, sırtı kolunda, başı solunda yukarıda.
                Quaternion yon = Quaternion.Euler(0f, 0f, -30f) * Quaternion.Euler(-16f, 0f, 0f) * Quaternion.Euler(0f, 90f, 0f);
                KalcadanYerlestir(anka, yon, new Vector3(0.1f, 0.34f, 0.52f));
            }
            else
            {
                anka.transform.SetParent(Bul("_Karakterler"), true);
            }
        }

        /// <summary>Karakteri oyuncuya bağlar; yatık gövdesinin kalçası oyuncu uzayında 'kalcaHedef' noktasına gelir.</summary>
        private void KalcadanYerlestir(GameObject kisi, Quaternion yon, Vector3 kalcaHedef)
        {
            InsanAnimator a = kisi.GetComponent<InsanAnimator>();
            kisi.transform.SetParent(oyuncu.transform, false);
            Vector3 kalca = a != null ? a.KalcaYerel(Quaternion.AngleAxis(-90f, Vector3.right), Vector3.zero) : new Vector3(0f, 0f, -0.9f);
            kalca = Vector3.Scale(kisi.transform.localScale, kalca);
            kisi.transform.localRotation = yon;
            kisi.transform.localPosition = kalcaHedef - yon * kalca;
        }

        /// <summary>Kucakta taşınan karakterin çarpışması oyuncuyu itmesin.</summary>
        private static void Carpisma(GameObject go, bool acik)
        {
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
            {
                if (c is CharacterController) continue;
                c.enabled = acik;
            }
            CharacterController kc = go.GetComponent<CharacterController>();
            if (kc != null) kc.enabled = acik;
            NpcYurutucu y = go.GetComponent<NpcYurutucu>();
            if (y != null)
            {
                // taşınırken yürütücü kökü dik tutmaya (bakış yönüne döndürmeye) çalışmasın
                if (!acik) y.Dur();
                y.enabled = acik;
            }
        }

        private void AnkaYanik(bool acik)
        {
            Transform y = Bul("_Karakterler/Anka/Yaniklar");
            if (y != null) y.gameObject.SetActive(acik);
        }

        private Transform omuzTestisi;

        private void OmuzTestisi(bool acik)
        {
            if (omuzTestisi == null) omuzTestisi = Bul("_Efektler/OmuzTestisi");
            Transform t = omuzTestisi;
            if (t == null) return;
            t.gameObject.SetActive(acik);
            if (acik)
            {
                Transform kemik = lykiay.Kemik("spine_03");
                Transform omuz = lykiay.Kemik("clavicle_l");
                if (kemik != null && t.parent != kemik)
                {
                    t.SetParent(kemik, false);
                    Vector3 hedef = omuz != null ? omuz.position : kemik.position;
                    t.position = hedef + oyuncu.transform.up * 0.08f - oyuncu.transform.right * 0.06f;
                    t.rotation = Quaternion.LookRotation(oyuncu.transform.forward, oyuncu.transform.up) * Quaternion.Euler(0f, 0f, 24f);
                }
            }
        }

        private void KapiKapat()
        {
            Transform kapi = Bul("_Setler/YananEv/Kapi_Mentese");
            if (kapi != null) kapi.localRotation = Quaternion.identity;
            Grup("_Efektler/KapiToz", false);
        }

        private IEnumerator KapiSars()
        {
            Transform kapi = Bul("_Setler/YananEv/Kapi_Mentese");
            if (kapi == null) yield break;
            float t = 0f;
            while (t < 0.5f)
            {
                t += Time.deltaTime;
                float a = Mathf.Sin(t * 50f) * 3f * (1f - t / 0.5f);
                kapi.localRotation = Quaternion.Euler(0f, a, 0f);
                yield return null;
            }
            kapi.localRotation = Quaternion.identity;
        }

        private IEnumerator KapiAc()
        {
            Transform kapi = Bul("_Setler/YananEv/Kapi_Mentese");
            if (kapi == null) yield break;
            float t = 0f;
            while (t < 0.6f)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / 0.6f);
                float aci = 104f * (1f - Mathf.Pow(1f - u, 3f)) - Mathf.Sin(u * Mathf.PI) * 8f * (1f - u);
                kapi.localRotation = Quaternion.Euler(0f, aci, 0f);
                yield return null;
            }
        }

        private IEnumerator Tirman(string nokta, float sure)
        {
            Durum_AraSahne();
            Vector3 bas = oyuncu.transform.position;
            Vector3 son = P(nokta);
            Vector3 yon = son - bas;
            yon.y = 0f;
            if (yon.sqrMagnitude > 0.001f) oyuncu.transform.rotation = Quaternion.LookRotation(yon.normalized);
            lykiay.Hareket(InsanHareketi.Tirmanma, sure);
            Efekt("tirmanma", bas);
            motor.enabled = false;
            cc.enabled = false;
            float t = 0f;
            while (t < sure)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / sure);
                float yukari = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u * 1.5f));
                float ileri = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.35f) / 0.65f));
                Vector3 p = Vector3.Lerp(new Vector3(bas.x, 0f, bas.z), new Vector3(son.x, 0f, son.z), ileri);
                p.y = Mathf.Lerp(bas.y, son.y, yukari);
                oyuncu.transform.position = p;
                yield return null;
            }
            oyuncu.transform.position = son;
            cc.enabled = true;
            motor.enabled = true;
            motor.Teleport(son, oyuncu.transform.eulerAngles.y);
        }

        private void KalabalikBaslat(string grup)
        {
            Transform g = Bul(grup);
            if (g == null) return;
            foreach (KalabalikYolu y in g.GetComponentsInChildren<KalabalikYolu>(true))
            {
                y.Baslat();
            }
        }

        // ================================================================== akış yardımcıları

        private void Kontrol(string ad)
        {
            Durum = ad;
            if (TestModu) Debug.Log("Bolum1: kontrol noktası " + ad);
            KontrolNoktasi?.Invoke(ad);
        }

        private IEnumerator Bekle(float sure)
        {
            float t = 0f;
            while (t < sure)
            {
                t += Time.deltaTime;
                yield return null;
            }
        }

        private void Durum_Oyna()
        {
            if (gm != null) gm.SetState(GameState.Playing);
        }

        private void Durum_AraSahne()
        {
            if (gm == null) return;
            if (gm.State == GameState.Playing) gm.SetState(GameState.Cutscene);
            else if (gm.State != GameState.Cutscene && gm.State != GameState.Dialogue && gm.State != GameState.Paused) gm.SetState(GameState.Cutscene);
        }

        /// <summary>Oyuncu noktaya ulaşana kadar serbest bırakır (testte kendisi yürür).</summary>
        private IEnumerator Ulas(string nokta, float yaricap, string hedefMetni)
        {
            Hedef(hedefMetni);
            Vector3 hedefP = P(nokta);
            if (TestModu)
            {
                Durum_AraSahne();
                yield return OyuncuYurut(hedefP, Mathf.Min(0.3f, yaricap * 0.5f));
                yield break;
            }
            Durum_Oyna();
            while (Duz(oyuncu.transform.position - hedefP) > yaricap) yield return null;
            Durum_AraSahne();
        }

        /// <summary>Etkileşim noktası kurar, oyuncu E'ye basana kadar bekler.</summary>
        private IEnumerator Etkiles(string nokta, string istem, string hedefMetni, float yaricap = 0.6f, Transform takip = null)
        {
            Vector3 p = takip != null ? takip.position : P(nokta);
            GameObject go = new GameObject("Etkilesim_" + nokta);
            go.layer = etkilesimKatmani;
            go.transform.position = p + Vector3.up * 0.9f;
            if (takip != null) go.transform.SetParent(takip, true);
            SphereCollider sc = go.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = yaricap;
            Interactable it = go.AddComponent<Interactable>();
            it.SetPrompt(istem);
            bool oldu = false;
            it.Used += _ => oldu = true;
            Hedef(hedefMetni);
            if (TestModu)
            {
                Durum_AraSahne();
                yield return OyuncuYurut(p, 1.0f);
                it.Interact(null);
            }
            else
            {
                Durum_Oyna();
            }
            while (!oldu) yield return null;
            Durum_AraSahne();
            Destroy(go);
        }

        /// <summary>Ara sahnede oyuncuyu yürütür; takılırsa ışınlar.</summary>
        private IEnumerator OyuncuYurut(Vector3 hedefP, float dur, float hiz = 2.2f)
        {
            float takilma = 0f;
            Vector3 onceki = oyuncu.transform.position;
            float sure = 0f;
            while (Duz(oyuncu.transform.position - hedefP) > dur)
            {
                float dt = Time.deltaTime;
                Vector3 yon = hedefP - oyuncu.transform.position;
                yon.y = 0f;
                yon.Normalize();
                oyuncu.transform.rotation = Quaternion.RotateTowards(oyuncu.transform.rotation, Quaternion.LookRotation(yon), 540f * dt);
                if (cc != null && cc.enabled) cc.Move(yon * hiz * dt);
                sure += dt;
                if (Duz(oyuncu.transform.position - onceki) < hiz * dt * 0.3f) takilma += dt;
                else takilma = 0f;
                onceki = oyuncu.transform.position;
                if (takilma > 0.7f || sure > 25f)
                {
                    motor.Teleport(hedefP - yon * dur * 0.9f, Quaternion.LookRotation(yon).eulerAngles.y);
                    break;
                }
                yield return null;
            }
        }

        private IEnumerator OyuncuDon(Vector3 nokta)
        {
            Vector3 yon = nokta - oyuncu.transform.position;
            yon.y = 0f;
            if (yon.sqrMagnitude < 0.0001f) yield break;
            Quaternion hedef = Quaternion.LookRotation(yon.normalized);
            float t = 0f;
            while (t < 0.5f && Quaternion.Angle(oyuncu.transform.rotation, hedef) > 2f)
            {
                t += Time.deltaTime;
                oyuncu.transform.rotation = Quaternion.RotateTowards(oyuncu.transform.rotation, hedef, 480f * Time.deltaTime);
                yield return null;
            }
            oyuncu.transform.rotation = hedef;
        }

        private void OyuncuIsinla(string nokta)
        {
            Transform n = N(nokta);
            if (n == null || motor == null) return;
            motor.Teleport(n.position, n.eulerAngles.y);
            kamera?.SnapToTarget();
        }

        /// <summary>Yatarken/diz çökerken karakter yerçekimiyle kaymasın.</summary>
        private void OyuncuSabitle(bool sabit)
        {
            if (motor == null) return;
            Vector3 p = oyuncu.transform.position;
            float yaw = oyuncu.transform.eulerAngles.y;
            motor.enabled = !sabit;
            if (cc != null) cc.enabled = !sabit;
            oyuncu.transform.position = p;
            if (!sabit) motor.Teleport(p, yaw);
        }

        private void Yerlestir(string kisi, string nokta, InsanPoz poz)
        {
            GameObject go = K(kisi);
            Transform n = N(nokta);
            if (go == null) return;
            go.SetActive(true);
            NpcYurutucu y = go.GetComponent<NpcYurutucu>();
            if (y != null) y.Dur();
            if (n != null)
            {
                CharacterController c = go.GetComponent<CharacterController>();
                bool acik = c != null && c.enabled;
                if (acik) c.enabled = false;
                go.transform.SetPositionAndRotation(n.position, Quaternion.Euler(0f, n.eulerAngles.y, 0f));
                if (acik) c.enabled = true;
            }
            InsanAnimator a = go.GetComponent<InsanAnimator>();
            if (a != null)
            {
                a.Dirilt();
                a.SetPoz(poz);
                a.Bak(null);
            }
            temelPoz[kisi] = poz;
        }

        private void Yurut(string kisi, string nokta, bool kos)
        {
            GameObject go = K(kisi);
            if (go == null) return;
            NpcYurutucu y = go.GetComponent<NpcYurutucu>();
            InsanAnimator a = go.GetComponent<InsanAnimator>();
            if (a != null && a.Poz != InsanPoz.TestiTasiyan && a.Poz != InsanPoz.KovaTasiyan) a.SetPoz(InsanPoz.Yok);
            if (y != null) y.Git(P(nokta), kos);
        }

        private IEnumerator YurumeBekle(string kisi, float enFazla)
        {
            GameObject go = K(kisi);
            NpcYurutucu y = go != null ? go.GetComponent<NpcYurutucu>() : null;
            float t = 0f;
            while (y != null && !y.Vardi && t < enFazla)
            {
                t += Time.deltaTime;
                yield return null;
            }
        }

        /// <summary>Yalnızca adı verilen ana karakterler görünür (yolcular/kalabalık grupları ayrı yönetilir).</summary>
        private void Goster(params string[] adlar)
        {
            Transform kl = Bul("_Karakterler");
            if (kl == null) return;
            HashSet<string> acik = new HashSet<string>(adlar);
            for (int i = 0; i < kl.childCount; i++)
            {
                Transform c = kl.GetChild(i);
                c.gameObject.SetActive(acik.Contains(c.name));
            }
            // kucakta taşınan (oyuncuya bağlı) karakterler
            foreach (KeyValuePair<string, GameObject> pair in karakterOnbellek)
            {
                if (pair.Value == null || pair.Value.transform.parent == kl) continue;
                pair.Value.SetActive(acik.Contains(pair.Key));
            }
        }

        private void Grup(string yol, bool acik)
        {
            Transform t = Bul(yol);
            if (t != null) t.gameObject.SetActive(acik);
        }

        private Transform Bul(string yol)
        {
            return kok != null ? kok.Find(yol) : null;
        }

        private Transform N(string ad)
        {
            Transform t = Bul("_Noktalar/" + ad);
            if (t == null) Debug.LogWarning("Bolum1Yonetici: nokta yok: " + ad);
            return t;
        }

        private Vector3 P(string ad)
        {
            Transform t = N(ad);
            return t != null ? t.position : Vector3.zero;
        }

        // Karakterler ilk bulunduğunda saklanır: kucakta taşınırken (oyuncuya bağlıyken) de bulunabilsinler.
        private readonly Dictionary<string, GameObject> karakterOnbellek = new Dictionary<string, GameObject>();

        private GameObject K(string ad)
        {
            if (ad == "Lykiay") return oyuncu;
            if (karakterOnbellek.TryGetValue(ad, out GameObject go) && go != null) return go;
            Transform t = Bul("_Karakterler/" + ad);
            if (t == null) return null;
            karakterOnbellek[ad] = t.gameObject;
            return t.gameObject;
        }

        private InsanAnimator A(string ad)
        {
            GameObject go = K(ad);
            InsanAnimator a = go != null ? go.GetComponent<InsanAnimator>() : null;
            return a != null ? a : bosAnimator;
        }

        private InsanAnimator bosAnimator
        {
            get
            {
                if (_bos == null)
                {
                    GameObject go = new GameObject("_BosAnimator");
                    go.SetActive(false);
                    _bos = go.AddComponent<InsanAnimator>();
                }
                return _bos;
            }
        }
        private InsanAnimator _bos;

        private static float Duz(Vector3 v)
        {
            v.y = 0f;
            return v.magnitude;
        }

        private IsometricCameraFollow Kamera() => kamera;

        private void KameraOyuncu(float zoom, bool aninda)
        {
            if (kamera == null) return;
            kamera.SetTarget(oyuncu.transform, aninda);
            kamera.SetZoomTarget(zoom);
        }

        private void KameraArasi(Vector3 a, Vector3 b, float zoom)
        {
            KameraNokta((a + b) * 0.5f, zoom, false);
        }

        private void KameraNokta(Vector3 nokta, float zoom, bool aninda)
        {
            if (kamera == null) return;
            kameraOdak.position = nokta;
            kamera.SetTarget(kameraOdak, aninda);
            kamera.SetZoomTarget(zoom);
        }

        private IEnumerator Sinema(string bas, string son, float sure, bool bekleme)
        {
            if (sinemaKamerasi == null) yield break;
            Transform a = N(bas);
            Transform b = N(son);
            if (a == null || b == null) yield break;
            if (anaKamera != null)
            {
                sinemaKamerasi.backgroundColor = anaKamera.backgroundColor;
                anaKamera.enabled = false;
            }
            sinemaKamerasi.enabled = true;
            sinemaKamerasi.transform.SetPositionAndRotation(a.position, a.rotation);
            if (bekleme)
            {
                StartCoroutine(SinemaKaydir(a, b, sure));
                yield break;
            }
            yield return SinemaKaydir(a, b, sure);
        }

        private IEnumerator SinemaKaydir(Transform a, Transform b, float sure)
        {
            float t = 0f;
            while (t < sure && sinemaKamerasi.enabled)
            {
                t += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, t / sure);
                sinemaKamerasi.transform.SetPositionAndRotation(Vector3.Lerp(a.position, b.position, u), Quaternion.Slerp(a.rotation, b.rotation, u));
                yield return null;
            }
        }

        private void SinemaKapat()
        {
            if (sinemaKamerasi != null) sinemaKamerasi.enabled = false;
            if (anaKamera != null) anaKamera.enabled = true;
        }

        private void Atmosfer(string ad, float sure)
        {
            if (atmosfer != null) atmosfer.Uygula(ad, sure);
            if (sinemaKamerasi != null && anaKamera != null) sinemaKamerasi.backgroundColor = anaKamera.backgroundColor;
        }

        private void Ortam(string ad, float ses_, float sure)
        {
            if (ses == null) ses = SesYoneticisi.Instance;
            if (ses != null) ses.Ortam(ad, ses_, sure);
        }

        private void Muzik(string ad, float ses_ = 0.4f, float sure = 3f)
        {
            if (ses == null) ses = SesYoneticisi.Instance;
            if (ses != null) ses.Muzik(ad, ses_, sure);
        }

        private void Efekt(string ad, Vector3 konum)
        {
            if (ses == null) ses = SesYoneticisi.Instance;
            if (ses != null) ses.Cal(ad, konum);
        }

        // ================================================================== diyalog

        private static Satir S(string kim, string metin, string karakter = null, InsanPoz poz = InsanPoz.Konusma, Action basla = null)
        {
            return new Satir { kim = kim, metin = metin, karakter = karakter, poz = poz, basla = basla };
        }

        private IEnumerator Konus(params Satir[] satirlar)
        {
            DialogueManager dm = DialogueManager.Instance;
            if (dm == null) yield break;
            while (dm.IsActive) yield return null;
            Durum_AraSahne();
            DialogueData data = ScriptableObject.CreateInstance<DialogueData>();
            data.lines = new DialogueData.Line[satirlar.Length];
            for (int i = 0; i < satirlar.Length; i++)
            {
                data.lines[i] = new DialogueData.Line { speaker = satirlar[i].kim, text = satirlar[i].metin };
            }
            data.setFlagsOnEnd = new string[0];
            bool bitti = false;
            dm.StartDialogue(data, () => bitti = true);
            int sonSatir = -1;
            string sonKonusan = null;
            while (!bitti)
            {
                int i = dm.LineIndex;
                if (i != sonSatir && i >= 0 && i < satirlar.Length)
                {
                    if (sonKonusan != null && sonKonusan != satirlar[i].karakter) PozGeriAl(sonKonusan);
                    Satir s = satirlar[i];
                    if (!string.IsNullOrEmpty(s.karakter))
                    {
                        InsanAnimator a = A(s.karakter);
                        if (a != null) a.SetPoz(s.poz);
                        foreach (Satir diger in satirlar)
                        {
                            if (string.IsNullOrEmpty(diger.karakter) || diger.karakter == s.karakter) continue;
                            InsanAnimator d = A(diger.karakter);
                            GameObject konusan = K(s.karakter);
                            if (d != null && konusan != null && d.Poz != InsanPoz.Yerde && d.Poz != InsanPoz.Olu) d.Bak(konusan.transform);
                        }
                    }
                    s.basla?.Invoke();
                    sonSatir = i;
                    sonKonusan = s.karakter;
                    if (TestModu && i == satirlar.Length - 1 && satirlar.Length > 1) Kontrol(Durum + "_d" + i);
                }
                yield return null;
            }
            if (sonKonusan != null) PozGeriAl(sonKonusan);
            Destroy(data);
            Durum_AraSahne();
        }

        private void PozGeriAl(string karakter)
        {
            InsanAnimator a = A(karakter);
            if (a == null) return;
            if (karakter == "Lykiay")
            {
                InsanPoz p = a.Poz;
                if (p == InsanPoz.Konusma || p == InsanPoz.Isaret) a.SetPoz(InsanPoz.Yok);
                return;
            }
            a.SetPoz(temelPoz.TryGetValue(karakter, out InsanPoz t) ? t : InsanPoz.Yok);
        }

        // ================================================================== arayüz

        private void ArayuzKur()
        {
            GameObject cgo = new GameObject("Bolum1Arayuz");
            cgo.transform.SetParent(transform, false);
            Canvas canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 300;
            CanvasScaler scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            seritUst = Kutu("SeritUst", cgo.transform, Color.black).rectTransform;
            seritUst.anchorMin = new Vector2(0f, 1f);
            seritUst.anchorMax = new Vector2(1f, 1f);
            seritUst.pivot = new Vector2(0.5f, 1f);
            seritUst.sizeDelta = new Vector2(0f, 0f);
            seritAlt = Kutu("SeritAlt", cgo.transform, Color.black).rectTransform;
            seritAlt.anchorMin = new Vector2(0f, 0f);
            seritAlt.anchorMax = new Vector2(1f, 0f);
            seritAlt.pivot = new Vector2(0.5f, 0f);
            seritAlt.sizeDelta = new Vector2(0f, 0f);

            // hedef (sağ üst)
            GameObject hg = new GameObject("Hedef", typeof(RectTransform));
            hg.transform.SetParent(cgo.transform, false);
            hedefGrup = hg.AddComponent<CanvasGroup>();
            hedefGrup.alpha = 0f;
            RectTransform hr = (RectTransform)hg.transform;
            hr.anchorMin = hr.anchorMax = new Vector2(1f, 1f);
            hr.pivot = new Vector2(1f, 1f);
            hr.anchoredPosition = new Vector2(-48f, -40f);
            hr.sizeDelta = new Vector2(640f, 110f);
            TMP_Text etiket = Yazi("Etiket", hg.transform, "GÖREV", 23f, TextAlignmentOptions.TopRight, new Color(0.88f, 0.64f, 0.32f));
            YaziTipleri.Ata(etiket, YaziTipleri.Baslik);
            etiket.characterSpacing = 14f;
            Doldur(etiket.rectTransform, 0f, 0f, 0f, 0f);
            YaziTipleri.Golge(etiket, 0.8f, 0.5f, 0.5f);
            Image hedefCizgi = Kutu("Cizgi", hg.transform, new Color(0.86f, 0.64f, 0.33f, 0.75f));
            hedefCizgi.sprite = ArayuzSusu.Cizgi();
            RectTransform hc = hedefCizgi.rectTransform;
            hc.anchorMin = hc.anchorMax = new Vector2(1f, 1f);
            hc.pivot = new Vector2(1f, 0.5f);
            hc.anchoredPosition = new Vector2(30f, -32f);
            hc.sizeDelta = new Vector2(300f, 2f);
            hedefYazi = Yazi("Metin", hg.transform, "", 35f, TextAlignmentOptions.TopRight, new Color(0.97f, 0.94f, 0.88f));
            YaziTipleri.Ata(hedefYazi, YaziTipleri.Govde);
            Doldur(hedefYazi.rectTransform, 0f, 38f, 0f, 0f);
            YaziTipleri.Golge(hedefYazi, 0.9f, 0.55f, 0.6f);

            // anlatım
            GameObject ag = new GameObject("Anlatim", typeof(RectTransform));
            ag.transform.SetParent(cgo.transform, false);
            anlatimGrup = ag.AddComponent<CanvasGroup>();
            anlatimGrup.alpha = 0f;
            RectTransform ar = (RectTransform)ag.transform;
            ar.anchorMin = new Vector2(0.5f, 1f);
            ar.anchorMax = new Vector2(0.5f, 1f);
            ar.pivot = new Vector2(0.5f, 1f);
            ar.anchoredPosition = new Vector2(0f, -150f);
            ar.sizeDelta = new Vector2(1320f, 230f);
            // Kenarları eriyen geniş bant + üstte ve altta uçları solan bronz süs çizgisi (sinema altyazısı havası).
            anlatimArka = Kutu("Arka", ag.transform, new Color(0f, 0f, 0f, 0.72f));
            anlatimArka.sprite = ArayuzSusu.Bant();
            Doldur(anlatimArka.rectTransform, -300f, -46f, -300f, -46f);
            for (int i = 0; i < 2; i++)
            {
                Image cz = Kutu(i == 0 ? "CizgiUst" : "CizgiAlt", ag.transform, new Color(0.86f, 0.64f, 0.33f, 0.8f));
                cz.sprite = ArayuzSusu.Cizgi();
                RectTransform cr = cz.rectTransform;
                cr.anchorMin = cr.anchorMax = new Vector2(0.5f, i == 0 ? 1f : 0f);
                cr.pivot = new Vector2(0.5f, 0.5f);
                cr.anchoredPosition = new Vector2(0f, i == 0 ? 14f : -14f);
                cr.sizeDelta = new Vector2(760f, 2f);
            }
            anlatimYazi = Yazi("Metin", ag.transform, "", 39f, TextAlignmentOptions.Center, new Color(0.97f, 0.92f, 0.83f));
            YaziTipleri.Ata(anlatimYazi, YaziTipleri.Italik);
            if (YaziTipleri.Italik == null) anlatimYazi.fontStyle = FontStyles.Italic;
            anlatimYazi.lineSpacing = 6f;
            Doldur(anlatimYazi.rectTransform, 0f, 0f, 0f, 0f);
            YaziTipleri.Golge(anlatimYazi, 0.9f, 0.6f, 0.5f);

            // siyah perde (anlatım ve başlık bunun üstünde)
            Image siyah = Kutu("Siyah", cgo.transform, Color.black);
            Doldur(siyah.rectTransform, 0f, 0f, 0f, 0f);
            siyahGrup = siyah.gameObject.AddComponent<CanvasGroup>();
            siyahGrup.alpha = 0f;
            siyahGrup.blocksRaycasts = false;
            siyah.transform.SetSiblingIndex(2);

            GameObject bg = new GameObject("Baslik", typeof(RectTransform));
            bg.transform.SetParent(cgo.transform, false);
            baslikGrup = bg.AddComponent<CanvasGroup>();
            baslikGrup.alpha = 0f;
            Doldur((RectTransform)bg.transform, 0f, 0f, 0f, 0f);
            baslikYazi = Yazi("Ust", bg.transform, "", 104f, TextAlignmentOptions.Center, new Color(0.94f, 0.8f, 0.56f));
            YaziTipleri.Ata(baslikYazi, YaziTipleri.Baslik);
            baslikYazi.characterSpacing = 16f;
            if (YaziTipleri.Baslik == null) baslikYazi.fontStyle = FontStyles.Bold;
            Doldur(baslikYazi.rectTransform, 0f, 0f, 0f, 0f);
            baslikYazi.rectTransform.anchoredPosition = new Vector2(0f, 44f);
            Image baslikCizgi = Kutu("Cizgi", bg.transform, new Color(0.86f, 0.64f, 0.33f, 0.85f));
            baslikCizgi.sprite = ArayuzSusu.Cizgi();
            RectTransform bc = baslikCizgi.rectTransform;
            bc.anchorMin = bc.anchorMax = new Vector2(0.5f, 0.5f);
            bc.pivot = new Vector2(0.5f, 0.5f);
            bc.anchoredPosition = new Vector2(0f, -14f);
            bc.sizeDelta = new Vector2(900f, 2f);
            altBaslikYazi = Yazi("Alt", bg.transform, "", 46f, TextAlignmentOptions.Center, new Color(0.88f, 0.84f, 0.77f));
            YaziTipleri.Ata(altBaslikYazi, YaziTipleri.Italik);
            if (YaziTipleri.Italik == null) altBaslikYazi.fontStyle = FontStyles.Italic;
            Doldur(altBaslikYazi.rectTransform, 0f, 0f, 0f, 0f);
            altBaslikYazi.rectTransform.anchoredPosition = new Vector2(0f, -60f);

            ag.transform.SetAsLastSibling();
            hg.transform.SetAsLastSibling();
        }

        private static Image Kutu(string ad, Transform parent, Color renk)
        {
            GameObject go = new GameObject(ad, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = renk;
            img.raycastTarget = false;
            return img;
        }

        private static TMP_Text Yazi(string ad, Transform parent, string metin, float boyut, TextAlignmentOptions hiza, Color renk)
        {
            GameObject go = new GameObject(ad, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) t.font = TMP_Settings.defaultFontAsset;
            t.text = metin;
            t.fontSize = boyut;
            t.alignment = hiza;
            t.color = renk;
            t.raycastTarget = false;
            return t;
        }

        private static void Doldur(RectTransform r, float sol, float ust, float sag, float alt)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(sol, alt);
            r.offsetMax = new Vector2(-sag, -ust);
        }

        private void Update()
        {
            if (seritUst == null) return;
            seritSimdi = Mathf.MoveTowards(seritSimdi, seritHedef, Time.unscaledDeltaTime * 300f);
            seritUst.sizeDelta = new Vector2(0f, seritSimdi);
            seritAlt.sizeDelta = new Vector2(0f, seritSimdi * 0.6f);
        }

        /// <summary>Ateş sütununun partikül yayımını yavaşça azaltır (sütun göğe çekilip söner gibi).</summary>
        private IEnumerator SutunuSondur(float gecikme, float sure, float hedefOran)
        {
            Transform t = Bul("_Efektler/AtesSutunu");
            if (t == null) yield break;
            yield return Bekle(gecikme);
            ParticleSystem[] pss = t.GetComponentsInChildren<ParticleSystem>(true);
            float[] bas = new float[pss.Length];
            for (int i = 0; i < pss.Length; i++) bas[i] = pss[i].emission.rateOverTimeMultiplier;
            float z = 0f;
            while (z < sure)
            {
                z += Time.deltaTime;
                float k = Mathf.Lerp(1f, hedefOran, Mathf.SmoothStep(0f, 1f, z / sure));
                for (int i = 0; i < pss.Length; i++)
                {
                    if (pss[i] == null) continue;
                    ParticleSystem.EmissionModule em = pss[i].emission;
                    em.rateOverTimeMultiplier = bas[i] * k;
                }
                yield return null;
            }
        }

        private Light oyuncuIsigi;

        /// <summary>
        /// Karanlık sahnelerde oyuncunun seçilebilmesi için başının üstünde, gölgesiz, sıcak ve zayıf bir dolgu ışığı.
        /// (Sinemadaki "karakter ışığı" gibi: ortamı aydınlatmaz, sadece Lykiay'ı karanlıktan ayırır.)
        /// </summary>
        private void OyuncuIsigi(float siddet, Color renk)
        {
            if (oyuncu == null) return;
            if (oyuncuIsigi == null)
            {
                GameObject go = new GameObject("OyuncuIsigi");
                go.transform.SetParent(oyuncu.transform, false);
                go.transform.localPosition = new Vector3(0f, 2.6f, -0.8f);
                oyuncuIsigi = go.AddComponent<Light>();
                oyuncuIsigi.type = LightType.Point;
                oyuncuIsigi.shadows = LightShadows.None;
                oyuncuIsigi.range = 4.5f;
            }
            oyuncuIsigi.color = renk;
            oyuncuIsigi.intensity = siddet;
            oyuncuIsigi.enabled = siddet > 0.001f;
        }

        private void Serit(bool acik)
        {
            seritHedef = acik ? 96f : 0f;
        }

        private void Hedef(string metin)
        {
            if (hedefGrup == null) return;
            if (string.IsNullOrEmpty(metin))
            {
                StartCoroutine(Solustur(hedefGrup, 0f, 0.4f));
                return;
            }
            bool yeni = hedefYazi.text != metin || hedefGrup.alpha < 0.5f;
            hedefYazi.text = metin;
            if (yeni)
            {
                Efekt("gorev", oyuncu != null ? oyuncu.transform.position : Vector3.zero);
                StartCoroutine(Solustur(hedefGrup, 1f, 0.5f));
            }
        }

        private static IEnumerator Solustur(CanvasGroup g, float hedef, float sure)
        {
            float bas = g.alpha;
            float t = 0f;
            while (t < sure)
            {
                t += Time.unscaledDeltaTime;
                g.alpha = Mathf.Lerp(bas, hedef, t / sure);
                yield return null;
            }
            g.alpha = hedef;
        }

        private IEnumerator Karart(float sure)
        {
            yield return Solustur(siyahGrup, 1f, sure * (TestModu ? 0.5f : 1f));
        }

        private IEnumerator Ac(float sure)
        {
            yield return Solustur(siyahGrup, 0f, sure * (TestModu ? 0.5f : 1f));
        }

        private IEnumerator Baslik(string ust, string alt, float sure)
        {
            baslikYazi.text = ust;
            altBaslikYazi.text = alt;
            yield return Solustur(baslikGrup, 1f, 1.2f);
            if (ust.StartsWith("BÖLÜM 1")) Kontrol(ust.Contains("SONU") ? "27_son_karti" : "00_baslik");
            yield return Bekle(TestModu ? 1.2f : sure);
            yield return Solustur(baslikGrup, 0f, 1.0f);
        }

        /// <summary>Anlatım metni: daktilo gibi yazılır, Boşluk/E/Enter ile geçilir (bir süre sonra kendiliğinden geçer).</summary>
        private IEnumerator Anlat(string metin, bool karanlikta)
        {
            Durum_AraSahne();
            RectTransform ar = (RectTransform)anlatimGrup.transform;
            bool siyahta = karanlikta || siyahGrup.alpha > 0.9f;
            ar.anchorMin = ar.anchorMax = siyahta ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 1f);
            ar.pivot = siyahta ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 1f);
            ar.anchoredPosition = siyahta ? Vector2.zero : new Vector2(0f, -140f - seritHedef);
            anlatimArka.enabled = !siyahta;
            // Kart yüksekliği metne göre: süs çizgileri yazıya yakın dursun.
            Vector2 tercih = anlatimYazi.GetPreferredValues(metin, ar.sizeDelta.x, 0f);
            ar.sizeDelta = new Vector2(ar.sizeDelta.x, Mathf.Clamp(tercih.y + 24f, 70f, 320f));
            anlatimYazi.text = metin;
            anlatimYazi.maxVisibleCharacters = 0;
            yield return Solustur(anlatimGrup, 1f, 0.35f);
            float gorunen = 0f;
            float hiz = TestModu ? 160f : 42f;
            InputReader input = InputReader.Instance;
            int baslangicKaresi = Time.frameCount;
            while (gorunen < metin.Length)
            {
                gorunen += hiz * Time.deltaTime;
                anlatimYazi.maxVisibleCharacters = Mathf.FloorToInt(gorunen);
                if (!TestModu && input != null && Time.frameCount > baslangicKaresi + 2 && input.SubmitPressed) break;
                yield return null;
            }
            anlatimYazi.maxVisibleCharacters = int.MaxValue;
            float bekle = TestModu ? 0.9f : 4f + metin.Length * 0.05f;
            float t = 0f;
            int tamKaresi = Time.frameCount;
            while (t < bekle)
            {
                t += Time.deltaTime;
                if (!TestModu && input != null && Time.frameCount > tamKaresi + 2 && input.SubmitPressed) break;
                yield return null;
            }
            yield return Solustur(anlatimGrup, 0f, 0.35f);
        }
    }
}
