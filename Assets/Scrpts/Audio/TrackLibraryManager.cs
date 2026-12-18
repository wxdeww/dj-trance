using System;
using System.Collections.Generic;
using UnityEngine;

public class TrackLibraryManager : MonoBehaviour
{
    [Header("Ссылки на деки (подтянутся сами с DJSystemController)")]
    public DJDeck deckL;
    public DJDeck deckR;

    [Header("База треков (TrackData)")]
    public List<TrackData> tracks = new List<TrackData>();

    [Header("Автозагрузка из папки Resources")]
    [Tooltip("Если включено — сам найдёт все TrackData в Assets/Resources/Tracks")]
    public bool autoLoadFromResources = true;
    public string resourcesFolder = "Tracks";

    [Header("Стартовые треки при запуске")]
    public bool loadDefaultTracksOnStart = true;
    public int startTrackIndexL = 0;
    public int startTrackIndexR = 1;

    public event Action OnLibraryUpdated;

    public int TrackCount => tracks != null ? tracks.Count : 0;

    private void Awake()
    {
        // Автоматически находим деки, если менеджер висит на DJ_AudioSystem
        if (deckL == null || deckR == null)
        {
            DJSystemController controller = GetComponent<DJSystemController>();
            if (controller != null)
            {
                if (deckL == null) deckL = controller.deckL;
                if (deckR == null) deckR = controller.deckR;
            }
        }

        ReloadLibrary();
    }

    private void Start()
    {
        if (!loadDefaultTracksOnStart || TrackCount == 0)
            return;

        if (deckL != null && IsValidIndex(startTrackIndexL))
            LoadTrackToLeft(startTrackIndexL);

        if (deckR != null)
        {
            int rightIdx = IsValidIndex(startTrackIndexR) ? startTrackIndexR : 0;
            LoadTrackToRight(rightIdx);
        }
    }

    public void ReloadLibrary()
    {
        if (tracks == null)
            tracks = new List<TrackData>();

        tracks.RemoveAll(t => t == null);

        if (autoLoadFromResources && !string.IsNullOrEmpty(resourcesFolder))
        {
            TrackData[] loaded = Resources.LoadAll<TrackData>(resourcesFolder);
            foreach (TrackData track in loaded)
            {
                if (track != null && !tracks.Contains(track))
                    tracks.Add(track);
            }
        }

        OnLibraryUpdated?.Invoke();
    }

    public TrackData GetTrack(int index)
    {
        return IsValidIndex(index) ? tracks[index] : null;
    }

    public void LoadTrackToLeft(int index)
    {
        LoadTrackToDeck(deckL, index);
    }

    public void LoadTrackToRight(int index)
    {
        LoadTrackToDeck(deckR, index);
    }

    public void LoadTrackToDeck(DJDeck targetDeck, int index)
    {
        if (targetDeck == null || !IsValidIndex(index))
            return;

        TrackData track = tracks[index];
        if (track == null || track.audioClip == null)
        {
            Debug.LogWarning($"[TrackLibraryManager] У трека #{index} не назначен AudioClip.");
            return;
        }

        targetDeck.LoadTrack(track);
    }

    private bool IsValidIndex(int index)
    {
        return tracks != null && index >= 0 && index < tracks.Count;
    }
}