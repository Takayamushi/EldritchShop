using System.Linq;
using EldritchShop.Game;
using EldritchShop.Shop;
using UnityEditor;

namespace EldritchShop.EditorTools
{
    /// <summary>Lists every curio in the catalog for saved games, whenever a curio file changes.</summary>
    public sealed class CurioCatalogUpdater : AssetPostprocessor
    {
        public const string CatalogPath = "Assets/Save/CurioCatalog.asset";
        private const string CurioFolder = "Assets/Data/Curios";

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved,
            string[] movedFrom)
        {
            if (imported.Concat(deleted).Concat(moved).Concat(movedFrom).Any(path => path.StartsWith(CurioFolder)))
                EditorApplication.delayCall += Update;
        }

        private static void Update()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CurioCatalog>(CatalogPath);
            if (catalog == null)
                return;

            var entries = AssetDatabase.FindAssets($"t:{nameof(CurioData)}", new[] { CurioFolder })
                .OrderBy(id => id)
                .Select(id => new CurioCatalog.Entry
                {
                    id = id,
                    curio = AssetDatabase.LoadAssetAtPath<CurioData>(AssetDatabase.GUIDToAssetPath(id))
                })
                .ToArray();
            if (catalog.Entries.SequenceEqual(entries))
                return;

            catalog.Fill(entries);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssetIfDirty(catalog);
        }
    }
}
