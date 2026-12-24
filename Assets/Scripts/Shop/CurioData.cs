using UnityEngine;

namespace EldritchShop.Shop
{
    [CreateAssetMenu(menuName = "Eldritch Shop/Curio", fileName = "Curio")]
    public sealed class CurioData : GameData
    {
        [SerializeField] private string displayName;
        [SerializeField, TextArea] private string description;
        [Tooltip("Hints at where the curio comes from, without saying it outright.")]
        [SerializeField, TextArea] private string originHint;
        [SerializeField, Min(1)] private int basePrice = 1;

        public string DisplayName => displayName;
        public string Description => description;
        public string OriginHint => originHint;
        public int BasePrice => basePrice;

        public override string FindProblem() =>
            string.IsNullOrWhiteSpace(displayName) ? "The curio needs a name." : string.Empty;
    }
}
