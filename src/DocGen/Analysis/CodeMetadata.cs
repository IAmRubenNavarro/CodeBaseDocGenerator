namespace DocGen.Models;

public class FileMetadata
{
    public required string FilePath { get; set; }
    public required string RelativePath { get; set; }
    public required string Language { get; set; }
    public string? Namespace { get; set; }
    public List<string> Usings { get; set; } = new();
    public List<ClassMetadata> Classes { get; set; } = new();
    public List<InterfaceMetadata> Interfaces { get; set; } = new();
    public List<EnumMetadata> Enums { get; set; } = new();
    public int LineCount { get; set; }

    public int TotalPublicMembers =>
        Classes.Sum(c => c.PublicMethodCount + c.PublicPropertyCount) +
        Interfaces.Sum(i => i.Methods.Count + i.Properties.Count);
}

public class ClassMetadata
{
    public required string Name { get; set; }
    public string? Namespace { get; set; }
    public string? Summary { get; set; }
    public List<string> BaseTypes { get; set; } = new();
    public List<string> Modifiers { get; set; } = new();
    public List<MethodMetadata> Methods { get; set; } = new();
    public List<PropertyMetadata> Properties { get; set; } = new();
    public List<ConstructorMetadata> Constructors { get; set; } = new();
    public bool IsStatic => Modifiers.Contains("static");
    public bool IsAbstract => Modifiers.Contains("abstract");
    public bool IsPublic => Modifiers.Contains("public");

    public int PublicMethodCount => Methods.Count(m => m.IsPublic);
    public int PublicPropertyCount => Properties.Count(p => p.IsPublic);
}

public class InterfaceMetadata
{
    public required string Name { get; set; }
    public string? Namespace { get; set; }
    public string? Summary { get; set; }
    public List<string> BaseTypes { get; set; } = new();
    public List<MethodMetadata> Methods { get; set; } = new();
    public List<PropertyMetadata> Properties { get; set; } = new();
}

public class EnumMetadata
{
    public required string Name { get; set; }
    public string? Namespace { get; set; }
    public string? Summary { get; set; }
    public List<EnumMemberMetadata> Members { get; set; } = new();
}

public class EnumMemberMetadata
{
    public required string Name { get; set; }
    public string? Value { get; set; }
    public string? Summary { get; set; }
}

public class MethodMetadata
{
    public required string Name { get; set; }
    public string? Summary { get; set; }
    public string? ReturnType { get; set; }
    public string? ReturnDescription { get; set; }
    public List<ParameterMetadata> Parameters { get; set; } = new();
    public List<string> Modifiers { get; set; } = new();
    public bool IsAsync => Modifiers.Contains("async");
    public bool IsStatic => Modifiers.Contains("static");
    public bool IsPublic => Modifiers.Contains("public");
    public bool IsOverride => Modifiers.Contains("override");
    public bool IsVirtual => Modifiers.Contains("virtual");

    public string Signature
    {
        get
        {
            var parameters = string.Join(", ", Parameters.Select(p => $"{p.Type} {p.Name}"));
            return $"{ReturnType} {Name}({parameters})";
        }
    }
}

public class ConstructorMetadata
{
    public required string Name { get; set; }
    public string? Summary { get; set; }
    public List<ParameterMetadata> Parameters { get; set; } = new();
    public List<string> Modifiers { get; set; } = new();
    public bool IsPublic => Modifiers.Contains("public");
}

public class PropertyMetadata
{
    public required string Name { get; set; }
    public required string Type { get; set; }
    public string? Summary { get; set; }
    public List<string> Modifiers { get; set; } = new();
    public bool HasGetter { get; set; }
    public bool HasSetter { get; set; }
    public bool IsPublic => Modifiers.Contains("public");
    public bool IsRequired => Modifiers.Contains("required");
}

public class ParameterMetadata
{
    public required string Name { get; set; }
    public required string Type { get; set; }
    public string? Description { get; set; }
    public string? DefaultValue { get; set; }
    public bool IsOptional => DefaultValue != null;
}