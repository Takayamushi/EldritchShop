using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EldritchShop.EditorTools;
using EldritchShop.Shop;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace EldritchShop.Tests
{
    /// <summary>Checks the Game Data window: its pages, its search, new items, the map and the window itself.</summary>
    [Category("GameData")]
    public sealed class GameDataWindowTests
    {
        private const string MapPath = "Assets/Data/Dungeons/MapDraftTest.txt";

        private GameDataWindow window;
        private MapDraft draft;
        private string createdPath;

        [TearDown]
        public void CleanUp()
        {
            if (window != null)
                window.Close();
            window = null;

            if (draft != null)
            {
                Undo.ClearUndo(draft);
                Object.DestroyImmediate(draft);
            }

            if (createdPath != null)
                AssetDatabase.DeleteAsset(createdPath);
            createdPath = null;
            if (File.Exists(MapPath))
                AssetDatabase.DeleteAsset(MapPath);
        }

        [Test]
        public void EveryKindOfGameDataHasAFileOnAPage()
        {
            List<GameDataPage> pages = GameDataPage.FindAll();
            Type[] shown = pages.SelectMany(page => page.Items).Select(data => data.GetType()).ToArray();
            Type[] types = typeof(GameData).Assembly.GetTypes()
                .Where(type => !type.IsAbstract && typeof(GameData).IsAssignableFrom(type))
                .ToArray();

            Assert.That(types, Is.Not.Empty);
            foreach (Type type in types)
                Assert.That(shown, Does.Contain(type), $"There is no data file of {type.Name}.");
            Assert.That(pages.Select(page => page.Title), Has.No.Member("Other"));
        }

        [Test]
        public void EveryGameDataFileIsOnAPage()
        {
            GameData[] shown = GameDataPage.FindAll().SelectMany(page => page.Items).ToArray();

            foreach (string guid in AssetDatabase.FindAssets("t:ScriptableObject", new[] { GameDataPage.DataFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var data = AssetDatabase.LoadAssetAtPath<GameData>(path);
                if (data != null)
                    Assert.That(shown, Does.Contain(data), path);
            }
        }

        [Test]
        public void EveryItemOfAPageHasFields()
        {
            foreach (GameDataPage page in GameDataPage.FindAll())
            {
                Assert.That(page.Items, Is.Not.Empty, page.Title);
                foreach (GameData data in page.Items)
                {
                    using var serialized = new SerializedObject(data);
                    Assert.That(page.FieldsOf(serialized).Count(), Is.GreaterThan(0), $"{page.Title}: {data.name}");
                }
            }
        }

        [Test]
        public void SearchingFindsFieldsByTheirNames()
        {
            Assert.That(Search("opening hour"), Does.Contain("openingHour"));
        }

        [Test]
        public void SearchingFindsACurioByItsName()
        {
            var curio = (CurioData)Page("Curios").Items[0];

            Assert.That(Search(curio.DisplayName), Does.Contain("displayName"));
        }

        [Test]
        public void SearchingForNonsenseFindsNothing()
        {
            Assert.That(Search("qzxvkj"), Is.Empty);
        }

        [Test]
        public void ANewCurioGetsAFileNamedAfterIt()
        {
            GameData data = Page("Curios").Create("Test Kobold's Bell");
            createdPath = AssetDatabase.GetAssetPath(data);

            Assert.That(createdPath, Is.EqualTo("Assets/Data/Curios/TestKoboldsBell.asset"));
            Assert.That(((CurioData)data).DisplayName, Is.EqualTo("Test Kobold's Bell"));
            Assert.That(data.FindProblem(), Is.Empty);
            Assert.That(Page("Curios").Items, Does.Contain(data));
        }

        [Test]
        public void AChangedMapIsWrittenToItsFileAndCanBeUndone()
        {
            const string original = "###\n#P#\n###\n";
            const string changed = "###\n#X#\n#P#\n###\n";
            File.WriteAllText(MapPath, original);
            AssetDatabase.ImportAsset(MapPath);
            draft = MapDraft.Create(AssetDatabase.LoadAssetAtPath<TextAsset>(MapPath));

            Undo.IncrementCurrentGroup();
            using (var serialized = new SerializedObject(draft))
            {
                serialized.FindProperty("text").stringValue = changed;
                serialized.ApplyModifiedProperties();
            }

            draft.Save();
            Assert.That(File.ReadAllText(MapPath), Is.EqualTo(changed));

            Undo.PerformUndo();
            draft.Save();
            Assert.That(File.ReadAllText(MapPath), Is.EqualTo(original));
        }

        [UnityTest]
        public IEnumerator TheWindowShowsTheFieldsOfEveryPage()
        {
            // Without a graphics device, as on a build server, no window can be drawn.
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("There is no graphics device to draw the window with.");

            GameDataWindow.Open();
            window = EditorWindow.GetWindow<GameDataWindow>();
            for (int frame = 0; frame < 100 && window.rootVisualElement.Q<ToolbarSearchField>() == null; frame++)
                yield return null;
            Assert.That(window.rootVisualElement.Q<ToolbarSearchField>(), Is.Not.Null, "The window was not built.");

            foreach (GameDataPage page in GameDataPage.FindAll())
            {
                window.ShowPage(page.Title);
                Assert.That(CountFields(), Is.GreaterThan(0), page.Title);
                // Gives the fields the time to bind, so that an error of theirs fails this test.
                yield return null;
            }

            window.Search("opening hour");
            Assert.That(CountFields(), Is.GreaterThan(0), "The search shows nothing.");
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        private int CountFields() => window.rootVisualElement.Query<PropertyField>().ToList().Count;

        private static GameDataPage Page(string title) => GameDataPage.FindAll().Single(page => page.Title == title);

        /// <summary>The names of the fields that hold the words, on all pages.</summary>
        private static List<string> Search(string words)
        {
            var found = new List<string>();
            foreach (GameDataPage page in GameDataPage.FindAll())
            {
                foreach (GameData data in page.Items)
                {
                    using var serialized = new SerializedObject(data);
                    found.AddRange(page.Search(serialized, words).Select(field => field.name));
                }
            }

            return found;
        }
    }
}
