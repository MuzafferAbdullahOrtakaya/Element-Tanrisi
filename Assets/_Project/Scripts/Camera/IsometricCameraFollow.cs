// Dosya: Assets/_Project/Scripts/Camera/IsometricCameraFollow.cs
// Eklenecek obje: Sahnedeki "Main Camera" (Camera bileşeni olan obje)
// Görev: Oyuncuyu izometrik açıdan yumuşak takip eder; ileri bakma, ölü bölge,
// sahne sınırı, fare tekerleğiyle yakınlaştırma ve kamera sarsıntısı içerir.
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Camera))]
[DisallowMultipleComponent]
public class IsometricCameraFollow : MonoBehaviour
{
    [Header("Hedef")]
    [Tooltip("Takip edilecek obje. Boşsa 'Player' etiketli obje aranır.")]
    [SerializeField] private Transform target;
    [Tooltip("Kameranın baktığı nokta için hedefe eklenen ofset. Y=1 karakterin bel/göğüs hizası.")]
    [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1f, 0f);

    [Header("Açı")]
    [Tooltip("Yere göre eğim. 30-35 klasik izometrik, 45-55 daha tepeden.")]
    [Range(20f, 80f)] [SerializeField] private float pitch = 40f;
    [Tooltip("Dünya Y ekseni etrafında dönüş. 45 klasik izometrik köşegen.")]
    [SerializeField] private float yaw = 45f;

    [Header("Projeksiyon")]
    [Tooltip("Açıksa ortografik, kapalıysa dar açılı perspektif.")]
    [SerializeField] private bool useOrthographic = false;
    [Tooltip("Perspektif modda görüş açısı. Düşük değer izometriğe yaklaşır.")]
    [Range(10f, 60f)] [SerializeField] private float fieldOfView = 20f;
    [Tooltip("Kameranın odak noktasına uzaklığı (metre).")]
    [SerializeField] private float distance = 28f;
    [Tooltip("Ortografik modda ekranın yarı yüksekliği (metre).")]
    [SerializeField] private float orthographicSize = 7f;
    [Tooltip("Uzak kırpma düzleminin odak noktasının ötesine ne kadar uzanacağı (metre).")]
    [SerializeField] private float farClipPadding = 30f;

    [Header("Yakınlaştırma (fare tekerleği)")]
    [SerializeField] private bool allowZoom = true;
    [Tooltip("Tekerleğin her tıkında yakınlaştırma oranı.")]
    [SerializeField] private float zoomStep = 0.1f;
    [SerializeField] private float minZoom = 0.75f;
    [SerializeField] private float maxZoom = 1.25f;
    [SerializeField] private float zoomSmoothTime = 0.15f;

    [Header("Takip")]
    [Tooltip("Kameranın hedefe yetişme süresi (sn). Küçük değer = sıkı takip.")]
    [SerializeField] private float followSmoothTime = 0.2f;
    [Tooltip("Bu yarıçap içindeki küçük hareketlerde kamera kıpırdamaz (metre).")]
    [SerializeField] private float deadZoneRadius = 0.2f;
    [Tooltip("Hareket yönünde ileri bakma mesafesi (metre).")]
    [SerializeField] private float lookAheadDistance = 1.5f;
    [Tooltip("Bu hızda (m/sn) ileri bakma tam değerine ulaşır.")]
    [SerializeField] private float lookAheadFullSpeed = 5f;
    [SerializeField] private float lookAheadSmoothTime = 0.5f;

    [Header("Sahne sınırları")]
    [SerializeField] private bool useBounds = false;
    [Tooltip("Odak noktasının gidebileceği en küçük X ve Z.")]
    [SerializeField] private Vector2 boundsMinXZ = new Vector2(-50f, -50f);
    [Tooltip("Odak noktasının gidebileceği en büyük X ve Z.")]
    [SerializeField] private Vector2 boundsMaxXZ = new Vector2(50f, 50f);

