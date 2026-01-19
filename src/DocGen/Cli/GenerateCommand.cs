using System.CommandLine;
using DocGen.Config;
using DocGen.Ingestion;
using DocGen.Analysis;
using DocGen.Claude;
using DocGen.Output;
using DocGen.Core;

namespace DocGen.Cli;

public static class GenerateCommand
{
    public static Command Create()
    {
        var sourceArgument = new Argument<string>(
            "source",
            "GitHub URL or local folder path to document");

        var outputOption = new Option<string>(
            new[] { "--output", "-o" },
            () => "./docs",
            "Output directory for generated documentation");

        var configOption = new Option<string?>(
            new[] { "--config", "-c" },
            "Path to docgen.yaml config file");

        var skipApiDocsOption = new Option<bool>(
            new[] { "--skip-api-docs" },
            () => false,
            "Skip generating individual API docs (faster, less API calls)");

        var command = new Command("generate", "Generate documentation for a codebase")
        {
            sourceArgument,
            outputOption,
            configOption,
            skipApiDocsOption
        };

        command.SetHandler(ExecuteAsync, sourceArgument, outputOption, configOption, skipApiDocsOption);

        return command;
    }

    private static async Task ExecuteAsync(string source, string output, string? configPath, bool skipApiDocs)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        Console.WriteLine("===========================================");
        Console.WriteLine("   Codebase Documentation Generator");
        Console.WriteLine("===========================================");
        Console.WriteLine();

