using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.Labels.Blank;

/// <summary>
/// Draws a writable blank version of a label layout: captions and logos stay, and a rule replaces each
/// value field so the operator can fill it in when the system is down.
/// </summary>
public static class Label_BlankTemplate
{
    private const string Revision = "QF840-3-1 Rev. B.";
    private const string CompanyName = "Manitowoc Tool and Manufacturing";
    private const double WritingLineThickness = 0.5;

    private static readonly Color s_requiredNoteColour = Color.FromArgb(185, 40, 40);

    private static readonly Model_LabelPage s_sheetPage = new(279.4, 215.9);
    private static readonly Model_LabelPage s_miniPage = new(152.4, 101.6);

    public static string LogoPath { get; } =
        Path.Combine(AppContext.BaseDirectory, "Assets", "MTMLogoTransparent.png");

    public static Model_LabelLayout Create(
        Model_BlankLabelTypeDefinition definition,
        string? logoPath = null
    )
    {
        ArgumentNullException.ThrowIfNull(definition);

        var logo = logoPath ?? LogoPath;

        return definition.Kind switch
        {
            Enum_BlankLabelType.ReceivingMini => BuildReceivingMini(definition, logo),
            Enum_BlankLabelType.Master => BuildMaster(definition, logo),
            Enum_BlankLabelType.Dunnage => BuildDunnage(definition, logo),
            Enum_BlankLabelType.DunnageMini => BuildDunnageMini(definition, logo),
            Enum_BlankLabelType.Volvo => BuildVolvo(definition, logo),
            _ => BuildReceiving(definition, logo),
        };
    }

    public static IReadOnlyList<Model_LabelLayout> BuildLayouts(
        Model_BlankLabelTypeDefinition definition,
        int labelCount,
        string? logoPath = null
    )
    {
        ArgumentNullException.ThrowIfNull(definition);

        var layout = Create(definition, logoPath);
        var count = Math.Clamp(labelCount, 1, int.MaxValue);

        return Enumerable.Repeat(layout, count).ToArray();
    }

    private static string Title(Model_BlankLabelTypeDefinition definition) =>
        $"{definition.DisplayName} Label";

    private static Model_LabelLayout BuildReceiving(
        Model_BlankLabelTypeDefinition definition,
        string logo
    )
    {
        var elements = new List<Model_LabelElement>
        {
            Image("LeftLogo", 0.0, 12.7, 50.8, 38.1, logo),
            Image("RightLogo", 228.5, 12.6, 279.3, 38.0, logo),
            Text("RevisionNumberLabel", 140.4, 0.0, 279.3, 11.7, 2.71, Enum_LabelAlignment.Right, Revision),
            Text("NormalLabelHeader", 50.4, 11.7, 228.1, 25.3, 8.14, Enum_LabelAlignment.Center, CompanyName),
            Text("NormalLabelTagText", 50.4, 25.3, 228.1, 38.9, 8.68, Enum_LabelAlignment.Center, Title(definition)),
            Caption("MaterialIDLabel", 12.0, 46.5, 263.6, 58.0, 8.41, "Material ID"),
            Line("PartIdLine", 12.0, 91.1, 263.6),
            Caption("QuantityLabel", 12.0, 99.8, 263.6, 109.2, 8.41, "Quantity"),
            Line("QuantityLine", 12.0, 139.4, 263.6),
            Line("Line2", 0.0, 152.3, 279.4),
            Block("LowerDivider", 138.6, 154.2, 139.1, 208.8),
        };

        AddField(elements, "TransactionDate", 12.0, 158.5, 134.0, 172.1, "Transaction Date:", Enum_LabelAlignment.Left, 4.2, captionBold: true);
        AddField(elements, "PoNumber", 12.0, 177.3, 134.0, 190.1, "PO Number:", Enum_LabelAlignment.Left, 4.2, captionBold: true);
        AddField(elements, "LotHeat", 12.0, 195.3, 134.0, 208.1, "Lot/Heat:", Enum_LabelAlignment.Left, 4.2, captionBold: true);

        elements.Add(Text("EmployeeNumberLabel", 142.0, 156.0, 263.6, 172.0, 9.8, Enum_LabelAlignment.Left, "Employee Number:", bold: true));
        elements.Add(Line("EmployeeNumberLine", 143.5, 192.3, 263.6));
        elements.Add(Text("EmployeeNumberNote", 143.5, 194.6, 263.6, 201.6, 2.5, Enum_LabelAlignment.Center, "Required: Enter the employee # completing this label.", italic: true, colour: s_requiredNoteColour));

        return new Model_LabelLayout(Title(definition), s_sheetPage, elements);
    }

