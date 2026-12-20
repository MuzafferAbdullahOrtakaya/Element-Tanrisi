# Oyun Çekirdeği v0.1: Kurulum Rehberi

Bu klasördeki 28 C# dosyası, oyunun konseptten bağımsız çekirdeğidir ve "Element Tanrısı" senaryosu için yakın dövüş + element gücü temeli içerir.
**Önemli:** Bu dosyalar Unity'de derlenerek denenmedi (yazıldığı ortamda Unity yok). İlk açılışta hata çıkarsa Console'daki mesajı Claude'a gönderin.

Varsayımlar: Unity 6 LTS, URP şablonu, Input System paketi, TextMeshPro, klavye + gamepad.

## HIZLI YOL (önerilen)
1. Unity'de proje açıkken `Assets/_Project` klasörü içeride olsun (Unity kodu derler, alttaki çubuk dönmeyi bitirsin).
2. Window > TextMeshPro > **Import TMP Essential Resources** (bir kere).
3. Üst menü > **Oyun > Test Sahnesini Kur**. Araç katmanları, _Systems prefabını, MainMenu ve TestOdasi sahnelerini kendisi kurar.
4. Açılan TestOdasi sahnesinde **Play**.
Aşağıdaki elle kurulum adımları, aracın ne yaptığını anlamak veya elle kurmak isteyenler içindir.

## 1. Proje ayarları
1. Unity Hub > New Project > **Universal 3D (URP)**.
2. Edit > Project Settings > Player > Other Settings > **Active Input Handling = Input System Package (New)** (veya Both). Unity yeniden başlar.
3. Window > Package Manager: **Input System** yüklü olmalı (URP şablonunda genelde hazır gelir).
4. Window > TextMeshPro > **Import TMP Essential Resources**.
5. Tags & Layers: `Player` tag'i zaten var. Yeni katmanlar ekleyin: **Interactable** (8), **Enemy** (9).

## 2. Dosyaları kopyala
Bu klasördeki `Assets` klasörünü projenizin kök klasörüne kopyalayın (mevcut Assets ile birleşir). Yapı:
```
Assets/_Project/
  Scripts/Core      GameManager, GameState, SystemsBootstrap
  Scripts/Input     InputReader
  Scripts/Player    PlayerMotor, PlayerInteractor
  Scripts/Combat    Health, PlayerMeleeAttack, PlayerElementPowers, SimpleEnemy, ElementType
  Scripts/Interaction Interactable
  Scripts/Dialogue  DialogueData, DialogueManager, DialogueUI
  Scripts/Story     StoryFlags, FlagCondition, StoryTrigger
  Scripts/Scenes    SceneLoader, SceneDoor, SpawnPoint
  Scripts/Save      SaveData, SaveSystem
  Scripts/UI        HUDController, PauseMenuUI, MainMenuUI, ScreenFader
  Scripts/Camera    IsometricCameraFollow
  Resources/        (_Systems.prefab buraya)
  Scenes/  Data/Dialogues/  Prefabs/  Art/  Audio/
```

## 3. _Systems prefabı (her sahnede otomatik oluşur)
Boş bir sahnede Hierarchy'de şunu kurun:
```
_Systems              GameManager, InputReader, SceneLoader, DialogueManager (+AudioSource, Play On Awake kapalı)
  EventSystem         EventSystem + Input System UI Input Module
  SystemsCanvas       Canvas (Screen Space - Overlay, Sort Order 50), Canvas Scaler (1920x1080, Match 0.5), Graphic Raycaster
    HUD               HUDController
      Gameplay        CanvasGroup  (HUDController > Gameplay Group)
        HealthBar     Image (Filled, Horizontal) -> Health Fill
        ElementText   TMP Text -> Element Text
      Prompt          Image (yarı saydam) + çocuğunda TMP Text -> Prompt Root / Prompt Text
      SavedToast      CanvasGroup + TMP "Kaydedildi" -> Saved Toast
    DialogueUI        DialogueUI
      Panel           Image (ekran altı, koyu) -> Panel
        SpeakerBox    Image + TMP (ad) -> Speaker Box / Speaker Text
        Body          TMP (metin) -> Body Text
        Continue      TMP "▼" -> Continue Indicator
    PauseMenu         PauseMenuUI
      Panel           Image + 4 Button (Devam, Kaydet, Ana Menü, Çık) -> alanlara bağla
    Fader             Image (siyah, tam ekran) + ScreenFader   (EN ALTTA olmalı)
```
- SceneLoader > Fader alanına `Fader` objesini sürükleyin.
- GameManager alanları: Main Menu Scene = `MainMenu`, First Gameplay Scene = `TestOdasi`, First Spawn Id = `Baslangic`.
- Kök objeyi `Assets/_Project/Resources/_Systems.prefab` olarak kaydedin, sonra sahneden silin. **Hiçbir sahnede _Systems veya EventSystem bulunmasın.**

## 4. MainMenu sahnesi
1. `Assets/_Project/Scenes/MainMenu.unity` oluşturun.
2. Canvas ekleyin; Unity'nin otomatik eklediği **EventSystem'i silin**.
3. Canvas'a MainMenuUI ekleyin; Yeni Oyun, Devam Et, Çık butonlarını bağlayın.

