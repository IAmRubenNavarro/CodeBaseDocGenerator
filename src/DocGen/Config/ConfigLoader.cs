using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;
using DocGen.Core;

namespace DocGen.Config;

public static class ConfigLoader
{
    public static DocGenConfig Load(string? configPath)
    {
        if (string.IsNullOrEmpty(configPath))
        {
            Console.WriteLine("No config file specified, using defaults");
            Logger.Info("Using default configuration", "ConfigLoader");
            return new DocGenConfig();
        }

        // Validate config file
        try
        {
            ValidationHelper.ValidateConfigFile(configPath);
            Logger.Info($"Loading config from: {configPath}", "ConfigLoader");
        }
        catch (FileNotFoundException)
        {
            Console.WriteLine("No config file found, using defaults");
            Logger.Info("Config file not found, using defaults", "ConfigLoader");
            return new DocGenConfig();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Warning: Config file validation failed: {ex.Message}");
            Console.WriteLine("Using default configuration.");
            Logger.Warning($"Config validation failed: {ex.Message}", "ConfigLoader");
            return new DocGenConfig();
        }

        try
        {
            var yaml = File.ReadAllText(configPath);

            // Check for empty config
            if (string.IsNullOrWhiteSpace(yaml))
            {
                Console.WriteLine("Warning: Config file is empty, using defaults");
                Logger.Warning("Config file is empty", "ConfigLoader");
                return new DocGenConfig();
            }

            var deserializer = new DeserializerBuilder()
                .WithNamingConvention(UnderscoredNamingConvention.Instance)
                .Build();

            var config = deserializer.Deserialize<DocGenConfig>(yaml);

            if (config == null)
            {
                Console.WriteLine("Warning: Failed to deserialize config, using defaults");
                Logger.Warning("Config deserialization returned null", "ConfigLoader");
                return new DocGenConfig();
            }

            Console.WriteLine($"Loaded config from {configPath}");
            Logger.Info("Configuration loaded successfully", "ConfigLoader");
            return config;
        }
        catch (YamlDotNet.Core.YamlException ex)
        {
            Console.WriteLine($"Warning: Invalid YAML format: {ex.Message}");
            Console.WriteLine("Using default configuration.");
            Logger.Error("YAML parsing failed", "ConfigLoader", ex);
            return new DocGenConfig();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Warning: Failed to load config file: {ex.Message}");
            Console.WriteLine("Using default configuration.");
            Logger.Error("Config loading failed", "ConfigLoader", ex);
            return new DocGenConfig();
        }
    }
}