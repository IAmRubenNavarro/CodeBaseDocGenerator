using DocGen.Models;
using DocGen.Analysis;
using DocGen.Config;

namespace DocGen.Claude;

public class DocumentationGenerator
{
    private readonly ClaudeClient _client;
    private readonly DocGenConfig _config;

    public DocumentationGenerator(ClaudeClient client, DocGenConfig config)
    {
        _client = client;
        _config = config;
    }

    public async Task<string> GenerateReadmeAsync(
        string projectName,
        string fileTree,
        List<FileMetadata> files,
        ProjectSummary summary)
    {
        if (!_config.Documentation.GenerateReadme)
        {
            return string.Empty;
        }

        Console.WriteLine("Generating README.md...");

        var prompt = Prompts.BuildReadmePrompt(projectName, fileTree, files, summary);
        var readme = await _client.SendMessageAsync(prompt);

        Console.WriteLine("  README.md generated.");
        return readme;
    }

    public async Task<Dictionary<string, string>> GenerateApiDocsAsync(List<FileMetadata> files)
    {
        if (!_config.Documentation.GenerateApiDocs)
        {
            return new Dictionary<string, string>();
        }

        var docs = new Dictionary<string, string>();

        // Get all public classes
        var publicClasses = files
            .SelectMany(f => f.Classes)
            .Where(c => c.IsPublic)
            .ToList();

        Console.WriteLine($"Generating API docs for {publicClasses.Count} classes...");

        var count = 0;
        foreach (var cls in publicClasses)
        {
            count++;
            Console.Write($"\r  Processing {count}/{publicClasses.Count}: {cls.Name}...".PadRight(60));

            try
            {
                var prompt = Prompts.BuildApiDocsPrompt(cls);
                var doc = await _client.SendMessageAsync(prompt);
                docs[cls.Name] = doc;

                // Small delay to avoid rate limiting
                await Task.Delay(500);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n  Warning: Failed to generate docs for {cls.Name}: {ex.Message}");
            }
        }

        Console.WriteLine();
        Console.WriteLine($"  Generated {docs.Count} API documentation files.");

        return docs;
    }

    public async Task<string> GenerateDiagramAsync(
        string projectName,
        List<FileMetadata> files,
        ProjectSummary summary)
    {
        if (!_config.Documentation.GenerateDiagrams)
        {
            return string.Empty;
        }

        Console.WriteLine("Generating architecture diagram...");

        var prompt = Prompts.BuildDiagramPrompt(projectName, files, summary);
        var diagram = await _client.SendMessageAsync(prompt);

        // Clean up the response - extract just the mermaid code
        if (diagram.Contains("```mermaid"))
        {
            var start = diagram.IndexOf("```mermaid") + 10;
            var end = diagram.IndexOf("```", start);
            if (end > start)
            {
                diagram = diagram.Substring(start, end - start).Trim();
            }
        }

        Console.WriteLine("  Architecture diagram generated.");
        return diagram;
    }
}