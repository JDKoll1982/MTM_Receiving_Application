using System.Text.Json;
using System.Text.Json.Nodes;
using LabelViewParser.LabelView;
using LabelViewParser.Preview;
using LabelViewParser.Teklynx;

namespace LabelViewParser;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length == 0 || args[0] is "-h" or "--help" or "/?")
        {
            PrintUsage();
            return args.Length == 0 ? 1 : 0;
        }

        var options = Options.Parse(args);
        if (options.SelfTest)
        {
            var folder = options.Inputs.Count > 0 ? options.Inputs[0] : "docs/labelview/label_files";
            return SelfTest.Run(folder);
        }

        if (options.Inputs.Count == 0)
        {
            PrintUsage();
            return 1;
        }

        var files = new List<string>();
        foreach (var input in options.Inputs)
        {
            if (Directory.Exists(input))
            {
                files.AddRange(Directory.EnumerateFiles(input, "*.lbl", SearchOption.AllDirectories));
            }
            else if (File.Exists(input))
            {
                files.Add(input);
            }
            else
            {
                Console.Error.WriteLine($"Input not found: {input}");
                return 1;
            }
        }

        if (files.Count == 0)
        {
            Console.Error.WriteLine("No .lbl files found.");
            return 1;
        }

        if (options.OutputDirectory is not null)
        {
            Directory.CreateDirectory(options.OutputDirectory);
        }
        else if (!options.PrintJson)
        {
            Directory.CreateDirectory(options.NotesRoot);
        }

        var failures = 0;
        foreach (var file in files.OrderBy(static f => f, StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                var bytes = File.ReadAllBytes(file);
                var document = LabelViewReader.Read(bytes, file);

                var preview = ThumbnailPreview.TryExtract(
                    TryReadSummary(bytes)) ?? LabelViewReader.ReadPreview(bytes);

                var validation = options.Validate ? Validate(document, preview) : null;
                if (validation is not null && validation.Errors.Count > 0)
                {
                    failures++;
                }

                var styles = LabelViewParser.Render.LabelRenderer.MeasureStyles(document, preview);
                var json = ToJsonNode(document, validation, styles).ToJsonString(
                    new JsonSerializerOptions { WriteIndented = !options.Compact });

                if (options.PrintJson)
                {
                    Console.WriteLine(json);
                }
                else if (options.OutputDirectory is not null)
                {
                    var stem = Path.GetFileNameWithoutExtension(file);
                    var target = Path.Combine(options.OutputDirectory, stem + ".json");
                    File.WriteAllText(target, json);
                    Console.WriteLine($"wrote {target}");

                    if (options.Preview && preview is not null)
                    {
                        var pngPath = Path.Combine(options.OutputDirectory, stem + ".preview.png");
                        WritePreview(pngPath, preview);
                        Console.WriteLine($"wrote {pngPath}");
                    }
                }
                else
                {
                    var written = NotesWriter.Write(
                        options.NotesRoot,
                        document,
                        validation,
                        ReadStreamInventory(bytes),
                        preview,
                        !options.NoVariants);
                    Console.WriteLine($"wrote {written.Markdown}");

                    foreach (var variant in written.Variants)
                    {
                        Console.WriteLine($"wrote {variant}");
                    }
                }

                if (validation is not null)
                {
                    PrintValidation(Path.GetFileName(file), validation);
                }
            }
            catch (Exception ex)
            {
                failures++;
                Console.Error.WriteLine($"FAILED {file}: {ex.GetType().Name}: {ex.Message}");
            }
        }

        return failures == 0 ? 0 : 2;
    }

    private static byte[] TryReadSummary(byte[] bytes)
    {
        try
        {
            var file = LabelViewParser.Cfb.CompoundFile.FromBytes(bytes);
            return file.Exists("SummaryInformation") ? file.ReadStream("SummaryInformation") : [];
        }
        catch (InvalidDataException)
        {
            return [];
        }
    }

    private static List<(string Name, long Size)> ReadStreamInventory(byte[] bytes)
    {
        try
        {
            var file = LabelViewParser.Cfb.CompoundFile.FromBytes(bytes);
            return file.Entries
                .Where(static e => e.Type == LabelViewParser.Cfb.EntryType.Stream)
                .Select(static e => (e.Name, (long)e.StreamSize))
                .ToList();
        }
        catch (InvalidDataException)
        {
            return [];
        }
    }

    private static void WritePreview(string path, ThumbnailPreview preview)
    {
        // Never annotate the preview: the exported image must match the printed label.
        PngWriter.WriteGrayscale(path, preview.Width, preview.Height, preview.Gray);
    }

    internal static JsonObject ToJsonNode(
        LabelDocument document,
        ValidationResult? validation,
        IReadOnlyDictionary<string, LabelViewParser.Render.TextStyle>? styles = null)
    {
        var root = new JsonObject
        {
            ["source"] = document.SourcePath,
            ["labelViewVersion"] = document.LabelViewVersion,
            ["fontFamily"] = document.FontFamily,
            ["size"] = new JsonObject
            {
                ["unit"] = "0.01 mm",
                ["width"] = document.Size.Width,
                ["height"] = document.Size.Height,
                ["widthMillimeters"] = Round(document.Size.WidthMillimeters),
                ["heightMillimeters"] = Round(document.Size.HeightMillimeters),
                ["widthInches"] = Round(document.Size.WidthInches),
                ["heightInches"] = Round(document.Size.HeightInches),
            },
        };

        if (document.Printer is not null)
        {
            root["printer"] = new JsonObject
            {
                ["name"] = document.Printer.Name,
                ["driver"] = document.Printer.Driver,
                ["address"] = document.Printer.Address,
            };
        }

        var sources = new JsonArray();
        foreach (var source in document.DataSources)
        {
            sources.Add(new JsonObject
            {
                ["name"] = source.Name,
                ["connectionString"] = source.ConnectionString,
                ["query"] = source.Query,
            });
        }

        root["dataSources"] = sources;

        var variables = new JsonArray();
        foreach (var variable in document.Variables)
        {
            var formulas = new JsonArray();
            foreach (var formula in variable.Formulas)
            {
                formulas.Add(new JsonObject
                {
                    ["name"] = formula.Name,
                    ["expression"] = formula.Expression,
                    ["references"] = new JsonArray(
                        formula.References.Select(static r => (JsonNode?)JsonValue.Create(r)).ToArray()),
                    ["samples"] = new JsonArray(
                        formula.Samples.Select(static s => (JsonNode?)JsonValue.Create(s)).ToArray()),
                });
            }

            variables.Add(new JsonObject
            {
                ["name"] = variable.Name,
                ["formula"] = variable.Formula,
                ["samples"] = new JsonArray(variable.Samples.Select(static s => (JsonNode?)JsonValue.Create(s)).ToArray()),
                ["formulas"] = formulas,
            });
        }

        root["variables"] = variables;

        var allFormulas = new JsonArray();
        foreach (var formula in document.Formulas)
        {
            allFormulas.Add(new JsonObject
            {
                ["name"] = formula.Name,
                ["variable"] = formula.Variable,
                ["expression"] = formula.Expression,
                ["references"] = new JsonArray(
                    formula.References.Select(static r => (JsonNode?)JsonValue.Create(r)).ToArray()),
                ["samples"] = new JsonArray(
                    formula.Samples.Select(static s => (JsonNode?)JsonValue.Create(s)).ToArray()),
            });
        }

        root["formulas"] = allFormulas;

        if (document.Form is not null)
        {
            var fields = new JsonArray();
            foreach (var field in document.Form.Fields)
            {
                fields.Add(new JsonObject
                {
                    ["name"] = field.Name,
                    ["label"] = field.Label,
                    ["variable"] = field.Variable,
                    ["element"] = field.Element,
                    ["tabIndex"] = field.TabIndex,
                    ["left"] = field.Left,
                    ["top"] = field.Top,
                    ["width"] = field.Width,
                    ["height"] = field.Height,
                });
            }

            root["form"] = new JsonObject
            {
                ["title"] = document.Form.Title,
                ["width"] = document.Form.Width,
                ["height"] = document.Form.Height,
                ["fontName"] = document.Form.FontName,
                ["fontSize"] = document.Form.FontSize,
                ["fields"] = fields,
            };
        }

        var objects = new JsonArray();
        foreach (var item in document.Objects)
        {
            objects.Add(new JsonObject
            {
                ["name"] = item.Name,
                ["kind"] = item.Kind,
                ["content"] = item.Content,
                ["variable"] = item.Variable,
                ["imagePath"] = item.ImagePath,
                ["rotationDegrees"] = item.RotationDegrees,
                ["horizontalAlignment"] = item.HorizontalAlignment,
                ["verticallyCentered"] = item.VerticallyCentered,
                ["box"] = new JsonObject
                {
                    ["left"] = Round(item.Box.Left),
                    ["top"] = Round(item.Box.Top),
                    ["right"] = Round(item.Box.Right),
                    ["bottom"] = Round(item.Box.Bottom),
                    ["width"] = Round(item.Box.Width),
                    ["height"] = Round(item.Box.Height),
                    ["leftMillimeters"] = Round(item.Box.LeftMillimeters),
                    ["topMillimeters"] = Round(item.Box.TopMillimeters),
                    ["widthMillimeters"] = Round(item.Box.WidthMillimeters),
                    ["heightMillimeters"] = Round(item.Box.HeightMillimeters),
                },
                ["corners"] = item.ReferenceCorners is { } corners
                    ? new JsonObject
                    {
                        ["left"] = Round(corners.Left),
                        ["top"] = Round(corners.Top),
                        ["right"] = Round(corners.Right),
                        ["bottom"] = Round(corners.Bottom),
                    }
                    : null,
                ["formulaExpression"] = item.FormulaExpression,
                ["formulaReferences"] = new JsonArray(
                    item.FormulaReferences.Select(static r => (JsonNode?)JsonValue.Create(r)).ToArray()),
                ["inputSamples"] = new JsonArray(
                    item.InputSamples.Select(static s => (JsonNode?)JsonValue.Create(s)).ToArray()),
                ["textColor"] = styles is not null && styles.TryGetValue(item.Name, out var style)
                    ? style.ToHex()
                    : null,
                ["bold"] = styles is not null && styles.TryGetValue(item.Name, out var boldStyle) && boldStyle.Bold,
                ["italic"] = styles is not null && styles.TryGetValue(item.Name, out var italicStyle) && italicStyle.Italic,
                ["underlined"] = styles is not null && styles.TryGetValue(item.Name, out var underlineStyle) && underlineStyle.Underlined,
                ["capHeightPixels"] = styles is not null && styles.TryGetValue(item.Name, out var capStyle)
                    ? capStyle.CapHeightPixels
                    : null,
                ["fitToFrame"] = item.Kind is "text" or "barcode" ? true : null,
                ["measuredInset"] = styles is not null && styles.TryGetValue(item.Name, out var padStyle)
                    ? new JsonObject
                    {
                        ["left"] = Round(padStyle.InsetLeft),
                        ["top"] = Round(padStyle.InsetTop),
                        ["right"] = Round(padStyle.InsetRight),
                        ["bottom"] = Round(padStyle.InsetBottom),
                    }
                    : null,
            });
        }

        root["objects"] = objects;

        if (validation is not null)
        {
            var errors = new JsonArray();
            foreach (var error in validation.Errors)
            {
                errors.Add(error);
            }

            var warnings = new JsonArray();
            foreach (var warning in validation.Warnings)
            {
                warnings.Add(warning);
            }

            root["validation"] = new JsonObject
            {
                ["previewAvailable"] = validation.PreviewAvailable,
                ["checkedObjects"] = validation.Checked,
                ["errors"] = errors,
                ["warnings"] = warnings,
            };
        }

        return root;
    }

    private static ValidationResult Validate(LabelDocument document, ThumbnailPreview? preview)
    {
        var result = new ValidationResult { PreviewAvailable = preview is not null };
        var scaleX = preview is null ? 0 : (double)preview.Width / document.Size.Width;
        var scaleY = preview is null ? 0 : (double)preview.Height / document.Size.Height;

        foreach (var item in document.Objects)
        {
            result.Checked++;

            if (Math.Abs(item.Box.Width) < 1 && Math.Abs(item.Box.Height) < 1)
            {
                result.Errors.Add($"{item.Name}: empty box");
                continue;
            }

            var insideLabel = item.Box.IsInside(document.Size.Bounds);

            if (!Intersects(item.Box, document.Size.Bounds))
            {
                result.Warnings.Add(
                    $"{item.Name}: box ({item.Box.Left:0},{item.Box.Top:0})-({item.Box.Right:0},{item.Box.Bottom:0}) is entirely off the {document.Size.Width}x{document.Size.Height} label");
            }
            else if (!insideLabel)
            {
                result.Warnings.Add(
                    $"{item.Name}: box ({item.Box.Left:0},{item.Box.Top:0})-({item.Box.Right:0},{item.Box.Bottom:0}) is clipped by the {document.Size.Width}x{document.Size.Height} label");
            }

            if (preview is null || item.Kind is not ("text" or "barcode"))
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(item.Content))
            {
                continue;
            }

            // A barcode narrower than 5 mm cannot be real; the property block for that object did
            // not decode, so report the geometry rather than a bogus ink miss.
            if (item.Kind == "barcode"
                && (item.Box.WidthMillimeters < 5 || item.Box.HeightMillimeters < 5))
            {
                result.Warnings.Add(
                    $"{item.Name}: decoded box is only {item.Box.WidthMillimeters:0.##} x {item.Box.HeightMillimeters:0.##} mm, too small for a barcode - geometry not trusted");
                continue;
            }

            var left = (int)Math.Floor(item.Box.Left * scaleX);
            var top = (int)Math.Floor(item.Box.Top * scaleY);
            var right = (int)Math.Ceiling(item.Box.Right * scaleX);
            var bottom = (int)Math.Ceiling(item.Box.Bottom * scaleY);

            if (preview.InkCoverage(left, top, right, bottom) >= 0.002
                || preview.InkCoverage(left, top, right, bottom, 250) >= 0.002)
            {
                continue;
            }

            var message = $"{item.Name}: no ink inside the predicted box for '{Truncate(item.Content, 40)}'";
            if (insideLabel)
            {
                result.Errors.Add(message);
            }
            else
            {
                result.Warnings.Add(message + " (object is off the label)");
            }
        }

        return result;
    }

    private static string Truncate(string value, int length)
        => value.Length <= length ? value : value[..length] + "...";

    private static bool Intersects(LabelBox box, LabelBox bounds)
        => box.Right > bounds.Left && box.Left < bounds.Right
           && box.Bottom > bounds.Top && box.Top < bounds.Bottom;

    private static void PrintValidation(string fileName, ValidationResult result)
    {
        var status = result.Errors.Count == 0 ? "OK  " : "FAIL";
        Console.WriteLine(
            $"{status} {fileName}: {result.Checked} objects, {result.Errors.Count} errors, {result.Warnings.Count} warnings, preview {(result.PreviewAvailable ? "yes" : "no")}");

        foreach (var error in result.Errors)
        {
            Console.WriteLine($"       error   {error}");
        }

        foreach (var warning in result.Warnings)
        {
            Console.WriteLine($"       warning {warning}");
        }
    }

    private static double Round(double value) => Math.Round(value, 3);

    private static void PrintUsage()
    {
        Console.WriteLine("""
            labelview-parser - extracts a structured label definition from TEKLYNX LABELVIEW .lbl files.

            Usage:
              labelview-parser <file.lbl | folder> [more...] [options]

            By default one folder is written per label under docs/labelview/decryption_notes/<LabelName>
            containing <LabelName>.json, <LabelName>.md, <LabelName>.preview.png, one mock-data
            render per print variant (<LabelName>.variant-NN-<scenario>.png) and <LabelName>.variants.md.

            Options:
              --out <dir>   Write flat .json files into <dir> instead of per-label notes folders.
              --notes-root <dir>
                            Change the decryption-notes root (default docs/labelview/decryption_notes).
              --no-variants Skip the mock-data variant renders.
              --print       Print the JSON to stdout instead of writing files.
              --preview     With --out, also write a .preview.png of the embedded thumbnail.
              --validate    Check every box against the label bounds and the embedded preview ink.
              --compact     Emit minified JSON.
              --self-test [folder]
                            Run the regression checks against docs/labelview/label_files.
              -h, --help    Show this text.

            Exit codes: 0 success, 1 usage error, 2 validation failure.
            """);
    }
}

