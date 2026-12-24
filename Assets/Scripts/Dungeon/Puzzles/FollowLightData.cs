using UnityEngine;

namespace EldritchShop.Dungeon
{
    [CreateAssetMenu(menuName = "Eldritch Shop/Puzzles/Follow the Light", fileName = "FollowTheLight")]
    public sealed class FollowLightData : RoomPuzzleData
    {
        [Tooltip("The first tile, counted from the bottom left of the room.")]
        [SerializeField] private Vector2Int start;
        [Tooltip("The way from there: U, D, L and R.")]
        [SerializeField] private string directions = string.Empty;

        public Vector2Int Start => start;
        public string Directions => directions;

        public override string FindProblem() => FindProblemIn(new[] { directions });
    }
}
