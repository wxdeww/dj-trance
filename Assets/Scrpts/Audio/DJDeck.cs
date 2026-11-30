using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class DJDeck : MonoBehaviour
{
    [Header("Настройки деки")]
    public AudioSource audioSource;
    public TrackData currentTrack;

    [Header("Диапазон скорости (±15%)")]
    public float pitchRange = 0.15f;
    public float centerDeadzone = 0.04f;

    [Header("Состояние (только чтение)")]
    public bool isPlaying;
    public bool isScratching;

    private float targetPitch = 1f;
    private float scratchPitch = 1f;

    // Текущий BPM с учётом положения слайдера скорости
    public float CurrentBpm => currentTrack != null ? currentTrack.baseBpm * Mathf.Abs(audioSource.pitch) : 0f;

    // Текущий pitch (нужен для скорости вращения джога Jog_L/R)
    public float CurrentPitch => audioSource != null ? audioSource.pitch : 1f;

    // Прогресс трека от 0 до 1 (для полосы прогресса и вейвформы)
    public float Progress => (currentTrack != null && currentTrack.audioClip != null && currentTrack.audioClip.length > 0)
        ? audioSource.time / currentTrack.audioClip.length
        : 0f;

    private void Awake()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.loop = true;

        if (currentTrack != null)
            LoadTrack(currentTrack);
    }

    private void Update()
    {
        if (!isPlaying) return;

        // Если джог не держат рукой — плавно возвращаем скорость к положению слайдера Speed
        if (!isScratching)
        {
            audioSource.pitch = Mathf.Lerp(audioSource.pitch, targetPitch, Time.deltaTime * 10f);
        }
        else
        {
            audioSource.pitch = scratchPitch;
        }
    }

    public void LoadTrack(TrackData track)
    {
        if (track == null || track.audioClip == null) return;

        audioSource.Stop();
        currentTrack = track;
        audioSource.clip = track.audioClip;
        audioSource.time = 0f;
        audioSource.pitch = targetPitch;
        isPlaying = false;
    }

    // Логика кнопки Play_L / Play_R
    [ContextMenu("Test Play")]
    public void PressPlay()
    {
        if (currentTrack == null || audioSource.clip == null) return;

        if (isPlaying)
        {
            // Уже играет — прыжок на начало (Cue)
            audioSource.time = 0f;
            audioSource.Play();
        }
        else
        {
            if (audioSource.time > 0f)
                audioSource.UnPause();
            else
                audioSource.Play();

            isPlaying = true;
        }
    }

    // Логика кнопки Pause_L / Pause_R
    public void PressPause()
    {
        if (currentTrack == null || audioSource.clip == null) return;

        if (isPlaying)
        {
            audioSource.Pause();
            isPlaying = false;
        }
        else
        {
            // Повторное нажатие на паузе сбрасывает трек на 00:00
            audioSource.Stop();
            audioSource.time = 0f;
        }
    }

    // Логика слайдера Speed_L / Speed_R (вход от -1.0 до +1.0)
    public void SetSpeedNormalized(float value)
    {
        float clamped = Mathf.Clamp(value, -1f, 1f);
        if (Mathf.Abs(clamped) < centerDeadzone)
            clamped = 0f; // Магнитная мёртвая зона в центре

        targetPitch = 1f + (clamped * pitchRange);
        if (!isScratching)
            audioSource.pitch = targetPitch;
    }

    // Вызывается джогом на Этапе 3 при захвате и вращении
    public void SetScratch(bool active, float angularPitch = 1f)
    {
        isScratching = active;
        if (active)
        {
            scratchPitch = Mathf.Clamp(angularPitch, -3f, 3f);
            audioSource.pitch = scratchPitch;
        }
    }

    // Форматированный остаток времени для экрана, например "-03:31"
    public string GetRemainingTimeFormatted()
    {
        if (currentTrack == null || audioSource.clip == null) return "-00:00";
        float remaining = Mathf.Max(0f, audioSource.clip.length - audioSource.time);
        int mins = Mathf.FloorToInt(remaining / 60f);
        int secs = Mathf.FloorToInt(remaining % 60f);
        return $"-{mins:00}:{secs:00}";
    }
}