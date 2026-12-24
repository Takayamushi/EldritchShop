using System;
using System.Collections.Generic;
using EldritchShop.Shop;
using UnityEngine;

namespace EldritchShop.Menu
{
    [CreateAssetMenu(menuName = "Eldritch Shop/Day Test", fileName = "DayTest")]
    public sealed class DayTestData : GameData
    {
        [Tooltip("What the Day Tester brings back from a made-up night.")]
        [SerializeField] private CurioData[] finds = Array.Empty<CurioData>();

        public IReadOnlyList<CurioData> Finds => finds;

        public override string FindProblem() =>
            Array.Exists(finds, curio => curio == null) ? "One of the finds is empty." : string.Empty;
    }
}
