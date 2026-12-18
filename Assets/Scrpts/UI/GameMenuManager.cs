using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameMenuManager : MonoBehaviour
{
    [Header("Деки (для корректной паузы и сброса)")]
    public DJDeck deckL;
    public DJDeck deckR;

    [Header("Панели на пульте")]
    [SerializeField] private GameObject trackCarouselCanvas;
    [SerializeField] private GameObject deckPadsL;
    [SerializeField] private GameObject deckPadsR;

    [Header("Переключение комнаты (Btn_SwitchRoom)")]
    [SerializeField] private GameObject psychedelicRoomRoot;
    [SerializeField] private GameObject passthroughObject;
    [SerializeField] private Camera centerEyeCamera;
    [Tooltip("Если снято — игра запускается в реальной комнате (Passthrough)")]
    public bool startInPsychedelicRoom = false;

    [Header("Элементы GameMenu_Canvas")]
    [SerializeField] private GameObject menuPanelRoot;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private Button startResumeButton;
    [SerializeField] private TMP_Text startResumeLabel;
    [SerializeField] private Button resetDecksButton;
    [SerializeField] private Button exitButton;

    [Header("Настройки запуска")]
    [Tooltip("Показывать стартовый экран сразу при запуске APK")]
    public bool showStartMenuOnLaunch = true;
    [Tooltip("Открывать ли DeckPads_L и DeckPads_R сразу после старта игры")]
    public bool showPadsOnGameStart = false;

    private bool isGameStarted = false;
    private bool isPaused = false;
    private bool padsVisible = false;
    private bool isPsychedelicRoomActive = false;
    private bool wasPlayingL = false;
    private bool wasPlayingR = false;

    // Защита от двойного срабатывания при одном касании пальцем
    private float lastMenuTime = -1f;
    private float lastPadsTime = -1f;
    private float lastRoomTime = -1f;
    private const float ButtonCooldown = 0.35f;

    private void Awake()
    {
        if (centerEyeCamera == null)
            centerEyeCamera = Camera.main;

        if (startResumeButton != null) startResumeButton.onClick.AddListener(OnStartOrResumePressed);
        if (resetDecksButton != null) resetDecksButton.onClick.AddListener(OnResetDecksPressed);
        if (exitButton != null) exitButton.onClick.AddListener(ExitGame);
    }

    private void Start()
    {
        isPsychedelicRoomActive = startInPsychedelicRoom;
        ApplyRoomState();

        if (showStartMenuOnLaunch)
            OpenStartScreen();
        else
            StartGame();
    }

    // Привязывается ТОЛЬКО к кнопке Btn_Menu
    public void OnMenuButtonPressed()
    {
        if (Time.unscaledTime - lastMenuTime < ButtonCooldown) return;
        lastMenuTime = Time.unscaledTime;

        Debug.Log("[GameMenuManager] Нажата кнопка MENU");

        if (!isGameStarted)
            return;

        if (isPaused)
            ResumeGame();
        else
            PauseGame();
    }

    // Привязывается ТОЛЬКО к розовой кнопке (бывшая Btn_Record)
    public void TogglePads()
    {
        if (Time.unscaledTime - lastPadsTime < ButtonCooldown) return;
        lastPadsTime = Time.unscaledTime;

        Debug.Log("[GameMenuManager] Нажата кнопка PADS (бывшая Record)");

        if (!isGameStarted || isPaused)
            return;

        padsVisible = !padsVisible;
        ApplyPadsVisibility();
    }

    // Привязывается ТОЛЬКО к кнопке Btn_SwitchRoom (ROOM)
    public void ToggleRoom()
    {
        if (Time.unscaledTime - lastRoomTime < ButtonCooldown) return;
        lastRoomTime = Time.unscaledTime;

        Debug.Log("[GameMenuManager] Нажата кнопка ROOM");

        if (!isGameStarted || isPaused)
            return;

        isPsychedelicRoomActive = !isPsychedelicRoomActive;
        ApplyRoomState();
    }

    private void ApplyRoomState()
    {
        if (psychedelicRoomRoot != null)
            psychedelicRoomRoot.SetActive(isPsychedelicRoomActive);

        if (passthroughObject != null)
            passthroughObject.SetActive(!isPsychedelicRoomActive);

        if (centerEyeCamera != null)
        {
            centerEyeCamera.clearFlags = CameraClearFlags.SolidColor;
            // Альфа 1 в 3D-комнате закрывает просветы чёрным, альфа 0 возвращает Passthrough
            centerEyeCamera.backgroundColor = isPsychedelicRoomActive
                ? new Color(0f, 0f, 0f, 1f)
                : new Color(0f, 0f, 0f, 0f);
        }
    }

    private void OpenStartScreen()
    {
        isGameStarted = false;
        isPaused = true;
        padsVisible = showPadsOnGameStart;

        if (titleText != null) titleText.text = "$djTrance";
        if (startResumeLabel != null) startResumeLabel.text = "PLAY";
        if (resetDecksButton != null) resetDecksButton.gameObject.SetActive(false);

        SetPadsObjectsActive(false);
        if (trackCarouselCanvas != null) trackCarouselCanvas.SetActive(false);
        if (menuPanelRoot != null) menuPanelRoot.SetActive(true);
    }

    private void OnStartOrResumePressed()
    {
        if (!isGameStarted)
            StartGame();
        else
            ResumeGame();
    }

    public void StartGame()
    {
        isGameStarted = true;
        isPaused = false;
        padsVisible = showPadsOnGameStart;
        AudioListener.pause = false;

        if (menuPanelRoot != null) menuPanelRoot.SetActive(false);
        ApplyPadsVisibility();
    }

    public void PauseGame()
    {
        isPaused = true;

        wasPlayingL = deckL != null && deckL.isPlaying;
        wasPlayingR = deckR != null && deckR.isPlaying;

        if (wasPlayingL) deckL.PressPause();
        if (wasPlayingR) deckR.PressPause();

        AudioListener.pause = true;

        if (titleText != null) titleText.text = "PAUSE";
        if (startResumeLabel != null) startResumeLabel.text = "PLAY";
        if (resetDecksButton != null) resetDecksButton.gameObject.SetActive(true);

        if (trackCarouselCanvas != null) trackCarouselCanvas.SetActive(false);
        SetPadsObjectsActive(false);

        if (menuPanelRoot != null) menuPanelRoot.SetActive(true);
    }

    public void ResumeGame()
    {
        isPaused = false;
        AudioListener.pause = false;

        if (menuPanelRoot != null) menuPanelRoot.SetActive(false);
        ApplyPadsVisibility();

        if (wasPlayingL && deckL != null) deckL.PressPlay();
        if (wasPlayingR && deckR != null) deckR.PressPlay();
    }

    private void OnResetDecksPressed()
    {
        wasPlayingL = false;
        wasPlayingR = false;

        if (deckL != null)
        {
            deckL.ExitLoop();
            deckL.PressPause();
            deckL.PressPause();
        }

        if (deckR != null)
        {
            deckR.ExitLoop();
            deckR.PressPause();
            deckR.PressPause();
        }

        ResumeGame();
    }

    public void ExitGame()
    {
        AudioListener.pause = false;
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private void ApplyPadsVisibility()
    {
        SetPadsObjectsActive(padsVisible);
    }

    private void SetPadsObjectsActive(bool state)
    {
        if (deckPadsL != null) deckPadsL.SetActive(state);
        if (deckPadsR != null) deckPadsR.SetActive(state);
    }
}