using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TrackCarouselUI : MonoBehaviour
{
    [Header("Менеджер библиотеки треков")]
    [SerializeField] private TrackLibraryManager trackManager;

    [Header("Обложки карусели")]
    [SerializeField] private Image prevCoverImage;
    [SerializeField] private Image centerCoverImage;
    [SerializeField] private Image nextCoverImage;
    [SerializeField] private Sprite defaultCover;

    [Header("Тексты")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text artistBpmText;
    [SerializeField] private TMP_Text counterText;

    [Header("Кнопки")]
    [SerializeField] private Button prevButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button loadLButton;
    [SerializeField] private Button loadRButton;

    [Header("Поведение меню")]
    [Tooltip("Скрывать карусель при запуске (откроется по Canvas_ToggleBtn)")]
    public bool startHidden = true;
    [Tooltip("Автоматически закрывать меню после загрузки трека на деку")]
    public bool closeAfterLoad = false;

    private int currentIndex = 0;
    private bool hasBeenToggled = false;

    private void Awake()
    {
        if (prevButton != null) prevButton.onClick.AddListener(PrevTrack);
        if (nextButton != null) nextButton.onClick.AddListener(NextTrack);
        if (loadLButton != null) loadLButton.onClick.AddListener(LoadToLeftDeck);
        if (loadRButton != null) loadRButton.onClick.AddListener(LoadToRightDeck);
    }

    private void OnEnable()
    {
        if (trackManager != null)
            trackManager.OnLibraryUpdated += RefreshView;

        RefreshView();
    }

    private void OnDisable()
    {
        if (trackManager != null)
            trackManager.OnLibraryUpdated -= RefreshView;
    }

    private void Start()
    {
        RefreshView();

        if (startHidden && !hasBeenToggled)
            gameObject.SetActive(false);
    }

    // Вызывается кнопкой Canvas_ToggleBtn
    public void ToggleMenu()
    {
        hasBeenToggled = true;
        bool nextState = !gameObject.activeSelf;
        gameObject.SetActive(nextState);

        if (nextState)
            RefreshView();
    }

    public void NextTrack()
    {
        if (trackManager == null || trackManager.TrackCount == 0) return;
        currentIndex = (currentIndex + 1) % trackManager.TrackCount;
        RefreshView();
    }

    public void PrevTrack()
    {
        if (trackManager == null || trackManager.TrackCount == 0) return;
        currentIndex = (currentIndex - 1 + trackManager.TrackCount) % trackManager.TrackCount;
        RefreshView();
    }

    public void LoadToLeftDeck()
    {
        if (trackManager == null || trackManager.TrackCount == 0) return;
        trackManager.LoadTrackToLeft(currentIndex);

        if (closeAfterLoad)
            gameObject.SetActive(false);
    }

    public void LoadToRightDeck()
    {
        if (trackManager == null || trackManager.TrackCount == 0) return;
        trackManager.LoadTrackToRight(currentIndex);

        if (closeAfterLoad)
            gameObject.SetActive(false);
    }

    public void RefreshView()
    {
        if (trackManager == null || trackManager.TrackCount == 0)
        {
            if (titleText != null) titleText.text = "NO TRACKS";
            if (artistBpmText != null) artistBpmText.text = "Добавь треки в TrackLibraryManager";
            if (counterText != null) counterText.text = "0 / 0";
            SetImage(prevCoverImage, null);
            SetImage(centerCoverImage, defaultCover);
            SetImage(nextCoverImage, null);
            return;
        }

        int count = trackManager.TrackCount;
        currentIndex = Mathf.Clamp(currentIndex, 0, count - 1);

        TrackData current = trackManager.GetTrack(currentIndex);
        SetImage(centerCoverImage, current != null && current.coverArt != null ? current.coverArt : defaultCover);

        if (count > 1)
        {
            TrackData prev = trackManager.GetTrack((currentIndex - 1 + count) % count);
            TrackData next = trackManager.GetTrack((currentIndex + 1) % count);
            SetImage(prevCoverImage, prev != null && prev.coverArt != null ? prev.coverArt : defaultCover);
            SetImage(nextCoverImage, next != null && next.coverArt != null ? next.coverArt : defaultCover);
        }
        else
        {
            SetImage(prevCoverImage, null);
            SetImage(nextCoverImage, null);
        }

        if (titleText != null)
            titleText.text = current != null && !string.IsNullOrEmpty(current.trackTitle) ? current.trackTitle : "Untitled";

        if (artistBpmText != null)
        {
            string artist = current != null && !string.IsNullOrEmpty(current.artist) ? current.artist : "Unknown Artist";
            string bpm = current != null && current.baseBpm > 0f ? $"{current.baseBpm:0.0} BPM" : "-- BPM";
            artistBpmText.text = $"{artist}   •   <color=#FF3EA5>{bpm}</color>";
        }

        if (counterText != null)
            counterText.text = $"{currentIndex + 1} / {count}";
    }

    private void SetImage(Image img, Sprite sprite)
    {
        if (img == null) return;
        img.sprite = sprite;
        img.enabled = sprite != null;
    }
}