using System;
using EldritchShop.Rhythm;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EldritchShop.Dungeon
{
    /// <summary>For the test room: changes the BPM and window with keys, and shows how inputs were judged.</summary>
    public sealed class RhythmTestControls : MonoBehaviour
    {
        private const double BpmStep = 10;
        private const double MinBpm = 60;
        private const double MaxBpm = 200;
        private const float WindowStep = 0.02f;
        private const float MinWindow = 0.05f;
        private const float MaxWindow = 0.45f;

        [SerializeField] private BeatClock clock;
        [SerializeField] private PlayerMovement movement;

        private readonly GUIContent content = new GUIContent();
        private GUIStyle style;
        private string lastAttempt = "none yet";
        private int onBeatCount;
        private int offBeatCount;
        private double shownBpm;
        private float shownWindow;
        private bool isDirty = true;

        private void Awake() => useGUILayout = false;

        private void OnEnable() => movement.MoveAttempted += Record;

        private void OnDisable() => movement.MoveAttempted -= Record;

        private void Update()
        {
            if (!clock.IsRunning)
                return;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.leftBracketKey.wasPressedThisFrame)
                    ChangeBpm(-BpmStep);
                if (keyboard.rightBracketKey.wasPressedThisFrame)
                    ChangeBpm(BpmStep);
                if (keyboard.minusKey.wasPressedThisFrame)
                    ChangeWindow(-WindowStep);
                if (keyboard.equalsKey.wasPressedThisFrame)
                    ChangeWindow(WindowStep);
            }

            if (isDirty || clock.Map.Bpm != shownBpm || clock.WindowFraction != shownWindow)
                RebuildText();
        }

        private void ChangeBpm(double change)
        {
            double bpm = Math.Min(MaxBpm, Math.Max(MinBpm, clock.Map.Bpm + change));
            if (bpm != clock.Map.Bpm)
                clock.Play(null, new BeatMap(bpm, clock.Map.FirstBeatTime));
        }

        private void ChangeWindow(float change)
        {
            // Rounded so that repeated steps do not drift.
            float window = Mathf.Round((clock.WindowFraction + change) * 100f) / 100f;
            clock.WindowFraction = Mathf.Clamp(window, MinWindow, MaxWindow);
        }

        private void Record(MoveAttempt attempt)
        {
            if (attempt.Judgement.IsOnBeat)
                onBeatCount++;
            else
                offBeatCount++;

            int milliseconds = (int)Math.Round(attempt.Judgement.Offset * 1000);
            string timing = milliseconds == 0
                ? "exactly on time"
                : $"{Math.Abs(milliseconds)} ms {(milliseconds < 0 ? "early" : "late")}";
            lastAttempt = $"{Describe(attempt.Result)}, {timing}";
            isDirty = true;
        }

        private static string Describe(MoveResult result)
        {
            switch (result)
            {
                case MoveResult.Moved:
                    return "moved";
                case MoveResult.Blocked:
                    return "on beat, blocked by a wall";
                case MoveResult.OffBeat:
                    return "off beat";
                default:
                    return "beat already used";
            }
        }

        private void RebuildText()
        {
            shownBpm = clock.Map.Bpm;
            shownWindow = clock.WindowFraction;
            isDirty = false;

            double windowMilliseconds = shownWindow * clock.Map.SecondsPerBeat * 1000;
            content.text =
                $"BPM: {shownBpm:0}\n" +
                $"Window: {shownWindow:0.00} of a beat (+/- {windowMilliseconds:0} ms)\n" +
                $"Last input: {lastAttempt}\n" +
                $"On beat: {onBeatCount}   Off beat: {offBeatCount}\n" +
                "\n" +
                "Move: WASD, arrows or gamepad\n" +
                "[ and ]: BPM down and up\n" +
                "- and =: window narrower and wider";
        }

        private void OnGUI()
        {
            if (string.IsNullOrEmpty(content.text))
                return;

            if (style == null)
            {
                style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, wordWrap = false };
                style.normal.textColor = Color.white;
                style.padding = new RectOffset(12, 12, 10, 10);
            }

            // 24 pixels at 1080p.
            style.fontSize = Mathf.Max(12, Screen.height / 45);
            GUI.Box(new Rect(new Vector2(16f, 16f), style.CalcSize(content)), content, style);
        }
    }
}
