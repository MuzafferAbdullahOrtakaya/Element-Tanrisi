// Dosya: Assets/_Project/Scripts/Dialogue/DialogueUI.cs
// Eklenecek obje: _Systems > SystemsCanvas > DialogueUI (her zaman aktif kalan boş obje)
// Görev: DialogueManager'ı dinler, paneli açar/kapatır, daktilo efektini TMP ile gösterir.
// Panel, konuşan adı ve metin alanları Inspector'dan bağlanır.
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameCore
{
    public class DialogueUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private GameObject speakerBox;
        [SerializeField] private TMP_Text speakerText;
        [SerializeField] private TMP_Text bodyText;
        [Tooltip("Satır bitince yanıp sönen ▼ işareti.")]
        [SerializeField] private GameObject continueIndicator;

        private DialogueManager manager;
        private int lastVisible = -1;
        private bool lastComplete;
        private bool bicimlendi;
        private TMP_Text continueText;

        private void Start()
        {
            Bicimle();
            manager = DialogueManager.Instance;
            if (manager != null)
            {
                manager.LineStarted += OnLineStarted;
                manager.DialogueEnded += OnDialogueEnded;
            }
            if (panel != null) panel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (manager != null)
            {
                manager.LineStarted -= OnLineStarted;
                manager.DialogueEnded -= OnDialogueEnded;
            }
        }

        private void OnLineStarted(DialogueData.Line line)
        {
            if (panel != null) panel.SetActive(true);

            bool hasSpeaker = !string.IsNullOrEmpty(line.speaker);
            if (speakerBox != null) speakerBox.SetActive(hasSpeaker);
            if (speakerText != null) speakerText.text = hasSpeaker ? line.speaker : string.Empty;

            if (bodyText != null)
            {
                bodyText.text = line.text;
                bodyText.maxVisibleCharacters = 0;
            }

            lastVisible = 0;
            lastComplete = false;
            if (continueIndicator != null) continueIndicator.SetActive(false);
        }

        /// <summary>
        /// Kutunun görünüşü: yanları eriyen koyu panel, üstte bronz süs çizgisi, isim için sağa doğru eriyen kızıl plaka,
        /// başlıkta Marcellus, metinde Crimson Text yazı tipi ve okunurluk için yumuşak gölge.
        /// </summary>
        private void Bicimle()
        {
            if (bicimlendi) return;
            bicimlendi = true;
            TMP_FontAsset baslik = YaziTipleri.Baslik;
            TMP_FontAsset govde = YaziTipleri.Govde;

            if (panel != null)
            {
                Image img = panel.GetComponent<Image>();
                if (img != null)
                {
                    img.sprite = ArayuzSusu.Panel();
                    img.type = Image.Type.Simple;
                    img.color = new Color(0.045f, 0.035f, 0.03f, 0.93f);
                }
                RectTransform pr = panel.GetComponent<RectTransform>();
                if (pr != null)
                {
                    pr.anchorMin = new Vector2(0.16f, 0.03f);
                    pr.anchorMax = new Vector2(0.84f, 0.225f);
                    pr.offsetMin = Vector2.zero;
                    pr.offsetMax = Vector2.zero;
                }
                if (panel.transform.Find("SusCizgi") == null)
                {
                    GameObject cg = new GameObject("SusCizgi", typeof(RectTransform));
                    cg.transform.SetParent(panel.transform, false);
                    Image ci = cg.AddComponent<Image>();
                    ci.sprite = ArayuzSusu.Cizgi();
                    ci.color = new Color(0.86f, 0.64f, 0.33f, 0.9f);
                    ci.raycastTarget = false;
                    RectTransform cr = (RectTransform)cg.transform;
                    cr.anchorMin = new Vector2(0.04f, 1f);
                    cr.anchorMax = new Vector2(0.96f, 1f);
                    cr.pivot = new Vector2(0.5f, 0.5f);
                    cr.sizeDelta = new Vector2(0f, 2f);
                    cr.anchoredPosition = Vector2.zero;
                }
            }

            if (speakerBox != null)
            {
                Image sb = speakerBox.GetComponent<Image>();
                if (sb != null)
                {
                    sb.sprite = ArayuzSusu.Plaka();
                    sb.type = Image.Type.Simple;
                    sb.color = new Color(0.5f, 0.12f, 0.06f, 0.95f);
                }
                RectTransform sr = speakerBox.GetComponent<RectTransform>();
                if (sr != null)
                {
                    sr.anchorMin = sr.anchorMax = new Vector2(0f, 1f);
                    sr.pivot = new Vector2(0f, 0f);
                    sr.anchoredPosition = new Vector2(30f, 6f);
                    sr.sizeDelta = new Vector2(420f, 46f);
                }
            }
            if (speakerText != null)
            {
                YaziTipleri.Ata(speakerText, baslik);
                speakerText.fontSize = 27f;
                speakerText.characterSpacing = 3f;
                speakerText.alignment = TextAlignmentOptions.MidlineLeft;
                speakerText.margin = new Vector4(18f, 0f, 0f, 0f);
                speakerText.color = new Color(1f, 0.88f, 0.66f);
                YaziTipleri.Golge(speakerText, 0.7f, 0.5f, 0.5f);
            }
            if (bodyText != null)
            {
                YaziTipleri.Ata(bodyText, govde);
                bodyText.fontSize = 35f;
                bodyText.lineSpacing = 2f;
                bodyText.color = new Color(0.96f, 0.93f, 0.87f);
                RectTransform br = bodyText.rectTransform;
                if (br != null)
                {
                    br.offsetMin = new Vector2(48f, 22f);
                    br.offsetMax = new Vector2(-64f, -30f);
                }
                YaziTipleri.Golge(bodyText, 0.75f, 0.55f, 0.5f);
            }
            if (continueIndicator != null)
            {
                continueText = continueIndicator.GetComponent<TMP_Text>();
                if (continueText != null)
                {
                    YaziTipleri.Ata(continueText, govde);
                    continueText.text = "\u00BB";
                    continueText.fontSize = 44f;
                    continueText.color = new Color(0.92f, 0.7f, 0.38f);
                }
            }
        }

        private void OnDialogueEnded()
        {
            if (panel != null) panel.SetActive(false);
        }

        private void Update()
        {
            if (manager == null || !manager.IsActive) return;

            int visible = manager.VisibleCharacters;
            if (visible != lastVisible && bodyText != null)
            {
                bodyText.maxVisibleCharacters = visible;
                lastVisible = visible;
            }

            bool complete = manager.IsLineComplete;
            if (complete != lastComplete)
            {
                lastComplete = complete;
                if (bodyText != null && complete) bodyText.maxVisibleCharacters = int.MaxValue;
                if (continueIndicator != null) continueIndicator.SetActive(complete);
            }
            if (complete && continueText != null)
            {
                Color c = continueText.color;
                c.a = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 5f);
                continueText.color = c;
            }
        }
    }
}
