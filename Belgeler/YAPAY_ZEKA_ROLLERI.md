# Yapay Zekâ Görev Dağılımı

Üç yapay zekâ kullanıyoruz. Her biri **tek bir işten** sorumlu; başkasının alanına girmez.
Her araç kendi sahibinin bilgisayarında, **kendi resmî uygulamasıyla ve kendi aboneliğiyle** çalışır.
Hesaplar paylaşılmaz, proxy/aracı programlarla dışarı açılmaz.

| Yapay zekâ | Araç | Kimin hesabı | Alanı | Talimat dosyası |
|---|---|---|---|---|
| Claude | Claude Code | Abdullah | Kod, Unity, Blender betikleri, teknik belge | `CLAUDE.md` |
| GPT | Codex CLI / ChatGPT | Halit | Hikâye, diyalog, karakter tarifi, metinler | `AGENTS.md` |
| Gemini | Gemini CLI / Gemini uygulaması (Nano Banana) | (belirlenecek) | 2D görsel, konsept, doku | `GEMINI.md` |

İnsanlar: Halit senaryo onayı, Hasan ortam, Yusuf karakter/3D, Mehmet ses, Abdullah test ve kod onayı, Muzaffer genel yön.

## Ortak ekran: GitHub Issues

Her iş bir **issue**'dur. Etiketler:

- `gorev:claude`, `gorev:gpt`, `gorev:gemini`: işi şu an kim yapacak
- `onay-bekliyor`: yapay zekâ bitirdi, sorumlu insan bakacak
- `tamam`: onaylandı

Bir yapay zekâ işini bitirince issue'ya **yorum** olarak şunları yazar: ne yaptı, hangi dosyaları ekledi, sıradaki adım kimin.
Sonra etiketi `onay-bekliyor` yapar. İnsan onaylayınca bir sonraki yapay zekânın etiketini koyar.

## Standart akış: yeni karakter

1. **GPT:** Karakter tarifini yazar (`Uretim/Tarifler/<Ad>.md`). → Halit onaylar.
2. **Gemini:** Tariften önden/yandan/arkadan A-pozu görselleri üretir (`Uretim/Gorseller/<Ad>/`). → Yusuf onaylar.
3. **İnsan (Yusuf):** Görselden 3D (Tripo/Meshy) ve iskelet/animasyon (Mixamo) yapar; FBX'i `Uretim/HamModeller/` içine koyar.
4. **Claude:** Modeli `Assets/_Project/Art/Models/Karakterler/` içine alır, malzeme/iskelet ayarlarını ve kurulum aracını günceller, sahneye bağlar. → Abdullah Unity'de test eder.

## Standart akış: yeni doku (duvar, zemin, kiremit)

1. **Gemini:** Kenarları birleşen (seamless) doku üretir → `Uretim/Gorseller/Dokular/`.
2. **Claude:** Normal map üretir, `Assets/_Project/Art/Textures/` içine `T_<Ad>.png` olarak koyar, malzemelere bağlar.

## Standart akış: diyalog

1. **GPT:** Sahne diyaloğunu `Uretim/Diyaloglar/<Bolum>_<Sahne>.md` biçiminde yazar. → Halit onaylar.
2. **Claude:** Oyuna (DialogueData / Bölüm yöneticisi) aktarır.
3. **Mehmet:** Gerekirse seslendirir, WAV'ları `Assets/_Project/Audio/` içine koyar.

## Altın kurallar

1. Kodu yalnızca Claude yazar. GPT/Gemini kod önerirse **fikir** olarak issue'ya yazılır, Claude uygular.
2. Görselleri yalnızca Gemini üretir; stil `Belgeler/STIL.md`'den alınır.
3. Hikâye ve oyuncunun okuyacağı metinleri yalnızca GPT yazar, son söz Halit'te.
4. Kimse başkasının klasörüne yazmaz (aşağıdaki tablo).
5. Her yapay zekâ işe başlamadan önce kendi talimat dosyasını ve `Belgeler/STIL.md`'yi okur.

| Klasör | Yazan |
|---|---|
| `Assets/_Project/Scripts/`, `Blender/`, `Belgeler/KURULUM.md` | Claude |
| `Assets/_Project/Art/`, `Assets/_Project/Audio/` | Claude (insanların ürettiği dosyaları yerleştirir) |
| `Uretim/Tarifler/`, `Uretim/Diyaloglar/` | GPT |
| `Uretim/Gorseller/` | Gemini |
| `Uretim/HamModeller/` | İnsanlar (Tripo/Meshy/Mixamo çıktısı) |
