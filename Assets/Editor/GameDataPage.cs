using System;
using System.Collections.Generic;
using System.Linq;
using EldritchShop.Dungeon;
using EldritchShop.Game;
using EldritchShop.Menu;
using EldritchShop.Rhythm;
using EldritchShop.Shop;
using UnityEditor;

namespace EldritchShop.EditorTools
{
    /// <summary>One page of the Game Data window, and the data files that it shows.</summary>
    public sealed class GameDataPage
    {
        public const string DataFolder = "Assets/Data";

        private readonly Type[] types;
        private readonly string folder;

        private GameDataPage(string title, params Type[] types)
        {
            Title = title;
            this.types = types;
        }

        /// <summary>A page with a list to pick one item from, and to add new ones to.</summary>
        private GameDataPage(string title, Type type, string itemName, string folder) : this(title, type)
        {
            ItemName = itemName;
            this.folder = folder;
        }

        public string Title { get; }

        /// <summary>What one item of the list is called, such as "curio". Null on a page without a list.</summary>
        public string ItemName { get; }

        public bool HasList => ItemName != null;

        /// <summary>Sorted by type in the order of the page, then by title.</summary>
        public List<GameData> Items { get; private set; } = new List<GameData>();

        /// <summary>
        /// Finds all game data. A data file of a type that no page asks for still shows, on a last page called Other.
        /// </summary>
        public static List<GameDataPage> FindAll()
        {
            var pages = new List<GameDataPage>
            {
                new GameDataPage("Shop day", typeof(ShopDayData)),
                new GameDataPage("Money and prices", typeof(MoneyData), typeof(HagglingData)),
                new GameDataPage("Curios", typeof(CurioData), "curio", "Curios"),
                new GameDataPage("Customers", typeof(CustomerData), "customer", "Customers"),
                new GameDataPage("Dungeon map", typeof(DungeonData)),
                new GameDataPage("Player", typeof(PlayerData)),
                // The dungeons are here for the routes of their enemies.
                new GameDataPage("Enemies", typeof(EnemyData), typeof(DungeonData)),
                new GameDataPage("Puzzles", typeof(RoomPuzzleData)),
                new GameDataPage("Rhythm and music", typeof(RhythmSettings), typeof(TrackData)),
                new GameDataPage("Sleep texts", typeof(SleepData)),
                new GameDataPage("Look and sound", typeof(LookAndSoundData)),
                new GameDataPage("Testers", typeof(DayTestData), typeof(PuzzleRoomList))
            };

            List<GameData> all = FindData();
            foreach (GameDataPage page in pages)
            {
                page.Items = page.types
                    .SelectMany(type => all.Where(type.IsInstanceOfType).OrderBy(TitleOf, StringComparer.CurrentCulture))
                    .ToList();
            }

            List<GameData> others = all.Except(pages.SelectMany(page => page.Items)).OrderBy(TitleOf).ToList();
            if (others.Count > 0)
                pages.Add(new GameDataPage("Other") { Items = others });
            return pages;
        }

        public static string TitleOf(GameData data)
        {
            using var serialized = new SerializedObject(data);
            string displayName = serialized.FindProperty("displayName")?.stringValue;
            return string.IsNullOrWhiteSpace(displayName) ? ObjectNames.NicifyVariableName(data.name) : displayName;
        }

        /// <summary>The fields of a data file that this page shows.</summary>
        public IEnumerable<SerializedProperty> FieldsOf(SerializedObject serialized)
        {
            bool onlyRoutes = types.Contains(typeof(EnemyData)) && serialized.targetObject is DungeonData;
            SerializedProperty property = serialized.GetIterator();
            for (bool enter = true; property.NextVisible(enter); enter = false)
            {
                if (property.propertyPath != "m_Script" && (!onlyRoutes || property.name == "enemyRoutes"))
                    yield return property.Copy();
            }
        }

        /// <summary>
        /// The fields that hold every searched word, in their name or their text.
        /// The titles of the page and of the data file count for all of their fields.
        /// </summary>
        public IEnumerable<SerializedProperty> Search(SerializedObject serialized, string words)
        {
            string titles = $"{Title} {TitleOf((GameData)serialized.targetObject)}";
            string[] parts = words.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            return FieldsOf(serialized).Where(field =>
            {
                string text = $"{titles} {TextOf(field)}";
                return parts.All(part => text.IndexOf(part, StringComparison.CurrentCultureIgnoreCase) >= 0);
            });
        }

        /// <summary>Creates a data file for a new item, and saves it.</summary>
        public GameData Create(string displayName)
        {
            string file = FileName(displayName);
            string path = AssetDatabase.GenerateUniqueAssetPath($"{DataFolder}/{folder}/{file}.asset");
            var data = (GameData)UnityEngine.ScriptableObject.CreateInstance(types[0]);
            using (var serialized = new SerializedObject(data))
            {
                serialized.FindProperty("displayName").stringValue = displayName.Trim();
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            AssetDatabase.CreateAsset(data, path);
            AssetDatabase.SaveAssetIfDirty(data);
            return data;
        }

        /// <summary>Turns a name such as "Kobold's Bell" into "KoboldsBell".</summary>
        private string FileName(string displayName)
        {
            IEnumerable<string> words = displayName
                .Split((char[])null, StringSplitOptions.RemoveEmptyEntries)
                .Select(word => string.Concat(word.Where(char.IsLetterOrDigit)))
                .Where(word => word.Length > 0)
                .Select(word => char.ToUpperInvariant(word[0]) + word.Substring(1));
            string name = string.Concat(words);
            return name.Length > 0 ? name : $"New{types[0].Name}";
        }

        private static List<GameData> FindData() => AssetDatabase
            .FindAssets($"t:{nameof(UnityEngine.ScriptableObject)}", new[] { DataFolder })
            .Select(guid => AssetDatabase.LoadAssetAtPath<GameData>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(data => data != null)
            .ToList();

        private static string TextOf(SerializedProperty field)
        {
            var texts = new List<string>();
            SerializedProperty inner = field.Copy();
            SerializedProperty end = field.GetEndProperty();
            do
            {
                texts.Add(inner.displayName);
                if (inner.propertyType == SerializedPropertyType.String)
                    texts.Add(inner.stringValue);
                else if (inner.propertyType == SerializedPropertyType.ObjectReference && inner.objectReferenceValue != null)
                    texts.Add(inner.objectReferenceValue is GameData data ? TitleOf(data) : inner.objectReferenceValue.name);
            }
            while (inner.NextVisible(true) && !SerializedProperty.EqualContents(inner, end));

            return string.Join(" ", texts);
        }
    }
}
