using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using System.Xml.Linq;
using LabelViewParser.Cfb;
using LabelViewParser.Preview;
using LabelViewParser.Teklynx;

namespace LabelViewParser.LabelView;

/// <summary>Reads a TEKLYNX LABELVIEW 2022 <c>.lbl</c> file into a renderer-neutral document.</summary>
public sealed class LabelViewReader
{
    // Property indexes inside a CDocObjectProperty record.
    private const uint PropRotation = 0x05;
    private const uint PropAlignment = 0x0A;
    private const uint PropWidth = 0x0D;
    private const uint PropHeight = 0x0E;
    private const uint PropAnchorX = 0x0F;
    private const uint PropAnchorY = 0x10;

    private readonly CompoundFile _file;

    private LabelViewReader(CompoundFile file) => _file = file;

    public static LabelDocument Read(string path)
    {
        using var stream = File.OpenRead(path);
        return Read(stream, path);
    }

    public static LabelDocument Read(Stream stream, string sourcePath)
    {
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return Read(buffer.ToArray(), sourcePath);
    }

    public static LabelDocument Read(byte[] bytes, string sourcePath)
    {
        var reader = new LabelViewReader(CompoundFile.FromBytes(bytes));
        return reader.Build(sourcePath, bytes);
    }

    public static ThumbnailPreview? ReadPreview(byte[] bytes)
    {
        var file = CompoundFile.FromBytes(bytes);
        return file.Exists("SummaryInformation")
            ? ThumbnailPreview.TryExtract(file.ReadStream("SummaryInformation"))
            : null;
    }

    private LabelDocument Build(string sourcePath, byte[] fileBytes)
    {
        var summary = _file.Exists("SummaryInformation") ? _file.ReadStream("SummaryInformation") : [];
        var version = FindUtf16String(summary, "LABELVIEW");
        var size = ReadLabelSize();
        var printer = ReadPrinter();
        var dataSources = ReadDataSources();
        var (variables, knownNames, formulaMap, allFormulas) = ReadVariables();
        var form = ReadForm();
        var objects = ReadObjects(size, knownNames, formulaMap, variables);

        _ = fileBytes;
        return new LabelDocument(
            sourcePath,
            version,
            size,
            printer,
            dataSources,
            variables,
            allFormulas,
            form,
            objects,
            ReadFontFamily());
    }

    private LabelSize ReadLabelSize()
    {
        var format = _file.Exists("Format") ? _file.ReadStream("Format") : [];

        // Every LABELVIEW 2022 label closes the Format stream with the printable size, as two
        // 32-bit values in hundredths of a millimetre.
        if (format.Length >= 8)
        {
            var width = BinaryPrimitives.ReadUInt32LittleEndian(format.AsSpan(format.Length - 8));
            var height = BinaryPrimitives.ReadUInt32LittleEndian(format.AsSpan(format.Length - 4));
            if (width is >= 500 and <= 200_000 && height is >= 500 and <= 200_000)
            {
                return new LabelSize((int)width, (int)height);
            }
        }

        for (var i = 0; i + 20 <= format.Length; i += 4)
        {
            var width = BinaryPrimitives.ReadUInt32LittleEndian(format.AsSpan(i));
            var height = BinaryPrimitives.ReadUInt32LittleEndian(format.AsSpan(i + 4));
            var gap = BinaryPrimitives.ReadUInt32LittleEndian(format.AsSpan(i + 8));
            var widthAgain = BinaryPrimitives.ReadUInt32LittleEndian(format.AsSpan(i + 12));
            var heightAgain = BinaryPrimitives.ReadUInt32LittleEndian(format.AsSpan(i + 16));

            if (gap == 0
                && width is >= 500 and <= 200_000
                && height is >= 500 and <= 200_000
                && ((width == widthAgain && height == heightAgain)
                    || (width == heightAgain && height == widthAgain)))
            {
                return new LabelSize((int)width, (int)height);
            }
        }

        throw new InvalidDataException("Could not read the label size from the Format stream.");
    }

    private LabelPrinter? ReadPrinter()
    {
        if (!_file.Exists("Printer"))
        {
            return null;
        }

        var strings = TeklynxArchive.ReadStrings(_file.ReadStream("Printer"), 0, int.MaxValue)
            .Select(s => s.Value)
            .Where(static s => !string.IsNullOrWhiteSpace(s))
            .ToList();

        if (strings.Count == 0)
        {
            return null;
        }

        var name = strings[0];
        var driver = strings.FirstOrDefault(s => s.Contains("Zebra", StringComparison.OrdinalIgnoreCase)
                                                 && !s.StartsWith(@"\\", StringComparison.Ordinal));
        var address = strings.FirstOrDefault(static s => s.Count(static c => c == '.') == 3);
        return new LabelPrinter(name, driver, address);
    }

