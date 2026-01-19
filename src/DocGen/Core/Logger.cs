using System.Text;

namespace DocGen.Core;

public enum LogLevel
{
    Debug,
    Info,
    Warning,
    Error
}

public static class Logger
{
    private static readonly object _lock = new();
    private static string? _logFilePath;
    private static LogLevel _minLevel = LogLevel.Info;

    public static void Initialize(string outputDirectory, LogLevel minLevel = LogLevel.Info)
    {
        _minLevel = minLevel;
        var logsDir = Path.Combine(outputDirectory, "logs");
        Directory.CreateDirectory(logsDir);

        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        _logFilePath = Path.Combine(logsDir, $"docgen_{timestamp}.log");

        Log(LogLevel.Info, "Logger initialized", "System");
    }

    public static void Debug(string message, string? source = null)
    {
        Log(LogLevel.Debug, message, source);
    }

    public static void Info(string message, string? source = null)
    {
        Log(LogLevel.Info, message, source);
    }

    public static void Warning(string message, string? source = null)
    {
        Log(LogLevel.Warning, message, source);
    }

    public static void Error(string message, string? source = null, Exception? exception = null)
    {
        var fullMessage = exception != null
            ? $"{message} - Exception: {exception.GetType().Name}: {exception.Message}\n{exception.StackTrace}"
            : message;

        Log(LogLevel.Error, fullMessage, source);
    }

    private static void Log(LogLevel level, string message, string? source)
    {
        if (level < _minLevel || string.IsNullOrEmpty(_logFilePath))
            return;

        var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
        var sourceStr = string.IsNullOrEmpty(source) ? "" : $" [{source}]";
        var logEntry = $"[{timestamp}] [{level}]{sourceStr} {message}";

        lock (_lock)
        {
            try
            {
                File.AppendAllText(_logFilePath, logEntry + Environment.NewLine);
            }
            catch
            {
                // Fail silently if logging fails - don't crash the app
            }
        }
    }

    public static void LogSecurityEvent(string eventType, string details)
    {
        Log(LogLevel.Warning, $"SECURITY: {eventType} - {details}", "Security");
    }
}
