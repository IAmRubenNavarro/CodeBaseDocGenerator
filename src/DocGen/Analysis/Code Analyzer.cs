using DocGen.Ingestion;
using DocGen.Models;

namespace DocGen.Analysis;

public class CodeAnalyzer
{
    private readonly CSharpParser _csharpParser = new();

    public List<FileMetadata> Analyze(List<DiscoveredFile> files)
    {
        var results = new List<FileMetadata>();
        var supportedCount = 0;
        var skippedCount = 0;

        Console.WriteLine("Analyzing source files...");
        Console.WriteLine();

        foreach (var file in files)
        {
            try
            {
                FileMetadata? metadata = file.Language switch
                {
                    "csharp" => _csharpParser.Parse(file.FullPath, file.RelativePath),
                    // Add more language parsers here in the future
                    // "python" => _pythonParser.Parse(file.FullPath, file.RelativePath),
                    // "typescript" => _typescriptParser.Parse(file.FullPath, file.RelativePath),
                    _ => null
                };

                if (metadata != null)
                {
                    results.Add(metadata);
                    supportedCount++;
                }
                else
                {
                    skippedCount++;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  Warning: Failed to parse {file.RelativePath}: {ex.Message}");
                skippedCount++;
            }
        }

        Console.WriteLine($"Analyzed {supportedCount} files ({skippedCount} skipped)");

        return results;
    }

    public ProjectSummary GenerateSummary(List<FileMetadata> analyzedFiles)
    {
        var summary = new ProjectSummary
        {
            TotalFiles = analyzedFiles.Count,
            TotalLines = analyzedFiles.Sum(f => f.LineCount),
            TotalClasses = analyzedFiles.Sum(f => f.Classes.Count),
            TotalInterfaces = analyzedFiles.Sum(f => f.Interfaces.Count),
            TotalEnums = analyzedFiles.Sum(f => f.Enums.Count),
            TotalPublicMethods = analyzedFiles.Sum(f => f.Classes.Sum(c => c.PublicMethodCount)),
            TotalPublicProperties = analyzedFiles.Sum(f => f.Classes.Sum(c => c.PublicPropertyCount))
        };

        // Find namespaces
        summary.Namespaces = analyzedFiles
            .Where(f => !string.IsNullOrEmpty(f.Namespace))
            .Select(f => f.Namespace!)
            .Distinct()
            .OrderBy(n => n)
            .ToList();

        // Identify key classes (public classes with most members)
        summary.KeyClasses = analyzedFiles
            .SelectMany(f => f.Classes)
            .Where(c => c.IsPublic)
            .OrderByDescending(c => c.PublicMethodCount + c.PublicPropertyCount)
            .Take(10)
            .Select(c => c.Name)
            .ToList();

        return summary;
    }
}

public class ProjectSummary
{
    public int TotalFiles { get; set; }
    public int TotalLines { get; set; }
    public int TotalClasses { get; set; }
    public int TotalInterfaces { get; set; }
    public int TotalEnums { get; set; }
    public int TotalPublicMethods { get; set; }
    public int TotalPublicProperties { get; set; }
    public List<string> Namespaces { get; set; } = new();
    public List<string> KeyClasses { get; set; } = new();
}