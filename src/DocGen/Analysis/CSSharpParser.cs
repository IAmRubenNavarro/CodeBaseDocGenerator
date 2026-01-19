using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using DocGen.Models;

namespace DocGen.Analysis;

public class CSharpParser
{
    public FileMetadata Parse(string filePath, string relativePath)
    {
        var code = File.ReadAllText(filePath);
        var tree = CSharpSyntaxTree.ParseText(code);
        var root = tree.GetCompilationUnitRoot();

        var metadata = new FileMetadata
        {
            FilePath = filePath,
            RelativePath = relativePath,
            Language = "csharp",
            LineCount = code.Split('\n').Length
        };

        // Extract usings
        metadata.Usings = root.Usings
            .Select(u => u.Name?.ToString() ?? "")
            .Where(u => !string.IsNullOrEmpty(u))
            .ToList();

        // Get the primary namespace
        var namespaceDecl = root.DescendantNodes()
            .OfType<BaseNamespaceDeclarationSyntax>()
            .FirstOrDefault();

        metadata.Namespace = namespaceDecl?.Name.ToString();

        // Extract classes
        var classes = root.DescendantNodes().OfType<ClassDeclarationSyntax>();
        foreach (var classDecl in classes)
        {
            metadata.Classes.Add(ParseClass(classDecl));
        }

        // Extract interfaces
        var interfaces = root.DescendantNodes().OfType<InterfaceDeclarationSyntax>();
        foreach (var interfaceDecl in interfaces)
        {
            metadata.Interfaces.Add(ParseInterface(interfaceDecl));
        }

        // Extract enums
        var enums = root.DescendantNodes().OfType<EnumDeclarationSyntax>();
        foreach (var enumDecl in enums)
        {
            metadata.Enums.Add(ParseEnum(enumDecl));
        }

        return metadata;
    }

    private ClassMetadata ParseClass(ClassDeclarationSyntax classDecl)
    {
        var metadata = new ClassMetadata
        {
            Name = classDecl.Identifier.Text,
            Summary = GetXmlSummary(classDecl),
            Modifiers = classDecl.Modifiers.Select(m => m.Text).ToList(),
            BaseTypes = classDecl.BaseList?.Types
                .Select(t => t.Type.ToString())
                .ToList() ?? new List<string>()
        };

        // Get namespace from parent
        var namespaceDecl = classDecl.Ancestors()
            .OfType<BaseNamespaceDeclarationSyntax>()
            .FirstOrDefault();
        metadata.Namespace = namespaceDecl?.Name.ToString();

        // Parse constructors
        var constructors = classDecl.Members.OfType<ConstructorDeclarationSyntax>();
        foreach (var ctor in constructors)
        {
            metadata.Constructors.Add(ParseConstructor(ctor));
        }

        // Parse methods
        var methods = classDecl.Members.OfType<MethodDeclarationSyntax>();
        foreach (var method in methods)
        {
            metadata.Methods.Add(ParseMethod(method));
        }

        // Parse properties
        var properties = classDecl.Members.OfType<PropertyDeclarationSyntax>();
        foreach (var prop in properties)
        {
            metadata.Properties.Add(ParseProperty(prop));
        }

        return metadata;
    }

    private InterfaceMetadata ParseInterface(InterfaceDeclarationSyntax interfaceDecl)
    {
        var metadata = new InterfaceMetadata
        {
            Name = interfaceDecl.Identifier.Text,
            Summary = GetXmlSummary(interfaceDecl),
            BaseTypes = interfaceDecl.BaseList?.Types
                .Select(t => t.Type.ToString())
                .ToList() ?? new List<string>()
        };

        // Get namespace
        var namespaceDecl = interfaceDecl.Ancestors()
            .OfType<BaseNamespaceDeclarationSyntax>()
            .FirstOrDefault();
        metadata.Namespace = namespaceDecl?.Name.ToString();

        // Parse methods
        var methods = interfaceDecl.Members.OfType<MethodDeclarationSyntax>();
        foreach (var method in methods)
        {
            metadata.Methods.Add(ParseMethod(method));
        }

        // Parse properties
        var properties = interfaceDecl.Members.OfType<PropertyDeclarationSyntax>();
        foreach (var prop in properties)
        {
            metadata.Properties.Add(ParseProperty(prop));
        }

        return metadata;
    }

    private EnumMetadata ParseEnum(EnumDeclarationSyntax enumDecl)
    {
        var metadata = new EnumMetadata
        {
            Name = enumDecl.Identifier.Text,
            Summary = GetXmlSummary(enumDecl)
        };

        // Get namespace
        var namespaceDecl = enumDecl.Ancestors()
            .OfType<BaseNamespaceDeclarationSyntax>()
            .FirstOrDefault();
        metadata.Namespace = namespaceDecl?.Name.ToString();

        foreach (var member in enumDecl.Members)
        {
            metadata.Members.Add(new EnumMemberMetadata
            {
                Name = member.Identifier.Text,
                Value = member.EqualsValue?.Value.ToString(),
                Summary = GetXmlSummary(member)
            });
        }

        return metadata;
    }

