using Microsoft.Extensions.FileSystemGlobbing;
using DocGen.Config;
using DocGen.Core;

namespace DocGen.Ingestion;

public class FileDiscovery
{
    private readonly DocGenConfig _config;

    public FileDiscovery(DocGenConfig config)
    {
        _config = config ?? throw new ArgumentNullException(nameof(config));
        Logger.Info("FileDiscovery initialized", "FileDiscovery");
    }

    public List<DiscoveredFile> DiscoverFiles(string rootPath)
    {
        // Validate the root path
        try
        {
            ValidationHelper.ValidateDirectoryExists(rootPath, nameof(rootPath));
        }
        catch (Exception ex)
        {
            Logger.Error($"Root path validation failed: {rootPath}", "FileDiscovery", ex);
            throw;
        }

        Console.WriteLine($"Scanning directory: {rootPath}");
        Logger.Info($"Starting file discovery in: {rootPath}", "FileDiscovery");

        var files = new List<DiscoveredFile>();
        List<string> gitignorePatterns;

        try
        {
            gitignorePatterns = LoadGitignore(rootPath);
        }
        catch (Exception ex)
        {
            Logger.Warning($"Failed to load .gitignore: {ex.Message}", "FileDiscovery");
            gitignorePatterns = new List<string>();
        }

        ScanDirectory(rootPath, rootPath, files, gitignorePatterns);

        Console.WriteLine($"Found {files.Count} files matching patterns.");
        Logger.Info($"File discovery complete. Found {files.Count} files", "FileDiscovery");
        return files;
    }

    private void ScanDirectory(string rootPath, string currentPath, List<DiscoveredFile> files, List<string> gitignorePatterns)
    {
        try
        {
            // Get directory name for ignore check
            var dirName = Path.GetFileName(currentPath);

            // Skip ignored directories
            if (_config.IgnoreDirs.Contains(dirName))
            {
                Logger.Debug($"Skipping ignored directory: {dirName}", "FileDiscovery");
                return;
            }

            // Process files in current directory
            try
            {
                foreach (var filePath in Directory.GetFiles(currentPath))
                {
                    try
                    {
                        var relativePath = Path.GetRelativePath(rootPath, filePath);
                        var fileName = Path.GetFileName(filePath);

                        // Check if file should be included
                        if (ShouldIncludeFile(fileName, relativePath, gitignorePatterns))
                        {
                            files.Add(new DiscoveredFile
                            {
                                FullPath = filePath,
                                RelativePath = relativePath,
                                FileName = fileName,
                                Extension = Path.GetExtension(filePath),
                                Language = DetectLanguage(filePath)
                            });
                        }
                    }
                    catch (Exception ex)
                    {
                        Logger.Warning($"Failed to process file: {filePath} - {ex.Message}", "FileDiscovery");
                        // Continue with next file
                    }
                }

                // Recurse into subdirectories
                foreach (var subDir in Directory.GetDirectories(currentPath))
                {
                    ScanDirectory(rootPath, subDir, files, gitignorePatterns);
                }
            }
            catch (UnauthorizedAccessException)
            {
                Logger.Warning($"Access denied to directory: {currentPath}", "FileDiscovery");
                // Skip directories we can't access
            }
            catch (Exception ex)
            {
                Logger.Warning($"Error scanning directory {currentPath}: {ex.Message}", "FileDiscovery");
                // Continue with other directories
            }
        }
        catch (Exception ex)
        {
            Logger.Error($"Unexpected error in ScanDirectory: {currentPath}", "FileDiscovery", ex);
            // Continue execution
        }
    }

    private bool ShouldIncludeFile(string fileName, string relativePath, List<string> gitignorePatterns)
    {
        // Check against gitignore patterns
        foreach (var pattern in gitignorePatterns)
        {
            if (MatchesPattern(relativePath, pattern) || MatchesPattern(fileName, pattern))
            {
                return false;
            }
        }

        // Check against exclude patterns
        foreach (var pattern in _config.ExcludePatterns)
        {
            if (MatchesPattern(fileName, pattern) || MatchesPattern(relativePath, pattern))
            {
                return false;
            }
        }

        // Check against include patterns
        foreach (var pattern in _config.IncludePatterns)
        {
            if (MatchesPattern(fileName, pattern))
            {
                return true;
            }
        }

        return false;
    }

    private static bool MatchesPattern(string input, string pattern)
    {
        var matcher = new Matcher();
        matcher.AddInclude(pattern);

        // For simple wildcard patterns like "*.cs"
        if (pattern.StartsWith("*"))
        {
            var extension = pattern[1..]; // Remove the *
            return input.EndsWith(extension, StringComparison.OrdinalIgnoreCase);
        }

        // For more complex patterns, use the glob matcher
        var result = matcher.Match(input);
        return result.HasMatches;
    }

    private static List<string> LoadGitignore(string rootPath)
    {
        var patterns = new List<string>();
        var gitignorePath = Path.Combine(rootPath, ".gitignore");

        if (!File.Exists(gitignorePath))
        {
            Logger.Debug("No .gitignore file found", "FileDiscovery");
            return patterns;
        }

        try
        {
            // Check file size before reading (prevent denial of service)
            var fileInfo = new FileInfo(gitignorePath);
            const long maxGitignoreSize = 1024 * 1024; // 1 MB max

            if (fileInfo.Length > maxGitignoreSize)
            {
                Logger.LogSecurityEvent("Gitignore File Too Large", $"File size: {fileInfo.Length} bytes");
                Logger.Warning($".gitignore file is too large ({fileInfo.Length} bytes), skipping", "FileDiscovery");
                return patterns;
            }

            Console.WriteLine("Found .gitignore, applying patterns...");
            Logger.Info("Loading .gitignore patterns", "FileDiscovery");

            var lines = File.ReadAllLines(gitignorePath);

            foreach (var line in lines)
            {
                var trimmed = line.Trim();

                // Skip empty lines and comments
                if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith("#"))
                {
                    continue;
                }

                patterns.Add(trimmed);
            }

            Logger.Info($"Loaded {patterns.Count} .gitignore patterns", "FileDiscovery");
        }
        catch (Exception ex)
        {
            Logger.Warning($"Failed to load .gitignore: {ex.Message}", "FileDiscovery");
            // Return empty patterns list on error
        }

        return patterns;
    }

    private static string DetectLanguage(string filePath)
    {
        var extension = Path.GetExtension(filePath).ToLowerInvariant();

        return extension switch
        {
            ".cs" => "csharp",
            ".py" => "python",
            ".js" => "javascript",
            ".ts" => "typescript",
            ".jsx" => "javascript-react",
            ".tsx" => "typescript-react",
            ".java" => "java",
            ".go" => "go",
            ".rs" => "rust",
            ".rb" => "ruby",
            ".php" => "php",
            ".swift" => "swift",
            ".kt" => "kotlin",
            ".scala" => "scala",
            ".cpp" or ".cc" or ".cxx" => "cpp",
            ".c" => "c",
            ".h" or ".hpp" => "header",
            ".html" => "html",
            ".css" => "css",
            ".scss" or ".sass" => "sass",
            ".json" => "json",
            ".yaml" or ".yml" => "yaml",
            ".xml" => "xml",
            ".md" => "markdown",
            ".sql" => "sql",
            _ => "unknown"
        };
    }
}

public class DiscoveredFile
{
    public required string FullPath { get; set; }
    public required string RelativePath { get; set; }
    public required string FileName { get; set; }
    public required string Extension { get; set; }
    public required string Language { get; set; }

    public override string ToString() => $"[{Language}] {RelativePath}";
}