using UnityEngine;

namespace EldritchShop.Dungeon
{
    [CreateAssetMenu(menuName = "Eldritch Shop/Puzzles/Dream Double", fileName = "DreamDouble")]
    public sealed class DreamDoubleData : RoomPuzzleData
    {
        [Tooltip("Counted from the bottom left of the room, like the marks.")]
        [SerializeField] private Vector2Int doubleStart;
        [SerializeField] private Vector2Int firstMark;
        [SerializeField] private Vector2Int secondMark;

        public Vector2Int DoubleStart => doubleStart;
        public Vector2Int FirstMark => firstMark;
        public Vector2Int SecondMark => secondMark;
    }
}
