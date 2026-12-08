using System.Globalization;
using System.Text;
using LabelViewParser.LabelView;
using LabelViewParser.Preview;
using LabelViewParser.Render;

namespace LabelViewParser;

/// <summary>
/// Writes one folder per label under the decryption-notes root: the JSON document, a human-readable
/// Markdown note describing what was decoded, and the embedded preview with parsed boxes outlined.
/// </summary>
internal static class NotesWriter
{
    private static readonly Dictionary<string, string> s_streamPurposes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Format"] = "label size",
        ["Printer"] = "printer target",
        ["Contents"] = "data source and query",
        ["Database"] = "data source and query",
        ["Form"] = "data-entry dialog (XAML)",
        ["Variables"] = "variable and formula records",
        ["Objects"] = "graphical objects and geometry",
        ["SummaryInformation"] = "rendered preview thumbnail",
        ["DocumentSummaryInformation"] = "document properties",
        ["BackGround"] = "page background",
        ["GroupsObjects"] = "object grouping",
        ["InputPrintOrder"] = "input/print order",
        ["RfTagObject"] = "RF tag payload",
        ["VarsCategories"] = "variable categories",
    };

    public static (string Json, string Markdown, string Preview, IReadOnlyList<string> Variants) Write(
        string rootDirectory,
        LabelDocument document,
        ValidationResult? validation,
        IReadOnlyList<(string Name, long Size)> streams,
        ThumbnailPreview? preview,
        bool variants)
    {
        var stem = Path.GetFileNameWithoutExtension(document.SourcePath);
        var folder = Path.Combine(rootDirectory, stem);
        Directory.CreateDirectory(folder);
        RemoveGenerated(folder, stem);

        var jsonPath = Path.Combine(folder, stem + ".json");
        File.WriteAllText(
            jsonPath,
            Program.ToJsonNode(document, validation, LabelRenderer.MeasureStyles(document, preview)).ToJsonString(
                new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));

        var markdownPath = Path.Combine(folder, stem + ".md");
        File.WriteAllText(markdownPath, BuildMarkdown(document, validation, streams, stem, preview is not null));

        var previewPath = Path.Combine(folder, stem + ".preview.png");
        if (preview is not null)
        {
            // The preview is the label exactly as LABELVIEW renders it. Parsed object boxes are
            // deliberately not drawn on it: they are parser output, not label content.
            if (preview.Rgb is { } previewRgb)
            {
                PngWriter.WriteColor(previewPath, preview.Width, preview.Height, previewRgb);
            }
            else
            {
                PngWriter.WriteGrayscale(previewPath, preview.Width, preview.Height, preview.Gray);
            }
        }

        var controlsPath = Path.Combine(folder, stem + ".controls.png");
        var controls = LabelRenderer.RenderControlsMap(document, preview);
        PngWriter.WriteColor(controlsPath, controls.Width, controls.Height, controls.Rgb);

        var variantsWritten = variants ? WriteVariants(folder, stem, document, preview) : [];

        return (jsonPath, markdownPath, previewPath, variantsWritten);
    }

    /// <summary>
    /// Clears everything a previous run wrote for this label, so a re-run cannot leave a stale
    /// variant, preview or note behind. Files this tool does not generate are left alone.
    /// </summary>
    private static void RemoveGenerated(string folder, string stem)
    {
        foreach (var path in Directory.EnumerateFiles(folder, stem + ".*"))
        {
            var name = Path.GetFileName(path);

            var generated = name.Equals(stem + ".json", StringComparison.OrdinalIgnoreCase)
                            || name.Equals(stem + ".md", StringComparison.OrdinalIgnoreCase)
                            || name.Equals(stem + ".variants.md", StringComparison.OrdinalIgnoreCase)
                            || name.Equals(stem + ".preview.png", StringComparison.OrdinalIgnoreCase)
                            || name.Equals(stem + ".controls.png", StringComparison.OrdinalIgnoreCase)
                            || (name.StartsWith(stem + ".variant-", StringComparison.OrdinalIgnoreCase)
                                && name.EndsWith(".png", StringComparison.OrdinalIgnoreCase));

            if (generated)
            {
                File.Delete(path);
            }
        }
    }

    /// <summary>
    /// Renders every print variant of the label with mock data, so the parsed definition can be
    /// checked against what the operator would actually see on paper.
    /// </summary>
    public static IReadOnlyList<string> WriteVariants(string folder, string stem, LabelDocument document, ThumbnailPreview? preview)
    {
        var baseline = MockData.ForDocument(document);
        var styles = LabelRenderer.MeasureStyles(document, preview);
        var variants = PrintVariants.Discover(document, baseline);
        var written = new List<string>();
        var builder = new StringBuilder();

        builder.AppendLine(CultureInfo.InvariantCulture, $"# {stem} - print variants");
        builder.AppendLine();
        builder.AppendLine(
            "Each image below is the parsed label rendered with mock data, one per print scenario the label's own expressions test for. Overrides win over the mock baseline.");
        builder.AppendLine();

        builder.AppendLine("## Mock baseline");
        builder.AppendLine();
        builder.AppendLine("| Variable | Mock value | From |");
        builder.AppendLine("| --- | --- | --- |");
        foreach (var variable in document.Variables.OrderBy(static v => v.Name, StringComparer.OrdinalIgnoreCase))
        {
            var value = baseline.GetValueOrDefault(variable.Name, string.Empty);
            var origin = variable.Samples.Contains(value, StringComparer.Ordinal)
                ? "design-time sample"
                : "synthetic";
            builder.AppendLine(
                CultureInfo.InvariantCulture,
                $"| {Escape(variable.Name)} | `{Escape(value)}` | {origin} |");
        }

        builder.AppendLine("## Text colours and styles");
        builder.AppendLine();
        builder.AppendLine(
            "Measured from the label's own rendered preview, because the typeface lives in a shared prototype and the per-object style record is not decoded yet.");
        builder.AppendLine();
        builder.AppendLine("| Object | Colour | Bold | Italic | Underlined | Cap height (px) |");
        builder.AppendLine("| --- | --- | --- | --- | --- | ---: |");
        foreach (var item in document.Objects)
        {
            if (item.Kind is not ("text" or "barcode"))
            {
                continue;
            }

            if (!styles.TryGetValue(item.Name, out var style))
            {
                builder.AppendLine(CultureInfo.InvariantCulture, $"| {Escape(item.Name)} | (no ink) | | | | |");
                continue;
            }

            builder.AppendLine(
                CultureInfo.InvariantCulture,
                $"| {Escape(item.Name)} | `{style.ToHex()}`{(style.IsBlack ? " black" : string.Empty)} | {(style.Bold ? "yes" : string.Empty)} | {(style.Italic ? "yes" : string.Empty)} | {(style.Underlined ? "yes" : string.Empty)} | {style.CapHeightPixels} |");
        }

        var index = 0;
        foreach (var variant in variants)        {
            index++;
            var slug = PrintVariants.Slug(variant.Name);
            var file = $"{stem}.variant-{index:00}-{slug}.png";

            var values = new Dictionary<string, string>(baseline, StringComparer.OrdinalIgnoreCase);
            foreach (var (key, value) in variant.Overrides)
            {
                values[key] = value;
            }

            var context = new EvaluationContext(values, document.Formulas);
            var caption = $"{stem}  |  {index:00} {variant.Name}";
            var (width, height, rgb) = LabelRenderer.Render(document, context, caption, preview, out var suppressed);

            // A variant's whole point is which controls it moves, so they are boxed in red.
            var participating = document.Objects
                .Where(o => o.Kind is "text" or "barcode")
                .Where(o => LabelRenderer.Participates(o, variant.Overrides.Keys.ToList()))
                .ToList();

            LabelRenderer.MarkParticipatingControls(rgb, width, height, document, participating, preview);

            var path = Path.Combine(folder, file);
            PngWriter.WriteColor(path, width, height, rgb);
            written.Add(path);

            builder.AppendLine();
            builder.AppendLine(CultureInfo.InvariantCulture, $"## {index:00} - {variant.Name}");
            builder.AppendLine();
            builder.AppendLine(variant.Description);
            builder.AppendLine();

            if (variant.Overrides.Count > 0)
            {
                builder.AppendLine("| Override | Value |");
                builder.AppendLine("| --- | --- |");
                foreach (var (key, value) in variant.Overrides.OrderBy(static o => o.Key, StringComparer.OrdinalIgnoreCase))
                {
                    builder.AppendLine(CultureInfo.InvariantCulture, $"| {Escape(key)} | `{Escape(value)}` |");
                }

                builder.AppendLine();
            }

            builder.AppendLine(CultureInfo.InvariantCulture, $"![{variant.Name}](<{file}>)");
            builder.AppendLine();
            builder.AppendLine("| Object | Resolved text |");
            builder.AppendLine("| --- | --- |");

            foreach (var item in document.Objects)
            {
                if (item.Kind is not ("text" or "barcode"))
                {
                    continue;
                }

                if (suppressed.Any(s => string.Equals(s.Name, item.Name, StringComparison.Ordinal)))
                {
                    continue;
                }

                builder.AppendLine(
                    CultureInfo.InvariantCulture,
                    $"| {Escape(item.Name)} | {Escape(Truncate(context.ResolveObject(item), 90))} |");
            }

            if (suppressed.Count > 0 && index == variants.Count)
            {
                builder.AppendLine();
                builder.AppendLine("### Suppressed objects");
                builder.AppendLine();
                builder.AppendLine("These objects would overprint another object, so they are not drawn:");
                builder.AppendLine();
                foreach (var (name, reason) in suppressed)
                {
                    builder.AppendLine(CultureInfo.InvariantCulture, $"- {Escape(name)} - {Escape(reason)}");
                }
            }
        }

        var markdownPath = Path.Combine(folder, stem + ".variants.md");
        File.WriteAllText(markdownPath, builder.ToString());
        written.Add(markdownPath);

        return written;
    }

    private static string BuildMarkdown(
        LabelDocument document,
        ValidationResult? validation,
        IReadOnlyList<(string Name, long Size)> streams,
        string stem,
        bool hasPreview)
    {
        var builder = new StringBuilder();
        var size = document.Size;

        builder.AppendLine(CultureInfo.InvariantCulture, $"# {stem}");
        builder.AppendLine();
        builder.AppendLine(
            CultureInfo.InvariantCulture,
            $"Decoded by `tools/labelview-parser` from `{Relative(document.SourcePath)}`.");
        builder.AppendLine();

        builder.AppendLine("## Label");
        builder.AppendLine();
        builder.AppendLine(
            CultureInfo.InvariantCulture,
            $"- Size: {size.Width} x {size.Height} (0.01 mm) = {size.WidthMillimeters:0.##} x {size.HeightMillimeters:0.##} mm = {size.WidthInches:0.##} x {size.HeightInches:0.##} in");
        builder.AppendLine(
            CultureInfo.InvariantCulture,
            $"- Authoring tool: {document.LabelViewVersion ?? "unknown"}");
        if (document.Printer is not null)
        {
            builder.AppendLine(
                CultureInfo.InvariantCulture,
                $"- Printer: `{document.Printer.Name}` ({document.Printer.Driver})");
        }

        builder.AppendLine();
        builder.AppendLine("## Container streams");
        builder.AppendLine();
        builder.AppendLine("| Stream | Bytes | Used for |");
        builder.AppendLine("| --- | ---: | --- |");
        foreach (var stream in streams.OrderBy(static s => s.Name, StringComparer.OrdinalIgnoreCase))
        {
            builder.AppendLine(
                CultureInfo.InvariantCulture,
                $"| {Escape(stream.Name)} | {stream.Size} | {s_streamPurposes.GetValueOrDefault(stream.Name, "not decoded")} |");
        }

        builder.AppendLine();
        builder.AppendLine("## Data sources");
        builder.AppendLine();
        builder.AppendLine("| Name | Connection | Query |");
        builder.AppendLine("| --- | --- | --- |");
        foreach (var source in document.DataSources)
        {
            builder.AppendLine(
                CultureInfo.InvariantCulture,
                $"| {Escape(source.Name)} | `{Escape(source.ConnectionString)}` | `{Escape(source.Query)}` |");
        }

        builder.AppendLine();
        builder.AppendLine("## Variables");
        builder.AppendLine();
        builder.AppendLine("| Variable | Sample values |");
        builder.AppendLine("| --- | --- |");
        foreach (var variable in document.Variables.OrderBy(static v => v.Name, StringComparer.OrdinalIgnoreCase))
        {
            var samples = variable.Samples.Count == 0
                ? string.Empty
                : string.Join(" · ", variable.Samples.Select(static s => $"`{Escape(s)}`"));
            builder.AppendLine(
                CultureInfo.InvariantCulture,
                $"| {Escape(variable.Name)} | {samples} |");
        }

        builder.AppendLine();
        builder.AppendLine("## Formulas");
        builder.AppendLine();
        builder.AppendLine(
            "Each formula is the expression LABELVIEW evaluates at print time. `References` lists the variables the expression reads.");
        builder.AppendLine();
        builder.AppendLine("| Formula | Declared for | Expression | References |");
        builder.AppendLine("| --- | --- | --- | --- |");
        foreach (var formula in document.Formulas.OrderBy(static f => f.Name, StringComparer.OrdinalIgnoreCase))
        {
            var references = formula.References.Count == 0
                ? string.Empty
                : string.Join(", ", formula.References.Select(static r => $"`{Escape(r)}`"));
            var expression = formula.Expression is null
                ? "(no expression stored)"
                : $"`{Escape(Truncate(formula.Expression.Trim(), 160))}`";
            builder.AppendLine(
                CultureInfo.InvariantCulture,
                $"| {Escape(formula.Name)} | {Escape(formula.Variable ?? "(shared)")} | {expression} | {references} |");
        }

        if (document.Form is not null)
        {
            builder.AppendLine();
            builder.AppendLine("## Data-entry form");
            builder.AppendLine();
            builder.AppendLine(
                CultureInfo.InvariantCulture,
                $"- Title: {document.Form.Title} · {document.Form.Width:0} x {document.Form.Height:0} · {document.Form.FontName} {document.Form.FontSize:0}");
            builder.AppendLine();
            builder.AppendLine("| # | Field | Label | Element | Variable |");
            builder.AppendLine("| ---: | --- | --- | --- | --- |");
            foreach (var field in document.Form.Fields.OrderBy(static f => f.TabIndex))
            {
                builder.AppendLine(
                    CultureInfo.InvariantCulture,
                    $"| {field.TabIndex} | {Escape(field.Name)} | {Escape(field.Label ?? string.Empty)} | {Escape(field.Element)} | {Escape(field.Variable ?? string.Empty)} |");
            }
        }

        builder.AppendLine();
        builder.AppendLine("## Objects");
        builder.AppendLine();
        builder.AppendLine(
            "Boxes are in millimetres from the top-left corner of the label, matching the raw 0.01 mm values in the JSON.");
        builder.AppendLine();
        builder.AppendLine("| Object | Kind | Formula | Content | Left | Top | Width | Height | Rot | Align |");
        builder.AppendLine("| --- | --- | --- | --- | ---: | ---: | ---: | ---: | ---: | --- |");
        foreach (var item in document.Objects)
        {
            var alignment = item.VerticallyCentered
                ? $"{item.HorizontalAlignment} / middle"
                : item.HorizontalAlignment;
            builder.AppendLine(
                CultureInfo.InvariantCulture,
                $"| {Escape(item.Name)} | {item.Kind} | {Escape(item.Variable ?? string.Empty)} | {Escape(Truncate(item.Content ?? string.Empty, 44))} | {item.Box.LeftMillimeters:0.##} | {item.Box.TopMillimeters:0.##} | {item.Box.WidthMillimeters:0.##} | {item.Box.HeightMillimeters:0.##} | {item.RotationDegrees}° | {alignment} |");
        }

        var bound = document.Objects
            .Where(static o => !string.IsNullOrEmpty(o.FormulaExpression))
            .ToList();

        if (bound.Count > 0)
        {
            builder.AppendLine();
            builder.AppendLine("### Formula bindings");
            builder.AppendLine();
            builder.AppendLine(
                "`Content` above is the value LABELVIEW rendered at design time. The expression shows how it was produced from the input samples.");
            builder.AppendLine();
            builder.AppendLine("| Object | Formula | Expression | Input samples |");
            builder.AppendLine("| --- | --- | --- | --- |");
            foreach (var item in bound)
            {
                var inputs = item.InputSamples.Count == 0
                    ? string.Empty
                    : string.Join(" · ", item.InputSamples.Select(static s => $"`{Escape(s)}`"));
                builder.AppendLine(
                    CultureInfo.InvariantCulture,
                    $"| {Escape(item.Name)} | {Escape(item.Variable ?? string.Empty)} | `{Escape(Truncate(item.FormulaExpression!.Trim(), 160))}` | {inputs} |");
            }
        }

        builder.AppendLine();
        builder.AppendLine("## Validation");
        builder.AppendLine();
        if (validation is null)
        {
            builder.AppendLine("- Not run. Re-run with `--validate` to check the boxes against the preview.");
        }
        else
        {
            builder.AppendLine(
                CultureInfo.InvariantCulture,
                $"- Objects checked: {validation.Checked}");
            builder.AppendLine(
                CultureInfo.InvariantCulture,
                $"- Errors: {validation.Errors.Count}");
            builder.AppendLine(
                CultureInfo.InvariantCulture,
                $"- Warnings: {validation.Warnings.Count}");
            builder.AppendLine(
                CultureInfo.InvariantCulture,
                $"- Embedded preview decoded: {(validation.PreviewAvailable ? "yes" : "no")}");

            foreach (var error in validation.Errors)
            {
                builder.AppendLine(CultureInfo.InvariantCulture, $"- **Error** {error}");
            }

            foreach (var warning in validation.Warnings)
            {
                builder.AppendLine(CultureInfo.InvariantCulture, $"- Warning: {warning}");
            }
        }

        builder.AppendLine();
        builder.AppendLine("## Control map");
        builder.AppendLine();
        builder.AppendLine(
            "Every parsed control frame, one colour per type: text blue, bar code green, image orange, line purple. This is a parser artefact written beside the untouched LABELVIEW preview.");
        builder.AppendLine();
        builder.AppendLine(CultureInfo.InvariantCulture, $"![Parsed control frames](<{stem}.controls.png>)");

        if (hasPreview)
        {
            builder.AppendLine();
            builder.AppendLine("## Preview");
            builder.AppendLine();
            builder.AppendLine(
                CultureInfo.InvariantCulture,
                $"![Parsed object boxes on the embedded label preview](<{stem}.preview.png>)");
        }

        return builder.ToString();
    }

    private static string Relative(string path)
    {
        var full = Path.GetFullPath(path);
        var current = Directory.GetCurrentDirectory();
        return full.StartsWith(current, StringComparison.OrdinalIgnoreCase)
            ? Path.GetRelativePath(current, full).Replace('\\', '/')
            : full;
    }

    private static string Escape(string value) => value.Replace("|", "\\|", StringComparison.Ordinal);

    private static string Truncate(string value, int length)
        => value.Length <= length ? value : value[..length] + "…";
}
