using UnityEngine;

namespace EldritchShop.Game
{
    /// <summary>
    /// A bar at the top of the screen that empties until the shop closes, and says how much time is left.
    /// Hidden while it is disabled.
    /// </summary>
    public sealed class DayBar : MonoBehaviour
    {
        // Text that changes with every minute would flicker.
        private const float TextStepHours = 0.5f;

        // In pixels on a screen that is 1080 high.
        private const float Margin = 16f;
        private const float Width = 824f;
        private const float Height = 126f;
        private const float Padding = 40f;
        private const float BarHeight = 18f;
        private const float SunSize = 40f;

        private static readonly Color BackColor = new Color(0.08f, 0.08f, 0.09f, 0.82f);
        private static readonly Color PassedColor = new Color(0.08f, 0.08f, 0.09f, 0.72f);
        private static readonly Color SunColor = new Color(1f, 0.89f, 0.48f);
        private static readonly Color SunEdgeColor = new Color(0.11f, 0.08f, 0.06f);
        private static readonly Color StoppedColor = new Color(1f, 0.8f, 0.4f);
        private static readonly Color HourColor = new Color(0.81f, 0.78f, 0.73f);
        private static readonly Color[] SkyColors =
        {
            new Color(0.93f, 0.82f, 0.72f), new Color(0.66f, 0.82f, 0.89f), new Color(0.63f, 0.77f, 0.83f),
            new Color(0.89f, 0.7f, 0.42f), new Color(0.82f, 0.4f, 0.29f)
        };

        private Texture2D sky;
        private GUIStyle style;
        private float partPassed;
        private string openingText;
        private string closingText;

        /// <summary>Such as "3 h 30 min until closing".</summary>
        public string RemainingText { get; private set; } = string.Empty;

        /// <summary>The time of day, or that it stands still.</summary>
        public string TimeText { get; private set; } = string.Empty;

        public bool IsStopped { get; private set; }

        private void Awake()
        {
            useGUILayout = false;
            sky = new Texture2D(SkyColors.Length, 1) { wrapMode = TextureWrapMode.Clamp };
            sky.SetPixels(SkyColors);
            sky.Apply();
        }

        private void OnDestroy() => Destroy(sky);

        public void Show(ShopHours hours, bool isStopped)
        {
            IsStopped = isStopped;
            partPassed = hours.PartPassed;
            openingText = Clock(hours.Opening);
            closingText = Clock(hours.Closing);

            // Rounded up, so that no time is left only once the shop closes.
            float left = Mathf.Ceil((hours.Closing - hours.Now) / TextStepHours) * TextStepHours;
            RemainingText = $"{Duration(left)} until closing";
            TimeText = isStopped ? "Time stands still" : Clock(Mathf.Max(hours.Opening, hours.Closing - left));
        }

        private static string Clock(float hour)
        {
            int minutes = Mathf.RoundToInt(hour * 60f);
            return $"{minutes / 60}:{minutes % 60:00}";
        }

        private static string Duration(float hours)
        {
            int minutes = Mathf.RoundToInt(hours * 60f);
            if (minutes < 60)
                return $"{minutes} min";
            return minutes % 60 == 0 ? $"{minutes / 60} h" : $"{minutes / 60} h {minutes % 60} min";
        }

        private void OnGUI()
        {
            if (style == null)
                style = new GUIStyle(GUI.skin.label) { wordWrap = false };

            float unit = Screen.height / 1080f;
            var box = new Rect(Screen.width - (Margin + Width) * unit, Margin * unit, Width * unit, Height * unit);
            DrawRounded(box, Texture2D.whiteTexture, BackColor, 8f * unit);

            float left = box.x + Padding * unit;
            float width = box.width - 2f * Padding * unit;
            var top = new Rect(left, box.y + 10f * unit, width, 40f * unit);
            Write(top, RemainingText, 30f * unit, TextAnchor.MiddleLeft, Color.white);
            Write(top, TimeText, 30f * unit, TextAnchor.MiddleRight, IsStopped ? StoppedColor : Color.white);

            float strength = IsStopped ? 0.45f : 1f;
            var bar = new Rect(left, box.y + 67f * unit, width, BarHeight * unit);
            var passed = new Rect(bar.x, bar.y, bar.width * partPassed, bar.height);
            float radius = bar.height / 2f;
            DrawRounded(bar, sky, Faded(Color.white, strength), radius);
            if (passed.width >= 1f)
                DrawRounded(passed, Texture2D.whiteTexture, Faded(PassedColor, strength), radius);

            var sun = new Vector2(passed.xMax, bar.center.y);
            DrawSun(sun, SunSize * unit, Faded(SunEdgeColor, strength));
            DrawSun(sun, (SunSize - 8f) * unit, Faded(SunColor, strength));

            var bottom = new Rect(left, box.y + 92f * unit, width, 28f * unit);
            Write(bottom, openingText, 20f * unit, TextAnchor.MiddleLeft, HourColor);
            Write(bottom, closingText, 20f * unit, TextAnchor.MiddleRight, HourColor);
        }

        private void Write(Rect area, string text, float size, TextAnchor alignment, Color color)
        {
            style.fontSize = Mathf.Max(8, (int)size);
            style.alignment = alignment;
            style.normal.textColor = color;
            GUI.Label(area, text, style);
        }

        private static void DrawSun(Vector2 center, float size, Color color) => DrawRounded(
            new Rect(center - 0.5f * size * Vector2.one, size * Vector2.one), Texture2D.whiteTexture, color, size / 2f);

        private static void DrawRounded(Rect area, Texture texture, Color color, float radius) =>
            GUI.DrawTexture(area, texture, ScaleMode.StretchToFill, true, 0f, color, 0f, radius);

        private static Color Faded(Color color, float strength)
        {
            color.a *= strength;
            return color;
        }
    }
}
