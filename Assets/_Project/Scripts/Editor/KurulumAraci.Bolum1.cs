// Dosya: Assets/_Project/Scripts/Editor/KurulumAraci.Bolum1.cs
// Objeye eklenmez (Editor klasörü). "Oyun > Test Sahnesini Kur" bunu çağırır.
// Bölüm 1 "Su Satıyorum" sahnesini (Scenes/Bolum1_SuSatiyorum.unity) sıfırdan kurar:
//   - Lykiay'ın evi (akşam/gece/sabah), pazar sokağı ve meydanı (gündüz), Anka'nın evi (gece yangını),
//     yanan evin içi (çökmüş merdiven, sandık + dolapla tırmanma, kilitli kapı), final.
//   - Bütün karakterler (MakeHuman CC0 tabanlı modeller, KarakterAraci), kalabalıklar, efektler, ışık ayarları,
//     sesler (Audio/ klasöründen adıyla), Bolum1Yonetici ve bağlantıları.
// Bölüm yöneticisi objeleri adlarıyla bulur: _Bolum1Sahne/_Noktalar, _Karakterler, _Gunduz, _Gece, _Yangin,
// _EvIsiklari, _Setler/Ev, _Setler/YananEv, _Efektler. Ad değiştirirseniz Bolum1Yonetici.cs'yi de değiştirin.
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using GameCore;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static partial class KurulumAraci
{
    private const string SokakDir = ModelsDir + "/Sokak";
    private const string MeshDir = ArtDir + "/Meshes";
    private const string SesDir = Root + "/Audio";

    private static readonly string[] SokakModelleri =
    {
        "Ev_Tek", "Ev_Iki", "Duvar_Bahce", "Pazar_Tezgahi", "Kuyu", "Testi", "Kova", "Kilic_Xiphos", "Masa", "Sedir", "Tabure",
        "Yatak", "Dolap", "Kapi", "Merdiven_Kirik", "Kandil", "Fici", "Sepet", "Cuval", "Kiris_Yanik", "Sutun_Ahsap", "Testi_Grubu"
    };

    // Üstünden geçilebilen küçük eşyalara çarpışma eklenmez.
    private static readonly HashSet<string> KucukEsyalar = new HashSet<string>
    {
        "Kilic_Xiphos", "Testi", "Kova", "Kandil", "Sepet", "Cuval", "Testi_Grubu", "Kiris_Yanik"
    };

    private class B1
    {
        public Kit kit;
        public int etkilesim, dusman;
        public Transform kok, noktalar, karakterler, gunduz, gece, yangin, evIsiklari, setler, setEv, setSokak, setYananEv, efektler;
        public readonly Dictionary<string, Material> mat = new Dictionary<string, Material>();
        public GameObject alev, buyukAlev, dumanSutunu, atesSutunu, kapiToz, icDuman, korYagmuru, kandilAlevi;
        public Material duman, alevMat, kivilcimMat;
    }

    private static readonly Dictionary<string, Mesh> b1Meshler = new Dictionary<string, Mesh>();

    // ================================================================== giriş

    private static void Bolum1Kur(Kit kit, int interactableLayer, int enemyLayer)
    {
        B1 c = new B1 { kit = kit, etkilesim = interactableLayer, dusman = enemyLayer };
        b1Meshler.Clear();
        CreateFolder(ArtDir, "Meshes");
        CreateFolder(Root, "Audio");

        EditorUtility.DisplayProgressBar("Bölüm 1", "Dokular ve malzemeler", 0.82f);
        B1Dokular();
        B1Malzemeler(c);
        EditorUtility.DisplayProgressBar("Bölüm 1", "Sokak modelleri", 0.84f);
        B1ModelAyarlari(c);
        ModelImporter ilk = AssetImporter.GetAtPath(KarakterAraci.Dir + "/Lykiay_Genc.fbx") as ModelImporter;
        if (ilk == null || ilk.animationType != ModelImporterAnimationType.Legacy) KarakterAraci.Hazirla();
        B1SesAyarlari();
        EditorUtility.DisplayProgressBar("Bölüm 1", "Efektler", 0.86f);
        B1Efektler(c);

        EditorUtility.DisplayProgressBar("Bölüm 1", "Sahne", 0.88f);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SetupLightingForActiveScene();

        c.kok = new GameObject(Bolum1Yonetici.KokAdi).transform;
        c.noktalar = Grup(c.kok, "_Noktalar");
        c.karakterler = Grup(c.kok, "_Karakterler");
        c.gunduz = Grup(c.kok, "_Gunduz");
        c.gece = Grup(c.kok, "_Gece");
        c.yangin = Grup(c.kok, "_Yangin");
        c.evIsiklari = Grup(c.kok, "_EvIsiklari");
        c.setler = Grup(c.kok, "_Setler");
        c.setEv = Grup(c.setler, "Ev");
        c.setSokak = Grup(c.setler, "Sokak");
        c.setYananEv = Grup(c.setler, "YananEv");
        c.efektler = Grup(c.kok, "_Efektler");

        Light gunes = B1Isiklar(c, out Volume volume);
        B1LykiayEvi(c);
        B1Sokak(c);
        B1Lekeler(c);
        B1AnkaEviYangini(c);
        B1YananEvIci(c);
        B1Noktalar(c);
        EditorUtility.DisplayProgressBar("Bölüm 1", "Karakterler", 0.92f);
        GameObject oyuncu = B1Oyuncu(c, P(c, "Ev_Giris"));
        B1Karakterler(c);
        B1Kalabalik(c);
        B1EfektObjeleri(c);
        GokYazisi gok = B1GokYazisi(c);
        Atmosfer atmosfer = B1Atmosfer(c, gunes, volume);
        Camera sinema = B1Kameralar(c, oyuncu);
        B1SesObjesi();

        GameObject spawn = new GameObject("SpawnPoint_Baslangic");
        spawn.transform.position = oyuncu.transform.position;
        spawn.AddComponent<SpawnPoint>();

        GameObject yon = new GameObject("_Bolum1");
        Bolum1Yonetici y = yon.AddComponent<Bolum1Yonetici>();
        SetRef(y, "atmosfer", atmosfer);
        SetRef(y, "gokYazisi", gok);
        SetRef(y, "sinemaKamerasi", sinema);

        // Başlangıç görünümü (editörde açıldığında): akşam, ev ışıkları açık, gündüz/gece/yangın kapalı
        c.gunduz.gameObject.SetActive(false);
        c.gece.gameObject.SetActive(false);
        c.yangin.gameObject.SetActive(false);
        B1AtmosferUygula(B1AtmosferAyarlari()[0], gunes);

        EditorSceneManager.SaveScene(scene, Chapter1Path);
        B1SistemAyari();
        AssetDatabase.SaveAssets();
    }

    private static Transform Grup(Transform parent, string ad)
    {
        GameObject go = new GameObject(ad);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    private static void B1SistemAyari()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ResourcesDir + "/_Systems.prefab");
        if (prefab == null) return;
        GameManager gm = prefab.GetComponent<GameManager>();
        if (gm == null) return;
        SetString(gm, "firstGameplayScene", "Bolum1_SuSatiyorum");
        SetString(gm, "firstSpawnId", "Baslangic");
        EditorUtility.SetDirty(prefab);
        PrefabUtility.SavePrefabAsset(prefab);
    }

    // ================================================================== dokular, malzemeler, modeller

    private static void B1Dokular()
    {
        foreach (string ad in new[] { "T_ArnavutKaldirimi", "T_ArnavutKaldirimi_N", "T_Siva", "T_Siva_N", "T_Ahsap", "T_Toprak", "T_Kiremit" })
        {
            TextureImporter ti = AssetImporter.GetAtPath(TexturesDir + "/" + ad + ".png") as TextureImporter;
            if (ti == null)
            {
                Debug.LogWarning("KurulumAraci: doku yok: " + ad);
                continue;
            }
            bool normal = ad.EndsWith("_N");
            ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.sRGBTexture = !normal;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.mipmapEnabled = true;
            ti.anisoLevel = 4;
            ti.maxTextureSize = 1024;
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.SaveAndReimport();
        }
        // Blender/vfx_dokular.py: alev atlası, duman, kıvılcım, yaprak
        foreach (string ad in new[] { "T_Alev_Atlas", "T_Duman", "T_Kivilcim", "T_Yaprak" })
        {
            TextureImporter ti = AssetImporter.GetAtPath(TexturesDir + "/" + ad + ".png") as TextureImporter;
            if (ti == null)
            {
                Debug.LogWarning("KurulumAraci: doku yok: " + ad);
                continue;
            }
            bool yaprak = ad == "T_Yaprak";
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.alphaSource = yaprak ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
            ti.alphaIsTransparency = !yaprak;
            ti.wrapMode = yaprak ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            ti.mipmapEnabled = true;
            ti.anisoLevel = yaprak ? 4 : 1;
            ti.maxTextureSize = 1024;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();
        }
        // Blender/leke_dokulari.py: çarpımlı lekeler (toz atlası, is, tekerlek izi, duvar dibi kiri)
        foreach (string ad in new[] { "T_Leke_Toz", "T_Leke_Is", "T_Leke_Iz", "T_Leke_Kenar" })
        {
            TextureImporter ti = AssetImporter.GetAtPath(TexturesDir + "/" + ad + ".png") as TextureImporter;
            if (ti == null)
            {
                Debug.LogWarning("KurulumAraci: doku yok: " + ad);
                continue;
            }
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.alphaSource = TextureImporterAlphaSource.FromInput;
            ti.alphaIsTransparency = true;
            ti.wrapModeU = ad == "T_Leke_Kenar" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            ti.wrapModeV = TextureWrapMode.Clamp;
            ti.mipmapEnabled = true;
            ti.anisoLevel = 4;
            ti.maxTextureSize = 1024;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();
        }
    }

    private static Texture2D Doku(string ad)
    {
        return ad == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(TexturesDir + "/" + ad + ".png");
    }

    private static Material B1Lit(B1 c, string ad, string doku, string normal, Color renk, float puruzsuz, Color isima, float normalGucu = 1f, string isimaDokusu = null)
    {
        Material m = LitMaterial(ad, renk, 0f, puruzsuz, isima);
        m.SetTexture("_BaseMap", Doku(doku));
        Texture2D n = Doku(normal);
        m.SetTexture("_BumpMap", n);
        if (n != null)
        {
            m.EnableKeyword("_NORMALMAP");
            m.SetFloat("_BumpScale", normalGucu);
        }
        else
        {
            m.DisableKeyword("_NORMALMAP");
        }
        if (isimaDokusu != null) m.SetTexture("_EmissionMap", Doku(isimaDokusu));
        EditorUtility.SetDirty(m);
        c.mat[ad] = m;
        return m;
    }

    private static void B1Malzemeler(B1 c)
    {
        Color yok = Color.black;
        // Blender/sokak.py'deki malzeme adlarıyla birebir (FBX içe aktarırken bunlara bağlanır)
        B1Lit(c, "M_Siva", "T_Siva", "T_Siva_N", new Color(0.93f, 0.88f, 0.8f), 0.12f, yok, 1.0f);
        B1Lit(c, "M_Siva_Boya", "T_Siva", "T_Siva_N", new Color(0.6f, 0.17f, 0.11f), 0.18f, yok, 1.0f);
        B1Lit(c, "M_Tas", "T_Siva", "T_Siva_N", new Color(0.56f, 0.53f, 0.49f), 0.15f, yok, 1.8f);
        B1Lit(c, "M_Kiremit", "T_Kiremit", null, new Color(0.95f, 0.62f, 0.45f), 0.22f, yok);
        B1Lit(c, "M_Kiremit_Koyu", "T_Kiremit", null, new Color(0.62f, 0.38f, 0.28f), 0.2f, yok);
        B1Lit(c, "M_Ahsap", "T_Ahsap", null, new Color(0.88f, 0.8f, 0.72f), 0.22f, yok);
        B1Lit(c, "M_Ahsap_Koyu", "T_Ahsap", null, new Color(0.46f, 0.38f, 0.32f), 0.2f, yok);
        B1Lit(c, "M_Ahsap_Yanik", "T_Ahsap", null, new Color(0.085f, 0.07f, 0.062f), 0.05f, yok);
        B1Lit(c, "M_Kor", "T_Toprak", null, new Color(0.12f, 0.04f, 0.02f), 0.1f, new Color(1f, 0.32f, 0.07f) * 3.5f, 1f, "T_Toprak");
        B1Lit(c, "M_Kumas_Kirmizi", "T_Siva", null, new Color(0.62f, 0.12f, 0.09f), 0.1f, yok);
        B1Lit(c, "M_Kumas_Krem", "T_Siva", null, new Color(0.9f, 0.84f, 0.68f), 0.1f, yok);
        B1Lit(c, "M_Kumas_Mavi", "T_Siva", null, new Color(0.2f, 0.3f, 0.48f), 0.1f, yok);
        B1Lit(c, "M_Hasir", "T_Ahsap", null, new Color(0.95f, 0.78f, 0.45f), 0.1f, yok);
        B1Lit(c, "M_Pismis_Toprak", null, null, new Color(0.7f, 0.35f, 0.19f), 0.32f, yok);
        B1Lit(c, "M_Siyah_Figur", null, null, new Color(0.05f, 0.045f, 0.04f), 0.55f, yok);
        B1Lit(c, "M_Meyve_Kirmizi", null, null, new Color(0.62f, 0.07f, 0.05f), 0.55f, yok);
        B1Lit(c, "M_Meyve_Yesil", null, null, new Color(0.32f, 0.5f, 0.12f), 0.5f, yok);
        B1Lit(c, "M_Meyve_Turuncu", null, null, new Color(0.88f, 0.45f, 0.07f), 0.5f, yok);
        B1Lit(c, "M_Su", null, null, new Color(0.04f, 0.09f, 0.11f), 0.95f, yok);
        B1Lit(c, "M_Pencere", null, null, new Color(0.025f, 0.02f, 0.018f), 0.3f, yok);
        B1Lit(c, "M_Ip", "T_Ahsap", null, new Color(0.55f, 0.45f, 0.3f), 0.1f, yok);
        B1Lit(c, "M_Ekmek", null, null, new Color(0.72f, 0.48f, 0.22f), 0.2f, yok);
        B1Lit(c, "M_Cuval", "T_Siva", null, new Color(0.62f, 0.5f, 0.34f), 0.08f, yok);
        // sahneye özel
        B1Lit(c, "M_Yol", "T_ArnavutKaldirimi", "T_ArnavutKaldirimi_N", new Color(0.95f, 0.93f, 0.9f), 0.32f, yok, 1.2f);
        B1Lit(c, "M_Yol_Islak", "T_ArnavutKaldirimi", "T_ArnavutKaldirimi_N", new Color(0.62f, 0.6f, 0.58f), 0.62f, yok, 1.2f);
        B1Lit(c, "M_Toprak_Zemin", "T_Toprak", null, new Color(0.9f, 0.84f, 0.76f), 0.06f, yok);
        B1Lit(c, "M_Ic_Zemin", "T_Toprak", null, new Color(0.62f, 0.54f, 0.47f), 0.08f, yok);
        B1Lit(c, "M_Siva_Isli", "T_Siva", "T_Siva_N", new Color(0.2f, 0.16f, 0.13f), 0.06f, yok, 1.4f);
        B1Lit(c, "M_Tahta_Zemin", "T_Ahsap", null, new Color(0.5f, 0.4f, 0.33f), 0.15f, yok);
        B1Lit(c, "M_Tahta_Zemin_Yanik", "T_Ahsap", null, new Color(0.16f, 0.12f, 0.1f), 0.08f, yok);
        B1Lit(c, "M_Kesit", null, null, new Color(0.09f, 0.08f, 0.075f), 0.05f, yok);
        B1Lit(c, "M_Hali", "T_Siva", null, new Color(0.45f, 0.11f, 0.08f), 0.05f, yok);
        B1Lit(c, "M_Yaprak", Doku("T_Yaprak") != null ? "T_Yaprak" : "T_Toprak", null, new Color(0.78f, 0.84f, 0.66f), 0.14f, yok);      // zeytin: gümüşi yeşil
        B1Lit(c, "M_Yaprak_Koyu", Doku("T_Yaprak") != null ? "T_Yaprak" : "T_Toprak", null, new Color(0.46f, 0.6f, 0.4f), 0.1f, yok);   // selvi: koyu yeşil
        B1Lit(c, "M_Kabuk", "T_Ahsap", null, new Color(0.35f, 0.28f, 0.22f), 0.1f, yok);
        // pencereden görünen yangın: aşırı parlak düz renk yerine damarlı ateş dokusu (bloom'da yuvarlak leke olmasın)
        B1Lit(c, "M_Pencere_Ates", null, null, new Color(0.25f, 0.06f, 0.01f), 0.2f, new Color(1f, 0.55f, 0.18f) * 4.2f, 1f, Doku("T_AtesDamar") != null ? "T_AtesDamar" : null);
        // URP Lit ışıması bu pencerelerde oyunda görünmedi (koyu bordo kaldı): yanan pencereler ışıksız (Unlit) HDR malzemeyle parlar
        Material pencereIsik = UnlitMaterial("M_Pencere_Ates_Isik", new Color(1f, 0.24f, 0.04f) * 1.6f);
        pencereIsik.SetTexture("_BaseMap", Doku("T_AtesDamar"));
        EditorUtility.SetDirty(pencereIsik);
        c.mat["M_Pencere_Ates_Isik"] = pencereIsik;
        B1Lit(c, "M_Kor_Parlak", "T_Toprak", null, new Color(0.2f, 0.05f, 0.01f), 0.1f, new Color(1f, 0.45f, 0.1f) * 7f, 1f, "T_Toprak");
        bool vfxDoku = Doku("T_Alev_Atlas") != null;
        c.duman = ParticleMaterial("M_Parcacik_Duman", vfxDoku ? "T_Duman" : "T_YumusakDaire", new Color(0.32f, 0.29f, 0.27f, 0.85f), false, 0.6f);
        c.alevMat = vfxDoku ? ParticleMaterial("M_Parcacik_Alev", "T_Alev_Atlas", new Color(1.9f, 1.75f, 1.6f, 1f), true, 0.3f) : c.kit.fire;
        c.kivilcimMat = vfxDoku ? ParticleMaterial("M_Parcacik_Kivilcim", "T_Kivilcim", new Color(2.6f, 2.4f, 2.2f, 1f), true, 0.1f) : c.kit.fire;
        B1LekeMalzemeleri(c);
        foreach (KeyValuePair<string, Material> pair in c.kit.lit)
        {
            if (!c.mat.ContainsKey(pair.Key)) c.mat[pair.Key] = pair.Value;
        }
    }

    private const string LekeShaderPath = ArtDir + "/Shaders/CarpimLeke.shader";

    /// <summary>Çarpımlı leke malzemesi (GameCore/CarpimLeke). Shader ya da doku yoksa malzeme kurulmaz, leke de konmaz.</summary>
    private static void LekeMalzemesi(B1 c, string ad, string doku, Color ton, Vector4 dokuST)
    {
        Shader sh = AssetDatabase.LoadAssetAtPath<Shader>(LekeShaderPath);
        Texture2D t = Doku(doku);
        if (sh == null || ShaderUtil.ShaderHasError(sh) || t == null)
        {
            Debug.LogWarning("KurulumAraci: leke malzemesi kurulamadı (shader/doku yok): " + ad);
            return;
        }
        Material m = LoadOrCreateMaterial(ad, sh);
        m.SetTexture("_BaseMap", t);
        m.SetTextureScale("_BaseMap", new Vector2(dokuST.x, dokuST.y));
        m.SetTextureOffset("_BaseMap", new Vector2(dokuST.z, dokuST.w));
        m.SetColor("_BaseColor", ton);
        m.renderQueue = (int)RenderQueue.Transparent - 100;
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        c.mat[ad] = m;
    }

    private static void B1LekeMalzemeleri(B1 c)
    {
        for (int i = 0; i < 4; i++)
        {
            Vector4 hucre = new Vector4(0.5f, 0.5f, (i % 2) * 0.5f, (i / 2) * 0.5f);
            LekeMalzemesi(c, "M_Leke_Toz_" + i, "T_Leke_Toz", new Color(0.76f, 0.66f, 0.54f, 0.85f), hucre);
            LekeMalzemesi(c, "M_Leke_Islak_" + i, "T_Leke_Toz", new Color(0.5f, 0.52f, 0.56f, 0.9f), hucre);
            LekeMalzemesi(c, "M_Leke_Ot_" + i, "T_Leke_Toz", new Color(0.7f, 0.77f, 0.52f, 0.85f), hucre);
        }
        LekeMalzemesi(c, "M_Leke_Iz", "T_Leke_Iz", new Color(0.74f, 0.66f, 0.56f, 0.55f), new Vector4(1f, 1f, 0f, 0f));
        LekeMalzemesi(c, "M_Leke_Kenar", "T_Leke_Kenar", new Color(0.62f, 0.55f, 0.47f, 0.85f), new Vector4(4f, 1f, 0f, 0f));
        LekeMalzemesi(c, "M_Leke_Kenar_Kisa", "T_Leke_Kenar", new Color(0.62f, 0.55f, 0.47f, 0.85f), new Vector4(1f, 1f, 0f, 0f));
        LekeMalzemesi(c, "M_Leke_Is", "T_Leke_Is", new Color(0.3f, 0.26f, 0.23f, 0.95f), new Vector4(1f, 1f, 0f, 0f));
    }

    /// <summary>Düz leke (Quad). yatay: yere yatırılır (u = yerel x, v = yerel z); dikey: duvara dik, kaynak (v=0) altta.</summary>
    private static void Leke(B1 c, Transform p, string ad, string mat, Vector3 konum, float yaw, Vector2 boyut, bool dikey = false)
    {
        if (!c.mat.TryGetValue(mat, out Material m) || m == null) return;
        GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(q.GetComponent<Collider>());
        q.name = ad;
        q.transform.SetParent(p, false);
        q.transform.SetPositionAndRotation(konum, dikey ? Quaternion.Euler(0f, yaw, 0f) : Quaternion.Euler(90f, yaw, 0f));
        q.transform.localScale = new Vector3(boyut.x, boyut.y, 1f);
        MeshRenderer r = q.GetComponent<MeshRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.lightProbeUsage = LightProbeUsage.Off;
        r.reflectionProbeUsage = ReflectionProbeUsage.Off;
    }

    /// <summary>Bir alana rastgele (sabit tohumlu) toz/ot lekeleri dağıtır.</summary>
    private static void LekeDagit(B1 c, Transform p, System.Random r, string ad, string malzemeOn, int adet, Rect alan, float enAz, float enCok)
    {
        for (int i = 0; i < adet; i++)
        {
            float x = alan.xMin + (float)r.NextDouble() * alan.width;
            float z = alan.yMin + (float)r.NextDouble() * alan.height;
            float b = Mathf.Lerp(enAz, enCok, (float)r.NextDouble());
            float oran = Mathf.Lerp(0.75f, 1.25f, (float)r.NextDouble());
            Leke(c, p, ad + "_" + i, malzemeOn + r.Next(4), new Vector3(x, 0.03f, z), r.Next(360), new Vector2(b * oran, b / oran));
        }
    }

    private static void B1ModelAyarlari(B1 c)
    {
        foreach (string ad in SokakModelleri)
        {
            string yol = SokakDir + "/" + ad + ".fbx";
            ModelImporter mi = AssetImporter.GetAtPath(yol) as ModelImporter;
            if (mi == null)
            {
                Debug.LogWarning("KurulumAraci: sokak modeli yok: " + yol);
                continue;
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
            mi.addCollider = !KucukEsyalar.Contains(ad);
            mi.importNormals = ModelImporterNormals.Calculate;
            mi.normalSmoothingAngle = 50f;
            foreach (KeyValuePair<string, Material> pair in c.mat)
            {
                mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), pair.Value);
            }
            mi.SaveAndReimport();
        }
    }

    private static GameObject Esya(string ad, Transform parent, Vector3 konum, float yaw, float olcek = 1f, bool statik = true)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(SokakDir + "/" + ad + ".fbx");
        if (asset == null)
        {
            Debug.LogWarning("KurulumAraci: model yok: " + ad);
            return null;
        }
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
        go.transform.position = konum;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.localScale = Vector3.one * olcek;
        if (statik)
        {
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;
        }
        return go;
    }

    private static GameObject EsyaDon(string ad, Transform parent, Vector3 konum, Vector3 euler, float olcek = 1f)
    {
        GameObject go = Esya(ad, parent, konum, 0f, olcek);
        if (go != null) go.transform.rotation = Quaternion.Euler(euler);
        return go;
    }

    // ================================================================== mesh yardımcıları

    private static Mesh MeshKaydet(Mesh m, string ad)
    {
        string yol = MeshDir + "/" + ad + ".asset";
        Mesh eski = AssetDatabase.LoadAssetAtPath<Mesh>(yol);
        if (eski != null)
        {
            eski.Clear();
            EditorUtility.CopySerialized(m, eski);
            eski.name = ad;
            EditorUtility.SetDirty(eski);
            return eski;
        }
        m.name = ad;
        AssetDatabase.CreateAsset(m, yol);
        return m;
    }

    private static string Anahtar(string onek, params float[] d)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder(onek);
        foreach (float f in d) sb.Append('_').Append(Mathf.RoundToInt(f * 1000f));
        return sb.ToString();
    }

    /// <summary>Merkezli kutu; her yüzde dünya ölçeğinde UV (1 UV = 2 m).</summary>
    private static Mesh KutuMesh(Vector3 s)
    {
        string key = Anahtar("Kutu", s.x, s.y, s.z);
        if (b1Meshler.TryGetValue(key, out Mesh hazir)) return hazir;
        Vector3 h = s * 0.5f;
        List<Vector3> v = new List<Vector3>();
        List<Vector3> n = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<int> tri = new List<int>();
        void Yuz(Vector3 merkez, Vector3 sag, Vector3 yukari, Vector3 normal, float w, float hgt)
        {
            int i0 = v.Count;
            Vector3 a = merkez - sag * (w * 0.5f) - yukari * (hgt * 0.5f);
            v.Add(a);
            v.Add(a + sag * w);
            v.Add(a + sag * w + yukari * hgt);
            v.Add(a + yukari * hgt);
            for (int k = 0; k < 4; k++) n.Add(normal);
            uv.Add(new Vector2(0f, 0f));
            uv.Add(new Vector2(w * 0.5f, 0f));
            uv.Add(new Vector2(w * 0.5f, hgt * 0.5f));
            uv.Add(new Vector2(0f, hgt * 0.5f));
            tri.Add(i0); tri.Add(i0 + 2); tri.Add(i0 + 1);
            tri.Add(i0); tri.Add(i0 + 3); tri.Add(i0 + 2);
        }
        Yuz(new Vector3(0, 0, -h.z), Vector3.right, Vector3.up, Vector3.back, s.x, s.y);
        Yuz(new Vector3(0, 0, h.z), Vector3.left, Vector3.up, Vector3.forward, s.x, s.y);
        Yuz(new Vector3(h.x, 0, 0), Vector3.forward, Vector3.up, Vector3.right, s.z, s.y);
        Yuz(new Vector3(-h.x, 0, 0), Vector3.back, Vector3.up, Vector3.left, s.z, s.y);
        Yuz(new Vector3(0, h.y, 0), Vector3.right, Vector3.forward, Vector3.up, s.x, s.z);
        Yuz(new Vector3(0, -h.y, 0), Vector3.right, Vector3.back, Vector3.down, s.x, s.z);
        Mesh m = new Mesh();
        m.SetVertices(v);
        m.SetNormals(n);
        m.SetUVs(0, uv);
        m.SetTriangles(tri, 0);
        m.RecalculateBounds();
        m.RecalculateTangents();
        m = MeshKaydet(m, key);
        b1Meshler[key] = m;
        return m;
    }

    /// <summary>Yere yatık dörtgen; UV dünya konumundan (bitişik zeminlerde dikiş olmaz).</summary>
    private static Mesh ZeminMesh(string ad, Vector3 merkez, float w, float d)
    {
        Vector3 h = new Vector3(w * 0.5f, 0f, d * 0.5f);
        Vector3[] v =
        {
            new Vector3(-h.x, 0, -h.z), new Vector3(h.x, 0, -h.z), new Vector3(h.x, 0, h.z), new Vector3(-h.x, 0, h.z)
        };
        Vector2[] uv = new Vector2[4];
        for (int i = 0; i < 4; i++) uv[i] = new Vector2((v[i].x + merkez.x) * 0.5f, (v[i].z + merkez.z) * 0.5f);
        Mesh m = new Mesh();
        m.vertices = v;
        m.uv = uv;
        m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
        m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        m.RecalculateBounds();
        m.RecalculateTangents();
        return MeshKaydet(m, "Zemin_" + ad);
    }

    private static Mesh KureMesh(int dilim = 10, int halka = 7)
    {
        string key = Anahtar("Kure", dilim, halka);
        if (b1Meshler.TryGetValue(key, out Mesh hazir)) return hazir;
        List<Vector3> v = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<int> tri = new List<int>();
        for (int r = 0; r <= halka; r++)
        {
            float t = (float)r / halka;
            float phi = Mathf.PI * t;
            for (int s = 0; s <= dilim; s++)
            {
                float u = (float)s / dilim;
                float th = Mathf.PI * 2f * u;
                v.Add(new Vector3(Mathf.Sin(phi) * Mathf.Cos(th), -Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(th)) * 0.5f);
                uv.Add(new Vector2(u * 2f, t));
            }
        }
        for (int r = 0; r < halka; r++)
        {
            for (int s = 0; s < dilim; s++)
            {
                int a = r * (dilim + 1) + s;
                int b = a + dilim + 1;
                tri.Add(a); tri.Add(a + 1); tri.Add(b);
                tri.Add(a + 1); tri.Add(b + 1); tri.Add(b);
            }
        }
        Mesh m = new Mesh();
        m.SetVertices(v);
        m.SetUVs(0, uv);
        m.SetTriangles(tri, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        m.RecalculateTangents();
        m = MeshKaydet(m, key);
        b1Meshler[key] = m;
        return m;
    }

    private static Mesh SilindirMesh(int dilim = 8)
    {
        string key = Anahtar("Silindir", dilim);
        if (b1Meshler.TryGetValue(key, out Mesh hazir)) return hazir;
        List<Vector3> v = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<int> tri = new List<int>();
        for (int s = 0; s <= dilim; s++)
        {
            float u = (float)s / dilim;
            float th = Mathf.PI * 2f * u;
            Vector3 p = new Vector3(Mathf.Cos(th) * 0.5f, 0f, Mathf.Sin(th) * 0.5f);
            v.Add(p);
            v.Add(p + Vector3.up);
            uv.Add(new Vector2(u, 0f));
            uv.Add(new Vector2(u, 1f));
        }
        for (int s = 0; s < dilim; s++)
        {
            int a = s * 2;
            tri.Add(a); tri.Add(a + 1); tri.Add(a + 2);
            tri.Add(a + 1); tri.Add(a + 3); tri.Add(a + 2);
        }
        Mesh m = new Mesh();
        m.SetVertices(v);
        m.SetUVs(0, uv);
        m.SetTriangles(tri, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        m = MeshKaydet(m, key);
        b1Meshler[key] = m;
        return m;
    }

    private static GameObject MeshObje(Transform parent, string ad, Mesh mesh, Material mat, Vector3 konum, Quaternion don, Vector3 olcek, bool golge = true)
    {
        GameObject go = new GameObject(ad);
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(konum, don);
        go.transform.localScale = olcek;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = golge ? ShadowCastingMode.On : ShadowCastingMode.Off;
        go.isStatic = true;
        return go;
    }

    private static GameObject Kutu(B1 c, Transform parent, string ad, Vector3 merkez, Vector3 boyut, string mat, bool carpisma = true, float yaw = 0f)
    {
        GameObject go = MeshObje(parent, ad, KutuMesh(boyut), M(c, mat), merkez, Quaternion.Euler(0f, yaw, 0f), Vector3.one);
        if (carpisma) go.AddComponent<BoxCollider>().size = boyut;
        return go;
    }

    private static void Zemin(B1 c, Transform parent, string ad, Vector3 merkez, float w, float d, string mat, bool carpisma)
    {
        GameObject go = MeshObje(parent, ad, ZeminMesh(ad, merkez, w, d), M(c, mat), merkez, Quaternion.identity, Vector3.one, false);
        if (carpisma)
        {
            BoxCollider b = go.AddComponent<BoxCollider>();
            b.size = new Vector3(w, 1f, d);
            b.center = new Vector3(0f, -0.5f, 0f);
        }
    }

    private static void Carpisma(Transform parent, string ad, Vector3 merkez, Vector3 boyut)
    {
        CreateWall(parent, ad, merkez, boyut);
    }

    private static Material M(B1 c, string ad)
    {
        if (c.mat.TryGetValue(ad, out Material m)) return m;
        Debug.LogWarning("KurulumAraci: malzeme yok: " + ad);
        return c.kit.lit["M_Tas"];
    }

    /// <summary>X boyunca duvar (z sabit). kesik: kameraya bakan alçak duvar, çarpışması tam boy.</summary>
    private static void DuvarX(B1 c, Transform p, string ad, float x0, float x1, float z, float y0, float boy, float kal, string mat, bool kesik, float kesikBoy = 1.0f)
    {
        float w = x1 - x0;
        if (w <= 0.01f) return;
        float gorunen = kesik ? kesikBoy : boy;
        Kutu(c, p, ad, new Vector3((x0 + x1) * 0.5f, y0 + gorunen * 0.5f, z), new Vector3(w, gorunen, kal), mat, !kesik);
        if (kesik)
        {
            Kutu(c, p, ad + "_Kesit", new Vector3((x0 + x1) * 0.5f, y0 + gorunen + 0.01f, z), new Vector3(w + 0.004f, 0.02f, kal + 0.004f), "M_Kesit", false);
            Carpisma(p, ad + "_Carpisma", new Vector3((x0 + x1) * 0.5f, y0 + boy * 0.5f, z), new Vector3(w, boy, kal));
        }
    }

    /// <summary>Z boyunca duvar (x sabit).</summary>
    private static void DuvarZ(B1 c, Transform p, string ad, float z0, float z1, float x, float y0, float boy, float kal, string mat, bool kesik, float kesikBoy = 1.0f)
    {
        float d = z1 - z0;
        if (d <= 0.01f) return;
        float gorunen = kesik ? kesikBoy : boy;
        Kutu(c, p, ad, new Vector3(x, y0 + gorunen * 0.5f, (z0 + z1) * 0.5f), new Vector3(kal, gorunen, d), mat, !kesik);
        if (kesik)
        {
            Kutu(c, p, ad + "_Kesit", new Vector3(x, y0 + gorunen + 0.01f, (z0 + z1) * 0.5f), new Vector3(kal + 0.004f, 0.02f, d + 0.004f), "M_Kesit", false);
            Carpisma(p, ad + "_Carpisma", new Vector3(x, y0 + boy * 0.5f, (z0 + z1) * 0.5f), new Vector3(kal, boy, d));
        }
    }

    private static void Agac(B1 c, Transform p, Vector3 konum, float boy, bool selvi)
    {
        Transform t = Grup(p, selvi ? "Selvi" : "Zeytin");
        int tohum = Mathf.Abs(Mathf.RoundToInt(konum.x * 7.3f + konum.z * 3.1f)) % 5;
        Mesh silindir = SilindirMesh(8);
        if (selvi)
        {
            // selvi: ince uzun, alev biçimli, üst üste üç yumru gövde
            MeshObje(t, "Govde", silindir, M(c, "M_Kabuk"), konum, Quaternion.identity, new Vector3(0.24f, boy * 0.25f, 0.24f));
            float[] y = { 0.36f, 0.6f, 0.83f };
            float[] g = { 1.25f, 1.05f, 0.7f };
            float[] h = { 0.5f, 0.46f, 0.36f };
            for (int i = 0; i < y.Length; i++)
            {
                MeshObje(t, "Yaprak_" + i, YaprakMesh(tohum + i), M(c, "M_Yaprak_Koyu"), konum + Vector3.up * (boy * y[i]),
                    Quaternion.Euler(0f, i * 70f + tohum * 20f, 0f), new Vector3(g[i], boy * h[i], g[i]));
            }
        }
        else
        {
            // zeytin: eğri gövde, iki dal ve 7 yumru yaprak öbeği (gümüşi yeşil)
            MeshObje(t, "Govde", silindir, M(c, "M_Kabuk"), konum, Quaternion.Euler(0f, tohum * 30f, 7f), new Vector3(0.34f, boy * 0.42f, 0.34f));
            MeshObje(t, "Dal_1", silindir, M(c, "M_Kabuk"), konum + new Vector3(0.1f, boy * 0.34f, 0f), Quaternion.Euler(0f, 20f + tohum * 30f, 38f), new Vector3(0.16f, boy * 0.26f, 0.16f));
            MeshObje(t, "Dal_2", silindir, M(c, "M_Kabuk"), konum + new Vector3(-0.05f, boy * 0.36f, 0.05f), Quaternion.Euler(0f, 200f + tohum * 30f, 34f), new Vector3(0.14f, boy * 0.24f, 0.14f));
            float[] ox = { 0f, 0.95f, -0.85f, 0.3f, -0.3f, 0.6f, -0.55f };
            float[] oz = { 0f, 0.35f, 0.25f, -0.85f, 0.8f, -0.4f, -0.45f };
            float[] oy = { 0.8f, 0.64f, 0.68f, 0.62f, 0.7f, 0.9f, 0.86f };
            float[] os = { 2.0f, 1.45f, 1.5f, 1.35f, 1.3f, 1.2f, 1.15f };
            for (int i = 0; i < ox.Length; i++)
            {
                MeshObje(t, "Yaprak_" + i, YaprakMesh(tohum + i), M(c, i % 3 == 2 ? "M_Yaprak_Koyu" : "M_Yaprak"), konum + new Vector3(ox[i], boy * oy[i], oz[i]),
                    Quaternion.Euler(0f, i * 47f, 0f), new Vector3(os[i], os[i] * 0.66f, os[i] * 0.92f));
            }
        }
        Carpisma(t, "Carpisma", konum + Vector3.up, new Vector3(0.45f, 2f, 0.45f));
    }

    /// <summary>Yumru yumru yaprak öbeği: gürültüyle şişirilmiş küre (5 farklı biçim, önbellekli).</summary>
    private static Mesh YaprakMesh(int tohum)
    {
        tohum = ((tohum % 5) + 5) % 5;
        string key = "Yaprak_" + tohum;
        if (b1Meshler.TryGetValue(key, out Mesh hazir)) return hazir;
        const int dilim = 18, halka = 12;
        List<Vector3> v = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<int> tri = new List<int>();
        float a = 1.7f + tohum * 0.37f, b = 2.3f + tohum * 0.21f, d = 0.9f + tohum * 0.53f;
        for (int r = 0; r <= halka; r++)
        {
            float t = (float)r / halka;
            float phi = Mathf.PI * t;
            for (int s = 0; s <= dilim; s++)
            {
                float u = (float)s / dilim;
                float th = Mathf.PI * 2f * (s == dilim ? 0f : u);
                Vector3 n = new Vector3(Mathf.Sin(phi) * Mathf.Cos(th), -Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(th));
                float yumru = 0.16f * Mathf.Sin(n.x * 3.1f * a + d) * Mathf.Sin(n.y * 2.9f * b + 1.3f * d) * Mathf.Sin(n.z * 3.3f * a + 2.1f)
                            + 0.07f * Mathf.Sin(n.x * 7.3f + n.z * 6.1f + d * 2f) + 0.05f * Mathf.Sin(n.y * 8.7f + n.x * 5.3f + a);
                float alt = n.y < -0.4f ? (n.y + 0.4f) * 0.35f : 0f; // alt taraf hafif düz
                v.Add(n * (0.5f * (1f + yumru + alt)));
                uv.Add(new Vector2(u * 3f, t * 1.5f));
            }
        }
        for (int r = 0; r < halka; r++)
        {
            for (int s = 0; s < dilim; s++)
            {
                int i0 = r * (dilim + 1) + s;
                int i1 = i0 + dilim + 1;
                tri.Add(i0); tri.Add(i0 + 1); tri.Add(i1);
                tri.Add(i0 + 1); tri.Add(i1 + 1); tri.Add(i1);
            }
        }
        Mesh m = new Mesh();
        m.SetVertices(v);
        m.SetUVs(0, uv);
        m.SetTriangles(tri, 0);
        m.RecalculateNormals();
        // dikiş yerindeki normalleri birleştir (s=0 ile s=dilim aynı nokta)
        Vector3[] nr = m.normals;
        for (int r = 0; r <= halka; r++)
        {
            int i0 = r * (dilim + 1), i1 = i0 + dilim;
            Vector3 o = (nr[i0] + nr[i1]).normalized;
            nr[i0] = o;
            nr[i1] = o;
        }
        m.normals = nr;
        m.RecalculateBounds();
        m.RecalculateTangents();
        m = MeshKaydet(m, key);
        b1Meshler[key] = m;
        return m;
    }

    private static GameObject Sandik(B1 c, Transform p, string ad, Vector3 konum, float yaw, Vector3 boyut, bool yanik)
    {
        Transform t = Grup(p, ad);
        t.SetPositionAndRotation(konum, Quaternion.Euler(0f, yaw, 0f));
        string govde = yanik ? "M_Ahsap_Yanik" : "M_Ahsap_Koyu";
        GameObject g = MeshObje(t, "Govde", KutuMesh(boyut), M(c, govde), konum + Vector3.up * (boyut.y * 0.5f), Quaternion.Euler(0f, yaw, 0f), Vector3.one);
        g.AddComponent<BoxCollider>().size = boyut;
        Vector3 serit = new Vector3(0.06f, boyut.y + 0.02f, boyut.z + 0.02f);
        for (int i = -1; i <= 1; i += 2)
        {
            Vector3 off = Quaternion.Euler(0f, yaw, 0f) * new Vector3(i * boyut.x * 0.32f, boyut.y * 0.5f, 0f);
            MeshObje(t, "Serit", KutuMesh(serit), M(c, "M_Metal_Koyu"), konum + off, Quaternion.Euler(0f, yaw, 0f), Vector3.one);
        }
        Vector3 kapak = Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, boyut.y + 0.03f, 0f);
        MeshObje(t, "Kapak", KutuMesh(new Vector3(boyut.x + 0.04f, 0.06f, boyut.z + 0.04f)), M(c, govde), konum + kapak, Quaternion.Euler(0f, yaw, 0f), Vector3.one);
        return t.gameObject;
    }

    // ================================================================== ışık, volume

    private static Light B1Isiklar(B1 c, out Volume volume)
    {
        GameObject gunesGo = new GameObject("Gunes");
        Light gunes = gunesGo.AddComponent<Light>();
        gunes.type = UnityEngine.LightType.Directional;
        gunes.shadows = LightShadows.Soft;
        gunes.shadowStrength = 0.85f;
        gunes.shadowBias = 0.04f;
        gunes.shadowNormalBias = 0.3f;
        gunes.intensity = 0.6f;
        gunesGo.transform.rotation = Quaternion.Euler(40f, 80f, 0f);

        GameObject volumeGo = new GameObject("Global Volume");
        volume = volumeGo.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 1f;
        volume.sharedProfile = B1VolumeProfili();
        return gunes;
    }

    private static VolumeProfile B1VolumeProfili()
    {
        string path = SettingsDir + "/Bolum1Profil.asset";
        AssetDatabase.DeleteAsset(path);
        VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);

        Tonemapping tonemapping = profile.Add<Tonemapping>(true);
        tonemapping.mode.Override(TonemappingMode.ACES);

        Bloom bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(1.0f);
        bloom.intensity.Override(0.75f);
        bloom.scatter.Override(0.72f);

        Vignette vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.24f);
        vignette.smoothness.Override(0.5f);

        ColorAdjustments color = profile.Add<ColorAdjustments>(true);
        color.postExposure.Override(0.5f);
        color.contrast.Override(10f);
        color.saturation.Override(-10f);
        color.colorFilter.Override(new Color(1f, 0.95f, 0.9f));

        FilmGrain grain = profile.Add<FilmGrain>(true);
        grain.type.Override(FilmGrainLookup.Thin1);
        grain.intensity.Override(0.18f);
        grain.response.Override(0.85f);

        foreach (VolumeComponent component in profile.components)
        {
            component.name = component.GetType().Name;
            AssetDatabase.AddObjectToAsset(component, profile);
        }
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        return profile;
    }

    private static Light Isik(Transform parent, string ad, Vector3 konum, Color renk, float siddet, float menzil, bool titrek, bool golge = false)
    {
        GameObject go = new GameObject(ad);
        go.transform.SetParent(parent, false);
        go.transform.position = konum;
        Light l = go.AddComponent<Light>();
        l.type = UnityEngine.LightType.Point;
        l.color = renk;
        l.intensity = siddet;
        l.range = menzil;
        l.shadows = golge ? LightShadows.Soft : LightShadows.None;
        if (golge)
        {
            l.shadowStrength = 0.9f;
            l.shadowBias = 0.05f;
            l.shadowNormalBias = 0.4f;
        }
        if (titrek)
        {
            FlickerLight f = go.AddComponent<FlickerLight>();
            SetFloat(f, "baseIntensity", siddet);
            SetFloat(f, "flickerAmount", siddet * 0.22f);
        }
        return l;
    }

    private static Light Spot(Transform parent, string ad, Vector3 konum, Vector3 bakis, Color renk, float siddet, float menzil, float aci, bool golge)
    {
        GameObject go = new GameObject(ad);
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(konum, Quaternion.LookRotation(bakis - konum));
        Light l = go.AddComponent<Light>();
        l.type = UnityEngine.LightType.Spot;
        l.color = renk;
        l.intensity = siddet;
        l.range = menzil;
        l.spotAngle = aci;
        l.innerSpotAngle = aci * 0.45f;
        l.shadows = golge ? LightShadows.Soft : LightShadows.None;
        return l;
    }

    // ================================================================== Lykiay'ın evi (x -45..-33, z -3..3)

    private static void B1LykiayEvi(B1 c)
    {
        Transform ev = c.setEv;
        Transform dis = Grup(ev, "Dis");
        const float x0 = -45f, x1 = -33f, xb = -37f, z0 = -3f, z1 = 3f, H = 3.2f, K = 0.3f;

        // zeminler
        Zemin(c, ev, "Ev_Ic", new Vector3((x0 + x1) * 0.5f, 0.01f, 0f), x1 - x0, z1 - z0, "M_Ic_Zemin", false);
        Zemin(c, dis, "Ev_Dis", new Vector3(-40f, 0f, -2f), 44f, 36f, "M_Toprak_Zemin", true);
        Zemin(c, dis, "Ev_Patika", new Vector3(-42.9f, 0.012f, -9.5f), 2.4f, 12.4f, "M_Yol", false);
        Kutu(c, ev, "Hali", new Vector3(-41f, 0.02f, 0.55f), new Vector3(2.8f, 0.02f, 1.9f), "M_Hali", false);
        Kutu(c, ev, "Hali_Kenar", new Vector3(-41f, 0.015f, 0.55f), new Vector3(3.0f, 0.02f, 2.1f), "M_Kumas_Krem", false);
        Kutu(c, ev, "Kilim_Oda", new Vector3(-34.9f, 0.02f, 1.6f), new Vector3(1.0f, 0.02f, 1.8f), "M_Kumas_Mavi", false);

        // arka duvarlar (kuzey, doğu) tam boy; kameraya bakanlar (güney, batı, ara duvar) kesik
        DuvarX(c, ev, "Duvar_Kuzey", x0 - K * 0.5f, x1 + K * 0.5f, z1, 0f, H, K, "M_Siva", false);
        DuvarZ(c, ev, "Duvar_Dogu", z0 - K * 0.5f, z1 + K * 0.5f, x1, 0f, H, K, "M_Siva", false);
        DuvarX(c, ev, "Duvar_Guney_1", x0 - K * 0.5f, -43.5f, z0, 0f, H, K, "M_Siva", true);
        DuvarX(c, ev, "Duvar_Guney_2", -42.3f, x1 + K * 0.5f, z0, 0f, H, K, "M_Siva", true);
        DuvarZ(c, ev, "Duvar_Bati", z0 - K * 0.5f, z1 + K * 0.5f, x0, 0f, H, K, "M_Siva", true);
        DuvarZ(c, ev, "Ara_Duvar_1", z0 + K * 0.5f, -0.6f, xb, 0f, H, 0.2f, "M_Siva", true, 1.1f);
        DuvarZ(c, ev, "Ara_Duvar_2", 0.6f, z1 - K * 0.5f, xb, 0f, H, 0.2f, "M_Siva", true, 1.1f);
        // iç boya şeridi ve süpürgelik
        Kutu(c, ev, "Boya_Kuzey", new Vector3((x0 + x1) * 0.5f, 0.45f, z1 - K * 0.5f - 0.011f), new Vector3(x1 - x0, 0.9f, 0.02f), "M_Siva_Boya", false);
        Kutu(c, ev, "Boya_Dogu", new Vector3(x1 - K * 0.5f - 0.011f, 0.45f, 0f), new Vector3(0.02f, 0.9f, z1 - z0), "M_Siva_Boya", false);
        Kutu(c, ev, "Esik", new Vector3(-42.9f, 0.04f, z0), new Vector3(1.3f, 0.08f, 0.45f), "M_Tas", false);
        // kapı çerçevesi (tam boy direkler, kesik duvarın içinde kapı okunur)
        Kutu(c, ev, "Kapi_Direk_1", new Vector3(-43.55f, 1.15f, z0), new Vector3(0.14f, 2.3f, 0.36f), "M_Ahsap_Koyu", true);
        Kutu(c, ev, "Kapi_Direk_2", new Vector3(-42.25f, 1.15f, z0), new Vector3(0.14f, 2.3f, 0.36f), "M_Ahsap_Koyu", true);
        Kutu(c, ev, "Kapi_Ust", new Vector3(-42.9f, 2.36f, z0), new Vector3(1.5f, 0.16f, 0.38f), "M_Ahsap_Koyu", false);
        Kutu(c, ev, "OdaKapi_Direk_1", new Vector3(xb, 1.1f, -0.66f), new Vector3(0.24f, 2.2f, 0.12f), "M_Ahsap_Koyu", true);
        Kutu(c, ev, "OdaKapi_Direk_2", new Vector3(xb, 1.1f, 0.66f), new Vector3(0.24f, 2.2f, 0.12f), "M_Ahsap_Koyu", true);
        Kutu(c, ev, "OdaKapi_Ust", new Vector3(xb, 2.26f, 0f), new Vector3(0.26f, 0.14f, 1.46f), "M_Ahsap_Koyu", false);
        Kutu(c, ev, "Perde", new Vector3(xb + 0.04f, 1.25f, 0.42f), new Vector3(0.02f, 1.9f, 0.42f), "M_Kumas_Kirmizi", false);
        // tavan kirişleri (yalnızca arka duvarların üstünde görünür uçlar)
        for (int i = 0; i < 6; i++)
        {
            float x = x0 + 1.0f + i * 2.0f;
            Kutu(c, ev, "Kiris_" + i, new Vector3(x, H - 0.12f, z1 - 0.55f), new Vector3(0.16f, 0.2f, 0.8f), "M_Ahsap_Koyu", false);
        }
        // pencereler (iç yüzde koyu boşluk + çerçeve + kepenk)
        PencereIc(c, ev, "Pencere_Oda", new Vector3(x1 - K * 0.5f - 0.02f, 1.75f, -1.4f), 90f);
        PencereIc(c, ev, "Pencere_Salon", new Vector3(-39.2f, 1.75f, z1 - K * 0.5f - 0.02f), 0f);

        // salon eşyaları
        Esya("Masa", ev, new Vector3(-41f, 0f, 0.5f), 0f);
        Esya("Sedir", ev, new Vector3(-41.2f, 0f, 1.45f), 0f);
        Esya("Tabure", ev, new Vector3(-39.75f, 0f, 0.5f), 0f);
        Esya("Tabure", ev, new Vector3(-42.3f, 0f, 0.42f), 40f);
        Esya("Kandil", ev, new Vector3(-40.65f, 0.77f, 0.38f), 30f);
        Esya("Dolap", ev, new Vector3(-44.35f, 0f, 2.6f), 0f);
        Esya("Fici", ev, new Vector3(-38.0f, 0f, 2.45f), 0f);
        Esya("Cuval", ev, new Vector3(-38.75f, 0f, 2.55f), 30f);
        Esya("Sepet", ev, new Vector3(-37.9f, 0f, 1.7f), 0f);
        Esya("Testi", ev, new Vector3(-44.6f, 0f, 1.6f), 0f, 1.25f);
        // ocak
        Kutu(c, ev, "Ocak", new Vector3(-42.75f, 0.42f, 2.55f), new Vector3(1.5f, 0.84f, 0.8f), "M_Tas", true);
        Kutu(c, ev, "Ocak_Ic", new Vector3(-42.75f, 0.62f, 2.3f), new Vector3(1.0f, 0.44f, 0.3f), "M_Pencere", false);
        Kutu(c, ev, "Ocak_Is", new Vector3(-42.75f, 1.9f, z1 - K * 0.5f - 0.012f), new Vector3(1.3f, 2.1f, 0.02f), "M_Siva_Isli", false);
        Kutu(c, ev, "Ocak_Kor", new Vector3(-42.75f, 0.5f, 2.38f), new Vector3(0.7f, 0.06f, 0.2f), "M_Kor", false);
        // raf ve testiler
        Kutu(c, ev, "Raf", new Vector3(-39.6f, 1.55f, z1 - K * 0.5f - 0.16f), new Vector3(1.8f, 0.05f, 0.3f), "M_Ahsap_Koyu", false);
        for (int i = 0; i < 4; i++) Esya("Testi", ev, new Vector3(-40.3f + i * 0.45f, 1.575f, z1 - K * 0.5f - 0.17f), i * 50f, 0.55f + 0.08f * (i % 2));
        // su testileri (görev)
        Transform testiler = Grup(ev, "Testiler_Dolu");
        Esya("Testi_Grubu", testiler, new Vector3(-44.25f, 0f, -2.35f), 20f, 1.1f);
        Esya("Testi", testiler, new Vector3(-43.75f, 0f, -2.55f), 140f, 1.15f);
        Esya("Kova", ev, new Vector3(-44.55f, 0f, -1.6f), 0f);

        // Lykiay'ın odası
        Esya("Yatak", ev, new Vector3(-33.72f, 0f, 1.75f), 90f);
        Sandik(c, ev, "Oda_Sandik", new Vector3(-36.35f, 0f, 2.5f), 0f, new Vector3(0.9f, 0.5f, 0.5f), false);
        Esya("Testi", ev, new Vector3(-33.6f, 0f, -0.2f), 0f, 0.9f);
        Esya("Sepet", ev, new Vector3(-36.4f, 0f, -2.4f), 0f, 0.8f);
        Transform kilic = Grup(ev, "Kilic_Sakli");
        GameObject saklik = Esya("Kilic_Xiphos", kilic, new Vector3(-34.28f, 0.02f, 1.25f), 168f);
        if (saklik != null) saklik.transform.localScale = Vector3.one * 1.15f;
        Kutu(c, kilic, "Bez", new Vector3(-34.25f, 0.012f, 1.45f), new Vector3(0.36f, 0.015f, 0.62f), "M_Kumas_Krem", false, 12f);

        // ışıklar
        Transform isik = c.evIsiklari;
        Transform masa = Grup(isik, "Masa_Isik");
        Isik(masa, "Kandil_Isigi", new Vector3(-40.65f, 1.25f, 0.38f), new Color(1f, 0.62f, 0.3f), 3.2f, 6.5f, true);
        if (c.kandilAlevi != null)
        {
            GameObject alev = (GameObject)PrefabUtility.InstantiatePrefab(c.kandilAlevi, masa);
            alev.transform.position = new Vector3(-40.57f, 0.83f, 0.38f);
        }
        GameObject ocakAtesi = (GameObject)PrefabUtility.InstantiatePrefab(c.kit.brazierFire, isik);
        ocakAtesi.name = "Ocak_Atesi";
        ocakAtesi.transform.position = new Vector3(-42.75f, 0.52f, 2.35f);
        ocakAtesi.transform.localScale = Vector3.one * 0.8f;
        Light ocakIsik = ocakAtesi.GetComponentInChildren<Light>();
        if (ocakIsik != null)
        {
            ocakIsik.intensity = 2.6f;
            ocakIsik.range = 7.5f;
            FlickerLight fl = ocakIsik.GetComponent<FlickerLight>();
            if (fl != null) SetFloat(fl, "baseIntensity", 2.6f);
        }
        Isik(isik, "Oda_Dolgu", new Vector3(-35f, 2.4f, 0.5f), new Color(0.55f, 0.6f, 0.85f), 0.8f, 6f, false);
        Spot(isik, "Ay_Pencere", new Vector3(x1 + 1.5f, 3.2f, -1.4f), new Vector3(-35.2f, 0f, -0.6f), new Color(0.55f, 0.65f, 1f), 6f, 9f, 55f, false);

        // dışarısı: komşu evler, çit, ağaçlar
        Esya("Ev_Tek", dis, new Vector3(-50.6f, 0f, 0.5f), -90f);
        Esya("Ev_Tek", dis, new Vector3(-40.5f, 0f, -10.8f), 180f);
        Esya("Ev_Tek", dis, new Vector3(-27.4f, 0f, 0.5f), 90f);
        Esya("Ev_Tek", dis, new Vector3(-39f, 0f, 9.6f), 180f);
        Esya("Duvar_Bahce", dis, new Vector3(-47.5f, 0f, -6f), 90f);
        Esya("Duvar_Bahce", dis, new Vector3(-31.5f, 0f, -5.5f), 0f);
        Esya("Duvar_Bahce", dis, new Vector3(-35.5f, 0f, -5.5f), 0f);
        Esya("Fici", dis, new Vector3(-46.1f, 0f, -3.7f), 0f);
        Esya("Fici", dis, new Vector3(-46.7f, 0f, -3.1f), 60f, 0.9f);
        Esya("Cuval", dis, new Vector3(-45.7f, 0f, -4.5f), 10f);
        Esya("Kova", dis, new Vector3(-41.75f, 0f, -3.55f), 0f);
        Agac(c, dis, new Vector3(-47.5f, 0f, 4.5f), 6.5f, true);
        Agac(c, dis, new Vector3(-30.8f, 0f, 4.2f), 4.2f, false);
        Agac(c, dis, new Vector3(-36.5f, 0f, -8f), 6f, true);
    }

    private static void PencereIc(B1 c, Transform p, string ad, Vector3 konum, float yaw)
    {
        Transform t = Grup(p, ad);
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        MeshObje(t, "Bosluk", KutuMesh(new Vector3(0.7f, 0.8f, 0.02f)), M(c, "M_Pencere"), konum, q, Vector3.one, false);
        Vector3 sag = q * Vector3.right;
        Vector3 ileri = q * Vector3.back;
        MeshObje(t, "Ust", KutuMesh(new Vector3(0.9f, 0.08f, 0.1f)), M(c, "M_Ahsap_Koyu"), konum + Vector3.up * 0.44f + ileri * 0.03f, q, Vector3.one);
        MeshObje(t, "Alt", KutuMesh(new Vector3(0.9f, 0.08f, 0.14f)), M(c, "M_Ahsap_Koyu"), konum - Vector3.up * 0.44f + ileri * 0.05f, q, Vector3.one);
        MeshObje(t, "Sol", KutuMesh(new Vector3(0.08f, 0.9f, 0.1f)), M(c, "M_Ahsap_Koyu"), konum - sag * 0.41f + ileri * 0.03f, q, Vector3.one);
        MeshObje(t, "Sag", KutuMesh(new Vector3(0.08f, 0.9f, 0.1f)), M(c, "M_Ahsap_Koyu"), konum + sag * 0.41f + ileri * 0.03f, q, Vector3.one);
        MeshObje(t, "Orta", KutuMesh(new Vector3(0.04f, 0.8f, 0.04f)), M(c, "M_Ahsap_Koyu"), konum + ileri * 0.02f, q, Vector3.one);
    }

    // ================================================================== pazar sokağı + meydan (gündüz), Anka'nın evi

    private static void B1Sokak(B1 c)
    {
        Transform s = c.setSokak;
        // zemin: toprak + arnavut kaldırımı (sokak, meydan, kuzey sokağı)
        Zemin(c, s, "Sokak_Toprak", new Vector3(8f, 0f, 18f), 48f, 90f, "M_Toprak_Zemin", true);
        Zemin(c, s, "Sokak_Guney", new Vector3(0f, 0.012f, -2f), 7f, 24f, "M_Yol", false);
        Zemin(c, s, "Sokak_Meydan", new Vector3(0f, 0.012f, 20f), 16f, 20f, "M_Yol", false);
        Zemin(c, s, "Sokak_Kuzey", new Vector3(0f, 0.012f, 33.75f), 7f, 7.5f, "M_Yol", false);
        // bordür taşları
        Transform bordur = Grup(s, "Bordur");
        foreach (float sx in new[] { -1f, 1f })
        {
            Kutu(c, bordur, "B_Guney", new Vector3(sx * 3.62f, 0.06f, -2f), new Vector3(0.24f, 0.12f, 24f), "M_Tas", false);
            Kutu(c, bordur, "B_Meydan", new Vector3(sx * 8.12f, 0.06f, 20f), new Vector3(0.24f, 0.12f, 20.24f), "M_Tas", false);
            Kutu(c, bordur, "B_Kuzey", new Vector3(sx * 3.62f, 0.06f, 33.75f), new Vector3(0.24f, 0.12f, 7.5f), "M_Tas", false);
            Kutu(c, bordur, "B_MeydanG", new Vector3(sx * 5.87f, 0.06f, 9.88f), new Vector3(4.73f, 0.12f, 0.24f), "M_Tas", false);
            Kutu(c, bordur, "B_MeydanK", new Vector3(sx * 5.87f, 0.06f, 30.12f), new Vector3(4.73f, 0.12f, 0.24f), "M_Tas", false);
        }

        // batı (kamera tarafı): alçak bahçe duvarları, arkada ağaçlar ve evler
        for (int i = 0; i < 6; i++) Esya("Duvar_Bahce", s, new Vector3(-4.65f, 0f, -12f + i * 4f), 90f);
        Esya("Duvar_Bahce", s, new Vector3(-4.65f, 0f, 32f), 90f);
        Esya("Duvar_Bahce", s, new Vector3(-4.65f, 0f, 35.9f), 90f);
        Esya("Ev_Tek", s, new Vector3(-13.5f, 0f, -9f), -90f);
        Esya("Ev_Tek", s, new Vector3(-13.5f, 0f, 3.5f), -90f);
        Esya("Ev_Tek", s, new Vector3(-11.9f, 0f, 13.2f), -90f);
        Esya("Ev_Tek", s, new Vector3(-11.9f, 0f, 20.6f), -90f);
        Esya("Ev_Tek", s, new Vector3(-11.9f, 0f, 27.6f), -90f);
        Agac(c, s, new Vector3(-7.5f, 0f, -10.5f), 4.0f, false);
        Agac(c, s, new Vector3(-8.4f, 0f, -3f), 7f, true);
        Agac(c, s, new Vector3(-7.2f, 0f, 5.5f), 4.4f, false);
        Agac(c, s, new Vector3(-7.9f, 0f, 33.5f), 6.5f, true);
        Agac(c, s, new Vector3(7.6f, 0f, 36.8f), 3.8f, false);

        // doğu: sokağa bakan evler. Not: sokak.py modellerinin ön yüzü (kapı, pencere, balkon) Unity'de yaw 0'da +Z'ye
        // bakar (Blender -Y -> FBX -Z ileri -> Unity +Z). Sokağa (-X) bakması için -90, güneye (-Z) bakması için 180.
        foreach (float z in new[] { -10.5f, -3.75f, 3f }) Esya("Ev_Tek", s, new Vector3(6.6f, 0f, z), -90f);
        foreach (float z in new[] { 13.1f, 19.6f, 26.2f }) Esya("Ev_Tek", s, new Vector3(11.2f, 0f, z), -90f);
        Esya("Ev_Tek", s, new Vector3(6.6f, 0f, 33.6f), -90f);
        // kuzey uç: Anka'nın evi ve komşuları, ön yüzleri sokağa (güneye) dönük
        Esya("Ev_Iki", s, new Vector3(0f, 0f, 40.5f), 180f);
        Esya("Ev_Tek", s, new Vector3(-9.8f, 0f, 41.3f), 180f);
        Esya("Ev_Tek", s, new Vector3(9.9f, 0f, 41.6f), 180f);
        Esya("Duvar_Bahce", s, new Vector3(-5.6f, 0f, 38.1f), 0f);
        Esya("Duvar_Bahce", s, new Vector3(5.7f, 0f, 38.1f), 0f);
        Esya("Ev_Tek", s, new Vector3(0f, 0f, -19.5f), 0f);

        // meydan: kuyu, tezgahlar, mallar, banklar
        Esya("Kuyu", s, new Vector3(0f, 0f, 20.5f), 15f);
        Esya("Kova", s, new Vector3(0.95f, 0f, 19.7f), 0f);
        Esya("Testi", s, new Vector3(-0.95f, 0f, 21.4f), 0f, 1.1f);
        float[] batiTezgah = { 13.5f, 18.1f, 26.6f };
        float[] doguTezgah = { 12.6f, 17.2f, 24.6f };
        foreach (float z in batiTezgah) Esya("Pazar_Tezgahi", s, new Vector3(-6.75f, 0f, z), -90f);
        foreach (float z in doguTezgah) Esya("Pazar_Tezgahi", s, new Vector3(6.75f, 0f, z), 90f);
        Esya("Testi_Grubu", s, new Vector3(-7.4f, 0f, 15.9f), 30f);
        Esya("Fici", s, new Vector3(-7.5f, 0f, 20.0f), 0f);
        Esya("Fici", s, new Vector3(-7.6f, 0f, 24.3f), 40f, 0.9f);
        Esya("Cuval", s, new Vector3(-7.4f, 0f, 28.6f), 20f);
        Esya("Cuval", s, new Vector3(-7.7f, 0f, 29.2f), 70f, 0.85f);
        Esya("Sepet", s, new Vector3(7.5f, 0f, 14.9f), 0f);
        Esya("Testi_Grubu", s, new Vector3(7.6f, 0f, 21.0f), 210f, 1.05f);
        Esya("Fici", s, new Vector3(7.6f, 0f, 27.6f), 0f);
        Esya("Sepet", s, new Vector3(7.4f, 0f, 28.5f), 20f, 1.1f);
        Esya("Sedir", s, new Vector3(-7.55f, 0f, 22.1f), 90f);
        Esya("Cuval", s, new Vector3(3.2f, 0f, -11.5f), 0f);
        Esya("Fici", s, new Vector3(3.1f, 0f, -12.4f), 0f);
        Esya("Testi_Grubu", s, new Vector3(-3.2f, 0f, 9.2f), 0f, 0.9f);
        Esya("Sepet", s, new Vector3(2.9f, 0f, 30.9f), 0f);

        // sınırlar (görünmez): sokak kenarları, meydan kenarları, uçlar
        Transform sinir = Grup(s, "Sinirlar");
        Carpisma(sinir, "Bati_Guney", new Vector3(-4.6f, 1.5f, -2f), new Vector3(0.4f, 3f, 24.5f));
        Carpisma(sinir, "Dogu_Guney", new Vector3(4.3f, 1.5f, -2f), new Vector3(0.4f, 3f, 24.5f));
        Carpisma(sinir, "Bati_Meydan", new Vector3(-8.6f, 1.5f, 20f), new Vector3(0.4f, 3f, 20.5f));
        Carpisma(sinir, "Dogu_Meydan", new Vector3(8.6f, 1.5f, 20f), new Vector3(0.4f, 3f, 20.5f));
        Carpisma(sinir, "Bati_Kuzey", new Vector3(-4.6f, 1.5f, 34f), new Vector3(0.4f, 3f, 8f));
        Carpisma(sinir, "Dogu_Kuzey", new Vector3(4.3f, 1.5f, 34f), new Vector3(0.4f, 3f, 8f));
        Carpisma(sinir, "Meydan_GB", new Vector3(-6.6f, 1.5f, 9.9f), new Vector3(4.4f, 3f, 0.4f));
        Carpisma(sinir, "Meydan_GD", new Vector3(6.45f, 1.5f, 9.9f), new Vector3(4.7f, 3f, 0.4f));
        Carpisma(sinir, "Meydan_KB", new Vector3(-6.6f, 1.5f, 30.1f), new Vector3(4.4f, 3f, 0.4f));
        Carpisma(sinir, "Meydan_KD", new Vector3(6.45f, 1.5f, 30.1f), new Vector3(4.7f, 3f, 0.4f));
        Carpisma(sinir, "Guney_Uc", new Vector3(0f, 1.5f, -14.2f), new Vector3(9.5f, 3f, 0.4f));
        Carpisma(sinir, "Kuzey_Uc", new Vector3(0f, 1.5f, 37.9f), new Vector3(9.5f, 3f, 0.4f));
        // güney ucu görsel: kapı ve çit
        Esya("Duvar_Bahce", s, new Vector3(-2.6f, 0f, -14.4f), 0f);
        Esya("Duvar_Bahce", s, new Vector3(2.6f, 0f, -14.4f), 0f);

        // gece sokak ışıkları (mangallar) _Yangin grubunda: yangın sahnesi ve finalde yanar
        Transform mangallar = Grup(c.yangin, "Mangallar");
        foreach (Vector3 p in new[] { new Vector3(-3.1f, 0f, -6f), new Vector3(3.0f, 0f, 1.5f), new Vector3(-7.4f, 0f, 11.4f), new Vector3(7.5f, 0f, 22.4f), new Vector3(-5.6f, 0f, 29.2f) })
        {
            AddBrazier(c.kit, mangallar, p);
        }
    }

    // ================================================================== zemin lekeleri (çarpımlı: toz, ıslaklık, tekerlek izi, duvar dibi kiri)

    private static void B1Lekeler(B1 c)
    {
        if (!c.mat.ContainsKey("M_Leke_Toz_0")) return;   // shader/doku yoksa sahne lekesiz kurulur
        System.Random r = new System.Random(20261220);
        Transform g = Grup(c.setSokak, "Lekeler");
        const float Y = 0.03f;
        // tekerlek izleri: güney sokağı, meydanda kuyunun batısından dolanır, kuzey sokağı
        Leke(c, g, "Iz_Guney", "M_Leke_Iz", new Vector3(0.15f, Y, -2.2f), 0f, new Vector2(2.1f, 24f));
        Leke(c, g, "Iz_Meydan_1", "M_Leke_Iz", new Vector3(-1.25f, Y, 15.1f), -13.9f, new Vector2(2.1f, 11.6f));
        Leke(c, g, "Iz_Meydan_2", "M_Leke_Iz", new Vector3(-1.25f, Y, 25.3f), 15.3f, new Vector2(2.1f, 10.6f));
        Leke(c, g, "Iz_Kuzey", "M_Leke_Iz", new Vector3(-0.05f, Y, 33.6f), 0f, new Vector2(2.1f, 8.4f));
        // toz ve çamur lekeleri
        LekeDagit(c, g, r, "Toz_Guney", "M_Leke_Toz_", 10, new Rect(-3.2f, -13.6f, 6.4f, 23.2f), 1.5f, 3.4f);
        LekeDagit(c, g, r, "Toz_Meydan", "M_Leke_Toz_", 14, new Rect(-7.7f, 10.4f, 15.4f, 19.2f), 1.8f, 4.0f);
        LekeDagit(c, g, r, "Toz_Kuzey", "M_Leke_Toz_", 4, new Rect(-3.2f, 30.4f, 6.4f, 7.0f), 1.5f, 3.0f);
        // tezgah önleri: çok basılmış, koyu toprak
        float[] batiTezgah = { 13.5f, 18.1f, 26.6f };
        float[] doguTezgah = { 12.6f, 17.2f, 24.6f };
        for (int i = 0; i < 3; i++)
        {
            Leke(c, g, "Tezgah_B" + i, "M_Leke_Toz_" + i, new Vector3(-6.3f, Y, batiTezgah[i]), r.Next(360), new Vector2(3.4f, 3.0f));
            Leke(c, g, "Tezgah_D" + i, "M_Leke_Toz_" + (3 - i), new Vector3(6.3f, Y, doguTezgah[i]), r.Next(360), new Vector2(3.4f, 3.0f));
        }
        // kuyu başı: dökülen sudan ıslak taşlar
        Leke(c, g, "Islak_Kuyu_0", "M_Leke_Islak_0", new Vector3(0.3f, Y, 20.2f), 20f, new Vector2(4.6f, 4.2f));
        Leke(c, g, "Islak_Kuyu_1", "M_Leke_Islak_3", new Vector3(1.3f, Y, 19.3f), 140f, new Vector2(2.6f, 2.2f));
        Leke(c, g, "Islak_Kuyu_2", "M_Leke_Islak_1", new Vector3(-1.1f, Y, 21.9f), 75f, new Vector2(2.4f, 2.0f));
        // dış toprak (batıdaki bahçeler, evlerin arası): kuru ot ve koyu toprak
        LekeDagit(c, g, r, "Ot_Bati", "M_Leke_Ot_", 12, new Rect(-12.5f, -13.5f, 7.4f, 52f), 3.0f, 6.5f);
        LekeDagit(c, g, r, "Toprak_Bati", "M_Leke_Toz_", 6, new Rect(-12.5f, -13.5f, 7.4f, 52f), 2.5f, 5.0f);
        // duvar ve bordür dibinde biriken kir (v=0 kenarı duvara bakar)
        Leke(c, g, "Kenar_Guney_B", "M_Leke_Kenar", new Vector3(-3.13f, Y, -2f), 90f, new Vector2(24f, 0.75f));
        Leke(c, g, "Kenar_Guney_D", "M_Leke_Kenar", new Vector3(3.13f, Y, -2f), -90f, new Vector2(24f, 0.75f));
        Leke(c, g, "Kenar_Meydan_B", "M_Leke_Kenar", new Vector3(-7.63f, Y, 20f), 90f, new Vector2(20f, 0.75f));
        Leke(c, g, "Kenar_Meydan_D", "M_Leke_Kenar", new Vector3(7.63f, Y, 20f), -90f, new Vector2(20f, 0.75f));
        Leke(c, g, "Kenar_Kuzey_B", "M_Leke_Kenar_Kisa", new Vector3(-3.13f, Y, 33.75f), 90f, new Vector2(7.5f, 0.75f));
        Leke(c, g, "Kenar_Kuzey_D", "M_Leke_Kenar_Kisa", new Vector3(3.13f, Y, 33.75f), -90f, new Vector2(7.5f, 0.75f));
        foreach (float sx in new[] { -1f, 1f })
        {
            Leke(c, g, "Kenar_MeydanG_" + (sx < 0 ? "B" : "D"), "M_Leke_Kenar_Kisa", new Vector3(sx * 5.75f, Y, 10.37f), 0f, new Vector2(4.5f, 0.75f));
            Leke(c, g, "Kenar_MeydanK_" + (sx < 0 ? "B" : "D"), "M_Leke_Kenar_Kisa", new Vector3(sx * 5.75f, Y, 29.63f), 180f, new Vector2(4.5f, 0.75f));
        }
    }

    // ================================================================== Anka'nın evi gece yanıyor (_Yangin)

    private static void B1AnkaEviYangini(B1 c)
    {
        Transform y = Grup(c.yangin, "AnkaEvi_Yangin");
        Vector3 ev = new Vector3(0f, 0f, 40.5f);
        // pencerelerden ateş: Ev_Iki'nin "Pencereler" parçası, ateş malzemesiyle, hafifçe öne
        GameObject kopya = Esya("Ev_Iki", y, ev, 180f, 1.004f);
        if (kopya != null)
        {
            PrefabUtility.UnpackPrefabInstance(kopya, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (MeshRenderer r in kopya.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.name.StartsWith("Pencere"))
                {
                    Material[] mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) mats[i] = M(c, "M_Pencere_Ates_Isik");
                    r.sharedMaterials = mats;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.gameObject.AddComponent<AtesParilti>();
                }
                else
                {
                    Object.DestroyImmediate(r.gameObject);
                }
            }
            foreach (Collider col in kopya.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);
        }
        // alevler: pencereler, kapı, balkon, çatı
        // ön cephe z=37.5: alev kaynakları duvarın 0.35 m önünde, pencerenin üst yarısında (parlayan pencere altta görünür,
        // alev pencereden çıkıp duvarı yalar)
        Vector3[] alevler =
        {
            new Vector3(-1.9f, 4.8f, 37.15f), new Vector3(0f, 4.7f, 37.15f), new Vector3(1.9f, 4.8f, 37.15f),
            new Vector3(1.9f, 2.0f, 37.15f), new Vector3(-2.6f, 2.0f, 37.15f), new Vector3(-0.5f, 1.45f, 37.2f),
            new Vector3(3.85f, 4.75f, 39.3f), new Vector3(3.85f, 4.75f, 41.7f)
        };
        for (int i = 0; i < alevler.Length; i++)
        {
            GameObject a = (GameObject)PrefabUtility.InstantiatePrefab(c.alev, y);
            a.name = "Alev_" + i;
            a.transform.position = alevler[i];
            a.transform.localScale = Vector3.one * (i < 3 ? 1.25f : 1f);
            // ön cephede kameraya dönen kare parçacıklar eğilip duvarı kesiyordu (keskin çapraz kenar):
            // dikey billboard duvara paralel kalır
            if (i < 6)
            {
                foreach (ParticleSystemRenderer pr in a.GetComponentsInChildren<ParticleSystemRenderer>(true))
                {
                    if (pr.renderMode == ParticleSystemRenderMode.Billboard) pr.renderMode = ParticleSystemRenderMode.VerticalBillboard;
                }
                // pencere dumanı balkon ve saçakla kesişip düz kenar çiziyordu; evin dumanını çatı sütunu veriyor
                Transform dm = a.transform.Find("Duman");
                if (dm != null) dm.gameObject.SetActive(false);
            }
            // doğum alanı duvara dik yönde ince: parçacıklar duvarın içinde doğmaz (yan cephede kök 90° döner)
            if (i >= 6) a.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            foreach (ParticleSystem ps in a.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.ShapeModule sh = ps.shape;
                sh.scale = new Vector3(1f, 0.35f, 1f);
            }
            // alevin ışığı: duvardan 1 m önde, kısa menzilli; pencerenin çevresini yalayan yumuşak bir hale verir,
            // duvarın geri kalanı karanlıkta kalır (eskiden tüm cephe düz turuncu yanıyordu)
            Light l = a.GetComponentInChildren<Light>();
            if (l != null)
            {
                l.transform.position = alevler[i] + (i < 6 ? new Vector3(0f, 0.35f, -0.85f) : new Vector3(0.85f, 0.35f, 0f));
                l.intensity = 0.6f;
                l.range = 4f;
                FlickerLight fl = l.GetComponent<FlickerLight>();
                if (fl != null) SetFloat(fl, "baseIntensity", 0.6f);
            }
        }
        // pencere ve kapı üstlerine yangının bıraktığı is (çarpımlı leke, duvarın hemen önünde)
        Leke(c, y, "Is_Ust_B", "M_Leke_Is", new Vector3(-1.9f, 5.72f, 37.47f), 0f, new Vector2(1.8f, 1.45f), true);
        Leke(c, y, "Is_Ust_O", "M_Leke_Is", new Vector3(0f, 5.85f, 37.47f), 0f, new Vector2(2.0f, 1.1f), true);
        Leke(c, y, "Is_Ust_D", "M_Leke_Is", new Vector3(1.9f, 5.72f, 37.47f), 0f, new Vector2(1.8f, 1.45f), true);
        Leke(c, y, "Is_Alt_D", "M_Leke_Is", new Vector3(1.9f, 2.7f, 37.47f), 0f, new Vector2(1.3f, 0.9f), true);
        Leke(c, y, "Is_Alt_B", "M_Leke_Is", new Vector3(-2.6f, 2.7f, 37.47f), 0f, new Vector2(1.3f, 0.9f), true);
        Leke(c, y, "Is_Kapi", "M_Leke_Is", new Vector3(-0.5f, 2.86f, 37.44f), 0f, new Vector2(1.7f, 0.62f), true);
        Leke(c, y, "Is_Yan_1", "M_Leke_Is", new Vector3(3.53f, 5.75f, 39.3f), 90f, new Vector2(1.5f, 1.35f), true);
        Leke(c, y, "Is_Yan_2", "M_Leke_Is", new Vector3(3.53f, 5.75f, 41.7f), 90f, new Vector2(1.5f, 1.35f), true);
        Vector3[] catiAlev = { new Vector3(-2.2f, 7.0f, 39.6f), new Vector3(0.6f, 7.5f, 40.6f), new Vector3(2.5f, 7.0f, 41.4f) };
        for (int i = 0; i < catiAlev.Length; i++)
        {
            GameObject a = (GameObject)PrefabUtility.InstantiatePrefab(c.buyukAlev, y);
            a.name = "Cati_Alev_" + i;
            a.transform.position = catiAlev[i];
        }
        GameObject duman = (GameObject)PrefabUtility.InstantiatePrefab(c.dumanSutunu, y);
        duman.transform.position = new Vector3(0.3f, 8.5f, 40.8f);
        GameObject kor = (GameObject)PrefabUtility.InstantiatePrefab(c.korYagmuru, y);
        kor.transform.position = new Vector3(0f, 6f, 37f);
        // ışık: yangının turuncu ışığı (biri gölgeli: kalabalığın silueti düşer)
        // ana yangın ışığı yere yakın: cephede aşağıdan yukarı sönen bir aydınlık (üst kat karanlık, alevler öne çıkar)
        Isik(y, "Yangin_Isik_Ana", new Vector3(0.3f, 1.1f, 34.6f), new Color(1f, 0.46f, 0.15f), 3.4f, 18f, true, true);
        Isik(y, "Yangin_Isik_Cati", new Vector3(0f, 9f, 40f), new Color(1f, 0.42f, 0.12f), 5f, 26f, true);
        Isik(y, "Yangin_Isik_Sokak", new Vector3(0.5f, 2.5f, 27f), new Color(1f, 0.5f, 0.2f), 3f, 14f, true);
        // ıslak taşlar (kovalardan dökülen su) ve dökülmüş kovalar
        Zemin(c, y, "Islak_Zemin", new Vector3(-0.2f, 0.016f, 34.5f), 5.5f, 4f, "M_Yol_Islak", false);
        EsyaDon("Kova", y, new Vector3(-1.6f, 0.15f, 35.9f), new Vector3(0f, 30f, 95f));
        Esya("Kova", y, new Vector3(2.9f, 0f, 34.1f), 0f);
        Esya("Kiris_Yanik", y, new Vector3(3.0f, 0f, 36.9f), 10f);
    }

    // ================================================================== yanan evin içi (x 52..66, z -4..4.5; üst kat y=3)

    private static void B1YananEvIci(B1 c)
    {
        Transform e = c.setYananEv;
        const float x0 = 52f, x1 = 66f, z0 = -4f, z1 = 4.5f, H = 6.2f, K = 0.3f, U = 3f;
        Zemin(c, e, "Ic_Zemin", new Vector3((x0 + x1) * 0.5f, 0.01f, (z0 + z1) * 0.5f), x1 - x0, z1 - z0, "M_Tahta_Zemin_Yanik", true);
        Zemin(c, e, "Dis_Zemin", new Vector3(59f, 0f, -10f), 36f, 12f, "M_Yol", true);
        // dış duvarlar
        DuvarX(c, e, "Duvar_Kuzey", x0 - K * 0.5f, x1 + K * 0.5f, z1, 0f, H, K, "M_Siva_Isli", false);
        DuvarZ(c, e, "Duvar_Dogu", z0 - K * 0.5f, z1 + K * 0.5f, x1, 0f, H, K, "M_Siva_Isli", false);
        DuvarX(c, e, "Duvar_Guney_1", x0 - K * 0.5f, 55.4f, z0, 0f, 3f, K, "M_Siva_Isli", true, 1.2f);
        DuvarX(c, e, "Duvar_Guney_2", 56.6f, x1 + K * 0.5f, z0, 0f, 3f, K, "M_Siva_Isli", true, 1.2f);
        DuvarZ(c, e, "Duvar_Bati", z0 - K * 0.5f, z1 + K * 0.5f, x0, 0f, 3f, K, "M_Siva_Isli", true, 1.2f);
        Kutu(c, e, "Kapi_Direk_1", new Vector3(55.35f, 1.15f, z0), new Vector3(0.14f, 2.3f, 0.36f), "M_Ahsap_Yanik", true);
        Kutu(c, e, "Kapi_Direk_2", new Vector3(56.65f, 1.15f, z0), new Vector3(0.14f, 2.3f, 0.36f), "M_Ahsap_Yanik", true);
        Kutu(c, e, "Kapi_Ust", new Vector3(56f, 2.36f, z0), new Vector3(1.5f, 0.16f, 0.38f), "M_Ahsap_Yanik", false);
        // koridor (üst kat) ve Anka'nın odası döşemesi
        Kutu(c, e, "Koridor_Doseme", new Vector3(57f, U - 0.125f, 3f), new Vector3(10f, 0.25f, 3f), "M_Tahta_Zemin_Yanik", true);
        Kutu(c, e, "Oda_Doseme", new Vector3(64f, U - 0.125f, 2f), new Vector3(4f, 0.25f, 5f), "M_Tahta_Zemin_Yanik", true);
        for (int i = 0; i < 6; i++)
        {
            Kutu(c, e, "Kat_Kirisi_" + i, new Vector3(52.8f + i * 1.9f, U - 0.35f, 1.62f), new Vector3(0.18f, 0.22f, 0.26f), "M_Ahsap_Yanik", false);
        }
        // Anka'nın odası: güney ve batı (kapılı ara duvar) kesik, çarpışma tam boy
        DuvarX(c, e, "Oda_Guney", 62f, x1, -0.5f, U, 3f, 0.24f, "M_Siva_Isli", true, 1.0f);
        Kutu(c, e, "Oda_Guney_Alt", new Vector3(64f, U * 0.5f, -0.5f), new Vector3(4f, U - 0.25f, 0.24f), "M_Siva_Isli", true);
        DuvarZ(c, e, "Ara_Duvar_1", -0.5f, 2.4f, 62f, U, 3f, 0.2f, "M_Siva_Isli", true, 1.1f);
        DuvarZ(c, e, "Ara_Duvar_2", 3.6f, z1 - K * 0.5f, 62f, U, 3f, 0.2f, "M_Siva_Isli", true, 1.1f);
        Kutu(c, e, "OdaKapi_Direk_1", new Vector3(62f, U + 1.15f, 2.34f), new Vector3(0.24f, 2.3f, 0.12f), "M_Ahsap_Yanik", true);
        Kutu(c, e, "OdaKapi_Direk_2", new Vector3(62f, U + 1.15f, 3.66f), new Vector3(0.24f, 2.3f, 0.12f), "M_Ahsap_Yanik", true);
        Kutu(c, e, "OdaKapi_Ust", new Vector3(62f, U + 2.36f, 3f), new Vector3(0.26f, 0.16f, 1.46f), "M_Ahsap_Yanik", false);
        // kırılacak kapı: menteşe boş obje (dönüşü sıfır), model çocuğu -90 derece
        Transform mentese = Grup(e, "Kapi_Mentese");
        mentese.position = new Vector3(62.02f, U, 2.42f);
        GameObject kapi = Esya("Kapi", mentese, mentese.position, -90f, 1f, false);
        if (kapi != null) kapi.transform.localScale = new Vector3(1.05f, 1f, 1f);
        // korkuluk (tırmanma boşluğu hariç)
        for (int i = 0; i < 11; i++)
        {
            float x = 52.4f + i * 0.95f;
            if (x > 58.7f && x < 60.6f) continue;
            bool kirik = i == 2 || i == 8;
            Kutu(c, e, "Korkuluk_Dikme_" + i, new Vector3(x, U + (kirik ? 0.3f : 0.5f), 1.58f), new Vector3(0.08f, kirik ? 0.6f : 1.0f, 0.08f), "M_Ahsap_Yanik", false);
        }
        Kutu(c, e, "Korkuluk_1", new Vector3(55.3f, U + 1.0f, 1.58f), new Vector3(6.4f, 0.07f, 0.09f), "M_Ahsap_Yanik", false);
        Kutu(c, e, "Korkuluk_2", new Vector3(61.3f, U + 1.0f, 1.58f), new Vector3(1.4f, 0.07f, 0.09f), "M_Ahsap_Yanik", false);
        Carpisma(e, "Korkuluk_Carpisma_1", new Vector3(55.3f, U + 0.75f, 1.58f), new Vector3(6.6f, 1.5f, 0.15f));
        Carpisma(e, "Korkuluk_Carpisma_2", new Vector3(61.35f, U + 0.75f, 1.58f), new Vector3(1.3f, 1.5f, 0.15f));
        // çökmüş merdiven, tırmanma yolu (sandık + dolap)
        Esya("Merdiven_Kirik", e, new Vector3(56.9f, 0f, -2.1f), 0f);
        Sandik(c, e, "Sandik", new Vector3(59.6f, 0f, -0.75f), 0f, new Vector3(1.1f, 0.72f, 0.66f), true);
        Esya("Dolap", e, new Vector3(59.6f, 0f, 1.2f), 0f);
        // yanmış eşyalar, düşmüş kirişler
        EsyaDon("Masa", e, new Vector3(54.4f, 0.4f, 0.3f), new Vector3(0f, 25f, 88f));
        EsyaDon("Tabure", e, new Vector3(55.6f, 0.2f, -1.2f), new Vector3(80f, 10f, 0f));
        Esya("Tabure", e, new Vector3(53.3f, 0f, -2.3f), 0f);
        Esya("Fici", e, new Vector3(64.9f, 0f, -3.2f), 0f);
        Esya("Fici", e, new Vector3(65.2f, 0f, -2.4f), 50f, 0.9f);
        Esya("Testi_Grubu", e, new Vector3(53f, 0f, 3.6f), 0f);
        Esya("Kiris_Yanik", e, new Vector3(58.2f, 0f, -2.9f), 70f);
        Esya("Kiris_Yanik", e, new Vector3(62.6f, 0f, -1.2f), 15f);
        EsyaDon("Kiris_Yanik", e, new Vector3(53.8f, 1.2f, 1.2f), new Vector3(0f, 80f, 32f));
        Esya("Kiris_Yanik", e, new Vector3(57.5f, U, 3.6f), 5f);
        Esya("Sutun_Ahsap", e, new Vector3(52.6f, 0f, 1.62f), 0f, 0.92f);
        Esya("Sutun_Ahsap", e, new Vector3(61.9f, 0f, -0.45f), 0f, 0.92f);
        Esya("Sutun_Ahsap", e, new Vector3(61.9f, 0f, 1.62f), 0f, 0.92f);
        // Anka'nın odası
        Esya("Yatak", e, new Vector3(64.4f, U, 3.82f), 0f);
        Sandik(c, e, "Oda_Sandik", new Vector3(65.3f, U, 1.4f), 90f, new Vector3(0.8f, 0.45f, 0.45f), true);
        Kutu(c, e, "Oda_Hali", new Vector3(64f, U + 0.015f, 1.6f), new Vector3(2.2f, 0.02f, 1.5f), "M_Hali", false);
        Esya("Kiris_Yanik", e, new Vector3(64.2f, U, -0.05f), 0f, 0.8f);
        // pencereler: dışarıdaki ateşin ışığı
        foreach (Vector3 p in new[] { new Vector3(55.5f, 4.3f, z1 - K * 0.5f - 0.02f), new Vector3(58.8f, 1.6f, z1 - K * 0.5f - 0.02f), new Vector3(64f, 4.4f, z1 - K * 0.5f - 0.02f) })
        {
            MeshObje(e, "Pencere_Ates", KutuMesh(new Vector3(0.75f, 0.9f, 0.02f)), M(c, "M_Pencere_Ates_Isik"), p, Quaternion.identity, Vector3.one, false).AddComponent<AtesParilti>();
        }
        MeshObje(e, "Pencere_Ates_Dogu", KutuMesh(new Vector3(0.02f, 0.9f, 0.75f)), M(c, "M_Pencere_Ates_Isik"), new Vector3(x1 - K * 0.5f - 0.02f, 4.4f, 1.2f), Quaternion.identity, Vector3.one, false).AddComponent<AtesParilti>();
        // ateşler
        Vector3[] icAlev =
        {
            new Vector3(53.2f, 0.1f, 3.9f), new Vector3(57.8f, 0.1f, 3.9f), new Vector3(65.5f, 0.1f, -1.2f), new Vector3(54.6f, 0.2f, 0.4f),
            new Vector3(57.4f, 0.4f, -1.0f), new Vector3(63.8f, 0.1f, 3.6f), new Vector3(52.8f, U + 0.05f, 4.0f), new Vector3(65.4f, U + 0.05f, 4.0f),
            new Vector3(62.8f, 0.1f, -3.4f), new Vector3(58.2f, 0.1f, -2.9f)
        };
        for (int i = 0; i < icAlev.Length; i++)
        {
            GameObject a = (GameObject)PrefabUtility.InstantiatePrefab(c.alev, e);
            a.name = "Ic_Alev_" + i;
            a.transform.position = icAlev[i];
            a.transform.localScale = Vector3.one * (i < 3 ? 1.1f : 0.8f);
            Light l = a.GetComponentInChildren<Light>();
            if (l != null && i % 2 == 1) l.gameObject.SetActive(false);
        }
        GameObject icDuman = (GameObject)PrefabUtility.InstantiatePrefab(c.icDuman, e);
        icDuman.transform.position = new Vector3(59f, 5.6f, 0.5f);
        GameObject icKor = (GameObject)PrefabUtility.InstantiatePrefab(c.korYagmuru, e);
        icKor.transform.position = new Vector3(59f, 5f, 0f);
        Isik(e, "Ic_Isik_Ana", new Vector3(57.5f, 2.3f, -1.4f), new Color(1f, 0.45f, 0.14f), 16f, 15f, true, true);
        Isik(e, "Ic_Isik_Kuzey", new Vector3(55f, 1.2f, 3.2f), new Color(1f, 0.4f, 0.12f), 9f, 11f, true);
        Isik(e, "Ic_Isik_Bati", new Vector3(53.6f, 1.6f, 0.6f), new Color(1f, 0.42f, 0.13f), 8f, 10f, true);
        Isik(e, "Ic_Isik_Koridor", new Vector3(57.2f, U + 1.5f, 3.3f), new Color(1f, 0.48f, 0.16f), 11f, 10f, true);
        Isik(e, "Ic_Isik_Oda", new Vector3(64.2f, U + 1.6f, 2.4f), new Color(1f, 0.5f, 0.18f), 14f, 10.5f, true);
        Isik(e, "Ic_Isik_Kapi", new Vector3(60.5f, U + 1.8f, 3.2f), new Color(1f, 0.46f, 0.15f), 9f, 8.5f, true);
        Isik(e, "Ic_Isik_UstGenel", new Vector3(60.2f, U + 2.6f, 1.2f), new Color(1f, 0.52f, 0.22f), 7f, 13f, true);
    }

    // ================================================================== noktalar

    private static void Nokta(B1 c, string ad, Vector3 konum, float yaw = 0f)
    {
        GameObject go = new GameObject(ad);
        go.transform.SetParent(c.noktalar, false);
        go.transform.SetPositionAndRotation(konum, Quaternion.Euler(0f, yaw, 0f));
    }

    private static void KamNokta(B1 c, string ad, Vector3 konum, Vector3 bakis)
    {
        GameObject go = new GameObject(ad);
        go.transform.SetParent(c.noktalar, false);
        go.transform.SetPositionAndRotation(konum, Quaternion.LookRotation(bakis - konum, Vector3.up));
    }

    private static Vector3 P(B1 c, string ad)
    {
        Transform t = c.noktalar.Find(ad);
        return t != null ? t.position : Vector3.zero;
    }

    private static float Yaw(B1 c, string ad)
    {
        Transform t = c.noktalar.Find(ad);
        return t != null ? t.eulerAngles.y : 0f;
    }

    private static void B1Noktalar(B1 c)
    {
        // ev
        Nokta(c, "Ev_Giris", new Vector3(-42.9f, 0f, -2.25f), 0f);
        Nokta(c, "Ev_MasaOnu", new Vector3(-41f, 0f, -0.55f), 0f);
        Nokta(c, "Baba_Masa", new Vector3(-39.85f, 0f, 1.3f), 215f);
        Nokta(c, "Anne_Masa", new Vector3(-41.5f, 0f, 1.42f), 180f);
        Nokta(c, "Baba_Konusma", new Vector3(-39.72f, 0f, 0.5f), 270f);
        Nokta(c, "Ev_OdaKapisi", new Vector3(-37f, 0f, 0f), 90f);
        Nokta(c, "Oda_Dinle", new Vector3(-36.3f, 0f, 0.35f), 270f);
        Nokta(c, "Oda_Yatak", new Vector3(-33.72f, 0.5f, 0.95f), 180f);
        Nokta(c, "Baba_Yatak", new Vector3(-34.75f, 0f, 1.3f), 90f);
        Nokta(c, "Oda_Kalk", new Vector3(-34.75f, 0f, 0.45f), 270f);
        Nokta(c, "Ev_Testiler", new Vector3(-44.0f, 0f, -2.0f), 225f);
        Nokta(c, "Ev_Cikis", new Vector3(-42.9f, 0f, -3.8f), 180f);
        Nokta(c, "Oda_Kilic", new Vector3(-34.55f, 0f, 1.0f), 90f);
        // pazar
        Nokta(c, "Pazar_Giris", new Vector3(0f, 0f, -6f), 0f);
        Nokta(c, "Musteri_1", new Vector3(-2.3f, 0f, 4.5f), 155f);
        Nokta(c, "Musteri_Gidis_1", new Vector3(-4.2f, 0f, 14.6f), 0f);
        Nokta(c, "Musteri_2", new Vector3(2.6f, 0f, 12.0f), 213f);
        Nokta(c, "Musteri_Gidis_2", new Vector3(5.4f, 0f, 21.2f), 0f);
        Nokta(c, "Musteri_3", new Vector3(-3.8f, 0f, 17.0f), 128f);
        Nokta(c, "Musteri_Gidis_3", new Vector3(-5.5f, 0f, 28.5f), 0f);
        Nokta(c, "Cete1_Bekle", new Vector3(3.8f, 0f, 27.6f), 220f);
        Nokta(c, "Cete2_Bekle", new Vector3(5.0f, 0f, 26.7f), 230f);
        Nokta(c, "Cete1_Kavga", new Vector3(-2.2f, 0f, 18.6f), 200f);
        Nokta(c, "Cete2_Kavga", new Vector3(-1.4f, 0f, 15.4f), 280f);
        Nokta(c, "Alexander_Bekle", new Vector3(1.0f, 0f, 33.4f), 180f);
        Nokta(c, "Lykiay_Karsilasma", new Vector3(2.6f, 0f, 16.5f), 0f);
        Nokta(c, "Alexander_Dur", new Vector3(2.8f, 0f, 19.6f), 180f);
        Nokta(c, "Cete1_Dur", new Vector3(1.7f, 0f, 20.6f), 165f);
        Nokta(c, "Cete2_Dur", new Vector3(4.0f, 0f, 20.4f), 200f);
        Nokta(c, "Alexander_Saldiri", new Vector3(2.75f, 0f, 18.1f), 180f);
        Nokta(c, "Anka_Bekle", new Vector3(-3.5f, 0f, 22.0f), 135f);
        Nokta(c, "Anka_Gelis", new Vector3(-3.5f, 0f, 22.0f), 135f);
        Nokta(c, "Anka_Dur", new Vector3(1.4f, 0f, 17.4f), 110f);
        Nokta(c, "Alexander_Kacis", new Vector3(1.2f, 0f, 34.6f), 0f);
        Nokta(c, "Cete_1_Kacis", new Vector3(0.2f, 0f, 35.1f), 0f);
        Nokta(c, "Cete_2_Kacis", new Vector3(2.4f, 0f, 35.3f), 0f);
        Nokta(c, "Anka_Gidis", new Vector3(5.5f, 0f, 28.5f), 0f);
        // gece yangın
        Nokta(c, "Gece_Giris", new Vector3(1.6f, 0f, -8f), 0f);
        Nokta(c, "AnkaAnne_Yer", new Vector3(2.2f, 0f, 32.8f), 335f);
        Nokta(c, "Tutan_1", new Vector3(1.55f, 0f, 32.15f), 30f);
        Nokta(c, "Tutan_2", new Vector3(2.95f, 0f, 32.1f), 325f);
        Nokta(c, "Ates_Sutunu", new Vector3(0f, 0f, 40.5f), 0f);
        Nokta(c, "Yangin_Onu", new Vector3(1.6f, 0f, 29.2f), 0f);
        KamNokta(c, "Kam_Yangin_1", new Vector3(-7.5f, 2.4f, 21.5f), new Vector3(0f, 4.2f, 39f));
        KamNokta(c, "Kam_Yangin_2", new Vector3(-4.2f, 1.8f, 26.5f), new Vector3(0.2f, 5.2f, 39f));
        Nokta(c, "AnkaEv_Kapi", new Vector3(-0.5f, 0f, 36.6f), 0f);
        // yanan evin içi
        Nokta(c, "Ic_Giris", new Vector3(56f, 0f, -3.3f), 0f);
        Nokta(c, "Ic_Anka", new Vector3(64.9f, 3f, 0.6f), 135f);
        Nokta(c, "Ic_Merdiven", new Vector3(57.0f, 0f, -2.4f), 0f);
        Nokta(c, "Ic_Sandik", new Vector3(59.6f, 0f, -1.6f), 0f);
        Nokta(c, "Ic_SandikUst", new Vector3(59.6f, 0.72f, -0.75f), 0f);
        Nokta(c, "Ic_Dolap", new Vector3(59.6f, 0.72f, -0.3f), 0f);
        Nokta(c, "Ic_DolapUst", new Vector3(59.6f, 1.86f, 1.2f), 0f);
        Nokta(c, "Ic_UstKat", new Vector3(59.6f, 3f, 2.45f), 0f);
        Nokta(c, "Ic_KapiOnu", new Vector3(61.05f, 3f, 3.0f), 90f);
        Nokta(c, "Ic_Kapi", new Vector3(62.0f, 3f, 3.0f), 90f);
        Nokta(c, "Ic_AnkaYani", new Vector3(63.2f, 3f, 2.9f), 135f);
        Nokta(c, "Ic_AnkaAl", new Vector3(64.2f, 3f, 1.5f), 135f);
        Nokta(c, "Ic_Cikis", new Vector3(56f, 0f, -4.8f), 180f);
        // final
        Nokta(c, "Final_Diz", new Vector3(1.0f, 0f, 30.6f), 225f);
        Nokta(c, "Final_AnkaAnne", new Vector3(-0.6f, 0f, 31.9f), 129f);
        Nokta(c, "Final_Seyirci_1", new Vector3(3.4f, 0f, 32.6f), 230f);
        Nokta(c, "Final_Seyirci_2", new Vector3(2.2f, 0f, 33.9f), 200f);
        Nokta(c, "Final_Seyirci_3", new Vector3(-2.2f, 0f, 33.4f), 131f);
        Nokta(c, "Final_Seyirci_4", new Vector3(4.0f, 0f, 29.8f), 285f);
        Nokta(c, "Final_Seyirci_5", new Vector3(0.4f, 0f, 34.3f), 171f);
        KamNokta(c, "Kam_Olum_1", new Vector3(-1.75f, 1.55f, 28.45f), new Vector3(0.55f, 0.7f, 30.8f));
        KamNokta(c, "Kam_Olum_2", new Vector3(-0.85f, 1.15f, 29.2f), new Vector3(0.5f, 0.72f, 30.75f));
        KamNokta(c, "Kam_Gok_1", new Vector3(2.6f, 1.2f, 25.8f), new Vector3(0.4f, 6.5f, 38f));
        KamNokta(c, "Kam_Gok_2", new Vector3(1.8f, 1.0f, 26.6f), new Vector3(0f, 16.5f, 41f));
        Nokta(c, "Final_AnkaBaba_Gelis", new Vector3(-1.5f, 0f, 18.5f), 20f);
        Nokta(c, "Final_AnkaBaba_Dur", new Vector3(-0.6f, 0f, 28.6f), 40f);
        Nokta(c, "Final_AnkaYer", new Vector3(0f, 0f, 31.0f), 315f);
        Nokta(c, "Final_Ayakta", new Vector3(1.9f, 0f, 31.6f), 220f);
        Nokta(c, "Final_AnkaAnne_Diz", new Vector3(-0.25f, 0f, 29.85f), 45f);
        Nokta(c, "Final_Cikis", new Vector3(2.0f, 0f, 16.0f), 180f);
    }

    // ================================================================== oyuncu ve karakterler

    private static GameObject B1Oyuncu(B1 c, Vector3 konum)
    {
        GameObject player = new GameObject("Player");
        player.tag = "Player";
        player.transform.SetPositionAndRotation(konum, Quaternion.identity);

        CharacterController cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.3f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.35f;
        cc.skinWidth = 0.04f;

        player.AddComponent<PlayerMotor>();
        Health health = player.AddComponent<Health>();
        SetFloat(health, "maxHealth", 100f);
        SetFloat(health, "destroyDelayOnDeath", -1f);
        SetFloat(health, "invulnerableAfterHit", 0.5f);

        PlayerInteractor interactor = player.AddComponent<PlayerInteractor>();
        SetMask(interactor, "interactableMask", 1 << c.etkilesim);

        PlayerMeleeAttack melee = player.AddComponent<PlayerMeleeAttack>();
        SetMask(melee, "hitMask", 1 << c.dusman);
        SetRef(melee, "hitVfxPrefab", c.kit.hitVfx);

        PlayerElementPowers powers = player.AddComponent<PlayerElementPowers>();
        SetMask(powers, "hitMask", 1 << c.dusman);
        SerializedObject so = new SerializedObject(powers);
        SerializedProperty list = so.FindProperty("powers");
        if (list != null && list.arraySize > 0)
        {
            SerializedProperty vfx = list.GetArrayElementAtIndex(0).FindPropertyRelative("vfxPrefab");
            if (vfx != null) vfx.objectReferenceValue = c.kit.fireNova;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        Light glowLight = CreatePointLight("Isik", player.transform, new Vector3(0f, 2.4f, 0.4f), new Color(1f, 0.85f, 0.7f), 0.45f, 3.5f);
        ElementGlow elementGlow = player.AddComponent<ElementGlow>();
        SetRef(elementGlow, "glowLight", glowLight);
        player.AddComponent<PlayerDeathHandler>();

        InsanAnimator anim = KarakterAraci.ModelEkle(player, "Lykiay_Genc", false);
        // kılıç (Bölüm 1'de yalnızca yangın gecesi kuşanır)
        KilicTak(player, anim, c.kit.trail, false);
        SetBool(anim, "silahli", false);
        TozEkle(player, c.duman);
        HitFlash flash = player.AddComponent<HitFlash>();
        SetRef(flash, "flashMaterial", c.kit.flash);
        RenderersBagla(flash, player);
        return player;
    }

    /// <summary>Oyuncunun eline Kilic_Xiphos modelini ve savuruş izini takar.</summary>
    private static void KilicTak(GameObject player, InsanAnimator anim, Material izMalzemesi, bool aktif)
    {
        GameObject kilic = Esya("Kilic_Xiphos", player.transform, player.transform.position, 0f, 1.1f, false);
        if (kilic == null) return;
        kilic.name = "Kilic";
        GameObject uc = new GameObject("KilicUcu");
        uc.transform.SetParent(kilic.transform, false);
        uc.transform.localPosition = new Vector3(0f, 0f, 0.6f);
        TrailRenderer iz = uc.AddComponent<TrailRenderer>();
        iz.time = 0.14f;
        iz.minVertexDistance = 0.03f;
        iz.widthMultiplier = 0.28f;
        iz.widthCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.6f, 0.25f), 1f) },
            new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
        iz.colorGradient = g;
        iz.sharedMaterial = izMalzemesi;
        iz.shadowCastingMode = ShadowCastingMode.Off;
        iz.receiveShadows = false;
        iz.alignment = LineAlignment.View;
        iz.emitting = false;
        SetRef(anim, "kilic", kilic.transform);
        SetRef(anim, "kilicIzi", iz);
        kilic.SetActive(aktif);
    }

    /// <summary>Adım/zıplama/iniş tozu ve sesleri (InsanAnimator'dan SONRA eklenmeli).</summary>
    private static void TozEkle(GameObject karakter, Material malzeme)
    {
        HareketTozu toz = karakter.AddComponent<HareketTozu>();
        SetRef(toz, "tozMalzemesi", malzeme);
    }

    private static void RenderersBagla(HitFlash flash, GameObject kok)
    {
        SkinnedMeshRenderer[] r = kok.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        SerializedObject so = new SerializedObject(flash);
        SerializedProperty p = so.FindProperty("renderers");
        if (p == null) return;
        p.arraySize = r.Length;
        for (int i = 0; i < r.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = r[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject Kisi(B1 c, Transform parent, string ad, string model, Vector3 konum, float yaw, float olcek = 1f)
    {
        GameObject go = new GameObject(ad);
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(konum, Quaternion.Euler(0f, yaw, 0f));
        KarakterAraci.ModelEkle(go, model, KarakterAraci.Kadin(model));
        Transform gorsel = go.transform.Find("Gorsel");
        if (gorsel != null && Mathf.Abs(olcek - 1f) > 0.001f) gorsel.localScale = Vector3.one * olcek;
        go.AddComponent<NpcYurutucu>();
        return go;
    }

    private static void KapsulEkle(GameObject go)
    {
        CapsuleCollider k = go.AddComponent<CapsuleCollider>();
        k.center = new Vector3(0f, 0.9f, 0f);
        k.height = 1.8f;
        k.radius = 0.28f;
    }

    private static GameObject Ogrenci(B1 c, string ad, string model, Vector3 konum, float yaw, float can)
    {
        GameObject go = Kisi(c, c.karakterler, ad, model, konum, yaw);
        go.layer = c.dusman;
        CharacterController cc = go.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.3f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.35f;
        Health h = go.AddComponent<Health>();
        SetFloat(h, "maxHealth", can);
        SetFloat(h, "destroyDelayOnDeath", -1f);
        SetFloat(h, "invulnerableAfterHit", 0.2f);
        SimpleEnemy e = go.AddComponent<SimpleEnemy>();
        SetFloat(e, "damage", 6f);
        SetFloat(e, "moveSpeed", 2.6f);
        SetFloat(e, "aggroRange", 14f);
        SetFloat(e, "attackCooldown", 1.7f);
        SetFloat(e, "playerKnockback", 3.5f);
        e.enabled = false;
        HitFlash flash = go.AddComponent<HitFlash>();
        SetRef(flash, "flashMaterial", c.kit.flash);
        RenderersBagla(flash, go);
        return go;
    }

    private static void B1Karakterler(B1 c)
    {
        Transform k = c.karakterler;
        GameObject g;
        g = Kisi(c, k, "Baba", "Baba", P(c, "Baba_Masa"), Yaw(c, "Baba_Masa"));
        KapsulEkle(g);
        g = Kisi(c, k, "Anne", "Anne", P(c, "Anne_Masa"), Yaw(c, "Anne_Masa"));
        KapsulEkle(g);
        g = Kisi(c, k, "Anka", "Anka", P(c, "Anka_Bekle"), Yaw(c, "Anka_Bekle"));
        KapsulEkle(g);
        g = Kisi(c, k, "Alexander", "Alexander", P(c, "Alexander_Bekle"), Yaw(c, "Alexander_Bekle"));
        KapsulEkle(g);
        Ogrenci(c, "Cete_1", "Cete_1", P(c, "Cete1_Bekle"), Yaw(c, "Cete1_Bekle"), 45f);
        Ogrenci(c, "Cete_2", "Cete_2", P(c, "Cete2_Bekle"), Yaw(c, "Cete2_Bekle"), 45f);
        string[] musteriModel = { "Halk_Kadin", "Halk_Erkek", "Halk_Kadin" };
        float[] musteriOlcek = { 1f, 1f, 0.96f };
        for (int i = 1; i <= 3; i++)
        {
            g = Kisi(c, k, "Musteri_" + i, musteriModel[i - 1], P(c, "Musteri_" + i), Yaw(c, "Musteri_" + i), musteriOlcek[i - 1]);
            KapsulEkle(g);
        }
        g = Kisi(c, k, "Anka_Anne", "Anka_Anne", P(c, "AnkaAnne_Yer"), Yaw(c, "AnkaAnne_Yer"));
        KapsulEkle(g);
        g = Kisi(c, k, "Tutan_1", "Halk_Erkek", P(c, "Tutan_1"), Yaw(c, "Tutan_1"), 1.03f);
        KapsulEkle(g);
        g = Kisi(c, k, "Tutan_2", "Halk_Kadin", P(c, "Tutan_2"), Yaw(c, "Tutan_2"));
        KapsulEkle(g);
        g = Kisi(c, k, "Anka_Baba", "Anka_Baba", P(c, "Final_AnkaBaba_Dur"), Yaw(c, "Final_AnkaBaba_Dur"));
        KapsulEkle(g);
        string[] seyirci = { "Halk_Erkek", "Halk_Kadin", "Halk_Erkek", "Halk_Kadin", "Halk_Erkek" };
        float[] seyirciOlcek = { 1f, 0.97f, 1.04f, 1.02f, 0.95f };
        for (int i = 1; i <= 5; i++)
        {
            g = Kisi(c, k, "Seyirci_" + i, seyirci[i - 1], P(c, "Final_Seyirci_" + i), Yaw(c, "Final_Seyirci_" + i), seyirciOlcek[i - 1]);
            KapsulEkle(g);
        }
        // başlangıçta yalnızca Baba ve Anne görünür (yönetici her sahnede kendisi ayarlar)
        for (int i = 0; i < k.childCount; i++)
        {
            string ad = k.GetChild(i).name;
            k.GetChild(i).gameObject.SetActive(ad == "Baba" || ad == "Anne");
        }
    }

    private static GameObject Yolcu(B1 c, Transform grup, string ad, string model, Vector3[] yol, bool kos, InsanPoz poz, float gecikme, float olcek = 1f)
    {
        Vector3 bas = yol.Length > 0 ? yol[0] : Vector3.zero;
        float yaw = 0f;
        if (yol.Length > 1)
        {
            Vector3 d = yol[1] - yol[0];
            d.y = 0f;
            if (d.sqrMagnitude > 0.001f) yaw = Quaternion.LookRotation(d).eulerAngles.y;
        }
        GameObject go = Kisi(c, grup, ad, model, bas, yaw, olcek);
        if (model.StartsWith("Halk_"))
        {
            // aynı modelden çoğalan halk: kişiye özgü kıyafet rengi (ad'dan kararlı tohum)
            int tohum = 17;
            foreach (char ch in ad) tohum = tohum * 31 + ch;
            go.AddComponent<KiyafetCesidi>().TohumAyarla(tohum);
        }
        KalabalikYolu k = go.AddComponent<KalabalikYolu>();
        SerializedObject so = new SerializedObject(k);
        SerializedProperty p = so.FindProperty("noktalar");
        p.arraySize = yol.Length;
        for (int i = 0; i < yol.Length; i++) p.GetArrayElementAtIndex(i).vector3Value = yol[i];
        so.FindProperty("kos").boolValue = kos;
        so.FindProperty("poz").intValue = (int)poz;
        so.FindProperty("baslangicGecikmesi").floatValue = gecikme;
        so.FindProperty("kendiligindenBasla").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
        return go;
    }

    private static GameObject Duran(B1 c, Transform grup, string ad, string model, Vector3 konum, float yaw, InsanPoz poz, float olcek = 1f)
    {
        GameObject go = Yolcu(c, grup, ad, model, new Vector3[0], false, poz, 0f, olcek);
        go.transform.SetPositionAndRotation(konum, Quaternion.Euler(0f, yaw, 0f));
        KapsulEkle(go);
        return go;
    }

    private static void KovaVer(B1 c, GameObject kisi)
    {
        Transform tutamak = new GameObject("Kova_Tutamak").transform;
        tutamak.SetParent(kisi.transform, false);
        tutamak.localPosition = new Vector3(0.3f, 0.9f, 0f);
        GameObject kova = Esya("Kova", tutamak, tutamak.position, 0f, 1f, false);
        if (kova != null) kova.transform.localPosition = new Vector3(0f, -0.44f, 0f);
        InsanAnimator a = kisi.GetComponent<InsanAnimator>();
        if (a != null) SetRef(a, "asiliEsya", tutamak);
    }

    private static void B1Kalabalik(B1 c)
    {
        // gündüz pazarı
        Transform g = c.gunduz;
        Yolcu(c, g, "Halk_1", "Halk_Kadin", new[] { new Vector3(-2.1f, 0f, -9f), new Vector3(-2.3f, 0f, 12.5f), new Vector3(-5.2f, 0f, 21.5f), new Vector3(-2.2f, 0f, 28.5f) }, false, InsanPoz.Yok, 0f);
        Yolcu(c, g, "Halk_2", "Halk_Erkek", new[] { new Vector3(2.3f, 0f, 27f), new Vector3(2.6f, 0f, 13f), new Vector3(1.8f, 0f, -11f) }, false, InsanPoz.Yok, 1.5f);
        Yolcu(c, g, "Halk_3", "Halk_Erkek", new[] { new Vector3(-5.1f, 0f, 11.8f), new Vector3(5.0f, 0f, 15.2f) }, false, InsanPoz.Yok, 0.6f, 1.04f);
        Yolcu(c, g, "Halk_4", "Halk_Kadin", new[] { new Vector3(5.1f, 0f, 28.4f), new Vector3(-4.9f, 0f, 25.1f) }, false, InsanPoz.Yok, 2.2f, 0.95f);
        Yolcu(c, g, "Halk_5", "Halk_Erkek", new[] { new Vector3(0.9f, 0f, 35.6f), new Vector3(2.2f, 0f, 24f), new Vector3(2.4f, 0f, 14.5f) }, false, InsanPoz.Yok, 3.0f, 0.98f);
        GameObject h6 = Yolcu(c, g, "Halk_6", "Halk_Kadin", new[] { new Vector3(-1.2f, 0f, 2.5f), new Vector3(1.5f, 0f, -5.5f) }, false, InsanPoz.KovaTasiyan, 1.0f, 1.02f);
        KovaVer(c, h6);
        // tezgahların arkasında satıcılar
        float[] batiTezgah = { 13.5f, 18.1f, 26.6f };
        float[] doguTezgah = { 12.6f, 17.2f, 24.6f };
        string[] satici = { "Halk_Erkek", "Halk_Kadin", "Halk_Erkek" };
        for (int i = 0; i < 3; i++)
        {
            Duran(c, g, "Satici_B" + i, satici[i], new Vector3(-8.15f, 0f, batiTezgah[i]), 90f, i == 1 ? InsanPoz.Konusma : InsanPoz.Yok, 1f - 0.03f * i);
            Duran(c, g, "Satici_D" + i, satici[2 - i], new Vector3(8.15f, 0f, doguTezgah[i]), 270f, i == 0 ? InsanPoz.Konusma : InsanPoz.Yok, 0.97f + 0.03f * i);
        }
        // güney sokağı: kapı önünde sohbet eden komşular, gelip geçenler
        Duran(c, g, "Komsu_1", "Halk_Kadin", new Vector3(2.75f, 0f, -4.6f), 300f, InsanPoz.Konusma, 0.97f);
        Duran(c, g, "Komsu_2", "Halk_Kadin", new Vector3(2.05f, 0f, -3.9f), 128f, InsanPoz.Yok, 1.01f);
        Duran(c, g, "Komsu_3", "Halk_Erkek", new Vector3(-3.0f, 0f, -11.4f), 55f, InsanPoz.Yok, 1.03f);
        Duran(c, g, "Komsu_4", "Halk_Erkek", new Vector3(-2.3f, 0f, -10.75f), 232f, InsanPoz.Konusma, 0.99f);
        Yolcu(c, g, "Halk_7", "Halk_Erkek", new[] { new Vector3(1.2f, 0f, 9.5f), new Vector3(0.8f, 0f, -12.5f) }, false, InsanPoz.Yok, 4.0f, 1.0f);
        GameObject h8 = Yolcu(c, g, "Halk_8", "Halk_Kadin", new[] { new Vector3(-0.6f, 0f, -12.8f), new Vector3(-1.0f, 0f, 10.0f), new Vector3(-5.0f, 0f, 12.6f) }, false, InsanPoz.KovaTasiyan, 2.6f, 0.96f);
        KovaVer(c, h8);
        // meydan: tezgahlara bakan müşteriler
        Duran(c, g, "Musteri_Tezgah_D", "Halk_Kadin", new Vector3(5.55f, 0f, 13.3f), 90f, InsanPoz.Yok, 0.98f);
        Duran(c, g, "Musteri_Tezgah_B", "Halk_Erkek", new Vector3(-5.6f, 0f, 26.9f), 270f, InsanPoz.Isaret, 1.01f);
        // meydanın üstünde dönen kuş sürüsü (gölgeleri taşlarda gezer)
        GameObject kus = new GameObject("KusSurusu");
        kus.transform.SetParent(g, false);
        kus.transform.position = new Vector3(0f, 0f, 14f);
        kus.AddComponent<KusSurusu>();
        // kuyu başı ve bank
        Duran(c, g, "Kuyu_1", "Halk_Kadin", new Vector3(0.2f, 0f, 21.75f), 180f, InsanPoz.Uzanan);
        Duran(c, g, "Kuyu_2", "Halk_Kadin", new Vector3(-0.9f, 0f, 22.4f), 84f, InsanPoz.Konusma, 0.97f);
        Duran(c, g, "Kuyu_3", "Halk_Erkek", new Vector3(0.9f, 0f, 22.6f), 264f, InsanPoz.Yok);
        Duran(c, g, "Bank_1", "Halk_Erkek", new Vector3(-7.45f, 0f, 21.6f), 90f, InsanPoz.Oturan, 1.02f);
        Duran(c, g, "Bank_2", "Halk_Kadin", new Vector3(-7.45f, 0f, 22.6f), 90f, InsanPoz.Oturan);

        // gece: kovalarla koşanlar (yangına su taşıyanlar)
        Transform n = c.gece;
        Vector3 kuyu = new Vector3(0f, 0f, 20.5f);
        Vector3[][] yollar =
        {
            new[] { new Vector3(-1.4f, 0f, 22.2f), new Vector3(-1.6f, 0f, 34.6f) },
            new[] { new Vector3(0.4f, 0f, 22.2f), new Vector3(0.1f, 0f, 34.9f) },
            new[] { new Vector3(-3.1f, 0f, 34.4f), new Vector3(-2.4f, 0f, 22.6f) },
            new[] { new Vector3(1.4f, 0f, -9f), new Vector3(2.4f, 0f, 34.6f) },
            new[] { new Vector3(-1.5f, 0f, -6f), new Vector3(-2.0f, 0f, 34.2f) },
            new[] { new Vector3(4.9f, 0f, 14f), new Vector3(3.9f, 0f, 35.3f) },
            new[] { new Vector3(-6.0f, 0f, 16f), new Vector3(-3.7f, 0f, 33.8f) },
            new[] { new Vector3(-0.4f, 0f, 35.0f), new Vector3(-0.3f, 0f, 22.8f) },
        };
        string[] modeller = { "Halk_Erkek", "Halk_Kadin", "Halk_Erkek", "Halk_Erkek", "Halk_Kadin", "Halk_Erkek", "Halk_Kadin", "Halk_Erkek" };
        for (int i = 0; i < yollar.Length; i++)
        {
            GameObject k = Yolcu(c, n, "Kovaci_" + i, modeller[i], yollar[i], true, InsanPoz.KovaTasiyan, i * 0.45f, 0.95f + 0.02f * (i % 4));
            KovaVer(c, k);
        }
        Duran(c, n, "Su_Atan_1", "Halk_Erkek", new Vector3(-2.6f, 0f, 35.6f), 10f, InsanPoz.Uzanan, 1.02f);
        Duran(c, n, "Su_Atan_2", "Halk_Kadin", new Vector3(3.3f, 0f, 35.2f), 345f, InsanPoz.Uzanan);
        Duran(c, n, "Kuyu_Gece", "Halk_Erkek", kuyu + new Vector3(-1.2f, 0f, -0.5f), 70f, InsanPoz.Uzanan);
        Duran(c, n, "Bakan_1", "Halk_Kadin", new Vector3(-2.9f, 0f, 28.4f), 20f, InsanPoz.Korkmus, 0.96f);
        Duran(c, n, "Bakan_2", "Halk_Erkek", new Vector3(5.3f, 0f, 29.0f), 340f, InsanPoz.YukariBak);
    }

    // ================================================================== efektler (prefablar ve sahne objeleri)

    private static void B1Efektler(B1 c)
    {
        Material ates = c.kit.fire;
        // orta boy alev öbeği (pencere, eşya)
        {
            GameObject root = new GameObject("VFX_Alev");
            ParticleSystem alev = NewSystem(root.transform, "Alev", ates, new Vector3(-90f, 0f, 0f), true, 1f, 70);
            ParticleSystem.MainModule m = alev.main;
            m.prewarm = true;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.0f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.85f, 1.45f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.4f), new Color(1f, 0.5f, 0.18f));
            ParticleSystem.EmissionModule em = alev.emission;
            em.rateOverTime = 34f;
            ParticleSystem.ShapeModule sh = alev.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 10f;
            sh.radius = 0.45f;
            FadeOut(alev, new Color(1f, 0.85f, 0.5f), new Color(0.75f, 0.12f, 0.02f));
            SizeOverLife(alev, 1f, 0.6f);
            Noise(alev, 0.6f, 1.6f);
            AlevYap(c, alev);
            ParticleSystem kor = NewSystem(root.transform, "Kivilcim", ates, new Vector3(-90f, 0f, 0f), true, 1f, 30);
            m = kor.main;
            m.prewarm = true;
            m.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.8f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.8f, 0.4f), new Color(1f, 0.45f, 0.1f));
            em = kor.emission;
            em.rateOverTime = 8f;
            sh = kor.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 25f;
            sh.radius = 0.4f;
            FadeOut(kor, Color.white, new Color(1f, 0.35f, 0.08f), true);
            Noise(kor, 1.0f, 0.8f);
            KivilcimYap(c, kor, false);
            ParticleSystem dm = NewSystem(root.transform, "Duman", c.duman, new Vector3(-90f, 0f, 0f), true, 1f, 24);
            m = dm.main;
            m.prewarm = true;
            m.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.4f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.9f, 1.6f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.9f, 1.6f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.12f, 0.1f, 0.09f, 0.55f), new Color(0.2f, 0.17f, 0.15f, 0.45f));
            em = dm.emission;
            em.rateOverTime = 5f;
            sh = dm.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 12f;
            sh.radius = 0.35f;
            dm.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            FadeOut(dm, new Color(0.25f, 0.2f, 0.18f), new Color(0.08f, 0.07f, 0.07f));
            SizeOverLife(dm, 0.6f, 1.8f);
            Noise(dm, 0.35f, 0.5f);
            DumanYap(dm);
            ((ParticleSystemRenderer)dm.GetComponent<ParticleSystemRenderer>()).sortingFudge = 10f;
            Light l = CreatePointLight("Isik", root.transform, new Vector3(0f, 0.8f, 0f), new Color(1f, 0.5f, 0.18f), 2.4f, 6f);
            FlickerLight f = l.gameObject.AddComponent<FlickerLight>();
            SetFloat(f, "baseIntensity", 2.4f);
            SetFloat(f, "flickerAmount", 0.7f);
            c.alev = SavePrefab(root, VfxDir + "/VFX_Alev.prefab");
        }
        // büyük alev (çatıdan fışkıran)
        {
            GameObject root = new GameObject("VFX_BuyukAlev");
            ParticleSystem alev = NewSystem(root.transform, "Alev", ates, new Vector3(-90f, 0f, 0f), true, 1f, 90);
            ParticleSystem.MainModule m = alev.main;
            m.prewarm = true;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(2.0f, 3.6f);
            m.startSize = new ParticleSystem.MinMaxCurve(1.9f, 3.4f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.72f, 0.35f), new Color(1f, 0.46f, 0.15f));
            ParticleSystem.EmissionModule em = alev.emission;
            em.rateOverTime = 40f;
            ParticleSystem.ShapeModule sh = alev.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 12f;
            sh.radius = 1.2f;
            FadeOut(alev, new Color(1f, 0.85f, 0.5f), new Color(0.7f, 0.1f, 0.02f));
            SizeOverLife(alev, 1f, 0.6f);
            Noise(alev, 1.0f, 1.2f);
            AlevYap(c, alev);
            c.buyukAlev = SavePrefab(root, VfxDir + "/VFX_BuyukAlev.prefab");
        }
        // duman sütunu
        {
            GameObject root = new GameObject("VFX_DumanSutunu");
            ParticleSystem dm = NewSystem(root.transform, "Duman", c.duman, new Vector3(-90f, 0f, 0f), true, 1f, 60);
            ParticleSystem.MainModule m = dm.main;
            m.prewarm = true;
            m.startLifetime = new ParticleSystem.MinMaxCurve(6f, 9f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 2.8f);
            m.startSize = new ParticleSystem.MinMaxCurve(3f, 5f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.1f, 0.08f, 0.08f, 0.7f), new Color(0.18f, 0.14f, 0.12f, 0.6f));
            ParticleSystem.EmissionModule em = dm.emission;
            em.rateOverTime = 6f;
            ParticleSystem.ShapeModule sh = dm.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 10f;
            sh.radius = 2.2f;
            FadeOut(dm, new Color(0.35f, 0.2f, 0.12f), new Color(0.06f, 0.06f, 0.07f));
            SizeOverLife(dm, 0.6f, 2.2f);
            Noise(dm, 0.8f, 0.2f);
            DumanYap(dm);
            ParticleSystem.VelocityOverLifetimeModule v = dm.velocityOverLifetime;
            v.enabled = true;
            v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
            v.y = new ParticleSystem.MinMaxCurve(0f, 0f);
            v.z = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
            c.dumanSutunu = SavePrefab(root, VfxDir + "/VFX_DumanSutunu.prefab");
        }
        // kor yağmuru (yangının etrafında savrulan kıvılcımlar)
        {
            GameObject root = new GameObject("VFX_KorYagmuru");
            ParticleSystem kor = NewSystem(root.transform, "Kor", ates, Vector3.zero, true, 1f, 80);
            ParticleSystem.MainModule m = kor.main;
            m.prewarm = true;
            m.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.35f), new Color(1f, 0.4f, 0.08f));
            m.gravityModifier = -0.04f;
            ParticleSystem.EmissionModule em = kor.emission;
            em.rateOverTime = 14f;
            ParticleSystem.ShapeModule sh = kor.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(10f, 4f, 8f);
            FadeOut(kor, Color.white, new Color(1f, 0.3f, 0.05f));
            Noise(kor, 0.9f, 0.4f);
            KivilcimYap(c, kor, false);
            c.korYagmuru = SavePrefab(root, VfxDir + "/VFX_KorYagmuru.prefab");
        }
        // iç duman katmanı (tavanda)
        {
            GameObject root = new GameObject("VFX_IcDuman");
            ParticleSystem dm = NewSystem(root.transform, "Duman", c.duman, Vector3.zero, true, 1f, 50);
            ParticleSystem.MainModule m = dm.main;
            m.prewarm = true;
            m.startLifetime = new ParticleSystem.MinMaxCurve(7f, 10f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.2f);
            m.startSize = new ParticleSystem.MinMaxCurve(3f, 5.5f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.08f, 0.06f, 0.05f, 0.5f), new Color(0.16f, 0.1f, 0.07f, 0.4f));
            ParticleSystem.EmissionModule em = dm.emission;
            em.rateOverTime = 5f;
            ParticleSystem.ShapeModule sh = dm.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(13f, 0.6f, 8f);
            FadeOut(dm, new Color(0.3f, 0.15f, 0.08f), new Color(0.05f, 0.04f, 0.04f));
            Noise(dm, 0.25f, 0.15f);
            DumanYap(dm);
            c.icDuman = SavePrefab(root, VfxDir + "/VFX_IcDuman.prefab");
        }
        // ateş sütunu: Lykiay'ın haykırışıyla yangın göğe yükselir
        {
            GameObject root = new GameObject("VFX_AtesSutunu");
            ParticleSystem sutun = NewSystem(root.transform, "Sutun", ates, new Vector3(-90f, 0f, 0f), true, 1f, 260);
            ParticleSystem.MainModule m = sutun.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.0f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(12f, 17f);
            m.startSize = new ParticleSystem.MinMaxCurve(2.6f, 4.6f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.35f), new Color(1f, 0.5f, 0.15f));
            ParticleSystem.EmissionModule em = sutun.emission;
            em.rateOverTime = 120f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 60) });
            ParticleSystem.ShapeModule sh = sutun.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 4f;
            sh.radius = 1.6f;
            FadeOut(sutun, new Color(1f, 0.92f, 0.65f), new Color(0.8f, 0.15f, 0.02f), true);
            SizeOverLife(sutun, 0.8f, 1.6f);
            Noise(sutun, 1.6f, 0.6f);
            AlevYap(c, sutun, 6f);
            ParticleSystem halka = NewSystem(root.transform, "Halka", c.kit.ring, new Vector3(-90f, 0f, 0f), false, 1f, 4);
            m = halka.main;
            m.startLifetime = 1.1f;
            m.startSpeed = 0f;
            m.startSize = 2f;
            m.startColor = new Color(1f, 0.6f, 0.25f);
            Burst(halka, 2);
            ParticleSystem.SizeOverLifetimeModule hs = halka.sizeOverLifetime;
            hs.enabled = true;
            hs.size = new ParticleSystem.MinMaxCurve(14f, AnimationCurve.EaseInOut(0f, 0.1f, 1f, 1f));
            FadeOut(halka, Color.white, new Color(1f, 0.4f, 0.1f), true);
            ((ParticleSystemRenderer)halka.GetComponent<ParticleSystemRenderer>()).renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            ParticleSystem kivilcim = NewSystem(root.transform, "Kivilcim", ates, new Vector3(-90f, 0f, 0f), true, 1f, 160);
            m = kivilcim.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.8f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(8f, 16f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.9f, 0.6f), new Color(1f, 0.55f, 0.2f));
            em = kivilcim.emission;
            em.rateOverTime = 60f;
            sh = kivilcim.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 18f;
            sh.radius = 1.4f;
            FadeOut(kivilcim, Color.white, new Color(1f, 0.35f, 0.08f), true);
            Noise(kivilcim, 2f, 0.6f);
            KivilcimYap(c, kivilcim, true);
            Light l = CreatePointLight("Isik", root.transform, new Vector3(0f, 9f, -3f), new Color(1f, 0.55f, 0.2f), 14f, 40f);
            FlickerLight f = l.gameObject.AddComponent<FlickerLight>();
            SetFloat(f, "baseIntensity", 14f);
            SetFloat(f, "flickerAmount", 3f);
            c.atesSutunu = SavePrefab(root, VfxDir + "/VFX_AtesSutunu.prefab");
        }
        // kapı kırılınca toz ve kıymık
        {
            GameObject root = new GameObject("VFX_KapiToz");
            ParticleSystem toz = NewSystem(root.transform, "Toz", c.duman, Vector3.zero, false, 1f, 30);
            ParticleSystem.MainModule m = toz.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 2f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.3f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.3f, 0.24f, 0.2f, 0.6f), new Color(0.45f, 0.36f, 0.3f, 0.5f));
            Burst(toz, 18);
            ParticleSystem.ShapeModule sh = toz.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(0.3f, 2f, 1.1f);
            FadeOut(toz, new Color(0.5f, 0.4f, 0.32f), new Color(0.2f, 0.17f, 0.15f), true);
            SizeOverLife(toz, 0.6f, 1.8f);
            DumanYap(toz);
            ParticleSystem kiymik = NewSystem(root.transform, "Kiymik", c.kit.blood, Vector3.zero, false, 1f, 30);
            m = kiymik.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(3f, 6f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
            m.startColor = new Color(0.2f, 0.12f, 0.07f);
            m.gravityModifier = 1.2f;
            Burst(kiymik, 24);
            sh = kiymik.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.4f;
            c.kapiToz = SavePrefab(root, VfxDir + "/VFX_KapiToz.prefab");
        }
        // kandil alevi
        {
            GameObject root = new GameObject("VFX_KandilAlevi");
            ParticleSystem alev = NewSystem(root.transform, "Alev", ates, new Vector3(-90f, 0f, 0f), true, 1f, 12);
            ParticleSystem.MainModule m = alev.main;
            m.prewarm = true;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.4f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.25f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.19f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.8f, 0.45f), new Color(1f, 0.6f, 0.25f));
            ParticleSystem.EmissionModule em = alev.emission;
            em.rateOverTime = 22f;
            ParticleSystem.ShapeModule sh = alev.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 2f;
            sh.radius = 0.01f;
            FadeOut(alev, new Color(1f, 0.9f, 0.6f), new Color(1f, 0.4f, 0.1f), true);
            SizeOverLife(alev, 1f, 0.7f);
            AlevYap(c, alev, 3f);
            c.kandilAlevi = SavePrefab(root, VfxDir + "/VFX_KandilAlevi.prefab");
        }
        // mangal ateşi (bölüm 1 sürümü: alev atlası + kıvılcım). Sokak mangalları ve evdeki ocak bunu kullanır.
        {
            GameObject root = new GameObject("VFX_MangalAtesi_B1");
            ParticleSystem alev = NewSystem(root.transform, "Alev", c.alevMat, new Vector3(-90f, 0f, 0f), true, 1f, 40);
            ParticleSystem.MainModule m = alev.main;
            m.prewarm = true;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.85f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.55f, 0.9f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.8f, 0.45f), new Color(1f, 0.55f, 0.2f));
            ParticleSystem.EmissionModule em = alev.emission;
            em.rateOverTime = 22f;
            ParticleSystem.ShapeModule sh = alev.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 6f;
            sh.radius = 0.2f;
            FadeOut(alev, new Color(1f, 0.85f, 0.5f), new Color(0.7f, 0.15f, 0.03f));
            SizeOverLife(alev, 1f, 0.65f);
            Noise(alev, 0.35f, 1.6f);
            AlevYap(c, alev);
            ParticleSystem kor = NewSystem(root.transform, "Kor", c.kivilcimMat, new Vector3(-90f, 0f, 0f), true, 1f, 20);
            m = kor.main;
            m.prewarm = true;
            m.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.5f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.08f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.35f), new Color(1f, 0.45f, 0.1f));
            em = kor.emission;
            em.rateOverTime = 4f;
            sh = kor.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 20f;
            sh.radius = 0.2f;
            FadeOut(kor, Color.white, new Color(1f, 0.4f, 0.1f));
            Noise(kor, 0.6f, 1f);
            Light l = CreatePointLight("Isik", root.transform, new Vector3(0f, 0.5f, 0f), new Color(1f, 0.55f, 0.25f), 2.6f, 8f);
            FlickerLight f = l.gameObject.AddComponent<FlickerLight>();
            SetFloat(f, "baseIntensity", 2.6f);
            SetFloat(f, "flickerAmount", 0.6f);
            c.kit.brazierFire = SavePrefab(root, VfxDir + "/VFX_MangalAtesi_B1.prefab");
        }
    }

    /// <summary>Alev partikülü: 4x4 alev dili atlası (Blender/vfx_dokular.py), ömür boyunca doğuş, uzama, sönme.</summary>
    private static void AlevYap(B1 c, ParticleSystem ps, float aciDerece = 8f)
    {
        ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = c.alevMat;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        if (c.alevMat == c.kit.fire) return;
        ParticleSystem.MainModule m = ps.main;
        m.startRotation = new ParticleSystem.MinMaxCurve(-aciDerece * Mathf.Deg2Rad, aciDerece * Mathf.Deg2Rad);
        ParticleSystem.TextureSheetAnimationModule ts = ps.textureSheetAnimation;
        ts.enabled = true;
        ts.mode = ParticleSystemAnimationMode.Grid;
        ts.numTilesX = 4;
        ts.numTilesY = 4;
        ts.animation = ParticleSystemAnimationType.WholeSheet;
        ts.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 1f));
        ts.cycleCount = 1;
    }

    private static void KivilcimYap(B1 c, ParticleSystem ps, bool uzat)
    {
        ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = c.kivilcimMat;
        if (!uzat) return;
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = 0.02f;
        r.lengthScale = 1.2f;
    }

    /// <summary>Duman: 2x2 duman topağı atlasından her partiküle rastgele bir kare.</summary>
    private static void DumanYap(ParticleSystem ps)
    {
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(TexturesDir + "/T_Duman.png") == null) return;
        ParticleSystem.TextureSheetAnimationModule ts = ps.textureSheetAnimation;
        ts.enabled = true;
        ts.mode = ParticleSystemAnimationMode.Grid;
        ts.numTilesX = 2;
        ts.numTilesY = 2;
        ts.animation = ParticleSystemAnimationType.WholeSheet;
        ts.frameOverTime = new ParticleSystem.MinMaxCurve(0f, 0.999f);
        ts.cycleCount = 1;
    }

    private static void B1EfektObjeleri(B1 c)
    {
        Transform e = c.efektler;
        // omuzdaki su testisi (yönetici oyuncunun omuz kemiğine bağlar)
        GameObject testi = Esya("Testi", e, Vector3.zero, 0f, 1.15f, false);
        if (testi != null)
        {
            testi.name = "OmuzTestisi";
            testi.SetActive(false);
        }
        GameObject sutun = (GameObject)PrefabUtility.InstantiatePrefab(c.atesSutunu, e);
        sutun.name = "AtesSutunu";
        sutun.transform.position = P(c, "Ates_Sutunu") + Vector3.up * 6f;
        sutun.SetActive(false);
        GameObject toz = (GameObject)PrefabUtility.InstantiatePrefab(c.kapiToz, e);
        toz.name = "KapiToz";
        toz.transform.position = P(c, "Ic_Kapi") + new Vector3(0.4f, 1.0f, 0f);
        toz.SetActive(false);
    }

    private static GokYazisi B1GokYazisi(B1 c)
    {
        // Ateşten harfler: GokYazisi, Marcellus harf dış hatlarından (GokYazisiHarfleri.cs) meshleri oyun başında kurar;
        // burada sadece malzemeler ve ışık bağlanır.
        GameObject kok = new GameObject("GokYazisi");
        kok.transform.SetParent(c.efektler, false);
        kok.transform.position = new Vector3(0f, 18.5f, 42.5f);
        Light isik = CreatePointLight("Isik", kok.transform, new Vector3(0f, 0f, -2f), new Color(1f, 0.55f, 0.2f), 0f, 45f);
        GokYazisi g = kok.AddComponent<GokYazisi>();
        Material harf = ParticleMaterial("M_GokYazisi_Harf", "T_AtesDamar", Color.white, true, 0f);
        SetRef(g, "harfMalzemesi", harf);
        SetRef(g, "alevMalzemesi", c.alevMat);
        SetRef(g, "kivilcimMalzemesi", c.kivilcimMat);
        SetRef(g, "isik", isik);
        SetFloat(g, "harfYuksekligi", 4.6f);
        return g;
    }

    // ================================================================== atmosfer

    private static AtmosferAyari Ayar(string ad, Color gunesRenk, float gunesSiddet, Vector2 aci, float golge, Color gok, Color ufuk, Color zemin,
                                      Color sis, float sisBas, float sisSon, Color arka, float pozlama, float doygunluk, Color filtre)
    {
        return new AtmosferAyari
        {
            ad = ad, gunesRengi = gunesRenk, gunesSiddeti = gunesSiddet, gunesAcisi = aci, golgeGucu = golge, gok = gok, ufuk = ufuk, zemin = zemin,
            sis = sis, sisBaslangic = sisBas, sisBitis = sisSon, arkaPlan = arka, pozlama = pozlama, doygunluk = doygunluk, renkFiltresi = filtre
        };
    }

    private static AtmosferAyari[] B1AtmosferAyarlari()
    {
        return new[]
        {
            Ayar("EvAksam", new Color(1f, 0.6f, 0.36f), 0.7f, new Vector2(16f, 75f), 0.8f,
                new Color(0.27f, 0.22f, 0.2f), new Color(0.18f, 0.13f, 0.11f), new Color(0.07f, 0.055f, 0.05f),
                new Color(0.09f, 0.065f, 0.055f), 32f, 78f, new Color(0.03f, 0.022f, 0.02f), 1.1f, -6f, new Color(1f, 0.92f, 0.83f)),
            Ayar("EvGece", new Color(0.5f, 0.62f, 1f), 0.4f, new Vector2(48f, 115f), 0.75f,
                new Color(0.11f, 0.13f, 0.2f), new Color(0.07f, 0.075f, 0.11f), new Color(0.03f, 0.03f, 0.045f),
                new Color(0.03f, 0.035f, 0.05f), 32f, 72f, new Color(0.01f, 0.012f, 0.02f), 1.35f, -18f, new Color(0.9f, 0.95f, 1.05f)),
            Ayar("EvSabah", new Color(1f, 0.9f, 0.76f), 1.6f, new Vector2(28f, 232f), 0.85f,
                new Color(0.5f, 0.54f, 0.62f), new Color(0.4f, 0.38f, 0.35f), new Color(0.14f, 0.12f, 0.11f),
                new Color(0.55f, 0.58f, 0.62f), 36f, 95f, new Color(0.5f, 0.55f, 0.62f), 0.65f, -4f, new Color(1f, 0.98f, 0.95f)),
            Ayar("Gunduz", new Color(1f, 0.94f, 0.82f), 2.2f, new Vector2(52f, 212f), 0.85f,
                new Color(0.56f, 0.62f, 0.74f), new Color(0.48f, 0.46f, 0.42f), new Color(0.18f, 0.16f, 0.13f),
                new Color(0.66f, 0.68f, 0.7f), 42f, 120f, new Color(0.62f, 0.68f, 0.76f), 0.75f, -2f, new Color(1f, 0.98f, 0.93f)),
            Ayar("Gece", new Color(0.55f, 0.65f, 1f), 0.55f, new Vector2(42f, 140f), 0.8f,
                new Color(0.12f, 0.135f, 0.2f), new Color(0.11f, 0.08f, 0.07f), new Color(0.035f, 0.035f, 0.05f),
                new Color(0.07f, 0.045f, 0.04f), 34f, 92f, new Color(0.02f, 0.014f, 0.018f), 1.15f, -4f, new Color(1f, 0.94f, 0.9f)),
            Ayar("YanginIc", new Color(1f, 0.5f, 0.2f), 0f, new Vector2(50f, 120f), 0.8f,
                new Color(0.56f, 0.22f, 0.1f), new Color(0.4f, 0.15f, 0.07f), new Color(0.17f, 0.07f, 0.03f),
                new Color(0.13f, 0.055f, 0.025f), 30f, 62f, new Color(0.02f, 0.01f, 0.006f), 1.3f, 0f, new Color(1f, 0.88f, 0.78f)),
        };
    }

    private static Atmosfer B1Atmosfer(B1 c, Light gunes, Volume volume)
    {
        GameObject go = new GameObject("_Atmosfer");
        Atmosfer a = go.AddComponent<Atmosfer>();
        SetRef(a, "gunes", gunes);
        SetRef(a, "volume", volume);
        AtmosferAyari[] ayarlar = B1AtmosferAyarlari();
        SerializedObject so = new SerializedObject(a);
        SerializedProperty p = so.FindProperty("ayarlar");
        p.arraySize = ayarlar.Length;
        for (int i = 0; i < ayarlar.Length; i++)
        {
            SerializedProperty e = p.GetArrayElementAtIndex(i);
            AtmosferAyari x = ayarlar[i];
            e.FindPropertyRelative("ad").stringValue = x.ad;
            e.FindPropertyRelative("gunesRengi").colorValue = x.gunesRengi;
            e.FindPropertyRelative("gunesSiddeti").floatValue = x.gunesSiddeti;
            e.FindPropertyRelative("gunesAcisi").vector2Value = x.gunesAcisi;
            e.FindPropertyRelative("golgeGucu").floatValue = x.golgeGucu;
            e.FindPropertyRelative("gok").colorValue = x.gok;
            e.FindPropertyRelative("ufuk").colorValue = x.ufuk;
            e.FindPropertyRelative("zemin").colorValue = x.zemin;
            e.FindPropertyRelative("sis").colorValue = x.sis;
            e.FindPropertyRelative("sisBaslangic").floatValue = x.sisBaslangic;
            e.FindPropertyRelative("sisBitis").floatValue = x.sisBitis;
            e.FindPropertyRelative("arkaPlan").colorValue = x.arkaPlan;
            e.FindPropertyRelative("pozlama").floatValue = x.pozlama;
            e.FindPropertyRelative("doygunluk").floatValue = x.doygunluk;
            e.FindPropertyRelative("renkFiltresi").colorValue = x.renkFiltresi;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        return a;
    }

    private static void B1AtmosferUygula(AtmosferAyari a, Light gunes)
    {
        gunes.color = a.gunesRengi;
        gunes.intensity = a.gunesSiddeti;
        gunes.shadowStrength = a.golgeGucu;
        gunes.transform.rotation = Quaternion.Euler(a.gunesAcisi.x, a.gunesAcisi.y, 0f);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = a.gok;
        RenderSettings.ambientEquatorColor = a.ufuk;
        RenderSettings.ambientGroundColor = a.zemin;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = a.sis;
        RenderSettings.fogStartDistance = a.sisBaslangic;
        RenderSettings.fogEndDistance = a.sisBitis;
    }

    // ================================================================== kameralar

    private static Camera B1Kameralar(B1 c, GameObject oyuncu)
    {
        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.03f, 0.022f, 0.02f);
        cam.nearClipPlane = 1f;
        camGo.AddComponent<AudioListener>();
        UniversalAdditionalCameraData camData = cam.GetUniversalAdditionalCameraData();
        camData.renderPostProcessing = true;
        camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        camData.requiresDepthTexture = true; // yumuşak parçacıklar: alev/duman duvarı ve zemini sert kesmez
        DerinlikDokusunuAc();
        IsometricCameraFollow follow = camGo.AddComponent<IsometricCameraFollow>();
        SetRef(follow, "target", oyuncu.transform);
        SetBool(follow, "useBounds", false);
        SetFloat(follow, "minZoom", 0.5f);
        SetFloat(follow, "maxZoom", 1.25f);
        Quaternion rot = Quaternion.Euler(40f, 45f, 0f);
        camGo.transform.SetPositionAndRotation(oyuncu.transform.position + Vector3.up - rot * Vector3.forward * 28f, rot);

        GameObject sinGo = new GameObject("Sinema Kamerasi");
        sinGo.tag = "MainCamera";
        Camera sin = sinGo.AddComponent<Camera>();
        sin.clearFlags = CameraClearFlags.SolidColor;
        sin.backgroundColor = cam.backgroundColor;
        sin.fieldOfView = 40f;
        sin.nearClipPlane = 0.1f;
        sin.farClipPlane = 220f;
        UniversalAdditionalCameraData sinData = sin.GetUniversalAdditionalCameraData();
        sinData.renderPostProcessing = true;
        sinData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        sinData.requiresDepthTexture = true;
        sin.enabled = false;
        return sin;
    }

    // URP varlığında Depth Texture: sahne görünümünde de yumuşak parçacıklar doğru görünsün
    private static void DerinlikDokusunuAc()
    {
        UniversalRenderPipelineAsset urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp != null && !urp.supportsCameraDepthTexture)
        {
            urp.supportsCameraDepthTexture = true;
            EditorUtility.SetDirty(urp);
        }
    }

    // ================================================================== sesler

    private static readonly Dictionary<string, float> EfektSesleri = new Dictionary<string, float>
    {
        { "masa_vurus", 0.8f }, { "testi_al", 0.6f }, { "para", 0.55f }, { "kahkaha", 0.7f }, { "savurma", 0.5f }, { "vurus", 0.8f },
        { "dusus", 0.7f }, { "adim", 0.35f }, { "kilic_cek", 0.7f }, { "kapi_vurus", 0.95f }, { "kapi_kirilma", 1f }, { "tirmanma", 0.6f },
        { "gurleme", 1f }, { "yukselis", 0.9f }, { "ates_patlama", 1f }, { "gorev", 0.45f }
    };

    private static void B1SesAyarlari()
    {
        foreach (string alt in new[] { "Efekt", "Ortam", "Muzik" })
        {
            string klasor = SesDir + "/" + alt;
            if (!AssetDatabase.IsValidFolder(klasor)) continue;
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { klasor }))
            {
                string yol = AssetDatabase.GUIDToAssetPath(guid);
                AudioImporter ai = AssetImporter.GetAtPath(yol) as AudioImporter;
                if (ai == null) continue;
                AudioImporterSampleSettings s = ai.defaultSampleSettings;
                if (alt == "Efekt")
                {
                    s.loadType = AudioClipLoadType.DecompressOnLoad;
                    s.compressionFormat = AudioCompressionFormat.ADPCM;
                }
                else
                {
                    s.loadType = AudioClipLoadType.Streaming;
                    s.compressionFormat = AudioCompressionFormat.Vorbis;
                    s.quality = 0.6f;
                }
                ai.defaultSampleSettings = s;
                ai.forceToMono = alt == "Efekt";
                ai.SaveAndReimport();
            }
        }
    }

    private static List<AudioClip> Klipler(string alt)
    {
        List<AudioClip> liste = new List<AudioClip>();
        string klasor = SesDir + "/" + alt;
        if (!AssetDatabase.IsValidFolder(klasor)) return liste;
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { klasor }))
        {
            AudioClip k = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid));
            if (k != null) liste.Add(k);
        }
        liste.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        return liste;
    }

    private static void B1SesObjesi()
    {
        GameObject go = new GameObject("_Ses");
        SesYoneticisi sy = go.AddComponent<SesYoneticisi>();
        SortedDictionary<string, List<AudioClip>> gruplar = new SortedDictionary<string, List<AudioClip>>();
        foreach (AudioClip k in Klipler("Efekt"))
        {
            string ad = Regex.Replace(k.name, "_\\d+$", "");
            if (!gruplar.TryGetValue(ad, out List<AudioClip> l)) gruplar[ad] = l = new List<AudioClip>();
            l.Add(k);
        }
        SerializedObject so = new SerializedObject(sy);
        SerializedProperty ef = so.FindProperty("efektler");
        ef.arraySize = gruplar.Count;
        int i = 0;
        foreach (KeyValuePair<string, List<AudioClip>> pair in gruplar)
        {
            SerializedProperty e = ef.GetArrayElementAtIndex(i++);
            e.FindPropertyRelative("ad").stringValue = pair.Key;
            SerializedProperty kl = e.FindPropertyRelative("klipler");
            kl.arraySize = pair.Value.Count;
            for (int j = 0; j < pair.Value.Count; j++) kl.GetArrayElementAtIndex(j).objectReferenceValue = pair.Value[j];
            e.FindPropertyRelative("ses").floatValue = EfektSesleri.TryGetValue(pair.Key, out float v) ? v : 0.7f;
            e.FindPropertyRelative("perdeOynama").floatValue = pair.Key == "gurleme" || pair.Key == "yukselis" ? 0.02f : 0.08f;
        }
        foreach (string alan in new[] { "ortamlar", "muzikler" })
        {
            List<AudioClip> l = Klipler(alan == "ortamlar" ? "Ortam" : "Muzik");
            SerializedProperty p = so.FindProperty(alan);
            p.arraySize = l.Count;
            for (int j = 0; j < l.Count; j++) p.GetArrayElementAtIndex(j).objectReferenceValue = l[j];
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        if (gruplar.Count == 0) Debug.LogWarning("KurulumAraci: Audio/Efekt klasöründe ses yok; bölüm sessiz oynar.");
    }
}
