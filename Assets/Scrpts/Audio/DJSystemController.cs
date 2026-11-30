using UnityEngine;
using UnityEngine.Audio;

public class DJSystemController : MonoBehaviour
{
    [Header("Ссылки на аудио")]
    public AudioMixer djMixer;
    public DJDeck deckL;
    public DJDeck deckR;

    [Header("Тестовые ползунки (для проверки в Play Mode)")]
    [Range(0f, 1f)] public float faderL = 0.8f;
    [Range(0f, 1f)] public float faderR = 0.8f;
    [Range(-1f, 1f)] public float crossfader = 0f;

    [Range(-1f, 1f)] public float speedL = 0f;
    [Range(-1f, 1f)] public float speedR = 0f;

    [Header("EQ (-1 = срез, 0 = нейтрально, +1 = буст)")]
    [Range(-1f, 1f)] public float highL = 0f;
    [Range(-1f, 1f)] public float midL = 0f;
    [Range(-1f, 1f)] public float lowL = 0f;

    [Range(-1f, 1f)] public float highR = 0f;
    [Range(-1f, 1f)] public float midR = 0f;
    [Range(-1f, 1f)] public float lowR = 0f;

    private void Start()
    {
        ApplyAllMixerParameters();
    }

    private void Update()
    {
        // Временно обновляем каждый кадр, чтобы ты могла крутить ползунки в Inspector
        ApplyAllMixerParameters();
    }

    public void ApplyAllMixerParameters()
    {
        if (djMixer == null) return;

        // Equal Power кроссфейдер (t от 0 до 1)
        float t = (Mathf.Clamp(crossfader, -1f, 1f) + 1f) * 0.5f;
        float crossGainL = Mathf.Cos(t * Mathf.PI * 0.5f);
        float crossGainR = Mathf.Sin(t * Mathf.PI * 0.5f);

        SetMixerVolume("Vol_L", faderL * crossGainL);
        SetMixerVolume("Vol_R", faderR * crossGainR);

        // 3-полосный эквалайзер
        SetEqGain("High_L", highL);
        SetEqGain("Mid_L", midL);
        SetEqGain("Low_L", lowL);

        SetEqGain("High_R", highR);
        SetEqGain("Mid_R", midR);
        SetEqGain("Low_R", lowR);

        // Скорость / BPM
        if (deckL != null) deckL.SetSpeedNormalized(speedL);
        if (deckR != null) deckR.SetSpeedNormalized(speedR);
    }

    // Методы для вызова из VR-слайдеров и крутилок на Этапе 3
    public void SetFaderL(float val) => faderL = Mathf.Clamp01(val);
    public void SetFaderR(float val) => faderR = Mathf.Clamp01(val);
    public void SetCrossfader(float val) => crossfader = Mathf.Clamp(val, -1f, 1f);
    public void SetSpeedL(float val) => speedL = Mathf.Clamp(val, -1f, 1f);
    public void SetSpeedR(float val) => speedR = Mathf.Clamp(val, -1f, 1f);

    public void SetHighL(float val) => highL = Mathf.Clamp(val, -1f, 1f);
    public void SetMidL(float val) => midL = Mathf.Clamp(val, -1f, 1f);
    public void SetLowL(float val) => lowL = Mathf.Clamp(val, -1f, 1f);
    public void SetHighR(float val) => highR = Mathf.Clamp(val, -1f, 1f);
    public void SetMidR(float val) => midR = Mathf.Clamp(val, -1f, 1f);
    public void SetLowR(float val) => lowR = Mathf.Clamp(val, -1f, 1f);

    private void SetMixerVolume(string paramName, float linearValue)
    {
        float dB = linearValue <= 0.0001f ? -80f : Mathf.Log10(linearValue) * 20f;
        djMixer.SetFloat(paramName, dB);
    }

    private void SetEqGain(string paramName, float normalized)
    {
        // -1 -> 0.05 (полный срез), 0 -> 1.0 (0 dB), +1 -> 2.0 (+6 dB)
        float gain = normalized < 0f
            ? Mathf.Lerp(1f, 0.05f, -normalized)
            : Mathf.Lerp(1f, 2.0f, normalized);
        djMixer.SetFloat(paramName, gain);
    }
}