    private static Model_LabelLayout BuildReceivingMini(
        Model_BlankLabelTypeDefinition definition,
        string logo
    )
    {
        var elements = new List<Model_LabelElement>
        {
            Image("Logo", 120.47, 84.1, 150.19, 100.31, logo),
            Text("Text9", 6.4, 2.8, 146.0, 23.5, 7.2, Enum_LabelAlignment.Center, Title(definition), bold: true),
            Caption("QuantityLabel", 3.1, 28.5, 149.3, 34.5, 3.2, "Quantity / Weight", Enum_LabelAlignment.Left),
            Line("QuantityLine", 3.1, 43.0, 149.3),
            Caption("PoNumberLabel", 3.1, 46.0, 149.3, 52.0, 3.2, "PO Number", Enum_LabelAlignment.Left),
            Line("PoNumberLine", 3.1, 57.0, 149.3),
            Caption("LotNumberLabel", 3.1, 59.5, 149.3, 65.5, 3.2, "Lot / Heat", Enum_LabelAlignment.Left),
            Line("LotNumberLine", 3.1, 70.0, 149.3),
            Caption("DescriptionLabel", 3.1, 72.5, 149.3, 78.5, 3.2, "Description", Enum_LabelAlignment.Left),
            Line("DescriptionLine", 3.1, 81.0, 149.3),
            Line("LowLine", 0.0, 82.8, 152.4),
        };

        AddInlineField(elements, "Date", 2.5, 27.0, 27.0, 60.0, 84.0, 89.0, "Date");
        AddInlineField(elements, "Vendor", 2.5, 27.0, 27.0, 60.0, 89.5, 94.5, "Vendor");
        AddInlineField(elements, "Packages", 2.5, 27.0, 27.0, 60.0, 95.0, 100.8, "Packages");
        AddInlineField(elements, "Location", 63.0, 92.0, 92.0, 120.0, 84.0, 89.0, "Location");
        AddInlineField(elements, "Employee", 63.0, 92.0, 92.0, 120.0, 89.5, 94.5, "Employee");
        AddInlineField(elements, "LabelNumber", 63.0, 92.0, 92.0, 120.0, 95.0, 100.8, "Label Number");

        return new Model_LabelLayout(Title(definition), s_miniPage, elements);
    }

    private static Model_LabelLayout BuildMaster(
        Model_BlankLabelTypeDefinition definition,
        string logo
    )
    {
        var elements = new List<Model_LabelElement>
        {
            Image("Image1", 0.0, 12.7, 50.8, 38.1, logo),
            Image("WeldImage", 228.47, 12.6, 279.27, 38.0, logo),
            Text("RevisionNumberLabel", 140.41, 0.0, 279.27, 11.73, 2.72, Enum_LabelAlignment.Right, Revision),
            Text("NormalLabelHeader", 50.8, 11.7, 228.1, 25.3, 8.14, Enum_LabelAlignment.Center, CompanyName),
            Text("NormalLabelTagText", 50.8, 25.3, 228.1, 42.0, 8.2, Enum_LabelAlignment.Center, Title(definition), bold: true),
            Caption("MaterialIDLabel", 5.49, 51.79, 209.05, 62.31, 8.43, "Part ID"),
            Line("PartIdLine", 5.49, 99.5, 209.05),
            Caption("Quantity/WeightLabel", 5.49, 117.5, 209.05, 128.02, 8.43, "Quantity / Weight"),
            Line("QuantityLine", 5.49, 164.5, 209.05),
            Line("Line2", 0.0, 174.24, 279.4),
        };

        AddField(elements, "CreatedOn", 5.49, 175.34, 138.84, 188.04, "Created On", Enum_LabelAlignment.Left);
        AddField(elements, "PoNumber", 5.49, 188.04, 138.84, 200.74, "PO Number", Enum_LabelAlignment.Left);
        AddField(elements, "Packages", 5.49, 200.74, 173.77, 213.44, "Packages", Enum_LabelAlignment.Left);
        AddField(elements, "CreatedBy", 172.69, 175.34, 272.13, 188.04, "Created By", Enum_LabelAlignment.Right);
        AddField(elements, "Operator", 172.69, 188.04, 272.13, 200.74, "Operator", Enum_LabelAlignment.Right);
        AddField(elements, "Vendor", 172.69, 200.74, 272.13, 213.44, "Vendor", Enum_LabelAlignment.Right);

        return new Model_LabelLayout(Title(definition), s_sheetPage, elements);
    }

