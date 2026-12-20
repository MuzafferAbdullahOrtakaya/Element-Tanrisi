// Dosya: Assets/_Project/Scripts/Visuals/ProceduralHumanoid.cs
// Eklenecek obje: Player ve her insan düşmanın kök objesi. Model, kökün altındaki "Gorsel" objesindedir.
// Görev: Animasyon dosyası olmadan modeli kodla canlandırır. Parçaları ADLARIYLA bulur:
//   Govde, Kafa, Kol_R, Kol_L, Bacak_R, Bacak_L, Pelerin, Kilic (+ KilicUcu'ndaki TrailRenderer).
// Oynattıkları: yürüme/koşma, nefes, pelerin salınımı, 3'lü kılıç kombosu, düşmanın silah kaldırıp
// indirmesi, darbe alma, kaçınma, element kullanma ve ölüm (geriye düşüp yere gömülme).
// Yusuf'un rig'li modeli ve Animator gelince bu bileşen kaldırılır; oyun kodu değişmez.
using UnityEngine;

namespace GameCore
{
    [DefaultExecutionOrder(50)]
    [DisallowMultipleComponent]
    public class ProceduralHumanoid : MonoBehaviour
    {
        private enum Act { None, Swing, WindUp, Strike, Cast, Dodge }

        private sealed class Part
        {
            public Transform t;
            public Quaternion baseLocal;
            public Quaternion toChar;
            public Quaternion fromChar;
            public Quaternion current = Quaternion.identity;
        }

        private struct SwingPose
        {
            public Vector3 windArm, windSword, endArm, endSword;
            public float windYaw, endYaw, windPitch, endPitch;

            public SwingPose(Vector3 windArm, Vector3 windSword, Vector3 endArm, Vector3 endSword,
                             float windYaw, float endYaw, float windPitch, float endPitch)
            {
                this.windArm = windArm.normalized;
                this.windSword = windSword.normalized;
                this.endArm = endArm.normalized;
                this.endSword = endSword.normalized;
                this.windYaw = windYaw;
                this.endYaw = endYaw;
                this.windPitch = windPitch;
                this.endPitch = endPitch;
            }
        }

        // Yönler karakterin kendi ekseninde: +x sağ, +y yukarı, +z ileri.
        private static readonly SwingPose[] PlayerSwings =
        {
            // 1: sağdan sola yatay
            new SwingPose(new Vector3(0.85f, 0.15f, -0.4f), new Vector3(0.1f, 0.25f, -1f),
                          new Vector3(-0.55f, 0f, 0.85f), new Vector3(-1f, 0.1f, 0.25f), 30f, -35f, -3f, 8f),
            // 2: soldan sağa, hafif yükselen
            new SwingPose(new Vector3(-0.55f, 0.45f, 0.45f), new Vector3(-0.2f, 1f, 0f),
                          new Vector3(0.9f, -0.15f, 0.45f), new Vector3(1f, 0.2f, 0.3f), -35f, 30f, 0f, 6f),
            // 3: tepeden indirme (ağır)
            new SwingPose(new Vector3(0.15f, 0.95f, -0.3f), new Vector3(0f, 0.2f, -1f),
                          new Vector3(0.05f, -0.55f, 0.85f), new Vector3(0f, -1f, 0.35f), 10f, 0f, -12f, 22f)
        };

        private static readonly SwingPose EnemyChop =
            new SwingPose(new Vector3(0.2f, 0.95f, -0.25f), new Vector3(0f, 0.3f, -1f),
                          new Vector3(0.05f, -0.5f, 0.85f), new Vector3(0f, -1f, 0.4f), 15f, -5f, -10f, 18f);

        private const float TwoPi = Mathf.PI * 2f;
        private const float WindEnd = 0.3f;
        private const float StrikeEnd = 0.58f;
        private const float HitDuration = 0.3f;

