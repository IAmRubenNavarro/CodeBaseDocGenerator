using System.Text;
using DocGen.Models;
using DocGen.Analysis;

namespace DocGen.Claude;

public static class Prompts
{
    public static string BuildReadmePrompt(string projectName, string fileTree, List<FileMetadata> files, ProjectSummary summary)
    {
        var sb = new StringBuilder();

        sb.AppendLine("You are a technical documentation expert. Generate a comprehensive README.md for this project.");
        sb.AppendLine();
        sb.AppendLine("## Project Information");
        sb.AppendLine($"Project Name: {projectName}");
        sb.AppendLine();
        sb.AppendLine("## File Structure");
        sb.AppendLine("```");
        sb.AppendLine(fileTree);
        sb.AppendLine("```");
        sb.AppendLine();
        sb.AppendLine("## Project Statistics");
        sb.AppendLine($"- Total Files: {summary.TotalFiles}");
        sb.AppendLine($"- Total Lines: {summary.TotalLines:N0}");
        sb.AppendLine($"- Classes: {summary.TotalClasses}");
        sb.AppendLine($"- Interfaces: {summary.TotalInterfaces}");
        sb.AppendLine($"- Public Methods: {summary.TotalPublicMethods}");
        sb.AppendLine();
        sb.AppendLine("## Namespaces");
        foreach (var ns in summary.Namespaces)
        {
            sb.AppendLine($"- {ns}");
        }
        sb.AppendLine();
        sb.AppendLine("## Key Classes and Their Purpose");
        sb.AppendLine();

        // Include details about key classes
        foreach (var file in files)
        {
            foreach (var cls in file.Classes.Where(c => c.IsPublic))
            {
                sb.AppendLine($"### {cls.Name}");
                if (!string.IsNullOrEmpty(cls.Summary))
                {
                    sb.AppendLine($"Documentation: {cls.Summary}");
                }
                if (cls.BaseTypes.Any())
                {
                    sb.AppendLine($"Inherits: {string.Join(", ", cls.BaseTypes)}");
                }

                var publicMethods = cls.Methods.Where(m => m.IsPublic).ToList();
                if (publicMethods.Any())
                {
                    sb.AppendLine("Public Methods:");
                    foreach (var method in publicMethods)
                    {
                        sb.AppendLine($"  - `{method.Signature}`");
                        if (!string.IsNullOrEmpty(method.Summary))
                        {
                            sb.AppendLine($"    {method.Summary}");
                        }
                    }
                }
                sb.AppendLine();
            }
        }

        sb.AppendLine("## Instructions");
        sb.AppendLine("Generate a README.md with these sections:");
        sb.AppendLine("1. Project title and a concise description (infer the purpose from the code structure)");
        sb.AppendLine("2. Features - key capabilities based on the classes and methods");
        sb.AppendLine("3. Installation - standard .NET installation steps");
        sb.AppendLine("4. Quick Start - basic usage example");
        sb.AppendLine("5. Project Structure - explain the architecture");
        sb.AppendLine("6. API Overview - summarize the main public APIs");
        sb.AppendLine("7. Contributing section");
        sb.AppendLine("8. License placeholder");
        sb.AppendLine();
        sb.AppendLine("Return ONLY the markdown content, no explanations or preamble.");

        return sb.ToString();
    }

