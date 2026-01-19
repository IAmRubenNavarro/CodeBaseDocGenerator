using System.Text;

namespace DocGen.Ingestion;

public static class FileTreeGenerator
{
    public static string Generate(List<DiscoveredFile> files, string rootName)
    {
        var sb = new StringBuilder();
        sb.AppendLine(rootName + "/");

        // Group files by directory
        var grouped = files
            .GroupBy(f => Path.GetDirectoryName(f.RelativePath) ?? "")
            .OrderBy(g => g.Key);

        var processedDirs = new HashSet<string>();

        foreach (var group in grouped)
        {
            var dirPath = group.Key;

            // Print directory structure
            if (!string.IsNullOrEmpty(dirPath))
            {
                PrintDirectoryPath(sb, dirPath, processedDirs);
            }

            // Print files in this directory
            var filesList = group.OrderBy(f => f.FileName).ToList();
            for (int i = 0; i < filesList.Count; i++)
            {
                var file = filesList[i];
                var indent = GetIndent(dirPath);
                var isLast = i == filesList.Count - 1;
                var prefix = isLast ? "└── " : "├── ";
                sb.AppendLine($"{indent}{prefix}{file.FileName}");
            }
        }

        return sb.ToString();
    }

    private static void PrintDirectoryPath(StringBuilder sb, string dirPath, HashSet<string> processedDirs)
    {
        var parts = dirPath.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var currentPath = "";

        for (int i = 0; i < parts.Length; i++)
        {
            currentPath = i == 0 ? parts[i] : Path.Combine(currentPath, parts[i]);

            if (!processedDirs.Contains(currentPath))
            {
                processedDirs.Add(currentPath);
                var indent = new string(' ', i * 4);
                sb.AppendLine($"{indent}├── {parts[i]}/");
            }
        }
    }

    private static string GetIndent(string dirPath)
    {
        if (string.IsNullOrEmpty(dirPath)) return "";

        var depth = dirPath.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Length;
        return new string(' ', depth * 4);
    }
}