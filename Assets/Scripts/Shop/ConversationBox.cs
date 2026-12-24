using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EldritchShop.Shop
{
    /// <summary>
    /// A placeholder box on the counter where a customer speaks, one line at a time. The last line comes with
    /// options to choose from, for the mouse, the keyboard and a gamepad. While haggling, the options are stacked,
    /// and one of them is a bar to set a price on.
    /// Hidden while it is disabled.
    /// </summary>
    public sealed class ConversationBox : MonoBehaviour
    {
        private const float NavigateThreshold = 0.5f;
        private const int NoOption = -1;

        // The price keeps changing while left or right is held.
        private const float SecondsBeforeRepeat = 0.4f;
        private const float SecondsBetweenRepeats = 0.08f;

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

        // The taller box with the price bar, from the top: the line, the bar, the other options and a hint.
        private const float StackedHeight = 400f;
        private const float StackedTextHeight = 84f;
        private const float StackedLeft = 24f;
        private const float BarTop = 118f;
        private const float BarHeight = 126f;
        private const float RowHeight = 48f;
        private const float RowSpacing = 8f;
        private const float TrackInset = 40f;
        private const float TrackTop = 68f;
        private const float TrackHeight = 10f;
        private const float KnobSize = 32f;
        private const float AskWidth = 110f;
        private const int MostTicks = 40;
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
        private static readonly Color TrackColor = new Color(0.34f, 0.33f, 0.25f);
        private static readonly Color TickColor = new Color(0.54f, 0.52f, 0.44f);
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
        private bool isDragging;
        private int priceOption = NoOption;
        private int shownFrame;
        private int line;
        private GUIStyle style;

        /// <summary>The number of the option, counted from 0.</summary>
        public event Action<int> Chosen;

        /// <summary>The player wants the price on the bar this many coins higher, or lower if negative.</summary>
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

        /// <summary>Where the price bar begins: what the customer offers.</summary>
        public int Offer { get; private set; }

        /// <summary>The price on the bar.</summary>
        public int Price { get; private set; }

        /// <summary>Where the price bar ends.</summary>
        public int HighestPrice { get; private set; }

        private bool HasPriceBar => priceOption != NoOption;

        private float BoxHeight => HasPriceBar ? StackedHeight : Height;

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
            isDragging = false;
            lastPointer = point.ReadValue<Vector2>();
        }

        /// <param name="newLines">At least one.</param>
        /// <param name="selected">The option that is selected at first.</param>
        /// <param name="newPriceOption">The number of the option that is a price bar, or -1 for none.
        /// Set its prices with <see cref="ShowPrice"/>.</param>
        public void Open(string speaker, IEnumerable<string> newLines, IEnumerable<string> newOptions, int selected = 0,
            int newPriceOption = NoOption)
        {
            Speaker = speaker;
            lines.Clear();
            lines.AddRange(newLines);
            options.Clear();
            options.AddRange(newOptions);
            line = 0;
            Selected = selected;
            priceOption = newPriceOption;
            nextAdjustment = float.PositiveInfinity;
            isDragging = false;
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

        /// <summary>Sets what the price bar shows.</summary>
        /// <param name="label">The text of its option.</param>
        public void ShowPrice(string label, int offer, int price, int highest)
        {
            options[priceOption] = label;
            Offer = offer;
            Price = price;
            HighestPrice = highest;
        }

        /// <param name="step">Coins up, or down if negative.</param>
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
            if (pointedAt != NoOption && pointer != lastPointer && !isDragging)
                Selected = pointedAt;
            lastPointer = pointer;

            if (submit.WasPressedThisFrame())
                Choose(Selected);
            else if (click.WasPressedThisFrame() && pointedAt != NoOption)
                Click(pointedAt, pointer);

            isDragging &= click.IsPressed();
            if (isDragging)
                DragPrice(pointer.x);
        }

        /// <summary>
        /// The options in a row are walked through in any direction. With a price bar they are stacked: up and down
        /// walk through them, and left and right only change the price, while the bar is selected.
        /// </summary>
        private void NavigateOptions(Vector2 direction)
        {
            bool wasNavigating = isNavigating;
            isNavigating = direction.magnitude > NavigateThreshold;
            if (!isNavigating)
                return;

            bool isHorizontal = Mathf.Abs(direction.x) >= Mathf.Abs(direction.y);
            int step = isHorizontal ? direction.x > 0f ? 1 : -1 : direction.y > 0f ? -1 : 1;
            bool isForPrice = isHorizontal && HasPriceBar;
            bool isAdjusting = isForPrice && Selected == priceOption;
            if (!wasNavigating)
            {
                nextAdjustment = isAdjusting ? Time.unscaledTime + SecondsBeforeRepeat : float.PositiveInfinity;
                if (isAdjusting)
                    Adjust(step);
                else if (!isForPrice)
                    Selected = Mathf.Clamp(Selected + step, 0, options.Count - 1);
            }
            else if (isAdjusting && Time.unscaledTime >= nextAdjustment)
            {
                nextAdjustment = Time.unscaledTime + SecondsBetweenRepeats;
                Adjust(step);
            }
        }

        /// <summary>On the price bar, a click only asks on its button. Elsewhere it sets the price, and can drag.</summary>
        private void Click(int option, Vector2 pointer)
        {
            var position = new Vector2(pointer.x, Screen.height - pointer.y);
            if (option != priceOption || AskOnScreen().Contains(position))
            {
                Choose(option);
                return;
            }

            // A click a little above or below the thin track is meant for it too.
            float reach = KnobSize * Screen.height / 1080f;
            Rect track = TrackOnScreen();
            isDragging = position.y >= track.center.y - reach && position.y <= track.center.y + reach;
        }

        private void DragPrice(float x)
        {
            Rect track = TrackOnScreen();
            float part = Mathf.Clamp01((x - track.xMin) / track.width);
            int step = Mathf.RoundToInt(Mathf.Lerp(Offer, HighestPrice, part)) - Price;
            if (step != 0)
                Adjust(step);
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
        public Rect OptionOnScreen(int option)
        {
            if (!HasPriceBar)
            {
                return OnScreen(Padding + option * (OptionWidth + OptionSpacing), Height - OptionSpacing - OptionHeight,
                    OptionWidth, OptionHeight);
            }

            float top = BarTop;
            for (int i = 0; i < option; i++)
                top += RowHeightOf(i) + RowSpacing;
            return OnScreen(StackedLeft, top, Width - 2f * StackedLeft, RowHeightOf(option));
        }

        /// <summary>The line of the price bar, in pixels, counted from the top left of the screen.</summary>
        public Rect TrackOnScreen() => OnScreen(StackedLeft + TrackInset, BarTop + TrackTop,
            Width - 2f * (StackedLeft + TrackInset), TrackHeight);

        /// <summary>The button on the price bar that asks for the price, for the mouse.</summary>
        public Rect AskOnScreen() => OnScreen(Width - StackedLeft - TrackInset - AskWidth, BarTop + 8f, AskWidth, 38f);

        private float RowHeightOf(int option) => option == priceOption ? BarHeight : RowHeight;

        private void OnGUI()
        {
            if (style == null)
                style = new GUIStyle(GUI.skin.label);

            float unit = Screen.height / 1080f;
            Rect box = OnScreen(0f, 0f, Width, BoxHeight);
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

            float textHeight = HasPriceBar ? StackedTextHeight : TextHeight;
            WriteText(OnScreen(Padding, TextTop, Width - 2f * Padding, textHeight), $"\u201c{Text}\u201d", unit);

            if (!IsAtLastLine)
            {
                Write(OnScreen(Width - 226f, BoxHeight - 46f, 200f, 32f), "Enter \u25bc", 22f * unit,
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
                if (i == priceOption)
                    DrawPriceBar(isSelected, unit);
                else
                    Write(area, options[i], 28f * unit, TextAnchor.MiddleCenter, isSelected ? HighlightColor : OptionColor);
            }

            if (HasPriceBar)
            {
                Write(OnScreen(Padding, BoxHeight - HintHeight - 6f, Width - 2f * Padding, HintHeight),
                    "Up and down: move.   Left and right: change the price.   Enter: choose.", 22f * unit,
                    TextAnchor.MiddleLeft, HintColor);
            }
        }

        private void DrawPriceBar(bool isSelected, float unit)
        {
            Color accent = isSelected ? HighlightColor : OptionColor;
            float left = StackedLeft + TrackInset;
            float length = Width - 2f * left;
            float part = HighestPrice > Offer ? (Price - Offer) / (float)(HighestPrice - Offer) : 1f;
            float knob = left + part * length;

            Write(OnScreen(left, BarTop + 8f, 200f, 36f), "Your price", 24f * unit, TextAnchor.MiddleLeft, accent);
            // The price follows the knob, but stays clear of the texts beside it.
            float priceCenter = Mathf.Clamp(knob, left + 200f, left + length - AskWidth - 60f);
            style.fontStyle = FontStyle.Bold;
            Write(OnScreen(priceCenter - 60f, BarTop + 8f, 120f, 40f), Price.ToString(), 34f * unit,
                TextAnchor.MiddleCenter, accent);
            style.fontStyle = FontStyle.Normal;

            Rect ask = AskOnScreen();
            DrawRounded(ask, OptionBackColor, 8f * unit);
            DrawRounded(ask, accent, 8f * unit, 2f * unit);
            Write(ask, "Ask", 26f * unit, TextAnchor.MiddleCenter, accent);

            DrawRounded(TrackOnScreen(), TrackColor, TrackHeight / 2f * unit);
            DrawRounded(OnScreen(left, BarTop + TrackTop, part * length, TrackHeight), accent, TrackHeight / 2f * unit);
            int coins = HighestPrice - Offer;
            for (int i = 0; coins <= MostTicks && i <= coins; i++)
            {
                DrawRounded(OnScreen(left + length * i / coins - 1f, BarTop + TrackTop + 14f, 2f, 8f), TickColor, 0f);
            }

            Rect handle = OnScreen(knob - KnobSize / 2f, BarTop + TrackTop + (TrackHeight - KnobSize) / 2f, KnobSize,
                KnobSize);
            DrawRounded(handle, accent, KnobSize / 2f * unit);
            DrawRounded(handle, NameColor, KnobSize / 2f * unit, 4f * unit);

            Write(OnScreen(left, BarTop + 92f, 300f, 28f), $"Offer: {Offer}", 22f * unit, TextAnchor.MiddleLeft,
                OptionColor);
            Write(OnScreen(left + length - 300f, BarTop + 92f, 300f, 28f), $"Most: {HighestPrice}", 22f * unit,
                TextAnchor.MiddleRight, OptionColor);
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
        private Rect OnScreen(float x, float y, float width, float height)
        {
            float unit = Screen.height / 1080f;
            return new Rect(Screen.width / 2f + (Left + x) * unit,
                Screen.height - (BottomMargin + BoxHeight - y) * unit, width * unit, height * unit);
        }

        /// <param name="border">The thickness of an outline, or 0 to fill the area.</param>
        private static void DrawRounded(Rect area, Color color, float radius, float border = 0f) => GUI.DrawTexture(
            area, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, border, radius);
    }
}
