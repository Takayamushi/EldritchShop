using System;
using UnityEngine;

namespace EldritchShop.EditorTools
{
    /// <summary>A pull request, with the field names that GitHub uses.</summary>
    [Serializable]
    public sealed class PullRequest
    {
        private const int LongestTitle = 40;

        public int number;
        public string title;
        public string state;
        public string merged_at;
        public string html_url;

        public bool IsOpen => state == "open";

        public string Status => IsOpen ? "open" : string.IsNullOrEmpty(merged_at) ? "closed" : "merged";

        /// <summary>Short enough for the toolbar. Open is the usual state, so only the others are named.</summary>
        public string Label
        {
            get
            {
                string shortTitle = title.Length <= LongestTitle
                    ? title
                    : title.Substring(0, LongestTitle - 1).TrimEnd() + "…";
                return IsOpen ? $"PR {number}: {shortTitle}" : $"PR {number} ({Status}): {shortTitle}";
            }
        }

        /// <summary>
        /// Picks the pull request of a branch from GitHub's answer, a list with the newest first.
        /// A branch can be used again after a merge, so an open one comes before the others.
        /// Returns null if the branch has none.
        /// </summary>
        public static PullRequest Pick(string json)
        {
            // JsonUtility cannot read a list that is not inside an object.
            PullRequest[] all = JsonUtility.FromJson<Answer>("{\"items\":" + json + "}").items;
            if (all == null || all.Length == 0)
                return null;
            return Array.Find(all, pullRequest => pullRequest.IsOpen) ?? all[0];
        }

        [Serializable]
        private sealed class Answer
        {
            public PullRequest[] items;
        }
    }
}
