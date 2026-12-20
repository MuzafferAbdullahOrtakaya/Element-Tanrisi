// Dosya: Assets/_Project/Scripts/Visuals/HareketTozu.cs
// Obje: Player (kurulum aracı ekler ve "Toz Malzemesi"ni bağlar). InsanAnimator ve PlayerMotor ile çalışır.
// Görev: Koşarken her adımda, zıplarken, yere inerken ve kaçınırken ayak altından toz kaldırır;
// iniş ve zıplamada ses çalar. Tek bir ParticleSystem kullanır (Emit), kare başı bellek ayırmaz.
using UnityEngine;

namespace GameCore
{
    [DisallowMultipleComponent]
    public class HareketTozu : MonoBehaviour
    {
        [Tooltip("Yumuşak, saydam (alpha blend) parçacık malzemesi. Boşsa toz çıkmaz, sesler yine çalar.")]
        [SerializeField] private Material tozMalzemesi;
        [SerializeField] private Color tozRengi = new Color(0.62f, 0.55f, 0.46f, 0.55f);
        [Tooltip("Bu hızın (m/sn) üstünde her adımda toz kalkar.")]
        [SerializeField] private float adimTozuHizi = 4.2f;

        private ParticleSystem ps;
        private PlayerMotor motor;
        private InsanAnimator anim;

        private void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            anim = GetComponent<InsanAnimator>();
            if (tozMalzemesi != null) ps = Olustur();
        }

        private void OnEnable()
        {
            if (motor != null)
            {
                motor.Jumped += OnJumped;
                motor.Landed += OnLanded;
                motor.Dodged += OnDodged;
            }
            if (anim != null) anim.Adim += OnAdim;
        }

        private void OnDisable()
        {
            if (motor != null)
            {
                motor.Jumped -= OnJumped;
                motor.Landed -= OnLanded;
                motor.Dodged -= OnDodged;
            }
            if (anim != null) anim.Adim -= OnAdim;
        }

        private void OnAdim(int ayak)
        {
            if (anim == null || anim.Speed < adimTozuHizi) return;
            Vector3 yan = transform.right * (ayak == 0 ? -0.12f : 0.12f);
            Puf(transform.position + yan - transform.forward * 0.1f, 2, 0.35f, 0.6f);
        }

        private void OnJumped()
        {
            Puf(transform.position, 6, 0.45f, 1.1f);
            Ses("adim", 1.1f);
        }

        private void OnLanded(float carpma)
        {
            float g = Mathf.Clamp01(carpma / 9f);
            Puf(transform.position, Mathf.RoundToInt(Mathf.Lerp(5f, 16f, g)), Mathf.Lerp(0.5f, 0.85f, g), Mathf.Lerp(1.2f, 2.6f, g));
            Ses("adim", Mathf.Lerp(1.2f, 2.2f, g));
            if (g > 0.55f)
            {
                IsometricCameraFollow cam = Camera.main != null ? Camera.main.GetComponent<IsometricCameraFollow>() : null;
                if (cam != null) cam.AddShake(0.15f * g);
            }
        }

        private void OnDodged()
        {
            Puf(transform.position, 7, 0.5f, 1.4f);
        }

        private void Ses(string ad, float carpan)
        {
            SesYoneticisi s = SesYoneticisi.Instance;
            if (s != null) s.Cal(ad, transform.position, carpan);
        }

        /// <summary>Ayak hizasında, yere yayılan bir toz halkası.</summary>
        private void Puf(Vector3 konum, int adet, float boyut, float yayilma)
        {
            if (ps == null) return;
            ParticleSystem.EmitParams e = new ParticleSystem.EmitParams();
            for (int i = 0; i < adet; i++)
            {
                float a = Random.value * Mathf.PI * 2f;
                Vector3 yon = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                e.position = konum + yon * 0.12f + Vector3.up * 0.06f;
                e.velocity = yon * yayilma * Random.Range(0.6f, 1f) + Vector3.up * Random.Range(0.15f, 0.45f);
                e.startSize = boyut * Random.Range(0.7f, 1.2f);
                e.startLifetime = Random.Range(0.45f, 0.8f);
                e.rotation = Random.Range(0f, 360f);
                e.startColor = tozRengi;
                ps.Emit(e, 1);
            }
        }

        private ParticleSystem Olustur()
        {
            GameObject go = new GameObject("HareketTozu_PS");
            // Dünya uzayında kalsın: oyuncu ilerlerken toz geride kalır.
            go.transform.SetParent(null, false);
            go.hideFlags = HideFlags.DontSave;
            ParticleSystem p = go.AddComponent<ParticleSystem>();
            p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule m = p.main;
            m.loop = false;
            m.playOnAwake = false;
            m.maxParticles = 120;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.gravityModifier = -0.02f;

            ParticleSystem.EmissionModule em = p.emission;
            em.enabled = false;
            ParticleSystem.ShapeModule sh = p.shape;
            sh.enabled = false;

            ParticleSystem.LimitVelocityOverLifetimeModule lim = p.limitVelocityOverLifetime;
            lim.enabled = true;
            lim.limit = 0f;
            lim.dampen = 0.08f;

            ParticleSystem.SizeOverLifetimeModule size = p.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 1.6f)));

            ParticleSystem.ColorOverLifetimeModule col = p.colorOverLifetime;
            col.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            ParticleSystem.RotationOverLifetimeModule rot = p.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);

            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = tozMalzemesi;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortingFudge = 2f;
            return p;
        }

        private void OnDestroy()
        {
            if (ps != null) Destroy(ps.gameObject);
        }
    }
}
