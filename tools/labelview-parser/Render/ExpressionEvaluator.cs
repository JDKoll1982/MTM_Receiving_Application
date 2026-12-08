using System.Globalization;

namespace LabelViewParser.Render;

/// <summary>
/// Evaluates LABELVIEW's print-time formula language against a set of mock values so a label can be
/// rendered without LABELVIEW. Anything unrecognised degrades to text rather than throwing: these
/// expressions are user-authored, so a preview must always come out.
/// </summary>
internal static class ExpressionEvaluator
{
    public static string Evaluate(string? expression, EvaluationContext context)
    {
        if (string.IsNullOrWhiteSpace(expression))
        {
            return string.Empty;
        }

        try
        {
            var parser = new Parser(expression, context);
            var value = parser.ParseExpression();
            parser.ExpectEnd();
            return value.Text;
        }
        catch (FormatException)
        {
            return expression.Trim().Trim('"');
        }
    }

    private readonly record struct Value(string Text, double? Number)
    {
        public static Value FromText(string text) => new(text, double.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out var number) ? number : null);

        public static Value FromNumber(double number) => new(number.ToString(CultureInfo.InvariantCulture), number);

        public bool IsTrue()
        {
            if (Number is { } number)
            {
                return Math.Abs(number) > double.Epsilon;
            }

            var trimmed = Text.Trim();
            return trimmed.Length > 0
                   && !trimmed.Equals("0", StringComparison.Ordinal)
                   && !trimmed.Equals("false", StringComparison.OrdinalIgnoreCase);
        }
    }

    private sealed class Parser(string source, EvaluationContext context)
    {
        private int _position;

        public Value ParseExpression() => ParseComparison();

        public void ExpectEnd()
        {
            SkipWhitespace();
            if (_position < source.Length)
            {
                throw new FormatException($"{source[_position..]}");
            }
        }

        private Value ParseComparison()
        {
            var left = ParseConcat();
            SkipWhitespace();

            var op = MatchAny("<>", "<=", ">=", "=", "<", ">");
            if (op is null)
            {
                return left;
            }

            var right = ParseConcat();
            var result = op switch
            {
                "=" => Equal(left, right),
                "<>" => !Equal(left, right),
                "<" => Compare(left, right) < 0,
                ">" => Compare(left, right) > 0,
                "<=" => Compare(left, right) <= 0,
                _ => Compare(left, right) >= 0,
            };

            return Value.FromNumber(result ? 1 : 0);
        }

        private Value ParseConcat()
        {
            var left = ParseAdditive();
            while (true)
            {
                SkipWhitespace();
                if (!Match("&"))
                {
                    return left;
                }

                var right = ParseAdditive();
                left = Value.FromText(left.Text + right.Text);
            }
        }

        private Value ParseAdditive()
        {
            var left = ParseUnary();
            while (true)
            {
                SkipWhitespace();
                var op = MatchAny("+", "-");
                if (op is null)
                {
                    return left;
                }

                var right = ParseUnary();
                var a = ToNumber(left);
                var b = ToNumber(right);
                left = Value.FromNumber(op == "+" ? a + b : a - b);
            }
        }

        private Value ParseUnary()
        {
            SkipWhitespace();
            if (Match("-"))
            {
                return Value.FromNumber(-ToNumber(ParseUnary()));
            }

            return ParsePrimary();
        }

        private Value ParsePrimary()
        {
            SkipWhitespace();
            if (_position >= source.Length)
            {
                throw new FormatException("unexpected end");
            }

            var current = source[_position];

            if (current == '(')
            {
                _position++;
                var inner = ParseExpression();
                SkipWhitespace();
                if (!Match(")"))
                {
                    throw new FormatException("missing )");
                }

                return inner;
            }

            if (current == '"')
            {
                return Value.FromText(ReadQuoted());
            }

            if (current == '{')
            {
                var end = source.IndexOf('}', _position);
                if (end < 0)
                {
                    throw new FormatException("missing }");
                }

                var name = source[(_position + 1)..end].Trim();
                _position = end + 1;
                return Value.FromText(context.Resolve(name));
            }

            if (char.IsDigit(current) || current == '.')
            {
                var start = _position;
                while (_position < source.Length && (char.IsDigit(source[_position]) || source[_position] == '.'))
                {
                    _position++;
                }

                return Value.FromText(source[start.._position]);
            }

            if (char.IsLetter(current) || current == '_')
            {
                var start = _position;
                while (_position < source.Length && (char.IsLetterOrDigit(source[_position]) || source[_position] == '_'))
                {
                    _position++;
                }

                var name = source[start.._position];
                SkipWhitespace();

                if (_position < source.Length && source[_position] == '(')
                {
                    _position++;
                    var arguments = ReadArguments();
                    return Call(name, arguments);
                }

                return Value.FromText(context.Resolve(name));
            }

            throw new FormatException($"unexpected '{current}'");
        }

        private List<Value> ReadArguments()
        {
            var arguments = new List<Value>();
            SkipWhitespace();
            if (Match(")"))
            {
                return arguments;
            }

            while (true)
            {
                arguments.Add(ParseExpression());
                SkipWhitespace();
                if (Match(")"))
                {
                    return arguments;
                }

                if (!Match(","))
                {
                    throw new FormatException("missing ,");
                }
            }
        }

        private static Value Call(string name, List<Value> arguments)
        {
            switch (name.ToLowerInvariant())
            {
                case "if" when arguments.Count >= 2:
                    return arguments[0].IsTrue()
                        ? arguments[1]
                        : arguments.Count > 2 ? arguments[2] : Value.FromText(string.Empty);

                case "and":
                    return Value.FromNumber(arguments.All(static a => a.IsTrue()) ? 1 : 0);

                case "or":
                    return Value.FromNumber(arguments.Any(static a => a.IsTrue()) ? 1 : 0);

                case "not" when arguments.Count >= 1:
                    return Value.FromNumber(arguments[0].IsTrue() ? 0 : 1);

                case "find":
                case "search" when arguments.Count >= 2:
                    return Value.FromNumber(Find(arguments));

                case "value":
                case "num" when arguments.Count >= 1:
                    return Value.FromNumber(ToNumber(arguments[0]));

                case "ceil" when arguments.Count >= 1:
                    return Value.FromNumber(Math.Ceiling(ToNumber(arguments[0])));

                case "floor" when arguments.Count >= 1:
                    return Value.FromNumber(Math.Floor(ToNumber(arguments[0])));

                case "round" when arguments.Count >= 1:
                    return Value.FromNumber(Math.Round(ToNumber(arguments[0]), MidpointRounding.AwayFromZero));

                case "abs" when arguments.Count >= 1:
                    return Value.FromNumber(Math.Abs(ToNumber(arguments[0])));

                case "len" when arguments.Count >= 1:
                    return Value.FromNumber(arguments[0].Text.Length);

                case "upper" when arguments.Count >= 1:
                    return Value.FromText(arguments[0].Text.ToUpperInvariant());

                case "lower" when arguments.Count >= 1:
                    return Value.FromText(arguments[0].Text.ToLowerInvariant());

                case "trim" when arguments.Count >= 1:
                    return Value.FromText(arguments[0].Text.Trim());

                case "left" when arguments.Count >= 2:
                    return Value.FromText(Left(arguments[0].Text, (int)ToNumber(arguments[1])));

                case "right" when arguments.Count >= 2:
                    return Value.FromText(Right(arguments[0].Text, (int)ToNumber(arguments[1])));

                case "mid" when arguments.Count >= 3:
                    return Value.FromText(Mid(arguments[0].Text, (int)ToNumber(arguments[1]), (int)ToNumber(arguments[2])));

                default:
                    return Value.FromText(arguments.Count == 0 ? string.Empty : arguments[0].Text);
            }
        }

        private static double Find(List<Value> arguments)
        {
            var haystack = arguments[0].Text;
            var needle = arguments[1].Text;
            var start = arguments.Count > 2 ? (int)ToNumber(arguments[2]) : 1;
            if (needle.Length == 0 || start < 1)
            {
                return 0;
            }

            var index = haystack.IndexOf(needle, Math.Min(start - 1, haystack.Length), StringComparison.OrdinalIgnoreCase);
            return index < 0 ? 0 : index + 1;
        }

        private static string Left(string text, int count)
            => count <= 0 ? string.Empty : text[..Math.Min(count, text.Length)];

        private static string Right(string text, int count)
            => count <= 0 ? string.Empty : text[Math.Max(0, text.Length - count)..];

        private static string Mid(string text, int start, int count)
        {
            if (start < 1 || count <= 0 || start > text.Length)
            {
                return string.Empty;
            }

            return text.Substring(start - 1, Math.Min(count, text.Length - start + 1));
        }

        private static bool Equal(Value left, Value right)
        {
            if (left.Number is { } a && right.Number is { } b)
            {
                return Math.Abs(a - b) < 1e-9;
            }

            return string.Equals(left.Text.Trim(), right.Text.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        private static int Compare(Value left, Value right)
        {
            if (left.Number is { } a && right.Number is { } b)
            {
                return a.CompareTo(b);
            }

            return string.CompareOrdinal(left.Text, right.Text);
        }

        private static double ToNumber(Value value)
            => value.Number ?? (double.TryParse(value.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0);

        private string ReadQuoted()
        {
            _position++;
            var builder = new System.Text.StringBuilder();
            while (_position < source.Length)
            {
                var current = source[_position];
                if (current == '"')
                {
                    if (_position + 1 < source.Length && source[_position + 1] == '"')
                    {
                        builder.Append('"');
                        _position += 2;
                        continue;
                    }

                    _position++;
                    return builder.ToString();
                }

                builder.Append(current);
                _position++;
            }

            throw new FormatException("unterminated string");
        }

        private bool Match(string token)
        {
            SkipWhitespace();
            if (_position + token.Length > source.Length
                || !source.AsSpan(_position, token.Length).SequenceEqual(token))
            {
                return false;
            }

            _position += token.Length;
            return true;
        }

        private string? MatchAny(params string[] tokens)
        {
            foreach (var token in tokens)
            {
                if (Match(token))
                {
                    return token;
                }
            }

            return null;
        }

        private void SkipWhitespace()
        {
            while (_position < source.Length && char.IsWhiteSpace(source[_position]))
            {
                _position++;
            }
        }
    }
}