    [Header("Sarsıntı")]
    [SerializeField] private float shakeMaxOffset = 0.25f;
    [SerializeField] private float shakeFrequency = 20f;
    [SerializeField] private float shakeDecayPerSecond = 1.5f;

    private Camera cam;
    private Vector3 focusPoint;
    private Vector3 focusVelocity;
    private Vector3 lookAhead;
    private Vector3 lookAheadVelocity;
    private Vector3 lastTargetPosition;
    private float zoom = 1f;
    private float zoomTarget = 1f;
    private float zoomVelocity;
    private float shakeTrauma;
    private float shakeSeed;

    public Transform Target => target;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        shakeSeed = Random.value * 100f;

        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                target = player.transform;
            }
            else
            {
                Debug.LogWarning("IsometricCameraFollow: Hedef atanmadı ve 'Player' etiketli obje bulunamadı.", this);
            }
        }
    }

    private void Start()
    {
        ApplyProjection();
        SnapToTarget();
    }

    private void LateUpdate()
    {
        if (target == null) return;

        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        UpdateZoom(dt);
        UpdateLookAhead(dt);
        UpdateFocus(dt);
        ApplyProjection();
        ApplyTransform(UpdateShake(dt));
    }

    /// <summary>Takip edilen objeyi değiştirir (ör. ara sahnede başka karaktere geçiş).</summary>
    public void SetTarget(Transform newTarget, bool snap)
    {
        target = newTarget;
        if (target == null) return;

        if (snap)
        {
            SnapToTarget();
        }
        else
        {
            lastTargetPosition = target.position;
        }
    }

    /// <summary>Kamerayı yumuşatma olmadan hedefe ışınlar (sahne başı, ışınlanma sonrası).</summary>
    [ContextMenu("Hedefe hizala")]
    public void SnapToTarget()
    {
        if (cam == null) cam = GetComponent<Camera>();
        if (target == null) return;

        lastTargetPosition = target.position;
        lookAhead = Vector3.zero;
        lookAheadVelocity = Vector3.zero;
        focusVelocity = Vector3.zero;
        focusPoint = ClampToBounds(target.position + targetOffset);

        ApplyProjection();
        ApplyTransform(Vector3.zero);
    }

    /// <summary>Ara sahnede yakınlaştırma (1 normal, 0.5 iki kat yakın). Oyuncu tekerleği yine 0.75-1.25 arasında çalışır.</summary>
    public void SetZoomTarget(float value)
    {
        zoomTarget = Mathf.Clamp(value, 0.3f, 1.6f);
    }

    /// <summary>Kamera sarsıntısı ekler. 0.2 hafif, 0.5 orta, 1 en güçlü.</summary>
    public void AddShake(float amount)
    {
        shakeTrauma = Mathf.Clamp01(shakeTrauma + amount);
    }

    private void UpdateZoom(float dt)
    {
        if (allowZoom)
        {
            float scroll = ReadScroll();
            if (Mathf.Abs(scroll) > 0.01f)
            {
                // Tekerlek ileri = yakınlaş (oran küçülür).
                zoomTarget = Mathf.Clamp(Mathf.Clamp(zoomTarget, minZoom, maxZoom) - Mathf.Sign(scroll) * zoomStep, minZoom, maxZoom);
            }
        }

        zoom = Mathf.SmoothDamp(zoom, zoomTarget, ref zoomVelocity, zoomSmoothTime, Mathf.Infinity, dt);
    }

    private void UpdateLookAhead(float dt)
    {
        Vector3 velocity = (target.position - lastTargetPosition) / dt;
        lastTargetPosition = target.position;
        velocity.y = 0f;

        Vector3 desired = Vector3.zero;
        float speed = velocity.magnitude;
        if (speed > 0.1f)
        {
            float t = Mathf.Clamp01(speed / Mathf.Max(lookAheadFullSpeed, 0.01f));
            desired = velocity / speed * (lookAheadDistance * t);
        }

        lookAhead = Vector3.SmoothDamp(lookAhead, desired, ref lookAheadVelocity, lookAheadSmoothTime, Mathf.Infinity, dt);
    }

    private void UpdateFocus(float dt)
    {
        Vector3 desired = target.position + targetOffset + lookAhead;

        // Ölü bölge: yatay düzlemde küçük sapmaları yok say.
        Vector3 planar = desired - focusPoint;
        planar.y = 0f;
        float planarDistance = planar.magnitude;
        if (planarDistance <= deadZoneRadius)
        {
            desired.x = focusPoint.x;
            desired.z = focusPoint.z;
        }
        else
        {
            desired -= planar / planarDistance * deadZoneRadius;
        }

        desired = ClampToBounds(desired);
        focusPoint = Vector3.SmoothDamp(focusPoint, desired, ref focusVelocity, followSmoothTime, Mathf.Infinity, dt);
    }

    private Vector3 UpdateShake(float dt)
    {
        if (shakeTrauma <= 0f) return Vector3.zero;

        float strength = shakeTrauma * shakeTrauma * shakeMaxOffset;
        float time = Time.time * shakeFrequency;
        Vector3 localOffset = new Vector3(
            Mathf.PerlinNoise(shakeSeed, time) * 2f - 1f,
            Mathf.PerlinNoise(shakeSeed + 10f, time) * 2f - 1f,
            0f) * strength;

        shakeTrauma = Mathf.Max(0f, shakeTrauma - shakeDecayPerSecond * dt);

        // Sarsıntı ekran düzleminde olsun diye kamera yönüne çevrilir.
        return Quaternion.Euler(pitch, yaw, 0f) * localOffset;
    }

    private float CurrentDistance()
    {
        // Ortografikte yakınlaştırma Size ile yapılır, uzaklık sabit kalır.
        return useOrthographic ? distance : distance * zoom;
    }

    private void ApplyProjection()
    {
        if (cam == null) return;

        cam.orthographic = useOrthographic;
        if (useOrthographic)
        {
            cam.orthographicSize = orthographicSize * zoom;
        }
        else
        {
            cam.fieldOfView = fieldOfView;
        }

        cam.nearClipPlane = 1f;
        cam.farClipPlane = CurrentDistance() + farClipPadding;
    }

    private void ApplyTransform(Vector3 shakeOffset)
    {
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 position = focusPoint - rotation * Vector3.forward * CurrentDistance() + shakeOffset;
        transform.SetPositionAndRotation(position, rotation);
    }

    private Vector3 ClampToBounds(Vector3 point)
    {
        if (!useBounds) return point;

        point.x = Mathf.Clamp(point.x, boundsMinXZ.x, boundsMaxXZ.x);
        point.z = Mathf.Clamp(point.z, boundsMinXZ.y, boundsMaxXZ.y);
        return point;
    }

    private static float ReadScroll()
    {
#if ENABLE_INPUT_SYSTEM
        Mouse mouse = Mouse.current;
        return mouse != null ? mouse.scroll.ReadValue().y : 0f;
#else
        return Input.mouseScrollDelta.y;
#endif
    }

    private void OnValidate()
    {
        distance = Mathf.Max(1f, distance);
        orthographicSize = Mathf.Max(0.5f, orthographicSize);
        minZoom = Mathf.Max(0.1f, minZoom);
        maxZoom = Mathf.Max(minZoom, maxZoom);
        deadZoneRadius = Mathf.Max(0f, deadZoneRadius);
        followSmoothTime = Mathf.Max(0.01f, followSmoothTime);

        if (cam == null) cam = GetComponent<Camera>();
        ApplyProjection();
    }

    private void OnDrawGizmosSelected()
    {
        if (!useBounds) return;

        Gizmos.color = Color.cyan;
        Vector3 center = new Vector3(
            (boundsMinXZ.x + boundsMaxXZ.x) * 0.5f,
            0f,
            (boundsMinXZ.y + boundsMaxXZ.y) * 0.5f);
        Vector3 size = new Vector3(
            boundsMaxXZ.x - boundsMinXZ.x,
            0.1f,
            boundsMaxXZ.y - boundsMinXZ.y);
        Gizmos.DrawWireCube(center, size);
    }
}
