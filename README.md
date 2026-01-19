# DocGen - AI-Powered Codebase Documentation Generator

[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4)](https://dotnet.microsoft.com/)
[![Claude API](https://img.shields.io/badge/Claude-API-orange)](https://anthropic.com)
[![License](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

DocGen automatically generates comprehensive documentation for your codebase using Claude AI. Point it at a local folder or GitHub repository, and it will analyze your code and produce:

- **README.md** - Project overview, features, installation, and usage
- **API Documentation** - Detailed docs for every public class
- **Architecture Diagrams** - Mermaid diagrams showing class relationships

## Features

- **Smart Code Analysis** - Uses Roslyn to parse C# code and extract classes, methods, properties, and XML docs
- **GitHub Integration** - Clone and document any public GitHub repository
- **AI-Powered** - Leverages Claude to generate human-quality documentation
- **Configurable** - YAML config for customizing patterns, output, and behavior
- **Retry Logic** - Handles rate limiting and API errors gracefully

## Installation

### Prerequisites

- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Anthropic API Key](https://console.anthropic.com/)

### Build from Source

```bash
git clone https://github.com/yourusername/CodebaseDocGenerator.git
cd CodebaseDocGenerator/src/DocGen
dotnet build
```

## Quick Start

1. **Set your API key:**

```bash
# Windows PowerShell
$env:ANTHROPIC_API_KEY = "sk-ant-your-key-here"

# Windows CMD
set ANTHROPIC_API_KEY=sk-ant-your-key-here

# Mac/Linux
export ANTHROPIC_API_KEY="sk-ant-your-key-here"
```

2. **Generate documentation:**

```bash
cd src/DocGen

# Document a local project
dotnet run -- generate /path/to/your/project

# Document a GitHub repository
dotnet run -- generate https://github.com/owner/repo

# Specify output directory
dotnet run -- generate . --output ./my-docs

# Use a custom config file
dotnet run -- generate . --config ./docgen.yaml

# Skip API docs (faster, fewer API calls)
dotnet run -- generate . --skip-api-docs
```

## Usage

```
docgen generate <source> [options]

Arguments:
  <source>    GitHub URL or local folder path to document

Options:
  -o, --output <path>     Output directory [default: ./docs]
  -c, --config <path>     Path to docgen.yaml config file
  --skip-api-docs         Skip generating individual API docs
  --help                  Show help
```

## Configuration

Create a `docgen.yaml` file to customize behavior (see `docgen.example.yaml`):

```yaml
output_format: markdown

include_patterns:
  - "*.cs"
  - "*.py"
  - "*.js"
  - "*.ts"

exclude_patterns:
  - "*Test*.cs"
  - "*.Designer.cs"
  - "*.g.cs"

ignore_dirs:
  - node_modules
  - bin
  - obj
  - .git

documentation:
  generate_readme: true
  generate_api_docs: true
  generate_diagrams: true

claude:
  model: claude-sonnet-4-20250514
  max_tokens: 4096
```

## Output Structure

```
docs/
├── index.md                 # Documentation home
├── README.md                # Generated project README
├── docgen-report.json       # Generation metadata
├── api/
│   ├── index.md             # API reference index
│   ├── ClassName.md         # Per-class documentation
│   └── ...
└── diagrams/
    ├── architecture.md      # Viewable diagram
    └── architecture.mermaid # Raw Mermaid code
```

## Project Structure

```
CodebaseDocGenerator/
├── src/DocGen/
│   ├── Analysis/        # Roslyn-based code parsing (CodeAnalyzer, CSharpParser)
│   ├── Claude/          # API client, prompts, and documentation generator
│   ├── Cli/             # Command-line interface (GenerateCommand)
│   ├── Config/          # YAML configuration loader and models
│   ├── Core/            # Logging and validation utilities
│   ├── Ingestion/       # File discovery, tree generation, Git cloning
│   └── Output/          # Documentation and index file writers
├── docgen.example.yaml  # Example configuration file
└── README.md
```

## Supported Languages

Currently supported:
- C# (full AST parsing with Roslyn)

Planned:
- Python
- TypeScript/JavaScript
- Java

## API Costs

DocGen uses Claude's API, which has associated costs. Typical usage:

| Project Size | API Calls | Estimated Cost |
|--------------|-----------|----------------|
| Small (5-10 classes) | ~12 | ~$0.05 |
| Medium (20-30 classes) | ~35 | ~$0.15 |
| Large (50+ classes) | ~60+ | ~$0.30+ |

Use `--skip-api-docs` to reduce costs during testing.

## Contributing

Contributions are welcome! Please:

1. Fork the repository
2. Create a feature branch (`git checkout -b feature/amazing-feature`)
3. Commit your changes (`git commit -m 'Add amazing feature'`)
4. Push to the branch (`git push origin feature/amazing-feature`)
5. Open a Pull Request

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## Acknowledgments

- [Anthropic](https://anthropic.com) for the Claude API
- [Roslyn](https://github.com/dotnet/roslyn) for C# parsing
- [LibGit2Sharp](https://github.com/libgit2/libgit2sharp) for Git operations