        try
        {
            // Initialize logging first
            Logger.Initialize(Path.GetTempPath());
            Logger.Info("Documentation generation started", "Main");

            // Validate output directory
            string validatedOutput;
            try
            {
                validatedOutput = ValidationHelper.ValidateOutputDirectory(output, nameof(output));
                Logger.Info($"Output directory validated: {validatedOutput}", "Main");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: Invalid output directory - {ex.Message}");
                Logger.Error("Output directory validation failed", "Main", ex);
                return;
            }

            // Validate API key
            var apiKey = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
            try
            {
                ValidationHelper.ValidateApiKey(apiKey);
                Logger.Info("API key validated", "Main");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
                Console.WriteLine();
                Console.WriteLine("Set your API key with:");
                Console.WriteLine("  Windows:   $env:ANTHROPIC_API_KEY = \"your-key\"");
                Console.WriteLine("  Mac/Linux: export ANTHROPIC_API_KEY=\"your-key\"");
                Logger.Error("API key validation failed", "Main", ex);
                return;
            }

            // Load and validate configuration
            DocGenConfig config;
            try
            {
                config = ConfigLoader.Load(configPath);
                Logger.Info("Configuration loaded", "Main");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: Failed to load configuration - {ex.Message}");
                Logger.Error("Configuration loading failed", "Main", ex);
                return;
            }

            // Override API docs setting if flag provided
            if (skipApiDocs)
            {
                config.Documentation.GenerateApiDocs = false;
            }

            // Display settings
            Console.WriteLine($"Source:        {source}");
            Console.WriteLine($"Output:        {validatedOutput}");
            Console.WriteLine($"Format:        {config.OutputFormat}");
            Console.WriteLine($"Model:         {config.Claude.Model}");
            Console.WriteLine($"Generate API:  {config.Documentation.GenerateApiDocs}");
            Console.WriteLine();
            Logger.Info($"Configuration - Model: {config.Claude.Model}, Output: {validatedOutput}", "Main");

            string workingPath;
            string projectName;
            bool isCloned = false;

            // Determine if source is GitHub URL or local path
            bool isGitHub = source.StartsWith("https://github.com", StringComparison.OrdinalIgnoreCase) ||
                           source.StartsWith("git@github.com", StringComparison.OrdinalIgnoreCase);

            if (isGitHub)
            {
                Console.WriteLine("Detected GitHub repository.");
                Console.WriteLine();
                Logger.Info($"Processing GitHub repository: {source}", "Main");

                try
                {
                    var cloner = new GitCloner();
                    var gitUrl = GitCloner.ParseGitHubUrl(source);
                    workingPath = cloner.CloneRepository(gitUrl);
                    isCloned = true;

                    projectName = ExtractProjectName(source);
                    Logger.Info($"Repository cloned to: {workingPath}", "Main");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error: Failed to clone repository - {ex.Message}");
                    Logger.Error("Repository cloning failed", "Main", ex);
                    return;
                }
            }
            else
            {
                // Validate local directory
                try
                {
                    ValidationHelper.ValidateDirectoryExists(source, nameof(source));
                    workingPath = Path.GetFullPath(source);
                    projectName = Path.GetFileName(workingPath.TrimEnd(Path.DirectorySeparatorChar));
                    Console.WriteLine($"Using local directory: {workingPath}");
                    Logger.Info($"Processing local directory: {workingPath}", "Main");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error: {ex.Message}");
                    Logger.Error("Source directory validation failed", "Main", ex);
                    return;
                }
            }

            Console.WriteLine();

            try
            {
                // Phase 1: Discover files
                Console.WriteLine("[1/5] Discovering files...");
                Logger.Info("Starting file discovery", "Main");

                var discovery = new FileDiscovery(config);
                var files = discovery.DiscoverFiles(workingPath);

                if (files.Count == 0)
                {
                    Console.WriteLine("No matching files found. Check your include patterns.");
                    Logger.Warning("No files found matching include patterns", "Main");
                    return;
                }

                Logger.Info($"Discovered {files.Count} files", "Main");

                // Generate file tree
                var fileTree = FileTreeGenerator.Generate(files, projectName);

                // Phase 2: Analyze code
                Console.WriteLine();
                Console.WriteLine("[2/5] Analyzing code...");
                Logger.Info("Starting code analysis", "Main");

                var analyzer = new CodeAnalyzer();
                var analyzedFiles = analyzer.Analyze(files);
                var summary = analyzer.GenerateSummary(analyzedFiles);

                Console.WriteLine();
                Console.WriteLine($"  Found {summary.TotalClasses} classes, {summary.TotalPublicMethods} methods");
                Logger.Info($"Analysis complete - Classes: {summary.TotalClasses}, Methods: {summary.TotalPublicMethods}", "Main");

                // Phase 3: Generate documentation with Claude
                Console.WriteLine();
                Console.WriteLine("[3/5] Generating documentation with Claude...");
                Logger.Info("Starting documentation generation", "Main");

                var claudeClient = new ClaudeClient(apiKey!, config.Claude.Model, config.Claude.MaxTokens);
                var docGenerator = new DocumentationGenerator(claudeClient, config);

                // Generate all content with error handling
                string readme = string.Empty;
                Dictionary<string, string> apiDocs = new();
                string diagram = string.Empty;

                try
                {
                    readme = await docGenerator.GenerateReadmeAsync(projectName, fileTree, analyzedFiles, summary);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"  Warning: Failed to generate README - {ex.Message}");
                    Logger.Error("README generation failed", "Main", ex);
                }

                try
                {
                    apiDocs = await docGenerator.GenerateApiDocsAsync(analyzedFiles);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"  Warning: Failed to generate API docs - {ex.Message}");
                    Logger.Error("API docs generation failed", "Main", ex);
                }

