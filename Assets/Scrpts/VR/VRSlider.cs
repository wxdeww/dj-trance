using UnityEngine;
using UnityEngine.Events;

public class VRSlider : MonoBehaviour
{
    public enum MoveAxis { X, Y, Z }

    [Header("Ось и ход от стартовой позиции (в метрах)")]
    public MoveAxis axis = MoveAxis.Y;
    [Tooltip("Смещение назад/влево от текущей позиции (отрицательное число, например -0.03)")]
    public float minOffset = -0.03f;
    [Tooltip("Смещение вперёд/вправо от текущей позиции (положительное число, например 0.03)")]
    public float maxOffset = 0.03f;

    [Tooltip("Включи для Crossfader и Speed (-1..+1). Выключи для Fader L/R (0..1).")]
    public bool outputMinusOneToOne = false;
    public bool invertDirection = false;

    [Header("Событие изменения")]
    public UnityEvent<float> onValueChanged;

    private float startAxisPos;
    private float lastSentValue = float.MinValue;

    private void Awake()
    {
        startAxisPos = GetAxisValue(transform.localPosition);
    }

    private void Update()
    {
        float currentOffset = GetAxisValue(transform.localPosition) - startAxisPos;
        float t = Mathf.InverseLerp(minOffset, maxOffset, currentOffset);
        if (invertDirection) t = 1f - t;

        float output = outputMinusOneToOne ? (t * 2f - 1f) : t;

        if (!Mathf.Approximately(output, lastSentValue))
        {
            lastSentValue = output;
            onValueChanged?.Invoke(output);
        }
    }

    private float GetAxisValue(Vector3 pos)
    {
        return axis switch
        {
            MoveAxis.X => pos.x,
            MoveAxis.Y => pos.y,
            _ => pos.z
        };
    }
}