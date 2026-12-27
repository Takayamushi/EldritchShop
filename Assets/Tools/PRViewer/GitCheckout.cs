using System;
using System.IO;
using System.Text.RegularExpressions;

namespace EldritchShop.EditorTools
{
    /// <summary>
    /// What a folder has checked out, read from Git's own files, so that it is quick to check and
    /// does not need the git program.
    /// </summary>
    public readonly struct GitCheckout : IEquatable<GitCheckout>
    {
        private const string BranchPrefix = "ref: refs/heads/";

        /// <summary>Empty when no branch is checked out, only a commit.</summary>
        public readonly string Branch;
        public readonly string Commit;
        /// <summary>Owner and name on GitHub, such as "owner/game". Empty if there is none.</summary>
        public readonly string Repository;

        public GitCheckout(string branch, string commit, string repository)
        {
            Branch = branch;
            Commit = commit;
            Repository = repository;
        }

        /// <summary>Returns false if the folder is not a Git checkout.</summary>
        public static bool TryRead(string folder, out GitCheckout checkout)
        {
            checkout = default;
            try
            {
                string gitFolder = FindGitFolder(folder);
                if (gitFolder == null)
                    return false;

                string head = File.ReadAllText(Path.Combine(gitFolder, "HEAD")).Trim();
                bool onBranch = head.StartsWith(BranchPrefix, StringComparison.Ordinal);
                string config = File.ReadAllText(Path.Combine(FindSharedFolder(gitFolder), "config"));
                checkout = new GitCheckout(
                    onBranch ? head.Substring(BranchPrefix.Length) : "",
                    onBranch ? "" : head,
                    FindRepository(config));
                return true;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                // Git may be writing the file right now.
                return false;
            }
        }

        /// <summary>Finds the GitHub repository of the remote called origin in the text of a Git config file.</summary>
        public static string FindRepository(string config)
        {
            Match origin = Regex.Match(config, @"\[remote ""origin""\][^\[]*?\burl\s*=\s*(\S+)");
            if (!origin.Success)
                return "";

            Match repository = Regex.Match(
                origin.Groups[1].Value, @"github\.com[:/]([^/\s]+/[^/\s]+?)(\.git)?/?$", RegexOptions.IgnoreCase);
            return repository.Success ? repository.Groups[1].Value : "";
        }

        public bool Equals(GitCheckout other) =>
            Branch == other.Branch && Commit == other.Commit && Repository == other.Repository;

        public override bool Equals(object other) => other is GitCheckout checkout && Equals(checkout);

        public override int GetHashCode() => (Branch, Commit, Repository).GetHashCode();

        private static string FindGitFolder(string folder)
        {
            string path = Path.Combine(folder, ".git");
            if (Directory.Exists(path))
                return path;
            if (!File.Exists(path))
                return null;

            // In a worktree, .git is a file that names the real folder.
            string target = File.ReadAllText(path).Trim().Substring("gitdir:".Length).Trim();
            return Path.Combine(folder, target);
        }

        // Worktrees share the config of the main checkout.
        private static string FindSharedFolder(string gitFolder)
        {
            string link = Path.Combine(gitFolder, "commondir");
            return File.Exists(link) ? Path.Combine(gitFolder, File.ReadAllText(link).Trim()) : gitFolder;
        }
    }
}
