using UnityEngine;

[CreateAssetMenu(fileName = "NewTrack", menuName = "DJ Trance/Track Data")]
public class TrackData : ScriptableObject
{
    public string trackTitle = "Untitled Track";
    public string artist = "Unknown Artist";
    public Sprite coverArt;
    public AudioClip audioClip;

    [Tooltip("BPM")]
    public float baseBpm = 138f;
}