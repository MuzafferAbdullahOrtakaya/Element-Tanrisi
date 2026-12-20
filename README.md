# Element Tanrısı

Unity ile yapılan 2.5D izometrik, hikâye odaklı bir oyun. Antik Sparta/Yunan mitolojisi havasında, dört element ve kılıç dövüşü üzerine kurulu. Kod C#, ekip iletişimi Türkçe.

- Motor: Unity 6 (6000.7), URP, Input System, TextMeshPro
- Görsel his: karanlık, sade atmosfer ve izometrik kamera

## Klasör yapısı

```
Assets/_Project/          Oyunun bütün içeriği (Unity bu klasörü okur)
  Scripts/                C# kodu: Core, Player, Combat, Story, UI, Visuals, Editor ...
  Art/Models/             FBX modeller (Karakterler/, Sokak/ ve sahne eşyaları)
  Art/Textures/           Dokular (PNG)
  Art/Shaders/            Özel shader'lar
  Audio/                  Efekt, Müzik ve Ortam sesleri (WAV)
  Resources/Fontlar/      Yazı tipleri ve lisansları (SIL OFL 1.1)
Blender/                  Modelleri, dokuları ve sesleri üreten Python (bpy) betikleri + .blend
Belgeler/KURULUM.md       Unity'de kurulum ve editör menüleri rehberi
```

`Blender/` ve `Belgeler/` klasörleri `Assets` dışında olduğu için Unity bunları içeri almaz.

## Projeyi açmak

1. Unity Hub ile Unity 6 (URP) kurulu olsun.
2. Repoyu klonlayın. Kendi Unity projenizin içinde `Assets/_Project` klasörü olacak şekilde birleştirin (ya da bu repoyu proje kökü olarak kullanın).
3. Unity kodu derlesin, sonra üst menüden **Oyun > Test Sahnesini Kur**.
4. Ayrıntılı adımlar: [Belgeler/KURULUM.md](Belgeler/KURULUM.md)

## Ekip için kurallar

- Doğrudan `main`'e yazmayın: kendi dalınızı açın, Pull Request ile birleştirin.
- Unity'nin `.meta` dosyalarını her zaman dosyanın yanında commit edin (yoksa sahnelerdeki bağlantılar kopar).
- `Library/`, `Temp/`, `Logs/`, `obj/`, `UserSettings/` repoya girmez (`.gitignore` hallediyor).
- Repo herkese açık (public): şifre, API anahtarı, kişisel bilgi asla eklemeyin.
- Hazır paket (Asset Store) eklerken lisansının açık repoda paylaşıma izin verdiğine bakın.

## Büyük dosyalar (Git LFS)

Şu an en büyük dosya yaklaşık 3,5 MB (WAV) ve toplam boyut ~54 MB; GitHub'ın dosya başına 100 MB sınırının çok altında, bu yüzden Git LFS kullanılmıyor. Yüksek çözünürlüklü dokular, uzun sesler veya 50 MB üstü `.blend`/`.fbx` dosyaları gelmeye başlarsa `git lfs track "*.fbx" "*.wav" "*.png" "*.blend"` ile LFS'e geçilmeli (GitHub'ın ücretsiz LFS kotası sınırlı).

## Lisanslar ve kaynaklar

- Yazı tipleri: Marcellus ve Crimson Text, SIL Open Font License 1.1 (lisans metinleri `Resources/Fontlar/` içinde).
- Karakter tabanı: MakeHuman topluluğunun CC0 1.0 verisi (github.com/makehumancommunity/mpfb2), `Blender/insanlar.py` ile işlenir.
- Diğer model, doku ve sesler ekibin kendi betikleriyle üretildi.
