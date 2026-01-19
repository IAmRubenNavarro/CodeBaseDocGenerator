// See https://aka.ms/new-console-template for more information
using System.CommandLine;
using DocGen.Cli;

var rootCommand = new RootCommand("Codebase Documentation Generator - Generate docs using Claude AI");

rootCommand.Add(GenerateCommand.Create());

return await rootCommand.InvokeAsync(args);