# Abdullah: görevler

Abdullah'ın iki işi var: **1) Test ve kalite**, **2) Muzaffer ile aynı iş (kod + Claude)**.
İkisi ayrı gün/saatlere bölünsün: önce test (bir şey kırık mı), sonra kod (düzelt/ekle).

---

## 1) Test ve kalite

Amaç: Oyunu açıp denemek, kırık şeyleri **kanıtla** (ekran görüntüsü, Console metni) listelemek.
Bu iş şu an kimsede yok; kodun hiçbiri Unity'de derlenip denenmedi (KURULUM.md başında yazıyor).

### İlk gün (kurulum testi)
1. Repoyu klonla, Unity 6 (URP) ile aç. Açılışta Console'da **kırmızı hata** varsa hepsini kopyala, `Belgeler/hatalar/ILK_ACILIS.md` dosyasına yapıştır.
2. KURULUM.md "HIZLI YOL": menüden **Oyun > Test Sahnesini Kur**. Çalıştı mı, hata verdi mi?
3. KURULUM.md bölüm 7 "Test listesi"ndeki her maddeyi sırayla dene. Her madde için **geçti / kaldı / denenemedi** yaz.

### Her yeni sürümde (düzenli test)
- Test listesini baştan çalıştır (hareket, saldırı kombosu, kaçınma, element gücü, diyalog, kaydet/devam et, duraklat).
- Yeni eklenen modelleri/sahneleri aç: ölçek, yön, dokusu pembe mi, boşluk/çakışma var mı.
- Kamera: duvarların arkasında kalıyor mu, karakter ekrandan çıkıyor mu.
- Performans: ekibin **en zayıf bilgisayarında** (RTX 3050 4 GB) Game görünümünde Stats penceresini aç, FPS ve Batches/Tris sayısını not et. 60 FPS altındaysa hangi sahnede olduğunu yaz.
- Kaydet > çık > Devam Et: aynı yerde ve aynı bayraklarla mı dönüyor?

### Hata raporu şablonu (her hata için bir kayıt)
```
Başlık: (tek cümle) Örn: Kaçınma sırasında karakter duvara gömülüyor
Sürüm/dal/commit: 
Nerede: (sahne, konum)
Adımlar: 1) ... 2) ... 3) ...
Beklenen: 
Olan: 
Console hatası: (kopyala-yapıştır, ekran görüntüsü değil)
Ekran görüntüsü / video: 
Sıklık: her seferinde / ara sıra
Önem: Oyunu durdurur / Rahatsız eder / Küçük
```
Hataları GitHub'da **Issues** sekmesinde aç (etiket: `hata`). Aynı hatayı iki kez açmadan önce listeye bak.

### Kalite kapısı (bir şey `main`'e girmeden)
- [ ] Unity'de açılıyor, Console'da yeni kırmızı hata yok
- [ ] Test listesi bozulmadı
- [ ] `.meta` dosyaları commit'te
- [ ] Yeni dosya yoksa Assets dışına koyulmuş (ham model, büyük dosya)
- [ ] Lisansı belli (CC0 / kendi üretimimiz); kaynak yazılı

Dürüst not: Bu listeyi ben yazdım, Unity'de çalıştırıp doğrulamadım. Çıkan hatalar listeyi değiştirir, güncelle.

---

## 2) Muzaffer ile aynı iş (kod + Claude)

Abdullah da Muzaffer gibi Claude ile kod yazar. Çakışmayı önlemek için **iş bölümü**:

| Kimde | Konu |
|---|---|
| Muzaffer + Claude | Derleme hatalarını düzelt, oyuncu ölümü/yeniden doğma |
| **Abdullah + Claude** | Düşman NavMesh (kovalama/devriye), Animation Event ile vuruş zamanlaması |

Kurallar (çakışmayı önler):
1. **Her iş kendi dalında:** `isim/konu` (örn. `abdullah/dusman-navmesh`). `main`'e doğrudan yazma, Pull Request aç.
2. **Aynı dosyayı aynı anda iki kişi değiştirmesin.** Başlamadan önce Issues'a "şu dosyaları değiştireceğim" yaz. Çakışırsa konuşun.
3. Claude'a verirken: önce ilgili `.cs` dosyalarını yapıştır, hata varsa Console metnini ekle, "ne istiyorum, ne bekliyorum" yaz.
4. Claude'un verdiği kodu önce Unity'de **dene**, Console temiz mi bak, sonra commit at. Denemeden PR açma.
5. Yeni skript eklediğinde `.meta` dosyasıyla birlikte commit et.
6. Önce küçük başla: bir düşman, bir davranış, çalışınca genişlet.

### İlk iki görev
- **Düşman NavMesh:** `SimpleEnemy` oyuncuyu NavMeshAgent ile kovalasın, menzile girince saldırsın. TestOdasi'nda bir düşmanla dene.
- **Vuruş zamanlaması:** `PlayerMeleeAttack` vuruşu animasyonun doğru karesinde (Animation Event) uygulasın. Animasyon henüz yoksa önce zamanlayıcıyla taslak yap.

### Öğrenmen gerekenler (sırayla)
1. Git: dal aç, commit at, PR aç
2. Unity: sahne, GameObject, bileşen, prefab, Inspector'da alan bağlama
3. Console hatası okumak: dosya adı, satır numarası
4. C#'ı **okuyabilmek** (yazmak şart değil): değişken, fonksiyon, sınıf, `Update`

Test + kod aynı kişide olunca: **kendi yazdığın kodu kendin test etme**. Kendi PR'ını bir başkası (Muzaffer) açıp denesin.
