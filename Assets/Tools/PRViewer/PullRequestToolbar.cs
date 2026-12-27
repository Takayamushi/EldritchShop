using System;
using System.IO;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;
using UnityEngine.Networking;

namespace EldritchShop.EditorTools
{
    /// <summary>
    /// Shows next to the play button which pull request is checked out. A click opens it on GitHub.
    /// Unity hides new toolbar elements: right-click the toolbar once to turn it on.
    /// </summary>
    [InitializeOnLoad]
    public static class PullRequestToolbar
    {
        public const string ElementPath = "Eldritch Shop/Pull Request";

        private const string StateKey = "EldritchShop.PullRequestToolbar";
        private const double SecondsBetweenChecks = 2;
        // GitHub answers 60 requests an hour without an account.
        private const double SecondsBeforeAskingAgain = 300;

        private static readonly string ProjectFolder = Path.GetDirectoryName(Application.dataPath);

        private static State state;
        private static GitCheckout checkout;
        private static UnityWebRequest request;
        private static double nextCheck;

        static PullRequestToolbar()
        {
            // Unity loads scripts again on every Play, so the last answer is kept until Unity closes.
            state = JsonUtility.FromJson<State>(SessionState.GetString(StateKey, "{}"));
            GitCheckout.TryRead(ProjectFolder, out checkout);
            if (Application.isBatchMode)
                return;

            EditorApplication.update += CheckNowAndThen;
            EditorApplication.focusChanged += OnFocusChanged;
            AssemblyReloadEvents.beforeAssemblyReload += CancelRequest;
        }

        private static bool HasAnswer => state.askedFor == Address(checkout) && state.askedFor != "";

        [MainToolbarElement(ElementPath, defaultDockPosition = MainToolbarDockPosition.Middle)]
        public static MainToolbarElement Create()
        {
            return new MainToolbarButton(new MainToolbarContent(Label(), Tooltip()), OpenOnGitHub)
            {
                populateContextMenu = menu => menu.AppendAction("Check GitHub Again", _ => Ask())
            };
        }

        private static string Label()
        {
            if (string.IsNullOrEmpty(checkout.Branch))
                return string.IsNullOrEmpty(checkout.Commit) ? "No Git branch" : $"Commit {ShortCommit()}";
            if (!HasAnswer)
                return $"PR …: {checkout.Branch}";
            if (state.failed)
                return $"PR unknown: {checkout.Branch}";
            return state.found ? state.pullRequest.Label : $"No PR: {checkout.Branch}";
        }

        private static string Tooltip()
        {
            if (string.IsNullOrEmpty(checkout.Branch))
                return "No branch is checked out, so there is no pull request to show.";

            string branch = $"Branch: {checkout.Branch}";
            if (HasAnswer && state.failed)
                return $"{branch}\nGitHub could not be reached. Right-click to try again.";
            if (!HasAnswer || !state.found)
                return $"{branch}\nClick to see all pull requests on GitHub.";
            return $"{state.pullRequest.title}\n{branch}\nStatus: {state.pullRequest.Status}\nClick to open it on GitHub.";
        }

        private static string ShortCommit() => checkout.Commit.Substring(0, Math.Min(7, checkout.Commit.Length));

        private static void OpenOnGitHub()
        {
            if (HasAnswer && state.found)
                Application.OpenURL(state.pullRequest.html_url);
            else if (!string.IsNullOrEmpty(checkout.Repository))
                Application.OpenURL($"https://github.com/{checkout.Repository}/pulls");
        }

        private static void CheckNowAndThen()
        {
            if (EditorApplication.timeSinceStartup < nextCheck)
                return;

            nextCheck = EditorApplication.timeSinceStartup + SecondsBetweenChecks;
            if (GitCheckout.TryRead(ProjectFolder, out GitCheckout current) && !current.Equals(checkout))
            {
                checkout = current;
                CancelRequest();
                MainToolbar.Refresh(ElementPath);
            }

            if (!HasAnswer && request == null)
                Ask();
        }

        // A pull request can be opened or merged while Unity is in the background.
        private static void OnFocusChanged(bool focused)
        {
            if (focused && HasAnswer && EditorApplication.timeSinceStartup - state.askedAt > SecondsBeforeAskingAgain)
                Ask();
        }

        private static void Ask()
        {
            string address = Address(checkout);
            if (address == "")
                return;

            CancelRequest();
            UnityWebRequest sent = UnityWebRequest.Get(address);
            sent.timeout = 15;
            request = sent;
            sent.SendWebRequest().completed += _ =>
            {
                // The branch may have changed since, which cancels the request.
                if (request == sent)
                    Receive(address);
            };
        }

        private static void Receive(string address)
        {
            bool failed = request.result != UnityWebRequest.Result.Success;
            PullRequest pullRequest = failed ? null : PullRequest.Pick(request.downloadHandler.text);
            CancelRequest();

            state = new State
            {
                askedFor = address,
                askedAt = EditorApplication.timeSinceStartup,
                failed = failed,
                found = pullRequest != null,
                pullRequest = pullRequest
            };
            SessionState.SetString(StateKey, JsonUtility.ToJson(state));
            MainToolbar.Refresh(ElementPath);
        }

        private static void CancelRequest()
        {
            // Set to null first: disposing can call the completed event.
            UnityWebRequest old = request;
            request = null;
            old?.Dispose();
        }

        private static string Address(GitCheckout from)
        {
            if (string.IsNullOrEmpty(from.Branch) || string.IsNullOrEmpty(from.Repository))
                return "";

            string owner = from.Repository.Split('/')[0];
            string head = Uri.EscapeDataString($"{owner}:{from.Branch}");
            return $"https://api.github.com/repos/{from.Repository}/pulls?state=all&head={head}";
        }

        [Serializable]
        private sealed class State
        {
            public string askedFor = "";
            public double askedAt;
            public bool failed;
            public bool found;
            public PullRequest pullRequest;
        }
    }
}
