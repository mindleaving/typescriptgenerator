using System;
using System.Collections.Generic;
using System.Linq;
using TypescriptGenerator.Objects;
using TypescriptGenerator.Settings;

namespace TypescriptGenerator.Formatter;

public class TypescriptEnumFormatter
{
    private const string ExportModifier = "export";
    private readonly GeneralFormatterSettings settings;

    public TypescriptEnumFormatter(GeneralFormatterSettings settings)
    {
        this.settings = settings;
    }

    public string Format(TypescriptEnum typescriptEnum)
    {
        var values = typescriptEnum.Values
            .Select(value => $"{FormatEnumValue(value, settings.EnumNameSource)} = \"{FormatEnumValue(value, settings.StringValueSource)}\"");
        var modifiers = string.Join(" ", GetModifiersWithExport(typescriptEnum)) + " ";
        return $@"{modifiers}enum {typescriptEnum.Name} {{
{settings.IndentString}{string.Join("," + settings.NewLine + settings.IndentString, values)}
}}";
    }

    private static IEnumerable<string> GetModifiersWithExport(TypescriptEnum typescriptEnum)
    {
        if (typescriptEnum.Modifiers.Contains(ExportModifier))
            return typescriptEnum.Modifiers;
        return typescriptEnum.Modifiers.Prepend(ExportModifier);
    }

    private static string FormatEnumValue(
        TypescriptEnumValue enumValue,
        EnumNameSource nameSource)
    {
        return nameSource switch
        {
            EnumNameSource.CSharpName => enumValue.CSharpName,
            EnumNameSource.EnumMemberAttribute => enumValue.EnumMemberName ?? enumValue.CSharpName,
            _ => throw new ArgumentOutOfRangeException(nameof(nameSource), nameSource, null)
        };
    }
}