using LibGit2Sharp;
using DocGen.Core;

namespace DocGen.Ingestion;

public class GitCloner
{
    public string CloneRepository(string gitUrl)
    {
        // Validate URL first
        var validatedUrl = ValidationHelper.ValidateGitHubUrl(gitUrl, nameof(gitUrl));
        Logger.Info($"Cloning repository: {validatedUrl}", "GitCloner");

        // Create temp directory
        var tempPath = Path.Combine(Path.GetTempPath(), "docgen", Guid.NewGuid().ToString()[..8]);

        try
        {
            Directory.CreateDirectory(tempPath);
            Logger.Info($"Created temporary directory: {tempPath}", "GitCloner");
        }
        catch (Exception ex)
        {
            Logger.Error("Failed to create temporary directory", "GitCloner", ex);
            throw new IOException($"Failed to create temporary directory: {ex.Message}", ex);
        }

        Console.WriteLine($"Cloning {validatedUrl}...");
        Console.WriteLine($"Target: {tempPath}");

        try
        {
            var options = new CloneOptions
            {
                RecurseSubmodules = false,
                OnCheckoutProgress = (path, completed, total) =>
                {
                    if (total > 0 && completed % 100 == 0)
                    {
                        var percent = (int)((double)completed / total * 100);
                        Console.Write($"\rCheckout progress: {percent}%   ");
                    }
                }
            };

            Repository.Clone(validatedUrl, tempPath, options);
            Console.WriteLine("\nClone complete!");
            Logger.Info("Repository cloned successfully", "GitCloner");

            return tempPath;
        }
        catch (LibGit2SharpException ex)
        {
            Logger.Error($"Git operation failed: {ex.Message}", "GitCloner", ex);
            // Clean up on failure
            CleanupDirectory(tempPath);
            throw new Exception($"Failed to clone repository: {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            Logger.Error("Unexpected error during clone", "GitCloner", ex);
            // Clean up on failure
            CleanupDirectory(tempPath);
            throw new Exception($"Failed to clone repository: {ex.Message}", ex);
        }
    }

    private static void CleanupDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
                Logger.Info($"Cleaned up directory: {path}", "GitCloner");
            }
        }
        catch (Exception ex)
        {
            Logger.Warning($"Failed to cleanup directory {path}: {ex.Message}", "GitCloner");
        }
    }

    public static string ParseGitHubUrl(string input)
    {
        // Validate the input URL first
        ValidationHelper.ValidateGitHubUrl(input, nameof(input));
        Logger.Debug($"Parsing GitHub URL: {input}", "GitCloner");

        // Handle various GitHub URL formats
        // https://github.com/owner/repo
        // https://github.com/owner/repo.git
        // git@github.com:owner/repo.git

        string result;

        if (input.StartsWith("git@github.com:", StringComparison.OrdinalIgnoreCase))
        {
            // Convert SSH to HTTPS
            var path = input.Replace("git@github.com:", "").Replace(".git", "");
            result = $"https://github.com/{path}.git";
        }
        else if (!input.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
        {
            result = input + ".git";
        }
        else
        {
            result = input;
        }

        Logger.Debug($"Parsed GitHub URL: {result}", "GitCloner");
        return result;
    }
}