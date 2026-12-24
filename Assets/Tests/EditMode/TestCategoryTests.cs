using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using NUnit.Framework.Interfaces;

namespace EldritchShop.Tests
{
    /// <summary>Keeps every test in one category, so that running the categories of a change misses none.</summary>
    [Category("EditorTools")]
    public sealed class TestCategoryTests
    {
        private static readonly string[] Categories =
        {
            "Rhythm", "Dungeon", "Puzzles", "Enemies", "Shop", "Curios", "Customers", "GameFlow", "Menu", "GameData",
            "EditorTools", "Video"
        };

        [Test]
        public void EveryTestHasExactlyOneKnownCategory()
        {
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies()
                .Where(assembly => assembly.GetName().Name.StartsWith("EldritchShop.Tests."))
                .ToArray();
            Assert.That(assemblies.Length, Is.EqualTo(2), "The Edit mode and the Play mode tests.");

            var problems = new List<string>();
            foreach (MethodInfo test in assemblies.SelectMany(assembly => assembly.GetTypes())
                         .SelectMany(type => type.GetMethods()).Where(IsTest))
            {
                string[] categories = CategoriesOf(test.ReflectedType).Concat(CategoriesOf(test)).ToArray();
                if (categories.Length != 1 || !Categories.Contains(categories[0]))
                    problems.Add($"{test.ReflectedType.Name}.{test.Name}: {string.Join(", ", categories)}");
            }

            Assert.That(problems, Is.Empty);
        }

        private static bool IsTest(MethodInfo method) =>
            method.GetCustomAttributes(true).Any(attribute => attribute is ITestBuilder || attribute is ISimpleTestBuilder);

        private static IEnumerable<string> CategoriesOf(MemberInfo member) =>
            member.GetCustomAttributes<CategoryAttribute>(true).Select(category => category.Name);
    }
}
