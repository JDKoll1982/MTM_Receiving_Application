using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using FluentAssertions;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Conventions;

/// <summary>
/// Guards for the conventions that specs 008 to 016 cleaned up. Each of these rules was violated
/// hundreds of times before it was written down, because nothing failed when a new page, field, or
/// test broke it. Every test here names the offending file and line so a regression is fixable
/// without re-running an external scan.
/// </summary>
public sealed class ConventionGuardTests
{
    private static readonly string s_root = FindRepositoryRoot();

    [Fact]
    public void PageMarkup_ShouldNameATypeRampRung_InsteadOfANumericSize()
    {
        var offenders = new List<string>();

        foreach (var path in MarkupFiles())
        {
            foreach (var (number, text) in ReadLines(path))
            {
                if (Regex.IsMatch(text, "FontSize\\s*=\\s*\"\\d"))
                {
                    offenders.Add($"{Rel(path)}:{number}  {text.Trim()}");
                }
            }
        }

        offenders
            .Should()
            .BeEmpty(
                "a FontSize takes its value from TypeRamp.xaml, never a number: "
                    + "FontSize=\"{StaticResource FontSizeBody}\""
            );
    }

    [Fact]
    public void PageMarkup_ShouldUseTheFourEpixelScale_ForEverySpacingValue()
    {
        // 4 epx up to 16, then 8 epx. 20 and 28 are multiples of four but off the scale.
        var allowed = new HashSet<int> { 0, 4, 8, 12, 16, 24, 32, 40, 48 };
        const int GeometryFloor = 80; // pane gutters reserve structural space, not rhythm
        var property = new Regex(
            "\\b(Spacing|RowSpacing|ColumnSpacing|Margin|Padding)=\"([-\\d., ]+)\""
        );
        var offenders = new List<string>();

        foreach (var path in MarkupFiles())
        {
            foreach (var (number, text) in ReadLines(path))
            {
                foreach (Match match in property.Matches(text))
                {
                    foreach (var component in match.Groups[2].Value.Split(','))
                    {
                        if (!int.TryParse(component.Trim(), out var value))
                        {
                            continue;
                        }

                        if (Math.Abs(value) >= GeometryFloor || allowed.Contains(Math.Abs(value)))
                        {
                            continue;
                        }

                        offenders.Add($"{Rel(path)}:{number}  {match.Value}");
                    }
                }
            }
        }

        offenders
            .Should()
            .BeEmpty("spacing runs 0, 4, 8, 12, 16, 24, 32, 40, 48 — 20 and 28 are off-scale");
    }

    [Fact]
    public void PageMarkup_ShouldNameAThemeBrush_InsteadOfAColourLiteral()
    {
        var literal = new Regex("\"#[0-9A-Fa-f]{6,8}\"");
        var offenders = new List<string>();

        foreach (var path in MarkupFiles())
        {
            foreach (var (number, text) in ReadLines(path))
            {
                // A brush defined in a resource dictionary is where the theme lives, not a
                // violation: those definitions are the destination.
                if (!literal.IsMatch(text) || text.Contains("x:Key=", StringComparison.Ordinal))
                {
                    continue;
                }

                offenders.Add($"{Rel(path)}:{number}  {text.Trim()}");
            }
        }

        offenders
            .Should()
            .BeEmpty(
                "colours come from OverlayScrims.xaml, ChartPalette.xaml, or a WinUI theme resource"
            );
    }