        [Tooltip("FBX modelinin kökü. Boşsa 'Gorsel' çocuğunun ilk çocuğu kullanılır.")]
        [SerializeField] private Transform modelRoot;
        [Tooltip("Kılıç ucundaki iz. Boşsa modelde KilicUcu altında aranır.")]
        [SerializeField] private TrailRenderer swordTrail;
        [Tooltip("Pozlar arası yumuşatma. Büyük = sert ve hızlı.")]
        [SerializeField] private float poseSharpness = 35f;

        [Header("Yürüme / koşma")]
        [SerializeField] private float walkSpeed = 3.5f;
        [SerializeField] private float runSpeed = 6f;
        [SerializeField] private float strideWalk = 1.7f;
        [SerializeField] private float strideRun = 2.4f;
        [SerializeField] private float legSwingWalk = 28f;
        [SerializeField] private float legSwingRun = 44f;
        [SerializeField] private float armSwingWalk = 18f;
        [SerializeField] private float armSwingRun = 36f;
        [SerializeField] private float bobHeight = 0.05f;
        [SerializeField] private float runLean = 12f;

        [Header("Kılıç")]
        [Tooltip("Dururken kılıcın aşağı eğimi (derece).")]
        [SerializeField] private float swordRestTilt = 55f;
        [SerializeField] private float swordAttackTilt = 30f;

        [Header("Ölüm")]
        [Tooltip("Düşmanlar için açık: ölünce bir süre sonra yere gömülür.")]
        [SerializeField] private bool sinkAfterDeath = true;
        [SerializeField] private float sinkDelay = 2.2f;
        [SerializeField] private float sinkDepth = 0.7f;

        private Part govde, kafa, kolR, kolL, bacakR, bacakL, pelerin, kilic;
        private Vector3 modelRelPos;
        private Quaternion modelRelRot;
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

        private Act act;
        private float actTime;
        private float actDuration;
        private int swingIndex;
        private float hitTimer;
        private bool dead;
        private float deathTime;
        private float deathSide;

        private void Awake()
        {
            melee = GetComponent<PlayerMeleeAttack>();
            motor = GetComponent<PlayerMotor>();
            powers = GetComponent<PlayerElementPowers>();
            enemy = GetComponent<SimpleEnemy>();
            health = GetComponent<Health>();
            Bind();
        }