    private MethodMetadata ParseMethod(MethodDeclarationSyntax method)
    {
        var metadata = new MethodMetadata
        {
            Name = method.Identifier.Text,
            Summary = GetXmlSummary(method),
            ReturnType = method.ReturnType.ToString(),
            ReturnDescription = GetXmlReturns(method),
            Modifiers = method.Modifiers.Select(m => m.Text).ToList()
        };

        // Parse parameters
        foreach (var param in method.ParameterList.Parameters)
        {
            metadata.Parameters.Add(new ParameterMetadata
            {
                Name = param.Identifier.Text,
                Type = param.Type?.ToString() ?? "object",
                Description = GetXmlParamDescription(method, param.Identifier.Text),
                DefaultValue = param.Default?.Value.ToString()
            });
        }

        return metadata;
    }

    private ConstructorMetadata ParseConstructor(ConstructorDeclarationSyntax ctor)
    {
        var metadata = new ConstructorMetadata
        {
            Name = ctor.Identifier.Text,
            Summary = GetXmlSummary(ctor),
            Modifiers = ctor.Modifiers.Select(m => m.Text).ToList()
        };

        foreach (var param in ctor.ParameterList.Parameters)
        {
            metadata.Parameters.Add(new ParameterMetadata
            {
                Name = param.Identifier.Text,
                Type = param.Type?.ToString() ?? "object",
                Description = GetXmlParamDescription(ctor, param.Identifier.Text),
                DefaultValue = param.Default?.Value.ToString()
            });
        }

        return metadata;
    }

    private PropertyMetadata ParseProperty(PropertyDeclarationSyntax prop)
    {
        var accessors = prop.AccessorList?.Accessors;

        return new PropertyMetadata
        {
            Name = prop.Identifier.Text,
            Type = prop.Type.ToString(),
            Summary = GetXmlSummary(prop),
            Modifiers = prop.Modifiers.Select(m => m.Text).ToList(),
            HasGetter = accessors?.Any(a => a.Kind() == SyntaxKind.GetAccessorDeclaration) ?? prop.ExpressionBody != null,
            HasSetter = accessors?.Any(a => a.Kind() == SyntaxKind.SetAccessorDeclaration || a.Kind() == SyntaxKind.InitAccessorDeclaration) ?? false
        };
    }

    private static string? GetXmlSummary(SyntaxNode node)
    {
        var trivia = node.GetLeadingTrivia()
            .Select(t => t.GetStructure())
            .OfType<DocumentationCommentTriviaSyntax>()
            .FirstOrDefault();

        if (trivia == null) return null;

        var summaryElement = trivia.ChildNodes()
            .OfType<XmlElementSyntax>()
            .FirstOrDefault(e => e.StartTag.Name.ToString() == "summary");

        if (summaryElement == null) return null;

        var content = summaryElement.Content.ToString();
        return CleanXmlContent(content);
    }

    private static string? GetXmlReturns(MethodDeclarationSyntax method)
    {
        var trivia = method.GetLeadingTrivia()
            .Select(t => t.GetStructure())
            .OfType<DocumentationCommentTriviaSyntax>()
            .FirstOrDefault();

        if (trivia == null) return null;

        var returnsElement = trivia.ChildNodes()
            .OfType<XmlElementSyntax>()
            .FirstOrDefault(e => e.StartTag.Name.ToString() == "returns");

        if (returnsElement == null) return null;

        return CleanXmlContent(returnsElement.Content.ToString());
    }

    private static string? GetXmlParamDescription(SyntaxNode node, string paramName)
    {
        var trivia = node.GetLeadingTrivia()
            .Select(t => t.GetStructure())
            .OfType<DocumentationCommentTriviaSyntax>()
            .FirstOrDefault();

        if (trivia == null) return null;

        var paramElement = trivia.ChildNodes()
            .OfType<XmlElementSyntax>()
            .FirstOrDefault(e =>
                e.StartTag.Name.ToString() == "param" &&
                e.StartTag.Attributes
                    .OfType<XmlNameAttributeSyntax>()
                    .Any(a => a.Identifier.Identifier.Text == paramName));

        if (paramElement == null) return null;

        return CleanXmlContent(paramElement.Content.ToString());
    }

    private static string CleanXmlContent(string content)
    {
        // Remove leading /// and whitespace from each line
        var lines = content.Split('\n')
            .Select(l => l.Trim().TrimStart('/').Trim())
            .Where(l => !string.IsNullOrWhiteSpace(l));

        return string.Join(" ", lines);
    }
}