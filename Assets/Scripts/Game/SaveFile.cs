using System;
using System.IO;
using UnityEngine;

namespace EldritchShop.Game
{
    /// <summary>The one saved game on this computer.</summary>
    public static class SaveFile
    {
        private const string FileName = "save.json";

        /// <summary>Tests set this, so that they leave the player's own game alone. Null for the usual folder.</summary>
        public static string FolderOverride { get; set; }

        public static string FilePath => Path.Combine(FolderOverride ?? Application.persistentDataPath, FileName);

        /// <returns>False if the game could not be written.</returns>
        public static bool Write(SavedGame game)
        {
            try
            {
                // Written beside the old one first, so that closing the game halfway loses nothing.
                string unfinished = FilePath + ".new";
                File.WriteAllText(unfinished, JsonUtility.ToJson(game, true));
                if (File.Exists(FilePath))
                    File.Replace(unfinished, FilePath, null);
                else
                    File.Move(unfinished, FilePath);
                return true;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Debug.LogError($"The game could not be saved: {exception.Message}");
                return false;
            }
        }

        /// <returns>Null if there is no saved game, or none that can be read.</returns>
        public static SavedGame Read(CurioCatalog catalog)
        {
            if (!File.Exists(FilePath))
                return null;

            try
            {
                var game = JsonUtility.FromJson<SavedGame>(File.ReadAllText(FilePath));
                if (game != null && game.Fits(catalog))
                    return game;
                Debug.LogWarning($"The saved game in {FilePath} does not fit this version of the game.");
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException
                || exception is ArgumentException)
            {
                Debug.LogWarning($"The saved game could not be read: {exception.Message}");
            }

            return null;
        }
    }
}
