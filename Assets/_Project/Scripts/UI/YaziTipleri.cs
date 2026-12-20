// Dosya: Assets/_Project/Scripts/UI/YaziTipleri.cs
// Objeye eklenmez (statik yardımcı). Arayüz kodları yazı tiplerini buradan alır.
// Yazı tipleri: Marcellus (başlık, isim) ve Crimson Text (metin, anlatım). İkisi de SIL Open Font License 1.1 ile
// ücretsiz ve oyuna gömülebilir; lisans metinleri Resources/Fontlar/LISANS_*.txt içinde. Kaynak: github.com/google/fonts
// TTF dosyaları Resources/Fontlar içinde durur; çalışma anında TextMeshPro'nun dinamik yazı tipine çevrilir.
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace GameCore
{
    public static class YaziTipleri
    {
        private static TMP_FontAsset baslik, govde, italik, kalin;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Sifirla()
        {
            baslik = null;
            govde = null;
            italik = null;
            kalin = null;
        }

        /// <summary>Roma yazıtı havasında başlık yazı tipi (Marcellus).</summary>
        public static TMP_FontAsset Baslik => Yukle(ref baslik, "Fontlar/Marcellus-Regular");
        /// <summary>Okunaklı kitap yazı tipi (Crimson Text).</summary>
        public static TMP_FontAsset Govde => Yukle(ref govde, "Fontlar/CrimsonText-Regular");
        /// <summary>Anlatım için italik (Crimson Text Italic).</summary>
        public static TMP_FontAsset Italik => Yukle(ref italik, "Fontlar/CrimsonText-Italic");
        /// <summary>Vurgu için yarı kalın (Crimson Text SemiBold).</summary>
        public static TMP_FontAsset Kalin => Yukle(ref kalin, "Fontlar/CrimsonText-SemiBold");

        private static TMP_FontAsset Yukle(ref TMP_FontAsset alan, string yol)
        {
            if (alan != null) return alan;
            Font kaynak = Resources.Load<Font>(yol);
            if (kaynak == null)
            {
                Debug.LogWarning("[YaziTipleri] Yazı tipi bulunamadı: Resources/" + yol);
                return null;
            }
            TMP_FontAsset fa = TMP_FontAsset.CreateFontAsset(kaynak);
            if (fa == null) return null;
            fa.name = kaynak.name + " (TMP)";
            TMP_FontAsset varsayilan = TMP_Settings.defaultFontAsset;
            if (varsayilan != null)
            {
                if (fa.fallbackFontAssetTable == null) fa.fallbackFontAssetTable = new List<TMP_FontAsset>();
                fa.fallbackFontAssetTable.Add(varsayilan);
            }
            alan = fa;
            return fa;
        }

        /// <summary>Yazı tipini atar (null ise dokunmaz).</summary>
        public static void Ata(TMP_Text yazi, TMP_FontAsset fa)
        {
            if (yazi != null && fa != null) yazi.font = fa;
        }

        /// <summary>
        /// Bir arayüz ağacındaki tüm TextMeshPro yazılarına oyunun yazı tiplerini verir:
        /// büyük başlıklar ve buton yazıları Marcellus, diğerleri Crimson Text.
        /// </summary>
        public static void Agaca(Transform kok)
        {
            if (kok == null) return;
            TMP_FontAsset b = Baslik;
            TMP_FontAsset g = Govde;
            foreach (TMP_Text t in kok.GetComponentsInChildren<TMP_Text>(true))
            {
                bool baslikMi = t.fontSize >= 48f || t.GetComponentInParent<UnityEngine.UI.Button>() != null;
                Ata(t, baslikMi ? b : g);
                if (baslikMi && (t.fontStyle & FontStyles.Bold) != 0) t.fontStyle &= ~FontStyles.Bold;
            }
        }

        /// <summary>Yazının altına yumuşak gölge koyar; açık renkli sahnelerde okunurluğu artırır. Yazı tipi atandıktan sonra çağır.</summary>
        public static void Golge(TMP_Text yazi, float alfa = 0.85f, float yumusaklik = 0.6f, float kayma = 0.7f)
        {
            if (yazi == null) return;
            Material m = yazi.fontMaterial;
            if (m == null) return;
            m.EnableKeyword("UNDERLAY_ON");
            m.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, alfa));
            m.SetFloat("_UnderlayOffsetX", kayma * 0.4f);
            m.SetFloat("_UnderlayOffsetY", -kayma);
            m.SetFloat("_UnderlayDilate", 0.15f);
            m.SetFloat("_UnderlaySoftness", yumusaklik);
            yazi.UpdateMeshPadding();
        }
    }
}