    [Fact]
    public void PageMarkup_ShouldOnlyNameDefinedTokens_WhenAStaticResourceIsUsed()
    {
        // The token families this app owns. A key from one of them that no dictionary defines is a page
        // that throws "Cannot find a Resource with the Name/Key …" the moment it is navigated to, because
        // the dictionaries are merged at runtime and the markup compiler never sees them.
        var token = new Regex("\\{StaticResource (?<key>(?:Padding|Spacing|FontSize)[A-Za-z0-9_]*)\\}");
        var declaration = new Regex("x:Key=\"(?<key>[^\"]+)\"");
        var defined = new HashSet<string>(StringComparer.Ordinal);
        var usages = new List<(string Path, int Number, string Key)>();
        var offenders = new List<string>();

        foreach (var path in EnumerateFiles("*.xaml").Where(path => !IsBuildOutput(path)))
        {
            foreach (var (number, text) in ReadLines(path))
            {
                foreach (Match key in declaration.Matches(text))
                {
                    defined.Add(key.Groups["key"].Value);
                }

                foreach (Match usage in token.Matches(text))
                {
                    usages.Add((path, number, usage.Groups["key"].Value));
                }
            }
        }

        foreach (var usage in usages)
        {
            if (!defined.Contains(usage.Key))
            {
                offenders.Add($"{Rel(usage.Path)}:{usage.Number}  {usage.Key}");
            }
        }

        offenders
            .Should()
            .BeEmpty(
                "every Padding, Spacing and FontSize key names a resource a dictionary defines — "
                    + "an undefined one throws when the page is opened"
            );
    }

    [Fact]
    public void PageMarkup_ShouldMatchTheTokenFamilyToTheProperty_WhenASpacingOrPaddingTokenIsUsed()
    {
        // Spacing*.xaml doubles feed Spacing, RowSpacing and ColumnSpacing; Padding* and Margin* thicknesses
        // feed Padding and Margin. Both read as `{StaticResource …}`, so the markup compiler accepts the
        // wrong pairing and the page throws XamlParseException the first time it is opened:
        // "the type 'Windows.Foundation.Double' cannot be assigned to the type 'Thickness'".
        var usage = new Regex(
            "(?<property>Padding|Margin|RowSpacing|ColumnSpacing|Spacing)=\"\\{StaticResource (?<key>[A-Za-z0-9_]+)\\}\""
        );
        var offenders = new List<string>();

        foreach (var path in EnumerateFiles("*.xaml").Where(path => !IsBuildOutput(path)))
        {
            foreach (var (number, text) in ReadLines(path))
            {
                foreach (Match match in usage.Matches(text))
                {
                    var property = match.Groups["property"].Value;
                    var key = match.Groups["key"].Value;
                    var wantsThickness = property is "Padding" or "Margin";
                    var isThicknessToken = key.StartsWith("Padding", StringComparison.Ordinal)
                        || key.StartsWith("Margin", StringComparison.Ordinal);
                    var isSpacingToken = key.StartsWith("Spacing", StringComparison.Ordinal);

                    if (wantsThickness && isSpacingToken)
                    {
                        offenders.Add($"{Rel(path)}:{number}  {property}=\"{key}\" is a double");
                    }
                    else if (!wantsThickness && isThicknessToken)
                    {
                        offenders.Add($"{Rel(path)}:{number}  {property}=\"{key}\" is a thickness");
                    }
                }
            }
        }

        offenders
            .Should()
            .BeEmpty(
                "a Padding or Margin takes a thickness token and a spacing property takes a spacing one — "
                    + "the mismatch compiles and throws when the page opens"
            );
    }

    [Fact]
    public void SourceFiles_ShouldDeclareFileScopedNamespaces_ForEverySourceFile()
    {
        var blockNamespace = new Regex("^namespace\\s+[\\w.]+\\s*$");
        var offenders = new List<string>();

        foreach (var path in SourceFiles())
        {
            foreach (var (number, text) in ReadLines(path))
            {
                if (blockNamespace.IsMatch(text.TrimEnd()))
                {
                    offenders.Add($"{Rel(path)}:{number}  {text.Trim()}");
                }
            }
        }

        offenders.Should().BeEmpty("every file declares `namespace X.Y.Z;` on one line");
    }

    [Fact]
    public void PrivateStaticFields_ShouldBePrefixedWithS_ForEveryStaticField()
    {
        // The type token is required: without it the pattern only matches a declaration whose
        // type is missing, which is why this guard read green while `private static int x = 1;`
        // went straight through.
        var field = new Regex(
            "^\\s*(?:private|internal|protected)\\s+"
                + "(?:static\\s+readonly|readonly\\s+static|static)\\s+"
                + "(?<type>[\\w<>?,\\[\\]\\.]+)\\s+(?<name>[A-Za-z_]\\w*)\\s*(=(?![=>])|;)"
        );
        var offenders = new List<string>();

        foreach (var path in SourceFiles())
        {
            foreach (var (number, text) in ReadLines(path))
            {
                var match = field.Match(text);

                if (
                    match.Success
                    && !match.Groups["name"].Value.StartsWith("s_", StringComparison.Ordinal)
                )
                {
                    offenders.Add($"{Rel(path)}:{number}  {match.Groups["name"].Value}");
                }
            }
        }

        offenders.Should().BeEmpty("a private static field is `s_camelCase`");
    }