    private static Model_LabelLayout BuildDunnage(
        Model_BlankLabelTypeDefinition definition,
        string logo
    )
    {
        var elements = new List<Model_LabelElement>
        {
            Image("Image1", 0.0, 12.7, 50.8, 38.1, logo),
            Image("WeldImage", 228.47, 12.6, 279.27, 38.0, logo),
            Text("NormalLabelHeader", 50.8, 11.76, 228.47, 25.32, 8.16, Enum_LabelAlignment.Center, CompanyName),
            Text("NormalLabelTagText", 50.01, 25.3, 227.68, 50.93, 8.68, Enum_LabelAlignment.Center, Title(definition)),
            Caption("PartIdLabel", 5.0, 57.0, 274.0, 70.0, 8.4, "Part ID"),
            Line("PartIdLine", 5.0, 111.0, 274.0),
            Line("Line3", 0.0, 114.68, 279.4),
            Caption("QuantityLabel", 5.0, 118.0, 274.0, 129.0, 6.5, "Quantity"),
            Line("QuantityLine", 5.0, 148.5, 274.0),
            Line("Line1", 0.0, 150.5, 279.4),
            Caption("InventoryStatusLabel", 5.0, 153.0, 274.0, 161.8, 5.5, "Inventory Status"),
            Line("InventoryStatusLine", 5.0, 165.4, 274.0),
            Line("Line2", 0.0, 166.7, 279.4),
            Block("Line5", 140.56, 166.9, 141.06, 215.9),
        };

        for (var index = 0; index < 4; index++)
        {
            var top = 170.59 + (index * 10.62);
            AddField(elements, $"Custom{index + 1}", 4.45, top, 134.42, top + 9.3, $"Custom {index + 1}", Enum_LabelAlignment.Left, 3.5);
        }

        var rightCaptions = (string[])["PO Number", "Date", "Created By", "Label Number"];
        for (var index = 0; index < rightCaptions.Length; index++)
        {
            var top = 170.59 + (index * 10.62);
            AddField(elements, $"RightField{index + 1}", 143.08, top, 273.05, top + 9.3, rightCaptions[index], Enum_LabelAlignment.Left, 3.5);
        }

        return new Model_LabelLayout(Title(definition), s_sheetPage, elements);
    }

    private static Model_LabelLayout BuildDunnageMini(
        Model_BlankLabelTypeDefinition definition,
        string logo
    )
    {
        var elements = new List<Model_LabelElement>
        {
            Image("Image2", 3.2, 5.08, 27.58, 17.78, logo),
            Image("Image1", 125.12, 5.08, 149.5, 17.78, logo),
            Text("HeaderText", 27.58, 2.54, 125.12, 14.5, 4.0, Enum_LabelAlignment.Center, Title(definition), bold: true),
            Caption("PoNumberLabel", 6.35, 14.5, 146.05, 19.5, 2.6, "PO Number"),
            Line("PoNumberLine", 6.35, 21.8, 146.05),
            Line("Line1", 0.0, 22.86, 152.4),
            Caption("SpecificationsLabel", 0.0, 23.5, 152.4, 29.8, 3.4, "Specifications"),
            Line("Line3", 0.0, 30.48, 152.4),
        };

        for (var index = 0; index < 4; index++)
        {
            var top = 33.12 + (index * 10.55);
            AddField(elements, $"Custom{index + 1}", 6.35, top, 149.5, top + 8.4, $"Custom {index + 1}", Enum_LabelAlignment.Left, 2.6);
        }

        elements.Add(Line("Line4", 0.0, 74.35, 152.4));
        AddField(elements, "InventoryStatus", 6.35, 74.8, 149.5, 82.3, "Inventory Status", Enum_LabelAlignment.Left, 2.6);
        elements.Add(Line("Line2", 0.0, 82.55, 152.4));

        AddInlineField(elements, "Location", 5.08, 27.0, 27.0, 75.31, 84.53, 89.33, "Location", 2.4);
        AddInlineField(elements, "Quantity", 5.08, 27.0, 27.0, 75.31, 90.1, 98.0, "Quantity", 2.4);
        AddInlineField(elements, "Employee", 78.23, 103.5, 103.5, 148.46, 84.53, 89.33, "Employee", 2.2);
        AddInlineField(elements, "Date", 78.23, 103.5, 103.5, 148.46, 89.6, 94.0, "Date", 2.2);
        AddInlineField(elements, "LabelNumber", 78.23, 103.5, 103.5, 148.46, 94.6, 98.8, "Label Number", 2.2);

        return new Model_LabelLayout(Title(definition), s_miniPage, elements);
    }

