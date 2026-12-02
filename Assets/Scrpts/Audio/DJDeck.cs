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
    [Tooltip("Скорость плавного возврата к темпу Speed_L/R после отпускания джога")]
    public float pitchReturnSpeed = 7f;

    [Header("Состояние (только чтение)")]
    public bool isPlaying;
    public bool isScratching;

    [Header("Loop (для будущего Canvas)")]
    public bool isLoopActive;
    public float currentLoopBeats;
    public float loopStartTime;
    public float loopEndTime;

    private float targetPitch = 1f;
    private float scratchPitch = 0f;

    public float CurrentBpm => currentTrack != null ? currentTrack.baseBpm * Mathf.Abs(audioSource.pitch) : 0f;
    public float CurrentPitch => audioSource != null ? audioSource.pitch : 1f;
    public float TargetPitch => targetPitch;

    public float Progress => (currentTrack != null && currentTrack.audioClip != null && currentTrack.audioClip.length > 0f)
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
        if (audioSource.clip == null) return;

        if (isScratching)
        {
            audioSource.pitch = scratchPitch;
            KeepAudioAliveDuringScratch();
            return;
        }

        if (!isPlaying) return;

        // Плавно возвращаем скорость к положению слайдера Speed_L/R
        float smooth = 1f - Mathf.Exp(-pitchReturnSpeed * Time.deltaTime);
        audioSource.pitch = Mathf.Lerp(audioSource.pitch, targetPitch, smooth);
        if (Mathf.Abs(audioSource.pitch - targetPitch) < 0.002f)
            audioSource.pitch = targetPitch;

        // Если после реверса AudioSource остановился у границы — мягко подхватываем
        if (!audioSource.isPlaying && audioSource.pitch > 0.01f)
            audioSource.Play();

        // Обработка зацикливания (Loop)
        if (isLoopActive && audioSource.pitch > 0f && audioSource.time >= loopEndTime)
        {
            float overshoot = audioSource.time - loopEndTime;
            audioSource.time = Mathf.Clamp(loopStartTime + overshoot, 0f, audioSource.clip.length - 0.01f);
        }
    }

    private void KeepAudioAliveDuringScratch()
    {
        float len = audioSource.clip.length;
        if (len <= 0.1f) return;

        // Крутим назад: не даём курсору застрять на 00:00
        if (scratchPitch < -0.01f)
        {
            if (isLoopActive && audioSource.time <= loopStartTime + 0.02f)
            {
                audioSource.time = Mathf.Clamp(loopEndTime - 0.02f, 0.02f, len - 0.02f);
            }
            else if (audioSource.time <= 0.04f)
            {
                audioSource.time = len - 0.05f;
            }

            if (!audioSource.isPlaying)
                audioSource.Play();
        }
        // Крутим вперёд: не даём остановиться в конце трека
        else if (scratchPitch > 0.01f)
        {
            if (isLoopActive && audioSource.time >= loopEndTime - 0.02f)
            {
                audioSource.time = Mathf.Clamp(loopStartTime + 0.02f, 0f, len - 0.02f);
            }
            else if (audioSource.time >= len - 0.04f)
            {
                audioSource.time = 0.02f;
            }

            if (!audioSource.isPlaying)
                audioSource.Play();
        }
    }

    public void LoadTrack(TrackData track)
    {
        if (track == null || track.audioClip == null) return;

        if (track.audioClip.loadType != AudioClipLoadType.DecompressOnLoad)
        {
            Debug.LogWarning($"[DJDeck] Трек '{track.audioClip.name}' имеет LoadType={track.audioClip.loadType}. " +
                             "Поставь 'Decompress On Load' в настройках импорта, иначе реверс-скретч не будет звучать на Quest!");
        }

        audioSource.Stop();
        ExitLoop();
        currentTrack = track;
        audioSource.clip = track.audioClip;
        audioSource.time = 0f;
        audioSource.pitch = targetPitch;
        isPlaying = false;
        isScratching = false;
    }

    [ContextMenu("Test Play")]
    public void PressPlay()
    {
        if (currentTrack == null || audioSource.clip == null) return;

        isScratching = false;
        audioSource.pitch = targetPitch;

        if (isPlaying)
        {
            audioSource.time = isLoopActive ? loopStartTime : 0f;
            audioSource.Play();
        }
        else
        {
            if (audioSource.time > 0f)
                audioSource.UnPause();
            if (!audioSource.isPlaying)
                audioSource.Play();

            isPlaying = true;
        }
    }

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
            audioSource.Stop();
            audioSource.time = 0f;
        }
    }

    public void SetSpeedNormalized(float value)
    {
        float clamped = Mathf.Clamp(value, -1f, 1f);
        if (Mathf.Abs(clamped) < centerDeadzone)
            clamped = 0f;

        targetPitch = 1f + (clamped * pitchRange);
        if (!isScratching)
            audioSource.pitch = targetPitch;
    }

    public void SetScratch(bool active, float angularPitch = 0f)
    {
        if (audioSource.clip == null) return;

        if (active)
        {
            isScratching = true;
            scratchPitch = Mathf.Clamp(angularPitch, -3f, 3f);
            audioSource.pitch = scratchPitch;
            KeepAudioAliveDuringScratch();
        }
        else
        {
            isScratching = false;
            if (!isPlaying)
            {
                audioSource.Pause();
                audioSource.pitch = targetPitch;
            }
            else if (!audioSource.isPlaying)
            {
                audioSource.pitch = Mathf.Max(0.1f, audioSource.pitch);
                audioSource.Play();
            }
        }
    }

    // --- Методы Loop для будущего Canvas (как в djay) ---

    public void ToggleLoop(float beats)
    {
        if (isLoopActive && Mathf.Approximately(currentLoopBeats, beats))
        {
            ExitLoop();
            return;
        }
        SetLoop(beats);
    }

    public void SetLoop(float beats)
    {
        if (currentTrack == null || audioSource.clip == null || currentTrack.baseBpm <= 0f || beats <= 0f)
            return;

        float secondsPerBeat = 60f / currentTrack.baseBpm;
        float loopLength = secondsPerBeat * beats;

        loopStartTime = isLoopActive ? loopStartTime : audioSource.time;
        loopEndTime = Mathf.Min(loopStartTime + loopLength, audioSource.clip.length - 0.02f);

        if (loopEndTime <= loopStartTime + 0.05f) return;

        currentLoopBeats = beats;
        isLoopActive = true;
    }

    public void HalveLoop()
    {
        if (isLoopActive && currentLoopBeats > 0.125f)
            SetLoop(currentLoopBeats * 0.5f);
    }

    public void DoubleLoop()
    {
        if (isLoopActive && currentLoopBeats < 16f)
            SetLoop(currentLoopBeats * 2f);
    }

    public void ExitLoop()
    {
        isLoopActive = false;
        currentLoopBeats = 0f;
    }

    public string GetRemainingTimeFormatted()
    {
        if (currentTrack == null || audioSource.clip == null) return "-00:00";
        float remaining = Mathf.Max(0f, audioSource.clip.length - audioSource.time);
        int mins = Mathf.FloorToInt(remaining / 60f);
        int secs = Mathf.FloorToInt(remaining % 60f);
        return $"-{mins:00}:{secs:00}";
    }
}