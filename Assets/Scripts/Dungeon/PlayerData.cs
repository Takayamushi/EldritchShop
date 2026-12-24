using UnityEngine;

namespace EldritchShop.Dungeon
{
    [CreateAssetMenu(menuName = "Eldritch Shop/Player", fileName = "Player")]
    public sealed class PlayerData : GameData
    {
        [SerializeField, Min(1)] private int maxHealth = 3;
        [Tooltip("How long a hit protects from the next one. At 1.5, standing still hurts on every second beat.")]
        [SerializeField, Min(0f)] private float recoveryBeats = 1.5f;
        [Tooltip("How long the player takes to slide to the next tile. At most a quarter of a beat.")]
        [SerializeField, Min(0.01f)] private float stepSeconds = 0.1f;

        public int MaxHealth => maxHealth;
        public float RecoveryBeats => recoveryBeats;
        public float StepSeconds => stepSeconds;
    }
}
