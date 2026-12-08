using System.Collections.Generic;

namespace TypescriptGenerator.Settings
{
    public class TypescriptEnumConverterSettings
    {
        public string DefaultFilename { get; set; } = "enums.ts";
        public List<string> Modifiers { get; } = [];
    }
}
