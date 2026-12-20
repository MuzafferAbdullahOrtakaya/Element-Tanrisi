# Graph Report - element-tanrisi  (2026-12-20)

## Corpus Check
- 285 files · ~87,376 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 171 file(s) not represented in the graph (top: .fbx 84, .bin 17, .gltf 17)
- WARNING: 171 of 456 files seen (38%) have no supported extractor and are missing from this graph entirely. It may look complete while representing only part of the codebase.

## Summary
- 1279 nodes · 3787 edges · 65 communities (34 shown, 31 thin omitted)
- Extraction: 95% EXTRACTED · 5% INFERRED · 0% AMBIGUOUS · INFERRED: 199 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Community Hubs (Navigation)
- Oyuncu-kamera-can cekirdegi
- Doku uretim betikleri (dokular.py)
- C# dosya dugumleri (Combat/Core)
- Bolum 1 testi
- SesYoneticisi (ses)
- ProceduralHumanoid animasyon
- Izometrik kamera
- Diyalog + sahne araclari
- modeller.py (Blender)
- TestKaydedici
- Karakter malzemeleri (Blender)
- sokak.py (sokak modelleri)
- Yakin dovus (PlayerMeleeAttack)
- Kucuk kume 14
- Kucuk kume 15
- Kucuk kume 16
- Kucuk kume 17
- Kucuk kume 18
- Kucuk kume 19
- Kucuk kume 20
- Kucuk kume 21
- Kucuk kume 22
- Kucuk kume 23
- Kucuk kume 24
- Kucuk kume 25
- Kucuk kume 26
- Kucuk kume 27
- Kucuk kume 28
- Kucuk kume 30
- Kucuk kume 31
- Kucuk kume 32
- Kucuk kume 33
- Kucuk kume 34
- Kucuk kume 35
- Kucuk kume 36
- Kucuk kume 37
- Kucuk kume 38
- Kucuk kume 39
- Kucuk kume 40
- Kucuk kume 41
- Kucuk kume 42
- Kucuk kume 43
- Kucuk kume 44
- Kucuk kume 45
- Kucuk kume 46
- Kucuk kume 47
- Kucuk kume 48
- Kucuk kume 50
- Kucuk kume 51
- Kucuk kume 52
- Kucuk kume 53

## God Nodes (most connected - your core abstractions)
1. `KurulumAraci` - 137 edges
2. `Bolum1Yonetici` - 104 edges
3. `InsanAnimator` - 95 edges
4. `GameCore` - 57 edges
5. `Health` - 50 edges
6. `B1` - 48 edges
7. `ProceduralHumanoid` - 45 edges
8. `PlayerMotor` - 43 edges
9. `TestKaydedici` - 41 edges
10. `IsometricCameraFollow` - 37 edges

## Surprising Connections (you probably didn't know these)
- `Antik CC0 modeller: Poly Haven, 3TD, OGA` --candidate_assets_for--> `Element Tanrisi (oyun)`  [INFERRED]
  HamModeller/Antik/KAYNAKLAR_VE_LISANSLAR.txt → README.md
- `Karakterler_CC0: Spartali, gladyator, Quaternius RPG, sovalye, iskelet` --candidate_assets_for--> `Element Tanrisi (oyun)`  [INFERRED]
  HamModeller/Karakterler_CC0/README.md → README.md
- `Karakter malzeme renkleri (Lykiay, Anka, Alexander, Cete)` --defines_character_colors_for--> `Element Tanrisi (oyun)`  [INFERRED]
  Assets/_Project/Art/Models/Karakterler/karakter_malzemeleri.txt → README.md
- `RTX 2050 performans notlari` --constrains--> `Element Tanrisi (oyun)`  [INFERRED]
  Belgeler/KURULUM.md → README.md
- `Ekip is bolumu` --plans_work_for--> `Element Tanrisi (oyun)`  [EXTRACTED]
  Belgeler/KURULUM.md → README.md

## Import Cycles
- None detected.

## Communities (65 total, 31 thin omitted)

### Community 0 - "Oyuncu-kamera-can cekirdegi"
Cohesion: 0.08
Nodes (9): Bolum1Yonetici, Bitti, Durum, Satir, TestModu, KalabalikYolu, NpcYurutucu, Hareketli (+1 more)

### Community 1 - "Doku uretim betikleri (dokular.py)"
Cohesion: 0.06
Nodes (66): cobblestone(), dirt(), normal_from_height(), periodic_noise(), plaster(), save(), tile(), wood() (+58 more)

### Community 2 - "C# dosya dugumleri (Combat/Core)"
Cohesion: 0.05
Nodes (7): DerlemeIsareti, GokYazisiHarfleri, GameCore, Hikaye bayraklari (element_ates ...), Hizli kurulum: Oyun > Test Sahnesini Kur, _Systems prefab, TestOdasi sahnesi

