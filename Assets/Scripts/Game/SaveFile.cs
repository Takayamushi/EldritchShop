using System.IO;
using UnityEngine;

namespace EldritchShop.Game
{
    /// <summary>The one saved game, as a file beside the player's other data.</summary>
    public static class SaveFile
    {
        private const string FileName = "savegame.json";

        /// <summary>The folder of the save. Tests point it at a folder of their own.</summary>
        public static string Folder { get; set; } = Application.persistentDataPath;

        public static string Path => System.IO.Path.Combine(Folder, FileName);

        public static bool Exists => File.Exists(Path);

        public static void Write(GameSave save) => File.WriteAllText(Path, JsonUtility.ToJson(save, true));

        public static GameSave Read() => JsonUtility.FromJson<GameSave>(File.ReadAllText(Path));

        public static void Delete()
        {
            if (Exists)
                File.Delete(Path);
        }
    }
}
