using System.Text.RegularExpressions;

namespace DocGen.Core;

public static class ValidationHelper
{
    private const long MaxFileSizeBytes = 100 * 1024 * 1024; // 100 MB
    private const long MaxConfigFileSizeBytes = 10 * 1024 * 1024; // 10 MB
    private const int MaxPromptLength = 500_000; // Max characters for Claude prompt

    /// <summary>
    /// Validates and normalizes a file system path to prevent path traversal attacks
    /// </summary>
    public static string ValidateAndNormalizePath(string path, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            Logger.LogSecurityEvent("Path Validation Failed", $"Empty or null path for {parameterName}");
            throw new ArgumentException($"{parameterName} cannot be empty", parameterName);
        }

        // Get the full path to resolve any relative path components
        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(path);
        }
        catch (Exception ex)
        {
            Logger.LogSecurityEvent("Path Validation Failed", $"Invalid path format: {path}");
            throw new ArgumentException($"Invalid path format for {parameterName}", parameterName, ex);
        }

        // Check for path traversal attempts
        if (fullPath.Contains(".."))
        {
            Logger.LogSecurityEvent("Path Traversal Attempt", $"Path contains '..': {path}");
            throw new ArgumentException($"Path traversal detected in {parameterName}", parameterName);
        }

        // Validate path doesn't contain suspicious characters
        if (ContainsSuspiciousCharacters(fullPath))
        {
            Logger.LogSecurityEvent("Suspicious Path Characters", $"Path contains suspicious characters: {path}");
            throw new ArgumentException($"Path contains invalid characters for {parameterName}", parameterName);
        }

        Logger.Debug($"Path validated: {fullPath}", "Validation");
        return fullPath;
    }

    /// <summary>
    /// Validates that a directory path exists and is accessible
    /// </summary>
    public static void ValidateDirectoryExists(string path, string parameterName)
    {
        var validPath = ValidateAndNormalizePath(path, parameterName);

        if (!Directory.Exists(validPath))
        {
            Logger.Warning($"Directory does not exist: {validPath}", "Validation");
            throw new DirectoryNotFoundException($"Directory not found: {validPath}");
        }

        // Test read access
        try
        {
            Directory.GetFiles(validPath);
        }
        catch (UnauthorizedAccessException ex)
        {
            Logger.LogSecurityEvent("Access Denied", $"No read access to directory: {validPath}");
            throw new UnauthorizedAccessException($"No access to directory: {validPath}", ex);
        }
    }

    /// <summary>
    /// Validates config file size
    /// </summary>
    public static void ValidateConfigFile(string path)
    {
        var validPath = ValidateAndNormalizePath(path, "configPath");

        if (!File.Exists(validPath))
        {
            Logger.Warning($"Config file does not exist: {validPath}", "Validation");
            throw new FileNotFoundException($"Config file not found: {validPath}");
        }

        var fileInfo = new FileInfo(validPath);
        if (fileInfo.Length > MaxConfigFileSizeBytes)
        {
            Logger.LogSecurityEvent("Config File Too Large", $"Config file exceeds max size: {validPath} ({fileInfo.Length} bytes)");
            throw new ArgumentException($"Config file is too large: {fileInfo.Length} bytes (max: {MaxConfigFileSizeBytes})", "configPath");
        }
    }

    /// <summary>
    /// Validates a GitHub URL
    /// </summary>
    public static string ValidateGitHubUrl(string url, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            throw new ArgumentException("GitHub URL cannot be empty", parameterName);
        }

        // Validate URL format
        var githubHttpsPattern = @"^https://github\.com/[\w\-\.]+/[\w\-\.]+(?:\.git)?/?$";
        var githubSshPattern = @"^git@github\.com:[\w\-\.]+/[\w\-\.]+(?:\.git)?$";

        if (!Regex.IsMatch(url, githubHttpsPattern, RegexOptions.IgnoreCase) &&
            !Regex.IsMatch(url, githubSshPattern, RegexOptions.IgnoreCase))
        {
            Logger.LogSecurityEvent("Invalid GitHub URL", $"URL format validation failed: {url}");
            throw new ArgumentException("Invalid GitHub URL format. Expected: https://github.com/owner/repo or git@github.com:owner/repo", parameterName);
        }

        Logger.Debug($"GitHub URL validated: {url}", "Validation");
        return url;
    }

    /// <summary>
    /// Validates API key format
    /// </summary>
    public static void ValidateApiKey(string? apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            Logger.LogSecurityEvent("Missing API Key", "API key is null or empty");
            throw new ArgumentException("ANTHROPIC_API_KEY environment variable is not set or is empty");
        }

        // Anthropic API keys typically start with "sk-ant-"
        if (!apiKey.StartsWith("sk-ant-"))
        {
            Logger.LogSecurityEvent("Invalid API Key Format", "API key does not match expected format");
            throw new ArgumentException("API key format is invalid. Anthropic API keys should start with 'sk-ant-'");
        }

        if (apiKey.Length < 20)
        {
            Logger.LogSecurityEvent("API Key Too Short", $"API key length: {apiKey.Length}");
            throw new ArgumentException("API key is too short");
        }

        Logger.Debug("API key validated", "Validation");
    }

    /// <summary>
    /// Validates prompt length for Claude API
    /// </summary>
    public static void ValidatePromptLength(string prompt, string promptType)
    {
        if (string.IsNullOrEmpty(prompt))
        {
            throw new ArgumentException($"Prompt cannot be empty for {promptType}");
        }

        if (prompt.Length > MaxPromptLength)
        {
            Logger.Warning($"Prompt too long for {promptType}: {prompt.Length} characters", "Validation");
            throw new ArgumentException($"Prompt is too long: {prompt.Length} characters (max: {MaxPromptLength})");
        }
    }

    /// <summary>
    /// Sanitizes file name to prevent directory traversal in generated files
    /// </summary>
    public static string SanitizeFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new ArgumentException("File name cannot be empty");
        }

        // Remove path separators and other dangerous characters
        var invalidChars = Path.GetInvalidFileNameChars();
        var sanitized = string.Join("_", fileName.Split(invalidChars, StringSplitOptions.RemoveEmptyEntries));

        // Remove leading/trailing dots and spaces
        sanitized = sanitized.Trim('.', ' ');

        if (string.IsNullOrEmpty(sanitized))
        {
            Logger.LogSecurityEvent("Invalid File Name", $"File name after sanitization is empty: {fileName}");
            throw new ArgumentException("File name contains only invalid characters");
        }

        if (sanitized != fileName)
        {
            Logger.Warning($"File name sanitized from '{fileName}' to '{sanitized}'", "Validation");
        }

        return sanitized;
    }

    /// <summary>
    /// Validates output directory path is safe to write to
    /// </summary>
    public static string ValidateOutputDirectory(string path, string parameterName)
    {
        var validPath = ValidateAndNormalizePath(path, parameterName);

        // Prevent writing to sensitive system directories
        var systemDirs = new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.System),
            Environment.GetFolderPath(Environment.SpecialFolder.Windows),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
        };

        foreach (var sysDir in systemDirs.Where(d => !string.IsNullOrEmpty(d)))
        {
            if (validPath.StartsWith(sysDir, StringComparison.OrdinalIgnoreCase))
            {
                Logger.LogSecurityEvent("System Directory Write Attempt", $"Attempted to write to system directory: {validPath}");
                throw new ArgumentException($"Cannot write to system directory: {validPath}", parameterName);
            }
        }

        Logger.Debug($"Output directory validated: {validPath}", "Validation");
        return validPath;
    }

    private static bool ContainsSuspiciousCharacters(string path)
    {
        // Check for null bytes and other suspicious characters
        return path.Contains('\0') ||
               path.Contains('\r') ||
               path.Contains('\n');
    }
}