### Community 3 - "Bolum 1 testi"
Cohesion: 0.05
Nodes (6): Bolum1Testi, KarakterAraci, OnizlemeAraci, TestAraci, TestKaydiAraci, Enabled

### Community 4 - "SesYoneticisi (ses)"
Cohesion: 0.07
Nodes (7): SesYoneticisi, Instance, Ses, SystemsBootstrap, Line, SpawnPoint, Id

### Community 5 - "ProceduralHumanoid animasyon"
Cohesion: 0.11
Nodes (10): ProceduralHumanoid, Act, Cast, Dodge, None, Strike, Swing, WindUp (+2 more)

### Community 6 - "Izometrik kamera"
Cohesion: 0.10
Nodes (6): IsometricCameraFollow, Target, SceneLoader, Instance, IsLoading, ScreenFader

### Community 9 - "modeller.py (Blender)"
Cohesion: 0.11
Nodes (20): bevel_verts(), blade(), box(), column(), crest(), cylinder_between(), empty(), fan_cap() (+12 more)

### Community 10 - "TestKaydedici"
Cohesion: 0.15
Nodes (4): TestKaydedici, Active, Folder, Now

### Community 11 - "Karakter malzemeleri (Blender)"
Cohesion: 0.10
Nodes (13): build_character(), arm_dist(), hairline(), in_top(), is_scalp(), joint(), spec_pos(), build_mesh_object() (+5 more)

### Community 12 - "sokak.py (sokak modelleri)"
Cohesion: 0.14
Nodes (18): build_all(), dolap(), duvar_bahce_into(), ev_tek(), export(), gable_house(), kapi(), kilic() (+10 more)

### Community 13 - "Yakin dovus (PlayerMeleeAttack)"
Cohesion: 0.13
Nodes (9): PlayerMeleeAttack, IsAttacking, PlayerMotor, CanAct, Current, IsDodging, IsGrounded, Speed01 (+1 more)

### Community 14 - "Kucuk kume 14"
Cohesion: 0.08
Nodes (21): VitrinYuruyucu, InsanPoz, Bagiran, DizCokmus, Isaret, Konusma, Korkmus, KovaTasiyan (+13 more)

### Community 16 - "Kucuk kume 16"
Cohesion: 0.11
Nodes (8): bosAnimator, InsanAnimator, BodyRotation, ModelRoot, OluMu, Poz, Silahli, Speed

### Community 17 - "Kucuk kume 17"
Cohesion: 0.15
Nodes (5): GokYazisi, Harf, Oynuyor, KusSurusu, Kus

### Community 18 - "Kucuk kume 18"
Cohesion: 0.14
Nodes (10): ElementType, Ates, Hava, None, Su, Toprak, PlayerElementPowers, Power (+2 more)

### Community 20 - "Kucuk kume 20"
Cohesion: 0.13
Nodes (14): ages(), clear_scene(), export_character(), load_base(), macro_list(), main(), material(), pose_for_preview() (+6 more)

### Community 21 - "Kucuk kume 21"
Cohesion: 0.23
Nodes (5): Builder, duvar_bahce(), ev_iki(), kuyu(), pazar_tezgahi()

### Community 22 - "Kucuk kume 22"
Cohesion: 0.13
Nodes (7): Health, Current, IsDead, Max, Normalized, PlayerDeathHandler, HitFlash

### Community 23 - "Kucuk kume 23"
Cohesion: 0.18
Nodes (10): InputReader, AbilityPressed, AttackPressed, DodgePressed, Instance, InteractPressed, NextElementPressed, PausePressed (+2 more)

### Community 24 - "Kucuk kume 24"
Cohesion: 0.15
Nodes (5): Interactable, PromptText, PromptWorldPosition, PlayerInteractor, Current

### Community 27 - "Kucuk kume 27"
Cohesion: 0.20
Nodes (3): Atmosfer, Simdiki, AtmosferAyari

### Community 28 - "Kucuk kume 28"
Cohesion: 0.16
Nodes (7): GameManager, Flags, Instance, MainMenuScene, PlayTime, State, StateChangedFrame

### Community 32 - "Kucuk kume 32"
Cohesion: 0.20
Nodes (4): CanInteract, SceneDoor, FlagCondition, StoryTrigger

### Community 34 - "Kucuk kume 34"
Cohesion: 0.18
Nodes (6): DialogueManager, Instance, IsActive, IsLineComplete, LineIndex, VisibleCharacters

