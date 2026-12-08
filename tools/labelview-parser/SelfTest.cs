using LabelViewParser.LabelView;
using LabelViewParser.Render;
using LabelViewParser.Preview;

namespace LabelViewParser;

/// <summary>
/// Regression checks for the six LABELVIEW labels committed under <c>docs/labelview/label_files</c>.
/// Run with <c>dotnet run --project tools/labelview-parser -- --self-test</c>.
/// </summary>
internal static class SelfTest
{
    private static int s_passed;
    private static int s_failed;

    public static int Run(string folder)
    {
        if (!Directory.Exists(folder))
        {
            Console.Error.WriteLine($"Self-test folder not found: {folder}");
            return 1;
        }

        var files = Directory.EnumerateFiles(folder, "*.lbl", SearchOption.AllDirectories)
            .OrderBy(static f => f, StringComparer.OrdinalIgnoreCase)
            .ToList();

        Check(files.Count == 6, $"six label files are present (found {files.Count})");

        var documents = new Dictionary<string, LabelDocument>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in files)
        {
            try
            {
                documents[Path.GetFileName(file)] = LabelViewReader.Read(file);
            }
            catch (Exception ex)
            {
                Check(false, $"{Path.GetFileName(file)} parses ({ex.GetType().Name}: {ex.Message})");
            }
        }

        foreach (var (name, document) in documents)
        {
            Check(document.Objects.Count > 0, $"{name}: objects parsed");
            Check(document.Size.WidthMillimeters is > 100 and < 300, $"{name}: plausible label width");
            Check(document.DataSources.Count > 0, $"{name}: data source query found");

            var bytes = File.ReadAllBytes(document.SourcePath);
            var preview = ThumbnailPreview.TryExtract(
                TrySummary(bytes)) ?? LabelViewReader.ReadPreview(bytes);
            Check(preview is not null, $"{name}: embedded preview decoded");
        }

        CheckReceivingLabel(documents);
        CheckEightByEleven(documents);
        CheckLabelFamilies(documents);
        CheckFormulaAttribution(documents);
        CheckMockRendering(documents);

