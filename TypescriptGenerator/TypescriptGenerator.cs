using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TypescriptGenerator.Converters;
using TypescriptGenerator.Extensions;
using TypescriptGenerator.Formatter;
using TypescriptGenerator.Objects;
using TypescriptGenerator.Settings;

namespace TypescriptGenerator
{
    public class TypescriptGenerator
    {
        public static TypescriptGenerator Builder => new();
        public List<Type> IncludedTypes { get; } = [];
        public List<Type> ExcludedTypes { get; } = [];

        public TypescriptEnumConverterSettings EnumSettings { get; } = new();
        public List<string> NamespaceModifiers { get; } = [];
        public List<NamespaceSettings> NamespaceSettings { get; } = [];
        public string OutputDirectory { get; set; } = ".";
        public GeneralFormatterSettings FormatterSettings { get; } = new();
        public TypescriptClassToInterfaceConverterSettings InterfaceSettings { get; } = new();
        public List<ITypeConverter> CustomTypeConverters => InterfaceSettings.PropertySettings.TypeConverters;

        public string DefaultFilename { get; set; } = "models.d.ts";
        public string DefaultEnumFilename
        {
            get => EnumSettings.DefaultFilename;
            set => EnumSettings.DefaultFilename = value;
        }

        public void Generate()
        {
            var types = CollectTypes();
            var enums = types.OfType<TypescriptEnum>().ToList();
            var interfaces = types.Except(enums).ToList();

            var enumFiles = enums
                .GroupBy(x => NamespaceFileFinder.GetFileContainingEnum(x.OriginalNamespace, NamespaceSettings, DefaultEnumFilename))
                .ToDictionary(g => g.Key, g => g.ToList());
            var namespaceOrganizer = new NamespaceOrganizer(new NamespaceOrganizerSettings(NamespaceModifiers, NamespaceSettings));
            var namespaces = namespaceOrganizer.Organize(interfaces);
            var files = namespaces
                .GroupBy(x => x.OutputFilename ?? DefaultFilename)
                .ToDictionary(g => g.Key, g => g.ToList());
            var filesUsedForInterfacesAndEnums = files.Keys.Intersect(enumFiles.Keys).ToList();
            if (filesUsedForInterfacesAndEnums.Any())
                throw new InvalidOperationException(
                    $"Files cannot contain both interfaces and enums: {string.Join(", ", filesUsedForInterfacesAndEnums)}");

            EnumFileAliasValidator.Validate(
                enumFiles.Keys,
                namespaces);

            WriteEnumFiles(enumFiles);
            WriteInterfaceFiles(files, [.. enumFiles.Keys]);
        }

        private void WriteEnumFiles(Dictionary<string, List<TypescriptEnum>> enumFiles)
        {
            var enumFormatter = new TypescriptEnumFormatter(FormatterSettings);
            foreach (var kvp in enumFiles)
            {
                var filename = kvp.Key;
                var fileEnums = kvp.Value;
                var lines = fileEnums.Select(enumFormatter.Format);
                var outputFilePath = Path.Combine(OutputDirectory, filename);
                File.WriteAllLines(outputFilePath, lines);
            }
        }

        private void WriteInterfaceFiles(
            Dictionary<string, List<TypescriptNamespace>> files,
            HashSet<string> enumFilenames)
        {
            var typeDeterminer = new TypeDeterminer(InterfaceSettings.PropertySettings, EnumSettings, NamespaceSettings);
            var namespaceFormatter = new TypescriptNamespaceFormatter(FormatterSettings, typeDeterminer);
            var importResolver = new ImportResolver(
                files,
                enumFilenames,
                NamespaceSettings,
                DefaultFilename,
                DefaultEnumFilename);
            foreach (var kvp in files)
            {
                var filename = kvp.Key;
                var fileNamespaces = kvp.Value;
                var lines = new List<string>();
                var imports = importResolver.ResolveForFile(fileNamespaces, filename);
                lines.AddRange(imports);
                if(lines.Any())
                    lines.Add("");
                foreach (var ns in fileNamespaces)
                {
                    var formattedNamespace = namespaceFormatter.Format(ns);
                    lines.Add(formattedNamespace);
                }
                var outputFilePath = Path.Combine(OutputDirectory, filename);
                File.WriteAllLines(outputFilePath, lines);
            }
        }

        public List<ITypescriptObject> CollectTypes()
        {
            var types = new Dictionary<Type, ITypescriptObject>();
            var typeQueue = new Queue<Type>(IncludedTypes.Distinct().Except(ExcludedTypes));
            var classConverter = new TypescriptClassToInterfaceConverter(InterfaceSettings, EnumSettings, NamespaceSettings);
            var enumConverter = new TypescriptEnumConverter(EnumSettings, NamespaceSettings);
            while (typeQueue.Count > 0)
            {
                var type = typeQueue.Dequeue();
                if (type.IsEnum)
                {
                    var typescriptEnum = enumConverter.Convert(type);
                    types.Add(type, typescriptEnum);
                }
                else
                {
                    var typescriptInterface = classConverter.Convert(type);
                    types.Add(type, typescriptInterface);
                    foreach (var dependency in typescriptInterface.DirectDependencies.Concat(typescriptInterface.BaseClassAndInterfaces))
                    {
                        var nonGenericOrPureGenericDependency = dependency.IsGenericType ? dependency.GetGenericTypeDefinition() : dependency;
                        if (types.ContainsKey(nonGenericOrPureGenericDependency))
                            continue;
                        if (typeQueue.Contains(nonGenericOrPureGenericDependency))
                            continue;
                        if (ExcludedTypes.Contains(nonGenericOrPureGenericDependency))
                            continue;
                        typeQueue.Enqueue(nonGenericOrPureGenericDependency);
                    }
                }
            }

            return types.Values.ToList();
        }
    }
}
 