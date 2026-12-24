using System.Collections.Generic;
using System.Text;
using EldritchShop.Shop;
using UnityEngine;

namespace EldritchShop.Game
{
    /// <summary>Lists what the player brought back, between the night and the morning.</summary>
    public sealed class RewardOverview : MonoBehaviour
    {
        private static readonly Vector2 ScreenCenter = new Vector2(0.5f, 0.5f);

        [SerializeField] private GameFlow flow;

        private readonly GUIContent content = new GUIContent();

        /// <summary>Empty outside the reward overview.</summary>
        public string Text => content.text;

        private void Awake() => useGUILayout = false;

        private void OnEnable() => flow.Cycle.PhaseChanged += Describe;

        private void OnDisable() => flow.Cycle.PhaseChanged -= Describe;

        private void Describe(GamePhase phase) =>
            content.text = phase == GamePhase.RewardOverview ? TextFor(flow.LastFinds) : string.Empty;

        private static string TextFor(IReadOnlyList<CurioItem> finds)
        {
            if (finds.Count == 0)
                return "You wake up with empty hands.";

            var text = new StringBuilder("You wake up, and you still hold what you found:\n");
            foreach (CurioItem find in finds)
                text.Append("\n- ").Append(find.DisplayName);
            return text.ToString();
        }

        private void OnGUI()
        {
            if (!string.IsNullOrEmpty(content.text))
                PlaceholderPanel.Draw(content, ScreenCenter);
        }
    }
}
