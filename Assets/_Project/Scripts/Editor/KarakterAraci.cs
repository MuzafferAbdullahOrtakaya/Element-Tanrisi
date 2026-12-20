// Dosya: Assets/_Project/Scripts/Editor/KarakterAraci.cs
// Objeye eklenmez. "Editor" klasöründe olduğu için sadece Unity editöründe çalışır.
// Menüler:
//   Oyun > Karakterleri Hazırla       : Art/Models/Karakterler içindeki FBX'lerin (Blender/insanlar.py çıktısı)
//                                       içe aktarma ayarlarını yapar, karakter_malzemeleri.txt tablosundan URP
//                                       malzemelerini üretip modellere bağlar.
//   Oyun > Karakter Vitrini Testi     : Vitrin sahnesini kurar, Play'e girer, yürüyüş ve pozların görüntülerini
//                                       Onizleme/ klasörüne kaydeder, Play'den çıkar.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using GameCore;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

[InitializeOnLoad]
public static class KarakterAraci
{
    public const string Dir = "Assets/_Project/Art/Models/Karakterler";
    public const string MatDir = "Assets/_Project/Art/Materials/Karakterler";
    private const string VitrinPath = "Assets/_Project/Scenes/Vitrin.unity";
    private const string ActiveKey = "GameCore.KarakterAraci.Vitrin";

    public static readonly string[] Karakterler =
    {
        "Lykiay_Genc", "Anka", "Alexander", "Cete_1", "Cete_2", "Baba", "Anne", "Anka_Anne", "Anka_Baba", "Halk_Erkek", "Halk_Kadin"
    };

    private static bool running;
    private static float startTime;
    private static int startFrame;
    private static int step;

