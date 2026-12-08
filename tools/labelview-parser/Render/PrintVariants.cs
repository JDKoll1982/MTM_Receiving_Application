using System.Text.RegularExpressions;
using LabelViewParser.LabelView;

namespace LabelViewParser.Render;

/// <summary>One print scenario: the label rendered with a specific set of mock values.</summary>
internal sealed record PrintVariant(string Name, string Description, IReadOnlyDictionary<string, string> Overrides);

/// <summary>
/// LABELVIEW labels branch on their input, so one preview only shows one path through the label.
/// The arguments a label can be printed with are recovered from the comparisons its expressions
/// make: every <c>{variable} = "literal"</c> and <c>find({variable}, "literal", …)</c> is a value the
/// operator is expected to meet at print time, and each becomes a variant.
/// </summary>
internal static partial class PrintVariants
{
    private const int MaxVariants = 8;

    [GeneratedRegex(@"\{([A-Za-z0-9_#]+)\}\s*(?:=|<>)\s*""([^""]*)""", RegexOptions.CultureInvariant)]
    private static partial Regex ComparisonPattern();

    [GeneratedRegex(@"(?:find|search)\s*\(\s*\{([A-Za-z0-9_#]+)\}\s*,\s*""([^""]*)""", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex LookupPattern();

    public static IReadOnlyList<(string Variable, string Value)> BranchHints(LabelDocument document)
    {
        var hints = new List<(string, string)>();
        var seen = new HashSet<(string, string)>();

        foreach (var expression in CollectExpressions(document))
        {
            foreach (var match in ComparisonPattern().Matches(expression).Cast<Match>()
                         .Concat(LookupPattern().Matches(expression).Cast<Match>()))
            {
                var key = (match.Groups[1].Value, match.Groups[2].Value);
                if (key.Item2.Length > 0 && seen.Add(key))
                {
                    hints.Add(key);
                }
            }
        }

        return hints;
    }

    public static IReadOnlyList<PrintVariant> Discover(LabelDocument document, IReadOnlyDictionary<string, string> baseline)
    {
        var expressions = CollectExpressions(document);
        var hints = new Dictionary<(string Variable, string Value), int>();

        foreach (var expression in expressions)
        {
            foreach (var match in ComparisonPattern().Matches(expression).Cast<Match>()
                         .Concat(LookupPattern().Matches(expression).Cast<Match>()))
            {
                var key = (match.Groups[1].Value, match.Groups[2].Value);
                if (key.Item2.Length == 0)
                {
                    continue;
                }

                hints[key] = hints.GetValueOrDefault(key) + 1;
            }
        }

        var variants = new List<PrintVariant>
        {
            new("Default", "Every variable at its design-time sample or a synthetic value.", new Dictionary<string, string>()),
        };

        // One variant per distinct value the label tests for, most-tested first, and only one per
        // variable so the previews stay readable.
        var usedVariables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var ((variable, value), hits) in hints
                     .OrderByDescending(static h => h.Value)
                     .ThenBy(static h => h.Key.Variable, StringComparer.OrdinalIgnoreCase)
                     .ThenBy(static h => h.Key.Value, StringComparer.Ordinal))
        {
            if (variants.Count >= MaxVariants || !usedVariables.Add(variable))
            {
                continue;
            }

            if (string.Equals(baseline.GetValueOrDefault(variable), value, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            variants.Add(new PrintVariant(
                $"{variable} = \"{value}\"",
                $"The label is printed when {variable} equals \"{value}\" ({hits} expression(s) test for it).",
                new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { [variable] = value }));
        }

        var tested = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var ((variable, value), _) in hints
                     .OrderByDescending(static h => h.Value)
                     .ThenBy(static h => h.Key.Variable, StringComparer.OrdinalIgnoreCase))
        {
            if (variants.Count >= MaxVariants)
            {
                break;
            }

            if (tested.ContainsKey(variable))
            {
                continue;
            }

            tested[variable] = value;
        }

        if (tested.Count > 0 && variants.Count < MaxVariants)
        {
            variants.Add(new PrintVariant(
                "Contrast",
                "Every branching variable set to a value none of the expressions test for.",
                tested.ToDictionary(static t => t.Key, static _ => "ZZZ-OTHER", StringComparer.OrdinalIgnoreCase)));
        }

        return variants;
    }

    private static List<string> CollectExpressions(LabelDocument document)
    {
        var expressions = new List<string>();

        foreach (var formula in document.Formulas)
        {
            if (!string.IsNullOrWhiteSpace(formula.Expression))
            {
                expressions.Add(formula.Expression);
            }
        }

        foreach (var item in document.Objects)
        {
            if (!string.IsNullOrWhiteSpace(item.FormulaExpression))
            {
                expressions.Add(item.FormulaExpression);
            }
        }

        return expressions;
    }

    public static string Slug(string variantName)
    {
        var builder = new System.Text.StringBuilder(variantName.Length);
        foreach (var character in variantName)
        {
            if (char.IsLetterOrDigit(character))
            {
                builder.Append(char.ToLowerInvariant(character));
            }
            else if (builder.Length > 0 && builder[^1] != '-')
            {
                builder.Append('-');
            }
        }

        var slug = builder.ToString().Trim('-');
        return slug.Length == 0 ? "variant" : slug;
    }
}
