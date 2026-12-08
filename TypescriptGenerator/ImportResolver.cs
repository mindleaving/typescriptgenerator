using System.Collections.Generic;
using System.Linq;
using TypescriptGenerator.Extensions;
using TypescriptGenerator.Objects;
using TypescriptGenerator.Settings;

namespace TypescriptGenerator
{
    public class ImportResolver
    {
        private readonly Dictionary<string, List<TypescriptNamespace>> files;
        private readonly HashSet<string> enumFiles;
        private readonly List<NamespaceSettings> namespaceSettings;
        private readonly string defaultFilename;
        private readonly string defaultEnumFilename;

        public ImportResolver(
            Dictionary<string, List<TypescriptNamespace>> files,
            HashSet<string> enumFiles,
            List<NamespaceSettings> namespaceSettings, 
            string defaultFilename,
            string defaultEnumFilename)
        {
            this.files = files;
            this.enumFiles = enumFiles;
            this.namespaceSettings = namespaceSettings;
            this.defaultFilename = defaultFilename;
            this.defaultEnumFilename = defaultEnumFilename;
        }

        public IEnumerable<string> ResolveForFile(List<TypescriptNamespace> fileNamespaces, string filename)
        {
            var dependencyTypes = fileNamespaces.RecursiveSelectMany(
                    x => x.SubNamespaces,
                    x => x.Types.OfType<TypescriptInterface>()
                        .SelectMany(type => type.DirectDependencies.Concat(type.BaseClassAndInterfaces)))
                .Distinct()
                .ToList();
            var dependentOnFiles = dependencyTypes
                .Where(type => !type.IsEnum)
                .Select(type => NamespaceFileFinder.GetFileContainingType(type, namespaceSettings, defaultFilename))
                .Distinct()
                .Except([filename]);
            foreach (var dependentOnFile in dependentOnFiles)
            {
                if(!files.ContainsKey(dependentOnFile))
                    continue;
                var dependentOnNamespaces = files[dependentOnFile]
                    .Select(x => x.TranslatedName)
                    .ToList();
                if(!dependentOnNamespaces.Any())
                    continue;
                yield return $"import {{ {string.Join(", ", dependentOnNamespaces)} }} from './{dependentOnFile.RemoveSuffix(".ts")}';";
            }

            var dependentOnEnumFiles = dependencyTypes
                .Where(type => type.IsEnum)
                .Select(type => NamespaceFileFinder.GetFileContainingEnum(type.Namespace, namespaceSettings, defaultEnumFilename))
                .Distinct()
                .Where(enumFiles.Contains);
            foreach (var dependentOnEnumFile in dependentOnEnumFiles)
            {
                var alias = EnumFileAliasGenerator.Generate(dependentOnEnumFile);
                yield return $"import * as {alias} from './{dependentOnEnumFile.RemoveSuffix(".ts")}';";
            }
        }
    }
}