        private void OnEnable()
        {
            if (melee != null) melee.Swung += OnSwung;
            if (motor != null) motor.Dodged += OnDodged;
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
            if (motor != null) motor.Dodged -= OnDodged;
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

        // ------------------------------------------------------------ bağlama

        private void Bind()
        {
            if (modelRoot == null)
            {
                Transform holder = transform.Find("Gorsel");
                if (holder != null && holder.childCount > 0) modelRoot = holder.GetChild(0);
            }
            if (modelRoot == null)
            {
                Debug.LogWarning("ProceduralHumanoid: model bulunamadı ('Gorsel' altında olmalı).", this);
                return;
            }

            RebuildHierarchy();
            modelRelPos = transform.InverseTransformPoint(modelRoot.position);
            modelRelRot = Quaternion.Inverse(transform.rotation) * modelRoot.rotation;

            govde = BindPart("Govde");
            kafa = BindPart("Kafa");
            kolR = BindPart("Kol_R");
            kolL = BindPart("Kol_L");
            bacakR = BindPart("Bacak_R");
            bacakL = BindPart("Bacak_L");
            pelerin = BindPart("Pelerin");
            kilic = BindPart("Kilic");

            if (swordTrail == null)
            {
                Transform tip = FindDeep(modelRoot, "KilicUcu");
                if (tip != null) swordTrail = tip.GetComponent<TrailRenderer>();
            }
            if (swordTrail != null) swordTrail.emitting = false;

            lastPosition = transform.position;
            bound = true;
        }

        // Blender'dan parçalar tek seviye (hepsi köke bağlı) gelir; FBX "Apply Transform" iç içe parçaları
        // bozduğu için böyle dışa aktarılıyor. Oyun başında eklem hiyerarşisini burada geri kurarız:
        // gövde eğilince baş, kollar ve pelerin onunla birlikte hareket eder.
        private static readonly string[,] PartParents =
        {
            { "Kafa", "Govde" }, { "Pelerin", "Govde" }, { "Omuzluk", "Govde" }, { "Etek", "Govde" },
            { "Kol_R", "Govde" }, { "Kol_L", "Govde" },
            { "Migfer", "Kafa" }, { "Sorguc", "Kafa" }, { "Gozler", "Kafa" }, { "Kukuleta", "Kafa" },
            { "Tozluk_R", "Bacak_R" }, { "Ayak_R", "Bacak_R" }, { "Tozluk_L", "Bacak_L" }, { "Ayak_L", "Bacak_L" },
            { "Kilic", "Kol_R" }, { "Kabza", "Kilic" }, { "KilicUcu", "Kilic" }
        };

        private void RebuildHierarchy()
        {
            for (int i = 0; i < PartParents.GetLength(0); i++)
            {
                Transform child = FindDeep(modelRoot, PartParents[i, 0]);
                Transform parent = FindDeep(modelRoot, PartParents[i, 1]);
                if (child == null || parent == null || child.parent == parent) continue;
                child.SetParent(parent, true);
            }
        }

        private Part BindPart(string partName)
        {
            Part p = new Part();
            p.t = FindDeep(modelRoot, partName);
            if (p.t == null) return p;
            p.baseLocal = p.t.localRotation;
            Quaternion parentRotation = p.t.parent != null ? p.t.parent.rotation : Quaternion.identity;
            // Ebeveynin bağlama anındaki yönü, karakter ekseninde.
            p.toChar = Quaternion.Inverse(transform.rotation) * parentRotation;
            p.fromChar = Quaternion.Inverse(p.toChar);
            return p;
        }

        private static Transform FindDeep(Transform root, string partName)
        {
            if (root.name == partName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDeep(root.GetChild(i), partName);
                if (found != null) return found;
            }
            return null;
        }

        // ------------------------------------------------------------ olaylar

        private void OnSwung(int index, float duration)
        {
            StartAct(Act.Swing, duration);
            swingIndex = index;
        }

        private void OnDodged()
        {
            StartAct(Act.Dodge, 0.32f);
        }

        private void OnCast(ElementType element)
        {
            StartAct(Act.Cast, 0.5f);
        }

        private void OnWindUp(float duration)
        {
            StartAct(Act.WindUp, Mathf.Max(0.05f, duration));
        }

        private void OnStruck()
        {
            StartAct(Act.Strike, 0.45f);
        }

        private void OnDamaged(DamageInfo info)
        {
            hitTimer = HitDuration;
            // Düşmanın hazırlığı bozulur.
            if (enemy != null && (act == Act.WindUp || act == Act.Strike)) act = Act.None;
        }

        private void OnDied()
        {
            dead = true;
            deathTime = 0f;
            act = Act.None;
            deathSide = Random.value < 0.5f ? -1f : 1f;
            if (swordTrail != null) swordTrail.emitting = false;
        }

        private void StartAct(Act newAct, float duration)
        {
            if (dead) return;
            act = newAct;
            actTime = 0f;
            actDuration = duration;
        }

        // ------------------------------------------------------------ her kare

        private void LateUpdate()
        {
            if (!bound) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            clock += dt;

            Vector3 position = transform.position;
            Vector3 delta = position - lastPosition;
            delta.y = 0f;
            lastPosition = position;
            float rawSpeed = Mathf.Min(delta.magnitude / dt, 12f);
            speed = Mathf.Lerp(speed, rawSpeed, 1f - Mathf.Exp(-12f * dt));

            float k = 1f - Mathf.Exp(-poseSharpness * dt);

            if (dead)
            {
                UpdateDeath(dt, k);
                return;
            }

            bool dodging = act == Act.Dodge;
            float move01 = dodging ? 0f : Mathf.Clamp01(speed / Mathf.Max(walkSpeed, 0.01f));
            float run01 = dodging ? 0f : Mathf.Clamp01((speed - walkSpeed) / Mathf.Max(runSpeed - walkSpeed, 0.01f));
            if (!dodging)
            {
                float stride = Mathf.Lerp(strideWalk, strideRun, run01);
                phase = Mathf.Repeat(phase + speed / Mathf.Max(stride, 0.1f) * TwoPi * dt, TwoPi);
            }

            float s = Mathf.Sin(phase);
            float legAmp = Mathf.Lerp(legSwingWalk, legSwingRun, run01) * move01;
            float armAmp = Mathf.Lerp(armSwingWalk, armSwingRun, run01) * move01;
            float idle = 1f - move01;
            float breath = Mathf.Sin(clock * 1.8f);

            // Yürüme / bekleme pozu
            float torsoPitch = runLean * run01 + 3f * move01 + breath * 1.2f * idle;
            float torsoYaw = 0f;
            float headPitch = 0f;
            float bob = (Mathf.Abs(Mathf.Cos(phase)) - 1f) * bobHeight * move01 + breath * 0.006f * idle;
            float lean = 0f;
            float dip = 0f;
            Quaternion armRest = Quaternion.AngleAxis(-s * armAmp, Vector3.right) * Quaternion.AngleAxis(7f + breath * 1.5f * idle, Vector3.forward);
            Quaternion armLRest = Quaternion.AngleAxis(s * armAmp, Vector3.right) * Quaternion.AngleAxis(-7f - breath * 1.5f * idle, Vector3.forward);
            Quaternion armR = armRest;
            Quaternion armL = armLRest;
            float legR = s * legAmp;
            float legL = -s * legAmp;
            float swordTilt = swordRestTilt;
            bool trail = false;

            if (act != Act.None)
            {
                actTime += dt;
                float t = actDuration > 0f ? Mathf.Clamp01(actTime / actDuration) : 1f;
                switch (act)
                {
                    case Act.Swing:
                        PoseSwing(PlayerSwings[swingIndex % PlayerSwings.Length], t, armRest, ref armR, ref armL,
                                  ref torsoYaw, ref torsoPitch, ref lean, ref swordTilt, ref trail);
                        break;
                    case Act.WindUp:
                        PoseWindUp(t, armRest, ref armR, ref armL, ref torsoYaw, ref torsoPitch, ref swordTilt);
                        break;
                    case Act.Strike:
                        PoseStrike(t, armRest, ref armR, ref armL, ref torsoYaw, ref torsoPitch, ref lean, ref swordTilt, ref trail);
                        break;
                    case Act.Cast:
                        PoseCast(t, ref armR, ref armL, ref torsoPitch, ref dip);
                        break;
                    case Act.Dodge:
                        PoseDodge(t, ref armR, ref armL, ref legR, ref legL, ref torsoPitch, ref dip);
                        break;
                }

                // Hazırlık, vuruş gelene kadar tutulur (en fazla 1.5 sn fazladan).
                if (act == Act.WindUp)
                {
                    if (actTime > actDuration + 1.5f) act = Act.None;
                }
                else if (actTime >= actDuration)
                {
                    act = Act.None;
                }
            }

            // Darbe alma: gövde ve baş geriye savrulur, kollar açılır.
            if (hitTimer > 0f)
            {
                hitTimer -= dt;
                float h = Mathf.Clamp01(hitTimer / HitDuration);
                h *= h;
                torsoPitch -= 22f * h;
                headPitch -= 14f * h;
                armL = Quaternion.Slerp(armL, Quaternion.AngleAxis(-20f, Vector3.right) * Quaternion.AngleAxis(-35f, Vector3.forward), h * 0.6f);
                if (act == Act.None) armR = Quaternion.Slerp(armR, Quaternion.AngleAxis(-20f, Vector3.right) * Quaternion.AngleAxis(35f, Vector3.forward), h * 0.6f);
            }

            // Baş, gövde eğilse de ileri bakmaya çalışır.
            headPitch -= torsoPitch * 0.45f;

            Pose(govde, Quaternion.AngleAxis(torsoYaw, Vector3.up) * Quaternion.AngleAxis(torsoPitch, Vector3.right), k);
            Pose(kafa, Quaternion.AngleAxis(-torsoYaw * 0.5f, Vector3.up) * Quaternion.AngleAxis(headPitch, Vector3.right), k);
            Pose(kolR, armR, k);
            Pose(kolL, armL, k);
            Pose(bacakR, Quaternion.AngleAxis(legR, Vector3.right), k);
            Pose(bacakL, Quaternion.AngleAxis(legL, Vector3.right), k);
            Pose(kilic, Quaternion.AngleAxis(swordTilt, Vector3.right), k);

            float cape = 6f + 26f * move01 + 14f * run01 + Mathf.Sin(clock * 3.1f) * (2f + 3f * move01) + Mathf.Max(0f, torsoPitch) * 0.3f;
            Pose(pelerin, Quaternion.AngleAxis(cape, Vector3.right), k);

            SetModelOffset(new Vector3(0f, bob + dip, lean), Quaternion.identity);
            if (swordTrail != null && swordTrail.emitting != trail) swordTrail.emitting = trail;
        }

        // ------------------------------------------------------------ pozlar

        private void PoseSwing(SwingPose p, float t, Quaternion armRest, ref Quaternion armR, ref Quaternion armL,
                               ref float torsoYaw, ref float torsoPitch, ref float lean, ref float swordTilt, ref bool trail)
        {
            Quaternion balance = Quaternion.AngleAxis(-35f, Vector3.right) * Quaternion.AngleAxis(-25f, Vector3.forward);
            if (t < WindEnd)
            {
                float u = EaseOut(t / WindEnd);
                armR = Quaternion.Slerp(armRest, ArmFrame(p.windArm, p.windSword), u);
                armL = Quaternion.Slerp(armL, balance, u);
                torsoYaw = p.windYaw * u;
                torsoPitch += p.windPitch * u;
                swordTilt = Mathf.Lerp(swordRestTilt, swordAttackTilt, u);
            }
            else if (t < StrikeEnd)
            {
                float u = SmoothStep((t - WindEnd) / (StrikeEnd - WindEnd));
                armR = SwingFrame(p.windArm, p.windSword, p.endArm, p.endSword, u);
                armL = balance;
                torsoYaw = Mathf.Lerp(p.windYaw, p.endYaw, u);
                torsoPitch += Mathf.Lerp(p.windPitch, p.endPitch, u);
                swordTilt = swordAttackTilt;
                lean = Mathf.Sin(u * Mathf.PI * 0.5f) * 0.12f;
                trail = true;
            }
            else
            {
                float u = SmoothStep((t - StrikeEnd) / (1f - StrikeEnd));
                armR = Quaternion.Slerp(ArmFrame(p.endArm, p.endSword), armRest, u);
                armL = Quaternion.Slerp(balance, armL, u);
                torsoYaw = Mathf.Lerp(p.endYaw, 0f, u);
                torsoPitch += Mathf.Lerp(p.endPitch, 0f, u);
                swordTilt = Mathf.Lerp(swordAttackTilt, swordRestTilt, u);
                lean = (1f - u) * 0.12f;
                trail = u < 0.12f;
            }
        }

        private void PoseWindUp(float t, Quaternion armRest, ref Quaternion armR, ref Quaternion armL,
                                ref float torsoYaw, ref float torsoPitch, ref float swordTilt)
        {
            float u = EaseOut(t);
            SwingPose p = EnemyChop;
            armR = Quaternion.Slerp(armRest, ArmFrame(p.windArm, p.windSword), u);
            armL = Quaternion.Slerp(armL, Quaternion.AngleAxis(-30f, Vector3.right) * Quaternion.AngleAxis(-20f, Vector3.forward), u);
            torsoYaw = p.windYaw * u;
            torsoPitch += p.windPitch * u;
            swordTilt = Mathf.Lerp(swordRestTilt, swordAttackTilt, u);
            // Vurmadan hemen önce titreme: oyuncuya "şimdi kaç" uyarısı.
            if (t >= 1f) torsoPitch += Mathf.Sin(clock * 70f) * 1.5f;
        }

        private void PoseStrike(float t, Quaternion armRest, ref Quaternion armR, ref Quaternion armL,
                                ref float torsoYaw, ref float torsoPitch, ref float lean, ref float swordTilt, ref bool trail)
        {
            SwingPose p = EnemyChop;
            const float hitEnd = 0.3f;
            Quaternion balance = Quaternion.AngleAxis(-30f, Vector3.right) * Quaternion.AngleAxis(-20f, Vector3.forward);
            if (t < hitEnd)
            {
                float u = SmoothStep(t / hitEnd);
                armR = SwingFrame(p.windArm, p.windSword, p.endArm, p.endSword, u);
                armL = balance;
                torsoYaw = Mathf.Lerp(p.windYaw, p.endYaw, u);
                torsoPitch += Mathf.Lerp(p.windPitch, p.endPitch, u);
                swordTilt = swordAttackTilt;
                lean = Mathf.Sin(u * Mathf.PI * 0.5f) * 0.15f;
                trail = true;
            }
            else
            {
                float u = SmoothStep((t - hitEnd) / (1f - hitEnd));
                armR = Quaternion.Slerp(ArmFrame(p.endArm, p.endSword), armRest, u);
                armL = Quaternion.Slerp(balance, armL, u);
                torsoYaw = Mathf.Lerp(p.endYaw, 0f, u);
                torsoPitch += Mathf.Lerp(p.endPitch, 0f, u);
                swordTilt = Mathf.Lerp(swordAttackTilt, swordRestTilt, u);
                lean = (1f - u) * 0.15f;
            }
        }

        private void PoseCast(float t, ref Quaternion armR, ref Quaternion armL, ref float torsoPitch, ref float dip)
        {
            Quaternion upR = Quaternion.FromToRotation(Vector3.down, new Vector3(0.35f, 0.75f, 0.55f));
            Quaternion upL = Quaternion.FromToRotation(Vector3.down, new Vector3(-0.35f, 0.75f, 0.55f));
            Quaternion slamR = Quaternion.FromToRotation(Vector3.down, new Vector3(0.75f, -0.45f, 0.45f));
            Quaternion slamL = Quaternion.FromToRotation(Vector3.down, new Vector3(-0.75f, -0.45f, 0.45f));
            if (t < 0.3f)
            {
                float u = EaseOut(t / 0.3f);
                armR = Quaternion.Slerp(armR, upR, u);
                armL = Quaternion.Slerp(armL, upL, u);
                torsoPitch -= 8f * u;
            }
            else if (t < 0.45f)
            {
                float u = SmoothStep((t - 0.3f) / 0.15f);
                armR = Quaternion.Slerp(upR, slamR, u);
                armL = Quaternion.Slerp(upL, slamL, u);
                torsoPitch += Mathf.Lerp(-8f, 18f, u);
                dip = -0.12f * u;
            }
            else
            {
                float u = SmoothStep((t - 0.45f) / 0.55f);
                armR = Quaternion.Slerp(slamR, armR, u);
                armL = Quaternion.Slerp(slamL, armL, u);
                torsoPitch += 18f * (1f - u);
                dip = -0.12f * (1f - u);
            }
        }

        private void PoseDodge(float t, ref Quaternion armR, ref Quaternion armL, ref float legR, ref float legL,
                               ref float torsoPitch, ref float dip)
        {
            float e = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
            torsoPitch += 32f * e;
            dip = -0.28f * e;
            legR = Mathf.Lerp(legR, -40f, e);
            legL = Mathf.Lerp(legL, 25f, e);
            armR = Quaternion.Slerp(armR, Quaternion.AngleAxis(40f, Vector3.right) * Quaternion.AngleAxis(15f, Vector3.forward), e);
            armL = Quaternion.Slerp(armL, Quaternion.AngleAxis(40f, Vector3.right) * Quaternion.AngleAxis(-15f, Vector3.forward), e);
        }

        private void UpdateDeath(float dt, float k)
        {
            deathTime += dt;
            float fall = Mathf.Clamp01(deathTime / 0.55f);
            float f = fall * fall;
            float bounce = deathTime > 0.55f ? Mathf.Sin(Mathf.Clamp01((deathTime - 0.55f) / 0.25f) * Mathf.PI) * 4f : 0f;

            // Geriye doğru düşer (ayak bileğinden dönerek), hafif yana kayar.
            Quaternion fallRotation = Quaternion.AngleAxis(-84f * f + bounce, Vector3.right) * Quaternion.AngleAxis(deathSide * 10f * f, Vector3.forward);
            float y = 0.12f * f;
            if (sinkAfterDeath && deathTime > sinkDelay) y -= Mathf.Clamp01((deathTime - sinkDelay) / 1.5f) * sinkDepth;
            SetModelOffset(new Vector3(0f, y, 0f), fallRotation);

            Pose(govde, Quaternion.identity, k);
            Pose(kafa, Quaternion.AngleAxis(-15f * f, Vector3.right) * Quaternion.AngleAxis(deathSide * 20f * f, Vector3.up), k);
            Pose(kolR, Quaternion.AngleAxis(-25f * f, Vector3.right) * Quaternion.AngleAxis(60f * f, Vector3.forward), k);
            Pose(kolL, Quaternion.AngleAxis(-15f * f, Vector3.right) * Quaternion.AngleAxis(-55f * f, Vector3.forward), k);
            Pose(bacakR, Quaternion.AngleAxis(-12f * f, Vector3.right) * Quaternion.AngleAxis(6f * f, Vector3.forward), k);
            Pose(bacakL, Quaternion.AngleAxis(8f * f, Vector3.right) * Quaternion.AngleAxis(-6f * f, Vector3.forward), k);
            Pose(kilic, Quaternion.AngleAxis(swordRestTilt, Vector3.right), k);
            Pose(pelerin, Quaternion.AngleAxis(-40f * f, Vector3.right), k);
        }

        // ------------------------------------------------------------ yardımcılar

        private void Pose(Part p, Quaternion charSpace, float k)
        {
            if (p == null || p.t == null) return;
            p.current = Quaternion.Slerp(p.current, charSpace, k);
            p.t.localRotation = p.fromChar * p.current * p.toChar * p.baseLocal;
        }

        private void SetModelOffset(Vector3 offset, Quaternion rotation)
        {
            modelRoot.SetPositionAndRotation(transform.TransformPoint(modelRelPos + offset),
                                             transform.rotation * rotation * modelRelRot);
        }

        /// <summary>Kolun yönü (aşağıdan) ve kılıcın yönü (kola dik) verilerek kol dönüşü.</summary>
        private static Quaternion ArmFrame(Vector3 armDirection, Vector3 swordDirection)
        {
            Vector3 d = armDirection.normalized;
            Vector3 s = Vector3.ProjectOnPlane(swordDirection, d);
            if (s.sqrMagnitude < 0.0001f) s = Vector3.ProjectOnPlane(Vector3.forward, d);
            if (s.sqrMagnitude < 0.0001f) s = Vector3.ProjectOnPlane(Vector3.up, d);
            return Quaternion.LookRotation(s.normalized, -d);
        }

        private static Quaternion SwingFrame(Vector3 arm0, Vector3 sword0, Vector3 arm1, Vector3 sword1, float u)
        {
            return ArmFrame(Vector3.Slerp(arm0, arm1, u), Vector3.Slerp(sword0, sword1, u));
        }

        private static float EaseOut(float x)
        {
            x = Mathf.Clamp01(x);
            return 1f - (1f - x) * (1f - x);
        }

        private static float SmoothStep(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }
    }
}
