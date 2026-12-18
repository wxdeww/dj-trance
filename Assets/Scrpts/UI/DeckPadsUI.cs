using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DeckPadsUI : MonoBehaviour
{
    [Header("Деки")]
    public DJDeck deck;
    public DJDeck otherDeck;

    [Header("Кнопки Loop")]
    [SerializeField] private Button loop4Button;
    [SerializeField] private TMP_Text loop4Label;
    [SerializeField] private Button loopHalfButton;
    [SerializeField] private Button loopDoubleButton;
    [SerializeField] private Button loopExitButton;

    [Header("Кнопки Hot Cue (4 штуки) + Delete")]
    [SerializeField] private Button[] cueButtons = new Button[4];
    [SerializeField] private Button deleteCueButton;

    [Header("Кнопки Sync и Vinyl Brake")]
    [SerializeField] private Button syncButton;
    [SerializeField] private Button brakeButton;

    [Header("Цвета подсветки")]
    [SerializeField] private Color inactiveColor = new Color(0.106f, 0.122f, 0.180f, 1f); // #1B1F2E
    [SerializeField] private Color activePink = new Color(1f, 0.243f, 0.647f, 1f);        // #FF3EA5
    [SerializeField] private Color activeCyan = new Color(0f, 0.898f, 1f, 1f);            // #00E5FF
    [SerializeField] private Color deleteArmedColor = new Color(0.937f, 0.267f, 0.267f, 1f); // #EF4444

    private readonly Color[] cueColors = new Color[]
    {
        new Color(1f, 0.243f, 0.647f, 1f),    // Cue 1: Розовый неон
        new Color(0f, 0.898f, 1f, 1f),        // Cue 2: Голубой неон
        new Color(0.659f, 0.333f, 0.969f, 1f),// Cue 3: Фиолетовый неон
        new Color(1f, 0.541f, 0f, 1f)         // Cue 4: Оранжевый неон
    };

    private bool deleteMode = false;

    private void Awake()
    {
        if (loop4Button != null) loop4Button.onClick.AddListener(OnLoop4Pressed);
        if (loopHalfButton != null) loopHalfButton.onClick.AddListener(OnLoopHalfPressed);
        if (loopDoubleButton != null) loopDoubleButton.onClick.AddListener(OnLoopDoublePressed);
        if (loopExitButton != null) loopExitButton.onClick.AddListener(OnLoopExitPressed);

        for (int i = 0; i < cueButtons.Length; i++)
        {
            int slot = i;
            if (cueButtons[slot] != null)
                cueButtons[slot].onClick.AddListener(() => OnCuePressed(slot));
        }

        if (deleteCueButton != null) deleteCueButton.onClick.AddListener(OnToggleDeleteMode);
        if (syncButton != null) syncButton.onClick.AddListener(OnSyncPressed);
        if (brakeButton != null) brakeButton.onClick.AddListener(OnBrakePressed);
    }

    private void Update()
    {
        if (deck == null) return;
        RefreshVisuals();
    }

    private void OnLoop4Pressed()
    {
        if (deck == null) return;
        deck.ToggleLoop(4f);
    }

    private void OnLoopHalfPressed()
    {
        if (deck == null) return;
        if (!deck.isLoopActive) deck.SetLoop(2f);
        else deck.HalveLoop();
    }

    private void OnLoopDoublePressed()
    {
        if (deck == null) return;
        if (!deck.isLoopActive) deck.SetLoop(8f);
        else deck.DoubleLoop();
    }

    private void OnLoopExitPressed()
    {
        if (deck == null) return;
        deck.ExitLoop();
    }

    private void OnCuePressed(int slot)
    {
        if (deck == null) return;

        if (deleteMode)
        {
            deck.ClearHotCue(slot);
            deleteMode = false; // Выключаем режим удаления после одного стирания
        }
        else
        {
            deck.TriggerHotCue(slot);
        }
    }

    private void OnToggleDeleteMode()
    {
        deleteMode = !deleteMode;
    }

    private void OnSyncPressed()
    {
        if (deck == null || otherDeck == null) return;
        deck.SyncTo(otherDeck);
    }

    private void OnBrakePressed()
    {
        if (deck == null) return;
        deck.TriggerVinylBrake();
    }

    private void RefreshVisuals()
    {
        // 1. Кнопка Loop 4 и подпись текущего размера петли
        SetButtonColor(loop4Button, deck.isLoopActive ? activePink : inactiveColor);
        if (loop4Label != null)
            loop4Label.text = deck.isLoopActive ? FormatLoopBeats(deck.currentLoopBeats) : "LOOP 4";

        // 2. 4 пэда Hot Cue
        for (int i = 0; i < cueButtons.Length; i++)
        {
            bool hasCue = deck.HasHotCue(i);
            Color targetColor = hasCue ? cueColors[i % cueColors.Length] : inactiveColor;
            SetButtonColor(cueButtons[i], targetColor);
        }

        // 3. Кнопка удаления Hot Cue
        SetButtonColor(deleteCueButton, deleteMode ? deleteArmedColor : inactiveColor);

        // 4. Подсветка SYNC, если BPM дек сейчас совпадает (±0.15 BPM)
        bool isSynced = false;
        if (otherDeck != null && deck.currentTrack != null && otherDeck.currentTrack != null)
        {
            float myBpm = deck.currentTrack.baseBpm * Mathf.Abs(deck.TargetPitch);
            float otherBpm = otherDeck.currentTrack.baseBpm * Mathf.Abs(otherDeck.TargetPitch);
            isSynced = myBpm > 0f && Mathf.Abs(myBpm - otherBpm) < 0.15f;
        }
        SetButtonColor(syncButton, isSynced ? activeCyan : inactiveColor);

        // 5. Подсветка Vinyl Brake в момент торможения
        SetButtonColor(brakeButton, deck.isBraking ? activePink : new Color(0.85f, 0.17f, 0.54f, 1f));
    }

    private string FormatLoopBeats(float beats)
    {
        if (beats >= 0.99f) return $"{Mathf.RoundToInt(beats)} BEAT";
        if (Mathf.Abs(beats - 0.5f) < 0.05f) return "1/2";
        if (Mathf.Abs(beats - 0.25f) < 0.05f) return "1/4";
        return "1/8";
    }

    private void SetButtonColor(Button btn, Color color)
    {
        if (btn == null || btn.targetGraphic == null) return;
        btn.targetGraphic.color = color;
    }
}