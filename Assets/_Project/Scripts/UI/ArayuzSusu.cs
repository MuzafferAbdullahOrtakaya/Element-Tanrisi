// Dosya: Assets/_Project/Scripts/UI/ArayuzSusu.cs
// Objeye eklenmez (statik yardımcı). Diyalog kutusu ve anlatım kartı için yumuşak kenarlı süs görselleri üretir
// (dokusuz düz kutu yerine kenarları eriyen bant, uçları solan bronz çizgi, isim plakası). Hepsi kodla üretilir.
using System;
using UnityEngine;

namespace GameCore
{
    public static class ArayuzSusu
    {
        private static Sprite bant, cizgi, panel, plaka;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Sifirla()
        {
            bant = null;
            cizgi = null;
            panel = null;
            plaka = null;
        }

        /// <summary>Dört kenarı yumuşakça eriyen bant (anlatım kartının arka planı).</summary>
        public static Sprite Bant()
        {
            if (bant == null) bant = Yap("UI_Bant", 256, 64, (u, v) => Yumusak(u, 0.24f) * Yumusak(v, 0.32f));
            return bant;
        }

        /// <summary>Ortası dolu, iki ucu solan ince çizgi (süs çizgisi).</summary>
        public static Sprite Cizgi()
        {
            if (cizgi == null) cizgi = Yap("UI_Cizgi", 256, 4, (u, v) => Yumusak(u, 0.42f));
            return cizgi;
        }

        /// <summary>Diyalog paneli: altta koyu, üste doğru biraz açılan, yan uçları eriyen panel.</summary>
        public static Sprite Panel()
        {
            if (panel == null) panel = Yap("UI_Panel", 256, 64, (u, v) => Yumusak(u, 0.06f) * Mathf.Lerp(1f, 0.8f, v) * Yumusak(v, 0.04f, true));
            return panel;
        }

        /// <summary>İsim plakası: solu dolu, sağa doğru eriyen şerit.</summary>
        public static Sprite Plaka()
        {
            if (plaka == null)
            {
                plaka = Yap("UI_Plaka", 256, 32, (u, v) =>
                {
                    float sag = u < 0.5f ? 1f : 1f - Mathf.SmoothStep(0f, 1f, (u - 0.5f) / 0.5f);
                    float sol = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.03f));
                    return sag * sol * Yumusak(v, 0.12f);
                });
            }
            return plaka;
        }

        private static float Yumusak(float t, float kenar, bool sadeceUst = false)
        {
            float d = sadeceUst ? 1f - t : Mathf.Min(t, 1f - t);
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(d / Mathf.Max(0.0001f, kenar)));
        }

        private static Sprite Yap(string ad, int w, int h, Func<float, float, float> alfa)
        {
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.name = ad;
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            Color32[] px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (y + 0.5f) / h;
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w;
                    float a = Mathf.Clamp01(alfa(u, v));
                    px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            t.SetPixels32(px);
            t.Apply(false, true);
            Sprite s = Sprite.Create(t, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f);
            s.name = ad;
            return s;
        }
    }
}
