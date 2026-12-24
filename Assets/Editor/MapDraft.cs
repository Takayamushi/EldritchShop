using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace EldritchShop.EditorTools
{
    /// <summary>The text of a map while it is edited. Unity cannot undo changes to a text file, but to this it can.</summary>
    public sealed class MapDraft : ScriptableObject
    {
        [SerializeField] private string text;

        [NonSerialized] private TextAsset map;
        [NonSerialized] private string savedText;

        public string Text => text;

        public static MapDraft Create(TextAsset map)
        {
            var draft = CreateInstance<MapDraft>();
            // Not HideAndDontSave, because that would make the text read-only.
            draft.hideFlags = HideFlags.DontSave | HideFlags.HideInHierarchy;
            draft.map = map;
            draft.Load();
            return draft;
        }

        public bool IsOf(TextAsset other) => map == other;

        /// <summary>Reads the file again, in case something else changed it.</summary>
        public void Load()
        {
            text = map.text.Replace("\r\n", "\n");
            savedText = text;
        }

        /// <summary>Writes the file, if the text was changed here.</summary>
        public void Save()
        {
            if (text == savedText || map == null)
                return;

            savedText = text;
            string lineEnd = map.text.Contains("\r\n") ? "\r\n" : "\n";
            string path = AssetDatabase.GetAssetPath(map);
            File.WriteAllText(path, text.Replace("\n", lineEnd));
            AssetDatabase.ImportAsset(path);
        }
    }
}