        Console.WriteLine();
        Console.WriteLine($"self-test: {s_passed} passed, {s_failed} failed");
        return s_failed == 0 ? 0 : 1;
    }

    private static void CheckReceivingLabel(Dictionary<string, LabelDocument> documents)
    {
        if (!documents.TryGetValue("Expo - Mini RECV Label - App ver. 1.0.lbl", out var document))
        {
            Check(false, "6x4 receiving label was parsed");
            return;
        }

        Check(document.Size.Width == 15240 && document.Size.Height == 10160,
            $"6x4 receiving label is 15240x10160 ({document.Size.Width}x{document.Size.Height})");
        Check(document.Size.WidthInches == 6 && document.Size.HeightInches == 4,
            "6x4 receiving label is 6x4 inches");
        Check(document.Objects.Count == 15, $"6x4 receiving label has 15 objects ({document.Objects.Count})");
        Check(document.Form?.Fields.Count == 7, $"6x4 receiving form has 7 fields ({document.Form?.Fields.Count})");
        Check(document.Variables.Count >= 14, $"6x4 receiving label exposes variables ({document.Variables.Count})");
        Check(document.Variables.All(static v => !v.Name.Contains('{') && !v.Name.StartsWith("if", StringComparison.OrdinalIgnoreCase)),
            "6x4 receiving label keeps expressions out of the variable names");
        Check(document.DataSources.Any(static s => s.Query.Contains("receiving_label_data")),
            "6x4 receiving label queries receiving_label_data");
        Check(document.LabelViewVersion?.Contains("LABELVIEW 2022", StringComparison.Ordinal) == true,
            "6x4 receiving label reports LABELVIEW 2022");

        var quantity = document.Objects.FirstOrDefault(static o => o.Name == "QuantityText");
        Check(quantity is not null, "6x4 receiving label has QuantityText");
        if (quantity is not null)
        {
            Check(quantity.Content == "Quantity: 1250", $"QuantityText content ({quantity.Content})");
            Check(quantity.Variable == "QuantityFormula", $"QuantityText variable ({quantity.Variable})");
            Check(Box(quantity.Box) == "310,3764,14930,4625", $"QuantityText box ({Box(quantity.Box)})");
        }

        var rotated = document.Objects.FirstOrDefault(static o => o.Name == "QFCode - DONT DELETE");
        Check(rotated is not null && rotated.RotationDegrees == 90, "QFCode is rotated 90 degrees");
        if (rotated is not null)
        {
            Check(Box(rotated.Box) == "14577,282,15014,2256", $"QFCode box ({Box(rotated.Box)})");
        }

        var poText = document.Objects.FirstOrDefault(static o => o.Name == "POText");
        Check(poText?.Variable == "PONumber", "POText binds PONumber");
        Check(poText?.FormulaExpression?.Contains("{POFiller}", StringComparison.Ordinal) == true,
            $"POText formula resolves ({poText?.FormulaExpression})");

        var filler = document.Formulas.FirstOrDefault(static f => f.Name == "POFiller");
        Check(filler?.Expression?.Contains("\"PO-\"", StringComparison.Ordinal) == true,
            $"POFiller adds the PO- prefix ({filler?.Expression})");

        var image = document.Objects.FirstOrDefault(static o => o.Kind == "image");
        Check(image?.ImagePath?.EndsWith(".png", StringComparison.OrdinalIgnoreCase) == true,
            "logo image path captured");

        var line = document.Objects.FirstOrDefault(static o => o.Kind == "line");
        Check(line is not null && Math.Abs(line.Box.Height - 50) < 1, "separator line captured with 50-unit thickness");
    }

    private static void CheckEightByEleven(Dictionary<string, LabelDocument> documents)
    {
        if (!documents.TryGetValue("Expo - Dunnage Label App ver 1.0.lbl", out var document))
        {
            Check(false, "8.5x11 dunnage label was parsed");
            return;
        }

        Check(document.Size.Width == 27940 && document.Size.Height == 21590,
            $"8.5x11 dunnage label is 27940x21590 ({document.Size.Width}x{document.Size.Height})");
        Check(document.Size.WidthInches == 11 && document.Size.HeightInches == 8.5,
            "8.5x11 dunnage label is 11x8.5 inches");
        Check(document.Objects.Any(static o => o.Kind is "text" or "barcode" && o.Variable is not null),
            "8.5x11 dunnage label binds objects to variables");

        var poVariable = document.Variables.FirstOrDefault(static v => v.Name == "po_number");
        Check(poVariable?.Samples.Contains("Customer Supplied") == true,
            "8.5x11 dunnage po_number keeps the raw value (Customer Supplied)");
        Check(poVariable?.Formulas.Any(static f => f.Name == "POFiller") == true,
            "8.5x11 dunnage declares POFiller");

        var poObject = document.Objects.FirstOrDefault(static o => o.Name == "PO Textbox");
        Check(poObject?.FormulaExpression is not null
              && poObject.FormulaExpression.Contains("\"PO Number: \"", StringComparison.Ordinal),
            $"8.5x11 dunnage PO Textbox resolves its expression ({poObject?.FormulaExpression})");
        Check(poObject?.InputSamples.Any(static s => s.Contains("Customer Supplied", StringComparison.Ordinal)) == true,
            "8.5x11 dunnage PO Textbox exposes the raw input sample");
        Check(document.Formulas.Count >= 30,
            $"8.5x11 dunnage exposes every formula ({document.Formulas.Count})");
    }

    /// <summary>
    /// The committed labels use two media only: the "Mini" labels print on 6 x 4 in landscape and
    /// the rest on 11 x 8.5 in landscape. Pinning both keeps a size-decode regression visible.
    /// </summary>
    private static void CheckLabelFamilies(Dictionary<string, LabelDocument> documents)
    {
        foreach (var (name, document) in documents)
        {
            var mini = name.Contains("Mini", StringComparison.Ordinal);
            var width = mini ? 15240 : 27940;
            var height = mini ? 10160 : 21590;

            Check(document.Size.Width == width && document.Size.Height == height,
                $"{name}: {(mini ? "6x4" : "11x8.5")} landscape media ({document.Size.Width}x{document.Size.Height})");
        }
    }

    /// <summary>
    /// The expressions the parser used to leave unassigned. Each is pinned to the formula whose
    /// design-time samples prove the pairing, so a regression in the scoring shows up here.
    /// </summary>
    private static void CheckFormulaAttribution(Dictionary<string, LabelDocument> documents)
    {
        var miniReceiving = documents["Expo - Mini RECV Label - App ver. 1.0.lbl"];
        var rck25 = Expression(miniReceiving, "RCK25Formula");
        Check(rck25?.Contains("This MUST be transfered to WC in Visual", StringComparison.Ordinal) == true,
            $"mini receiving RCK25 warning is attributed ({rck25})");
        Check(Expression(miniReceiving, "PONumber")?.Contains("PO Number: ", StringComparison.Ordinal) == true
              && Expression(miniReceiving, "POFiller")?.Contains("PO Number: ", StringComparison.Ordinal) == false,
            "mini receiving separates the PO caption from the PO filler");

        var dunnage = documents["Expo - Dunnage Label App ver 1.0.lbl"];
        Check(Expression(dunnage, "PONumber") == "\"PO Number: \" & {POFiller}",
            $"8.5x11 dunnage PONumber owns the caption expression ({Expression(dunnage, "PONumber")})");
        Check(Expression(dunnage, "POFiller")?.Contains("\"PO-\"", StringComparison.Ordinal) == true,
            "8.5x11 dunnage POFiller keeps the prefix expression");

        var miniDunnage = documents["Expo - Mini Dunnage Label App ver 1.0.lbl"];
        Check(Expression(miniDunnage, "SpecHeaderFormula")?.Contains("Package Contents", StringComparison.Ordinal) == true,
            $"mini dunnage spec header is attributed ({Expression(miniDunnage, "SpecHeaderFormula")})");

        var master = documents["Expo - Receiving Master Label App ver 1.0.lbl"];
        Check(Expression(master, "PartID")?.Contains("{part_id}", StringComparison.Ordinal) == true,
            $"master label PartID is attributed ({Expression(master, "PartID")})");
    }

    private static string? Expression(LabelDocument document, string formulaName)
        => document.Formulas.FirstOrDefault(f => f.Name == formulaName)?.Expression;

    /// <summary>
    /// The mock renderer must evaluate the same formula chain the label prints, and every label must
    /// produce a variant image with content on it.
    /// </summary>
    private static void CheckMockRendering(Dictionary<string, LabelDocument> documents)
    {
        var dunnage = documents["Expo - Dunnage Label App ver 1.0.lbl"];
        var poContext = new EvaluationContext(
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["po_number"] = "Customer Supplied" },
            dunnage.Formulas);
        Check(poContext.Resolve("POFiller") == "PO-Customer Supplied",
            $"mock renderer prefixes a supplied PO ({poContext.Resolve("POFiller")})");
        Check(poContext.Resolve("PONumber") == "PO Number: PO-Customer Supplied",
            $"mock renderer captions the PO ({poContext.Resolve("PONumber")})");

        var miniReceiving = documents["Expo - Mini RECV Label - App ver. 1.0.lbl"];
        var rckContext = new EvaluationContext(
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["part_id"] = "RCK25", ["heat"] = "A12345" },
            miniReceiving.Formulas);
        Check(rckContext.Resolve("RCK25Formula").Contains("This MUST be transfered", StringComparison.Ordinal),
            $"mock renderer prints the RCK25 warning ({rckContext.Resolve("RCK25Formula")})");
        Check(rckContext.Resolve("HeatFormula").Length == 0,
            "mock renderer hides the heat line on an RCK25 part");

        // A caption that spells a variable name ("Quantity") belongs to the control that prints it,
        // and a caption whose flag is set must survive into the default render.
        var volvo = documents["Expo - Volvo Label App ver 1.1.lbl"];
        var volvoCaption = volvo.Objects.FirstOrDefault(static o => o.Name == "Quantity/WeightLabel");
        Check(volvoCaption is { Variable: null or "", Content: "Quantity" },
            $"volvo quantity caption keeps its own text ({volvoCaption?.Content}, variable '{volvoCaption?.Variable}')");

        var receiving = documents["Expo - Receiving Label App ver 1.1.lbl"];
        var receivingCaption = receiving.Objects.FirstOrDefault(static o => o.Name == "Quantity/WeightLabel");
        Check(receivingCaption?.FormulaExpression?.Contains("Quantity / Weight", StringComparison.Ordinal) == true,
            $"receiving quantity caption carries its own flag expression ({receivingCaption?.FormulaExpression})");

        foreach (var (name, document) in documents)
        {
            var bytes = File.ReadAllBytes(document.SourcePath);
            var preview = ThumbnailPreview.TryExtract(TrySummary(bytes)) ?? LabelViewReader.ReadPreview(bytes);
            var context = new EvaluationContext(MockData.ForDocument(document), document.Formulas);
            var (width, height, rgb) = LabelRenderer.Render(document, context, name, preview, out _);
            var ink = rgb.Count(static b => b < 128);
            Check(width > 100 && height > 100 && ink > 2000,
                $"{name}: mock render draws content ({width}x{height}, {ink} dark pixels)");

            var variants = PrintVariants.Discover(document, MockData.ForDocument(document));
            Check(variants.Count >= 1 && variants[0].Name == "Default",
                $"{name}: print variants start at Default ({variants.Count} variants)");

            // The caption only prints when its flag is set, and the default mock values have to pick
            // that branch; the header has no text at all, so its design ink must survive untouched.
            if (name.StartsWith("Expo - Receiving Label App", StringComparison.Ordinal))
            {
                Check(InkIn(rgb, width, document, "Quantity/WeightLabel") > 0,
                    "receiving label default render prints the Quantity / Weight caption");
            }

            if (name.StartsWith("Expo - Volvo Label App", StringComparison.Ordinal))
            {
                Check(InkIn(rgb, width, document, "NormalLabel") > 0,
                    "volvo label keeps the company header the parser cannot read");
            }
        }
    }

    /// <summary>Dark pixels inside one control's frame in a rendered image.</summary>
    private static int InkIn(byte[] rgb, int width, LabelDocument document, string objectName)
    {
        var item = document.Objects.FirstOrDefault(o => o.Name == objectName);
        if (item is null)
        {
            return 0;
        }

        var preview = ThumbnailPreview.TryExtract(TrySummary(File.ReadAllBytes(document.SourcePath)))
                      ?? LabelViewReader.ReadPreview(File.ReadAllBytes(document.SourcePath));
        var scaleX = (double)width / document.Size.Width;
        var scaleY = (double)(preview?.Height ?? 0) / document.Size.Height;

        var left = (int)Math.Floor(item.Box.Left * scaleX);
        var top = (int)Math.Floor(item.Box.Top * scaleY);
        var right = (int)Math.Ceiling(item.Box.Right * scaleX);
        var bottom = (int)Math.Ceiling(item.Box.Bottom * scaleY);

        var count = 0;
        for (var y = Math.Max(0, top); y < bottom; y++)
        {
            for (var x = Math.Max(0, left); x < right; x++)
            {
                var pixel = ((y * width) + x) * 3;
                if (pixel + 2 < rgb.Length && rgb[pixel] < 128 && rgb[pixel + 1] < 128 && rgb[pixel + 2] < 128)
                {
                    count++;
                }
            }
        }

        return count;
    }

    private static string Box(LabelBox box)
        => $"{box.Left:0},{box.Top:0},{box.Right:0},{box.Bottom:0}";

    private static byte[] TrySummary(byte[] bytes)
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

    private static void Check(bool condition, string description)
    {
        if (condition)
        {
            s_passed++;
            Console.WriteLine($"  pass  {description}");
        }
        else
        {
            s_failed++;
            Console.WriteLine($"  FAIL  {description}");
        }
    }
}
