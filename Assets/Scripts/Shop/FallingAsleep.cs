using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EldritchShop.Shop
{
    /// <summary>Darkens the screen and tells, line by line, how the player falls asleep.</summary>
    public sealed class FallingAsleep : MonoBehaviour
    {
        [Tooltip("One text for each evening, starting over after the last. Each line shows on its own.")]
        [SerializeField, TextArea(3, 6)] private string[] evenings;
        [SerializeField, Min(0.1f)] private float secondsPerLine = 3.5f;
        [SerializeField, Min(0.1f)] private float secondsToDarken = 2.5f;
        [SerializeField, Min(0.1f)] private float secondsToFadeIn = 0.8f;

        private GUIStyle style;
        private float darkness;
        private float lineSeconds;

        /// <summary>The line on the screen. Empty while the player is awake.</summary>
        public string Line { get; private set; } = string.Empty;

        private void Awake()
        {
            useGUILayout = false;
            enabled = false;
        }

        /// <summary>Runs until the player is asleep. The screen stays dark afterwards.</summary>
        /// <param name="day">Counts from 1.</param>
        /// <param name="skip">Skips to the next line.</param>
        public IEnumerator Play(int day, InputAction skip)
        {
            enabled = true;
            skip.Enable();
            foreach (string line in evenings[(day - 1) % evenings.Length].Split('\n'))
            {
                Line = line;
                lineSeconds = 0f;
                // The press that led to this line is not meant for it.
                yield return null;
                while (lineSeconds < secondsPerLine && !skip.WasPressedThisFrame())
                    yield return null;
            }
        }

        private void Update()
        {
            lineSeconds += Time.deltaTime;
            darkness = Mathf.MoveTowards(darkness, 1f, Time.deltaTime / secondsToDarken);
        }

        private void OnGUI()
        {
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
                style.normal.textColor = Color.white;
            }

            // In front of every other placeholder.
            GUI.depth = -1;
            var whole = new Rect(0f, 0f, Screen.width, Screen.height);
            GUI.color = new Color(0f, 0f, 0f, darkness);
            GUI.DrawTexture(whole, Texture2D.whiteTexture);

            GUI.color = new Color(0.85f, 0.85f, 1f, Mathf.Clamp01(lineSeconds / secondsToFadeIn));
            style.fontSize = (int)(0.035f * Screen.height);
            GUI.Label(new Rect(0.15f * Screen.width, 0f, 0.7f * Screen.width, Screen.height), Line, style);
            GUI.color = Color.white;
        }
    }
}
