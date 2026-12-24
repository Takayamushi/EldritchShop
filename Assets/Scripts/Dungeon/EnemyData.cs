using UnityEngine;

namespace EldritchShop.Dungeon
{
    [CreateAssetMenu(menuName = "Eldritch Shop/Enemies", fileName = "Enemies")]
    public sealed class EnemyData : GameData
    {
        [Tooltip("An enemy that follows the player takes one step in this many beats. At 1 it is as fast as the player.")]
        [SerializeField, Min(1)] private int followerBeatsPerStep = 2;

        public int FollowerBeatsPerStep => followerBeatsPerStep;
    }
}
