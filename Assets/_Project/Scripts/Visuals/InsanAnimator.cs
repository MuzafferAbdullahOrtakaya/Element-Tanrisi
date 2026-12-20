// Dosya: Assets/_Project/Scripts/Visuals/InsanAnimator.cs
// Eklenecek obje: Blender/insanlar.py ile üretilmiş iskeletli bir insan modelini taşıyan karakterin kök objesi
// (model "Gorsel" çocuğunun altında durur). Animator bileşeni gerekmez.
// Görev: Kemikleri koddan canlandırır: bekleme (nefes, ağırlık aktarma), yürüme, koşma, dövüş duruşu,
// yumruk ve kılıç saldırıları, darbe alma, yere yığılma, ölüm ve hikaye pozları (taşıma, diz çökme,
// gökyüzüne bakma, konuşma, kova/testi taşıma, uyuma, oturma...). Adımları olayla bildirir (ses için).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameCore
{
    public enum InsanPoz
    {
        Yok,
        Konusma,
        YukariBak,
        Uzanan,
        Tasiyan,
        Tasinan,
        DizCokmus,
        KucaktaYatan,
        Yerde,
        Olu,
        KovaTasiyan,
        TestiTasiyan,
        Uyuyan,
        Isaret,
        Uzgun,
        Korkmus,
        Oturan,
        Bagiran,
        Yatan,
    }

    public enum InsanHareketi { Omuzlama, Tekme, Tirmanma, Kalkis, Itme }

    [DisallowMultipleComponent]
    public class InsanAnimator : MonoBehaviour
    {
        [Tooltip("Boşsa 'Gorsel' altındaki ilk model kullanılır.")]
        [SerializeField] private Transform modelRoot;
        [SerializeField] private float walkSpeed = 2.0f;
        [SerializeField] private float runSpeed = 5.5f;
        [SerializeField] private float poseSharpness = 13f;
        [Tooltip("Kadın yürüyüşü: kalça salınımı fazla, kol salınımı az.")]
        [SerializeField] private bool kadin;
        [Tooltip("Elinde kılıç varsa saldırılar kılıç savurma olur.")]
        [SerializeField] private bool silahli;
        [Tooltip("Sağ ele bağlanacak kılıç (isteğe bağlı).")]
        [SerializeField] private Transform kilic;
        [SerializeField] private TrailRenderer kilicIzi;
        [Tooltip("Sağ elde asılı taşınan eşya (kova vb.), dik durur.")]
        [SerializeField] private Transform asiliEsya;
        [Tooltip("Sol omuzda taşınan eşya (testi).")]
        [SerializeField] private Transform omuzEsyasi;

        public event Action<int> Adim;

        public InsanPoz Poz => poz;
        public float Speed => speed;
        public bool Silahli => silahli;
        public Transform ModelRoot => modelRoot;

        private sealed class Bone
        {
            public Transform t;
            public Quaternion restLocal;
            public Quaternion parentRestS;
            public Vector3 axisLocal;
            public Vector3 restDirS;
            public Quaternion prev;
        }

        private enum Act { None, Swing, WindUp, Strike, Dodge, Cast, Story }

        private readonly List<Bone> bones = new List<Bone>();
        private readonly Dictionary<string, Bone> byName = new Dictionary<string, Bone>();
        private Bone pelvis, spine1, spine2, spine3, neck, head;
        private Bone clavL, clavR, upL, upR, lowL, lowR, handL, handR;
        private Bone thighL, thighR, calfL, calfR, footL, footR;
        private readonly List<Bone> fingersL = new List<Bone>();
        private readonly List<Bone> fingersR = new List<Bone>();
        private Vector3 curlAxisL, curlAxisR;
        private float curlSignL = 1f, curlSignR = 1f;

        private Transform space;
        private Vector3 restModelPos;
        private Quaternion restModelRot;
        private Vector3 pelvisRestM;
        private Vector3 smoothPelvisOffset;
        private Vector3 smoothBodyOffset;
        private Quaternion smoothBodyRot = Quaternion.identity;
        private bool bound;

        private PlayerMeleeAttack melee;
        private PlayerMotor motor;
        private PlayerElementPowers powers;
        private SimpleEnemy enemy;
        private Health health;

        private Vector3 lastPosition;
        private float speed;
        private float phase;
        private float clock;
        private float seed;
        private float combatTimer;

        private InsanPoz poz = InsanPoz.Yok;
        private float pozTime;
        private Act act;
        private float actTime;
        private float actDuration;
        private int swingIndex;
        private InsanHareketi story;
        private float hitTimer;
        private float hitSide;
        private bool dead;
        private Transform lookTarget;
        private Vector3? lookPoint;
        private float lastStepPhase;
        private float air;          // 0 yerde, 1 tam havada (yumuşatılmış)
        private float landTimer;    // iniş çömelmesi
        private float landPower;

        // ------------------------------------------------------------ dış arayüz

        /// <summary>Hata ayıklama: pozun ve gövde dönüşünün o anki durumu.</summary>
        public string DurumMetni()
        {
            return $"poz={poz} act={act} dead={dead} bound={bound} enabled={enabled} pozTime={pozTime:0.00} smoothBody={smoothBodyRot.eulerAngles} " +
                   $"modelRootLocal={(modelRoot != null ? modelRoot.localEulerAngles.ToString() : "-")} modelRootName={(modelRoot != null ? modelRoot.name : "-")} " +
                   $"space={(space != null ? space.name + space.eulerAngles : "-")} root={transform.eulerAngles} parent={(transform.parent != null ? transform.parent.name : "-")} " +
                   $"modelUp={(modelRoot != null ? modelRoot.up.ToString() : "-")}";
        }

        public void SetPoz(InsanPoz yeni)
        {
            if (poz == yeni) return;
            poz = yeni;
            pozTime = 0f;
        }

        public void Hareket(InsanHareketi h, float sure)
        {
            act = Act.Story;
            story = h;
            actTime = 0f;
            actDuration = Mathf.Max(0.1f, sure);
        }

        public void Bak(Transform hedef)
        {
            lookTarget = hedef;
            lookPoint = null;
        }

        public void BakNoktaya(Vector3? nokta)
        {
            lookPoint = nokta;
            lookTarget = null;
        }

        public void SetSilahli(bool on)
        {
            silahli = on;
            if (kilic != null) kilic.gameObject.SetActive(on);
        }

        public void SetAsiliEsya(Transform esya)
        {
            asiliEsya = esya;
        }

        public void SetOmuzEsyasi(Transform esya)
        {
            omuzEsyasi = esya;
            if (esya != null && spine3 != null) esya.SetParent(spine3.t, true);
        }

        /// <summary>Kemiği adla bulur (eşya bağlamak için).</summary>
        /// <summary>
        /// Gövde verilen dönüşle (ör. yatırılmış) dururken kalça kemiğinin karakter köküne göre yeri.
        /// Kucakta taşıma gibi sahnelerde karakteri kalçasından yerleştirmek için.
        /// </summary>
        public Vector3 KalcaYerel(Quaternion govde, Vector3 govdeKaydirma)
        {
            Bind();
            if (!bound || modelRoot == null || space == null) return new Vector3(0f, 0.9f, 0f);
            Vector3 m = restModelPos + govdeKaydirma + govde * restModelRot * Vector3.Scale(modelRoot.localScale, pelvisRestM);
            return transform.InverseTransformPoint(space.TransformPoint(m));
        }

        public Transform Kemik(string ad)
        {
            if (!bound) Bind();
            return byName.TryGetValue(ad, out Bone b) ? b.t : null;
        }

        /// <summary>Belirtilen süre boyunca dövüş duruşunda kalır (yumruklar yukarıda).</summary>
        public void DovusModu(float sure)
        {
            combatTimer = Mathf.Max(combatTimer, sure);
        }

        /// <summary>Ara sahne/test için vuruş hareketi (silahsızsa yumruk, silahlıysa kılıç). i: 0-2 kombinasyon sırası.</summary>
        public void Vurus(int i, float sure = 0.36f)
        {
            StartAct(Act.Swing, sure);
            swingIndex = Mathf.Clamp(i, 0, 2);
            combatTimer = 3f;
        }

        public bool OluMu => dead;

        public void Dirilt()
        {
            dead = false;
            act = Act.None;
            hitTimer = 0f;
        }

        // ------------------------------------------------------------ yaşam döngüsü

        private void Awake()
        {
            melee = GetComponent<PlayerMeleeAttack>();
            motor = GetComponent<PlayerMotor>();
            powers = GetComponent<PlayerElementPowers>();
            enemy = GetComponent<SimpleEnemy>();
            health = GetComponent<Health>();
            seed = UnityEngine.Random.value * 100f;
            Bind();
        }

        private void OnEnable()
        {
            if (melee != null) melee.Swung += OnSwung;
            if (motor != null)
            {
                motor.Dodged += OnDodged;
                motor.Landed += OnLanded;
            }
            if (powers != null) powers.Used += OnCast;
            if (enemy != null)
            {
                enemy.WindUpStarted += OnWindUp;
                enemy.Struck += OnStruck;
            }
            if (health != null)
            {
                health.Damaged += OnDamaged;
                health.Died += OnDied;
            }
        }

        private void OnDisable()
        {
            if (melee != null) melee.Swung -= OnSwung;
            if (motor != null)
            {
                motor.Dodged -= OnDodged;
                motor.Landed -= OnLanded;
            }
            if (powers != null) powers.Used -= OnCast;
            if (enemy != null)
            {
                enemy.WindUpStarted -= OnWindUp;
                enemy.Struck -= OnStruck;
            }
            if (health != null)
            {
                health.Damaged -= OnDamaged;
                health.Died -= OnDied;
            }
        }

        private void OnSwung(int index, float duration) { StartAct(Act.Swing, duration); swingIndex = index; combatTimer = 3f; }
        private void OnDodged() { StartAct(Act.Dodge, 0.35f); }
        private void OnLanded(float impact)
        {
            landPower = Mathf.Clamp01(impact / 9f);
            landTimer = Mathf.Lerp(0.16f, 0.34f, landPower);
        }
        private void OnCast(ElementType e) { StartAct(Act.Cast, 0.5f); }
        private void OnWindUp(float duration) { StartAct(Act.WindUp, Mathf.Max(0.05f, duration)); combatTimer = 3f; }
        private void OnStruck() { StartAct(Act.Strike, 0.42f); }

        private void OnDamaged(DamageInfo info)
        {
            hitTimer = 0.38f;
            combatTimer = 3f;
            Vector3 local = transform.InverseTransformPoint(info.sourcePosition);
            hitSide = local.x >= 0f ? 1f : -1f;
            if (enemy != null && (act == Act.WindUp || act == Act.Strike)) act = Act.None;
        }

        private void OnDied()
        {
            dead = true;
            act = Act.None;
            pozTime = 0f;
            if (kilicIzi != null) kilicIzi.emitting = false;
        }

        private void StartAct(Act a, float duration)
        {
            if (dead) return;
            act = a;
            actTime = 0f;
            actDuration = duration;
        }

        // ------------------------------------------------------------ bağlama

        private void Bind()
        {
            if (bound) return;
            if (modelRoot == null)
            {
                Transform holder = transform.Find("Gorsel");
                if (holder != null && holder.childCount > 0) modelRoot = holder.GetChild(0);
            }
            if (modelRoot == null || modelRoot.parent == null) return;
            space = modelRoot.parent;

            // Model -Z'ye bakıyorsa (FBX eksen dönüşümü) 180° çevrilir; karakter uzayı: +Z ön, +X sağ, +Y yukarı.
            Transform fl = FindDeep(modelRoot, "foot_l");
            Transform bl = FindDeep(modelRoot, "ball_l");
            if (fl != null && bl != null && space.InverseTransformDirection(bl.position - fl.position).z < 0f)
            {
                modelRoot.localRotation = Quaternion.Euler(0f, 180f, 0f) * modelRoot.localRotation;
            }
            restModelPos = modelRoot.localPosition;
            restModelRot = modelRoot.localRotation;

            pelvis = Get("pelvis", "spine_01");
            spine1 = Get("spine_01", "spine_02");
            spine2 = Get("spine_02", "spine_03");
            spine3 = Get("spine_03", "neck_01");
            neck = Get("neck_01", "head");
            head = Get("head", null);
            clavL = Get("clavicle_l", "upperarm_l");
            clavR = Get("clavicle_r", "upperarm_r");
            upL = Get("upperarm_l", "lowerarm_l");
            upR = Get("upperarm_r", "lowerarm_r");
            lowL = Get("lowerarm_l", "hand_l");
            lowR = Get("lowerarm_r", "hand_r");
            handL = Get("hand_l", "middle_01_l");
            handR = Get("hand_r", "middle_01_r");
            thighL = Get("thigh_l", "calf_l");
            thighR = Get("thigh_r", "calf_r");
            calfL = Get("calf_l", "foot_l");
            calfR = Get("calf_r", "foot_r");
            footL = Get("foot_l", "ball_l");
            footR = Get("foot_r", "ball_r");
            if (pelvis == null || spine3 == null || head == null || upL == null || upR == null || thighL == null || thighR == null)
            {
                Debug.LogWarning("InsanAnimator: iskelet bulunamadı: " + name);
                return;
            }

            string[] fingers = { "index", "middle", "ring", "pinky", "thumb" };
            foreach (string f in fingers)
            {
                for (int i = 1; i <= 3; i++)
                {
                    Bone l = Get(f + "_0" + i + "_l", i < 3 ? f + "_0" + (i + 1) + "_l" : null);
                    Bone r = Get(f + "_0" + i + "_r", i < 3 ? f + "_0" + (i + 1) + "_r" : null);
                    if (l != null) fingersL.Add(l);
                    if (r != null) fingersR.Add(r);
                }
            }
            SetupCurl("_l", handL, out curlAxisL, out curlSignL);
            SetupCurl("_r", handR, out curlAxisR, out curlSignR);

            pelvisRestM = modelRoot.InverseTransformPoint(pelvis.t.position);
            lastPosition = transform.position;

            if (kilic != null && handR != null) AttachSword();
            if (omuzEsyasi != null && spine3 != null) omuzEsyasi.SetParent(spine3.t, true);
            if (kilic != null) kilic.gameObject.SetActive(silahli);
            bound = true;
        }

        private Bone Get(string boneName, string childName)
        {
            Transform t = FindDeep(modelRoot, boneName);
            if (t == null) return null;
            Quaternion inv = Quaternion.Inverse(space.rotation);
            Bone b = new Bone { t = t, restLocal = t.localRotation, parentRestS = inv * t.parent.rotation, prev = t.localRotation };
            Transform child = childName != null ? FindDeep(t, childName) : null;
            Vector3 dirW = child != null ? (child.position - t.position) : t.rotation * Vector3.up;
            if (dirW.sqrMagnitude < 1e-8f) dirW = t.rotation * Vector3.up;
            dirW.Normalize();
            b.axisLocal = Quaternion.Inverse(t.rotation) * dirW;
            b.restDirS = inv * dirW;
            bones.Add(b);
            byName[boneName] = b;
            return b;
        }

        private void SetupCurl(string side, Bone hand, out Vector3 axis, out float sign)
        {
            axis = Vector3.forward;
            sign = 1f;
            if (hand == null || modelRoot == null) return;
            Transform index = FindDeep(hand.t, "index_01" + side);
            Transform pinky = FindDeep(hand.t, "pinky_01" + side);
            Transform middle = FindDeep(hand.t, "middle_01" + side);
            Transform thumb = FindDeep(hand.t, "thumb_03" + side);
            if (index == null || pinky == null || middle == null) return;
            Quaternion inv = Quaternion.Inverse(space.rotation);
            Vector3 across = inv * (index.position - pinky.position).normalized;
            Vector3 fingerDir = inv * (middle.position - hand.t.position).normalized;
            axis = Vector3.Cross(fingerDir, Vector3.Cross(across, fingerDir)).normalized;
            if (axis.sqrMagnitude < 0.5f) axis = across;
            Vector3 palm = thumb != null ? inv * (thumb.position - middle.position) : Vector3.forward;
            palm -= Vector3.Dot(palm, fingerDir) * fingerDir;
            palm -= Vector3.Dot(palm, axis) * axis;
            Vector3 test = Quaternion.AngleAxis(25f, axis) * fingerDir - fingerDir;
            sign = Vector3.Dot(test, palm) >= 0f ? 1f : -1f;
        }

        private void AttachSword()
        {
            Quaternion rot = space.rotation;
            Transform index = FindDeep(handR.t, "index_01_r");
            Transform pinky = FindDeep(handR.t, "pinky_01_r");
            Transform middle = FindDeep(handR.t, "middle_01_r");
            Vector3 fingerDir = middle != null ? (middle.position - handR.t.position).normalized : rot * Vector3.down;
            Vector3 across = (index != null && pinky != null) ? (index.position - pinky.position).normalized : rot * Vector3.forward;
            Vector3 grip = handR.t.position + fingerDir * 0.075f;
            kilic.SetParent(null, true);
            kilic.position = grip;
            kilic.rotation = Quaternion.LookRotation(across, Vector3.Cross(across, fingerDir));
            kilic.SetParent(handR.t, true);
        }

        private static Transform FindDeep(Transform root, string n)
        {
            if (root.name == n) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform r = FindDeep(root.GetChild(i), n);
                if (r != null) return r;
            }
            return null;
        }

        // ------------------------------------------------------------ kemik işlemleri

        private void Rot(Bone b, Quaternion rS)
        {
            if (b == null) return;
            b.t.localRotation = Quaternion.Inverse(b.parentRestS) * rS * b.parentRestS * b.restLocal;
        }

        private void Aim(Bone b, Vector3 dirS)
        {
            if (b == null || dirS.sqrMagnitude < 1e-6f) return;
            Vector3 cur = b.t.rotation * b.axisLocal;
            Vector3 want = BodyRotation * dirS.normalized;
            b.t.rotation = Quaternion.FromToRotation(cur, want) * b.t.rotation;
        }

        private Quaternion BodyRotation => space.rotation * smoothBodyRot;

        private static Quaternion Euler3(float pitch, float yaw, float roll)
        {
            return Quaternion.AngleAxis(yaw, Vector3.up) * Quaternion.AngleAxis(pitch, Vector3.right) * Quaternion.AngleAxis(roll, Vector3.forward);
        }

        /// <summary>Kolun yönü: aşağıdan öne (forward°) ve yana (out°) açılır. side: sağ +1, sol -1.</summary>
        private static Vector3 ArmDir(float side, float forward, float outward)
        {
            Vector3 d = Quaternion.AngleAxis(side * outward, Vector3.forward) * Vector3.down;
            return Quaternion.AngleAxis(-forward, Vector3.right) * d;
        }

        private static Vector3 Bend(Vector3 dir, float degrees, Vector3 pole)
        {
            Vector3 p = pole - Vector3.Dot(pole, dir) * dir;
            if (p.sqrMagnitude < 1e-5f) p = Vector3.forward - Vector3.Dot(Vector3.forward, dir) * dir;
            if (p.sqrMagnitude < 1e-5f) p = Vector3.up - Vector3.Dot(Vector3.up, dir) * dir;
            p.Normalize();
            float r = degrees * Mathf.Deg2Rad;
            return dir * Mathf.Cos(r) + p * Mathf.Sin(r);
        }

        // ------------------------------------------------------------ poz verisi

        private struct Arm
        {
            public float forward, outward, elbow, curl;
            public Vector3 pole;
            public bool worldDown;
            public Arm(float f, float o, float e, float c, Vector3 p) { forward = f; outward = o; elbow = e; curl = c; pole = p; worldDown = false; }
        }

        private struct PoseFrame
        {
            public float hipL, hipR, kneeL, kneeR, footL, footR, legOutL, legOutR;
            public Arm armL, armR;
            public float pelvisPitch, pelvisYaw, pelvisRoll;
            public Vector3 pelvisOffset;
            public float spinePitch, spineYaw, spineRoll;
            public float headPitch, headYaw, headRoll;
            public float shrugL, shrugR;
            public Quaternion body;
            public Vector3 bodyOffset;
            public float bodySharp;
        }

        // ------------------------------------------------------------ her kare

        private void LateUpdate()
        {
            if (!bound) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            clock += dt;
            pozTime += dt;
            if (combatTimer > 0f) combatTimer -= dt;

            Vector3 position = transform.position;
            Vector3 delta = position - lastPosition;
            delta.y = 0f;
            lastPosition = position;
            float rawSpeed = Mathf.Min(delta.magnitude / dt, 12f);
            speed = Mathf.Lerp(speed, rawSpeed, 1f - Mathf.Exp(-10f * dt));

            PoseFrame f = BasePose(dt);
            ApplyAir(ref f, dt);
            ApplyActs(ref f, dt);
            ApplyStoryPose(ref f);
            if (dead) DeathPose(ref f);
            ApplyLook(ref f);

            for (int i = 0; i < bones.Count; i++)
            {
                bones[i].prev = bones[i].t.localRotation;
                bones[i].t.localRotation = bones[i].restLocal;
            }

            float k = 1f - Mathf.Exp(-poseSharpness * dt);
            float kb = 1f - Mathf.Exp(-(f.bodySharp > 0f ? f.bodySharp : poseSharpness) * dt);
            smoothBodyRot = Quaternion.Slerp(smoothBodyRot, f.body, kb);
            smoothBodyOffset = Vector3.Lerp(smoothBodyOffset, f.bodyOffset, kb);
            modelRoot.localRotation = smoothBodyRot * restModelRot;
            modelRoot.localPosition = restModelPos + smoothBodyOffset;

            Write(f);

            for (int i = 0; i < bones.Count; i++)
            {
                Bone b = bones[i];
                b.t.localRotation = Quaternion.Slerp(b.prev, b.t.localRotation, k);
            }
            smoothPelvisOffset = Vector3.Lerp(smoothPelvisOffset, f.pelvisOffset, k);
            pelvis.t.position = modelRoot.TransformPoint(pelvisRestM + Quaternion.Inverse(restModelRot) * smoothPelvisOffset);

            UpdateProps();
        }

        private void Write(PoseFrame f)
        {
            Rot(pelvis, Euler3(f.pelvisPitch, f.pelvisYaw, f.pelvisRoll));
            Rot(spine1, Euler3(f.spinePitch * 0.25f, f.spineYaw * 0.25f, f.spineRoll * 0.25f));
            Rot(spine2, Euler3(f.spinePitch * 0.35f, f.spineYaw * 0.35f, f.spineRoll * 0.35f));
            Rot(spine3, Euler3(f.spinePitch * 0.4f, f.spineYaw * 0.4f, f.spineRoll * 0.4f));
            Rot(neck, Euler3(f.headPitch * 0.4f, f.headYaw * 0.4f, f.headRoll * 0.4f));
            Rot(head, Euler3(f.headPitch * 0.6f, f.headYaw * 0.6f, f.headRoll * 0.6f));
            Rot(clavL, Quaternion.AngleAxis(-f.shrugL, Vector3.forward));
            Rot(clavR, Quaternion.AngleAxis(f.shrugR, Vector3.forward));

            WriteArm(-1f, upL, lowL, f.armL);
            WriteArm(1f, upR, lowR, f.armR);
            Curl(fingersL, curlAxisL, curlSignL, f.armL.curl);
            Curl(fingersR, curlAxisR, curlSignR, f.armR.curl);

            WriteLeg(thighL, calfL, footL, f.hipL, f.kneeL, f.footL, -f.legOutL);
            WriteLeg(thighR, calfR, footR, f.hipR, f.kneeR, f.footR, f.legOutR);
        }

        private void WriteArm(float side, Bone up, Bone low, Arm a)
        {
            if (up == null) return;
            Vector3 upper;
            if (a.worldDown)
            {
                upper = Quaternion.Inverse(BodyRotation) * Vector3.down;
                upper = (upper + new Vector3(side * 0.15f, 0f, 0f)).normalized;
            }
            else
            {
                upper = ArmDir(side, a.forward, a.outward);
            }
            Aim(up, upper);
            if (low != null) Aim(low, Bend(upper, a.elbow, a.pole));
        }

        private void WriteLeg(Bone thigh, Bone calf, Bone foot, float hip, float knee, float footPitch, float outward)
        {
            if (thigh == null) return;
            Quaternion swing = Quaternion.AngleAxis(-hip, Vector3.right) * Quaternion.AngleAxis(outward, Vector3.forward);
            Aim(thigh, swing * thigh.restDirS);
            if (calf != null) Aim(calf, Quaternion.AngleAxis(-hip + knee, Vector3.right) * Quaternion.AngleAxis(outward, Vector3.forward) * calf.restDirS);
            if (foot != null) Aim(foot, Quaternion.AngleAxis(-footPitch, Vector3.right) * foot.restDirS);
        }

        private void Curl(List<Bone> list, Vector3 axis, float sign, float amount)
        {
            if (amount <= 0.001f) return;
            for (int i = 0; i < list.Count; i++)
            {
                Bone b = list[i];
                bool thumb = b.t.name.StartsWith("thumb");
                int seg = b.t.name.Contains("_01") ? 0 : (b.t.name.Contains("_02") ? 1 : 2);
                float deg = (seg == 0 ? 70f : seg == 1 ? 95f : 60f) * amount;
                if (thumb) deg *= 0.35f;
                Rot(b, Quaternion.AngleAxis(sign * deg, axis));
            }
        }

        private void UpdateProps()
        {
            if (asiliEsya != null && handR != null)
            {
                Transform m = handR.t;
                Vector3 grip = m.position;
                asiliEsya.position = grip;
                asiliEsya.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            }
            if (kilicIzi != null)
            {
                bool want = act == Act.Swing && silahli && actDuration > 0f && actTime / actDuration > 0.18f && actTime / actDuration < 0.62f;
                if (kilicIzi.emitting != want) kilicIzi.emitting = want;
            }
        }

        // ------------------------------------------------------------ temel hareket

        private PoseFrame BasePose(float dt)
        {
            PoseFrame f = new PoseFrame { body = Quaternion.identity };
            bool dodging = act == Act.Dodge;
            float move01 = dodging ? 0f : Mathf.Clamp01(speed / Mathf.Max(walkSpeed, 0.01f));
            float run01 = dodging ? 0f : Mathf.Clamp01((speed - walkSpeed) / Mathf.Max(runSpeed - walkSpeed, 0.01f));
            float stride = Mathf.Lerp(1.45f, 2.5f, run01);
            bool havada = motor != null && motor.IsAirborne;
            if (!dodging && !havada && speed > 0.05f)
            {
                phase = Mathf.Repeat(phase + speed / stride * Mathf.PI * 2f * dt, Mathf.PI * 2f);
                // adım olayı: topuk yere değer
                float a = Mathf.Repeat(phase - Mathf.PI * 0.5f, Mathf.PI * 2f);
                if (a < Mathf.PI && lastStepPhase >= Mathf.PI) Adim?.Invoke(0);
                if (a >= Mathf.PI && lastStepPhase < Mathf.PI) Adim?.Invoke(1);
                lastStepPhase = a;
            }

            float idle = 1f - move01;
            float breath = Mathf.Sin(clock * 1.7f + seed);
            float sway = Mathf.Sin(clock * 0.45f + seed * 0.3f);
            float look = (Mathf.PerlinNoise(seed, clock * 0.18f) - 0.5f) * 2f;

            float sL = Mathf.Sin(phase);
            float cL = Mathf.Cos(phase);
            float sR = -sL;
            float cR = -cL;

            float hipAmp = Mathf.Lerp(24f, 40f, run01) * move01;
            float kneeAmp = Mathf.Lerp(52f, 100f, run01) * move01;
            f.hipL = hipAmp * sL + 4f * move01;
            f.hipR = hipAmp * sR + 4f * move01;
            f.kneeL = kneeAmp * Mathf.Pow(Mathf.Max(0f, cL), 1.4f) + Mathf.Lerp(6f, 18f, run01) * move01 + 3f * idle;
            f.kneeR = kneeAmp * Mathf.Pow(Mathf.Max(0f, cR), 1.4f) + Mathf.Lerp(6f, 18f, run01) * move01 + 3f * idle;
            f.footL = (14f * Mathf.Max(0f, sL) - 28f * Mathf.Max(0f, -sL) * Mathf.Max(0f, cL) * 1.6f) * move01;
            f.footR = (14f * Mathf.Max(0f, sR) - 28f * Mathf.Max(0f, -sR) * Mathf.Max(0f, cR) * 1.6f) * move01;
            f.legOutL = 1.5f + 1.5f * idle;
            f.legOutR = 1.5f + 1.5f * idle;

            float bob = Mathf.Lerp(0.032f, 0.05f, run01);
            f.pelvisOffset = new Vector3(0.022f * cL * move01 * (kadin ? 1.4f : 1f) + 0.012f * sway * idle,
                                         bob * (Mathf.Abs(cL) - 1f) * move01 - Mathf.Lerp(0f, 0.05f, run01) * move01 + 0.004f * breath * idle,
                                         0f);
            f.pelvisYaw = -(kadin ? 9f : 6f) * sL * move01;
            f.pelvisRoll = (kadin ? 6f : 3.5f) * cL * move01 + 2f * sway * idle;
            f.pelvisPitch = 4f * run01;

            f.spinePitch = Mathf.Lerp(3f, 11f, run01) * move01 + 1.5f * breath * idle;
            f.spineYaw = -f.pelvisYaw * 1.6f;
            f.spineRoll = -f.pelvisRoll * 0.8f;
            f.headPitch = -f.spinePitch * 0.5f + 2f * idle;
            f.headYaw = 18f * look * idle;

            float armAmp = Mathf.Lerp(kadin ? 14f : 20f, 50f, run01) * move01;
            float elbowWalk = Mathf.Lerp(14f, 88f, run01);
            Vector3 pole = new Vector3(0f, 0.1f, 1f);
            f.armL = new Arm(-armAmp * sL * 0.9f + 4f, 9f + 2f * breath * idle + 8f * run01, elbowWalk * move01 + 10f * idle + Mathf.Max(0f, -sL) * 18f * move01, 0.25f, pole + new Vector3(0.3f, 0f, 0f));
            f.armR = new Arm(-armAmp * sR * 0.9f + 4f, 9f + 2f * breath * idle + 8f * run01, elbowWalk * move01 + 10f * idle + Mathf.Max(0f, -sR) * 18f * move01, 0.25f, pole + new Vector3(-0.3f, 0f, 0f));
            f.shrugL = 1.5f * breath * idle;
            f.shrugR = 1.5f * breath * idle;

            // Dövüş duruşu: yumruklar yukarıda, dizler hafif bükük
            bool fight = (combatTimer > 0f || (enemy != null && enemy.IsAggro)) && !silahli && poz == InsanPoz.Yok;
            if (fight)
            {
                float w = Mathf.Clamp01(combatTimer > 0f ? 1f : 0.85f);
                Arm guardL = new Arm(30f, 16f, 118f, 1f, new Vector3(0.35f, 1f, 0.4f));
                Arm guardR = new Arm(24f, 16f, 122f, 1f, new Vector3(-0.35f, 1f, 0.4f));
                f.armL = Blend(f.armL, guardL, w);
                f.armR = Blend(f.armR, guardR, w);
                f.kneeL += 12f * idle * w;
                f.kneeR += 12f * idle * w;
                f.hipL += 8f * idle * w;
                f.hipR += 8f * idle * w;
                f.pelvisOffset.y -= 0.035f * idle * w;
                f.spinePitch += 6f * w;
                f.spineYaw += 8f * w;
                f.headPitch -= 3f * w;
                f.legOutL += 4f * idle * w;
                f.legOutR += 4f * idle * w;
                f.pelvisOffset.x += 0.01f * Mathf.Sin(clock * 3.2f) * idle * w;
                f.pelvisOffset.y += 0.008f * Mathf.Sin(clock * 6.4f) * idle * w;
            }
            else if (silahli && poz == InsanPoz.Yok)
            {
                f.armR.curl = 1f;
                f.armR.elbow = Mathf.Max(f.armR.elbow, 25f);
                if (combatTimer > 0f)
                {
                    f.armR = Blend(f.armR, new Arm(35f, 20f, 50f, 1f, new Vector3(-0.3f, 1f, 0.5f)), 0.8f);
                    f.armL = Blend(f.armL, new Arm(25f, 30f, 45f, 0.6f, new Vector3(0.3f, 0.5f, 1f)), 0.8f);
                    f.kneeL += 14f * idle;
                    f.kneeR += 14f * idle;
                    f.hipL += 9f * idle;
                    f.hipR += 9f * idle;
                    f.pelvisOffset.y -= 0.04f * idle;
                    f.spinePitch += 5f;
                }
            }
            return f;
        }

        // ------------------------------------------------------------ zıplama ve iniş

        private void ApplyAir(ref PoseFrame f, float dt)
        {
            bool airborne = motor != null && motor.IsAirborne && !dead;
            air = Mathf.MoveTowards(air, airborne ? 1f : 0f, dt * (airborne ? 9f : 14f));
            if (air > 0.001f)
            {
                float vy = motor != null ? motor.VerticalVelocity : 0f;
                float rise = Mathf.Clamp01(vy / 4f);          // yükselirken toplanır
                float fall = Mathf.Clamp01(-vy / 6f);         // düşerken bacaklar inişe hazırlanır
                float w = air;
                // bacaklar: yükselişte bir diz önde (toplanma), düşüşte ikisi de aşağı uzanır
                f.hipL = Mathf.Lerp(f.hipL, 38f * rise + 14f * fall, w);
                f.hipR = Mathf.Lerp(f.hipR, -6f * rise + 20f * fall, w);
                f.kneeL = Mathf.Lerp(f.kneeL, 75f * rise + 22f * fall + 15f, w);
                f.kneeR = Mathf.Lerp(f.kneeR, 40f * rise + 28f * fall + 12f, w);
                f.footL = Mathf.Lerp(f.footL, -18f * rise, w);
                f.footR = Mathf.Lerp(f.footR, -10f, w);
                f.legOutL += 4f * w;
                f.legOutR += 4f * w;
                // kollar denge için açılır ve kalkar
                Arm upL = new Arm(25f + 30f * rise, 35f + 25f * fall, 35f, 0.4f, new Vector3(0.3f, 0.6f, 1f));
                Arm upR = new Arm(15f + 25f * rise, 35f + 25f * fall, 40f, 0.4f, new Vector3(-0.3f, 0.6f, 1f));
                f.armL = Blend(f.armL, upL, w * 0.85f);
                f.armR = Blend(f.armR, upR, w * (silahli ? 0.4f : 0.85f));
                f.spinePitch += (8f * rise - 4f * fall) * w;
                f.headPitch += 4f * fall * w;
                f.pelvisOffset.y += 0.05f * rise * w;
            }

            if (landTimer > 0f)
            {
                landTimer -= dt;
                float total = Mathf.Lerp(0.16f, 0.34f, landPower);
                float t = 1f - Mathf.Clamp01(landTimer / total);
                float u = Mathf.Sin(t * Mathf.PI) * Mathf.Lerp(0.45f, 1f, landPower); // hızlı çök, yumuşak kalk
                f.pelvisOffset.y -= 0.16f * u;
                f.hipL += 32f * u;
                f.hipR += 32f * u;
                f.kneeL += 62f * u;
                f.kneeR += 62f * u;
                f.footL -= 24f * u;
                f.footR -= 24f * u;
                f.spinePitch += 16f * u;
                f.armL.outward += 18f * u;
                f.armR.outward += 18f * u;
                f.armL.forward += 12f * u;
                f.armR.forward += 12f * u;
            }
        }

        private static Arm Blend(Arm a, Arm b, float t)
        {
            return new Arm(Mathf.Lerp(a.forward, b.forward, t), Mathf.Lerp(a.outward, b.outward, t), Mathf.Lerp(a.elbow, b.elbow, t),
                           Mathf.Lerp(a.curl, b.curl, t), Vector3.Lerp(a.pole, b.pole, t)) { worldDown = t > 0.5f ? b.worldDown : a.worldDown };
        }

        // ------------------------------------------------------------ saldırı ve tepkiler

        private struct Strike
        {
            public float f0, o0, e0, f1, o1, e1, yaw0, yaw1, pitch0, pitch1;
            public bool left;
            public Strike(bool left, float f0, float o0, float e0, float f1, float o1, float e1, float yaw0, float yaw1, float pitch0, float pitch1)
            {
                this.left = left; this.f0 = f0; this.o0 = o0; this.e0 = e0; this.f1 = f1; this.o1 = o1; this.e1 = e1;
                this.yaw0 = yaw0; this.yaw1 = yaw1; this.pitch0 = pitch0; this.pitch1 = pitch1;
            }
        }

        private static readonly Strike[] Punches =
        {
            new Strike(false, 18f, 22f, 125f, 86f, -6f, 4f, 16f, -28f, 2f, 10f),     // sağ düz
            new Strike(true, 35f, 40f, 100f, 78f, -12f, 55f, -20f, 30f, 4f, 8f),     // sol kroşe
            new Strike(false, 8f, 15f, 110f, 72f, 2f, 60f, 10f, -18f, 14f, -8f),     // sağ aparkat
        };

        private static readonly Strike[] Slashes =
        {
            new Strike(false, 130f, 55f, 75f, 35f, -30f, 8f, 30f, -38f, -6f, 16f),   // çapraz
            new Strike(false, 85f, 85f, 30f, 80f, -35f, 8f, 42f, -42f, 0f, 6f),     // yatay
            new Strike(false, 165f, 12f, 60f, 50f, 0f, 4f, 8f, -6f, -12f, 24f),     // tepeden
        };

        private void ApplyActs(ref PoseFrame f, float dt)
        {
            if (hitTimer > 0f)
            {
                hitTimer -= dt;
                float h = Mathf.Clamp01(hitTimer / 0.38f);
                h *= h;
                f.spinePitch -= 16f * h;
                f.headPitch -= 14f * h;
                f.spineRoll += 8f * hitSide * h;
                f.headRoll += 10f * hitSide * h;
                f.armL.outward += 20f * h;
                f.armR.outward += 20f * h;
                f.pelvisOffset.z -= 0.05f * h;
            }
            if (act == Act.None) return;
            actTime += dt;
            float t = actDuration > 0f ? Mathf.Clamp01(actTime / actDuration) : 1f;
            switch (act)
            {
                case Act.Swing:
                    {
                        Strike s = silahli ? Slashes[swingIndex % Slashes.Length] : Punches[swingIndex % Punches.Length];
                        StrikePose(ref f, s, t, 0.28f, 0.52f);
                        break;
                    }
                case Act.WindUp:
                    {
                        float u = Ease(t);
                        Strike s = Punches[0];
                        Arm wind = new Arm(s.f0 - 10f, s.o0 + 10f, s.e0 + 5f, 1f, new Vector3(-0.3f, 1f, 0.2f));
                        f.armR = Blend(f.armR, wind, u);
                        f.spineYaw += (s.yaw0 + 12f) * u;
                        f.spinePitch -= 4f * u;
                        if (t >= 1f) f.spineYaw += Mathf.Sin(clock * 60f) * 1.5f;
                        break;
                    }
                case Act.Strike:
                    StrikePose(ref f, Punches[0], t, 0.01f, 0.3f);
                    break;
                case Act.Dodge:
                    {
                        float u = Mathf.Sin(t * Mathf.PI);
                        f.pelvisOffset.y -= 0.18f * u;
                        f.spinePitch += 28f * u;
                        f.hipL += 35f * u;
                        f.hipR += 15f * u;
                        f.kneeL += 60f * u;
                        f.kneeR += 50f * u;
                        f.armL = Blend(f.armL, new Arm(40f, 20f, 100f, 1f, Vector3.up), u);
                        f.armR = Blend(f.armR, new Arm(40f, 20f, 100f, 1f, Vector3.up), u);
                        break;
                    }
                case Act.Cast:
                    {
                        float u = Mathf.Sin(t * Mathf.PI);
                        f.armL = Blend(f.armL, new Arm(80f, 20f, 10f, 0f, Vector3.up), u);
                        f.armR = Blend(f.armR, new Arm(80f, 20f, 10f, 0f, Vector3.up), u);
                        f.spinePitch -= 8f * u;
                        break;
                    }
                case Act.Story:
                    StoryAct(ref f, t);
                    break;
            }
            if (act == Act.WindUp)
            {
                if (actTime > actDuration + 1.5f) act = Act.None;
            }
            else if (actTime >= actDuration)
            {
                act = Act.None;
            }
        }

        private void StrikePose(ref PoseFrame f, Strike s, float t, float windEnd, float hitEnd)
        {
            Arm guard = s.left ? f.armL : f.armR;
            Arm wind = new Arm(s.f0, s.o0, s.e0, 1f, silahli ? new Vector3(0f, 0.3f, -1f) : new Vector3(s.left ? 0.3f : -0.3f, 1f, 0.2f));
            Arm hit = new Arm(s.f1, s.o1, s.e1, 1f, silahli ? new Vector3(0f, 0.2f, 1f) : new Vector3(s.left ? 0.4f : -0.4f, 0.6f, 0.3f));
            Arm a;
            float yaw, pitch, lunge;
            if (t < windEnd)
            {
                float u = Ease(t / windEnd);
                a = Blend(guard, wind, u);
                yaw = s.yaw0 * u;
                pitch = s.pitch0 * u;
                lunge = 0f;
            }
            else if (t < hitEnd)
            {
                float u = Smooth((t - windEnd) / (hitEnd - windEnd));
                a = Blend(wind, hit, u);
                yaw = Mathf.Lerp(s.yaw0, s.yaw1, u);
                pitch = Mathf.Lerp(s.pitch0, s.pitch1, u);
                lunge = Mathf.Sin(u * Mathf.PI * 0.5f);
            }
            else
            {
                float u = Smooth((t - hitEnd) / (1f - hitEnd));
                a = Blend(hit, guard, u);
                yaw = Mathf.Lerp(s.yaw1, 0f, u);
                pitch = Mathf.Lerp(s.pitch1, 0f, u);
                lunge = 1f - u;
            }
            if (s.left) f.armL = a; else f.armR = a;
            f.spineYaw += yaw;
            f.spinePitch += pitch;
            f.pelvisYaw += yaw * 0.35f;
            f.pelvisOffset.z += 0.1f * lunge;
            f.pelvisOffset.y -= 0.03f * lunge;
            f.hipL += 14f * lunge;
            f.kneeL += 14f * lunge;
            f.hipR -= 6f * lunge;
            f.kneeR += 10f * lunge;
            f.headYaw -= yaw * 0.6f;
            Arm other = s.left ? f.armR : f.armL;
            Arm balance = silahli ? new Arm(25f, 38f, 40f, 0.6f, new Vector3(0f, 0.5f, 1f)) : other;
            if (s.left) f.armR = Blend(other, balance, 0.8f); else f.armL = Blend(other, balance, 0.8f);
        }

        private void StoryAct(ref PoseFrame f, float t)
        {
            switch (story)
            {
                case InsanHareketi.Omuzlama:
                    {
                        float wind = Ease(Mathf.Clamp01(t / 0.4f));
                        float hit = t < 0.4f ? 0f : Mathf.Sin(Mathf.Clamp01((t - 0.4f) / 0.6f) * Mathf.PI);
                        f.spineYaw -= 55f * wind;
                        f.pelvisYaw -= 25f * wind;
                        f.spinePitch += 14f * wind;
                        f.pelvisOffset.y -= 0.06f * wind;
                        f.pelvisOffset.z += 0.22f * hit;
                        f.armL = Blend(f.armL, new Arm(45f, -15f, 115f, 1f, new Vector3(1f, 0.5f, 0f)), wind);
                        f.armR = Blend(f.armR, new Arm(20f, 25f, 60f, 1f, Vector3.up), wind);
                        f.hipL += 25f * wind;
                        f.kneeL += 30f * wind;
                        f.kneeR += 15f * wind;
                        break;
                    }
                case InsanHareketi.Tekme:
                    {
                        float chamber = Ease(Mathf.Clamp01(t / 0.3f));
                        float extend = t < 0.3f ? 0f : Mathf.Sin(Mathf.Clamp01((t - 0.3f) / 0.45f) * Mathf.PI);
                        float back = t > 0.75f ? Smooth((t - 0.75f) / 0.25f) : 0f;
                        float lift = chamber * (1f - back);
                        f.hipR = Mathf.Lerp(f.hipR, 85f, lift);
                        f.kneeR = Mathf.Lerp(f.kneeR, Mathf.Lerp(105f, 5f, extend), lift);
                        f.footR = -25f * lift;
                        f.kneeL += 12f * lift;
                        f.spinePitch -= 16f * lift + 6f * extend;
                        f.armL = Blend(f.armL, new Arm(30f, 45f, 50f, 1f, Vector3.forward), lift);
                        f.armR = Blend(f.armR, new Arm(15f, 40f, 50f, 1f, Vector3.forward), lift);
                        f.pelvisOffset.z -= 0.06f * lift;
                        break;
                    }
                case InsanHareketi.Tirmanma:
                    {
                        float reach = Mathf.Sin(Mathf.Clamp01(t / 0.55f) * Mathf.PI * 0.5f);
                        float pull = Smooth(Mathf.Clamp01((t - 0.45f) / 0.55f));
                        f.armL = Blend(f.armL, new Arm(Mathf.Lerp(150f, 40f, pull), 18f, Mathf.Lerp(35f, 95f, pull), 1f, Vector3.forward), reach);
                        f.armR = Blend(f.armR, new Arm(Mathf.Lerp(150f, 40f, pull), 18f, Mathf.Lerp(35f, 95f, pull), 1f, Vector3.forward), reach);
                        f.hipR = Mathf.Lerp(f.hipR, 95f, reach * (1f - pull));
                        f.kneeR = Mathf.Lerp(f.kneeR, 110f, reach * (1f - pull));
                        f.hipL += 30f * pull * (1f - pull) * 4f;
                        f.kneeL += 50f * pull * (1f - pull) * 4f;
                        f.spinePitch += 20f * reach;
                        break;
                    }
                case InsanHareketi.Kalkis:
                    {
                        float u = Smooth(t);
                        f.body = Quaternion.Slerp(Quaternion.AngleAxis(-88f, Vector3.right), Quaternion.identity, u);
                        f.bodyOffset = Vector3.Lerp(new Vector3(0f, 0.14f, 0f), Vector3.zero, u);
                        f.bodySharp = 30f;
                        float crouch = Mathf.Sin(u * Mathf.PI);
                        f.hipL += 70f * crouch;
                        f.hipR += 60f * crouch;
                        f.kneeL += 110f * crouch;
                        f.kneeR += 100f * crouch;
                        f.pelvisOffset.y -= 0.35f * crouch;
                        f.spinePitch += 30f * crouch;
                        break;
                    }
                case InsanHareketi.Itme:
                    {
                        float u = Mathf.Sin(t * Mathf.PI);
                        f.armL = Blend(f.armL, new Arm(85f, 8f, 15f, 0.2f, Vector3.up), u);
                        f.armR = Blend(f.armR, new Arm(85f, 8f, 15f, 0.2f, Vector3.up), u);
                        f.spinePitch += 10f * u;
                        f.pelvisOffset.z += 0.08f * u;
                        break;
                    }
            }
        }

        // ------------------------------------------------------------ hikaye pozları

        private void ApplyStoryPose(ref PoseFrame f)
        {
            if (poz == InsanPoz.Yok) return;
            float w = Mathf.Clamp01(pozTime / 0.25f);
            float t = clock;
            Vector3 inL = new Vector3(1f, 0.3f, 0.6f);
            Vector3 inR = new Vector3(-1f, 0.3f, 0.6f);
            switch (poz)
            {
                case InsanPoz.Konusma:
                    {
                        float g = Mathf.Max(0f, Mathf.Sin(t * 1.25f + seed));
                        f.armR = Blend(f.armR, new Arm(22f + 18f * g, 12f, 35f + 45f * g, 0.3f, new Vector3(-0.4f, 0.5f, 1f)), w);
                        f.headPitch += 3f * Mathf.Sin(t * 2.2f + seed);
                        f.headRoll += 3f * Mathf.Sin(t * 0.9f + seed);
                        f.spineYaw += 4f * Mathf.Sin(t * 0.7f);
                        break;
                    }
                case InsanPoz.YukariBak:
                    f.headPitch -= 42f * w;
                    f.spinePitch -= 10f * w;
                    f.armL = Blend(f.armL, new Arm(8f, 16f, 18f, 0.2f, Vector3.forward), w);
                    f.armR = Blend(f.armR, new Arm(8f, 16f, 18f, 0.2f, Vector3.forward), w);
                    break;
                case InsanPoz.Uzanan:
                    {
                        float s = Mathf.Sin(t * 7f);
                        f.spinePitch += 18f * w;
                        f.spineYaw += 9f * Mathf.Sin(t * 3.1f) * w;
                        f.armL = Blend(f.armL, new Arm(78f + 10f * s, 12f, 18f, 0.4f, Vector3.up), w);
                        f.armR = Blend(f.armR, new Arm(82f - 10f * s, 12f, 18f, 0.4f, Vector3.up), w);
                        f.hipL += 18f * w;
                        f.kneeL += 14f * w;
                        f.headPitch -= 12f * w;
                        break;
                    }
                case InsanPoz.Bagiran:
                    f.spinePitch -= 14f * w;
                    f.headPitch -= 26f * w;
                    f.armL = Blend(f.armL, new Arm(20f, 30f, 40f, 1f, Vector3.forward), w);
                    f.armR = Blend(f.armR, new Arm(20f, 30f, 40f, 1f, Vector3.forward), w);
                    f.shrugL += 8f * w;
                    f.shrugR += 8f * w;
                    break;
                case InsanPoz.Tasiyan:
                    f.armL = Blend(f.armL, new Arm(42f, 10f, 78f, 0.5f, inL), w);
                    f.armR = Blend(f.armR, new Arm(38f, 10f, 82f, 0.5f, inR), w);
                    f.spinePitch -= 7f * w;
                    f.headPitch += 10f * w;
                    break;
                case InsanPoz.Tasinan:
                    f.body = Quaternion.AngleAxis(-90f, Vector3.right);
                    f.bodySharp = 8f;
                    f.headPitch -= 38f;
                    f.headRoll += 12f;
                    f.armL = new Arm(0f, 10f, 15f, 0.1f, Vector3.forward) { worldDown = true };
                    f.armR = new Arm(0f, 10f, 25f, 0.1f, Vector3.forward) { worldDown = true };
                    f.hipL = 40f;
                    f.hipR = 33f;
                    f.kneeL = 102f;
                    f.kneeR = 94f;
                    f.footL = -20f;
                    f.footR = -20f;
                    f.spinePitch += 8f;
                    break;
                case InsanPoz.DizCokmus:
                    f.pelvisOffset.y -= 0.42f * w;
                    f.pelvisOffset.z -= 0.08f * w;
                    f.hipL = Mathf.Lerp(f.hipL, -2f, w);
                    f.hipR = Mathf.Lerp(f.hipR, -2f, w);
                    f.kneeL = Mathf.Lerp(f.kneeL, 92f, w);
                    f.kneeR = Mathf.Lerp(f.kneeR, 92f, w);
                    f.footL = -55f * w;
                    f.footR = -55f * w;
                    f.spinePitch += 22f * w;
                    f.headPitch += 18f * w;
                    f.armL = Blend(f.armL, new Arm(48f, 6f, 58f, 0.5f, inL), w);
                    f.armR = Blend(f.armR, new Arm(40f, 6f, 70f, 0.5f, inR), w);
                    break;
                case InsanPoz.KucaktaYatan:
                    // gövde yatay; yaslanma açısını kucaklayan taraf (yönetici) kökü döndürerek verir
                    f.body = Quaternion.AngleAxis(-90f, Vector3.right);
                    f.bodySharp = 6f;
                    f.headRoll += 18f;
                    f.headPitch += 6f;
                    f.armL = new Arm(25f, 18f, 95f, 0.3f, inL);
                    f.armR = new Arm(5f, 22f, 15f, 0.2f, Vector3.forward);
                    f.hipL = 8f;
                    f.hipR = 18f;
                    f.kneeL = 10f;
                    f.kneeR = 24f;
                    break;
                case InsanPoz.Yerde:
                case InsanPoz.Olu:
                case InsanPoz.Uyuyan:
                case InsanPoz.Yatan:
                    LyingPose(ref f, poz == InsanPoz.Yerde ? 0 : poz == InsanPoz.Olu ? 1 : poz == InsanPoz.Uyuyan ? 2 : 3);
                    break;
                case InsanPoz.KovaTasiyan:
                    f.armR = new Arm(4f, 14f, 6f, 0.95f, Vector3.forward);
                    f.spineRoll -= 5f;
                    f.shrugR -= 4f;
                    break;
                case InsanPoz.TestiTasiyan:
                    f.armL = Blend(f.armL, new Arm(12f, 118f, 128f, 0.85f, new Vector3(0.3f, 1f, 0f)), w);
                    f.headRoll -= 6f * w;
                    f.spineRoll += 4f * w;
                    break;
                case InsanPoz.Isaret:
                    f.armR = Blend(f.armR, new Arm(82f, 14f, 6f, 0.5f, Vector3.up), w);
                    f.headYaw += 10f * w;
                    break;
                case InsanPoz.Uzgun:
                    f.headPitch += 28f * w;
                    f.spinePitch += 12f * w;
                    f.shrugL -= 4f * w;
                    f.shrugR -= 4f * w;
                    f.armL = Blend(f.armL, new Arm(10f, 4f, 30f, 0.3f, inL), w);
                    f.armR = Blend(f.armR, new Arm(10f, 4f, 30f, 0.3f, inR), w);
                    break;
                case InsanPoz.Korkmus:
                    {
                        float s = Mathf.Sin(t * 22f) * 1.5f;
                        f.armL = Blend(f.armL, new Arm(58f + s, 12f, 128f, 0.7f, Vector3.up), w);
                        f.armR = Blend(f.armR, new Arm(58f - s, 12f, 128f, 0.7f, Vector3.up), w);
                        f.spinePitch -= 6f * w;
                        f.headPitch += 8f * w;
                        f.pelvisOffset.z -= 0.04f * w;
                        break;
                    }
                case InsanPoz.Oturan:
                    f.pelvisOffset.y -= 0.43f * w;
                    f.pelvisOffset.z -= 0.12f * w;
                    f.hipL = Mathf.Lerp(f.hipL, 88f, w);
                    f.hipR = Mathf.Lerp(f.hipR, 84f, w);
                    f.kneeL = Mathf.Lerp(f.kneeL, 88f, w);
                    f.kneeR = Mathf.Lerp(f.kneeR, 80f, w);
                    f.spinePitch += 6f * w;
                    f.armL = Blend(f.armL, new Arm(48f, 8f, 35f, 0.4f, inL), w);
                    f.armR = Blend(f.armR, new Arm(48f, 8f, 35f, 0.4f, inR), w);
                    break;
            }
        }

        private void LyingPose(ref PoseFrame f, int kind)
        {
            float fall = Mathf.Clamp01(pozTime / 0.55f);
            float u = fall * fall;
            f.body = Quaternion.Slerp(Quaternion.identity, Quaternion.AngleAxis(-89f, Vector3.right), u);
            f.bodyOffset = new Vector3(0f, 0.12f * u, 0f);
            f.bodySharp = kind == 2 ? 6f : 40f;
            if (kind == 0)
            {
                float groan = Mathf.Sin(clock * 1.4f + seed);
                f.armL = new Arm(10f, 55f + 5f * groan, 40f, 0.5f, Vector3.forward);
                f.armR = new Arm(35f, 20f, 100f, 0.6f, new Vector3(-1f, 0.5f, 0.5f));
                f.hipL = 35f + 4f * groan;
                f.kneeL = 60f + 6f * groan;
                f.hipR = 8f;
                f.kneeR = 12f;
                f.headRoll += 14f;
                f.headPitch += 8f * groan;
                f.spineRoll += 4f * groan;
            }
            else if (kind == 1)
            {
                // ölü: iki kol gövde boyunca (ailesi düzeltmiş gibi), baş hafif yana düşmüş
                f.armL = new Arm(0f, 12f, 10f, 0.25f, Vector3.forward);
                f.armR = new Arm(0f, 15f, 14f, 0.25f, Vector3.forward);
                f.hipL = 4f;
                f.kneeL = 6f;
                f.hipR = 9f;
                f.kneeR = 14f;
                f.headRoll += 26f;
                f.footL = -10f;
                f.footR = -14f;
            }
            else if (kind == 2)
            {
                f.armL = new Arm(30f, 16f, 95f, 0.3f, new Vector3(1f, 0.4f, 0.4f));
                f.armR = new Arm(5f, 12f, 15f, 0.3f, Vector3.forward);
                f.hipL = 6f;
                f.kneeL = 10f;
                f.hipR = 14f;
                f.kneeR = 20f;
                f.headRoll += 20f;
                f.spinePitch += 1.2f * Mathf.Sin(clock * 1.1f);
            }
            else
            {
                // uyanık yatış: sırtüstü, bir kol başın altında, diğeri göğüste, tavana bakar
                float nefes = Mathf.Sin(clock * 1.3f + seed);
                f.armL = new Arm(150f, 40f, 150f, 0.4f, new Vector3(0f, 1f, -0.5f));
                f.armR = new Arm(24f, 8f, 118f, 0.35f, new Vector3(1f, 0f, 0.6f));
                f.hipL = 4f;
                f.kneeL = 8f;
                f.hipR = 28f;
                f.kneeR = 52f;
                f.headRoll += 4f;
                f.headPitch -= 6f;
                f.spinePitch += 1.0f * nefes;
            }
            f.pelvisOffset = Vector3.zero;
            f.pelvisYaw = 0f;
            f.pelvisRoll = 0f;
            f.spineYaw = 0f;
            f.headYaw = 0f;
        }

        private void DeathPose(ref PoseFrame f)
        {
            float saved = pozTime;
            if (poz == InsanPoz.Yok) LyingPose(ref f, enemy != null ? 0 : 1);
            pozTime = saved;
        }

        private void ApplyLook(ref PoseFrame f)
        {
            if (lookTarget == null && !lookPoint.HasValue) return;
            if (poz == InsanPoz.Tasinan || poz == InsanPoz.Yerde || poz == InsanPoz.Olu || poz == InsanPoz.Uyuyan || dead) return;
            Vector3 target = lookTarget != null ? lookTarget.position + Vector3.up * 1.5f : lookPoint.Value;
            Vector3 from = head.t.position;
            Vector3 d = Quaternion.Inverse(BodyRotation) * (target - from);
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            yaw = Mathf.Clamp(yaw, -75f, 75f);
            pitch = Mathf.Clamp(pitch, -55f, 40f);
            f.spineYaw += yaw * 0.3f;
            f.headYaw = Mathf.Lerp(f.headYaw, yaw * 0.7f, 0.9f);
            f.headPitch = Mathf.Lerp(f.headPitch, pitch, 0.8f);
        }

        private static float Ease(float t) { t = Mathf.Clamp01(t); return 1f - (1f - t) * (1f - t); }
        private static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
    }
}
