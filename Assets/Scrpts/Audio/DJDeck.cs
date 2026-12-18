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

    [Header("Vinyl Brake")]
    [Tooltip("Длительность торможения пластинки в секундах")]
    public float brakeDuration = 0.85f;

    [Header("Состояние (только чтение)")]
    public bool isPlaying;
    public bool isScratching;
    public bool isBraking;

    [Header("Loop")]
    public bool isLoopActive;
    public float currentLoopBeats;
    public float loopStartTime;
    public float loopEndTime;

    [Header("Hot Cues (4 точки, -1 = пусто)")]
    public float[] hotCues = new float[4] { -1f, -1f, -1f, -1f };

    private float targetPitch = 1f;
    private float scratchPitch = 0f;
    private float lastSpeedInput = float.NaN;
    private float brakeTimer = 0f;
    private float brakeStartPitch = 1f;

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

        // 1. Эффект Vinyl Brake (плавная остановка пластинки)
        if (isBraking)
        {
            brakeTimer += Time.deltaTime;
            float t = Mathf.Clamp01(brakeTimer / Mathf.Max(0.1f, brakeDuration));
            audioSource.pitch = Mathf.Lerp(brakeStartPitch, 0.01f, t);

            if (t >= 1f)
            {
                isBraking = false;
                audioSource.Pause();
                audioSource.pitch = targetPitch;
                isPlaying = false;
            }
            return;
        }

        // 2. Скретч джогом
        if (isScratching)
        {
            audioSource.pitch = scratchPitch;
            KeepAudioAliveDuringScratch();
            return;
        }

        if (!isPlaying) return;

        // 3. Плавный возврат скорости к targetPitch
        float smooth = 1f - Mathf.Exp(-pitchReturnSpeed * Time.deltaTime);
        audioSource.pitch = Mathf.Lerp(audioSource.pitch, targetPitch, smooth);
        if (Mathf.Abs(audioSource.pitch - targetPitch) < 0.002f)
            audioSource.pitch = targetPitch;

        if (!audioSource.isPlaying && audioSource.pitch > 0.01f)
            audioSource.Play();

        // 4. Зацикливание (Loop)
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

        if (scratchPitch < -0.01f)
        {
            if (isLoopActive && audioSource.time <= loopStartTime + 0.02f)
                audioSource.time = Mathf.Clamp(loopEndTime - 0.02f, 0.02f, len - 0.02f);
            else if (audioSource.time <= 0.04f)
                audioSource.time = len - 0.05f;

            if (!audioSource.isPlaying)
                audioSource.Play();
        }
        else if (scratchPitch > 0.01f)
        {
            if (isLoopActive && audioSource.time >= loopEndTime - 0.02f)
                audioSource.time = Mathf.Clamp(loopStartTime + 0.02f, 0f, len - 0.02f);
            else if (audioSource.time >= len - 0.04f)
                audioSource.time = 0.02f;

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
        ClearAllHotCues();

        currentTrack = track;
        audioSource.clip = track.audioClip;
        audioSource.time = 0f;
        audioSource.pitch = targetPitch;
        isPlaying = false;
        isScratching = false;
        isBraking = false;
    }

    [ContextMenu("Test Play")]
    public void PressPlay()
    {
        if (currentTrack == null || audioSource.clip == null) return;

        isScratching = false;
        isBraking = false;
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

        isBraking = false;
        audioSource.pitch = targetPitch;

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

        // Игнорируем повторные вызовы с тем же значением, чтобы не перебивать SYNC
        if (!float.IsNaN(lastSpeedInput) && Mathf.Abs(clamped - lastSpeedInput) < 0.0005f)
            return;

        lastSpeedInput = clamped;
        targetPitch = 1f + (clamped * pitchRange);

        if (!isScratching && !isBraking)
            audioSource.pitch = targetPitch;
    }

    public void SetScratch(bool active, float angularPitch = 0f)
    {
        if (audioSource.clip == null) return;

        if (active)
        {
            isBraking = false;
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

    // --- SYNC ---

    public void SyncTo(DJDeck masterDeck)
    {
        if (masterDeck == null || masterDeck.currentTrack == null || currentTrack == null)
            return;

        if (currentTrack.baseBpm <= 0f || masterDeck.currentTrack.baseBpm <= 0f)
            return;

        float masterBpm = masterDeck.currentTrack.baseBpm * Mathf.Abs(masterDeck.TargetPitch);
        float neededPitch = Mathf.Clamp(masterBpm / currentTrack.baseBpm, 0.5f, 1.8f);

        targetPitch = neededPitch;
        if (!isScratching && !isBraking)
            audioSource.pitch = targetPitch;
    }

    // --- VINYL BRAKE ---

    public void TriggerVinylBrake()
    {
        if (currentTrack == null || audioSource.clip == null) return;
        if (!isPlaying && !isBraking) return;

        isScratching = false;
        isBraking = true;
        brakeTimer = 0f;
        brakeStartPitch = Mathf.Max(0.1f, audioSource.pitch);
    }

    // --- HOT CUES ---

    public bool HasHotCue(int slot)
    {
        return hotCues != null && slot >= 0 && slot < hotCues.Length && hotCues[slot] >= 0f;
    }

    public void TriggerHotCue(int slot)
    {
        if (currentTrack == null || audioSource.clip == null) return;
        if (hotCues == null || slot < 0 || slot >= hotCues.Length) return;

        if (hotCues[slot] < 0f)
        {
            // Точка пустая — запоминаем текущую секунду
            hotCues[slot] = audioSource.time;
        }
        else
        {
            // Точка задана — мгновенно прыгаем в неё и играем
            isBraking = false;
            isScratching = false;
            audioSource.pitch = targetPitch;
            audioSource.time = Mathf.Clamp(hotCues[slot], 0f, audioSource.clip.length - 0.02f);

            if (!audioSource.isPlaying)
                audioSource.Play();

            isPlaying = true;
        }
    }

    public void ClearHotCue(int slot)
    {
        if (hotCues != null && slot >= 0 && slot < hotCues.Length)
            hotCues[slot] = -1f;
    }

    public void ClearAllHotCues()
    {
        if (hotCues == null) return;
        for (int i = 0; i < hotCues.Length; i++)
            hotCues[i] = -1f;
    }

    // --- LOOP ---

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