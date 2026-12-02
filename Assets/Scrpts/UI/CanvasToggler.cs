using UnityEngine;

public class CanvasToggler : MonoBehaviour
{
    [Header("Объект главного канваса")]
    public GameObject mainCanvas;

    public void ToggleCanvas()
    {
        if (mainCanvas != null)
        {
            bool isCurrentlyActive = mainCanvas.activeSelf;
            mainCanvas.SetActive(!isCurrentlyActive);

            // Звуковой клик для обратной связи в VR (если есть AudioSource)
            if (TryGetComponent<AudioSource>(out var audio))
            {
                audio.PlayOneShot(audio.clip);
            }
        }
    }
}