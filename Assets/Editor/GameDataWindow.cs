using System;
using System.Collections.Generic;
using System.Linq;
using EldritchShop.Dungeon;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace EldritchShop.EditorTools
{
    /// <summary>
    /// All values of the game that can be adjusted, in one window. New fields of a data class show by themselves.
    /// </summary>
    public sealed class GameDataWindow : EditorWindow
    {
        private const string MapLegend =
            "#  wall\n.  floor\nP  start\nX  exit\n^  harmful tile\nC  curio\nE  enemy\n+  weak spot";

        private static readonly Color LineColor = new Color(0f, 0f, 0f, 0.35f);

        // These survive when Unity loads the scripts again.
        [SerializeField] private string pageTitle;
        [SerializeField] private GameData selectedItem;
        [SerializeField] private string searchedWords = string.Empty;

        private readonly List<GameData> shownData = new List<GameData>();
        private readonly List<MapDraft> drafts = new List<MapDraft>();
        private List<GameDataPage> pages = new List<GameDataPage>();
        private ListView pageList;
        private VisualElement itemColumn;
        private ListView itemList;
        private ScrollView content;

        private GameDataPage Page => pages.Find(page => page.Title == pageTitle) ?? pages[0];

        [MenuItem("Eldritch Shop/Game Data")]
        public static void Open()
        {
            var window = GetWindow<GameDataWindow>("Game Data");
            window.minSize = new Vector2(640f, 360f);
        }

        private void OnEnable() => Undo.undoRedoPerformed += SaveDrafts;

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= SaveDrafts;
            SaveShownData();
            foreach (MapDraft draft in drafts)
                DestroyImmediate(draft);
            drafts.Clear();
        }

        private void CreateGUI()
        {
            var toolbar = new Toolbar();
            var search = new ToolbarSearchField { value = searchedWords, tooltip = "Search all game data" };
            search.style.width = 300f;
            search.RegisterValueChangedCallback(change => Search(change.newValue));
            var note = new Label("Changes are saved at once. Ctrl+Z undoes them.");
            note.style.marginLeft = StyleKeyword.Auto;
            note.style.marginRight = 6f;
            note.style.unityTextAlign = TextAnchor.MiddleRight;
            note.style.opacity = 0.7f;
            toolbar.Add(search);
            toolbar.Add(note);

            pageList = CreateList(index => pages[index].Title);
            pageList.selectionChanged += picked => ShowPage(picked.Cast<GameDataPage>().FirstOrDefault()?.Title ?? pageTitle);

            itemList = CreateList(index => GameDataPage.TitleOf(Page.Items[index]));
            itemList.selectionChanged += picked => ShowItem(picked.Cast<GameData>().FirstOrDefault() ?? selectedItem);

            itemColumn = new VisualElement();
            content = new ScrollView { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            content.style.flexGrow = 1f;
            // Inside of the scrolled area, because the arrows of lists stick out to the left and fields to the right.
            content.contentContainer.style.paddingLeft = 15f;
            content.contentContainer.style.paddingRight = 4f;
            content.style.paddingRight = 10f;
            content.style.paddingTop = 8f;

            var columns = new VisualElement();
            columns.style.flexDirection = FlexDirection.Row;
            columns.style.flexGrow = 1f;
            columns.Add(CreateColumn(new VisualElement(), 160f, pageList));
            columns.Add(CreateColumn(itemColumn, 200f, itemList));
            columns.Add(content);

            rootVisualElement.Add(toolbar);
            rootVisualElement.Add(columns);
            FindPages();
        }

        private void OnProjectChange()
        {
            // Only when files came or went, since a redraw would interrupt typing.
            if (content != null && !GameDataPage.FindAll().SelectMany(page => page.Items)
                    .SequenceEqual(pages.SelectMany(page => page.Items)))
                FindPages();
        }

        /// <param name="title">Such as "Curios".</param>
        public void ShowPage(string title)
        {
            pageTitle = title;
            ClearSearch();
            Redraw();
        }

        public void ShowItem(GameData item)
        {
            selectedItem = item;
            ClearSearch();
            Redraw();
        }

        /// <summary>Shows the fields of all pages that hold these words. Without any, shows the page again.</summary>
        public void Search(string words)
        {
            searchedWords = words;
            Redraw();
        }

        private void ClearSearch()
        {
            searchedWords = string.Empty;
            rootVisualElement.Q<ToolbarSearchField>().SetValueWithoutNotify(string.Empty);
        }

        private void FindPages()
        {
            pages = GameDataPage.FindAll();
            pageList.itemsSource = pages;
            pageList.RefreshItems();
            Redraw();
        }

        private void Redraw()
        {
            SaveShownData();
            shownData.Clear();
            content.Clear();
            content.scrollOffset = Vector2.zero;

            bool isSearch = !string.IsNullOrWhiteSpace(searchedWords);
            itemColumn.style.display = Page.HasList && !isSearch ? DisplayStyle.Flex : DisplayStyle.None;
            if (isSearch)
            {
                pageList.SetSelectionWithoutNotify(new int[0]);
                DrawSearch();
                return;
            }

            pageList.SetSelectionWithoutNotify(new[] { pages.IndexOf(Page) });
            if (Page.HasList)
                DrawList();
            else
                DrawPage();
        }

        private void DrawPage()
        {
            foreach (GameData data in Page.Items)
            {
                var serialized = new SerializedObject(data);
                DrawData(data, serialized, Page.Items.Count == 1 ? Page.Title : GameDataPage.TitleOf(data),
                    Page.FieldsOf(serialized), Page.Title == "Dungeon map");
            }
        }

        private void DrawList()
        {
            if (!Page.Items.Contains(selectedItem))
                selectedItem = Page.Items.FirstOrDefault();
            itemList.itemsSource = Page.Items;
            itemList.RefreshItems();
            itemList.SetSelectionWithoutNotify(new[] { Page.Items.IndexOf(selectedItem) });

            itemColumn.Q("New Item")?.RemoveFromHierarchy();
            itemColumn.Add(CreateNewItemForm(Page));

            if (selectedItem == null)
                return;
            var serialized = new SerializedObject(selectedItem);
            DrawData(selectedItem, serialized, GameDataPage.TitleOf(selectedItem), Page.FieldsOf(serialized), false);
        }

        private void DrawSearch()
        {
            var found = new HashSet<(GameData, string)>();
            foreach (GameDataPage page in pages)
            {
                foreach (GameData data in page.Items)
                {
                    var serialized = new SerializedObject(data);
                    // The routes of the enemies are on two pages.
                    List<SerializedProperty> fields = page.Search(serialized, searchedWords)
                        .Where(field => found.Add((data, field.propertyPath)))
                        .ToList();
                    if (fields.Count > 0)
                        DrawData(data, serialized, $"{page.Title}: {GameDataPage.TitleOf(data)}", fields, false);
                }
            }

            if (found.Count == 0)
                content.Add(new Label("Nothing found."));
        }

        private void DrawData(GameData data, SerializedObject serialized, string title,
            IEnumerable<SerializedProperty> fields, bool withMap)
        {
            shownData.Add(data);
            var section = new VisualElement();
            section.style.marginBottom = 24f;
            // Lines up the fields, as in the Inspector.
            section.AddToClassList(InspectorElement.ussClassName);

            var heading = new Label(title);
            heading.style.fontSize = 16f;
            heading.style.unityFontStyleAndWeight = FontStyle.Bold;
            heading.style.marginBottom = 4f;
            // Finds the file, such as to delete it.
            var showFile = new Button(() => EditorGUIUtility.PingObject(data)) { text = "Show file" };
            // Ends where the fields end.
            showFile.style.marginRight = -2f;
            var top = new VisualElement();
            top.style.flexDirection = FlexDirection.Row;
            top.style.justifyContent = Justify.SpaceBetween;
            top.Add(heading);
            top.Add(showFile);
            section.Add(top);

            var summary = new Label();
            summary.style.whiteSpace = WhiteSpace.Normal;
            summary.style.opacity = 0.7f;
            var problem = new HelpBox(string.Empty, HelpBoxMessageType.Warning);
            section.Add(summary);
            section.Add(problem);

            void Check()
            {
                summary.text = data.Summary;
                summary.style.display = summary.text.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                problem.text = data.FindProblem();
                problem.style.display = problem.text.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            }

            TextAsset map = withMap ? ((DungeonData)data).Map : null;
            if (map != null)
                section.Add(CreateMapEditor(map, Check));

            foreach (SerializedProperty field in fields)
            {
                var fieldElement = new PropertyField(field);
                fieldElement.BindProperty(field);
                section.Add(fieldElement);
            }

            section.TrackSerializedObjectValue(serialized, _ =>
            {
                AssetDatabase.SaveAssetIfDirty(data);
                Check();
                if (withMap && ((DungeonData)data).Map != map)
                    Redraw();
                if (Page.HasList && shownData.Count == 1)
                {
                    heading.text = GameDataPage.TitleOf(data);
                    itemList.RefreshItems();
                }
            });

            Check();
            content.Add(section);
        }

        private VisualElement CreateMapEditor(TextAsset map, Action onChange)
        {
            MapDraft draft = drafts.Find(existing => existing.IsOf(map));
            if (draft == null)
            {
                draft = MapDraft.Create(map);
                drafts.Add(draft);
            }
            else
            {
                draft.Load();
            }

            var serialized = new SerializedObject(draft);
            var text = new TextField { multiline = true };
            // The letters of a map only line up when all are equally wide. This font is a part of Unity's editor.
            var font = (Font)EditorGUIUtility.Load("Fonts/RobotoMono/RobotoMono-Regular.ttf");
            if (font != null)
                text.style.unityFontDefinition = FontDefinition.FromFont(font);
            text.style.fontSize = 13f;
            text.BindProperty(serialized.FindProperty("text"));
            text.TrackSerializedObjectValue(serialized, _ =>
            {
                draft.Save();
                onChange();
            });

            var legend = new Label(MapLegend);
            legend.style.marginLeft = 16f;
            legend.style.opacity = 0.7f;

            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.marginTop = 4f;
            row.style.marginBottom = 8f;
            row.Add(text);
            row.Add(legend);
            return row;
        }

        private VisualElement CreateNewItemForm(GameDataPage page)
        {
            var displayName = new TextField { tooltip = $"The name of the new {page.ItemName}" };
            displayName.textEdition.placeholder = $"Name of a new {page.ItemName}";
            var create = new Button(() =>
            {
                selectedItem = page.Create(displayName.value);
                FindPages();
            })
            {
                text = $"New {page.ItemName}"
            };
            create.SetEnabled(false);
            displayName.RegisterValueChangedCallback(change =>
                create.SetEnabled(!string.IsNullOrWhiteSpace(change.newValue)));

            var form = new VisualElement { name = "New Item" };
            form.style.flexShrink = 0f;
            form.style.marginTop = 8f;
            form.style.marginBottom = 8f;
            form.Add(displayName);
            form.Add(create);
            return form;
        }

        private static VisualElement CreateColumn(VisualElement column, float width, ListView list)
        {
            column.style.width = width;
            column.style.flexShrink = 0f;
            column.style.borderRightWidth = 1f;
            column.style.borderRightColor = LineColor;
            column.Add(list);
            return column;
        }

        private static ListView CreateList(Func<int, string> titleOf)
        {
            var list = new ListView
            {
                fixedItemHeight = 24f,
                selectionType = SelectionType.Single,
                makeItem = () =>
                {
                    var label = new Label();
                    label.style.unityTextAlign = TextAnchor.MiddleLeft;
                    label.style.paddingLeft = 10f;
                    return label;
                },
                bindItem = (element, index) => ((Label)element).text = titleOf(index)
            };
            list.style.flexShrink = 1f;
            return list;
        }

        private void SaveShownData()
        {
            foreach (GameData data in shownData.Where(data => data != null))
                AssetDatabase.SaveAssetIfDirty(data);
            SaveDrafts();
        }

        private void SaveDrafts()
        {
            foreach (MapDraft draft in drafts)
                draft.Save();
        }
    }
}