internal sealed class ValidationResult
{
    public bool PreviewAvailable { get; set; }

    public int Checked { get; set; }

    public List<string> Errors { get; } = [];

    public List<string> Warnings { get; } = [];
}

internal sealed class Options
{
    public List<string> Inputs { get; } = [];

    public string? OutputDirectory { get; private set; }

    public bool Preview { get; private set; }

    public bool Validate { get; private set; }

    public bool Compact { get; private set; }

    public bool SelfTest { get; private set; }

    public bool NoVariants { get; private set; }

    public bool PrintJson { get; private set; }

    public string NotesRoot { get; private set; } = Path.Combine("docs", "labelview", "decryption_notes");

    public static Options Parse(string[] args)
    {
        var options = new Options();

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--out" when i + 1 < args.Length:
                    options.OutputDirectory = Path.GetFullPath(args[++i]);
                    break;
                case "--preview":
                    options.Preview = true;
                    break;
                case "--validate":
                    options.Validate = true;
                    break;
                case "--compact":
                    options.Compact = true;
                    break;
                case "--self-test":
                    options.SelfTest = true;
                    break;
                case "--no-variants":
                    options.NoVariants = true;
                    break;
                case "--print":
                    options.PrintJson = true;
                    break;
                case "--notes-root" when i + 1 < args.Length:
                    options.NotesRoot = Path.GetFullPath(args[++i]);
                    break;
                default:
                    options.Inputs.Add(args[i]);
                    break;
            }
        }

        return options;
    }
}
