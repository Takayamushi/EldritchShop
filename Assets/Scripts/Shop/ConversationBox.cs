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

        // An option that is adjusted keeps changing while the direction, or the mouse on an arrow, is held.
        private const float SecondsBeforeRepeat = 0.4f;
        private const float SecondsBetweenRepeats = 0.08f;

        // How much of the adjustable option each of its two arrows takes.
        private const float ArrowPart = 0.2f;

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
        private const float HintHeight = 32f;
        private const float PatienceRight = 28f;
        private const float PatienceLabelWidth = 118f;
        private const float PointSize = 22f;
        private const float PointSpacing = 9f;

        private static readonly Color BackColor = new Color(0.08f, 0.08f, 0.09f, 0.94f);
        private static readonly Color HighlightColor = new Color(1f, 0.8f, 0.4f);
        private static readonly Color NameColor = new Color(0.13f, 0.08f, 0.04f);
        private static readonly Color OptionColor = new Color(0.77f, 0.76f, 0.82f);
        private static readonly Color OptionBackColor = new Color(0.2f, 0.2f, 0.22f);
        private static readonly Color HintColor = new Color(0.62f, 0.6f, 0.65f);
        private static readonly Color LostPointColor = new Color(0.42f, 0.4f, 0.33f);
        private static readonly Color SelectedBackColor = new Color(0.29f, 0.23f, 0.11f);

        private readonly List<string> lines = new List<string>();
        private readonly List<string> options = new List<string>();
        private InputAction navigate;
        private InputAction submit;
        private InputAction point;
        private InputAction click;
        private Vector2 lastPointer;
        private bool isNavigating;
        private float nextAdjustment;
        private float nextPointerAdjustment;
        private int adjustable = NoOption;
        private int shownFrame;
        private int line;
        private GUIStyle style;

        /// <summary>The number of the option, counted from 0.</summary>
        public event Action<int> Chosen;

        /// <summary>The adjustable option goes one step up (1) or down (-1).</summary>
        public event Action<int> Adjusted;

        public bool IsOpen => enabled;
        public string Speaker { get; private set; } = string.Empty;

        /// <summary>What the customer is saying now.</summary>
        public string Text => lines.Count > 0 ? lines[line] : string.Empty;

        public bool IsAtLastLine => line == lines.Count - 1;

        /// <summary>They show once the last line is reached.</summary>
        public IReadOnlyList<string> Options => options;

        public int Selected { get; private set; }

        /// <summary>The points of patience that show beside the name. None show while <see cref="MostPatience"/> is 0.</summary>
        public int Patience { get; private set; }

        public int MostPatience { get; private set; }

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
        /// <param name="newAdjustable">The number of an option that holds a value to adjust, or -1 for none.</param>
        public void Open(string speaker, IEnumerable<string> newLines, IEnumerable<string> newOptions, int selected = 0,
            int newAdjustable = NoOption)
        {
            Speaker = speaker;
            lines.Clear();
            lines.AddRange(newLines);
            options.Clear();
            options.AddRange(newOptions);
            line = 0;
            Selected = selected;
            adjustable = newAdjustable;
            nextAdjustment = float.PositiveInfinity;
            nextPointerAdjustment = float.PositiveInfinity;
            MostPatience = 0;
            enabled = true;
        }

        public void Close() => enabled = false;

        /// <summary>Shows the next line, if there is one.</summary>
        public void GoOn()
        {
            if (!IsAtLastLine)
                line++;
        }

        /// <summary>Shows how much patience the customer has left, until the box is opened anew.</summary>
        public void ShowPatience(int left, int most)
        {
            Patience = left;
            MostPatience = most;
        }

        /// <summary>Changes the text of an option, such as the value of the adjustable one.</summary>
        public void Rename(int option, string text) => options[option] = text;

        /// <param name="step">1 for up, -1 for down.</param>
        public void Adjust(int step) => Adjusted?.Invoke(step);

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
            NavigateOptions(navigate.ReadValue<Vector2>());

            // A pointer that rests on an option leaves the selection to the other devices.
            Vector2 pointer = point.ReadValue<Vector2>();
            int pointedAt = OptionAt(pointer);
            if (pointedAt != NoOption && pointer != lastPointer)
                Selected = pointedAt;
            lastPointer = pointer;

            int arrow = pointedAt != NoOption && pointedAt == adjustable ? ArrowAt(pointer) : 0;
            if (submit.WasPressedThisFrame())
                Choose(Selected);
            else if (click.WasPressedThisFrame() && pointedAt != NoOption && arrow == 0)
                Choose(pointedAt);
            else
                AdjustWithPointer(arrow);
        }

        /// <summary>
        /// Left and right adjust the adjustable option while it is selected. Otherwise they go to the next option,
        /// which up and down always do.
        /// </summary>
        private void NavigateOptions(Vector2 direction)
        {
            bool wasNavigating = isNavigating;
            isNavigating = direction.magnitude > NavigateThreshold;
            if (!isNavigating)
                return;

            bool isHorizontal = Mathf.Abs(direction.x) >= Mathf.Abs(direction.y);
            int step = isHorizontal ? direction.x > 0f ? 1 : -1 : direction.y > 0f ? -1 : 1;
            bool isAdjusting = isHorizontal && Selected == adjustable;
            if (!wasNavigating)
            {
                nextAdjustment = isAdjusting ? Time.unscaledTime + SecondsBeforeRepeat : float.PositiveInfinity;
                if (isAdjusting)
                    Adjust(step);
                else
                    Selected = Mathf.Clamp(Selected + step, 0, options.Count - 1);
            }
            else if (isAdjusting && Time.unscaledTime >= nextAdjustment)
            {
                nextAdjustment = Time.unscaledTime + SecondsBetweenRepeats;
                Adjust(step);
            }
        }

        /// <param name="arrow">The arrow under the pointer: 1 for up, -1 for down, 0 for none.</param>
        private void AdjustWithPointer(int arrow)
        {
            if (click.WasPressedThisFrame())
                nextPointerAdjustment = arrow == 0 ? float.PositiveInfinity : Time.unscaledTime + SecondsBeforeRepeat;
            else if (arrow != 0 && click.IsPressed() && Time.unscaledTime >= nextPointerAdjustment)
                nextPointerAdjustment = Time.unscaledTime + SecondsBetweenRepeats;
            else
                return;

            if (arrow != 0)
                Adjust(arrow);
        }

        private int ArrowAt(Vector2 pointer)
        {
            Rect option = OptionOnScreen(adjustable);
            float part = (pointer.x - option.xMin) / option.width;
            return part < ArrowPart ? -1 : part > 1f - ArrowPart ? 1 : 0;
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

            DrawPatience(unit);

            bool hasHint = IsAtLastLine && adjustable != NoOption;
            float textHeight = hasHint ? TextHeight - HintHeight : TextHeight;
            WriteText(OnScreen(Padding, TextTop, Width - 2f * Padding, textHeight), $"\u201c{Text}\u201d", unit);
            if (hasHint)
            {
                string hint = Selected == adjustable
                    ? "Left and right: change the price.   Up and down: other choices."
                    : string.Empty;
                Write(OnScreen(Padding, TextTop + textHeight, Width - 2f * Padding, HintHeight), hint, 22f * unit,
                    TextAnchor.MiddleLeft, HintColor);
            }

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
                string label = i == adjustable ? $"<  {options[i]}  >" : options[i];
                Write(area, label, 28f * unit, TextAnchor.MiddleCenter, isSelected ? HighlightColor : OptionColor);
            }
        }

        private void DrawPatience(float unit)
        {
            if (MostPatience == 0)
                return;

            float width = PatienceLabelWidth + MostPatience * (PointSize + PointSpacing) + 30f;
            float left = Width - PatienceRight - width;
            Rect tag = OnScreen(left, -NameHeight / 2f, width, NameHeight);
            DrawRounded(tag, BackColor, 9f * unit);
            DrawRounded(tag, HighlightColor, 9f * unit, 3f * unit);
            Write(OnScreen(left + 18f, -NameHeight / 2f, PatienceLabelWidth, NameHeight), "Patience", 26f * unit,
                TextAnchor.MiddleLeft, Color.white);
            for (int i = 0; i < MostPatience; i++)
            {
                Rect dot = OnScreen(left + 18f + PatienceLabelWidth + i * (PointSize + PointSpacing), -PointSize / 2f,
                    PointSize, PointSize);
                bool isLeft = i < Patience;
                DrawRounded(dot, isLeft ? HighlightColor : LostPointColor, PointSize / 2f * unit, isLeft ? 0f : 3f * unit);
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