                try
                {
                    diagram = await docGenerator.GenerateDiagramAsync(projectName, analyzedFiles, summary);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"  Warning: Failed to generate diagram - {ex.Message}");
                    Logger.Error("Diagram generation failed", "Main", ex);
                }

                // Phase 4: Write output files
                Console.WriteLine();
                Console.WriteLine("[4/5] Writing output files...");
                Logger.Info("Writing output files", "Main");

                var writer = new DocumentationWriter(validatedOutput);
                writer.Initialize();

                await writer.WriteReadmeAsync(readme);
                await writer.WriteApiDocsAsync(apiDocs);
                await writer.WriteDiagramAsync(diagram, projectName);

                // Generate index page
                var generatedFiles = new GeneratedFiles
                {
                    Readme = !string.IsNullOrEmpty(readme),
                    ApiDocs = apiDocs.Count,
                    Diagram = !string.IsNullOrEmpty(diagram)
                };

                var indexContent = IndexGenerator.Generate(projectName, summary, generatedFiles);
                var indexPath = Path.Combine(validatedOutput, "index.md");
                await File.WriteAllTextAsync(indexPath, indexContent);
                Console.WriteLine("  Created: index.md");

                // Write generation report
                var report = new GenerationReport
                {
                    ProjectName = projectName,
                    SourcePath = source,
                    Model = config.Claude.Model,
                    Stats = new ProjectStats
                    {
                        TotalFiles = summary.TotalFiles,
                        TotalLines = summary.TotalLines,
                        TotalClasses = summary.TotalClasses,
                        TotalInterfaces = summary.TotalInterfaces,
                        TotalEnums = summary.TotalEnums,
                        TotalPublicMethods = summary.TotalPublicMethods,
                        TotalPublicProperties = summary.TotalPublicProperties,
                        Namespaces = summary.Namespaces
                    },
                    Files = generatedFiles
                };

                await writer.WriteGenerationReportAsync(report);

                // Done!
                stopwatch.Stop();

                Console.WriteLine();
                Console.WriteLine("[5/5] Complete!");
                Console.WriteLine();
                Console.WriteLine("===========================================");
                Console.WriteLine("   Documentation Generated Successfully");
                Console.WriteLine("===========================================");
                Console.WriteLine();
                Console.WriteLine($"  Output:      {Path.GetFullPath(validatedOutput)}");
                Console.WriteLine($"  Time:        {stopwatch.Elapsed.TotalSeconds:F1} seconds");
                Console.WriteLine($"  Files:       {(generatedFiles.Readme ? 1 : 0) + generatedFiles.ApiDocs + (generatedFiles.Diagram ? 2 : 0) + 2} generated");
                Console.WriteLine();
                Console.WriteLine("Generated files:");
                Console.WriteLine($"  📄 index.md           - Documentation home");
                if (generatedFiles.Readme)
                    Console.WriteLine($"  📄 README.md          - Project overview");
                if (generatedFiles.ApiDocs > 0)
                    Console.WriteLine($"  📁 api/               - {generatedFiles.ApiDocs} class docs");
                if (generatedFiles.Diagram)
                    Console.WriteLine($"  📁 diagrams/          - Architecture diagram");
                Console.WriteLine($"  📄 docgen-report.json - Generation metadata");

                Logger.Info("Documentation generation completed successfully", "Main");
            }
            catch (Exception ex)
            {
                Console.WriteLine();
                Console.WriteLine("===========================================");
                Console.WriteLine("   Documentation Generation Failed");
                Console.WriteLine("===========================================");
                Console.WriteLine();
                Console.WriteLine($"Error: {ex.Message}");
                Logger.Error("Documentation generation failed with unhandled exception", "Main", ex);
            }
            finally
            {
                // Clean up cloned repo
                if (isCloned && Directory.Exists(workingPath))
                {
                    Console.WriteLine();
                    Console.WriteLine("Cleaning up temporary files...");
                    Logger.Info("Cleaning up temporary repository", "Main");
                    try
                    {
                        SetAttributesNormal(new DirectoryInfo(workingPath));
                        Directory.Delete(workingPath, recursive: true);
                        Logger.Info("Cleanup completed", "Main");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Note: Could not clean up temp directory: {workingPath}");
                        Logger.Warning($"Cleanup failed: {ex.Message}", "Main");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine();
            Console.WriteLine("===========================================");
            Console.WriteLine("   Fatal Error");
            Console.WriteLine("===========================================");
            Console.WriteLine();
            Console.WriteLine($"A fatal error occurred: {ex.Message}");
            Console.WriteLine();
            Console.WriteLine("Please check the logs for more details.");
            Logger.Error("Fatal error in ExecuteAsync", "Main", ex);
        }
    }

    private static string ExtractProjectName(string gitUrl)
    {
        var parts = gitUrl.TrimEnd('/').Split('/');
        var name = parts[^1];
        return name.Replace(".git", "");
    }

    private static void SetAttributesNormal(DirectoryInfo dir)
    {
        foreach (var subDir in dir.GetDirectories())
        {
            SetAttributesNormal(subDir);
            subDir.Attributes = FileAttributes.Normal;
        }
        foreach (var file in dir.GetFiles())
        {
            file.Attributes = FileAttributes.Normal;
        }
    }
}