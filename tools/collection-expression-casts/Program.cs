using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.Build.Locator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.MSBuild;
using Microsoft.CodeAnalysis.Text;

namespace CollectionExpressionCasts;

/// <summary>
/// Adds an explicit array cast to every collection expression the compiler converts to a generic
/// collection interface, so WinRT marshalling never sees a builder type.
/// </summary>
internal static class Program
{
    private static readonly HashSet<string> s_collectionInterfaces =
    [
        "System.Collections.Generic.IEnumerable<T>",
        "System.Collections.Generic.IReadOnlyCollection<T>",
        "System.Collections.Generic.IReadOnlyList<T>",
    ];

    private static async Task<int> Main(string[] args)
    {
        var apply = args.Contains("--apply", StringComparer.OrdinalIgnoreCase);
        var projects = ProjectsFrom(args);
        if (projects.Count == 0)
        {
            Console.Error.WriteLine("usage: collection-expression-casts --project <path.csproj> [--project ...] [--apply]");
            return 2;
        }

        MSBuildLocator.RegisterDefaults();
        return await RunAsync(projects, apply);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static async Task<int> RunAsync(List<string> projects, bool apply)
    {
        using var workspace = MSBuildWorkspace.Create();
        workspace.WorkspaceFailed += (_, e) =>
        {
            if (e.Diagnostic.Kind == WorkspaceDiagnosticKind.Failure)
            {
                Console.Error.WriteLine($"workspace: {e.Diagnostic.Message}");
            }
        };

        var totalFound = 0;
        var totalChanged = 0;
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

                var text = await document.GetTextAsync();
                var root = await document.GetSyntaxRootAsync();
                var model = await document.GetSemanticModelAsync();
                if (root is null || model is null)
                {
                    continue;
                }

                var insertions = new List<(int Position, string Cast)>();

                foreach (var node in root.DescendantNodes().OfType<CollectionExpressionSyntax>())
                {
                    if (node.Parent is CastExpressionSyntax)
                    {
                        continue;
                    }

                    if (!TryGetElementType(model.GetTypeInfo(node).ConvertedType, out var elementType))
                    {
                        continue;
                    }

                    var name = elementType.ToMinimalDisplayString(model, node.SpanStart);
                    insertions.Add((node.SpanStart, $"({name}[])"));
                }

                totalFound += insertions.Count;
                if (insertions.Count == 0)
                {
                    continue;
                }

                var filePath = document.FilePath ?? document.Name;
                if (!apply)
                {
                    foreach (var insertion in insertions)
                    {
                        Console.WriteLine($"{filePath}({LineOf(text, insertion.Position)}): {insertion.Cast}");
                    }

                    continue;
                }

                var updated = ApplyInsertions(text, insertions);
                await File.WriteAllTextAsync(filePath, updated, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
                totalChanged += insertions.Count;
                totalFiles++;
            }
        }

        Console.WriteLine(apply
            ? $"applied {totalChanged} casts to {totalFiles} files"
            : $"found {totalFound} collection expressions needing a cast (dry run)");

        return 0;
    }

    private static bool TryGetElementType(ITypeSymbol? converted, out ITypeSymbol elementType)
    {
        elementType = null!;
        if (converted is not INamedTypeSymbol { TypeKind: TypeKind.Interface, TypeArguments.Length: 1 } named)
        {
            return false;
        }

        var signature = named.ConstructedFrom.ToDisplayString();
        if (!s_collectionInterfaces.Contains(signature))
        {
            return false;
        }

        elementType = named.TypeArguments[0];
        return true;
    }

    private static string ApplyInsertions(SourceText text, List<(int Position, string Cast)> insertions)
    {
        var content = text.ToString();
        foreach (var insertion in insertions.OrderByDescending(i => i.Position))
        {
            content = content.Insert(insertion.Position, insertion.Cast);
        }

        return content;
    }

    private static int LineOf(SourceText text, int position) => text.Lines.GetLineFromPosition(position).LineNumber + 1;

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