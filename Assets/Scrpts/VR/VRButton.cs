using UnityEngine;
using UnityEngine.Events;

public class VRButton : MonoBehaviour
{
    [Header("Анимация нажатия")]
    [Tooltip("Локальное смещение при нажатии (на твоём пульте Z смотрит вверх, поэтому -Z вниз)")]
    public Vector3 pressOffset = new Vector3(0f, 0f, -0.003f);
    public float moveSpeed = 20f;
    public float cooldown = 0.2f;

    [Header("Звук и подсветка (опционально)")]
    public AudioSource clickSound;
    public Renderer targetRenderer;
    public Color pressedEmissionColor = Color.magenta;

    [Header("Действие при нажатии")]
    public UnityEvent onPressed;

    private Vector3 startLocalPos;
    private bool isPressed;
    private float lastPressTime = -10f;
    private Material buttonMat;

    private void Awake()
    {
        startLocalPos = transform.localPosition;
        if (targetRenderer != null)
        {
            buttonMat = targetRenderer.material;
            buttonMat.EnableKeyword("_EMISSION");
        }
    }

    private void Update()
    {
        Vector3 targetPos = isPressed ? startLocalPos + pressOffset : startLocalPos;
        transform.localPosition = Vector3.Lerp(transform.localPosition, targetPos, Time.deltaTime * moveSpeed);
    }

    public void Press()
    {
        if (isPressed || Time.time - lastPressTime < cooldown) return;
        isPressed = true;
        lastPressTime = Time.time;

        if (clickSound != null) clickSound.Play();
        if (buttonMat != null) buttonMat.SetColor("_EmissionColor", pressedEmissionColor * 1.5f);

        onPressed?.Invoke();
    }

    public void Release()
    {
        isPressed = false;
        if (buttonMat != null) buttonMat.SetColor("_EmissionColor", Color.black);
    }
}