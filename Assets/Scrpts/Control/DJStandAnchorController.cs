using System.Collections;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class DJStandAnchorController : MonoBehaviour
{
    [Header("Ссылки AR Foundation")]
    [SerializeField] private ARAnchorManager anchorManager;
    [SerializeField] private ARPlaneManager planeManager;
    [SerializeField] private Transform centerEyeCamera;

    [Header("Объект диджейской стойки")]
    [SerializeField] private Transform djStandRoot;

    [Header("Параметры калибровки")]
    [Tooltip("Расстояние от тебя до пульта (в метрах)")]
    public float distanceFromPlayer = 0.75f;
    [Tooltip("Высота парящего пульта над реальным полом (0.95 = уровень пояса)")]
    public float standHeightAboveFloor = 0.95f;
    [Tooltip("Запасной отступ вниз от глаз, если пол ещё не отсканирован")]
    public float fallbackBelowEyes = 0.55f;
    [Tooltip("Подправляет поворот пульта: 0, 90, -90 или 180 если встал боком/задом")]
    [Range(-180f, 180f)] public float yawOffsetDegrees = 0f;
    [Tooltip("Автоматически закреплять пульт якорем после запуска")]
    public bool anchorOnStart = true;
    [Tooltip("Переносить пульт перед собой при удержании кнопки Meta")]
    public bool recalibrateOnMetaGesture = true;

    private ARAnchor currentAnchor;
    private bool isAnchoring;
    private float lastRecenterTime = -10f;

    private void Awake()
    {
        if (centerEyeCamera == null && Camera.main != null)
            centerEyeCamera = Camera.main.transform;
    }

    private void Start()
    {
        if (OVRManager.display != null)
            OVRManager.display.RecenteredPose += OnMetaRecentered;

        if (anchorOnStart && djStandRoot != null)
            StartCoroutine(AnchorInitialPoseRoutine());
    }

    private IEnumerator AnchorInitialPoseRoutine()
    {
        yield return new WaitForSeconds(1.5f);

        if (djStandRoot != null)
        {
            Pose initialPose = new Pose(djStandRoot.position, djStandRoot.rotation);
            AttachToNewAnchorAsync(initialPose);
        }
    }

    private void OnMetaRecentered()
    {
        if (!recalibrateOnMetaGesture)
            return;

        if (Time.timeSinceLevelLoad < 1.5f || Time.unscaledTime - lastRecenterTime < 0.5f)
            return;

        lastRecenterTime = Time.unscaledTime;
        RecalibrateStand();
    }

    public void RecalibrateStand()
    {
        if (djStandRoot == null || centerEyeCamera == null || isAnchoring)
            return;

        Vector3 flatForward = centerEyeCamera.forward;
        flatForward.y = 0f;
        if (flatForward.sqrMagnitude < 0.001f)
            flatForward = Vector3.forward;
        flatForward.Normalize();

        Vector3 targetPosition = centerEyeCamera.position + flatForward * distanceFromPlayer;

        if (TryGetFloorHeight(out float floorY))
        {
            targetPosition.y = floorY + standHeightAboveFloor;
        }
        else
        {
            targetPosition.y = centerEyeCamera.position.y - fallbackBelowEyes;
        }

        Quaternion targetRotation = Quaternion.LookRotation(flatForward, Vector3.up)
                                    * Quaternion.Euler(0f, yawOffsetDegrees, 0f);

        ReleaseCurrentAnchor();
        djStandRoot.SetPositionAndRotation(targetPosition, targetRotation);
        AttachToNewAnchorAsync(new Pose(targetPosition, targetRotation));
    }

    private bool TryGetFloorHeight(out float lowestFloorY)
    {
        lowestFloorY = float.MaxValue;
        if (planeManager == null)
            return false;

        bool found = false;
        float maxAllowedFloorY = centerEyeCamera.position.y - 0.6f;

        foreach (ARPlane plane in planeManager.trackables)
        {
            if (plane == null || !plane.gameObject.activeInHierarchy)
                continue;

            if (plane.alignment != PlaneAlignment.HorizontalUp)
                continue;

            float y = plane.center.y;
            if (y > maxAllowedFloorY)
                continue;

            if (y < lowestFloorY)
            {
                lowestFloorY = y;
                found = true;
            }
        }

        return found;
    }

    private async void AttachToNewAnchorAsync(Pose pose)
    {
        if (anchorManager == null || !anchorManager.enabled || anchorManager.subsystem == null)
            return;

        isAnchoring = true;
        try
        {
            ReleaseCurrentAnchor();

            var result = await anchorManager.TryAddAnchorAsync(pose);

            if (this == null || djStandRoot == null)
                return;

            if (result.status.IsSuccess() && result.value != null)
            {
                currentAnchor = result.value;
                djStandRoot.SetParent(currentAnchor.transform, true);
            }
        }
        finally
        {
            isAnchoring = false;
        }
    }

    private void ReleaseCurrentAnchor()
    {
        if (currentAnchor == null)
            return;

        if (djStandRoot != null && djStandRoot.parent == currentAnchor.transform)
            djStandRoot.SetParent(null, true);

        Destroy(currentAnchor.gameObject);
        currentAnchor = null;
    }

    private void OnDestroy()
    {
        if (OVRManager.display != null)
            OVRManager.display.RecenteredPose -= OnMetaRecentered;

        ReleaseCurrentAnchor();
    }
}