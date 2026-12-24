using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EldritchShop.Shop
{
    /// <summary>
    /// A placeholder box on the counter where a customer speaks, one line at a time. The last line comes with
    /// options to choose from, for the mouse, the keyboard and a gamepad.
    /// Hidden while it is disabled.
    /// </summary>
    public sealed class ConversationBox : MonoBehaviour
    {
        private const float NavigateThreshold = 0.5f;
        private const int NoOption = -1;

        // In pixels on a screen that is 1080 high. The left edge is counted from the middle of the screen.
        private const float Left = -624f;
        private const float Width = 1100f;
        private const float Height = 218f;
        private const float BottomMargin = 16f;
        private const float Padding = 34f;
        private const float TextTop = 34f;
        private const float TextHeight = 116f;
        private const float TextSize = 32f;
        private const float SmallestTextSize = 16f;
        private const float NameHeight = 50f;
        private const float OptionWidth = 330f;
        private const float OptionHeight = 42f;
        private const float OptionSpacing = 16f;

        private static readonly Color BackColor = new Color(0.08f, 0.08f, 0.09f, 0.94f);
        private static readonly Color HighlightColor = new Color(1f, 0.8f, 0.4f);
        private static readonly Color NameColor = new Color(0.13f, 0.08f, 0.04f);
        private static readonly Color OptionColor = new Color(0.77f, 0.76f, 0.82f);
        private static readonly Color OptionBackColor = new Color(0.2f, 0.2f, 0.22f);
        private static readonly Color SelectedBackColor = new Color(0.29f, 0.23f, 0.11f);

        private readonly List<string> lines = new List<string>();
        private readonly List<string> options = new List<string>();
        private InputAction navigate;
        private InputAction submit;
        private InputAction point;
        private InputAction click;
        private Vector2 lastPointer;
        private bool isNavigating;
        private int shownFrame;
        private int line;
        private GUIStyle style;

        /// <summary>The number of the option, counted from 0.</summary>
        public event Action<int> Chosen;

        public bool IsOpen => enabled;
        public string Speaker { get; private set; } = string.Empty;

        /// <summary>What the customer is saying now.</summary>
        public string Text => lines.Count > 0 ? lines[line] : string.Empty;

        public bool IsAtLastLine => line == lines.Count - 1;

        /// <summary>They show once the last line is reached.</summary>
        public IReadOnlyList<string> Options => options;

        public int Selected { get; private set; }

        private void Awake()
        {
            useGUILayout = false;

            InputActionMap actions = InputSystem.actions.FindActionMap("UI", true);
            navigate = actions.FindAction("Navigate", true);
            submit = actions.FindAction("Submit", true);
            point = actions.FindAction("Point", true);
            click = actions.FindAction("Click", true);
            actions.Enable();
        }

        private void OnEnable()
        {
            // An input that led here, or that is still held, is not meant for the conversation.
            shownFrame = Time.frameCount;
            isNavigating = true;
            lastPointer = point.ReadValue<Vector2>();
        }

        /// <param name="newLines">At least one.</param>
        /// <param name="selected">The option that is selected at first.</param>
        public void Open(string speaker, IEnumerable<string> newLines, IEnumerable<string> newOptions, int selected = 0)
        {
            Speaker = speaker;
            lines.Clear();
            lines.AddRange(newLines);
            options.Clear();
            options.AddRange(newOptions);
            line = 0;
            Selected = selected;
            enabled = true;
        }

        public void Close() => enabled = false;

        /// <summary>Shows the next line, if there is one.</summary>
        public void GoOn()
        {
            if (!IsAtLastLine)
                line++;
        }

        public void Choose(int option) => Chosen?.Invoke(option);

        private void Update()
        {
            if (Time.frameCount == shownFrame)
                return;

            if (IsAtLastLine)
                PickOption();
            else if (submit.WasPressedThisFrame() || click.WasPressedThisFrame())
                GoOn();
        }

        private void PickOption()
        {
            float horizontal = navigate.ReadValue<Vector2>().x;
            bool wasNavigating = isNavigating;
            isNavigating = Mathf.Abs(horizontal) > NavigateThreshold;
            if (isNavigating && !wasNavigating)
                Selected = Mathf.Clamp(Selected + (horizontal > 0f ? 1 : -1), 0, options.Count - 1);

            // A pointer that rests on an option leaves the selection to the other devices.
            Vector2 pointer = point.ReadValue<Vector2>();
            int pointedAt = OptionAt(pointer);
            if (pointedAt != NoOption && pointer != lastPointer)
                Selected = pointedAt;
            lastPointer = pointer;

            if (submit.WasPressedThisFrame())
                Choose(Selected);
            else if (click.WasPressedThisFrame() && pointedAt != NoOption)
                Choose(pointedAt);
        }

        private int OptionAt(Vector2 pointer)
        {
            // The pointer is counted from the bottom of the screen, and rectangles from the top.
            var position = new Vector2(pointer.x, Screen.height - pointer.y);
            for (int i = 0; i < options.Count; i++)
            {
                if (OptionOnScreen(i).Contains(position))
                    return i;
            }

            return NoOption;
        }

        /// <summary>The place of an option in pixels, counted from the top left of the screen.</summary>
        public Rect OptionOnScreen(int option) => OnScreen(Padding + option * (OptionWidth + OptionSpacing),
            Height - OptionSpacing - OptionHeight, OptionWidth, OptionHeight);

        private void OnGUI()
        {
            if (style == null)
                style = new GUIStyle(GUI.skin.label);

            float unit = Screen.height / 1080f;
            Rect box = OnScreen(0f, 0f, Width, Height);
            DrawRounded(box, BackColor, 14f * unit);
            DrawRounded(box, HighlightColor, 14f * unit, 3f * unit);

            style.wordWrap = false;
            style.fontStyle = FontStyle.Bold;
            style.fontSize = (int)(28f * unit);
            float nameWidth = style.CalcSize(new GUIContent(Speaker)).x / unit + 40f;
            Rect nameTag = OnScreen(28f, -NameHeight / 2f, nameWidth, NameHeight);
            DrawRounded(nameTag, HighlightColor, 9f * unit);
            Write(nameTag, Speaker, 28f * unit, TextAnchor.MiddleCenter, NameColor);
            style.fontStyle = FontStyle.Normal;

            WriteText(OnScreen(Padding, TextTop, Width - 2f * Padding, TextHeight), $"\u201c{Text}\u201d", unit);

            if (!IsAtLastLine)
            {
                Write(OnScreen(Width - 226f, Height - 46f, 200f, 32f), "Enter \u25bc", 22f * unit,
                    TextAnchor.MiddleRight, HighlightColor);
                return;
            }

            for (int i = 0; i < options.Count; i++)
            {
                bool isSelected = i == Selected;
                Rect area = OptionOnScreen(i);
                DrawRounded(area, isSelected ? SelectedBackColor : OptionBackColor, 8f * unit);
                if (isSelected)
                    DrawRounded(area, HighlightColor, 8f * unit, 2f * unit);
                Write(area, options[i], 28f * unit, TextAnchor.MiddleCenter, isSelected ? HighlightColor : OptionColor);
            }
        }

        /// <summary>Writes a long text smaller, so that it always fits.</summary>
        private void WriteText(Rect area, string text, float unit)
        {
            style.wordWrap = true;
            var content = new GUIContent(text);
            float size = TextSize;
            style.fontSize = (int)(size * unit);
            while (size > SmallestTextSize && style.CalcHeight(content, area.width) > area.height)
            {
                size -= 2f;
                style.fontSize = (int)(size * unit);
            }

            Write(area, text, size * unit, TextAnchor.UpperLeft, Color.white);
            style.wordWrap = false;
        }

        private void Write(Rect area, string text, float size, TextAnchor alignment, Color color)
        {
            style.fontSize = Mathf.Max(8, (int)size);
            style.alignment = alignment;
            style.normal.textColor = color;
            GUI.Label(area, text, style);
        }

        /// <summary>Turns a place in the box into pixels on the screen.</summary>
        private static Rect OnScreen(float x, float y, float width, float height)
        {
            float unit = Screen.height / 1080f;
            return new Rect(Screen.width / 2f + (Left + x) * unit,
                Screen.height - (BottomMargin + Height - y) * unit, width * unit, height * unit);
        }

        /// <param name="border">The thickness of an outline, or 0 to fill the area.</param>
        private static void DrawRounded(Rect area, Color color, float radius, float border = 0f) => GUI.DrawTexture(
            area, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, border, radius);
    }
}