## 5. TestOdasi sahnesi (gri kutu)
1. `TestOdasi.unity` oluşturun. Zemin: Plane (Scale 5,1,5).
2. **Player:** Capsule oluşturun, adı `Player`, Tag = Player. Capsule Collider'ı silin. Ekleyin: PlayerMotor (CharacterController otomatik gelir: Height 1.8, Radius 0.35, Center Y 0.9), PlayerInteractor (Interactable Mask = Interactable), Health (Destroy Delay On Death = -1; On Death'e _Systems değil, sahnede olmadığı için şimdilik boş bırakın), PlayerMeleeAttack (Hit Mask = Enemy), PlayerElementPowers (Hit Mask = Enemy).
3. **Main Camera:** IsometricCameraFollow ekleyin (Target = Player).
4. **SpawnPoint:** boş obje `Spawn_Baslangic`, SpawnPoint, Id = `Baslangic`.
5. **Etkileşim testi:** Cube, Layer = Interactable, Interactable ekleyin, Dialogue alanına bir diyalog verin (adım 6).
6. **Diyalog:** Project > sağ tık > Create > Oyun > Diyalog. 2-3 satır yazın. Set Flags On End = `element_ates` yazarsanız diyalog bitince Ateş gücü açılır (Q ile test).
7. **Düşman testi:** Capsule `Eskiya_Test`, Layer = Enemy, Capsule Collider'ı silin, SimpleEnemy ekleyin (Health ve CharacterController otomatik gelir).
8. **Hikaye tetikleyici:** boş obje + Box Collider + StoryTrigger (Is Trigger otomatik açılır), Once Flag = `test_tetik`, bir diyalog verin.
9. Işık: kamera-ışık belgesindeki tek Directional Light ayarı.

## 6. Build Profiles
File > Build Profiles > Scene List: `MainMenu` (0), `TestOdasi` (1).

## 7. Test listesi
- MainMenu'den Play: Yeni Oyun > kararma > TestOdasi'nda Spawn noktasında doğma.
- WASD ekranın yönüne göre hareket, Shift koşma, Boşluk zıplama (basılı tut = yüksek), Ctrl/C kaçınma. Koşarken ve inişte ayak altından toz kalkar.
- Küpe yaklaş: "[E] İncele" çıkar, E ile diyalog; E/Boşluk/tık ile ilerler.
- Sol tık / J: 3 vuruşluk kombo, düşman 100 canla ~6 vuruşta ölür.
- Diyalogda `element_ates` açıldıysa Q: çevre patlaması, kamera sarsılır, HUD'da "Ateş".
- Esc: duraklat, Kaydet, Ana Menü > Devam Et ile aynı yere dönülür.
- TestOdasi'nda doğrudan Play de çalışmalı (sistemler kendiliğinden gelir).

## Kontroller
| Eylem | Klavye/Fare | Gamepad |
|---|---|---|
| Hareket | WASD / Oklar | Sol analog |
| Koş | Sol Shift | RT |
| Saldırı | Sol tık / J | X (Kare) |
| Zıpla | Boşluk | A (Çarpı; yakında etkileşilecek bir şey yoksa) |
| Kaçınma | Sol Ctrl / C | B (Daire) |
| Element gücü | Sağ tık / Q | Y (Üçgen) |
| Element değiştir | Tab | RB |
| Etkileşim | E | A (Çarpı) |
| Duraklat | Esc | Start |

## Hikaye bayrakları (öneri)
`element_ates`, `element_su`, `element_hava`, `element_toprak` güçleri açar. Bölüm bayrakları: `b1_anka_kurtarildi`, `b2_sparta_varildi` gibi küçük harf, Türkçe karaktersiz.

## RTX 2050 notları
- Fizik sorguları NonAlloc, etkileşim taraması 0,1 sn'de bir; kare başı çöp (GC) üretimi yok denecek kadar az.
- Sahneler Single modda yüklenir; eski sahnenin dokuları bellekten atılır.
- Element efektleri için partikül sayısını düşük tutun (efekt başına ≤ 200 partikül, gölge yok).

## Sıradaki işler (rollere göre)
- **Muzaffer + Claude:** derleme hatalarını düzelt, oyuncu ölümü/yeniden doğma, düşman NavMesh, Animation Event ile vuruş zamanlaması.
- **Halit:** Bölüm 1 diyaloglarını DialogueData olarak yazmak; HUD/menü görsel tasarımı.
- **Hasan:** Sparta/ev gri kutu ortam kiti (Blender), yanan ev sahnesi.
- **Yusuf:** Lykiay karakter modeli + rig; Idle/Run/Attack×3/Dodge animasyonları (Animator parametreleri: Attack, Combo; yürüme için Speed bağlantısı sonra eklenecek).
- **Abdullah:** TestOdasi'nı kurup RTX 2050'de test etmek, hataları listelemek.
- **Mehmet:** kılıç vuruş/adım sesleri, Bölüm 1 seslendirme denemesi (DialogueData > Voice).
