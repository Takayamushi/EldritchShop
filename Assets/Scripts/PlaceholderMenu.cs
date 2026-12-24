using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EldritchShop
{
    /// <summary>
    /// A title with a list of options, and text between them if needed, for the mouse, the keyboard and a gamepad,
    /// until there is a real interface.
    /// Hidden while it is disabled.
    /// </summary>
    public sealed class PlaceholderMenu : MonoBehaviour
    {
        private const float NavigateThreshold = 0.5f;
        private const int NoOption = -1;

        // An option that is adjusted keeps changing while the direction is held.
        private const float SecondsBeforeRepeat = 0.4f;
        private const float SecondsBetweenRepeats = 0.08f;

        // Parts of the height of the screen.
        private const float TitleHeight = 0.09f;
        private const float OptionHeight = 0.06f;
        private const float Spacing = 0.015f;
        private const float Width = 0.6f;
        private const float TextHeight = 0.32f;
        private const float WidthWithText = 0.9f;

        private static readonly Color SelectedColor = new Color(1f, 0.8f, 0.4f);
        private static readonly Color OptionColor = new Color(0.7f, 0.7f, 0.8f);
        private static readonly Color BackdropColor = new Color(0f, 0f, 0f, 0.7f);

        private readonly List<string> options = new List<string>();
        private string title;
        private string text;
        private InputAction navigate;
        private InputAction submit;
        private InputAction cancel;
        private InputAction point;
        private InputAction click;
        private Vector2 lastPointer;
        private bool isNavigating;
        private bool isAdjusting;
        private float nextAdjustment;
        private int adjustable = NoOption;
        private int shownFrame;
        private GUIStyle style;

        /// <summary>The number of the option, counted from 0.</summary>
        public event Action<int> Chosen;

        /// <summary>
        /// The adjustable option goes one step up (1) or down (-1): with left and right,
        /// or with a click on its left or right half.
        /// </summary>
        public event Action<int> Adjusted;

        public event Action Cancelled;

        public IReadOnlyList<string> Options => options;
        public int Selected { get; private set; }

        private bool HasText => !string.IsNullOrEmpty(text);

        private float OptionsTop => TitleHeight + 3f * Spacing + (HasText ? TextHeight : 0f);

        private void Awake()
        {
            useGUILayout = false;

            InputActionMap actions = InputSystem.actions.FindActionMap("UI", true);
            navigate = actions.FindAction("Navigate", true);
            submit = actions.FindAction("Submit", true);
            cancel = actions.FindAction("Cancel", true);
            point = actions.FindAction("Point", true);
            click = actions.FindAction("Click", true);
            actions.Enable();
        }

        private void OnEnable()
        {
            // An input that led here, or that is still held, is not meant for the menu.
            shownFrame = Time.frameCount;
            isNavigating = true;
            isAdjusting = true;
            nextAdjustment = float.PositiveInfinity;
            lastPointer = point.ReadValue<Vector2>();
        }

        /// <param name="newText">Stands between the title and the options, on a darkened screen. Can be left out.</param>
        /// <param name="newAdjustable">The number of an option that holds a value to adjust, or -1 for none.</param>
        public void Show(string newTitle, IEnumerable<string> newOptions, int selected = 0, string newText = "",
            int newAdjustable = NoOption)
        {
            title = newTitle;
            text = newText;
            options.Clear();
            options.AddRange(newOptions);
            Selected = selected;
            adjustable = newAdjustable;
            enabled = true;
        }

        public void Choose(int option) => Chosen?.Invoke(option);

        /// <param name="step">1 for up, -1 for down.</param>
        public void Adjust(int step) => Adjusted?.Invoke(step);

        private void Update()
        {
            if (Time.frameCount == shownFrame)
                return;

            Vector2 direction = navigate.ReadValue<Vector2>();
            float vertical = direction.y;
            bool wasNavigating = isNavigating;
            isNavigating = Mathf.Abs(vertical) > NavigateThreshold;
            if (isNavigating && !wasNavigating)
                Selected = (Selected + (vertical > 0f ? -1 : 1) + options.Count) % options.Count;

            AdjustWith(direction);

            // A pointer that rests on an option leaves the selection to the other devices.
            Vector2 pointer = point.ReadValue<Vector2>();
            int pointedAt = OptionAt(pointer);
            if (pointedAt >= 0 && pointer != lastPointer)
                Selected = pointedAt;
            lastPointer = pointer;

            if (submit.WasPressedThisFrame())
                Choose(Selected);
            else if (click.WasPressedThisFrame() && pointedAt >= 0 && pointedAt == adjustable)
                Adjust(pointer.x < Screen.width / 2f ? -1 : 1);
            else if (click.WasPressedThisFrame() && pointedAt >= 0)
                Choose(pointedAt);
            else if (cancel.WasPressedThisFrame())
                Cancelled?.Invoke();
        }

        private void AdjustWith(Vector2 direction)
        {
            bool wasAdjusting = isAdjusting;
            isAdjusting = Mathf.Abs(direction.x) > NavigateThreshold && Mathf.Abs(direction.x) > Mathf.Abs(direction.y);
            if (!isAdjusting || wasAdjusting && Time.unscaledTime < nextAdjustment)
                return;

            nextAdjustment = Time.unscaledTime + (wasAdjusting ? SecondsBetweenRepeats : SecondsBeforeRepeat);
            if (Selected == adjustable)
                Adjust(direction.x > 0f ? 1 : -1);
        }

        private void OnGUI()
        {
            if (style == null)
                style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, wordWrap = true };

            if (HasText)
            {
                GUI.color = BackdropColor;
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }

            style.normal.textColor = Color.white;
            style.fontSize = (int)(0.05f * Screen.height);
            GUI.Label(TitleRect(), title, style);

            style.fontSize = (int)(0.03f * Screen.height);
            if (HasText)
                GUI.Label(TextRect(), text, style);

            for (int i = 0; i < options.Count; i++)
            {
                bool isSelected = i == Selected;
                style.normal.textColor = isSelected ? SelectedColor : OptionColor;
                GUI.Label(OptionRect(i), LabelOf(i), style);
            }
        }

        private string LabelOf(int option)
        {
            // The arrows of an adjustable option point the ways it can go.
            if (option == adjustable)
                return $"<  {options[option]}  >";
            return option == Selected ? $">  {options[option]}  <" : options[option];
        }

        private int OptionAt(Vector2 pointer)
        {
            // The pointer is counted from the bottom of the screen, and rectangles from the top.
            var position = new Vector2(pointer.x, Screen.height - pointer.y);
            for (int i = 0; i < options.Count; i++)
            {
                if (OptionRect(i).Contains(position))
                    return i;
            }

            return -1;
        }

        private Rect TitleRect() => RowRect(0f, TitleHeight);

        private Rect TextRect() => RowRect(TitleHeight + Spacing, TextHeight);

        private Rect OptionRect(int option) => RowRect(OptionsTop + option * (OptionHeight + Spacing), OptionHeight);

        private Rect RowRect(float top, float height)
        {
            float total = OptionsTop + options.Count * (OptionHeight + Spacing);
            float width = HasText ? WidthWithText : Width;
            float unit = Screen.height;
            return new Rect((Screen.width - width * unit) / 2f, ((1f - total) / 2f + top) * unit, width * unit,
                height * unit);
        }
    }
}
