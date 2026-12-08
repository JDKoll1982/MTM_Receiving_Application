namespace LabelViewParser.LabelView;

/// <summary>
/// A rectangle in the label's native unit. LABELVIEW 2022 writes geometry in hundredths of a
/// millimetre, so 15240 = 152.4 mm = 6 inches.
/// </summary>
public readonly record struct LabelBox(double Left, double Top, double Right, double Bottom)
{
    public double Width => Right - Left;

    public double Height => Bottom - Top;

    public double CenterX => (Left + Right) / 2;

    public double CenterY => (Top + Bottom) / 2;

    public double LeftMillimeters => Left / 100.0;

    public double TopMillimeters => Top / 100.0;

    public double WidthMillimeters => Width / 100.0;

    public double HeightMillimeters => Height / 100.0;

    public double RightMillimeters => Right / 100.0;

    public double BottomMillimeters => Bottom / 100.0;

    public bool IsInside(LabelBox bounds, double tolerance = 50)
        => Left >= bounds.Left - tolerance
           && Top >= bounds.Top - tolerance
           && Right <= bounds.Right + tolerance
           && Bottom <= bounds.Bottom + tolerance;
}

public sealed record LabelSize(int Width, int Height)
{
    public double WidthMillimeters => Width / 100.0;

    public double HeightMillimeters => Height / 100.0;

    public double WidthInches => Width / 2540.0;

    public double HeightInches => Height / 2540.0;

    public LabelBox Bounds => new(0, 0, Width, Height);
}

public sealed record LabelPrinter(string? Name, string? Driver, string? Address);

public sealed record LabelDataSource(string Name, string ConnectionString, string Query);

public sealed record LabelFormula(
    string Name,
    string? Expression,
    IReadOnlyList<string> Samples,
    IReadOnlyList<string> References,
    string? Variable);

public sealed record LabelVariable(
    string Name,
    string? Formula,
    IReadOnlyList<string> Samples,
    IReadOnlyList<LabelFormula> Formulas);

public sealed record LabelFormField(
    string Name,
    string? Label,
    string? Variable,
    string Element,
    int TabIndex,
    double? Left,
    double? Top,
    double? Width,
    double? Height);

public sealed record LabelForm(
    string? Title,
    double Width,
    double Height,
    string? FontName,
    double? FontSize,
    IReadOnlyList<LabelFormField> Fields);

public sealed record LabelObject(
    string Name,
    string Kind,
    string? Content,
    string? Variable,
    string? ImagePath,
    int RotationDegrees,
    string HorizontalAlignment,
    bool VerticallyCentered,
    LabelBox Box,
    LabelBox? ReferenceCorners,
    string? FormulaExpression,
    IReadOnlyList<string> FormulaReferences,
    IReadOnlyList<string> InputSamples);

public sealed record LabelDocument(
    string SourcePath,
    string? LabelViewVersion,
    LabelSize Size,
    LabelPrinter? Printer,
    IReadOnlyList<LabelDataSource> DataSources,
    IReadOnlyList<LabelVariable> Variables,
    IReadOnlyList<LabelFormula> Formulas,
    LabelForm? Form,
    IReadOnlyList<LabelObject> Objects,
    string? FontFamily);
