using UnityEngine;

public class VRJogWheel : MonoBehaviour
{
    private struct AngleSample
    {
        public float delta;
        public float dt;
    }

    [Header("Связь с декой")]
    public DJDeck deck;

    [Header("Визуальная скорость без руки")]
    [Tooltip("Град/сек на обычном темпе. 80 = спокойно для компактного джога, 200 = винил 33 об/мин")]
    public float visualSpinSpeed = 80f;

    [Header("Настройки скретча рукой")]
    [Tooltip("Скорость вращения руки (град/сек), равная обычной скорости трека 1.0x")]
    public float degreesPerSecForNormalSpeed = 120f;
    [Tooltip("Множитель чувствительности скретча")]
    public float scratchSensitivity = 1f;
    [Tooltip("Максимальный pitch при быстром скретче вперёд и назад")]
    public float maxScratchPitch = 2.5f;
    [Tooltip("Ниже этой скорости (град/сек) рука просто держит пластинку на паузе")]
    public float holdDeadzoneDegPerSec = 8f;

    [Header("Направление оси Z")]
    [Tooltip("Если без руки диск крутится ПРОТИВ часовой — переключи эту галочку")]
    public bool clockwiseIsNegativeZ = false;

    private const int SampleBufferSize = 4;
    private readonly AngleSample[] samples = new AngleSample[SampleBufferSize];
    private int sampleIndex;
    private int sampleCount;

    private int activeGrabs;
    private Quaternion lastLocalRotation;
    private float smoothedScratchPitch;

    private bool IsGrabbed => activeGrabs > 0;

    private void Awake()
    {
        lastLocalRotation = transform.localRotation;
    }

    private void OnDisable()
    {
        if (IsGrabbed)
        {
            activeGrabs = 0;
            if (deck != null) deck.SetScratch(false);
        }
    }

    private void LateUpdate()
    {
        if (deck == null) return;

        float dir = clockwiseIsNegativeZ ? -1f : 1f;

        if (IsGrabbed)
        {
            float signedDelta = GetSignedDeltaZ(lastLocalRotation, transform.localRotation);
            lastLocalRotation = transform.localRotation;

            float dt = Time.deltaTime;
            if (dt > 0.0001f)
            {
                samples[sampleIndex] = new AngleSample { delta = signedDelta, dt = dt };
                sampleIndex = (sampleIndex + 1) % SampleBufferSize;
                if (sampleCount < SampleBufferSize) sampleCount++;

                float totalDelta = 0f;
                float totalDt = 0f;
                for (int i = 0; i < sampleCount; i++)
                {
                    totalDelta += samples[i].delta;
                    totalDt += samples[i].dt;
                }

                float angularSpeed = totalDt > 0.0001f ? (totalDelta / totalDt) * dir : 0f;
                float targetPitch = 0f;

                if (Mathf.Abs(angularSpeed) >= holdDeadzoneDegPerSec)
                {
                    targetPitch = (angularSpeed / Mathf.Max(1f, degreesPerSecForNormalSpeed)) * scratchSensitivity;
                    targetPitch = Mathf.Clamp(targetPitch, -maxScratchPitch, maxScratchPitch);
                }

                float smooth = 1f - Mathf.Exp(-25f * dt);
                smoothedScratchPitch = Mathf.Lerp(smoothedScratchPitch, targetPitch, smooth);
                deck.SetScratch(true, smoothedScratchPitch);
            }
        }
        else
        {
            if (deck.isPlaying)
            {
                float speed = visualSpinSpeed * deck.CurrentPitch * dir;
                transform.Rotate(0f, 0f, speed * Time.deltaTime, Space.Self);
            }
            lastLocalRotation = transform.localRotation;
        }
    }

    private static float GetSignedDeltaZ(Quaternion from, Quaternion to)
    {
        Quaternion delta = Quaternion.Inverse(from) * to;
        if (delta.w < 0f)
        {
            delta.z = -delta.z;
            delta.w = -delta.w;
        }
        return 2f * Mathf.Atan2(delta.z, delta.w) * Mathf.Rad2Deg;
    }

    private void ClearSamples()
    {
        sampleIndex = 0;
        sampleCount = 0;
    }

    public void OnGrabStart()
    {
        activeGrabs++;
        ClearSamples();
        lastLocalRotation = transform.localRotation;
        smoothedScratchPitch = 0f;

        if (deck != null) deck.SetScratch(true, 0f);
    }

    public void OnGrabEnd()
    {
        activeGrabs = Mathf.Max(0, activeGrabs - 1);

        if (!IsGrabbed && deck != null)
        {
            ClearSamples();
            deck.SetScratch(false);
        }
    }
}