    [Fact]
    public void PrivateInstanceFields_ShouldBePrefixedWithUnderscore_ForEveryInstanceField()
    {
        // The type token is required so an accessor modifier such as `private set;` is not
        // mistaken for a field, and `=>` is excluded so an expression-bodied property is not one.
        var field = new Regex(
            "^\\s*private\\s+(?!static\\b)(?!const\\b)(?<type>[\\w<>?,\\[\\]\\.]+)"
                + "\\s+(?<name>[A-Za-z_]\\w*)\\s*(=(?![=>])|;)"
        );
        var offenders = new List<string>();

        foreach (var path in SourceFiles())
        {
            foreach (var (number, text) in ReadLines(path))
            {
                var match = field.Match(text);

                if (match.Success && !match.Groups["name"].Value.StartsWith('_'))
                {
                    offenders.Add($"{Rel(path)}:{number}  {match.Groups["name"].Value}");
                }
            }
        }

        offenders.Should().BeEmpty("a private instance field is `_camelCase`");
    }

    [Fact]
    public void TestMethods_ShouldStateMethodScenarioAndExpectation_ForEveryTestMethod()
    {
        var testDirectory = Path.Combine(s_root, "MTM_Receiving_Application.Tests");
        var declaration = new Regex(
            "public\\s+(?:async\\s+)?(?:Task|void)\\s+(?<name>[A-Za-z_]\\w*)\\s*\\("
        );
        var offenders = new List<string>();
        var declaredTestAttribute = new Regex("\\[(?:[A-Za-z]*)(?:Fact|Theory)\\b");

        foreach (
            var path in Directory.EnumerateFiles(testDirectory, "*.cs", SearchOption.AllDirectories)
        )
        {
            if (IsBuildOutput(path))
            {
                continue;
            }

            // A test is a method the runner can see, which means it carries [Fact] or [Theory].
            // A Task-returning helper in the same file is not a test and needs no scenario.
            var isTest = false;

            foreach (var (number, text) in ReadLines(path))
            {
                var trimmed = text.Trim();

                if (trimmed.StartsWith('[') && declaredTestAttribute.IsMatch(trimmed))
                {
                    isTest = true;
                    continue;
                }

                var match = declaration.Match(text);

                if (!match.Success)
                {
                    continue;
                }

                var name = match.Groups["name"].Value;

                // A doubled underscore reads as an empty part, which is how 293 names lost
                // their shape when a rename inserted the qualifier beside an existing one.
                if (
                    isTest
                    && (
                        name.Split('_').Length < 3
                        || name.Contains("__", StringComparison.Ordinal)
                    )
                )
                {
                    offenders.Add($"{Rel(path)}:{number}  {name}");
                }

                isTest = false;
            }
        }

        offenders
            .Should()
            .BeEmpty("a test is `Method_ShouldResult_WhenCondition`, in three underscore parts");
    }

