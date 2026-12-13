using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.Build.Locator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.MSBuild;

namespace ObservableHookSignatures;

/// <summary>
/// Aligns <c>OnXChanged</c>/<c>OnXChanging</c> partial method declarations with the generated
/// declaration, which uses the observable property's type verbatim (nullability included).
/// </summary>
internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        var apply = args.Contains("--apply", StringComparer.OrdinalIgnoreCase);
        var projects = ProjectsFrom(args);
        if (projects.Count == 0)
        {
            Console.Error.WriteLine("usage: observable-hook-signatures --project <path.csproj> [--project ...] [--only <build-output.txt>] [--apply]");
            return 2;
        }

        var targets = TargetsFrom(OptionValue(args, "--only"));
        MSBuildLocator.RegisterDefaults();
        return await RunAsync(projects, apply, targets);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static async Task<int> RunAsync(List<string> projects, bool apply, HashSet<(string Path, int Line)> targets)
    {
        using var workspace = MSBuildWorkspace.Create();
        var totalRealigned = 0;
        var totalFiles = 0;

        foreach (var path in projects)
        {
            var project = await workspace.OpenProjectAsync(path);
            Console.WriteLine($"project {project.Name}: {project.DocumentIds.Count} documents");

            foreach (var documentId in project.DocumentIds)
            {
                var document = project.GetDocument(documentId);
                if (document is null || !document.SupportsSemanticModel)
                {
                    continue;
                }

                var root = await document.GetSyntaxRootAsync();
                var model = await document.GetSemanticModelAsync();
                if (root is null || model is null)
                {
                    continue;
                }

                var filePath = Path.GetFullPath(document.FilePath ?? document.Name);
                var text = root.GetText();
                var replacements = new Dictionary<MethodDeclarationSyntax, MethodDeclarationSyntax>();
                foreach (var method in root.DescendantNodes().OfType<MethodDeclarationSyntax>())
                {
                    if (targets.Count > 0)
                    {
                        var line = text.Lines.GetLineFromPosition(method.SpanStart).LineNumber + 1;
                        if (!targets.Contains((filePath, line)))
                        {
                            continue;
                        }
                    }

                    var aligned = TryAlign(method, model);
                    if (aligned is not null)
                    {
                        replacements[method] = aligned;
                    }
                }

                if (replacements.Count == 0)
                {
                    continue;
                }

                totalRealigned += replacements.Count;
                totalFiles++;

                foreach (var pair in replacements)
                {
                    var line = text.Lines.GetLineFromPosition(pair.Key.SpanStart).LineNumber + 1;
                    Console.WriteLine($"{filePath}({line}): {pair.Key.Identifier.Text}");
                }

                if (apply)
                {
                    var updated = root.ReplaceNodes(replacements.Keys, (original, _) => replacements[original]);
                    await File.WriteAllTextAsync(filePath, updated.ToFullString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
                }
            }
        }

        Console.WriteLine(apply
            ? $"realigned {totalRealigned} hooks in {totalFiles} files"
            : $"found {totalRealigned} hooks to realign (dry run)");

        return 0;
    }

    private static MethodDeclarationSyntax? TryAlign(MethodDeclarationSyntax method, SemanticModel model)
    {
        if (!method.Modifiers.Any(SyntaxKind.PartialKeyword) || method.ParameterList.Parameters.Count != 2)
        {
            return null;
        }

        var propertyName = PropertyNameOf(method.Identifier.Text);
        if (propertyName is null)
        {
            return null;
        }

        var symbol = model.GetDeclaredSymbol(method);
        if (symbol?.ContainingType is not { } containingType)
        {
            return null;
        }

        var property = containingType.GetMembers(propertyName).OfType<IPropertySymbol>().FirstOrDefault();
        if (property is null)
        {
            return null;
        }

        var parameters = method.ParameterList.Parameters;
        var typeName = property.Type.ToMinimalDisplayString(model, method.SpanStart);

        var updated = method.WithParameterList(
            method.ParameterList.WithParameters(
                SyntaxFactory.SeparatedList(
                    parameters.Select(p => SyntaxFactory.Parameter(p.Identifier)
                        .WithType(SyntaxFactory.ParseTypeName(typeName).WithTriviaFrom(p.Type!))
                        .WithDefault(p.Default)
                        .WithModifiers(p.Modifiers)))));

        return updated;
    }

    private static string? PropertyNameOf(string methodName)
    {
        if (!methodName.StartsWith("On", StringComparison.Ordinal))
        {
            return null;
        }

        foreach (var suffix in (ReadOnlySpan<string>)["Changing", "Changed"])
        {
            if (methodName.EndsWith(suffix, StringComparison.Ordinal))
            {
                var name = methodName[2..^suffix.Length];
                return name.Length == 0 ? null : name;
            }
        }

        return null;
    }

    private static HashSet<(string Path, int Line)> TargetsFrom(string? warningsFile)
    {
        var targets = new HashSet<(string Path, int Line)>();
        if (string.IsNullOrEmpty(warningsFile) || !File.Exists(warningsFile))
        {
            return targets;
        }

        foreach (var line in File.ReadLines(warningsFile))
        {
            var match = System.Text.RegularExpressions.Regex.Match(line, @"^(.+?\.cs)\((\d+),\d+\): warning CS8826");
            if (match.Success)
            {
                targets.Add((Path.GetFullPath(match.Groups[1].Value), int.Parse(match.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture)));
            }
        }

        return targets;
    }

    private static string? OptionValue(string[] args, string option)
    {
        for (var i = 0; i < args.Length - 1; i++)
        {
            if (args[i].Equals(option, StringComparison.OrdinalIgnoreCase))
            {
                return args[i + 1];
            }
        }

        return null;
    }

    private static List<string> ProjectsFrom(string[] args)
    {
        var projects = new List<string>();
        for (var i = 0; i < args.Length; i++)
        {
            if (args[i].Equals("--project", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                projects.Add(Path.GetFullPath(args[++i]));
            }
        }

        return projects;
    }
}