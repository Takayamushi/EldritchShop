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
        private int shownFrame;
        private GUIStyle style;

        /// <summary>The number of the option, counted from 0.</summary>
        public event Action<int> Chosen;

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
            lastPointer = point.ReadValue<Vector2>();
        }

        /// <param name="newText">Stands between the title and the options, on a darkened screen. Can be left out.</param>
        public void Show(string newTitle, IEnumerable<string> newOptions, int selected = 0, string newText = "")
        {
            title = newTitle;
            text = newText;
            options.Clear();
            options.AddRange(newOptions);
            Selected = selected;
            enabled = true;
        }

        public void Choose(int option) => Chosen?.Invoke(option);

        private void Update()
        {
            if (Time.frameCount == shownFrame)
                return;

            float vertical = navigate.ReadValue<Vector2>().y;
            bool wasNavigating = isNavigating;
            isNavigating = Mathf.Abs(vertical) > NavigateThreshold;
            if (isNavigating && !wasNavigating)
                Selected = (Selected + (vertical > 0f ? -1 : 1) + options.Count) % options.Count;

            // A pointer that rests on an option leaves the selection to the other devices.
            Vector2 pointer = point.ReadValue<Vector2>();
            int pointedAt = OptionAt(pointer);
            if (pointedAt >= 0 && pointer != lastPointer)
                Selected = pointedAt;
            lastPointer = pointer;

            if (submit.WasPressedThisFrame())
                Choose(Selected);
            else if (click.WasPressedThisFrame() && pointedAt >= 0)
                Choose(pointedAt);
            else if (cancel.WasPressedThisFrame())
                Cancelled?.Invoke();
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
                GUI.Label(OptionRect(i), isSelected ? $">  {options[i]}  <" : options[i], style);
            }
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
