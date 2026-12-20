// Dosya: Assets/_Project/Scripts/Story/KalabalikYolu.cs
// Obje: Kalabalıktaki her yürüyen karakter (kurulum aracı ekler, yol noktalarını doldurur).
// Karakteri verilen noktalar arasında dolaştırır (pazar halkı, kova taşıyanlar). Bölüm yöneticisi Baslat() çağırır;
// "kendiligindenBasla" açıksa obje açıldığında kendisi başlar.
using UnityEngine;

namespace GameCore
{
    [RequireComponent(typeof(NpcYurutucu))]
    public class KalabalikYolu : MonoBehaviour
    {
        [SerializeField] private Vector3[] noktalar = new Vector3[0];
        [SerializeField] private bool kos;
        [SerializeField] private InsanPoz poz = InsanPoz.Yok;
        [SerializeField] private float baslangicGecikmesi;
        [SerializeField] private bool kendiligindenBasla = true;

        private NpcYurutucu yurutucu;
        private InsanAnimator animator;

        private void Awake()
        {
            yurutucu = GetComponent<NpcYurutucu>();
            animator = GetComponent<InsanAnimator>();
        }

        private void OnEnable()
        {
            if (kendiligindenBasla) Baslat();
        }

        public void Baslat()
        {
            if (yurutucu == null) yurutucu = GetComponent<NpcYurutucu>();
            if (animator == null) animator = GetComponent<InsanAnimator>();
            if (animator != null)
            {
                animator.Dirilt();
                animator.SetPoz(poz);
            }
            if (noktalar == null || noktalar.Length == 0) return;
            yurutucu.Dolas(noktalar, kos, true, baslangicGecikmesi);
        }
    }
}