    private List<LabelDataSource> ReadDataSources()
    {
        var results = new List<LabelDataSource>();
        var strings = new List<string>();

        foreach (var streamName in new[] { "Contents", "Database" })
        {
            if (!_file.Exists(streamName))
            {
                continue;
            }

            strings.AddRange(
                TeklynxArchive.ReadStrings(_file.ReadStream(streamName), 0, int.MaxValue)
                    .Select(s => s.Value)
                    .Where(static s => !string.IsNullOrWhiteSpace(s)));
        }

        for (var i = 0; i < strings.Count; i++)
        {
            var value = strings[i];
            if (!value.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var connection = strings.Take(i).LastOrDefault(static s =>
                s.Contains("DSN=", StringComparison.OrdinalIgnoreCase)
                || s.Contains("ODBC", StringComparison.OrdinalIgnoreCase)) ?? string.Empty;

            var name = strings.Take(i).LastOrDefault(static s =>
                !s.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase)
                && !s.Contains('=')
                && !s.Contains("ODBC", StringComparison.OrdinalIgnoreCase)) ?? string.Empty;

            if (results.Any(r => r.Query == value && r.Name == name))
            {
                continue;
            }

            results.Add(new LabelDataSource(name, connection, value));
        }

        return results;
    }

    private (List<LabelVariable> Variables, HashSet<string> KnownNames, Dictionary<string, LabelFormula> FormulaMap, List<LabelFormula> AllFormulas) ReadVariables()
    {
        var variables = new List<LabelVariable>();
        var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var formulaMap = new Dictionary<string, LabelFormula>(StringComparer.OrdinalIgnoreCase);
        var allFormulas = new List<LabelFormula>();

        if (!_file.Exists("Variables"))
        {
            return (variables, known, formulaMap, allFormulas);
        }

        var data = _file.ReadStream("Variables");
        var chunks = BuildChunks(data, known);
        var variableSamples = chunks
            .SelectMany(static c => c.Fields)
            .GroupBy(static f => f.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                static g => g.Key,
                static g => g.SelectMany(static f => f.Samples).Distinct(StringComparer.Ordinal).ToList(),
                StringComparer.OrdinalIgnoreCase);

        AssignExpressions(chunks, variableSamples);

        var records = new Dictionary<FormulaBuilder, LabelFormula>();

        foreach (var chunk in chunks)
        {
            foreach (var formula in chunk.Formulas)
            {
                var record = new LabelFormula(
                    formula.Name,
                    formula.Expression,
                    formula.Samples,
                    ExtractReferences(formula.Expression),
                    formula.OwnerField);
                records[formula] = record;
                allFormulas.Add(record);
                formulaMap[record.Name] = record;
            }
        }

        foreach (var chunk in chunks)
        {
            foreach (var field in chunk.Fields)
            {
                if (string.IsNullOrWhiteSpace(field.Name))
                {
                    continue;
                }

                known.Add(field.Name);
                var own = field.Formulas
                    .Where(records.ContainsKey)
                    .Select(f => records[f])
                    .ToList();

                variables.Add(new LabelVariable(
                    field.Name,
                    own.FirstOrDefault()?.Name,
                    field.Samples,
                    own));
            }
        }

        return (variables, known, formulaMap, allFormulas);
    }

    /// <summary>
    /// Pairs expressions with formulas. LABELVIEW stores no owner id, so the pair is chosen by the
    /// text the expression produces: its literals and the sample values of the variables it reads
    /// must appear in the formula's own design-time samples. Ties fall back to position, using the
    /// nearest unassigned formula written before the expression.
    /// </summary>
    private static void AssignExpressions(List<ChunkInfo> chunks, Dictionary<string, List<string>> variableSamples)
    {
        var candidates = new List<(FormulaBuilder Formula, ExpressionEntry Expression, int Score, int Content, int Distance)>();

        foreach (var chunk in chunks)
        {
            foreach (var expression in chunk.Expressions)
            {
                foreach (var target in chunks)
                {
                    var distance = Math.Abs(expression.ChunkIndex - target.Index);

                    foreach (var formula in target.Formulas)
                    {
                        var (score, content) = Score(formula, expression.Text, variableSamples);

                        // A distant formula is only a plausible owner when the expression's own text
                        // or the variables it reads produced something the formula actually shows.
                        if (distance > 1 && content == 0)
                        {
                            continue;
                        }

                        if (score > 0)
                        {
                            expression.HasCandidate = true;
                            candidates.Add((formula, expression, score, content, distance));
                        }
                    }
                }
            }
        }

        foreach (var (formula, expression, _, _, _) in candidates
                     .OrderByDescending(static c => c.Score)
                     .ThenByDescending(static c => c.Content)
                     .ThenBy(static c => c.Distance))
        {
            if (formula.Expression is not null || expression.Owner is not null)
            {
                continue;
            }

            formula.Expression = expression.Text;
            expression.Owner = formula;
        }
        // Only expressions that matched no formula at all fall back to position; guessing a
        // neighbour for an expression that already had real evidence would overwrite the evidence.
        var orphaned = chunks
            .SelectMany(static c => c.Expressions)
            .Where(static e => e.Owner is null && !e.HasCandidate)
            .ToList();

        foreach (var expression in orphaned)
        {
            var chunk = chunks[expression.ChunkIndex];
            var owner =
                chunk.Formulas.LastOrDefault(f => f.Expression is null && f.Offset < expression.Offset)
                ?? (chunk.Index > 0
                    ? chunks[chunk.Index - 1].Formulas.LastOrDefault(static f => f.Expression is null)
                    : null)
                ?? chunk.Formulas.FirstOrDefault(f => f.Expression is null && f.Offset > expression.Offset);

            if (owner is null)
            {
                continue;
            }

            owner.Expression = expression.Text;
            expression.Owner = owner;
        }
    }

