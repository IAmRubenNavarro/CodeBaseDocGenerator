using YamlDotNet.Serialization;

namespace DocGen.Config;

public class DocGenConfig
{
    [YamlMember(Alias = "output_format")]
    public string OutputFormat { get; set; } = "markdown";

    [YamlMember(Alias = "include_patterns")]
    public List<string> IncludePatterns { get; set; } = new() { "*.cs", "*.py", "*.js", "*.ts" };

    [YamlMember(Alias = "exclude_patterns")]
    public List<string> ExcludePatterns { get; set; } = new() { "*Test*.cs", "*.spec.js" };

    [YamlMember(Alias = "ignore_dirs")]
    public List<string> IgnoreDirs { get; set; } = new() { "node_modules", "bin", "obj", ".git", "__pycache__" };

    [YamlMember(Alias = "documentation")]
    public DocumentationOptions Documentation { get; set; } = new();

    [YamlMember(Alias = "claude")]
    public ClaudeOptions Claude { get; set; } = new();
}

public class DocumentationOptions
{
    [YamlMember(Alias = "generate_readme")]
    public bool GenerateReadme { get; set; } = true;

    [YamlMember(Alias = "generate_api_docs")]
    public bool GenerateApiDocs { get; set; } = true;

    [YamlMember(Alias = "generate_diagrams")]
    public bool GenerateDiagrams { get; set; } = true;
}

public class ClaudeOptions
{
    [YamlMember(Alias = "model")]
    public string Model { get; set; } = "claude-sonnet-4-20250514";

    [YamlMember(Alias = "max_tokens")]
    public int MaxTokens { get; set; } = 4096;
}