    [Fact]
    public void TaskReturningMethods_ShouldEndWithAsync_ForEveryTaskReturningMethod()
    {
        var declaration = new Regex(
            "public\\s+(?:async\\s+)?Task(?:<[^>]+>)?\\s+(?<name>[A-Za-z_]\\w*)\\s*\\("
        );
        // MediatR's IRequestHandler<T>.Handle is an interface method; renaming it would break the
        // contract, so it is an interface implementation rather than a naming choice.
        var interfaceImplementations = new HashSet<string>(StringComparer.Ordinal) { "Handle" };
        var offenders = new List<string>();

        foreach (var path in SourceFiles())
        {
            var relative = Rel(path);

            if (relative.StartsWith("MTM_Receiving_Application.Tests", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (
                !relative.Contains(@"\Services\", StringComparison.OrdinalIgnoreCase)
                && !relative.Contains(@"\Data\", StringComparison.OrdinalIgnoreCase)
                && !relative.Contains(@"\Helpers\", StringComparison.OrdinalIgnoreCase)
                && !relative.Contains(@"\ViewModels\", StringComparison.OrdinalIgnoreCase)
            )
            {
                continue;
            }

            foreach (var (number, text) in ReadLines(path))
            {
                var match = declaration.Match(text);

                if (!match.Success)
                {
                    continue;
                }

                var name = match.Groups["name"].Value;

                if (interfaceImplementations.Contains(name))
                {
                    continue;
                }

                if (!name.EndsWith("Async", StringComparison.Ordinal))
                {
                    offenders.Add($"{relative}:{number}  {name}");
                }
            }
        }

        offenders.Should().BeEmpty("a method returning Task ends with `Async`");
    }

    [Fact]
    public void ViewModelMethods_ShouldNotBeAsyncVoid_OutsideAnEventHandler()
    {
        var declaration = new Regex("\\basync\\s+void\\s+(?<name>[A-Za-z_]\\w*)\\s*\\(");
        var offenders = new List<string>();

        foreach (var path in SourceFiles())
        {
            var relative = Rel(path);

            if (!relative.Contains(@"\ViewModels\", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            foreach (var (number, text) in ReadLines(path))
            {
                var match = declaration.Match(text);

                // A view model has no event handler: an async void method here is unobservable.
                if (match.Success)
                {
                    offenders.Add($"{relative}:{number}  {match.Groups["name"].Value}");
                }
            }
        }

        offenders.Should().BeEmpty("a view model method returns Task, never async void");
    }

    /// <summary>
    /// Markup in scope, minus the six dictionaries that are the destination rather than a violation.
    /// </summary>
    private static IEnumerable<string> MarkupFiles() =>
        EnumerateFiles("*.xaml").Where(path => !IsBuildOutput(path) && !IsThemeDictionary(path));

    private static bool IsThemeDictionary(string path) =>
        path.EndsWith("TypeRamp.xaml", StringComparison.OrdinalIgnoreCase)
        || path.EndsWith("Spacing.xaml", StringComparison.OrdinalIgnoreCase)
        || path.EndsWith("OverlayScrims.xaml", StringComparison.OrdinalIgnoreCase)
        || path.EndsWith("ChartPalette.xaml", StringComparison.OrdinalIgnoreCase)
        || path.EndsWith("LabelArtworkPalette.xaml", StringComparison.OrdinalIgnoreCase)
        || path.EndsWith("MaterialIcons.xaml", StringComparison.OrdinalIgnoreCase)
        || path.EndsWith("ModuleAccentBrushes.xaml", StringComparison.OrdinalIgnoreCase);

    private static IEnumerable<string> SourceFiles() =>
        EnumerateFiles("*.cs").Where(path => !IsBuildOutput(path));

    private static bool IsBuildOutput(string path) =>
        path.Contains(@"\bin\", StringComparison.OrdinalIgnoreCase)
        || path.Contains(@"\obj\", StringComparison.OrdinalIgnoreCase)
        || path.Contains(@"\obj_verify\", StringComparison.OrdinalIgnoreCase)
        || path.Contains(@"\.git\", StringComparison.OrdinalIgnoreCase)
        || path.Contains(@"\.agent_work\", StringComparison.OrdinalIgnoreCase);

    private static IEnumerable<string> EnumerateFiles(string pattern) =>
        Directory.EnumerateFiles(s_root, pattern, SearchOption.AllDirectories);

    private static string Rel(string path) => Path.GetRelativePath(s_root, path);

    private static IEnumerable<(int Number, string Text)> ReadLines(string path)
    {
        var lines = File.ReadAllLines(path, Encoding.UTF8);

        for (var index = 0; index < lines.Length; index++)
        {
            yield return (index + 1, lines[index]);
        }
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "MainWindow.xaml")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException(
            $"Could not find MainWindow.xaml walking up from {AppContext.BaseDirectory}"
        );
    }
}
