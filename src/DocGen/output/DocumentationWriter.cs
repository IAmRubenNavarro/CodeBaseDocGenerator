using DocGen.Core;

namespace DocGen.Output;

public class DocumentationWriter
{
    private readonly string _outputPath;

    public DocumentationWriter(string outputPath)
    {
        // Validate and normalize the output path
        _outputPath = ValidationHelper.ValidateOutputDirectory(outputPath, nameof(outputPath));
        Logger.Info($"DocumentationWriter initialized with path: {_outputPath}", "DocumentationWriter");
    }

    public void Initialize()
    {
        try
        {
            // Create output directory structure
            Directory.CreateDirectory(_outputPath);
            Directory.CreateDirectory(Path.Combine(_outputPath, "api"));
            Directory.CreateDirectory(Path.Combine(_outputPath, "diagrams"));

            Console.WriteLine($"Output directory: {_outputPath}");
            Logger.Info("Output directories created successfully", "DocumentationWriter");
        }
        catch (Exception ex)
        {
            Logger.Error("Failed to create output directories", "DocumentationWriter", ex);
            throw new IOException($"Failed to initialize output directories: {ex.Message}", ex);
        }
    }

    public async Task WriteReadmeAsync(string content)
    {
        if (string.IsNullOrEmpty(content))
        {
            Logger.Info("Skipping README.md - content is empty", "DocumentationWriter");
            return;
        }

        try
        {
            var path = Path.Combine(_outputPath, "README.md");
            await File.WriteAllTextAsync(path, content);
            Console.WriteLine($"  Created: README.md");
            Logger.Info("README.md written successfully", "DocumentationWriter");
        }
        catch (Exception ex)
        {
            Logger.Error("Failed to write README.md", "DocumentationWriter", ex);
            throw new IOException("Failed to write README.md", ex);
        }
    }

    public async Task WriteApiDocsAsync(Dictionary<string, string> apiDocs)
    {
        if (apiDocs.Count == 0)
        {
            Logger.Info("Skipping API docs - no documents to write", "DocumentationWriter");
            return;
        }

        try
        {
            // Write individual class documentation
            foreach (var (className, content) in apiDocs)
            {
                // Sanitize the class name to prevent path traversal
                var sanitizedClassName = ValidationHelper.SanitizeFileName(className);
                var fileName = $"{sanitizedClassName}.md";
                var path = Path.Combine(_outputPath, "api", fileName);

                try
                {
                    await File.WriteAllTextAsync(path, content);
                }
                catch (Exception ex)
                {
                    Logger.Error($"Failed to write API doc for {className}", "DocumentationWriter", ex);
                    // Continue with other files
                }
            }

            Console.WriteLine($"  Created: {apiDocs.Count} files in /api");
            Logger.Info($"Written {apiDocs.Count} API documentation files", "DocumentationWriter");

            // Generate API index
            await WriteApiIndexAsync(apiDocs.Keys.ToList());
        }
        catch (Exception ex)
        {
            Logger.Error("Failed to write API docs", "DocumentationWriter", ex);
            throw new IOException("Failed to write API documentation", ex);
        }
    }

    private async Task WriteApiIndexAsync(List<string> classNames)
    {
        try
        {
            var content = new System.Text.StringBuilder();

            content.AppendLine("# API Reference");
            content.AppendLine();
            content.AppendLine("## Classes");
            content.AppendLine();

            foreach (var className in classNames.OrderBy(c => c))
            {
                var sanitizedClassName = ValidationHelper.SanitizeFileName(className);
                content.AppendLine($"- [{className}](./{sanitizedClassName}.md)");
            }

            var path = Path.Combine(_outputPath, "api", "index.md");
            await File.WriteAllTextAsync(path, content.ToString());
            Console.WriteLine($"  Created: api/index.md");
            Logger.Info("API index written successfully", "DocumentationWriter");
        }
        catch (Exception ex)
        {
            Logger.Error("Failed to write API index", "DocumentationWriter", ex);
            throw new IOException("Failed to write API index", ex);
        }
    }

    public async Task WriteDiagramAsync(string content, string projectName)
    {
        if (string.IsNullOrEmpty(content))
        {
            Logger.Info("Skipping diagram - content is empty", "DocumentationWriter");
            return;
        }

        try
        {
            // Sanitize project name
            var sanitizedProjectName = ValidationHelper.SanitizeFileName(projectName);

            // Write the raw mermaid file
            var mermaidPath = Path.Combine(_outputPath, "diagrams", "architecture.mermaid");
            await File.WriteAllTextAsync(mermaidPath, content);
            Console.WriteLine($"  Created: diagrams/architecture.mermaid");

            // Write a markdown file with embedded diagram
            var markdownContent = $@"# {sanitizedProjectName} - Architecture Diagram
```mermaid
{content}
```

## How to View

### Option 1: VS Code
Install the ""Markdown Preview Mermaid Support"" extension, then preview this file.

### Option 2: GitHub
Push this file to GitHub - it renders Mermaid diagrams automatically.

### Option 3: Mermaid Live Editor
Copy the mermaid code above and paste it at [mermaid.live](https://mermaid.live)
";

            var mdPath = Path.Combine(_outputPath, "diagrams", "architecture.md");
            await File.WriteAllTextAsync(mdPath, markdownContent);
            Console.WriteLine($"  Created: diagrams/architecture.md");
            Logger.Info("Diagram files written successfully", "DocumentationWriter");
        }
        catch (Exception ex)
        {
            Logger.Error("Failed to write diagram files", "DocumentationWriter", ex);
            throw new IOException("Failed to write diagram files", ex);
        }
    }

    public async Task WriteGenerationReportAsync(GenerationReport report)
    {
        try
        {
            var content = System.Text.Json.JsonSerializer.Serialize(report, new System.Text.Json.JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
            });

            var path = Path.Combine(_outputPath, "docgen-report.json");
            await File.WriteAllTextAsync(path, content);
            Console.WriteLine($"  Created: docgen-report.json");
            Logger.Info("Generation report written successfully", "DocumentationWriter");
        }
        catch (Exception ex)
        {
            Logger.Error("Failed to write generation report", "DocumentationWriter", ex);
            throw new IOException("Failed to write generation report", ex);
        }
    }
}

public class GenerationReport
{
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    public string ProjectName { get; set; } = "";
    public string SourcePath { get; set; } = "";
    public string Model { get; set; } = "";
    public ProjectStats Stats { get; set; } = new();
    public GeneratedFiles Files { get; set; } = new();
}

public class ProjectStats
{
    public int TotalFiles { get; set; }
    public int TotalLines { get; set; }
    public int TotalClasses { get; set; }
    public int TotalInterfaces { get; set; }
    public int TotalEnums { get; set; }
    public int TotalPublicMethods { get; set; }
    public int TotalPublicProperties { get; set; }
    public List<string> Namespaces { get; set; } = new();
}

public class GeneratedFiles
{
    public bool Readme { get; set; }
    public int ApiDocs { get; set; }
    public bool Diagram { get; set; }
}