### Community 37 - "Kucuk kume 37"
Cohesion: 0.23
Nodes (4): AtesParilti, KiyafetCesidi, StoneTabletGlow, Symbol

### Community 41 - "Kucuk kume 41"
Cohesion: 0.25
Nodes (3): HitStop, Runner, TestSesKaydedici

### Community 42 - "Kucuk kume 42"
Cohesion: 0.33
Nodes (4): SaveData, Counter, SaveSystem, FilePath

### Community 43 - "Kucuk kume 43"
Cohesion: 0.22
Nodes (8): GameState, Boot, Cutscene, Dialogue, Loading, MainMenu, Paused, Playing

### Community 45 - "Kucuk kume 45"
Cohesion: 0.25
Nodes (9): Antik CC0 modeller: Poly Haven, 3TD, OGA, Karakterler_CC0: Spartali, gladyator, Quaternius RPG, sovalye, iskelet, Element Tanrisi (oyun), HamModeller (Assets disi, Unity almaz), Karakter malzeme renkleri (Lykiay, Anka, Alexander, Cete), Ekip is bolumu, RTX 2050 performans notlari, Ekip kurallari: main yok, PR, .meta, public repo (+1 more)

### Community 47 - "Kucuk kume 47"
Cohesion: 0.43
Nodes (5): YaziTipleri, Baslik, Govde, Italik, Kalin

### Community 48 - "Kucuk kume 48"
Cohesion: 0.25
Nodes (8): Act, Cast, Dodge, None, Story, Strike, Swing, WindUp

### Community 50 - "Kucuk kume 50"
Cohesion: 0.29
Nodes (7): Mode, Chase, Dead, Idle, Recover, Stagger, WindUp

### Community 51 - "Kucuk kume 51"
Cohesion: 0.33
Nodes (6): InsanHareketi, Itme, Kalkis, Omuzlama, Tekme, Tirmanma

## Knowledge Gaps
- **114 isolated node(s):** `Instance`, `Target`, `None`, `Ates`, `Su` (+109 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 285 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **31 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `KurulumAraci` connect `Kucuk kume 19` to `C# dosya dugumleri (Combat/Core)`, `Bolum 1 testi`, `KurulumAraci sahne kurulumu`, `Diyalog + sahne araclari`, `Kucuk kume 15`, `Kucuk kume 26`, `Kucuk kume 27`, `Kucuk kume 29`, `Kucuk kume 31`, `Kucuk kume 38`, `Kucuk kume 46`?**
  _High betweenness centrality (0.184) - this node is a cross-community bridge._
- **What connects `Instance`, `Target`, `None` to the rest of the system?**
  _114 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Oyuncu-kamera-can cekirdegi` be split into smaller, more focused modules?**
  _Cohesion score 0.07970375595133133 - nodes in this community are weakly interconnected._
- **Why does `Bolum1Yonetici` connect `Oyuncu-kamera-can cekirdegi` to `C# dosya dugumleri (Combat/Core)`, `Bolum 1 testi`, `SesYoneticisi (ses)`, `Izometrik kamera`, `KurulumAraci sahne kurulumu`, `Yakin dovus (PlayerMeleeAttack)`, `Kucuk kume 14`, `Kucuk kume 15`, `Kucuk kume 16`, `Kucuk kume 17`, `Kucuk kume 27`, `Kucuk kume 28`, `Kucuk kume 30`, `Kucuk kume 31`, `Kucuk kume 38`, `Kucuk kume 41`?**
  _High betweenness centrality (0.135) - this node is a cross-community bridge._
- **Should `Doku uretim betikleri (dokular.py)` be split into smaller, more focused modules?**
  _Cohesion score 0.05554575912537471 - nodes in this community are weakly interconnected._
- **Why does `InsanAnimator` connect `Kucuk kume 16` to `Oyuncu-kamera-can cekirdegi`, `C# dosya dugumleri (Combat/Core)`, `Bolum 1 testi`, `SesYoneticisi (ses)`, `ProceduralHumanoid animasyon`, `KurulumAraci sahne kurulumu`, `Yakin dovus (PlayerMeleeAttack)`, `Kucuk kume 14`, `Kucuk kume 15`, `Kucuk kume 18`, `Kucuk kume 22`, `Kucuk kume 33`, `Kucuk kume 36`, `Kucuk kume 39`, `Kucuk kume 40`, `Kucuk kume 41`, `Kucuk kume 48`, `Kucuk kume 49`, `Kucuk kume 51`, `Kucuk kume 52`?**
  _High betweenness centrality (0.124) - this node is a cross-community bridge._
- **Should `C# dosya dugumleri (Combat/Core)` be split into smaller, more focused modules?**
  _Cohesion score 0.05442329227323628 - nodes in this community are weakly interconnected._