    private static (int Score, int Content) Score(
        FormulaBuilder formula,
        string expression,
        Dictionary<string, List<string>> variableSamples)
    {
        var references = ExtractReferences(expression);
        if (references.Contains(formula.Name, StringComparer.OrdinalIgnoreCase))
        {
            return (0, 0);
        }

        // Every sample of a formula starts with the same fixed text ("PO Number: ") when the
        // formula adds a caption. An expression that lacks that caption cannot be its owner, even
        // if it reads the same variables. Skip the check when the shared prefix is itself a
        // variable value, which is data rather than a caption.
        var literals = ExtractLiterals(expression);
        var lastLiteral = literals.Count > 0 ? literals[^1] : string.Empty;
        var prefix = CommonPrefix(formula.Samples);
        if (prefix.Length >= 3 && !IsDataPrefix(prefix, references, variableSamples))
        {
            var covered = literals.Any(l => l.Length >= 2 && prefix.StartsWith(l, StringComparison.Ordinal))
                || (lastLiteral.Length >= 2 && prefix.EndsWith(lastLiteral, StringComparison.Ordinal));

            if (!covered)
            {
                return (0, 0);
            }
        }

        var content = 0;
        var nameless = formula.Samples.Count == 0;

        // With no design-time samples the only evidence left is that the formula's name and what it
        // reads are about the same thing; when samples exist they outrank the name coincidence
        // (PONumber is not the owner of a value-only expression just because it reads po_number).
        if (nameless && references.Any(r => Normalize(r) == Normalize(formula.Name)))
        {
            content += 20;
        }

        foreach (var literal in literals)
        {
            if (nameless
                && literal.Length >= 3
                && Normalize(formula.Name).Contains(Normalize(literal), StringComparison.Ordinal))
            {
                content += 15;
            }

            if (literal.Length >= 2
                && formula.Samples.Any(s => s.StartsWith(literal, StringComparison.Ordinal)))
            {
                content += 8;
            }

            if (literal.Length >= 2
                && formula.Samples.Any(s => s.Contains(literal, StringComparison.Ordinal)))
            {
                content += literal.Length;
            }
        }

        foreach (var reference in references)
        {
            if (!variableSamples.TryGetValue(reference, out var samples))
            {
                continue;
            }

            var best = 0;
            foreach (var sample in samples.Where(static s => s.Length >= 2))
            {
                if (formula.Samples.Any(s => s.Contains(sample, StringComparison.Ordinal)))
                {
                    best = Math.Max(best, sample.Length);
                }
            }

            // Count each variable once: a variable with many sample values would otherwise
            // outweigh the formula that actually formats this expression's literals.
            content += best;
        }

        return (content + SuffixBonus(formula.Name, references), content);
    }

    private static string CommonPrefix(List<string> samples)
    {
        if (samples.Count == 0)
        {
            return string.Empty;
        }

        var prefix = samples[0];
        foreach (var sample in samples.Skip(1))
        {
            var length = 0;
            while (length < prefix.Length
                   && length < sample.Length
                   && prefix[length] == sample[length])
            {
                length++;
            }

            prefix = prefix[..length];
            if (prefix.Length == 0)
            {
                break;
            }
        }

        return prefix;
    }

    private static bool IsDataPrefix(
        string prefix,
        List<string> references,
        Dictionary<string, List<string>> variableSamples)
        => references.Any(r =>
            variableSamples.TryGetValue(r, out var samples)
            && samples.Any(s => s.Length >= 3 && prefix.Contains(s, StringComparison.Ordinal)));

    /// <summary>Letters and digits only, so "Narrow-Quantity" and "NarrowQuantity" compare equal.</summary>
    private static string StripName(string value)
    {
        var builder = new System.Text.StringBuilder(value.Length);
        foreach (var character in value)
        {
            if (char.IsLetterOrDigit(character))
            {
                builder.Append(character);
            }
        }

        return builder.ToString();
    }

    private static string Normalize(string value)    {
        var builder = new System.Text.StringBuilder(value.Length);
        foreach (var character in value)
        {
            if (char.IsLetterOrDigit(character))
            {
                builder.Append(char.ToUpperInvariant(character));
            }
        }

        return builder.ToString();
    }

    /// <summary>
    /// Related formulas are numbered together (udc_string_1 reads udc_name_1 and udc_value_1), so a
    /// shared numeric suffix is a strong signal for the owner of an expression.
    /// </summary>
    private static int SuffixBonus(string candidate, List<string> references)
    {
        var suffix = TrailingDigits(candidate);
        if (suffix.Length == 0)
        {
            return 0;
        }

        foreach (var reference in references)
        {
            if (string.Equals(TrailingDigits(reference), suffix, StringComparison.Ordinal))
            {
                return 10;
            }
        }

        return 0;
    }

