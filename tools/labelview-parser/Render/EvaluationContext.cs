using LabelViewParser.LabelView;

namespace LabelViewParser.Render;

/// <summary>
/// Holds the mock values a preview is rendered with: one value per variable plus every formula
/// expression, so an object can ask for either a variable or a formula by name.
/// </summary>
internal sealed class EvaluationContext
{
    private readonly Dictionary<string, string> _values = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _formulas = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _resolved = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _inProgress = new(StringComparer.OrdinalIgnoreCase);

    public EvaluationContext(IReadOnlyDictionary<string, string> values, IEnumerable<LabelFormula> formulas)
    {
        foreach (var (key, value) in values)
        {
            _values[key] = value;
        }

        foreach (var formula in formulas)
        {
            if (!string.IsNullOrWhiteSpace(formula.Expression))
            {
                _formulas[formula.Name] = formula.Expression;
            }
        }
    }

    public IReadOnlyDictionary<string, string> Values => _values;

    public string Resolve(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return string.Empty;
        }

        var key = name.Trim();
        if (_resolved.TryGetValue(key, out var cached))
        {
            return cached;
        }

        // A formula instance is the value at print time, so its expression wins over any mock input
        // of the same name; the mock only stands in when the formula has no expression.
        if (_formulas.TryGetValue(key, out var expression) && _inProgress.Add(key))
        {
            try
            {
                var value = ExpressionEvaluator.Evaluate(expression, this);
                _resolved[key] = value;
                return value;
            }
            finally
            {
                _inProgress.Remove(key);
            }
        }

        return _values.TryGetValue(key, out var direct) ? direct : string.Empty;
    }

    /// <summary>The text an object prints: its own expression, else its variable, else the sample.</summary>
    public string ResolveObject(LabelObject item)
    {
        if (!string.IsNullOrWhiteSpace(item.FormulaExpression))
        {
            return ExpressionEvaluator.Evaluate(item.FormulaExpression, this);
        }

        if (!string.IsNullOrWhiteSpace(item.Variable))
        {
            var value = Resolve(item.Variable);
            if (value.Length > 0)
            {
                return value;
            }
        }

        return item.Content ?? string.Empty;
    }
}
