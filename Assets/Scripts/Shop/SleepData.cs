using System;
using System.Collections.Generic;
using UnityEngine;

namespace EldritchShop.Shop
{
    [CreateAssetMenu(menuName = "Eldritch Shop/Sleep", fileName = "Sleep")]
    public sealed class SleepData : GameData
    {
        [Tooltip("One text for each evening, starting over after the last. Each line shows on its own.")]
        [SerializeField, TextArea(3, 6)] private string[] evenings = Array.Empty<string>();
        [SerializeField, Min(0.1f)] private float secondsPerLine = 3.5f;
        [SerializeField, Min(0.1f)] private float secondsToDarken = 2.5f;
        [SerializeField, Min(0.1f)] private float secondsToFadeIn = 0.8f;

        public IReadOnlyList<string> Evenings => evenings;
        public float SecondsPerLine => secondsPerLine;
        public float SecondsToDarken => secondsToDarken;
        public float SecondsToFadeIn => secondsToFadeIn;

        public override string FindProblem() => evenings.Length == 0 ? "There has to be a text for an evening." : string.Empty;
    }
}