    private static string TrailingDigits(string value)
    {
        var index = value.Length;
        while (index > 0 && char.IsDigit(value[index - 1]))
        {
            index--;
        }

        return value[index..];
    }

    private static List<string> ExtractLiterals(string expression)
    {
        var literals = new List<string>();
        var cursor = 0;

        while (cursor < expression.Length)
        {
            var start = expression.IndexOf('"', cursor);
            if (start < 0)
            {
                break;
            }

            var end = expression.IndexOf('"', start + 1);
            if (end < 0)
            {
                break;
            }

            var literal = expression[(start + 1)..end];
            if (literal.Length > 0)
            {
                literals.Add(literal);
            }

            cursor = end + 1;
        }

        return literals;
    }

    private static List<string> ExtractReferences(string? expression)
    {
        var references = new List<string>();
        if (string.IsNullOrEmpty(expression))
        {
            return references;
        }

        foreach (System.Text.RegularExpressions.Match match in
                 System.Text.RegularExpressions.Regex.Matches(expression, "\\{([^}]+)\\}"))
        {
            var name = match.Groups[1].Value.Trim();
            if (name.Length > 0
                && !references.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                references.Add(name);
            }
        }

        return references;
    }

    private static List<ChunkInfo> BuildChunks(ReadOnlySpan<byte> data, HashSet<string> known)
    {
        var starts = new List<int> { 0 };
        var cursor = 0;
        var recordMarker = new byte[] { 0x01, 0x80, 0x00, 0x00, 0x00, 0x00 };

        while (cursor < data.Length)
        {
            var found = TeklynxArchive.IndexOf(data, recordMarker, cursor);
            if (found < 0)
            {
                break;
            }

            starts.Add(found);
            cursor = found + recordMarker.Length;
        }

        starts.Add(data.Length);

        var chunks = new List<ChunkInfo>();
        for (var i = 0; i < starts.Count - 1; i++)
        {
            var chunk = ParseChunk(data, starts[i], starts[i + 1], i, known);
            chunks.Add(chunk);
        }

        return chunks;
    }

    private static ChunkInfo ParseChunk(
        ReadOnlySpan<byte> data,
        int start,
        int end,
        int index,
        HashSet<string> known)
    {
        var chunk = new ChunkInfo { Index = index };
        FieldGroup? field = null;
        List<string>? target = null;

        foreach (var entry in ReadStringEntries(data, start, end))
        {
            if (IsFormulaEntry(data, entry.End))
            {
                var formula = new FormulaBuilder(entry.Value, field?.Name, entry.Offset);
                chunk.Formulas.Add(formula);
                field?.Formulas.Add(formula);
                target = formula.Samples;
                continue;
            }

            if (IsExpression(entry.Value))
            {
                chunk.Expressions.Add(new ExpressionEntry(entry.Value, index, entry.Offset));
                target = null;
                continue;
            }

            if (IsFieldEntry(data, entry.End) && IsIdentifier(entry.Value))
            {
                field = new FieldGroup(entry.Value);
                chunk.Fields.Add(field);
                target = field.Samples;
                continue;
            }

            if (IsUppercaseName(entry.Value))
            {
                known.Add(entry.Value);
                continue;
            }

            if (IsNoise(entry.Value))
            {
                continue;
            }

            if (target is not null
                && target.Count < 3
                && !target.Contains(entry.Value, StringComparer.Ordinal))
            {
                target.Add(entry.Value);
            }
        }

        return chunk;
    }

    private static List<(int Offset, int End, string Value)> ReadStringEntries(
        ReadOnlySpan<byte> data,
        int start,
        int end)
    {
        var entries = new List<(int, int, string)>();
        var cursor = Math.Max(0, start);
        var limit = Math.Min(end, data.Length);

        while (cursor < limit)
        {
            var marker = TeklynxArchive.IndexOf(data[..limit], TeklynxArchive.StringMarker, cursor);
            if (marker < 0)
            {
                break;
            }

            if (TeklynxArchive.TryReadString(data, marker, out var value, out var next))
            {
                entries.Add((marker, next, value));
                cursor = next;
            }
            else
            {
                cursor = marker + 3;
            }
        }

        return entries;
    }

    /// <summary>A field name is followed by <c>&lt;id&gt; 01 00 &lt;size&gt;</c>.</summary>
    private static bool IsFieldEntry(ReadOnlySpan<byte> data, int end)
        => end + 6 <= data.Length
           && data[end + 4] == 0x01
           && data[end + 5] == 0x00
           && !IsFormulaEntry(data, end);

    /// <summary>A formula instance name is followed by <c>64 00 00 00 00 00 FF FF</c>.</summary>
    private static bool IsFormulaEntry(ReadOnlySpan<byte> data, int end)
        => end + 8 <= data.Length
           && data[end] == 0x64
           && data[end + 1] == 0x00
           && data[end + 2] == 0x00
           && data[end + 3] == 0x00
           && data[end + 4] == 0x00
           && data[end + 5] == 0x00
           && data[end + 6] == 0xFF
           && data[end + 7] == 0xFF;

