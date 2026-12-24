using UnityEngine;

namespace EldritchShop
{
    /// <summary>A box of text to call from OnGUI, until there is a real interface.</summary>
    public static class PlaceholderPanel
    {
        private const float Margin = 16f;
        private const float Gap = 12f;

        private static GUIStyle style;

        /// <param name="anchor">Where the box sits on the screen: (0, 0) is the top left, (1, 1) the bottom right.</param>
        public static void Draw(GUIContent content, Vector2 anchor)
        {
            Vector2 size = Measure(content);
            var space = new Vector2(Screen.width - 2f * Margin - size.x, Screen.height - 2f * Margin - size.y);
            GUI.Box(new Rect(new Vector2(Margin + anchor.x * space.x, Margin + anchor.y * space.y), size), content, style);
        }

        /// <summary>Draws the box above or below a target, on the side with more space, so that it never covers it.</summary>
        /// <param name="target">In pixels, counted from the top left of the screen.</param>
        public static void DrawBeside(GUIContent content, Rect target)
        {
            Vector2 size = Measure(content);
            float x = Mathf.Clamp(target.center.x - size.x / 2f, Margin, Screen.width - Margin - size.x);
            float y = target.center.y > Screen.height / 2f ? target.yMin - Gap - size.y : target.yMax + Gap;
            GUI.Box(new Rect(new Vector2(x, y), size), content, style);
        }

        private static Vector2 Measure(GUIContent content)
        {
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, wordWrap = false };
                style.normal.textColor = Color.white;
                style.padding = new RectOffset(12, 12, 10, 10);
            }

            // 24 pixels at 1080p.
            style.fontSize = Mathf.Max(12, Screen.height / 45);
            return style.CalcSize(content);
        }
    }
}
