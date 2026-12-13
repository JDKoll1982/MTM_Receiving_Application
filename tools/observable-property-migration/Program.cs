using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Converts field-based [ObservableProperty] declarations to partial properties, which is what
// MVVMTK0045 asks for in a WinUI project. The public member name is unchanged (the toolkit derives it
// from the field name the same way), so call sites and {x:Bind} paths keep working.
//
//   [ObservableProperty]                      [ObservableProperty]
//   private bool _isBusy = true;       ->     public partial bool IsBusy { get; set; } = true;
//
// Direct reads and writes of the field inside its declaring type are renamed to the property, which is
// also what clears MVVMTK0034.
//
// Usage:
//   dotnet run --project tools/observable-property-migration -- <repo-root> [--apply] [--module Module_Core]
// Without --apply it prints what would change and writes nothing.

var root = args.Length > 0 ? Path.GetFullPath(args[0]) : Directory.GetCurrentDirectory();
var apply = args.Contains("--apply");
var moduleIndex = Array.IndexOf(args, "--module");
var module = moduleIndex >= 0 && moduleIndex + 1 < args.Length ? args[moduleIndex + 1] : null;

if (!Directory.Exists(root))
{
    Console.Error.WriteLine($"Repository root not found: {root}");
    return 2;
}

var files = Directory
    .EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
    .Where(path => !path.Contains(@"\obj\"))
    .Where(path => !path.Contains(@"\bin\"))
    .Where(path => !path.Contains(@"\tools\"))
    .Where(path => !path.Contains(@"\MTM_Receiving_Application.Tests\"))
    .Where(path => module is null || path.Contains($@"\{module}\"))
    .OrderBy(path => path)
    .ToList();

var convertedFields = 0;
var renamedReferences = 0;
var changedFiles = 0;
var skipped = new List<string>();

foreach (var file in files)
{
    var original = File.ReadAllText(file);
    if (!original.Contains("[ObservableProperty]", StringComparison.Ordinal))
    {
        continue;
    }

    var tree = CSharpSyntaxTree.ParseText(
        original,
        new CSharpParseOptions(LanguageVersion.Preview)
    );
    var syntaxRoot = tree.GetRoot();

    var renamesByType = new Dictionary<TypeDeclarationSyntax, Dictionary<string, string>>();
    var fieldsToConvert = new List<FieldDeclarationSyntax>();

    foreach (var type in syntaxRoot.DescendantNodes().OfType<TypeDeclarationSyntax>())
    {
        foreach (var field in type.Members.OfType<FieldDeclarationSyntax>())
        {
            if (!HasObservablePropertyAttribute(field))
            {
                continue;
            }

            if (field.Declaration.Variables.Count != 1)
            {
                skipped.Add($"{Relative(root, file)}: multi-variable field");
                continue;
            }

            if (
                field.Modifiers.Any(SyntaxKind.StaticKeyword)
                || field.Modifiers.Any(SyntaxKind.ConstKeyword)
                || field.Modifiers.Any(SyntaxKind.ReadOnlyKeyword)
            )
            {
                skipped.Add($"{Relative(root, file)}: static, const or readonly field");
                continue;
            }

            var fieldName = field.Declaration.Variables[0].Identifier.Text;
            var propertyName = ToPropertyName(fieldName);
            if (propertyName == fieldName)
            {
                skipped.Add($"{Relative(root, file)}: cannot derive a property name from '{fieldName}'");
                continue;
            }

            fieldsToConvert.Add(field);
            if (!renamesByType.TryGetValue(type, out var renames))
            {
                renames = new Dictionary<string, string>(StringComparer.Ordinal);
                renamesByType[type] = renames;
            }

            renames[fieldName] = propertyName;
        }
    }

    if (fieldsToConvert.Count == 0)
    {
        continue;
    }

    var rewriter = new ObservablePropertyRewriter(fieldsToConvert.ToHashSet(), renamesByType);
    var rewritten = (CompilationUnitSyntax)rewriter.Visit(syntaxRoot)!;
    var updated = rewritten.ToFullString();

    if (updated == original)
    {
        continue;
    }

    var fileRenames = renamesByType.Values.Sum(map => map.Count);
    convertedFields += fieldsToConvert.Count;
    renamedReferences += rewriter.RenamedReferences;
    changedFiles++;

    Console.WriteLine(
        $"{Relative(root, file)}: {fieldsToConvert.Count} field(s), {rewriter.RenamedReferences} reference(s)"
    );

    if (apply)
    {
        File.WriteAllText(file, updated);
    }
}

Console.WriteLine();
Console.WriteLine(
    $"{(apply ? "Converted" : "Would convert")} {convertedFields} field(s) in {changedFiles} file(s); "
        + $"{renamedReferences} direct reference(s) renamed."
);
foreach (var note in skipped)
{
    Console.WriteLine($"SKIP {note}");
}

return 0;

static bool HasObservablePropertyAttribute(FieldDeclarationSyntax field) =>
    field.AttributeLists.SelectMany(list => list.Attributes)
        .Any(attribute =>
        {
            var name = attribute.Name.ToString();
            var simple = name.Contains('.') ? name[(name.LastIndexOf('.') + 1)..] : name;
            return simple is "ObservableProperty" or "ObservablePropertyAttribute";
        });

static string ToPropertyName(string fieldName)
{
    var trimmed = fieldName.TrimStart('_');
    if (trimmed.StartsWith("m_", StringComparison.Ordinal) || trimmed.StartsWith("s_", StringComparison.Ordinal))
    {
        trimmed = trimmed[2..];
    }

    if (trimmed.Length == 0 || !char.IsLetter(trimmed[0]))
    {
        return fieldName;
    }

    return char.ToUpperInvariant(trimmed[0]) + trimmed[1..];
}

static string Relative(string root, string path) => Path.GetRelativePath(root, path);

internal sealed class ObservablePropertyRewriter : CSharpSyntaxRewriter
{
    private readonly HashSet<FieldDeclarationSyntax> _fieldsToConvert;
    private readonly Dictionary<TypeDeclarationSyntax, Dictionary<string, string>> _renamesByType;
    private readonly Stack<Dictionary<string, string>> _scopes = new();

    public ObservablePropertyRewriter(
        HashSet<FieldDeclarationSyntax> fieldsToConvert,
        Dictionary<TypeDeclarationSyntax, Dictionary<string, string>> renamesByType
    )
    {
        _fieldsToConvert = fieldsToConvert;
        _renamesByType = renamesByType;
    }

    public int RenamedReferences { get; private set; }

    public override SyntaxNode? VisitClassDeclaration(ClassDeclarationSyntax node) =>
        VisitType(node, base.VisitClassDeclaration);

    public override SyntaxNode? VisitStructDeclaration(StructDeclarationSyntax node) =>
        VisitType(node, base.VisitStructDeclaration);

    public override SyntaxNode? VisitRecordDeclaration(RecordDeclarationSyntax node) =>
        VisitType(node, base.VisitRecordDeclaration);

    private SyntaxNode? VisitType<T>(T node, Func<T, SyntaxNode?> visit)
        where T : TypeDeclarationSyntax
    {
        if (_renamesByType.TryGetValue(node, out var renames))
        {
            _scopes.Push(renames);
            try
            {
                return visit(node);
            }
            finally
            {
                _scopes.Pop();
            }
        }

        return visit(node);
    }

    public override SyntaxNode? VisitFieldDeclaration(FieldDeclarationSyntax node)
    {
        if (!_fieldsToConvert.Contains(node))
        {
            return base.VisitFieldDeclaration(node);
        }

        var variable = node.Declaration.Variables[0];
        var propertyName = ToPropertyName(variable.Identifier.Text);
        var type = node.Declaration.Type.WithoutTrivia();

        var declaration = $"public partial {type} {propertyName} {{ get; set; }}";
        if (variable.Initializer is not null)
        {
            declaration += $" = {variable.Initializer.Value.ToFullString().Trim()};";
        }

        var property = (PropertyDeclarationSyntax)
            SyntaxFactory.ParseMemberDeclaration(declaration)!;

        // Indentation goes on the property first: with attribute lists attached, the node's first token
        // is the attribute's bracket, so setting leading trivia afterwards would overwrite the blank line
        // and indentation that belong to the attributes.
        property = property
            .WithLeadingTrivia(IndentationOf(node))
            .WithAttributeLists(node.AttributeLists)
            .WithTrailingTrivia(node.GetTrailingTrivia());

        return property;
    }

    private static SyntaxTriviaList IndentationOf(SyntaxNode node)
    {
        var indentation = node.GetLeadingTrivia()
            .Where(trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia))
            .LastOrDefault();

        return indentation.IsKind(SyntaxKind.WhitespaceTrivia)
            ? SyntaxFactory.TriviaList(indentation)
            : SyntaxFactory.TriviaList();
    }

    public override SyntaxNode? VisitIdentifierName(IdentifierNameSyntax node)
    {
        foreach (var scope in _scopes)
        {
            if (scope.TryGetValue(node.Identifier.Text, out var replacement))
            {
                RenamedReferences++;
                return node.WithIdentifier(
                    SyntaxFactory.Identifier(
                        node.Identifier.LeadingTrivia,
                        replacement,
                        node.Identifier.TrailingTrivia
                    )
                );
            }
        }

        return base.VisitIdentifierName(node);
    }

    private static string ToPropertyName(string fieldName)
    {
        var trimmed = fieldName.TrimStart('_');
        if (trimmed.Length == 0 || !char.IsLetter(trimmed[0]))
        {
            return fieldName;
        }

        return char.ToUpperInvariant(trimmed[0]) + trimmed[1..];
    }
}