    public static string BuildApiDocsPrompt(ClassMetadata classInfo)
    {
        var sb = new StringBuilder();

        sb.AppendLine("Generate API documentation for this class in markdown format.");
        sb.AppendLine();
        sb.AppendLine("## Class Information");
        sb.AppendLine($"Name: {classInfo.Name}");
        sb.AppendLine($"Namespace: {classInfo.Namespace ?? "N/A"}");
        sb.AppendLine($"Modifiers: {string.Join(" ", classInfo.Modifiers)}");

        if (!string.IsNullOrEmpty(classInfo.Summary))
        {
            sb.AppendLine($"Summary: {classInfo.Summary}");
        }

        if (classInfo.BaseTypes.Any())
        {
            sb.AppendLine($"Inherits: {string.Join(", ", classInfo.BaseTypes)}");
        }

        sb.AppendLine();
        sb.AppendLine("## Constructors");
        foreach (var ctor in classInfo.Constructors)
        {
            var parameters = string.Join(", ", ctor.Parameters.Select(p => $"{p.Type} {p.Name}"));
            sb.AppendLine($"- `{ctor.Name}({parameters})`");
            if (!string.IsNullOrEmpty(ctor.Summary))
            {
                sb.AppendLine($"  {ctor.Summary}");
            }
        }

        sb.AppendLine();
        sb.AppendLine("## Properties");
        foreach (var prop in classInfo.Properties)
        {
            var accessors = new List<string>();
            if (prop.HasGetter) accessors.Add("get");
            if (prop.HasSetter) accessors.Add("set");
            sb.AppendLine($"- `{prop.Type} {prop.Name}` {{ {string.Join("; ", accessors)} }}");
            if (!string.IsNullOrEmpty(prop.Summary))
            {
                sb.AppendLine($"  {prop.Summary}");
            }
        }

        sb.AppendLine();
        sb.AppendLine("## Methods");
        foreach (var method in classInfo.Methods)
        {
            sb.AppendLine($"- `{method.Signature}`");
            if (!string.IsNullOrEmpty(method.Summary))
            {
                sb.AppendLine($"  {method.Summary}");
            }
            foreach (var param in method.Parameters)
            {
                sb.AppendLine($"  - `{param.Name}` ({param.Type}): {param.Description ?? "No description"}");
            }
            if (!string.IsNullOrEmpty(method.ReturnDescription))
            {
                sb.AppendLine($"  - Returns: {method.ReturnDescription}");
            }
        }

        sb.AppendLine();
        sb.AppendLine("## Instructions");
        sb.AppendLine("Generate detailed API documentation including:");
        sb.AppendLine("1. Class overview and purpose");
        sb.AppendLine("2. When to use this class");
        sb.AppendLine("3. Constructor documentation with examples");
        sb.AppendLine("4. Property documentation");
        sb.AppendLine("5. Method documentation with parameters, return values, and code examples");
        sb.AppendLine("6. Usage examples showing common scenarios");
        sb.AppendLine();
        sb.AppendLine("Return ONLY the markdown content, no explanations.");

        return sb.ToString();
    }

    public static string BuildDiagramPrompt(string projectName, List<FileMetadata> files, ProjectSummary summary)
    {
        var sb = new StringBuilder();

        sb.AppendLine("Generate a Mermaid class diagram showing the architecture of this project.");
        sb.AppendLine();
        sb.AppendLine($"## Project: {projectName}");
        sb.AppendLine();
        sb.AppendLine("## Namespaces");
        foreach (var ns in summary.Namespaces)
        {
            sb.AppendLine($"- {ns}");
        }
        sb.AppendLine();
        sb.AppendLine("## Classes and Relationships");

        foreach (var file in files)
        {
            foreach (var cls in file.Classes)
            {
                sb.AppendLine();
                sb.AppendLine($"### {cls.Name}");
                sb.AppendLine($"Namespace: {cls.Namespace}");

                if (cls.BaseTypes.Any())
                {
                    sb.AppendLine($"Inherits/Implements: {string.Join(", ", cls.BaseTypes)}");
                }

                // Show dependencies based on constructor parameters and properties
                var dependencies = new HashSet<string>();

                foreach (var ctor in cls.Constructors)
                {
                    foreach (var param in ctor.Parameters)
                    {
                        dependencies.Add(param.Type);
                    }
                }

                foreach (var prop in cls.Properties)
                {
                    dependencies.Add(prop.Type);
                }

                // Filter to only project types
                var projectDeps = dependencies
                    .Where(d => summary.Namespaces.Any(ns => d.Contains(ns.Split('.').Last())))
                    .ToList();

                if (projectDeps.Any())
                {
                    sb.AppendLine($"Dependencies: {string.Join(", ", projectDeps)}");
                }
            }
        }

        sb.AppendLine();
        sb.AppendLine("## Instructions");
        sb.AppendLine("Generate a Mermaid classDiagram showing:");
        sb.AppendLine("1. All public classes grouped by namespace");
        sb.AppendLine("2. Inheritance relationships (--|>)");
        sb.AppendLine("3. Implementation relationships (..|>)");
        sb.AppendLine("4. Composition/dependency relationships (-->, --o, --*)");
        sb.AppendLine("5. Key public methods for each class");
        sb.AppendLine();
        sb.AppendLine("Return ONLY the mermaid code starting with ```mermaid and ending with ```, no other text.");

        return sb.ToString();
    }
}