    private static Model_LabelLayout BuildVolvo(
        Model_BlankLabelTypeDefinition definition,
        string logo
    )
    {
        var elements = new List<Model_LabelElement>
        {
            Image("Image1", 0.0, 12.7, 50.8, 38.1, logo),
            Image("Image2", 228.47, 12.7, 279.27, 38.1, logo),
            Text("NormalLabel", 50.8, 11.84, 228.47, 25.4, 8.14, Enum_LabelAlignment.Center, CompanyName),
            Text("PartTypeTextbox", 50.01, 25.4, 227.68, 38.96, 8.68, Enum_LabelAlignment.Center, Title(definition)),
            Text("RevisionNumberLabel", 241.96, 3.4, 273.92, 7.59, 2.71, Enum_LabelAlignment.Left, Revision),
            Caption("MaterialIDLabel", 5.44, 45.42, 209.0, 55.94, 8.41, "Dunnage ID"),
            Line("PartIdLine", 5.44, 98.0, 209.0),
            Caption("Quantity/WeightLabel", 5.44, 105.46, 209.0, 115.98, 8.14, "Quantity"),
            Line("QuantityLine", 5.44, 158.0, 209.0),
            Line("Line2", 0.0, 174.24, 279.4),
        };

        AddField(elements, "Description", 2.57, 176.45, 272.11, 188.92, "Description", Enum_LabelAlignment.Left);
        AddField(elements, "Date", 2.57, 189.84, 135.92, 202.31, "Date", Enum_LabelAlignment.Left);
        AddField(elements, "ReceivedBy", 170.64, 189.84, 272.11, 202.31, "Received By", Enum_LabelAlignment.Right);
        AddField(elements, "LabelNumber", 2.57, 200.99, 272.11, 213.46, "Label Number", Enum_LabelAlignment.Center);

        return new Model_LabelLayout(Title(definition), s_sheetPage, elements);
    }

    private static void AddField(
        List<Model_LabelElement> elements,
        string name,
        double left,
        double top,
        double right,
        double bottom,
        string caption,
        Enum_LabelAlignment alignment,
        double captionCapHeight = 4.5,
        bool captionBold = false
    )
    {
        var captionBottom = Math.Min(bottom - 2.0, top + captionCapHeight + 0.4);
        elements.Add(Text($"{name}Label", left, top, right, captionBottom, captionCapHeight, alignment, caption, bold: captionBold));
        elements.Add(Line($"{name}Line", left, bottom - 1.2, right));
    }

    private static void AddInlineField(
        List<Model_LabelElement> elements,
        string name,
        double captionLeft,
        double captionRight,
        double lineLeft,
        double right,
        double top,
        double bottom,
        string caption,
        double captionCapHeight = 2.6
    )
    {
        elements.Add(Text($"{name}Label", captionLeft, top, captionRight, bottom - 1.5, captionCapHeight, Enum_LabelAlignment.Left, caption));
        elements.Add(Line($"{name}Line", lineLeft, bottom - 1.5, right, 0.4));
    }

    private static Model_LabelTextElement Caption(
        string name,
        double left,
        double top,
        double right,
        double bottom,
        double capHeight,
        string text,
        Enum_LabelAlignment alignment = Enum_LabelAlignment.Center
    ) => Text(name, left, top, right, bottom, capHeight, alignment, text, underline: true);

    private static Model_LabelTextElement Text(
        string name,
        double left,
        double top,
        double right,
        double bottom,
        double capHeight,
        Enum_LabelAlignment alignment,
        string text,
        bool bold = false,
        bool underline = false,
        bool italic = false,
        Color? colour = null
    ) =>
        new()
        {
            Name = name,
            LeftMillimeters = left,
            TopMillimeters = top,
            RightMillimeters = right,
            BottomMillimeters = bottom,
            Text = text,
            Style = new Model_LabelTextStyle
            {
                CapHeightMillimeters = capHeight,
                Alignment = alignment,
                Bold = bold,
                Underlined = underline,
                Italic = italic,
                Colour = colour ?? Color.Black,
            },
        };

    private static Model_LabelLineElement Line(
        string name,
        double left,
        double top,
        double right,
        double thickness = WritingLineThickness
    ) => Block(name, left, top, right, top + Math.Max(0.05, thickness));

    private static Model_LabelLineElement Block(
        string name,
        double left,
        double top,
        double right,
        double bottom
    ) =>
        new()
        {
            Name = name,
            LeftMillimeters = left,
            TopMillimeters = top,
            RightMillimeters = right,
            BottomMillimeters = bottom,
        };

    private static Model_LabelImageElement Image(
        string name,
        double left,
        double top,
        double right,
        double bottom,
        string imagePath
    ) =>
        new()
        {
            Name = name,
            LeftMillimeters = left,
            TopMillimeters = top,
            RightMillimeters = right,
            BottomMillimeters = bottom,
            ImagePath = imagePath,
        };
}
