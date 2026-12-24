using UnityEngine;

namespace EldritchShop
{
    /// <summary>A box of text to call from OnGUI, until there is a real interface.</summary>
    public static class PlaceholderPanel
    {
        private const float Margin = 16f;

        private static GUIStyle style;

        /// <param name="anchor">Where the box sits on the screen: (0, 0) is the top left, (1, 1) the bottom right.</param>
        public static void Draw(GUIContent content, Vector2 anchor)
        {
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, wordWrap = false };
                style.normal.textColor = Color.white;
                style.padding = new RectOffset(12, 12, 10, 10);
            }

            // 24 pixels at 1080p.
            style.fontSize = Mathf.Max(12, Screen.height / 45);

            Vector2 size = style.CalcSize(content);
            var space = new Vector2(Screen.width - 2f * Margin - size.x, Screen.height - 2f * Margin - size.y);
            GUI.Box(new Rect(new Vector2(Margin + anchor.x * space.x, Margin + anchor.y * space.y), size), content, style);
        }
    }
}
