using NUnit.Framework;

namespace TypescriptGenerator.Test;

[TestFixture]
public class EnumFileAliasGeneratorTest
{
    [Test]
    [TestCase("enums.ts", "Enums")]
    [TestCase("enums.d.ts", "Enums")]
    [TestCase("viewModelEnums.ts", "ViewModelEnums")]
    [TestCase("health-enums.ts", "HealthEnums")]
    [TestCase("health_enums.ts", "HealthEnums")]
    [TestCase("2024enums.ts", "_2024enums")]
    public void AliasIsGeneratedFromFilename(string filename, string expected)
    {
        var actual = EnumFileAliasGenerator.Generate(filename);

        Assert.That(actual, Is.EqualTo(expected));
    }
}
