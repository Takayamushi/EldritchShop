using UnityEngine;

namespace EldritchShop.Game
{
    /// <summary>Says for a moment, in the bottom right corner, that the game was saved.</summary>
    public sealed class SavedNote : MonoBehaviour
    {
        private const string Message = "Game saved";
        private static readonly Color TextColor = new Color(0.7f, 0.7f, 0.8f);

        [SerializeField] private GameFlow flow;
        [SerializeField] private LookAndSoundData look;

        private float hideAt;
        private GUIStyle style;

        public bool IsShown => Time.unscaledTime < hideAt;

        private void Awake() => useGUILayout = false;

        private void OnEnable() => flow.Saved += Show;

        private void OnDisable() => flow.Saved -= Show;

        private void Show() => hideAt = Time.unscaledTime + look.SavedNoteSeconds;

        private void OnGUI()
        {
            if (!IsShown)
                return;

            if (style == null)
                style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerRight };
            style.normal.textColor = TextColor;
            style.fontSize = (int)(0.03f * Screen.height);
            float margin = 0.02f * Screen.height;
            GUI.Label(new Rect(0f, 0f, Screen.width - margin, Screen.height - margin), Message, style);
        }
    }
}
