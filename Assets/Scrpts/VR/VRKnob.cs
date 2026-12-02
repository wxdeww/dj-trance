using UnityEngine;
using UnityEngine.Events;

public class VRKnob : MonoBehaviour
{
    [Header("Вращение вокруг локальной оси Z")]
    public float maxAngle = 135f;
    public bool invertDirection = true;

    [Header("Событие (-1 = срез, 0 = центр, +1 = буст)")]
    public UnityEvent<float> onValueChanged;

    private float startAngleZ;
    private float lastSentValue = float.MinValue;

    private void Awake()
    {
        startAngleZ = transform.localEulerAngles.z;
    }

    private void Update()
    {
        float delta = Mathf.DeltaAngle(startAngleZ, transform.localEulerAngles.z);
        if (invertDirection) delta = -delta;

        float normalized = Mathf.Clamp(delta / maxAngle, -1f, 1f);

        if (!Mathf.Approximately(normalized, lastSentValue))
        {
            lastSentValue = normalized;
            onValueChanged?.Invoke(normalized);
        }
    }
}