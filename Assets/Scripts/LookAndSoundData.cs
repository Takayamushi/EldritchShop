using UnityEngine;

namespace EldritchShop
{
    [CreateAssetMenu(menuName = "Eldritch Shop/Look and Sound", fileName = "LookAndSound")]
    public sealed class LookAndSoundData : GameData
    {
        [Header("Dungeon colors")]
        [SerializeField] private Color floorColor = new Color(0.20f, 0.19f, 0.30f);
        [SerializeField] private Color floorAlternateColor = new Color(0.23f, 0.22f, 0.34f);
        [SerializeField] private Color wallColor = new Color(0.08f, 0.07f, 0.13f);
        [SerializeField] private Color doorColor = new Color(0.42f, 0.30f, 0.24f);
        [SerializeField] private Color shutDoorColor = new Color(0.22f, 0.15f, 0.17f);
        [SerializeField] private Color hazardColor = new Color(0.85f, 0.25f, 0.30f);
        [SerializeField] private Color exitColor = new Color(0.95f, 0.80f, 0.35f);
        [SerializeField] private Color weakSpotColor = new Color(0.55f, 1f, 0.9f);

        [Header("Dungeon camera")]
        [Tooltip("From the center of the room to the center of the view. Leaves space for the beat bar.")]
        [SerializeField] private Vector2 cameraOffset = new Vector2(0f, -0.6f);
        [Tooltip("How long the camera takes to get to the next room.")]
        [SerializeField, Min(0.01f)] private float cameraSlideSeconds = 0.25f;

        [Header("Sound")]
        [SerializeField, Range(0f, 1f)] private float metronomeVolume = 0.5f;
        [SerializeField, Range(0f, 1f)] private float moveVolume = 0.3f;
        [SerializeField, Range(0f, 1f)] private float combatVolume = 0.5f;
        [SerializeField, Range(0f, 1f)] private float puzzleVolume = 0.4f;

        [Header("Between the shop and the bedroom")]
        [SerializeField, Min(0.01f)] private float screenFadeSeconds = 0.6f;

        [Header("Saving")]
        [Tooltip("How long the note that the game was saved stays.")]
        [SerializeField, Min(0f)] private float savedNoteSeconds = 2.5f;

        public Color FloorColor => floorColor;
        public Color FloorAlternateColor => floorAlternateColor;
        public Color WallColor => wallColor;
        public Color DoorColor => doorColor;
        public Color ShutDoorColor => shutDoorColor;
        public Color HazardColor => hazardColor;
        public Color ExitColor => exitColor;
        public Color WeakSpotColor => weakSpotColor;
        public Vector2 CameraOffset => cameraOffset;
        public float CameraSlideSeconds => cameraSlideSeconds;
        public float MetronomeVolume => metronomeVolume;
        public float MoveVolume => moveVolume;
        public float CombatVolume => combatVolume;
        public float PuzzleVolume => puzzleVolume;
        public float ScreenFadeSeconds => screenFadeSeconds;
        public float SavedNoteSeconds => savedNoteSeconds;
    }
}
