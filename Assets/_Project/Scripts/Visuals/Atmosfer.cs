// Dosya: Assets/_Project/Scripts/Visuals/Atmosfer.cs
// Obje: Bölüm sahnesindeki "_Atmosfer" objesi (kurulum aracı ekler ve ayarları doldurur).
// Gün ışığı / gece / yangın gibi ışık ayarları arasında yumuşak geçiş yapar:
// güneş (ay) ışığı, ortam ışığı, sis, kamera arka planı ve post-processing pozlaması.
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GameCore
{
    [Serializable]
    public class AtmosferAyari
    {
        public string ad = "Gece";
        public Color gunesRengi = new Color(0.6f, 0.7f, 1f);
        public float gunesSiddeti = 0.5f;
        [Tooltip("x: yükseklik açısı, y: yön açısı (derece)")]
        public Vector2 gunesAcisi = new Vector2(50f, 200f);
        public float golgeGucu = 0.8f;
        public Color gok = new Color(0.12f, 0.14f, 0.22f);
        public Color ufuk = new Color(0.08f, 0.08f, 0.12f);
        public Color zemin = new Color(0.04f, 0.04f, 0.05f);
        public Color sis = new Color(0.06f, 0.06f, 0.1f);
        public float sisBaslangic = 25f;
        public float sisBitis = 70f;
        public Color arkaPlan = new Color(0.02f, 0.02f, 0.04f);
        public float pozlama = 0.6f;
        public float doygunluk = -15f;
        public Color renkFiltresi = new Color(1f, 0.96f, 0.92f);
    }

    public class Atmosfer : MonoBehaviour
    {
        [SerializeField] private Light gunes;
        [SerializeField] private Volume volume;
        [SerializeField] private AtmosferAyari[] ayarlar = new AtmosferAyari[0];

        private ColorAdjustments renk;
        private Coroutine gecis;
        private AtmosferAyari simdiki;

        public string Simdiki => simdiki != null ? simdiki.ad : "";

        private void Awake()
        {
            if (volume != null && volume.profile != null) volume.profile.TryGet(out renk);
        }

        public void Uygula(string ad, float sure = 0f)
        {
            AtmosferAyari hedef = Bul(ad);
            if (hedef == null)
            {
                Debug.LogWarning("Atmosfer: ayar yok: " + ad);
                return;
            }
            if (gecis != null) StopCoroutine(gecis);
            if (sure <= 0f || !isActiveAndEnabled)
            {
                Ayarla(Anlik(), hedef, 1f);
                simdiki = hedef;
                return;
            }
            gecis = StartCoroutine(Gecis(hedef, sure));
        }

        private AtmosferAyari Bul(string ad)
        {
            foreach (AtmosferAyari a in ayarlar)
            {
                if (a != null && a.ad == ad) return a;
            }
            return null;
        }

        private IEnumerator Gecis(AtmosferAyari hedef, float sure)
        {
            AtmosferAyari bas = Anlik();
            float t = 0f;
            while (t < sure)
            {
                t += Time.deltaTime;
                Ayarla(bas, hedef, Mathf.SmoothStep(0f, 1f, t / sure));
                yield return null;
            }
            Ayarla(bas, hedef, 1f);
            simdiki = hedef;
            gecis = null;
        }

        /// <summary>Sahnenin şu anki değerlerini bir ayar olarak okur.</summary>
        private AtmosferAyari Anlik()
        {
            AtmosferAyari a = new AtmosferAyari { ad = "_anlik" };
            if (gunes != null)
            {
                a.gunesRengi = gunes.color;
                a.gunesSiddeti = gunes.intensity;
                Vector3 e = gunes.transform.eulerAngles;
                a.gunesAcisi = new Vector2(e.x, e.y);
                a.golgeGucu = gunes.shadowStrength;
            }
            a.gok = RenderSettings.ambientSkyColor;
            a.ufuk = RenderSettings.ambientEquatorColor;
            a.zemin = RenderSettings.ambientGroundColor;
            a.sis = RenderSettings.fogColor;
            a.sisBaslangic = RenderSettings.fogStartDistance;
            a.sisBitis = RenderSettings.fogEndDistance;
            Camera cam = Camera.main;
            a.arkaPlan = cam != null ? cam.backgroundColor : Color.black;
            if (renk != null)
            {
                a.pozlama = renk.postExposure.value;
                a.doygunluk = renk.saturation.value;
                a.renkFiltresi = renk.colorFilter.value;
            }
            return a;
        }

        private void Ayarla(AtmosferAyari a, AtmosferAyari b, float t)
        {
            if (gunes != null)
            {
                gunes.color = Color.Lerp(a.gunesRengi, b.gunesRengi, t);
                gunes.intensity = Mathf.Lerp(a.gunesSiddeti, b.gunesSiddeti, t);
                gunes.shadowStrength = Mathf.Lerp(a.golgeGucu, b.golgeGucu, t);
                Quaternion qa = Quaternion.Euler(a.gunesAcisi.x, a.gunesAcisi.y, 0f);
                Quaternion qb = Quaternion.Euler(b.gunesAcisi.x, b.gunesAcisi.y, 0f);
                gunes.transform.rotation = Quaternion.Slerp(qa, qb, t);
                gunes.enabled = gunes.intensity > 0.01f;
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(a.gok, b.gok, t);
            RenderSettings.ambientEquatorColor = Color.Lerp(a.ufuk, b.ufuk, t);
            RenderSettings.ambientGroundColor = Color.Lerp(a.zemin, b.zemin, t);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Color.Lerp(a.sis, b.sis, t);
            RenderSettings.fogStartDistance = Mathf.Lerp(a.sisBaslangic, b.sisBaslangic, t);
            RenderSettings.fogEndDistance = Mathf.Lerp(a.sisBitis, b.sisBitis, t);
            Color arka = Color.Lerp(a.arkaPlan, b.arkaPlan, t);
            foreach (Camera cam in Camera.allCameras)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = arka;
            }
            if (renk != null)
            {
                renk.postExposure.Override(Mathf.Lerp(a.pozlama, b.pozlama, t));
                renk.saturation.Override(Mathf.Lerp(a.doygunluk, b.doygunluk, t));
                renk.colorFilter.Override(Color.Lerp(a.renkFiltresi, b.renkFiltresi, t));
            }
        }
    }
}