    private static bool IsExpression(string value)
    {
        var trimmed = value.Trim();
        if (trimmed.Length == 0)
        {
            return false;
        }

        if (trimmed.Contains('{'))
        {
            return true;
        }

        if (trimmed.StartsWith("if(", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return trimmed.StartsWith('"') && trimmed.Contains('&');
    }

    private static bool IsIdentifier(string value)
    {
        if (value.Length is 0 or > 64)
        {
            return false;
        }

        foreach (var character in value)
        {
            if (!char.IsLetterOrDigit(character) && character is not ('_' or '#' or '-'))
            {
                return false;
            }
        }

        return char.IsLetter(value[0]) || value[0] == '_';
    }

    private sealed class ChunkInfo
    {
        public int Index { get; set; }

        public List<FieldGroup> Fields { get; } = [];

        public List<FormulaBuilder> Formulas { get; } = [];

        public List<ExpressionEntry> Expressions { get; } = [];
    }

    private sealed class FieldGroup(string name)
    {
        public string Name { get; } = name;

        public List<string> Samples { get; } = [];

        public List<FormulaBuilder> Formulas { get; } = [];
    }

    private sealed class FormulaBuilder(string name, string? ownerField, int offset)
    {
        public string Name { get; } = name;

        public string? OwnerField { get; } = ownerField;

        public int Offset { get; } = offset;

        public List<string> Samples { get; } = [];

        public string? Expression { get; set; }
    }

    private sealed class ExpressionEntry(string text, int chunkIndex, int offset)
    {
        public string Text { get; } = text;

        public int ChunkIndex { get; } = chunkIndex;

        public int Offset { get; } = offset;

        public bool HasCandidate { get; set; }

        public FormulaBuilder? Owner { get; set; }
    }
    private static bool IsUppercaseName(string value)
        => value.Length > 1
           && value.Any(static c => char.IsLetter(c))
           && value.All(static c => char.IsUpper(c) || char.IsDigit(c) || c is '_' or '#' or ' ');

    private static bool IsNoise(string value)
        => value.Length <= 1
           || value.Contains('|', StringComparison.Ordinal)
           || value.Contains('@', StringComparison.Ordinal)
           || value is "+1" or "0" or "nothing" or ".cpt" or ".fre" or ".fom" or "9999" or "<LOCAL>" or "?" or "";

    private static bool IsFormulaName(string value)
        => value.EndsWith("Formula", StringComparison.OrdinalIgnoreCase)
           || value.EndsWith("Filler", StringComparison.OrdinalIgnoreCase)
           || value.EndsWith("Form", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The label's typeface lives in a single shared <c>CsFont</c> prototype: the class tag is
    /// followed by the face name as a UTF-16 string ("Arial").
    /// </summary>
    private string? ReadFontFamily()
    {
        if (!_file.Exists("Objects"))
        {
            return null;
        }

        var data = _file.ReadStream("Objects");
        foreach (var tag in ReadClassTags(data))
        {
            if (!string.Equals(tag.ClassName, "CsFont", StringComparison.Ordinal))
            {
                continue;
            }

            // The face name is a bare UTF-16 run right after the tag, without the FF FE FF marker
            // the other strings use.
            var builder = new System.Text.StringBuilder(32);
            for (var i = tag.End; i + 1 < data.Length && builder.Length < 40; i += 2)
            {
                var low = data[i];
                var high = data[i + 1];

                if (high == 0 && low is >= (byte)' ' and < 127)
                {
                    builder.Append((char)low);
                    continue;
                }

                if (builder.Length >= 2)
                {
                    var candidate = builder.ToString().Trim();
                    if (candidate.Length is >= 2 and <= 40 && candidate.All(static c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '_'))
                    {
                        return candidate;
                    }
                }

                builder.Clear();
            }
        }

        return null;
    }
    private LabelForm? ReadForm()
    {
        if (!_file.Exists("Form"))
        {
            return null;
        }

        var data = _file.ReadStream("Form");
        var xmlStart = IndexOfUtf16(data, "<?xml");
        if (xmlStart < 0)
        {
            return null;
        }

        var xmlText = Encoding.Unicode.GetString(data, xmlStart, data.Length - xmlStart).TrimEnd('\0');
        var close = xmlText.LastIndexOf('>');
        if (close > 0)
        {
            xmlText = xmlText[..(close + 1)];
        }

        XDocument document;
        try
        {
            document = XDocument.Parse(xmlText);
        }
        catch (System.Xml.XmlException)
        {
            return null;
        }

        var root = document.Root;
        if (root is null)
        {
            return null;
        }

        var fields = new List<LabelFormField>();
        var markup = root.Elements().FirstOrDefault(static e => e.Name.LocalName == "XAMLMarkup")?.Value;
        if (!string.IsNullOrWhiteSpace(markup))
        {
            try
            {
                var xaml = XDocument.Parse(markup);
                foreach (var element in xaml.Descendants())
                {
                    var variable = Attribute(element, "VariableName");
                    if (string.IsNullOrWhiteSpace(variable))
                    {
                        continue;
                    }

                    fields.Add(new LabelFormField(
                        Attribute(element, "Name") ?? element.Name.LocalName,
                        Attribute(element, "Label"),
                        variable,
                        element.Name.LocalName,
                        ParseInt(Attribute(element, "TabIndex")),
                        ParseDouble(Attribute(element, "Canvas.Left")),
                        ParseDouble(Attribute(element, "Canvas.Top")),
                        ParseDouble(Attribute(element, "Width")),
                        ParseDouble(Attribute(element, "Height"))));
                }
            }
            catch (System.Xml.XmlException)
            {
                // The form still contributes its title and size even when the XAML cannot be read.
            }
        }

        return new LabelForm(
            Value(root, "Title"),
            ParseDouble(Value(root, "Width")) ?? 0,
            ParseDouble(Value(root, "Height")) ?? 0,
            Value(root, "FontName"),
            ParseDouble(Value(root, "FontSize")),
            fields);
    }

    /// <summary>The name and text strings of an object record, with the image-dialog noise removed.</summary>
    private static (string Name, List<string> Remaining)? ReadObjectStrings(ReadOnlySpan<byte> body)
    {
        var strings = TeklynxArchive.ReadStrings(body, 0, body.Length)
            .Select(s => s.Value)
            .Where(static s => !string.IsNullOrWhiteSpace(s))
            .ToList();

        if (strings.Count == 0)
        {
            return null;
        }

        var remaining = strings
            .Skip(1)
            .Where(static s => !s.StartsWith("Min=", StringComparison.Ordinal))
            .Where(static s => !s.Contains("|*.", StringComparison.Ordinal))
            .Where(static s => !s.StartsWith("All Image Files", StringComparison.Ordinal))
            .ToList();

        return (strings[0], remaining);
    }

    private List<LabelObject> ReadObjects(
        LabelSize size,
        HashSet<string> knownVariables,
        Dictionary<string, LabelFormula> formulaMap,
        List<LabelVariable> variables)
    {
        var results = new List<LabelObject>();
        if (!_file.Exists("Objects"))
        {
            return results;
        }

        var data = _file.ReadStream("Objects");
        var tags = ReadClassTags(data);
        var blocks = ReadRectangleBlocks(data);
        var blockUsed = new bool[blocks.Count];

        // A control that prints a variable stores its design-time sample and then the variable name
        // ("0", "Quantity"), while a caption stores only its text. A variable already claimed by a
        // control that has a sample therefore belongs to that control, not to a caption that happens
        // to spell the same word.
        var claimedBySamples = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < tags.Count; i++)
        {
            if (!string.Equals(tags[i].ClassName, "CDocObjectProperty", StringComparison.Ordinal))
            {
                continue;
            }

            var bodyEnd = i + 1 < tags.Count ? tags[i + 1].Offset : data.Length;
            if (ReadObjectStrings(data.AsSpan(tags[i].End, bodyEnd - tags[i].End)) is not { } probe)
            {
                continue;
            }

            var probeTokens = probe.Remaining.Where(static s => !IsImagePath(s)).Distinct(StringComparer.Ordinal).ToList();
            if (probeTokens.Count < 2)
            {
                continue;
            }

            foreach (var token in probeTokens.Where(t => IsVariableToken(t, knownVariables)))
            {
                claimedBySamples.Add(token);
            }
        }

        for (var i = 0; i < tags.Count; i++)
        {
            if (!string.Equals(tags[i].ClassName, "CDocObjectProperty", StringComparison.Ordinal))
            {
                continue;
            }

            var bodyEnd = i + 1 < tags.Count ? tags[i + 1].Offset : data.Length;
            var body = data.AsSpan(tags[i].End, bodyEnd - tags[i].End);

            if (ReadObjectStrings(body) is not { } parsed)
            {
                continue;
            }

            var name = parsed.Name;
            var remaining = parsed.Remaining;

            var properties = TeklynxArchive.ReadProperties(body);

            var rotation = ReadProperty(properties, PropRotation);            var alignmentRaw = ReadProperty(properties, PropAlignment);
            var width = ReadProperty(properties, PropWidth);
            var height = ReadProperty(properties, PropHeight);
            var anchorX = ReadProperty(properties, PropAnchorX);
            var anchorY = ReadProperty(properties, PropAnchorY);

            var imagePath = remaining.FirstOrDefault(IsImagePath);
            var isBarcode = name.Contains("barcode", StringComparison.OrdinalIgnoreCase)
                            || name.Contains("bar code", StringComparison.OrdinalIgnoreCase);
            var isLine = name.StartsWith("line", StringComparison.OrdinalIgnoreCase)
                         || (imagePath is null
                             && !isBarcode
                             && width >= size.Width - 1
                             && height <= 60);

            var kind = imagePath is not null ? "image" : isBarcode ? "barcode" : isLine ? "line" : "text";

            var horizontal = (alignmentRaw % 3) switch
            {
                1 => "center",
                2 => "right",
                _ => "left",
            };
            var verticallyCentered = alignmentRaw >= 3;

            var box = BuildBox(
                anchorX, anchorY, width, height,
                horizontal, verticallyCentered,
                rotation);

            string? variable = null;
            string? content = null;

            if (kind is "text" or "barcode")
            {
                var tokens = remaining
                    .Where(s => !IsImagePath(s))
                    .Distinct(StringComparer.Ordinal)
                    .ToList();

                // A single token that is also the sample of another control is this control's own
                // caption ("Quantity" printed above the quantity), not a binding to that variable.
                var captionOnly = tokens.Count == 1 && claimedBySamples.Contains(tokens[0]);

                var variableToken = captionOnly ? null : tokens.FirstOrDefault(t => IsVariableToken(t, knownVariables));
                if (variableToken is null && !captionOnly && tokens.Count >= 2 && IsKebabToken(tokens[0]))
                {
                    variableToken = tokens[0];
                }

                // A barcode stores its sample value followed by the bound variable name, and that
                // variable is not always declared in the Variables stream.
                if (variableToken is null
                    && tokens.Count == 2
                    && IsPlainWord(tokens[1]))
                {
                    variableToken = tokens[1];
                }

                if (variableToken is not null)
                {
                    variable = variableToken;
                    tokens.Remove(variableToken);
                }

                var contentTokens = tokens
                    .Where(t => !IsVariableToken(t, knownVariables) && !IsKebabToken(t))
                    .Distinct(StringComparer.Ordinal)
                    .ToList();

                if (contentTokens.Count > 0)
                {
                    content = string.Join(" ", contentTokens);
                }

                if (captionOnly && tokens.Count > 0)
                {
                    content = string.Join(" ", tokens);
                }
            }

            var corners = MatchCorners(blocks, blockUsed, box);
            formulaMap.TryGetValue(variable ?? string.Empty, out var formula);

            // A control with no bound variable still prints a formula instance named after it
            // ("NarrowQuantity" prints the formula "Narrow-Quantity").
            if (formula is null && variable is null)
            {
                formula = formulaMap.Values.FirstOrDefault(
                    f => string.Equals(StripName(f.Name), StripName(name), StringComparison.OrdinalIgnoreCase));
            }
            var inputSamples = ResolveInputSamples(formula, formulaMap, variables, [])
                .Distinct(StringComparer.Ordinal)
                .ToList();

            results.Add(new LabelObject(
                name,
                kind,
                content,
                variable,
                imagePath,
                rotation / 10,
                horizontal,
                verticallyCentered,
                box,
                corners,
                formula?.Expression,
                formula?.References ?? [],
                inputSamples));
        }

        return results;
    }

    private static LabelBox BuildBox(
        int anchorX,
        int anchorY,
        int width,
        int height,
        string horizontal,
        bool verticallyCentered,
        int rotationTenths)
    {
        if (width <= 0 || height <= 0)
        {
            return new LabelBox(anchorX, anchorY, anchorX, anchorY);
        }

        var rotation = Normalize(rotationTenths);

        if (rotation is 900 or 2700)
        {
            // Width runs along the rotated axis, height across it.
            return rotation == 900
                ? new LabelBox(anchorX, anchorY - width, anchorX + height, anchorY)
                : new LabelBox(anchorX - height, anchorY, anchorX, anchorY + width);
        }

        var left = horizontal switch
        {
            "center" => anchorX - (width / 2.0),
            "right" => anchorX - width,
            _ => anchorX,
        };

        var top = verticallyCentered ? anchorY - (height / 2.0) : anchorY;
        return new LabelBox(left, top, left + width, top + height);
    }

    private static int Normalize(int rotationTenths)
    {
        var degrees = ((rotationTenths % 3600) + 3600) % 3600;
        return degrees - (degrees % 900);
    }

    private static IEnumerable<string> ResolveInputSamples(
        LabelFormula? formula,
        Dictionary<string, LabelFormula> formulaMap,
        List<LabelVariable> variables,
        HashSet<string> visited)
    {
        if (formula?.Expression is null)
        {
            yield break;
        }

        foreach (var reference in formula.References)
        {
            if (!visited.Add(reference))
            {
                continue;
            }

            if (formulaMap.TryGetValue(reference, out var nested))
            {
                foreach (var sample in ResolveInputSamples(nested, formulaMap, variables, visited))
                {
                    yield return sample;
                }

                continue;
            }

            var field = variables.FirstOrDefault(v =>
                string.Equals(v.Name, reference, StringComparison.OrdinalIgnoreCase));
            if (field is null)
            {
                continue;
            }

            foreach (var sample in field.Samples)
            {
                yield return $"{field.Name}={sample}";
            }
        }
    }

    private static LabelBox? MatchCorners(List<LabelBox> blocks, bool[] used, LabelBox box)
    {
        for (var i = 0; i < blocks.Count; i++)
        {
            if (used[i])
            {
                continue;
            }

            var candidate = blocks[i];
            if (Math.Abs(candidate.Left - box.Left) <= 260
                && Math.Abs(candidate.Top - box.Top) <= 260
                && Math.Abs(candidate.Right - box.Right) <= 260
                && Math.Abs(candidate.Bottom - box.Bottom) <= 260)
            {
                used[i] = true;
                return candidate;
            }
        }

        return null;
    }

    private static List<LabelBox> ReadRectangleBlocks(ReadOnlySpan<byte> data)
    {
        var results = new List<LabelBox>();
        var marker = new byte[] { 0x01, 0x80, 0x00, 0x00, 0xFF, 0xFE, 0xFF, 0x00 };
        var cursor = 0;

        while (cursor < data.Length)
        {
            var found = TeklynxArchive.IndexOf(data, marker, cursor);
            if (found < 0)
            {
                break;
            }

            var start = found + marker.Length;
            if (start + 24 > data.Length)
            {
                break;
            }

            var x1 = BinaryPrimitives.ReadInt32LittleEndian(data[(start + 8)..]);
            var y1 = BinaryPrimitives.ReadInt32LittleEndian(data[(start + 12)..]);
            var x2 = BinaryPrimitives.ReadInt32LittleEndian(data[(start + 16)..]);
            var y2 = BinaryPrimitives.ReadInt32LittleEndian(data[(start + 20)..]);

            if (x1 is > -1 and < 200_000 && y1 is > -1 and < 200_000
                && x2 is > -1 and < 200_000 && y2 is > -1 and < 200_000)
            {
                results.Add(new LabelBox(
                    Math.Min(x1, x2), Math.Min(y1, y2),
                    Math.Max(x1, x2), Math.Max(y1, y2)));
            }

            cursor = start;
        }

        return results;
    }

    private static int ReadProperty(List<TeklynxProperty> properties, uint index)
    {
        var match = properties.LastOrDefault(p => p.Index == index);
        return match is null ? 0 : TeklynxArchive.ReadInt(match);
    }

    private static bool IsImagePath(string value)
    {
        var trimmed = value.Trim();
        return trimmed.Contains(":\\", StringComparison.Ordinal)
               && (trimmed.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                   || trimmed.EndsWith(".bmp", StringComparison.OrdinalIgnoreCase)
                   || trimmed.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)
                   || trimmed.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase)
                   || trimmed.EndsWith(".tif", StringComparison.OrdinalIgnoreCase)
                   || trimmed.EndsWith(".gif", StringComparison.OrdinalIgnoreCase)
                   || trimmed.EndsWith(".emf", StringComparison.OrdinalIgnoreCase)
                   || trimmed.EndsWith(".wmf", StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsVariableToken(string value, HashSet<string> known)
    {
        var trimmed = value.Trim();
        if (trimmed.Length is 0 or > 64 || trimmed.Contains(':'))
        {
            return false;
        }

        if (known.Contains(trimmed))
        {
            return true;
        }

        if (trimmed.Contains('_'))
        {
            return true;
        }

        return trimmed.EndsWith("Formula", StringComparison.OrdinalIgnoreCase)
               || trimmed.EndsWith("Form", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsKebabToken(string value)
        => value.Length > 2
           && !value.Contains(' ')
           && value.Contains('-')
           && value.All(static c => char.IsLetterOrDigit(c) || c is '-' or '_' or '#');

    private static bool IsPlainWord(string value)
        => value.Length is > 1 and <= 32
           && !value.Contains(' ')
           && value.Any(static c => char.IsLetter(c))
           && value.All(static c => char.IsLetterOrDigit(c) || c is '_' or '#' or '.');

    private static List<(int Offset, int End, string ClassName)> ReadClassTags(ReadOnlySpan<byte> data)
    {
        var results = new List<(int, int, string)>();
        var cursor = 0;

        while (cursor < data.Length)
        {
            var found = TeklynxArchive.IndexOf(data, TeklynxArchive.ClassTagMarker, cursor);
            if (found < 0)
            {
                break;
            }

            if (TeklynxArchive.TryReadClassTag(data, found, out var className, out var next))
            {
                results.Add((found, next, className));
                cursor = next;
            }
            else
            {
                cursor = found + 4;
            }
        }

        return results;
    }

    private static string? Attribute(XElement element, string name)
        => element.Attributes()
            .FirstOrDefault(a => string.Equals(a.Name.LocalName, name, StringComparison.Ordinal))
            ?.Value;

    private static string? Value(XElement root, string name)
        => root.Elements().FirstOrDefault(e => e.Name.LocalName == name)?.Value;

    private static int ParseInt(string? value)
        => int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result)
            ? result
            : 0;

    private static double? ParseDouble(string? value)
        => double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result)
            ? result
            : null;

    private static int IndexOfUtf16(byte[] data, string text)
    {
        var bytes = Encoding.Unicode.GetBytes(text);
        for (var i = 0; i + bytes.Length <= data.Length; i += 2)
        {
            if (data.AsSpan(i, bytes.Length).SequenceEqual(bytes))
            {
                return i;
            }
        }

        return -1;
    }

    private static string? FindUtf16String(byte[] data, string prefix)
    {
        var index = IndexOfUtf16(data, prefix);
        if (index < 0)
        {
            return null;
        }

        var end = index;
        while (end + 1 < data.Length && !(data[end] == 0 && data[end + 1] == 0))
        {
            end += 2;
        }

        return Encoding.Unicode.GetString(data, index, end - index).Trim();
    }
}
