using System;
using System.IO;
using NUnit.Framework;
using TestObjects;
using TypescriptGenerator.Test.EndToEndTestTypes;
using TypescriptGenerator.Test.EnumFilesTestTypes;

namespace TypescriptGenerator.Test
{
    [TestFixture]
    public class EnumFilesTest
    {
        private string outputDirectory;

        [SetUp]
        public void CreateOutputDirectory()
        {
            outputDirectory = Path.Combine(Path.GetTempPath(), "TypescriptGeneratorEnumFilesTest", Guid.NewGuid().ToString());
            Directory.CreateDirectory(outputDirectory);
        }

        [TearDown]
        public void DeleteOutputDirectory()
        {
            Directory.Delete(outputDirectory, true);
        }

        [Test]
        public void ModelWithEnumsFromDifferentNamespacesImportsEachEnumFile()
        {
            var sut = CreateGenerator("productEnums.ts");

            sut.Generate();

            var modelsFileContent = ReadOutputFile("models.d.ts");
            Assert.That(modelsFileContent, Contains.Substring("import * as ProductEnums from './productEnums';"));
            Assert.That(modelsFileContent, Contains.Substring("import * as Enums from './enums';"));
            Assert.That(modelsFileContent, Contains.Substring("productType: ProductEnums.ProductType;"));
            Assert.That(modelsFileContent, Contains.Substring("addressType: Enums.AddressType;"));
            Assert.That(ReadOutputFile("productEnums.ts"), Contains.Substring("export enum ProductType"));
            Assert.That(ReadOutputFile("productEnums.ts"), Does.Not.Contain("AddressType"));
            Assert.That(ReadOutputFile("enums.ts"), Contains.Substring("export enum AddressType"));
            Assert.That(ReadOutputFile("enums.ts"), Does.Not.Contain("ProductType"));
        }

        [Test]
        public void EnumFilesWithSameAliasThrow()
        {
            var sut = CreateGenerator("enums.d.ts");

            Assert.That(() => sut.Generate(), Throws.InvalidOperationException.With.Message.Contains("'Enums'"));
            Assert.That(Directory.GetFiles(outputDirectory), Is.Empty);
        }

        [Test]
        public void EnumFileAliasEqualToNamespaceNameThrows()
        {
            var sut = CreateGenerator("models.ts");

            Assert.That(() => sut.Generate(), Throws.InvalidOperationException.With.Message.Contains("'Models'"));
            Assert.That(Directory.GetFiles(outputDirectory), Is.Empty);
        }

        private TypescriptGenerator CreateGenerator(string productEnumFilename)
        {
            return TypescriptGenerator.Builder
                .Include<ModelWithEnumsFromTwoNamespaces>()
                .ConfigureNamespace(
                    "TypescriptGenerator.Test.EnumFilesTestTypes",
                    options =>
                    {
                        options.Translation = "Models";
                        options.Filename = "models.d.ts";
                    })
                .ConfigureNamespace(
                    "TestObjects",
                    options =>
                    {
                        options.Translation = "Products";
                        options.EnumFilename = productEnumFilename;
                    })
                .SetOutputDirectory(outputDirectory);
        }

        private string ReadOutputFile(string filename)
        {
            var filePath = Path.Combine(outputDirectory, filename);
            return File.ReadAllText(filePath);
        }
    }
}

namespace TypescriptGenerator.Test.EnumFilesTestTypes
{
    public class ModelWithEnumsFromTwoNamespaces
    {
        public ProductType ProductType { get; set; }
        public AddressType AddressType { get; set; }
    }
}
