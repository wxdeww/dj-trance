using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DeckScreenDisplay : MonoBehaviour
{
    [Header("Дека, за которой следит экран")]
    [SerializeField] private DJDeck deck;

    [Header("Элементы интерфейса экрана")]
    [SerializeField] private Image coverImage;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text artistText;
    [SerializeField] private TMP_Text bpmText;
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private Slider progressSlider;

    [Header("Дополнительно")]
    [SerializeField] private Sprite defaultCover;
    [Tooltip("Если включено — показывает оставшееся время (-02:15), иначе прошедшее (01:20)")]
    [SerializeField] private bool showRemainingTime = false;

    private TrackData lastTrack;
    private bool initialized;
    private float lastDisplayedBpm = -1f;
    private int lastDisplayedSecond = -1;

    private Image fillImage;
    private Color playingFillColor = Color.white;
    private bool lastPlayingState;

    private void Start()
    {
        if (progressSlider != null)
        {
            progressSlider.minValue = 0f;
            progressSlider.maxValue = 1f;
            progressSlider.value = 0f;

            if (progressSlider.fillRect != null)
            {
                fillImage = progressSlider.fillRect.GetComponent<Image>();
                if (fillImage != null)
                    playingFillColor = fillImage.color;
            }
        }

        RefreshTrackInfo(true);
        UpdateFillVisual(true);
    }

    private void Update()
    {
        if (deck == null) return;

        // 1. Если трек загрузился или сменился — обновляем обложку, название и исполнителя
        if (!initialized || deck.currentTrack != lastTrack)
            RefreshTrackInfo(false);

        if (deck.currentTrack == null || deck.audioSource == null || deck.audioSource.clip == null)
            return;

        // 2. Обновляем BPM от ползунка Speed_L / Speed_R (скретч джогом не ломает цифру BPM)
        float currentBpm = deck.currentTrack.baseBpm * Mathf.Abs(deck.TargetPitch);
        if (Mathf.Abs(currentBpm - lastDisplayedBpm) >= 0.05f)
        {
            lastDisplayedBpm = currentBpm;
            if (bpmText != null)
                bpmText.text = currentBpm > 0f ? $"{currentBpm:0.0} BPM" : "--.- BPM";
        }

        // 3. Обновляем полосу прогресса (реагирует на Play, Pause, Stop и кручение джога)
        if (progressSlider != null)
            progressSlider.value = Mathf.Clamp01(deck.Progress);

        // 4. Обновляем таймер (только при смене секунды)
        float currentTime = deck.audioSource.time;
        int wholeSecond = Mathf.FloorToInt(currentTime);
        if (wholeSecond != lastDisplayedSecond)
        {
            lastDisplayedSecond = wholeSecond;
            if (timeText != null)
            {
                if (showRemainingTime)
                {
                    timeText.text = deck.GetRemainingTimeFormatted();
                }
                else
                {
                    int mins = wholeSecond / 60;
                    int secs = wholeSecond % 60;
                    timeText.text = $"{mins:00}:{secs:00}";
                }
            }
        }

        // 5. Визуальный отклик полосы на Play / Pause (приглушается на паузе)
        UpdateFillVisual(false);
    }

    private void RefreshTrackInfo(bool force)
    {
        if (deck == null) return;

        initialized = true;
        lastTrack = deck.currentTrack;
        lastDisplayedBpm = -1f;
        lastDisplayedSecond = -1;

        if (lastTrack == null)
        {
            if (titleText != null) titleText.text = "NO TRACK";
            if (artistText != null) artistText.text = "";
            if (bpmText != null) bpmText.text = "--.- BPM";
            if (timeText != null) timeText.text = showRemainingTime ? "-00:00" : "00:00";
            if (progressSlider != null) progressSlider.value = 0f;
            SetCover(defaultCover);
            return;
        }

        if (titleText != null)
            titleText.text = string.IsNullOrEmpty(lastTrack.trackTitle) ? "Untitled" : lastTrack.trackTitle;

        if (artistText != null)
            artistText.text = string.IsNullOrEmpty(lastTrack.artist) ? "Unknown Artist" : lastTrack.artist;

        SetCover(lastTrack.coverArt != null ? lastTrack.coverArt : defaultCover);
    }

    private void SetCover(Sprite sprite)
    {
        if (coverImage == null) return;
        coverImage.sprite = sprite;
        coverImage.enabled = sprite != null;
    }

    private void UpdateFillVisual(bool force)
    {
        if (fillImage == null || deck == null) return;

        bool active = deck.isPlaying || deck.isScratching;
        if (!force && active == lastPlayingState) return;

        lastPlayingState = active;
        fillImage.color = active
            ? playingFillColor
            : new Color(playingFillColor.r * 0.45f, playingFillColor.g * 0.45f, playingFillColor.b * 0.45f, playingFillColor.a);
    }
}