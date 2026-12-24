using System;
using System.Collections.Generic;
using System.Linq;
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
        [Tooltip("What the customer is looking for, such as \"Something that keeps the house quiet at night\". "
            + "The player only reads it if there are no lines.")]
        [SerializeField, TextArea] private string description;
        [Tooltip("What the customer says, one line at a time. They hint at the request in the customer's own voice. "
            + "The player can still read the last one while looking around the shop.")]
        [SerializeField, TextArea] private string[] lines = Array.Empty<string>();
        [Tooltip("Any one of these satisfies the customer.")]
        [SerializeField] private CurioData[] matchingCurios = Array.Empty<CurioData>();

        public string Description => description;

        /// <summary>What the customer says, from the first line to the last. There is always at least one.</summary>
        public IReadOnlyList<string> Lines => lines.Length > 0 ? lines : new[] { description };

        /// <summary>The last line, which sums up the request in the customer's own words.</summary>
        public string Reminder => Lines[Lines.Count - 1];

        public IReadOnlyList<CurioData> MatchingCurios => matchingCurios;

        internal bool HasEmptyLine => lines.Any(string.IsNullOrWhiteSpace);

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
            if (requests.Length == 0)
                return "A customer without a request cannot visit the shop.";
            return requests.Any(request => request.HasEmptyLine) ? "One of the lines to say is empty." : string.Empty;
        }
    }
}
