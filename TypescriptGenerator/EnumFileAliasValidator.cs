using System;
using System.Collections.Generic;
using System.Linq;
using TypescriptGenerator.Objects;

namespace TypescriptGenerator;

public static class EnumFileAliasValidator
{
    public static void Validate(
        IEnumerable<string> enumFilenames,
        List<TypescriptNamespace> topLevelNamespaces)
    {
        var aliases = enumFilenames
            .Select(filename => new { Filename = filename, Alias = EnumFileAliasGenerator.Generate(filename) })
            .ToList();
        var clashingAliases = aliases
            .GroupBy(x => x.Alias)
            .Where(g => g.Count() > 1)
            .Select(g => $"'{g.Key}' ({string.Join(", ", g.Select(x => x.Filename))})")
            .ToList();
        if (clashingAliases.Any())
            throw new InvalidOperationException(
                $"Enum files must have distinct import aliases. Clashing aliases: {string.Join("; ", clashingAliases)}");

        var namespaceNames = new HashSet<string>(topLevelNamespaces.Select(x => x.TranslatedName));
        var aliasesClashingWithNamespaces = aliases
            .Where(x => namespaceNames.Contains(x.Alias))
            .Select(x => $"'{x.Alias}' ({x.Filename})")
            .ToList();
        if (aliasesClashingWithNamespaces.Any())
            throw new InvalidOperationException(
                $"Enum file import aliases must not equal a namespace name: {string.Join("; ", aliasesClashingWithNamespaces)}");
    }
}
