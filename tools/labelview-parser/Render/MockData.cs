using System.Globalization;
using LabelViewParser.LabelView;

namespace LabelViewParser.Render;

/// <summary>
/// Fills every variable with a plausible value so a label can be rendered without a database. Values
/// the label itself recorded are used first; anything else is derived from the variable name.
/// </summary>
internal static class MockData
{
    private static readonly (string Fragment, Func<int, string> Value)[] s_known =
    [
        ("part_description", static _ => "Coil, 18Ga X 18.600 X 60.000"),
        ("part_skid_sequence", static _ => "1"),
        ("part_skid_total", static _ => "2"),
        ("part_inventory_status", static _ => "Receive In"),
        ("package_type_name", static _ => "Boxes"),
        ("packages_per_load", static _ => "27"),
        ("weight_per_package", static _ => "1250.00"),
        ("unit_of_measure", static _ => "LBS"),
        ("employee_number", static _ => "6229"),
        ("operator_employee_number", static _ => "6229"),
        ("scrap", static _ => "Scrap = Steel"),
        ("vendor_name", static _ => "Dalco Metals, Inc."),
        ("vendor_id", static _ => "VID-000085-01"),
        ("po_number", static _ => "073424"),
        ("part_number", static _ => "23-12729-008"),
        ("part_id", static _ => "23-12729-008"),
        ("quantity", static _ => "1250"),
        ("heat", static _ => "A12345"),
        ("location", static _ => "V-C0-04"),
        ("badge", static _ => "6229"),
        ("transaction_date", static _ => "12/8/2026 8:15:00 AM"),
        ("work_date", static _ => "12/8/2026"),
        ("created_at", static _ => "12/8/2026 8:15:00 AM"),
        ("date", static _ => "12/8/2026"),
        ("part_type", static _ => "0"),
        ("dunnage_type_name", static _ => "Plastic Dunnage"),
        ("is_reprint", static _ => "1"),
        ("skid_number", static _ => "1"),
        ("total_skids", static _ => "2"),
        ("description", static _ => "Coil, 18Ga X 18.600 X 60.000"),
    ];

    public static Dictionary<string, string> ForDocument(LabelDocument document)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var index = 0;

        foreach (var variable in document.Variables)
        {
            values[variable.Name] = Pick(variable, index++);
        }

        // Objects can bind a formula that is not attached to a variable field.
        foreach (var formula in document.Formulas)
        {
            if (!string.IsNullOrWhiteSpace(formula.Variable)
                && !values.ContainsKey(formula.Variable))
            {
                values[formula.Variable] = formula.Samples.FirstOrDefault() ?? Synthetic(formula.Variable, index++);
            }
        }

        foreach (var item in document.Objects)
        {
            if (!string.IsNullOrWhiteSpace(item.Variable) && !values.ContainsKey(item.Variable))
            {
                values[item.Variable] = Synthetic(item.Variable, index++);
            }
        }

        // An expression can read a variable the label never declares as a field. Those are supplied
        // at print time by the caller, so they only get a value when one can be inferred; an unknown
        // name stays empty rather than printing placeholder noise on the label.
        foreach (var name in ReferencedNames(document))
        {
            if (!values.ContainsKey(name))
            {
                values[name] = Synthetic(name, index++);
            }
        }

        // Flags decide which layout branch prints. Choosing the flags that fill the design's own
        // objects makes the default preview look like the label the designer built.
        Maximize(document, values);

        return values;
    }

    private static IEnumerable<string> ReferencedNames(LabelDocument document)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var formula in document.Formulas)
        {
            foreach (var reference in formula.References)
            {
                if (seen.Add(reference))
                {
                    yield return reference;
                }
            }
        }

        foreach (var item in document.Objects)
        {
            foreach (var reference in item.FormulaReferences)
            {
                if (seen.Add(reference))
                {
                    yield return reference;
                }
            }
        }
    }

    private static string Pick(LabelVariable variable, int index)
    {
        // A recorded sample is the value LABELVIEW itself had in the designer, so it renders the way
        // the customer expects to see it.
        var sample = variable.Samples.FirstOrDefault(static s => !string.IsNullOrWhiteSpace(s));
        return sample ?? Synthetic(variable.Name, index);
    }

    /// <summary>
    /// Many fields only print when a flag is set (the quantity caption needs RequiresLotMark = "1").
    /// The flags are chosen so the default preview keeps printing the controls the designer left
    /// text in, and leaves quiet the ones the design does not show.
    /// </summary>
    public static void Maximize(LabelDocument document, Dictionary<string, string> values)
    {
        var byVariable = PrintVariants.BranchHints(document)
            .GroupBy(static h => h.Variable, StringComparer.OrdinalIgnoreCase)
            .Take(24)
            .ToList();

        foreach (var group in byVariable)
        {
            var candidates = group.Select(static h => h.Value)
                .Append(string.Empty)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var original = values.GetValueOrDefault(group.Key, string.Empty);
            var best = original;
            var bestScore = Score(document, values);

            foreach (var candidate in candidates)
            {
                values[group.Key] = candidate;
                var score = Score(document, values);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            values[group.Key] = best;
        }
    }

    /// <summary>
    /// The design-time sample of a control is what the designer's own preview shows, so it says which
    /// controls print and which stay blank. A branch that keeps the printed ones printed and the blank
    /// ones blank scores higher, which makes the default render look like the artwork.
    /// </summary>
    private static int Score(LabelDocument document, Dictionary<string, string> values)
    {
        var context = new EvaluationContext(values, document.Formulas);
        var total = 0;

        foreach (var item in document.Objects)
        {
            if (item.Kind is not ("text" or "barcode"))
            {
                continue;
            }

            var prints = context.ResolveObject(item).Length > 0;
            var printedInDesign = !string.IsNullOrWhiteSpace(item.Content);
            total += prints == printedInDesign ? 2 : -8;
        }

        return total;
    }

    public static string Synthetic(string name, int index)    {
        var lower = name.ToLowerInvariant();
        foreach (var (fragment, factory) in s_known)
        {
            if (lower.Contains(fragment, StringComparison.Ordinal))
            {
                return factory(index);
            }
        }

        if (lower.StartsWith("udc_name_", StringComparison.Ordinal))
        {
            return "Quantity Type";
        }

        if (lower.StartsWith("udc_value_", StringComparison.Ordinal))
        {
            return "Gallons";
        }

        if (lower.StartsWith("udc_string_", StringComparison.Ordinal))
        {
            return "Quantity Type: Gallons";
        }

        if (lower.Contains("amount", StringComparison.Ordinal) || lower.Contains("count", StringComparison.Ordinal))
        {
            return "12";
        }

        // Unknown inputs stay empty: a made-up value would take a branch the operator never chose
        // and print placeholder text on the label.
        return string.Empty;
    }
}
