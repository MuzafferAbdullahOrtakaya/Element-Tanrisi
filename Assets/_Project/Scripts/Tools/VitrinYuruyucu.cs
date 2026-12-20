// Dosya: Assets/_Project/Scripts/Tools/VitrinYuruyucu.cs
// Eklenecek obje: Karakter vitrini sahnesindeki (Oyun > Karakter Vitrini Testi) karakterler. Oyunda kullanılmaz.
// Görev: Karakteri bir çember üzerinde yürütür/koşturur ya da yerinde bir hikaye pozunda tutar.
using UnityEngine;

namespace GameCore
{
    public class VitrinYuruyucu : MonoBehaviour
    {
        [SerializeField] private float radius = 1.2f;
        [SerializeField] private float speed;
        [SerializeField] private InsanPoz poz = InsanPoz.Yok;
        [SerializeField] private bool dovus;

        private Vector3 center;
        private float angle;
        private InsanAnimator anim;

        public void Ayarla(float r, float v, InsanPoz p, bool d)
        {
            radius = r;
            speed = v;
            poz = p;
            dovus = d;
        }

        private void Start()
        {
            anim = GetComponent<InsanAnimator>();
            center = transform.position - new Vector3(radius, 0f, 0f);
            if (anim != null) anim.SetPoz(poz);
        }

        private void Update()
        {
            if (anim != null && dovus) anim.DovusModu(1f);
            if (speed <= 0f) return;
            angle += speed / Mathf.Max(radius, 0.1f) * Time.deltaTime;
            Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, -Mathf.Sin(angle)) * radius;
            Vector3 pos = center + offset;
            Vector3 tangent = new Vector3(-Mathf.Sin(angle), 0f, -Mathf.Cos(angle));
            transform.SetPositionAndRotation(pos, Quaternion.LookRotation(tangent, Vector3.up));
        }
    }
}
