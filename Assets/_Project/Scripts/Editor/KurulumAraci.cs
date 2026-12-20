// Dosya: Assets/_Project/Scripts/Editor/KurulumAraci.cs
// Objeye eklenmez. "Editor" klasöründe olduğu için sadece Unity editöründe çalışır, oyuna girmez.
// Kullanım: Unity üst menü > Oyun > Test Sahnesini Kur
// Görev: Tek tıkla oynanabilir test sahnesini kurar:
//   - Interactable ve Enemy katmanları, örnek diyaloglar
//   - Art/Models içindeki Blender FBX'lerinin içe aktarma ayarları ve malzemeleri (URP Lit)
//   - Partikül malzemeleri, efekt prefabları (vuruş kıvılcımı/kan, ateş patlaması, mangal ateşi)
//   - Sis, ay ışığı, ortam ışığı ve post-processing (bloom, vinyet, ton eşleme)
//   - _Systems prefabı (yöneticiler + HUD + diyalog + duraklatma + kararma)
//   - MainMenu ve TestOdasi (Sparta avlusu) sahneleri, Build Profiles listesi
// Modeller yoksa eski gri kutu test odasını kurar. Tekrar çalıştırılırsa aynı dosyaların üzerine yazar.
using System.Collections.Generic;
using GameCore;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static partial class KurulumAraci
{
    private const string Root = "Assets/_Project";
    private const string ScenesDir = Root + "/Scenes";
    private const string ResourcesDir = Root + "/Resources";
    private const string DialoguesDir = Root + "/Data/Dialogues";
    private const string ArtDir = Root + "/Art";
    private const string ModelsDir = ArtDir + "/Models";
    private const string MaterialsDir = ArtDir + "/Materials";
    private const string TexturesDir = ArtDir + "/Textures";
    private const string ShaderPath = ArtDir + "/Shaders/Parcacik.shader";
    private const string VfxDir = Root + "/Prefabs/VFX";
    private const string SettingsDir = Root + "/Settings";
    private const string MainMenuPath = ScenesDir + "/MainMenu.unity";
    private const string TestRoomPath = ScenesDir + "/TestOdasi.unity";
    private const string Chapter1Path = ScenesDir + "/Bolum1_SuSatiyorum.unity";

    // Karakter modeli Unity'de ters bakıyorsa bunu 180 yapın.
    private const float ModelYaw = 0f;

    private static readonly Color FogColor = new Color(0.09f, 0.1f, 0.13f);

    private static readonly string[] CharacterModels = { "Lykiay", "Eskiya" };
    private static readonly string[] PropModels =
    {
        "Sutun", "Sutun_Kirik", "Sutun_Parca", "Kiris", "Alinlik", "Basamak", "Duvar",
        "Mangal", "Amfora", "Sandik", "Yazit", "Sancak", "Zemin_Tas"
    };

    private class Kit
    {
        public readonly Dictionary<string, Material> lit = new Dictionary<string, Material>();
        public Material flash, trail, fire, ring, blood, outerGround;
        public GameObject hitVfx, fireNova, brazierFire;
        public VolumeProfile profile;
    }

    [MenuItem("Oyun/Test Sahnesini Kur")]
    public static void Kur()
    {
        if (Resources.Load<TMP_Settings>("TMP Settings") == null)
        {
            EditorUtility.DisplayDialog("TextMeshPro eksik",
                "Önce üst menüden Window > TextMeshPro > Import TMP Essential Resources'a tıklayın, sonra bu menüyü tekrar çalıştırın.",
                "Tamam");
            return;
        }

        if (!PrepareOpenScenes()) return;

        CreateFolder(Root, "Scenes");
        CreateFolder(Root, "Resources");
        CreateFolder(Root, "Data");
        CreateFolder(Root + "/Data", "Dialogues");
        CreateFolder(Root, "Prefabs");
        CreateFolder(Root + "/Prefabs", "VFX");
        CreateFolder(Root, "Settings");
        CreateFolder(Root, "Art");
        CreateFolder(ArtDir, "Materials");

        int interactableLayer = EnsureLayer("Interactable");
        int enemyLayer = EnsureLayer("Enemy");
        if (interactableLayer < 0 || enemyLayer < 0)
        {
            EditorUtility.DisplayDialog("Katman eklenemedi", "Tags & Layers'ta boş katman yok. 8-31 arasında iki boş katman açın.", "Tamam");
            return;
        }

        DialogueData signDialogue = CreateDialogue("Ornek_Tabela", new[]
        {
            new DialogueData.Line { speaker = "", text = "Eski bir yazıt. Taşa dört sembol oyulmuş: ateş, su, hava ve toprak." },
            new DialogueData.Line { speaker = "Lykiay", text = "Ateş sembolü parlıyor... Avucumda bir sıcaklık var." },
            new DialogueData.Line { speaker = "", text = "Ateş gücü açıldı. Q veya sağ tık ile kullan." }
        }, new[] { "element_ates" });

        DialogueData triggerDialogue = CreateDialogue("Ornek_Tetik", new[]
        {
            new DialogueData.Line { speaker = "Lykiay", text = "Eşkıyalar! Avluya girmişler. Kılıcımı hazır tutsam iyi olur." }
        }, new string[0]);

        DialogueData alexanderDialogue = CreateDialogue("Bolum1_Alexander", new[]
        {
            new DialogueData.Line { speaker = "Alexander", text = "Bak sen, su satıcısı Lykiay. Bu sokaktan geçmenin bir bedeli var." },
            new DialogueData.Line { speaker = "Lykiay", text = "Testilerimi sattım, eve gidiyorum Alexander. Çekil yolumdan." },
            new DialogueData.Line { speaker = "Alexander", text = "Çocuklar! Bu su satıcısına sokağın kime ait olduğunu gösterin!" }
        }, new string[0]);
        DialogueData ankaDialogue = CreateDialogue("Bolum1_Anka", new[]
        {
            new DialogueData.Line { speaker = "Anka", text = "Lykiay! Yine mi testi taşıdın bütün gün? Ellerin yara içinde." },
            new DialogueData.Line { speaker = "Lykiay", text = "Bugün iyi sattım. Bu akşam karnımız doyar, Anka." },
            new DialogueData.Line { speaker = "Anka", text = "Alexander'ın adamları sokakta seni bekliyor. Dikkat et... bu gece içimde kötü bir his var." }
        }, new[] { "b1_anka" });
        DialogueData fireDialogue = CreateDialogue("Bolum1_YananEv", new[]
        {
            new DialogueData.Line { speaker = "", text = "Gökyüzü alevlerle kızıla boyanmış. Sokağın sonundaki ev yanıyor." },
            new DialogueData.Line { speaker = "Lykiay", text = "Anka! Anka içeride!" },
            new DialogueData.Line { speaker = "Anka", text = "Lykiay... beni bırak, kaç!" },
            new DialogueData.Line { speaker = "", text = "Alevlerin üstünde, gökyüzünde bir isim parlıyor: LYKIAY." }
        }, new[] { "b1_yanan_ev" });

        bool hasModels = AssetDatabase.LoadAssetAtPath<GameObject>(ModelsDir + "/Lykiay.fbx") != null;
        Kit kit = new Kit();

        try
        {
            EditorUtility.DisplayProgressBar("Element Tanrısı", "Malzemeler hazırlanıyor", 0.1f);
            SetupTextures();
            CreateMaterials(kit);

            if (hasModels)
            {
                EditorUtility.DisplayProgressBar("Element Tanrısı", "Modeller içe aktarılıyor", 0.3f);
                foreach (string model in CharacterModels) ConfigureModel(model, false, kit);
                foreach (string model in PropModels) ConfigureModel(model, true, kit);
            }

            EditorUtility.DisplayProgressBar("Element Tanrısı", "Efektler", 0.6f);
            CreateVfx(kit);
            kit.profile = CreateVolumeProfile();

            EditorUtility.DisplayProgressBar("Element Tanrısı", "Sahneler", 0.8f);
            BuildSystemsPrefab();
            BuildMainMenuScene();
            if (hasModels) BuildCourtyardScene(kit, signDialogue, triggerDialogue, interactableLayer, enemyLayer);
            if (hasModels) Bolum1Kur(kit, interactableLayer, enemyLayer);
            else BuildTestRoomScene(signDialogue, triggerDialogue, interactableLayer, enemyLayer);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MainMenuPath, true),
            new EditorBuildSettingsScene(TestRoomPath, true),
            new EditorBuildSettingsScene(Chapter1Path, hasModels)
        };

        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(hasModels ? Chapter1Path : TestRoomPath);

        SceneView view = SceneView.lastActiveSceneView;
        if (view != null)
        {
            view.LookAt(new Vector3(0f, 1f, 0f), Quaternion.Euler(40f, 45f, 0f), 18f);
            view.ShowNotification(new GUIContent("Kurulum tamam. Play'e basın."));
        }
        Debug.Log("KurulumAraci: Kurulum tamam" + (hasModels ? " (Sparta avlusu)." : " (modeller yok, gri kutu oda).") +
                  " WASD hareket, Shift koş, Boşluk kaçın, Sol tık saldır, E etkileşim, Q element, Esc duraklat.");
    }

    // Sadece bizim sahnelerimiz dışında kaydedilmemiş sahne varsa kullanıcıya sor.
    private static bool PrepareOpenScenes()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene s = SceneManager.GetSceneAt(i);
            if (s.isDirty && s.path != MainMenuPath && s.path != TestRoomPath && s.path != Chapter1Path)
            {
                return EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
            }
        }
        return true;
    }

    // ------------------------------------------------------------------ Doku ve malzemeler

    private static void SetupTextures()
    {
        foreach (string name in new[] { "T_YumusakDaire", "T_Halka", "T_Iz" })
        {
            TextureImporter ti = AssetImporter.GetAtPath(TexturesDir + "/" + name + ".png") as TextureImporter;
            if (ti == null) continue;
            ti.textureType = TextureImporterType.Default;
            ti.alphaSource = TextureImporterAlphaSource.FromInput;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.mipmapEnabled = true;
            ti.sRGBTexture = true;
            ti.SaveAndReimport();
        }
    }

    private static void CreateMaterials(Kit kit)
    {
        Color none = Color.black;
        AddLit(kit, "M_Ten", new Color(0.55f, 0.38f, 0.29f), 0f, 0.35f, none);
        AddLit(kit, "M_Bronz", new Color(0.66f, 0.45f, 0.21f), 0.35f, 0.55f, none);
        AddLit(kit, "M_Bronz_Koyu", new Color(0.32f, 0.22f, 0.13f), 0.3f, 0.4f, none);
        AddLit(kit, "M_Kirmizi", new Color(0.52f, 0.06f, 0.05f), 0f, 0.25f, none);
        AddLit(kit, "M_Deri", new Color(0.24f, 0.14f, 0.08f), 0f, 0.3f, none);
        AddLit(kit, "M_Kumas_Koyu", new Color(0.13f, 0.12f, 0.12f), 0f, 0.1f, none);
        AddLit(kit, "M_Eskiya_Kumas", new Color(0.26f, 0.2f, 0.15f), 0f, 0.12f, none);
        AddLit(kit, "M_Metal", new Color(0.82f, 0.82f, 0.84f), 0.5f, 0.75f, none);
        AddLit(kit, "M_Metal_Koyu", new Color(0.4f, 0.4f, 0.42f), 0.4f, 0.5f, none);
        AddLit(kit, "M_Ahsap", new Color(0.32f, 0.21f, 0.13f), 0f, 0.25f, none);
        AddLit(kit, "M_Goz", Color.black, 0f, 0.5f, new Color(1f, 0.9f, 0.7f) * 4f);
        AddLit(kit, "M_Goz_Eskiya", Color.black, 0f, 0.5f, new Color(1f, 0.4f, 0.1f) * 5f);
        AddLit(kit, "M_Tas", new Color(0.47f, 0.44f, 0.4f), 0f, 0.2f, none);
        AddLit(kit, "M_Tas_Zemin", new Color(0.31f, 0.3f, 0.29f), 0f, 0.42f, none);
        AddLit(kit, "M_Kil", new Color(0.52f, 0.28f, 0.15f), 0f, 0.3f, none);
        AddLit(kit, "M_Ates", new Color(0.2f, 0.05f, 0f), 0f, 0.2f, new Color(1f, 0.38f, 0.08f) * 6f);
        AddLit(kit, "M_Siyah", new Color(0.04f, 0.04f, 0.04f), 0f, 0.2f, none);
        AddLit(kit, "M_Sembol_Ates", new Color(0.1f, 0.09f, 0.08f), 0f, 0.3f, new Color(1f, 0.45f, 0.1f) * 0.25f);
        AddLit(kit, "M_Sembol_Su", new Color(0.1f, 0.09f, 0.08f), 0f, 0.3f, new Color(0.2f, 0.5f, 1f) * 0.25f);
        AddLit(kit, "M_Sembol_Toprak", new Color(0.1f, 0.09f, 0.08f), 0f, 0.3f, new Color(0.45f, 0.8f, 0.3f) * 0.25f);
        AddLit(kit, "M_Sembol_Hava", new Color(0.1f, 0.09f, 0.08f), 0f, 0.3f, new Color(0.75f, 0.9f, 1f) * 0.25f);
        kit.outerGround = LitMaterial("M_Zemin_Dis", new Color(0.07f, 0.07f, 0.08f), 0f, 0.1f, none);

        kit.flash = UnlitMaterial("M_Flash", new Color(2.5f, 2.4f, 2.2f, 1f));
        kit.fire = ParticleMaterial("M_Parcacik_Ates", "T_YumusakDaire", new Color(2.6f, 2.4f, 2.2f, 1f), true, 0.3f);
        kit.ring = ParticleMaterial("M_Parcacik_Halka", "T_Halka", new Color(2.2f, 2f, 1.8f, 1f), true, 0f);
        kit.trail = ParticleMaterial("M_KilicIzi", "T_Iz", new Color(2f, 1.9f, 1.7f, 1f), true, 0.1f);
        kit.blood = ParticleMaterial("M_Parcacik_Kan", "T_YumusakDaire", Color.white, false, 0.15f);
    }

    private static void AddLit(Kit kit, string name, Color color, float metallic, float smoothness, Color emission)
    {
        kit.lit[name] = LitMaterial(name, color, metallic, smoothness, emission);
    }

    private static Material LitMaterial(string name, Color color, float metallic, float smoothness, Color emission)
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        Material mat = LoadOrCreateMaterial(name, lit);
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        if (emission.maxColorComponent > 0f)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
        else
        {
            mat.DisableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.black);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material UnlitMaterial(string name, Color color)
    {
        Material mat = LoadOrCreateMaterial(name, Shader.Find("Universal Render Pipeline/Unlit"));
        mat.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // yumusak: parçacığın duvar/zemin ile kesiştiği yerde sönme mesafesi (m); yere yatık halkada 0
    private static Material ParticleMaterial(string name, string texture, Color color, bool additive, float yumusak = 0.4f)
    {
        Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        bool custom = shader != null && !ShaderUtil.ShaderHasError(shader);
        if (!custom)
        {
            Debug.LogWarning("KurulumAraci: GameCore/Parcacik shader'ı derlenemedi, URP Particles/Unlit kullanılıyor.");
            shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        }

        Material mat = LoadOrCreateMaterial(name, shader);
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexturesDir + "/" + texture + ".png"));
        mat.SetColor("_BaseColor", color);
        if (custom)
        {
            mat.SetFloat("_Additive", additive ? 1f : 0f);
            mat.SetFloat("_Yumusak", yumusak);
        }
        else
        {
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", additive ? 2f : 0f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", additive ? (float)UnityEngine.Rendering.BlendMode.One : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
        }
        mat.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material LoadOrCreateMaterial(string name, Shader shader)
    {
        string path = MaterialsDir + "/" + name + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (mat.shader != shader)
        {
            mat.shader = shader;
        }
        return mat;
    }

    // ------------------------------------------------------------------ Modeller

    private static void ConfigureModel(string name, bool isProp, Kit kit)
    {
        string path = ModelsDir + "/" + name + ".fbx";
        ModelImporter mi = AssetImporter.GetAtPath(path) as ModelImporter;
        if (mi == null)
        {
            Debug.LogWarning("KurulumAraci: model bulunamadı: " + path);
            return;
        }

        mi.globalScale = 1f;
        mi.useFileScale = true;
        mi.importCameras = false;
        mi.importLights = false;
        mi.importVisibility = false;
        mi.importBlendShapes = false;
        mi.importAnimation = false;
        mi.animationType = ModelImporterAnimationType.None;
        mi.isReadable = false;
        // Eşyalara çarpışma (mesh collider) üretilir; karakterlerde CharacterController var.
        mi.addCollider = isProp;
        // Karakterlerde Blender'daki yumuşak/köşeli yüzey ayarı korunur, eşyalarda açıya göre hesaplanır.
        mi.importNormals = isProp ? ModelImporterNormals.Calculate : ModelImporterNormals.Import;
        mi.normalSmoothingAngle = 40f;

        foreach (KeyValuePair<string, Material> pair in kit.lit)
        {
            mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), pair.Value);
        }
        mi.SaveAndReimport();
    }

    // ------------------------------------------------------------------ Efektler

    private static void CreateVfx(Kit kit)
    {
        kit.hitVfx = BuildHitVfx(kit);
        kit.fireNova = BuildFireNova(kit);
        kit.brazierFire = BuildBrazierFire(kit);
    }

    private static GameObject BuildHitVfx(Kit kit)
    {
        GameObject root = new GameObject("VFX_Vurus");

        // Kıvılcım: vuruş yönünde (kökün +Z'si) saçılır.
        ParticleSystem sparks = NewSystem(root.transform, "Kivilcim", kit.fire, Vector3.zero, false, 0.3f, 40);
        ParticleSystem.MainModule main = sparks.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 12f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.08f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.9f, 0.6f), new Color(1f, 0.55f, 0.2f));
        main.gravityModifier = 1.5f;
        Burst(sparks, 18);
        ParticleSystem.ShapeModule shape = sparks.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 40f;
        shape.radius = 0.05f;
        FadeOut(sparks, Color.white, new Color(1f, 0.5f, 0.2f), true);
        SizeOverLife(sparks, 1f, 0.2f);
        ParticleSystemRenderer sr = sparks.GetComponent<ParticleSystemRenderer>();
        sr.renderMode = ParticleSystemRenderMode.Stretch;
        sr.velocityScale = 0.04f;
        sr.lengthScale = 1.5f;

        // Kan: koyu kırmızı damlalar, yerçekimiyle düşer (şiddet kararı: açıkça gösterilir).
        ParticleSystem blood = NewSystem(root.transform, "Kan", kit.blood, Vector3.zero, false, 0.3f, 40);
        main = blood.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 5.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.4f, 0.02f, 0.02f), new Color(0.2f, 0.01f, 0.01f));
        main.gravityModifier = 2.2f;
        Burst(blood, 22);
        shape = blood.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 45f;
        shape.radius = 0.1f;
        FadeOut(blood, Color.white, Color.white, true);
        SizeOverLife(blood, 1f, 0.6f);

        Light light = CreatePointLight("Isik", root.transform, Vector3.zero, new Color(1f, 0.7f, 0.4f), 0f, 3f);
        LightPulse pulse = light.gameObject.AddComponent<LightPulse>();
        SetFloat(pulse, "peakIntensity", 4f);
        SetFloat(pulse, "riseTime", 0.02f);
        SetFloat(pulse, "fadeTime", 0.15f);

        return SavePrefab(root, VfxDir + "/VFX_Vurus.prefab");
    }

    private static GameObject BuildFireNova(Kit kit)
    {
        GameObject root = new GameObject("VFX_AtesPatlamasi");

        // Yerde genişleyen ateş halkası
        ParticleSystem ring = NewSystem(root.transform, "Halka", kit.ring, Vector3.zero, false, 0.5f, 2);
        ring.transform.localPosition = new Vector3(0f, 0.12f, 0f);
        ParticleSystem.MainModule main = ring.main;
        main.startLifetime = 0.5f;
        main.startSpeed = 0f;
        main.startSize = 7f;
        main.startColor = new Color(1f, 0.5f, 0.15f);
        Burst(ring, 1);
        ParticleSystem.ShapeModule shape = ring.shape;
        shape.enabled = false;
        FadeOut(ring, Color.white, new Color(1f, 0.3f, 0.05f), true);
        SizeOverLife(ring, 0.1f, 1f);
        ring.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;

        // Dışa savrulan alevler
        ParticleSystem flames = NewSystem(root.transform, "Alev", kit.fire, new Vector3(-90f, 0f, 0f), false, 0.5f, 80);
        flames.transform.localPosition = new Vector3(0f, 0.4f, 0f);
        main = flames.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(5f, 9f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.3f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.35f), new Color(1f, 0.45f, 0.1f));
        Burst(flames, 60);
        shape = flames.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.6f;
        shape.radiusThickness = 1f;
        FadeOut(flames, new Color(1f, 0.9f, 0.6f), new Color(0.6f, 0.1f, 0.02f), true);
        SizeOverLife(flames, 0.7f, 1.4f);
        ParticleSystem.LimitVelocityOverLifetimeModule limit = flames.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.limit = 1.5f;
        limit.dampen = 0.25f;
        ParticleSystem.VelocityOverLifetimeModule velocity = flames.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = 0f;
        velocity.y = 1.5f;
        velocity.z = 0f;

        // Yükselen korlar
        ParticleSystem embers = NewSystem(root.transform, "Kor", kit.fire, Vector3.zero, false, 0.5f, 60);
        embers.transform.localPosition = new Vector3(0f, 0.6f, 0f);
        main = embers.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 7f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.8f, 0.4f), new Color(1f, 0.45f, 0.1f));
        main.gravityModifier = -0.3f;
        Burst(embers, 40);
        shape = embers.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.5f;
        FadeOut(embers, Color.white, new Color(1f, 0.4f, 0.1f), true);
        Noise(embers, 1f, 1.5f);

        Light light = CreatePointLight("Isik", root.transform, new Vector3(0f, 1f, 0f), new Color(1f, 0.55f, 0.2f), 0f, 9f);
        LightPulse pulse = light.gameObject.AddComponent<LightPulse>();
        SetFloat(pulse, "peakIntensity", 9f);
        SetFloat(pulse, "riseTime", 0.04f);
        SetFloat(pulse, "fadeTime", 0.55f);

        return SavePrefab(root, VfxDir + "/VFX_AtesPatlamasi.prefab");
    }

    private static GameObject BuildBrazierFire(Kit kit)
    {
        GameObject root = new GameObject("VFX_MangalAtesi");

        ParticleSystem flames = NewSystem(root.transform, "Alev", kit.fire, new Vector3(-90f, 0f, 0f), true, 1f, 40);
        ParticleSystem.MainModule main = flames.main;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.8f, 0.45f), new Color(1f, 0.55f, 0.2f));
        ParticleSystem.EmissionModule emission = flames.emission;
        emission.rateOverTime = 18f;
        ParticleSystem.ShapeModule shape = flames.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 8f;
        shape.radius = 0.2f;
        FadeOut(flames, new Color(1f, 0.85f, 0.5f), new Color(0.7f, 0.15f, 0.03f));
        SizeOverLife(flames, 1f, 0.2f);
        Noise(flames, 0.4f, 2f);

        ParticleSystem embers = NewSystem(root.transform, "Kor", kit.fire, new Vector3(-90f, 0f, 0f), true, 1f, 20);
        main = embers.main;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.06f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.35f), new Color(1f, 0.45f, 0.1f));
        emission = embers.emission;
        emission.rateOverTime = 3f;
        shape = embers.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 20f;
        shape.radius = 0.2f;
        FadeOut(embers, Color.white, new Color(1f, 0.4f, 0.1f));
        Noise(embers, 0.6f, 1f);

        Light light = CreatePointLight("Isik", root.transform, new Vector3(0f, 0.45f, 0f), new Color(1f, 0.55f, 0.25f), 2.2f, 7f);
        light.gameObject.AddComponent<FlickerLight>();

        return SavePrefab(root, VfxDir + "/VFX_MangalAtesi.prefab");
    }

    private static ParticleSystem NewSystem(Transform parent, string name, Material material, Vector3 localEuler, bool loop, float duration, int maxParticles)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localRotation = Quaternion.Euler(localEuler);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.duration = duration;
        main.loop = loop;
        main.playOnAwake = true;
        main.maxParticles = maxParticles;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0f;

        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return ps;
    }

    private static void Burst(ParticleSystem ps, int count)
    {
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
    }

    private static void FadeOut(ParticleSystem ps, Color start, Color end, bool startOpaque = false)
    {
        GradientAlphaKey[] alpha = startOpaque
            ? new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) }
            : new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) };
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(start, 0f), new GradientColorKey(end, 1f) }, alpha);
        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = new ParticleSystem.MinMaxGradient(g);
    }

    private static void SizeOverLife(ParticleSystem ps, float start, float end)
    {
        ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, start, 1f, end));
    }

    private static void Noise(ParticleSystem ps, float strength, float frequency)
    {
        ParticleSystem.NoiseModule noise = ps.noise;
        noise.enabled = true;
        noise.strength = strength;
        noise.frequency = frequency;
        noise.quality = ParticleSystemNoiseQuality.Low;
    }

    private static GameObject SavePrefab(GameObject root, string path)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    // ------------------------------------------------------------------ Post-processing ve ışık

    private static VolumeProfile CreateVolumeProfile()
    {
        string path = SettingsDir + "/AvluProfil.asset";
        AssetDatabase.DeleteAsset(path);
        VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);

        Tonemapping tonemapping = profile.Add<Tonemapping>(true);
        tonemapping.mode.Override(TonemappingMode.ACES);

        Bloom bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(0.9f);
        bloom.intensity.Override(0.9f);
        bloom.scatter.Override(0.7f);

        Vignette vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.32f);
        vignette.smoothness.Override(0.45f);

        ColorAdjustments color = profile.Add<ColorAdjustments>(true);
        color.postExposure.Override(0.6f);
        color.contrast.Override(18f);
        color.saturation.Override(-15f);
        color.colorFilter.Override(new Color(1f, 0.96f, 0.92f));

        foreach (VolumeComponent component in profile.components)
        {
            component.name = component.GetType().Name;
            AssetDatabase.AddObjectToAsset(component, profile);
        }
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        return profile;
    }

    private static void SetupLightingForActiveScene()
    {
        string path = SettingsDir + "/AvluIsik.lighting";
        AssetDatabase.DeleteAsset(path);
        // Işık pişirme (bake) kapalı: hepsi gerçek zamanlı, RTX 2050'de beklemeden çalışır.
        LightingSettings settings = new LightingSettings();
        settings.name = "AvluIsik";
        settings.bakedGI = false;
        settings.realtimeGI = false;
        AssetDatabase.CreateAsset(settings, path);
        Lightmapping.lightingSettings = settings;

        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.3f, 0.34f, 0.46f);
        RenderSettings.ambientEquatorColor = new Color(0.17f, 0.18f, 0.22f);
        RenderSettings.ambientGroundColor = new Color(0.07f, 0.07f, 0.08f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = FogColor;
        RenderSettings.fogStartDistance = 34f;
        RenderSettings.fogEndDistance = 80f;
    }

    // ------------------------------------------------------------------ _Systems

    private static void BuildSystemsPrefab()
    {
        GameObject root = new GameObject("_Systems");
        root.AddComponent<GameManager>();
        root.AddComponent<InputReader>();
        SceneLoader loader = root.AddComponent<SceneLoader>();
        root.AddComponent<DialogueManager>();
        root.GetComponent<AudioSource>().playOnAwake = false;

        GameObject eventSystem = new GameObject("EventSystem");
        eventSystem.transform.SetParent(root.transform, false);
        eventSystem.AddComponent<EventSystem>();
        eventSystem.AddComponent<InputSystemUIInputModule>();

        Canvas canvas = CreateCanvas("SystemsCanvas", root.transform, 50);
        Transform c = canvas.transform;

        // ---- HUD
        GameObject hud = CreateUIObject("HUD", c);
        Stretch(hud);
        HUDController hudController = hud.AddComponent<HUDController>();

        // Hasar alınca kırmızı ekran (en arkada)
        GameObject damageFlash = CreateImage("DamageFlash", hud.transform, new Color(0.6f, 0f, 0f, 0f));
        Stretch(damageFlash);

        GameObject gameplay = CreateUIObject("Gameplay", hud.transform);
        Stretch(gameplay);
        CanvasGroup gameplayGroup = gameplay.AddComponent<CanvasGroup>();
        gameplayGroup.blocksRaycasts = false;

        TMP_Text nameText = CreateText("Name", gameplay.transform, "LYKIAY", 22, TextAlignmentOptions.Left);
        Place(nameText.gameObject, new Vector2(0f, 1f), new Vector2(42f, -28f), new Vector2(360f, 30f), new Vector2(0f, 1f));
        nameText.color = new Color(0.9f, 0.82f, 0.68f);
        nameText.characterSpacing = 8f;

        GameObject healthBg = CreateImage("HealthBar", gameplay.transform, new Color(0f, 0f, 0f, 0.65f));
        Place(healthBg, new Vector2(0f, 1f), new Vector2(40f, -60f), new Vector2(360f, 20f), new Vector2(0f, 1f));
        GameObject healthFillGo = CreateImage("Fill", healthBg.transform, new Color(0.78f, 0.16f, 0.12f, 1f));
        Stretch(healthFillGo, 3f);
        Image healthFill = healthFillGo.GetComponent<Image>();
        healthFill.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        healthFill.type = Image.Type.Filled;
        healthFill.fillMethod = Image.FillMethod.Horizontal;
        healthFill.fillAmount = 1f;

        TMP_Text elementText = CreateText("ElementText", gameplay.transform, "", 26, TextAlignmentOptions.Left);
        Place(elementText.gameObject, new Vector2(0f, 1f), new Vector2(40f, -88f), new Vector2(360f, 40f), new Vector2(0f, 1f));
        elementText.color = new Color(1f, 0.6f, 0.25f);

        TMP_Text controls = CreateText("Kontroller", gameplay.transform,
            "WASD hareket   Shift koş   Boşluk kaçın   Sol tık saldır   E etkileşim   Q element   Esc menü",
            19, TextAlignmentOptions.Left);
        Place(controls.gameObject, new Vector2(0f, 0f), new Vector2(40f, 28f), new Vector2(1400f, 30f), new Vector2(0f, 0f));
        controls.color = new Color(0.85f, 0.82f, 0.75f, 0.7f);

        GameObject prompt = CreateImage("Prompt", hud.transform, new Color(0f, 0f, 0f, 0.7f));
        Place(prompt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(260f, 44f), new Vector2(0.5f, 0f));
        TMP_Text promptText = CreateText("Text", prompt.transform, "[E] İncele", 24, TextAlignmentOptions.Center);
        Stretch(promptText.gameObject);

        GameObject toast = CreateUIObject("SavedToast", hud.transform);
        Place(toast, new Vector2(1f, 0f), new Vector2(-40f, 40f), new Vector2(260f, 40f), new Vector2(1f, 0f));
        CanvasGroup toastGroup = toast.AddComponent<CanvasGroup>();
        toastGroup.blocksRaycasts = false;
        TMP_Text toastText = CreateText("Text", toast.transform, "Kaydedildi", 24, TextAlignmentOptions.Right);
        Stretch(toastText.gameObject);

        GameObject message = CreateUIObject("CenterMessage", hud.transform);
        Place(message, new Vector2(0.5f, 0.5f), new Vector2(0f, 90f), new Vector2(1400f, 120f), new Vector2(0.5f, 0.5f));
        CanvasGroup messageGroup = message.AddComponent<CanvasGroup>();
        messageGroup.blocksRaycasts = false;
        TMP_Text messageText = CreateText("Text", message.transform, "", 64, TextAlignmentOptions.Center);
        Stretch(messageText.gameObject);
        messageText.color = new Color(0.95f, 0.82f, 0.62f);
        messageText.characterSpacing = 6f;

        SetRef(hudController, "gameplayGroup", gameplayGroup);
        SetRef(hudController, "promptRoot", prompt.GetComponent<RectTransform>());
        SetRef(hudController, "promptText", promptText);
        SetRef(hudController, "healthFill", healthFill);
        SetRef(hudController, "elementText", elementText);
        SetRef(hudController, "savedToast", toastGroup);
        SetRef(hudController, "centerMessageGroup", messageGroup);
        SetRef(hudController, "centerMessageText", messageText);
        SetRef(hudController, "damageFlash", damageFlash.GetComponent<Image>());

        // ---- Diyalog
        GameObject dialogueRoot = CreateUIObject("DialogueUI", c);
        Stretch(dialogueRoot);
        DialogueUI dialogueUI = dialogueRoot.AddComponent<DialogueUI>();

        GameObject panel = CreateImage("Panel", dialogueRoot.transform, new Color(0.04f, 0.04f, 0.06f, 0.88f));
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.15f, 0.04f);
        panelRect.anchorMax = new Vector2(0.85f, 0.26f);
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        GameObject speakerBox = CreateImage("SpeakerBox", panel.transform, new Color(0.55f, 0.2f, 0.1f, 1f));
        Place(speakerBox, new Vector2(0f, 1f), new Vector2(24f, 22f), new Vector2(260f, 44f), new Vector2(0f, 0f));
        TMP_Text speakerText = CreateText("Text", speakerBox.transform, "Ad", 26, TextAlignmentOptions.Center);
        Stretch(speakerText.gameObject);

        TMP_Text bodyText = CreateText("Body", panel.transform, "", 30, TextAlignmentOptions.TopLeft);
        RectTransform bodyRect = bodyText.GetComponent<RectTransform>();
        bodyRect.anchorMin = Vector2.zero;
        bodyRect.anchorMax = Vector2.one;
        bodyRect.offsetMin = new Vector2(32f, 24f);
        bodyRect.offsetMax = new Vector2(-32f, -30f);

        TMP_Text continueText = CreateText("Continue", panel.transform, ">>", 26, TextAlignmentOptions.Center);
        Place(continueText.gameObject, new Vector2(1f, 0f), new Vector2(-30f, 16f), new Vector2(40f, 40f), new Vector2(1f, 0f));

        SetRef(dialogueUI, "panel", panel);
        SetRef(dialogueUI, "speakerBox", speakerBox);
        SetRef(dialogueUI, "speakerText", speakerText);
        SetRef(dialogueUI, "bodyText", bodyText);
        SetRef(dialogueUI, "continueIndicator", continueText.gameObject);

        // ---- Duraklatma
        GameObject pauseRoot = CreateUIObject("PauseMenu", c);
        Stretch(pauseRoot);
        PauseMenuUI pauseUI = pauseRoot.AddComponent<PauseMenuUI>();

        GameObject pausePanel = CreateImage("Panel", pauseRoot.transform, new Color(0f, 0f, 0f, 0.75f));
        Stretch(pausePanel);
        TMP_Text pauseTitle = CreateText("Title", pausePanel.transform, "DURAKLATILDI", 48, TextAlignmentOptions.Center);
        Place(pauseTitle.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0f, 200f), new Vector2(600f, 80f), new Vector2(0.5f, 0.5f));
        Button resume = CreateButton("Devam", pausePanel.transform, new Vector2(0f, 90f));
        Button save = CreateButton("Kaydet", pausePanel.transform, new Vector2(0f, 20f));
        Button mainMenu = CreateButton("Ana Menü", pausePanel.transform, new Vector2(0f, -50f));
        Button quit = CreateButton("Çık", pausePanel.transform, new Vector2(0f, -120f));

        SetRef(pauseUI, "panel", pausePanel);
        SetRef(pauseUI, "resumeButton", resume);
        SetRef(pauseUI, "saveButton", save);
        SetRef(pauseUI, "mainMenuButton", mainMenu);
        SetRef(pauseUI, "quitButton", quit);

        // ---- Kararma (en üstte çizilsin diye en son)
        GameObject fader = CreateImage("Fader", c, Color.black);
        Stretch(fader);
        fader.GetComponent<Image>().raycastTarget = true;
        ScreenFader screenFader = fader.AddComponent<ScreenFader>();
        SetRef(loader, "fader", screenFader);

        // Prefab çocukları başta kapalı başlasın
        panel.SetActive(false);
        pausePanel.SetActive(false);
        prompt.SetActive(false);

        PrefabUtility.SaveAsPrefabAsset(root, ResourcesDir + "/_Systems.prefab");
        Object.DestroyImmediate(root);
    }

    // ------------------------------------------------------------------ MainMenu

    private static void BuildMainMenuScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.04f, 0.04f);
        camGo.AddComponent<AudioListener>();

        Canvas canvas = CreateCanvas("MenuCanvas", null, 0);
        TMP_Text title = CreateText("Title", canvas.transform, "ELEMENT TANRISI", 72, TextAlignmentOptions.Center);
        Place(title.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), new Vector2(1200f, 120f), new Vector2(0.5f, 0.5f));
        title.color = new Color(0.95f, 0.75f, 0.45f);
        title.characterSpacing = 12f;

        TMP_Text subtitle = CreateText("Subtitle", canvas.transform, "Sparta, gece", 28, TextAlignmentOptions.Center);
        Place(subtitle.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(1200f, 50f), new Vector2(0.5f, 0.5f));
        subtitle.color = new Color(0.7f, 0.65f, 0.6f);

        Button newGame = CreateButton("Yeni Oyun", canvas.transform, new Vector2(0f, 40f));
        Button cont = CreateButton("Devam Et", canvas.transform, new Vector2(0f, -30f));
        Button quit = CreateButton("Çık", canvas.transform, new Vector2(0f, -100f));

        MainMenuUI menu = canvas.gameObject.AddComponent<MainMenuUI>();
        SetRef(menu, "newGameButton", newGame);
        SetRef(menu, "continueButton", cont);
        SetRef(menu, "quitButton", quit);

        EditorSceneManager.SaveScene(scene, MainMenuPath);
    }

    // ------------------------------------------------------------------ TestOdasi: Sparta avlusu

    private static void BuildCourtyardScene(Kit kit, DialogueData signDialogue, DialogueData triggerDialogue, int interactableLayer, int enemyLayer)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SetupLightingForActiveScene();

        // ---- Işık: soğuk ay ışığı (tek gölgeli ışık)
        GameObject moonGo = new GameObject("Ay_Isigi");
        Light moon = moonGo.AddComponent<Light>();
        moon.type = UnityEngine.LightType.Directional;
        moon.color = new Color(0.62f, 0.72f, 1f);
        moon.intensity = 1.25f;
        moon.shadows = LightShadows.Soft;
        moon.shadowStrength = 0.8f;
        moonGo.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

        GameObject volumeGo = new GameObject("Global Volume");
        Volume volume = volumeGo.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 1f;
        volume.sharedProfile = kit.profile;

        // ---- Çevre
        Transform env = new GameObject("Avlu").transform;

        Spawn("Zemin_Tas", env, Vector3.zero, 0f);
        GameObject groundCollider = new GameObject("Zemin_Carpisma");
        groundCollider.transform.SetParent(env, false);
        BoxCollider groundBox = groundCollider.AddComponent<BoxCollider>();
        groundBox.size = new Vector3(36f, 1f, 36f);
        groundBox.center = new Vector3(0f, -0.5f, 0f);

        GameObject outer = GameObject.CreatePrimitive(PrimitiveType.Plane);
        outer.name = "Dis_Zemin";
        outer.transform.SetParent(env, false);
        outer.transform.localPosition = new Vector3(0f, -0.03f, 0f);
        outer.transform.localScale = new Vector3(14f, 1f, 14f);
        Object.DestroyImmediate(outer.GetComponent<MeshCollider>());
        outer.GetComponent<MeshRenderer>().sharedMaterial = kit.outerGround;
        outer.isStatic = true;

        // Tapınak cephesi (arka, +Z)
        Spawn("Basamak", env, new Vector3(0f, 0f, 10f), 0f);
        foreach (float x in new[] { -6f, -2f, 2f, 6f }) Spawn("Sutun", env, new Vector3(x, 0.9f, 12.3f), 0f);
        Spawn("Kiris", env, new Vector3(0f, 4.9f, 12.3f), 0f);
        Spawn("Alinlik", env, new Vector3(0f, 6.34f, 12.3f), 0f);

        // Duvarlar: arka (+Z) ve sağ (+X). Kameraya bakan iki kenar açık kalır.
        for (int i = 0; i < 9; i++) Spawn("Duvar", env, new Vector3(-16f + i * 4f, 0f, 14.2f), 0f);
        for (int i = 0; i < 8; i++) Spawn("Duvar", env, new Vector3(15f, 0f, -14f + i * 4f), 90f);

        // Yan sütunlar ve yıkıntı
        Spawn("Sutun", env, new Vector3(12.6f, 0f, -9f), 0f);
        Spawn("Sutun", env, new Vector3(12.6f, 0f, -1f), 0f);
        Spawn("Sutun_Kirik", env, new Vector3(12.6f, 0f, 7f), 20f);
        Spawn("Sutun_Parca", env, new Vector3(10.8f, 0f, 5.2f), 35f);
        Spawn("Sutun_Kirik", env, new Vector3(-13.5f, 0f, 11f), 140f);
        Spawn("Sutun_Parca", env, new Vector3(-12f, 0f, -12.5f), -20f);

        // Sancaklar (kırmızı, lambda)
        Spawn("Sancak", env, new Vector3(-10f, 0f, 13.4f), 180f);
        Spawn("Sancak", env, new Vector3(10f, 0f, 13.4f), 180f);
        Spawn("Sancak", env, new Vector3(14.3f, 0f, -5f), -90f);

        // Amforalar ve sandıklar
        Spawn("Amfora", env, new Vector3(-11f, 0f, 9f), 0f);
        Spawn("Amfora", env, new Vector3(-11.8f, 0f, 9.7f), 40f);
        Spawn("Amfora", env, new Vector3(-10.3f, 0f, 10.3f), 80f);
        Spawn("Amfora", env, new Vector3(13.4f, 0f, 10.6f), 10f);
        Spawn("Amfora", env, new Vector3(9.3f, 0f, -11.6f), 60f);
        Spawn("Sandik", env, new Vector3(-12.4f, 0f, 7.6f), 20f);
        Spawn("Sandik", env, new Vector3(8f, 0f, -12.2f), -10f);
        Spawn("Sandik", env, new Vector3(9.1f, 0f, -12.9f), 35f);
        Spawn("Sandik", env, new Vector3(13.3f, 0f, -12.4f), 5f);

        // Mangallar: sıcak ışık adaları
        Vector3[] braziers =
        {
            new Vector3(-7.4f, 0f, 9f), new Vector3(7.4f, 0f, 9f),
            new Vector3(11f, 0f, -6f), new Vector3(-9f, 0f, -3f), new Vector3(3f, 0f, -9f)
        };
        foreach (Vector3 p in braziers)
        {
            GameObject mangal = Spawn("Mangal", env, p, 0f);
            if (mangal == null) continue;
            Transform firePoint = FindDeep(mangal.transform, "AtesNoktasi");
            Transform parent = firePoint != null ? firePoint : mangal.transform;
            GameObject fire = (GameObject)PrefabUtility.InstantiatePrefab(kit.brazierFire, parent);
            fire.transform.localPosition = firePoint != null ? Vector3.zero : new Vector3(0f, 1.08f, 0f);
            fire.transform.localRotation = Quaternion.identity;
        }

        // Görünmez sınırlar
        CreateWall(env, "Sinir_Bati", new Vector3(-16.5f, 1.5f, 0f), new Vector3(1f, 3f, 36f));
        CreateWall(env, "Sinir_Guney", new Vector3(0f, 1.5f, -16.5f), new Vector3(36f, 3f, 1f));
        CreateWall(env, "Sinir_Dogu", new Vector3(16.2f, 1.5f, 0f), new Vector3(1f, 3f, 36f));
        CreateWall(env, "Sinir_Kuzey", new Vector3(0f, 1.5f, 15.3f), new Vector3(36f, 3f, 1f));

        // ---- Yazıt: okununca Ateş gücü açılır
        GameObject yazit = Spawn("Yazit", env, new Vector3(-5f, 0f, -4f), 215f, false);
        if (yazit != null)
        {
            SetLayerRecursive(yazit, interactableLayer);
            Interactable interactable = yazit.AddComponent<Interactable>();
            SetString(interactable, "promptText", "Yazıtı oku");
            SetVector3(interactable, "promptOffset", new Vector3(0f, 2.6f, 0f));
            SetRef(interactable, "dialogue", signDialogue);
            SetStringArray(interactable, "condition.forbiddenFlags", new[] { "element_ates" });
            StoneTabletGlow glow = yazit.AddComponent<StoneTabletGlow>();
            Light tabletLight = CreatePointLight("Yazit_Isik", yazit.transform, new Vector3(0f, 1.4f, 0.8f), Color.white, 0f, 4.5f);
            SetRef(glow, "tabletLight", tabletLight);
        }

        // ---- Oyuncu
        Vector3 spawnPosition = new Vector3(0f, 0.05f, -10f);
        GameObject player = BuildPlayer(kit, spawnPosition, interactableLayer, enemyLayer);

        GameObject spawn = new GameObject("Spawn_Baslangic");
        spawn.transform.position = spawnPosition;
        spawn.AddComponent<SpawnPoint>();

        // ---- Kamera
        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = FogColor;
        camGo.AddComponent<AudioListener>();
        UniversalAdditionalCameraData camData = cam.GetUniversalAdditionalCameraData();
        camData.renderPostProcessing = true;
        camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
        camData.requiresDepthTexture = true; // yumuşak parçacıklar
        IsometricCameraFollow follow = camGo.AddComponent<IsometricCameraFollow>();
        SetRef(follow, "target", player.transform);
        SetBool(follow, "useBounds", true);
        SetVector2(follow, "boundsMinXZ", new Vector2(-12f, -12f));
        SetVector2(follow, "boundsMaxXZ", new Vector2(12f, 12f));
        Quaternion camRotation = Quaternion.Euler(40f, 45f, 0f);
        camGo.transform.SetPositionAndRotation(spawnPosition + Vector3.up - camRotation * Vector3.forward * 28f, camRotation);

        // ---- Hikaye tetikleyici
        GameObject trigger = new GameObject("Tetik_Eskiya");
        trigger.transform.position = new Vector3(0f, 1f, -3f);
        BoxCollider box = trigger.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(16f, 2f, 1.5f);
        StoryTrigger story = trigger.AddComponent<StoryTrigger>();
        SetString(story, "onceFlag", "test_eskiya_uyarisi");
        SetRef(story, "dialogue", triggerDialogue);

        // ---- Eşkıyalar
        BuildEnemy(kit, "Eskiya_1", new Vector3(5f, 0f, 3f), 200f, enemyLayer);
        BuildEnemy(kit, "Eskiya_2", new Vector3(-4f, 0f, 6f), 160f, enemyLayer);
        BuildEnemy(kit, "Eskiya_3", new Vector3(8f, 0f, 8f), 225f, enemyLayer);

        EditorSceneManager.SaveScene(scene, TestRoomPath);
    }

    // ------------------------------------------------------------------ Bölüm 1: Su Satıyorum (gece sokağı)
    // Akış: evin önünde başla (su testileri) -> Anka ile konuş -> Alexander'ın çetesi -> sokağın sonunda yanan ev.

    private static void BuildChapter1Scene(Kit kit, DialogueData alexanderDialogue, DialogueData ankaDialogue, DialogueData fireDialogue,
                                           int interactableLayer, int enemyLayer)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SetupLightingForActiveScene();

        GameObject moonGo = new GameObject("Ay_Isigi");
        Light moon = moonGo.AddComponent<Light>();
        moon.type = UnityEngine.LightType.Directional;
        moon.color = new Color(0.6f, 0.7f, 1f);
        moon.intensity = 1.1f;
        moon.shadows = LightShadows.Soft;
        moon.shadowStrength = 0.8f;
        moonGo.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

        GameObject volumeGo = new GameObject("Global Volume");
        Volume volume = volumeGo.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 1f;
        volume.sharedProfile = kit.profile;

        Transform env = new GameObject("Sokak").transform;
        Spawn("Zemin_Tas", env, Vector3.zero, 0f);
        GameObject groundCollider = new GameObject("Zemin_Carpisma");
        groundCollider.transform.SetParent(env, false);
        BoxCollider groundBox = groundCollider.AddComponent<BoxCollider>();
        groundBox.size = new Vector3(36f, 1f, 36f);
        groundBox.center = new Vector3(0f, -0.5f, 0f);

        GameObject outer = GameObject.CreatePrimitive(PrimitiveType.Plane);
        outer.name = "Dis_Zemin";
        outer.transform.SetParent(env, false);
        outer.transform.localPosition = new Vector3(0f, -0.03f, 0f);
        outer.transform.localScale = new Vector3(14f, 1f, 14f);
        Object.DestroyImmediate(outer.GetComponent<MeshCollider>());
        outer.GetComponent<MeshRenderer>().sharedMaterial = kit.outerGround;
        outer.isStatic = true;

        // Sokağın doğu duvarı (kameranın karşısı) ve batı tarafında alçak eşyalar
        for (int i = 0; i < 8; i++) Spawn("Duvar", env, new Vector3(7.5f, 0f, -14f + i * 4f), 90f);
        Spawn("Sutun_Kirik", env, new Vector3(-7f, 0f, -12f), 30f);
        Spawn("Sutun_Parca", env, new Vector3(-6.4f, 0f, -3f), 70f);
        Spawn("Sandik", env, new Vector3(-6.8f, 0f, 1.5f), 15f);
        Spawn("Sandik", env, new Vector3(-6.2f, 0f, 2.6f), 50f);
        Spawn("Sutun_Kirik", env, new Vector3(-7.2f, 0f, 7f), 160f);

        // Lykiay'ın evinin önü: su testileri, sandıklar, sancak
        Vector3[] jugs =
        {
            new Vector3(5.6f, 0f, -12.6f), new Vector3(6.3f, 0f, -12f), new Vector3(5.9f, 0f, -11.2f),
            new Vector3(6.5f, 0f, -10.4f), new Vector3(5.2f, 0f, -10.8f), new Vector3(6.2f, 0f, -9.4f)
        };
        for (int i = 0; i < jugs.Length; i++) Spawn("Amfora", env, jugs[i], i * 47f);
        Spawn("Sandik", env, new Vector3(4.6f, 0f, -13.4f), 10f);
        Spawn("Sancak", env, new Vector3(6.9f, 0f, -7.5f), -90f);

        // Sokak mangalları
        Vector3[] braziers = { new Vector3(-5.6f, 0f, -8f), new Vector3(5.6f, 0f, -2.5f), new Vector3(-5.6f, 0f, 3.5f), new Vector3(5.4f, 0f, 7.5f) };
        foreach (Vector3 p in braziers) AddBrazier(kit, env, p);

        // Sokağın sonunda yanan ev: duvar cephesi, kırık sütunlar, büyük alevler
        Transform house = new GameObject("Yanan_Ev").transform;
        house.SetParent(env, false);
        foreach (float x in new[] { -6f, -2f, 2f, 6f }) Spawn("Duvar", house, new Vector3(x, 0f, 13.2f), 0f);
        Spawn("Sutun_Kirik", house, new Vector3(-7.6f, 0f, 12.4f), 10f);
        Spawn("Sutun_Kirik", house, new Vector3(7.2f, 0f, 12.2f), 200f);
        Vector3[] flames =
        {
            new Vector3(-5f, 0.4f, 12.4f), new Vector3(-1.5f, 1.6f, 12.6f), new Vector3(2.5f, 0.8f, 12.4f),
            new Vector3(5.6f, 2.0f, 12.8f), new Vector3(0.6f, 3.0f, 13.0f), new Vector3(-3.6f, 2.6f, 13.0f)
        };
        foreach (Vector3 p in flames)
        {
            GameObject fire = (GameObject)PrefabUtility.InstantiatePrefab(kit.brazierFire, house);
            fire.transform.localPosition = p;
            fire.transform.localScale = Vector3.one * 2.6f;
        }
        CreatePointLight("Yangin_Isigi", house, new Vector3(0f, 3f, 10.5f), new Color(1f, 0.45f, 0.15f), 9f, 16f);

        // Gökte beliren isim
        GameObject sky = new GameObject("Gok_Yazisi");
        sky.transform.SetParent(house, false);
        TextMeshPro skyText = sky.AddComponent<TextMeshPro>();
        sky.transform.position = new Vector3(0.5f, 5.6f, 14.2f);
        sky.transform.rotation = Quaternion.Euler(40f, 45f, 0f);
        skyText.text = "LYKIAY";
        skyText.fontSize = 30f;
        skyText.characterSpacing = 18f;
        skyText.alignment = TextAlignmentOptions.Center;
        skyText.color = new Color(1f, 0.78f, 0.42f);
        RectTransform skyRect = sky.transform as RectTransform;
        if (skyRect != null) skyRect.sizeDelta = new Vector2(30f, 6f);
        CreatePointLight("Yazi_Isigi", sky.transform, Vector3.zero, new Color(1f, 0.7f, 0.35f), 4f, 9f);

        // Görünmez sınırlar
        CreateWall(env, "Sinir_Bati", new Vector3(-8.2f, 1.5f, 0f), new Vector3(1f, 3f, 36f));
        CreateWall(env, "Sinir_Dogu", new Vector3(7.2f, 1.5f, 0f), new Vector3(1f, 3f, 36f));
        CreateWall(env, "Sinir_Guney", new Vector3(0f, 1.5f, -15.6f), new Vector3(36f, 3f, 1f));
        CreateWall(env, "Sinir_Kuzey", new Vector3(0f, 1.5f, 12.3f), new Vector3(36f, 3f, 1f));

        // Oyuncu
        Vector3 spawnPosition = new Vector3(2.5f, 0.05f, -12f);
        GameObject player = BuildPlayer(kit, spawnPosition, interactableLayer, enemyLayer);
        GameObject spawn = new GameObject("Spawn_Baslangic");
        spawn.transform.position = spawnPosition;
        spawn.AddComponent<SpawnPoint>();

        // Anka (yer tutucu görünüm: zırhsız, kırmızı giysili)
        BuildAnka(kit, new Vector3(-2.6f, 0f, -6.5f), 130f, ankaDialogue, interactableLayer);

        // Kamera
        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = FogColor;
        camGo.AddComponent<AudioListener>();
        UniversalAdditionalCameraData camData = cam.GetUniversalAdditionalCameraData();
        camData.renderPostProcessing = true;
        camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
        camData.requiresDepthTexture = true; // yumuşak parçacıklar
        IsometricCameraFollow follow = camGo.AddComponent<IsometricCameraFollow>();
        SetRef(follow, "target", player.transform);
        SetBool(follow, "useBounds", true);
        SetVector2(follow, "boundsMinXZ", new Vector2(-8f, -14f));
        SetVector2(follow, "boundsMaxXZ", new Vector2(8f, 14f));
        Quaternion camRotation = Quaternion.Euler(40f, 45f, 0f);
        camGo.transform.SetPositionAndRotation(spawnPosition + Vector3.up - camRotation * Vector3.forward * 28f, camRotation);

        // Hikaye tetikleyicileri
        AddStoryTrigger("Tetik_Alexander", new Vector3(0f, 1f, -2f), new Vector3(16f, 2f, 1.5f), "b1_alexander_tetik", alexanderDialogue);
        AddStoryTrigger("Tetik_Yanan_Ev", new Vector3(0f, 1f, 8.6f), new Vector3(16f, 2f, 1.5f), "b1_yanan_ev_tetik", fireDialogue);

        // Alexander ve çetesi
        BuildEnemy(kit, "Eskiya_1", new Vector3(3f, 0f, 3f), 200f, enemyLayer);
        BuildEnemy(kit, "Eskiya_2", new Vector3(-2f, 0f, 4.5f), 160f, enemyLayer);
        BuildEnemy(kit, "Eskiya_3", new Vector3(1f, 0f, 6.5f), 180f, enemyLayer);

        EditorSceneManager.SaveScene(scene, Chapter1Path);
    }

    private static void AddBrazier(Kit kit, Transform parent, Vector3 position)
    {
        GameObject mangal = Spawn("Mangal", parent, position, 0f);
        if (mangal == null) return;
        Transform firePoint = FindDeep(mangal.transform, "AtesNoktasi");
        GameObject fire = (GameObject)PrefabUtility.InstantiatePrefab(kit.brazierFire, firePoint != null ? firePoint : mangal.transform);
        fire.transform.localPosition = firePoint != null ? Vector3.zero : new Vector3(0f, 1.08f, 0f);
        fire.transform.localRotation = Quaternion.identity;
    }

    private static void AddStoryTrigger(string name, Vector3 position, Vector3 size, string onceFlag, DialogueData dialogue)
    {
        GameObject trigger = new GameObject(name);
        trigger.transform.position = position;
        BoxCollider box = trigger.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = size;
        StoryTrigger story = trigger.AddComponent<StoryTrigger>();
        SetString(story, "onceFlag", onceFlag);
        SetRef(story, "dialogue", dialogue);
    }

    private static void BuildAnka(Kit kit, Vector3 position, float yaw, DialogueData dialogue, int interactableLayer)
    {
        GameObject anka = new GameObject("Anka");
        anka.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        GameObject model = AddModel(anka, "Lykiay");
        if (model != null)
        {
            foreach (string part in new[] { "Migfer", "Sorguc", "Pelerin", "Omuzluk", "Kilic", "Kabza", "Tozluk_R", "Tozluk_L" })
            {
                Transform t = FindDeep(model.transform, part);
                if (t != null) t.gameObject.SetActive(false);
            }
            Material dress;
            if (kit.lit.TryGetValue("M_Kirmizi", out dress))
            {
                foreach (string part in new[] { "Govde", "Etek" })
                {
                    Transform t = FindDeep(model.transform, part);
                    MeshRenderer r = t != null ? t.GetComponent<MeshRenderer>() : null;
                    if (r != null) r.sharedMaterial = dress;
                }
            }
            model.transform.localScale = Vector3.one * 0.94f;
            ProceduralHumanoid humanoid = anka.AddComponent<ProceduralHumanoid>();
            SetRef(humanoid, "modelRoot", model.transform);
        }

        CapsuleCollider capsule = anka.AddComponent<CapsuleCollider>();
        capsule.center = new Vector3(0f, 0.9f, 0f);
        capsule.height = 1.8f;
        capsule.radius = 0.35f;
        SetLayerRecursive(anka, interactableLayer);
        Interactable interactable = anka.AddComponent<Interactable>();
        SetString(interactable, "promptText", "Anka ile konuş");
        SetVector3(interactable, "promptOffset", new Vector3(0f, 2.3f, 0f));
        SetRef(interactable, "dialogue", dialogue);
        CreatePointLight("Isik", anka.transform, new Vector3(0f, 2.2f, 0.4f), new Color(1f, 0.8f, 0.6f), 0.7f, 3.5f);
    }

    private static GameObject BuildPlayer(Kit kit, Vector3 position, int interactableLayer, int enemyLayer)
    {
        GameObject player = new GameObject("Player");
        player.tag = "Player";
        player.transform.position = position;

        CharacterController cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.32f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.35f;
        cc.skinWidth = 0.04f;

        player.AddComponent<PlayerMotor>();
        Health health = player.AddComponent<Health>();
        SetFloat(health, "maxHealth", 100f);
        SetFloat(health, "destroyDelayOnDeath", -1f);
        SetFloat(health, "invulnerableAfterHit", 0.5f);

        PlayerInteractor interactor = player.AddComponent<PlayerInteractor>();
        SetMask(interactor, "interactableMask", 1 << interactableLayer);

        PlayerMeleeAttack melee = player.AddComponent<PlayerMeleeAttack>();
        SetMask(melee, "hitMask", 1 << enemyLayer);
        SetRef(melee, "hitVfxPrefab", kit.hitVfx);

        PlayerElementPowers powers = player.AddComponent<PlayerElementPowers>();
        SetMask(powers, "hitMask", 1 << enemyLayer);
        SerializedObject so = new SerializedObject(powers);
        SerializedProperty list = so.FindProperty("powers");
        if (list != null && list.arraySize > 0)
        {
            SerializedProperty vfx = list.GetArrayElementAtIndex(0).FindPropertyRelative("vfxPrefab");
            if (vfx != null) vfx.objectReferenceValue = kit.fireNova;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        Light glowLight = CreatePointLight("Isik", player.transform, new Vector3(0f, 2.3f, 0.3f), new Color(1f, 0.82f, 0.62f), 0.9f, 4.5f);
        ElementGlow elementGlow = player.AddComponent<ElementGlow>();
        SetRef(elementGlow, "glowLight", glowLight);

        player.AddComponent<PlayerDeathHandler>();

        GameObject model = AddModel(player, "Lykiay");
        HitFlash flash = player.AddComponent<HitFlash>();
        SetRef(flash, "flashMaterial", kit.flash);

        ProceduralHumanoid humanoid = player.AddComponent<ProceduralHumanoid>();
        if (model != null)
        {
            SetRef(humanoid, "modelRoot", model.transform);
            TrailRenderer trail = AddSwordTrail(model, kit.trail, new Color(1f, 0.6f, 0.25f), 0.32f);
            SetRef(humanoid, "swordTrail", trail);
        }
        SetBool(humanoid, "sinkAfterDeath", false);
        return player;
    }

    private static void BuildEnemy(Kit kit, string name, Vector3 position, float yaw, int enemyLayer)
    {
        GameObject enemy = new GameObject(name);
        enemy.layer = enemyLayer;
        enemy.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));

        CharacterController cc = enemy.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.32f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.35f;

        Health health = enemy.AddComponent<Health>();
        SetFloat(health, "maxHealth", 50f);
        SetFloat(health, "destroyDelayOnDeath", 4f);
        SetFloat(health, "invulnerableAfterHit", 0.15f);
        enemy.AddComponent<SimpleEnemy>();

        GameObject model = AddModel(enemy, "Eskiya");
        HitFlash flash = enemy.AddComponent<HitFlash>();
        SetRef(flash, "flashMaterial", kit.flash);

        ProceduralHumanoid humanoid = enemy.AddComponent<ProceduralHumanoid>();
        if (model != null)
        {
            SetRef(humanoid, "modelRoot", model.transform);
            TrailRenderer trail = AddSwordTrail(model, kit.trail, new Color(1f, 0.25f, 0.1f), 0.26f);
            SetRef(humanoid, "swordTrail", trail);
        }
        SetFloat(humanoid, "walkSpeed", 2.8f);
        SetBool(humanoid, "sinkAfterDeath", true);
    }

    private static GameObject AddModel(GameObject character, string modelName)
    {
        GameObject holder = new GameObject("Gorsel");
        holder.transform.SetParent(character.transform, false);
        holder.transform.localRotation = Quaternion.Euler(0f, ModelYaw, 0f);

        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelsDir + "/" + modelName + ".fbx");
        if (asset == null) return null;
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(asset, holder.transform);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        return model;
    }

    private static TrailRenderer AddSwordTrail(GameObject model, Material material, Color tint, float width)
    {
        Transform tip = FindDeep(model.transform, "KilicUcu");
        if (tip == null) return null;
        TrailRenderer trail = tip.gameObject.AddComponent<TrailRenderer>();
        trail.time = 0.14f;
        trail.minVertexDistance = 0.03f;
        trail.widthMultiplier = width;
        trail.widthCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(tint, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = gradient;
        trail.sharedMaterial = material;
        trail.shadowCastingMode = ShadowCastingMode.Off;
        trail.receiveShadows = false;
        trail.textureMode = LineTextureMode.Stretch;
        trail.alignment = LineAlignment.View;
        trail.autodestruct = false;
        trail.emitting = false;
        return trail;
    }

    private static GameObject Spawn(string model, Transform parent, Vector3 position, float yaw, bool isStatic = true)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelsDir + "/" + model + ".fbx");
        if (asset == null)
        {
            Debug.LogWarning("KurulumAraci: model yok: " + model);
            return null;
        }
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
        go.transform.localPosition = position;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        if (isStatic)
        {
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;
        }
        return go;
    }

    private static void CreateWall(Transform parent, string name, Vector3 center, Vector3 size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = center;
        BoxCollider box = go.AddComponent<BoxCollider>();
        box.size = size;
        go.isStatic = true;
    }

    private static Light CreatePointLight(string name, Transform parent, Vector3 localPosition, Color color, float intensity, float range)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        Light light = go.AddComponent<Light>();
        light.type = UnityEngine.LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
        return light;
    }

    private static Transform FindDeep(Transform root, string name)
    {
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindDeep(root.GetChild(i), name);
            if (found != null) return found;
        }
        return null;
    }

    private static void SetLayerRecursive(GameObject go, int layer)
    {
        foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
    }

    // ------------------------------------------------------------------ Gri kutu oda (modeller yoksa)

    private static void BuildTestRoomScene(DialogueData signDialogue, DialogueData triggerDialogue, int interactableLayer, int enemyLayer)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject lightGo = new GameObject("Directional Light");
        Light sun = lightGo.AddComponent<Light>();
        sun.type = UnityEngine.LightType.Directional;
        sun.shadows = LightShadows.Soft;
        sun.intensity = 1.2f;
        sun.color = new Color(1f, 0.92f, 0.8f);
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Zemin";
        ground.transform.localScale = new Vector3(5f, 1f, 5f);
        CreateBlock("Duvar_K", new Vector3(0f, 1f, 12f), new Vector3(24f, 2f, 1f));
        CreateBlock("Duvar_D", new Vector3(12f, 1f, 0f), new Vector3(1f, 2f, 24f));
        CreateBlock("Sutun_1", new Vector3(-4f, 1.5f, 4f), new Vector3(1f, 3f, 1f));
        CreateBlock("Sutun_2", new Vector3(4f, 1.5f, -4f), new Vector3(1f, 3f, 1f));

        GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Player";
        player.tag = "Player";
        Object.DestroyImmediate(player.GetComponent<CapsuleCollider>());
        player.transform.position = new Vector3(0f, 1f, -6f);
        player.AddComponent<PlayerMotor>();
        CharacterController cc = player.GetComponent<CharacterController>();
        cc.height = 2f;
        cc.radius = 0.4f;
        cc.center = Vector3.zero;
        PlayerInteractor interactor = player.AddComponent<PlayerInteractor>();
        SetMask(interactor, "interactableMask", 1 << interactableLayer);
        Health playerHealth = player.AddComponent<Health>();
        SetFloat(playerHealth, "destroyDelayOnDeath", -1f);
        PlayerMeleeAttack melee = player.AddComponent<PlayerMeleeAttack>();
        SetMask(melee, "hitMask", 1 << enemyLayer);
        PlayerElementPowers powers = player.AddComponent<PlayerElementPowers>();
        SetMask(powers, "hitMask", 1 << enemyLayer);
        player.AddComponent<PlayerDeathHandler>();

        GameObject nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
        nose.name = "OnGosterge";
        Object.DestroyImmediate(nose.GetComponent<BoxCollider>());
        nose.transform.SetParent(player.transform, false);
        nose.transform.localPosition = new Vector3(0f, 0.5f, 0.45f);
        nose.transform.localScale = new Vector3(0.3f, 0.15f, 0.3f);

        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.12f, 0.11f, 0.12f);
        camGo.AddComponent<AudioListener>();
        IsometricCameraFollow follow = camGo.AddComponent<IsometricCameraFollow>();
        SetRef(follow, "target", player.transform);

        GameObject spawn = new GameObject("Spawn_Baslangic");
        spawn.transform.position = new Vector3(0f, 1.05f, -6f);
        spawn.AddComponent<SpawnPoint>();

        GameObject sign = GameObject.CreatePrimitive(PrimitiveType.Cube);
        sign.name = "Tabela";
        sign.layer = interactableLayer;
        sign.transform.position = new Vector3(-3f, 0.75f, -2f);
        sign.transform.localScale = new Vector3(1.2f, 1.5f, 0.2f);
        Interactable interactable = sign.AddComponent<Interactable>();
        SetString(interactable, "promptText", "Tabelayı oku");
        SetRef(interactable, "dialogue", signDialogue);

        GameObject trigger = new GameObject("Tetik_Eskiya");
        trigger.transform.position = new Vector3(3f, 1f, 2f);
        BoxCollider box = trigger.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(4f, 2f, 1f);
        StoryTrigger story = trigger.AddComponent<StoryTrigger>();
        SetString(story, "onceFlag", "test_eskiya_uyarisi");
        SetRef(story, "dialogue", triggerDialogue);

        GameObject enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        enemy.name = "Eskiya_Test";
        enemy.layer = enemyLayer;
        Object.DestroyImmediate(enemy.GetComponent<CapsuleCollider>());
        enemy.transform.position = new Vector3(5f, 1f, 6f);
        enemy.AddComponent<SimpleEnemy>();
        CharacterController ecc = enemy.GetComponent<CharacterController>();
        ecc.height = 2f;
        ecc.radius = 0.4f;
        ecc.center = Vector3.zero;

        EditorSceneManager.SaveScene(scene, TestRoomPath);
    }

    // ------------------------------------------------------------------ Yardımcılar

    private static void CreateFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }

    private static int EnsureLayer(string layerName)
    {
        int existing = LayerMask.NameToLayer(layerName);
        if (existing >= 0) return existing;

        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");
        for (int i = 8; i < 32; i++)
        {
            SerializedProperty slot = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(slot.stringValue))
            {
                slot.stringValue = layerName;
                tagManager.ApplyModifiedProperties();
                return i;
            }
        }
        return -1;
    }

    private static DialogueData CreateDialogue(string fileName, DialogueData.Line[] lines, string[] flags)
    {
        string path = DialoguesDir + "/" + fileName + ".asset";
        DialogueData data = AssetDatabase.LoadAssetAtPath<DialogueData>(path);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<DialogueData>();
            AssetDatabase.CreateAsset(data, path);
        }
        data.lines = lines;
        data.setFlagsOnEnd = flags;
        EditorUtility.SetDirty(data);
        return data;
    }

    private static void CreateBlock(string name, Vector3 position, Vector3 scale)
    {
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = name;
        block.transform.position = position;
        block.transform.localScale = scale;
        block.isStatic = true;
    }

    private static Canvas CreateCanvas(string name, Transform parent, int sortOrder)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        if (parent != null) go.transform.SetParent(parent, false);
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortOrder;
        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static GameObject CreateImage(string name, Transform parent, Color color)
    {
        GameObject go = CreateUIObject(name, parent);
        Image image = go.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return go;
    }

    private static TMP_Text CreateText(string name, Transform parent, string text, float size, TextAlignmentOptions alignment)
    {
        GameObject go = CreateUIObject(name, parent);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.alignment = alignment;
        tmp.color = new Color(0.92f, 0.9f, 0.85f);
        tmp.raycastTarget = false;
        return tmp;
    }

    private static Button CreateButton(string label, Transform parent, Vector2 position)
    {
        GameObject go = CreateUIObject("Btn_" + label, parent);
        Image image = go.AddComponent<Image>();
        image.color = new Color(0.18f, 0.14f, 0.12f, 0.95f);
        Button button = go.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(1f, 0.8f, 0.6f);
        colors.selectedColor = new Color(1f, 0.8f, 0.6f);
        button.colors = colors;
        Place(go, new Vector2(0.5f, 0.5f), position, new Vector2(320f, 56f), new Vector2(0.5f, 0.5f));

        TMP_Text text = CreateText("Text", go.transform, label, 28, TextAlignmentOptions.Center);
        Stretch(text.gameObject);
        return button;
    }

    private static void Stretch(GameObject go, float padding = 0f)
    {
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(padding, padding);
        rt.offsetMax = new Vector2(-padding, -padding);
    }

    private static void Place(GameObject go, Vector2 anchor, Vector2 anchoredPosition, Vector2 size, Vector2 pivot)
    {
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPosition;
        rt.sizeDelta = size;
    }

    private static SerializedProperty FindProp(Object target, string field, out SerializedObject so)
    {
        so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(field);
        if (prop == null) Debug.LogWarning("KurulumAraci: " + target.GetType().Name + "." + field + " bulunamadı");
        return prop;
    }

    private static void SetRef(Object target, string field, Object value)
    {
        SerializedProperty prop = FindProp(target, field, out SerializedObject so);
        if (prop == null) return;
        prop.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetMask(Object target, string field, int mask)
    {
        SerializedProperty prop = FindProp(target, field, out SerializedObject so);
        if (prop == null) return;
        prop.intValue = mask;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetFloat(Object target, string field, float value)
    {
        SerializedProperty prop = FindProp(target, field, out SerializedObject so);
        if (prop == null) return;
        prop.floatValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetBool(Object target, string field, bool value)
    {
        SerializedProperty prop = FindProp(target, field, out SerializedObject so);
        if (prop == null) return;
        prop.boolValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetString(Object target, string field, string value)
    {
        SerializedProperty prop = FindProp(target, field, out SerializedObject so);
        if (prop == null) return;
        prop.stringValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetVector2(Object target, string field, Vector2 value)
    {
        SerializedProperty prop = FindProp(target, field, out SerializedObject so);
        if (prop == null) return;
        prop.vector2Value = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetVector3(Object target, string field, Vector3 value)
    {
        SerializedProperty prop = FindProp(target, field, out SerializedObject so);
        if (prop == null) return;
        prop.vector3Value = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetStringArray(Object target, string field, string[] values)
    {
        SerializedProperty prop = FindProp(target, field, out SerializedObject so);
        if (prop == null) return;
        prop.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) prop.GetArrayElementAtIndex(i).stringValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
