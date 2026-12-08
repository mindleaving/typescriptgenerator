using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using TypescriptGenerator.Extensions;

namespace TypescriptGenerator;

public static class EnumFileAliasGenerator
{
    private static readonly Regex NonIdentifierCharacters = new("[^A-Za-z0-9]+");

    public static string Generate(string enumFilename)
    {
        var filenameWithoutExtension = Path.GetFileName(enumFilename)
            .RemoveSuffix(".ts")
            .RemoveSuffix(".d");
        var parts = NonIdentifierCharacters
            .Split(filenameWithoutExtension)
            .Where(part => part.Length > 0)
            .Select(part => char.ToUpperInvariant(part[0]) + part.Substring(1));
        var alias = string.Concat(parts);
        if (alias.Length == 0 || char.IsDigit(alias[0]))
            return "_" + alias;
        return alias;
    }
}