    static KarakterAraci()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        if (SessionState.GetBool(ActiveKey, false) && EditorApplication.isPlaying) Begin();
    }

    // ------------------------------------------------------------------ hazırlık

    [MenuItem("Oyun/Karakterleri Hazırla")]
    public static void Hazirla()
    {
        Dictionary<string, Material> mats = MalzemeleriUret();
        foreach (string c in Karakterler) ModelAyarla(c, mats);
        AssetDatabase.SaveAssets();
        Debug.Log("KarakterAraci: " + Karakterler.Length + " karakter hazırlandı, " + mats.Count + " malzeme.");
    }

    public static GameObject Model(string ad)
    {
        return AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "/" + ad + ".fbx");
    }

    private static Dictionary<string, Material> MalzemeleriUret()
    {
        Dictionary<string, Material> result = new Dictionary<string, Material>();
        string table = Path.Combine(Path.GetDirectoryName(Application.dataPath), Dir, "karakter_malzemeleri.txt");
        if (!File.Exists(table))
        {
            Debug.LogWarning("KarakterAraci: malzeme tablosu yok: " + table);
            return result;
        }
        EnsureFolder(MatDir);
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        foreach (string raw in File.ReadAllLines(table))
        {
            string[] p = raw.Trim().Split(' ');
            if (p.Length < 6) continue;
            string n = p[0];
            Color c = new Color(F(p[1]), F(p[2]), F(p[3]), 1f);
            string path = MatDir + "/" + n + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(lit);
                AssetDatabase.CreateAsset(m, path);
            }
            if (m.shader != lit) m.shader = lit;
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", F(p[4]));
            m.SetFloat("_Metallic", F(p[5]));
            // kumaş iki yüzlü: etek/elbise açıldığında içi görünür (arkası boş kalmaz); gövde altında gizli
            bool kumas = n.EndsWith("_Kumas", StringComparison.Ordinal) || n.EndsWith("_Bordur", StringComparison.Ordinal) || n.EndsWith("_Kusak", StringComparison.Ordinal);
            m.SetFloat("_Cull", kumas ? 0f : 2f);
            m.doubleSidedGI = kumas;
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            result[n] = m;
        }
        return result;
    }

    private static void ModelAyarla(string c, Dictionary<string, Material> mats)
    {
        string path = Dir + "/" + c + ".fbx";
        ModelImporter mi = AssetImporter.GetAtPath(path) as ModelImporter;
        if (mi == null)
        {
            Debug.LogWarning("KarakterAraci: model yok: " + path);
            return;
        }
        mi.globalScale = 1f;
        mi.useFileScale = true;
        mi.bakeAxisConversion = true;
        mi.importCameras = false;
        mi.importLights = false;
        mi.importVisibility = false;
        mi.importBlendShapes = false;
        mi.importAnimation = false;
        // "None" deriyi (SkinnedMeshRenderer) atıp düz mesh üretiyor: kemikler dönse de vücut bükülmüyordu.
        // Legacy: deri ve kemikler korunur, Animator eklenmez; kemikleri InsanAnimator sürer.
        mi.animationType = ModelImporterAnimationType.Legacy;
        mi.isReadable = false;
        mi.addCollider = false;
        mi.importNormals = ModelImporterNormals.Import;
        mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        foreach (KeyValuePair<string, Material> pair in mats)
        {
            if (pair.Key.StartsWith(c + "_", StringComparison.Ordinal))
                mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), pair.Value);
        }
        mi.SaveAndReimport();
    }

    /// <summary>Karakter kök objesine modeli ve InsanAnimator'ı ekler. Model "Gorsel" altında durur.</summary>
    public static InsanAnimator ModelEkle(GameObject karakter, string ad, bool kadin)
    {
        GameObject asset = Model(ad);
        GameObject holder = new GameObject("Gorsel");
        holder.transform.SetParent(karakter.transform, false);
        if (asset != null)
        {
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(asset, holder.transform);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            foreach (SkinnedMeshRenderer r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                r.updateWhenOffscreen = false;
                r.shadowCastingMode = ShadowCastingMode.On;
                r.skinnedMotionVectors = false;
                r.quality = SkinQuality.Bone4;
                Bounds b = r.localBounds;
                b.Expand(1.2f);
                r.localBounds = b;
            }
        }
        else
        {
            Debug.LogWarning("KarakterAraci: model bulunamadı: " + ad);
        }
        SkinnedMeshRenderer[] deriler = holder.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        if (deriler.Length == 0) Debug.LogWarning("KarakterAraci: " + ad + " modelinde deri (SkinnedMeshRenderer) yok, kemikler vücudu bükemez.");
        foreach (Animation a in holder.GetComponentsInChildren<Animation>(true)) a.enabled = false;
        InsanAnimator anim = karakter.AddComponent<InsanAnimator>();
        SerializedObject so = new SerializedObject(anim);
        so.FindProperty("kadin").boolValue = kadin;
        so.ApplyModifiedPropertiesWithoutUndo();
        return anim;
    }

    public static bool Kadin(string ad)
    {
        return ad == "Anka" || ad == "Anne" || ad == "Anka_Anne" || ad == "Halk_Kadin";
    }

    // ------------------------------------------------------------------ vitrin

    [MenuItem("Oyun/Karakter Vitrini Testi")]
    private static void VitrinTesti()
    {
        if (EditorApplication.isPlaying) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Hazirla();
        VitrinKur();
        SessionState.SetBool(ActiveKey, true);
        PlayerSettings.runInBackground = true;
        EditorApplication.isPlaying = true;
    }

    private static void VitrinKur()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject moon = new GameObject("Ay");
        Light ml = moon.AddComponent<Light>();
        ml.type = LightType.Directional;
        ml.color = new Color(0.75f, 0.82f, 1f);
        ml.intensity = 1.3f;
        ml.shadows = LightShadows.Soft;
        moon.transform.rotation = Quaternion.Euler(50f, 150f, 0f);
        GameObject fill = new GameObject("Mesale");
        Light fl = fill.AddComponent<Light>();
        fl.type = LightType.Point;
        fl.color = new Color(1f, 0.62f, 0.32f);
        fl.intensity = 6f;
        fl.range = 14f;
        fill.transform.position = new Vector3(4f, 3f, -3f);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.32f, 0.36f, 0.48f);
        RenderSettings.ambientEquatorColor = new Color(0.2f, 0.2f, 0.24f);
        RenderSettings.ambientGroundColor = new Color(0.08f, 0.08f, 0.09f);

        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Zemin";
        ground.transform.localScale = new Vector3(4f, 1f, 4f);
        Material gm = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        gm.SetColor("_BaseColor", new Color(0.32f, 0.3f, 0.28f));
        gm.SetFloat("_Smoothness", 0.15f);
        ground.GetComponent<Renderer>().sharedMaterial = gm;

        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 20f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 200f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.06f, 0.07f, 0.09f);
        camGo.transform.rotation = Quaternion.Euler(40f, 45f, 0f);
        camGo.transform.position = new Vector3(6.5f, 0f, 0f) - camGo.transform.forward * 26f + Vector3.up * 0.8f;

        // [hız, yarıçap, poz, dövüş]
        object[][] ayar =
        {
            new object[] { 1.6f, 1.6f, InsanPoz.Yok, false },
            new object[] { 0f, 1f, InsanPoz.Konusma, false },
            new object[] { 0f, 1f, InsanPoz.Yok, true },
            new object[] { 4.8f, 2.2f, InsanPoz.Yok, false },
            new object[] { 0f, 1f, InsanPoz.Yerde, false },
            new object[] { 0f, 1f, InsanPoz.Konusma, false },
            new object[] { 0f, 1f, InsanPoz.Uzanan, false },
            new object[] { 0f, 1f, InsanPoz.Korkmus, false },
            new object[] { 0f, 1f, InsanPoz.YukariBak, false },
            new object[] { 4.2f, 2.0f, InsanPoz.KovaTasiyan, false },
            new object[] { 1.4f, 1.4f, InsanPoz.TestiTasiyan, false },
        };
        for (int i = 0; i < Karakterler.Length; i++)
        {
            string ad = Karakterler[i];
            GameObject go = new GameObject(ad);
            go.transform.SetPositionAndRotation(new Vector3(i * 1.3f, 0f, 0f), Quaternion.Euler(0f, 225f, 0f));
            ModelEkle(go, ad, Kadin(ad));
            VitrinYuruyucu v = go.AddComponent<VitrinYuruyucu>();
            object[] a = ayar[i];
            v.Ayarla((float)a[1], (float)a[0], (InsanPoz)a[2], (bool)a[3]);
        }
        EnsureFolder("Assets/_Project/Scenes");
        EditorSceneManager.SaveScene(scene, VitrinPath);
    }

    private static void OnPlayModeChanged(PlayModeStateChange change)
    {
        if (!SessionState.GetBool(ActiveKey, false)) return;
        if (change == PlayModeStateChange.EnteredPlayMode) Begin();
        else if (change == PlayModeStateChange.EnteredEditMode)
        {
            SessionState.EraseBool(ActiveKey);
            running = false;
            EditorApplication.update -= Tick;
        }
    }

    private static void Begin()
    {
        if (running) return;
        running = true;
        step = 0;
        startTime = -1f;
        startFrame = -1;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }

    private static void Tick()
    {
        if (!running || !EditorApplication.isPlaying) return;
        OnizlemeAraci.KareIlerlet();
        // Oyun zamanıyla ölçülür: editör içe aktarma yüzünden takılsa bile adımlar kare kare ilerler.
        if (startFrame < 0)
        {
            startFrame = Time.frameCount;
            startTime = Time.time;
        }
        if (Time.frameCount - startFrame < 20) return;
        double t = Time.time - startTime;
        Camera cam = Camera.main;
        try
        {
            switch (step)
            {
                case 0:
                    if (t < 2.0) return;
                    OnizlemeAraci.Yakala("vitrin_1_iso");
                    step++;
                    break;
                case 1:
                    if (t < 2.6) return;
                    if (cam != null)
                    {
                        cam.fieldOfView = 30f;
                        cam.transform.position = new Vector3(2.6f, 1.5f, -5.2f);
                        cam.transform.rotation = Quaternion.LookRotation(new Vector3(2.6f, 0.95f, 0f) - cam.transform.position);
                    }
                    step++;
                    break;
                case 2:
                    if (t < 3.0) return;
                    OnizlemeAraci.Yakala("vitrin_2_yakin");
                    if (cam != null)
                    {
                        cam.transform.position = new Vector3(9.8f, 1.5f, -5.2f);
                        cam.transform.rotation = Quaternion.LookRotation(new Vector3(9.8f, 0.95f, 0f) - cam.transform.position);
                    }
                    step++;
                    break;
                case 3:
                    if (t < 3.6) return;
                    OnizlemeAraci.Yakala("vitrin_3_yakin");
                    if (cam != null)
                    {
                        cam.transform.position = new Vector3(-2.5f, 2.2f, 3.5f);
                        cam.transform.rotation = Quaternion.LookRotation(new Vector3(2f, 0.9f, 0f) - cam.transform.position);
                    }
                    step++;
                    break;
                case 4:
                    if (t < 4.2) return;
                    OnizlemeAraci.Yakala("vitrin_4_yan");
                    OnizlemeAraci.EditorGunlugunuKopyala();
                    OnizlemeAraci.KareIlerletmeyiBitir();
                    running = false;
                    EditorApplication.update -= Tick;
                    EditorApplication.isPlaying = false;
                    break;
            }
        }
        catch (Exception e)
        {
            Debug.LogError("KarakterAraci: vitrin hatası: " + e);
            OnizlemeAraci.KareIlerletmeyiBitir();
            running = false;
            EditorApplication.update -= Tick;
            EditorApplication.isPlaying = false;
        }
    }

    // ------------------------------------------------------------------ yardımcılar

    private static float F(string s)
    {
        return float.Parse(s, CultureInfo.InvariantCulture);
    }

    public static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
