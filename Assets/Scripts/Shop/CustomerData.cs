using System;
using System.Collections.Generic;
using UnityEngine;

namespace EldritchShop.Shop
{
    /// <summary>How hard a customer is to haggle with, from easiest to hardest.</summary>
    public enum HagglingStyle
    {
        /// <summary>Patient, and accepts a fair price quickly.</summary>
        Easy,

        /// <summary>Persistent, and needs to feel they won the deal.</summary>
        Medium,

        /// <summary>Rejects the first offer and loses patience fast.</summary>
        Hard
    }

    [Serializable]
    public sealed class CustomerRequest
    {
        [Tooltip("What the customer is looking for, such as \"Something that keeps the house quiet at night\".")]
        [SerializeField, TextArea] private string description;
        [Tooltip("Any one of these satisfies the customer.")]
        [SerializeField] private CurioData[] matchingCurios = Array.Empty<CurioData>();

        public string Description => description;
        public IReadOnlyList<CurioData> MatchingCurios => matchingCurios;

        public bool IsFulfilledBy(CurioData curio) => curio != null && Array.IndexOf(matchingCurios, curio) >= 0;
    }

    [CreateAssetMenu(menuName = "Eldritch Shop/Customer", fileName = "Customer")]
    public sealed class CustomerData : GameData
    {
        [SerializeField] private string displayName;
        [Tooltip("Flavors how the customer speaks and behaves.")]
        [SerializeField, TextArea] private string peculiarities;
        [SerializeField] private HagglingStyle hagglingStyle;
        [Tooltip("Point toward the general direction of the dream rather than specific events.")]
        [SerializeField, TextArea] private string[] dreamHints = Array.Empty<string>();
        [SerializeField] private CustomerRequest[] requests = Array.Empty<CustomerRequest>();

        public string DisplayName => displayName;
        public string FirstName => displayName.Split(' ')[0];
        public string Peculiarities => peculiarities;
        public HagglingStyle HagglingStyle => hagglingStyle;
        public IReadOnlyList<string> DreamHints => dreamHints;
        public IReadOnlyList<CustomerRequest> Requests => requests;

        public override string FindProblem()
        {
            if (string.IsNullOrWhiteSpace(displayName))
                return "The customer needs a name.";
            return requests.Length == 0 ? "A customer without a request cannot visit the shop." : string.Empty;
        }
    }
}
