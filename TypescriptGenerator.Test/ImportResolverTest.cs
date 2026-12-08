using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using NUnit.Framework;
using TestObjects;
using TypescriptGenerator.Test.EndToEndTestTypes;
using TypescriptGenerator.Objects;
using TypescriptGenerator.Settings;

namespace TypescriptGenerator.Test
{
    [TestFixture]
    public class ImportResolverTest
    {
        private readonly string defaultFilename = "default.d.ts";
        private readonly string defaultEnumFilename = "enums.ts";

        [Test]
        public void NoImportGeneratedIfFileDoesntExist()
        {
            var namespaces = CreateTestNamespaces();
            var namespaceSettings = CreateNamespaceSettings();
            var files = new Dictionary<string, List<TypescriptNamespace>>(); // Empty file list
            var modelsNamespace = namespaces.Take(1).ToList();
            Assume.That(modelsNamespace[0].TranslatedName, Is.EqualTo("Models"));
            var sut = new ImportResolver(
                files,
                [],
                namespaceSettings,
                defaultFilename,
                defaultEnumFilename);

            var actual = sut.ResolveForFile(modelsNamespace, "models.d.ts").ToList();

            Assert.That(actual, Is.Empty);
        }

        [Test]
        public void ResolveForFileReturnsExpectedImports()
        {
            var namespaces = CreateTestNamespaces();
            var namespaceSettings = CreateNamespaceSettings();
            var files = namespaces.GroupBy(x => x.OutputFilename).ToDictionary(g => g.Key, g => g.ToList());
            var modelsNamespace = namespaces.Take(1).ToList();
            Assume.That(modelsNamespace[0].TranslatedName, Is.EqualTo("Models"));
            var sut = new ImportResolver(
                files,
                [],
                namespaceSettings,
                defaultFilename,
                defaultEnumFilename);

            var actual = sut.ResolveForFile(modelsNamespace, "models.d.ts").ToList();

            Assert.That(actual.Count, Is.EqualTo(1));
            Assert.That(actual[0], Is.EqualTo("import { ViewModels } from './viewModels.d';"));
        }

        [Test]
        public void EnumDependencyIsImportedFromConfiguredEnumFile()
        {
            var namespaceSettings = CreateNamespaceSettings();
            var namespaces = new List<TypescriptNamespace>
            {
                CreateNamespaceWithDependency(typeof(ProductType))
            };
            var files = namespaces.GroupBy(x => x.OutputFilename).ToDictionary(g => g.Key, g => g.ToList());
            var sut = new ImportResolver(
                files,
                ["viewModelEnums.ts"],
                namespaceSettings,
                defaultFilename,
                defaultEnumFilename);

            var actual = sut.ResolveForFile(namespaces, "models.d.ts").ToList();

            Assert.That(actual, Is.EqualTo(new[] { "import * as ViewModelEnums from './viewModelEnums';" }));
        }

        [Test]
        public void EnumDependencyIsImportedFromDefaultEnumFile()
        {
            var namespaceSettings = new List<NamespaceSettings>();
            var namespaces = new List<TypescriptNamespace>
            {
                CreateNamespaceWithDependency(typeof(ProductType))
            };
            var files = namespaces.GroupBy(x => x.OutputFilename).ToDictionary(g => g.Key, g => g.ToList());
            var sut = new ImportResolver(
                files,
                [defaultEnumFilename],
                namespaceSettings,
                defaultFilename,
                defaultEnumFilename);

            var actual = sut.ResolveForFile(namespaces, "models.d.ts").ToList();

            Assert.That(actual, Is.EqualTo(new[] { "import * as Enums from './enums';" }));
        }

        [Test]
        public void EnumDependenciesFromDifferentNamespacesAreImportedFromTheirEnumFiles()
        {
            var namespaceSettings = CreateNamespaceSettings();
            var namespaces = new List<TypescriptNamespace>
            {
                CreateNamespaceWithDependency(
                    typeof(ProductType),
                    typeof(AddressType))
            };
            var files = namespaces.GroupBy(x => x.OutputFilename).ToDictionary(g => g.Key, g => g.ToList());
            var sut = new ImportResolver(
                files,
                ["viewModelEnums.ts", defaultEnumFilename],
                namespaceSettings,
                defaultFilename,
                defaultEnumFilename);

            var actual = sut.ResolveForFile(namespaces, "models.d.ts").ToList();

            Assert.That(actual, Is.EquivalentTo(new[]
            {
                "import * as ViewModelEnums from './viewModelEnums';",
                "import * as Enums from './enums';"
            }));
        }

        private static TypescriptNamespace CreateNamespaceWithDependency(params Type[] dependencies)
        {
            var typescriptInterface = new TypescriptInterface(
                "TypescriptGenerator",
                "Models",
                "MyType",
                [],
                dependencies.ToList(),
                [],
                []);
            return new TypescriptNamespace(
                "Models",
                "Models",
                [],
                [typescriptInterface],
                [],
                "models.d.ts");
        }

        private List<NamespaceSettings> CreateNamespaceSettings()
        {
            return new List<NamespaceSettings>
            {
                new NamespaceSettings("TypescriptGenerator")
                {
                    Translation = "Models",
                    Filename = "models.d.ts"
                },
                new NamespaceSettings("TestObjects")
                {
                    Translation = "ViewModels",
                    Filename = "viewModels.d.ts",
                    EnumFilename = "viewModelEnums.ts"
                }
            };
        }

        private static List<TypescriptNamespace> CreateTestNamespaces()
        {
            var namespaces = new List<TypescriptNamespace>
            {
                new TypescriptNamespace(
                    "Models",
                    "Models",
                    new List<string>(),
                    new List<ITypescriptObject>
                    {
                        new TypescriptInterface(
                            "TypescriptGenerator",
                            "Models",
                            "MyType",
                            new List<TypescriptProperty>(),
                            new List<Type>
                            {
                                typeof(Product)
                            },
                            new List<Type>(),
                            new List<string>())
                    },
                    new List<TypescriptNamespace>(),
                    "models.d.ts"),
                new TypescriptNamespace(
                    "ViewModels",
                    "ViewModels",
                    new List<string>(),
                    new List<ITypescriptObject>
                    {
                        new TypescriptInterface(
                            "Testobjects",
                            "ViewModels",
                            "Product",
                            new List<TypescriptProperty>(),
                            new List<Type>(),
                            new List<Type>(),
                            new List<string>())
                    },
                    new List<TypescriptNamespace>(),
                    "viewModels.d.ts")
            };
            return namespaces;
        }
    }
}
