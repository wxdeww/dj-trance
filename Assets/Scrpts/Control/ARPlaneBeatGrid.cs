using UnityEngine;
using UnityEngine.XR.ARFoundation;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

public class ARPlaneBeatGrid : MonoBehaviour
{
    [Header("Материал и центр волны")]
    [SerializeField] private Material gridMaterial;
    [SerializeField] private Transform waveOrigin;

    [Header("Скрытие сетки внутри 3D-туннеля")]
    [SerializeField] private ARPlaneManager planeManager;
    [SerializeField] private GameObject psychedelicRoomRoot;

    [Header("Реакция на бас")]
    [Range(1f, 60f)] public float bassSensitivity = 25f;
    [Range(2f, 20f)] public float smoothSpeed = 10f;
    [Range(0f, 0.5f)] public float idleGlow = 0.15f;
    public float colorCycleSpeed = 0.2f;

    [Header("Палитра цветов")]
    public Color[] neonColors = new Color[]
    {
        new Color(0.0f, 0.95f, 1.0f, 0.75f),
        new Color(1.0f, 0.16f, 0.55f, 0.75f),
        new Color(0.62f, 0.25f, 1.0f, 0.75f),
        new Color(1.0f, 0.55f, 0.0f, 0.75f)
    };

    private static readonly int PulseId = Shader.PropertyToID("_Pulse");
    private static readonly int GridColorId = Shader.PropertyToID("_GridColor");
    private static readonly int OriginPosId = Shader.PropertyToID("_OriginPos");

    private const string ScenePermission = "com.oculus.permission.USE_SCENE";
    private readonly float[] spectrum = new float[256];
    private float currentPulse;
    private float colorPhase;
    private bool lastRoomActive;
    private float visibilityCheckTimer;
    private volatile bool enablePlanesOnMainThread;

    private void Start()
    {
        RequestScenePermissionAndStartPlanes();
    }

    private void RequestScenePermissionAndStartPlanes()
    {
        if (planeManager == null)
            return;

#if UNITY_ANDROID && !UNITY_EDITOR
        if (Permission.HasUserAuthorizedPermission(ScenePermission))
        {
            RestartPlaneManager();
        }
        else
        {
            planeManager.enabled = false;
            var callbacks = new PermissionCallbacks();
            callbacks.PermissionGranted += _ => enablePlanesOnMainThread = true;
            Permission.RequestUserPermission(ScenePermission, callbacks);
        }
#endif
    }

    private void RestartPlaneManager()
    {
        if (planeManager == null)
            return;

        planeManager.enabled = false;
        planeManager.enabled = true;
    }

    private void Update()
    {
        if (enablePlanesOnMainThread)
        {
            enablePlanesOnMainThread = false;
            RestartPlaneManager();
        }

        SyncPlanesVisibilityWithTunnel();

        if (gridMaterial == null)
            return;

        AudioListener.GetSpectrumData(spectrum, 0, FFTWindow.Triangle);

        float bassSum = 0f;
        for (int i = 0; i <= 3; i++)
            bassSum += spectrum[i];

        float targetPulse = Mathf.Clamp01(idleGlow + bassSum * bassSensitivity);
        float speed = targetPulse > currentPulse ? smoothSpeed * 2.5f : smoothSpeed;
        currentPulse = Mathf.Lerp(currentPulse, targetPulse, Time.deltaTime * speed);

        gridMaterial.SetFloat(PulseId, currentPulse);

        if (waveOrigin != null)
            gridMaterial.SetVector(OriginPosId, waveOrigin.position);

        if (neonColors != null && neonColors.Length > 1)
        {
            colorPhase += Time.deltaTime * (colorCycleSpeed + currentPulse * 0.65f);
            float scaled = colorPhase % neonColors.Length;
            int idxA = Mathf.FloorToInt(scaled);
            int idxB = (idxA + 1) % neonColors.Length;
            float t = scaled - idxA;

            gridMaterial.SetColor(GridColorId, Color.Lerp(neonColors[idxA], neonColors[idxB], t));
        }
    }

    private void SyncPlanesVisibilityWithTunnel()
    {
        if (planeManager == null || psychedelicRoomRoot == null)
            return;

        bool roomActive = psychedelicRoomRoot.activeInHierarchy;
        visibilityCheckTimer -= Time.deltaTime;

        if (roomActive != lastRoomActive || (roomActive && visibilityCheckTimer <= 0f))
        {
            lastRoomActive = roomActive;
            visibilityCheckTimer = 0.25f;

            bool showGrid = !roomActive;
            foreach (ARPlane plane in planeManager.trackables)
            {
                if (plane == null)
                    continue;

                if (plane.TryGetComponent(out ARPlaneMeshVisualizer visualizer))
                    visualizer.enabled = showGrid;

                if (plane.TryGetComponent(out MeshRenderer mr))
                    mr.enabled = showGrid;
            }
        }
    }

    private void OnDestroy()
    {
        if (gridMaterial != null)
            gridMaterial.SetFloat(PulseId, 0.2f);
    }
}