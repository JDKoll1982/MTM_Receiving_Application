using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using MTM_Receiving_Application.Module_LabelPrinting.Helpers;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;

namespace MTM_Receiving_Application.Module_LabelPrinting.Labels.Message;

/// <summary>
/// The MTM message label, redesigned from the LABELVIEW <c>Misc - 6 x 9 Message ver. 1.0</c> label with
/// the MTM logo header, bold message type and a footer that stays inside the printable area.
/// </summary>
/// <remarks>
/// A 6 x 4 inch landscape tag carrying one large message line, two half-height message lines, or the
/// source label's CO / Work Order caption with the number on the second line. The optional footer
/// carries the box count on the left and, on the right, either an Attention note or a validated
/// PO Number with its vendor name.
/// </remarks>
public static class Label_MessageTemplate
{
    /// <summary>The label this template prints, as named in the catalogue.</summary>
    public const string LabelName = "MTM Message Label";

    /// <summary>This label's stable key. It uses the shared mini-labels print type so its printer setup matches every other 6 x 4 inch label.</summary>
    public const string LabelKey = "Message";

    /// <summary>The width of the tag, in millimetres.</summary>
    public const double PageWidthMillimeters = 152.4;

    /// <summary>The height of the tag, in millimetres.</summary>
    public const double PageHeightMillimeters = 101.6;

    /// <summary>The company logo the label draws in the header.</summary>
    public static string LogoPath { get; } =
        Path.Combine(AppContext.BaseDirectory, "Assets", "MTMLogoTransparent.png");

    private const string HeaderCaption = "MATERIAL TAG";

    private const string OfferCaption = "CO Number";

    private const string WorkOrderCaption = "Work Order Number";

    private const double LeftEdge = 6.0;

    private const double RightEdge = 146.4;

    private const double HeaderTop = 3.6;

    private const double LogoRight = 31.0;

    private const double LogoBottom = 16.7;

    private const double HeaderRuleTop = 19.6;

    private const double HeaderRuleBottom = 20.3;

    private const double HeaderCapHeight = 6.5;

    private const double MessageFrameTop = 23.5;

    private const double MessageFrameBottom = 80.5;

    private const double FrameThickness = 0.4;

    private const double MessageTextLeft = 10.0;

    private const double MessageTextRight = 142.4;

    private const double MessageTextTop = 26.0;

    private const double MessageTextBottom = 78.0;

    private const double LargeMessageCapHeight = 24.0;

    private const double TwoLineCapHeight = 13.0;

    private const double CaptionCapHeight = 9.0;

    private const double NumberCapHeight = 16.0;

    private const double FooterRuleTop = 82.4;

    private const double FooterRuleBottom = 83.0;

    private const double FooterTop = 84.2;

    private const double FooterBottom = 95.8;

    private const double FooterCapHeight = 4.2;

    private const double FooterSplitCapHeight = 3.6;

    private const double FooterSplitTopBottom = 89.5;

    private const double FooterSplitVendorTop = 90.3;

    private const double FooterDividerLeft = 78.0;

    private const double FooterDividerRight = 78.4;

    private const double FooterBoxRight = 76.0;

    private const double FooterAttentionLeft = 80.4;

    /// <summary>The 6 x 4 inch tag, landscape.</summary>
    public static Model_LabelPage Page { get; } =
        new(PageWidthMillimeters, PageHeightMillimeters);

    /// <summary>
    /// Builds the label for one message label in a run.
    /// </summary>
    /// <param name="content">The message, footer inputs and label position.</param>
    /// <param name="logoPath">
    /// The company logo to draw; the deployed asset when omitted, which lets a caller render the label
    /// where that asset is not on disk.
    /// </param>
    /// <returns>The label, ready to draw.</returns>
    /// <exception cref="ArgumentNullException">The content is missing.</exception>
    public static Model_LabelLayout Create(Model_MessageLabelContent content, string? logoPath = null)
    {
        ArgumentNullException.ThrowIfNull(content);

        var logo = logoPath ?? LogoPath;
        var line1 = Clean(content.Line1);
        var line2 = Clean(content.Line2);
        var caption = ResolveCaption(line1);
        var boxText = BuildBoxText(content);
        var (bottomLine, vendorLine) = BuildBottomText(content);

        var elements = new List<Model_LabelElement>
        {
            Image("Image1", LeftEdge, HeaderTop, LogoRight, LogoBottom, logo),
            Text(
                "HeaderText",
                60.0,
                HeaderTop,
                RightEdge,
                LogoBottom,
                HeaderCapHeight,
                Enum_LabelAlignment.Right,
                HeaderCaption
            ),
            Rule("HeaderRule", LeftEdge, HeaderRuleTop, RightEdge, HeaderRuleBottom),
            Rule("MessageFrameTop", LeftEdge, MessageFrameTop, RightEdge, MessageFrameTop + FrameThickness),
            Rule(
                "MessageFrameBottom",
                LeftEdge,
                MessageFrameBottom - FrameThickness,
                RightEdge,
                MessageFrameBottom
            ),
            Rule(
                "MessageFrameLeft",
                LeftEdge,
                MessageFrameTop,
                LeftEdge + FrameThickness,
                MessageFrameBottom
            ),
            Rule(
                "MessageFrameRight",
                RightEdge - FrameThickness,
                MessageFrameTop,
                RightEdge,
                MessageFrameBottom
            ),
        };

        if (caption.Length > 0)
        {
            AddTwoLineMessage(elements, caption, line1, CaptionCapHeight, NumberCapHeight);
        }
        else if (line2.Length > 0)
        {
            AddTwoLineMessage(elements, line1, line2, TwoLineCapHeight, TwoLineCapHeight);
        }
        else if (line1.Length > 0)
        {
            elements.Add(
                Text(
                    "MessageLargeText",
                    MessageTextLeft,
                    MessageTextTop,
                    MessageTextRight,
                    MessageTextBottom,
                    LargeMessageCapHeight,
                    Enum_LabelAlignment.Center,
                    line1
                )
            );
        }

        elements.Add(Rule("FooterRule", LeftEdge, FooterRuleTop, RightEdge, FooterRuleBottom));

        var hasBox = boxText.Length > 0;
        var hasBottom = bottomLine.Length > 0;
        var hasVendor = vendorLine.Length > 0;

        if (hasBox)
        {
            elements.Add(
                Text(
                    "BoxCountText",
                    LeftEdge,
                    FooterTop,
                    hasBottom ? FooterBoxRight : RightEdge,
                    FooterBottom,
                    FooterCapHeight,
                    Enum_LabelAlignment.Left,
                    boxText
                )
            );
        }

        var bottomLeft = hasBox ? FooterAttentionLeft : LeftEdge;

        if (hasBottom && hasVendor)
        {
            elements.Add(
                Text(
                    "BottomText",
                    bottomLeft,
                    FooterTop,
                    RightEdge,
                    FooterSplitTopBottom,
                    FooterSplitCapHeight,
                    Enum_LabelAlignment.Right,
                    bottomLine
                )
            );
            elements.Add(
                Text(
                    "VendorText",
                    bottomLeft,
                    FooterSplitVendorTop,
                    RightEdge,
                    FooterBottom,
                    FooterSplitCapHeight,
                    Enum_LabelAlignment.Right,
                    vendorLine
                )
            );
        }
        else if (hasBottom)
        {
            elements.Add(
                Text(
                    "BottomText",
                    bottomLeft,
                    FooterTop,
                    RightEdge,
                    FooterBottom,
                    FooterCapHeight,
                    Enum_LabelAlignment.Right,
                    bottomLine
                )
            );
        }

        if (hasBox && hasBottom)
        {
            elements.Add(
                Rule(
                    "FooterDivider",
                    FooterDividerLeft,
                    FooterTop,
                    FooterDividerRight,
                    FooterBottom
                )
            );
        }

        return new Model_LabelLayout(LabelName, Page, elements);
    }

    private static void AddTwoLineMessage(
        List<Model_LabelElement> elements,
        string first,
        string second,
        double firstCapHeight,
        double secondCapHeight
    )
    {
        var midpoint = MessageTextTop + ((MessageTextBottom - MessageTextTop) / 2.0);
        const double gap = 1.6;

        if (first.Length > 0)
        {
            elements.Add(
                Text(
                    "MessageLine1",
                    MessageTextLeft,
                    MessageTextTop,
                    MessageTextRight,
                    midpoint - (gap / 2.0),
                    firstCapHeight,
                    Enum_LabelAlignment.Center,
                    first
                )
            );
        }

        elements.Add(
            Rule(
                "MessageDivider",
                LeftEdge + 3.0,
                midpoint - 0.15,
                RightEdge - 3.0,
                midpoint + 0.15
            )
        );

        if (second.Length > 0)
        {
            elements.Add(
                Text(
                    "MessageLine2",
                    MessageTextLeft,
                    midpoint + (gap / 2.0),
                    MessageTextRight,
                    MessageTextBottom,
                    secondCapHeight,
                    Enum_LabelAlignment.Center,
                    second
                )
            );
        }
    }

    private static string ResolveCaption(string line1)
    {
        if (line1.Contains("CO-", StringComparison.OrdinalIgnoreCase))
        {
            return OfferCaption;
        }

        return line1.Contains("WO-", StringComparison.OrdinalIgnoreCase)
            ? WorkOrderCaption
            : string.Empty;
    }

    private static string BuildBoxText(Model_MessageLabelContent content)
    {
        if (!content.IsBoxCounted)
        {
            return string.Empty;
        }

        var boxName = Clean(content.BoxName);
        var labelNumber = Math.Max(1, content.LabelNumber);
        var totalLabels = Math.Max(labelNumber, content.TotalLabels);

        return boxName.Length > 0
            ? $"{boxName}: {labelNumber} of {totalLabels}"
            : $"Box: {labelNumber} of {totalLabels}";
    }

    private static (string Line, string Vendor) BuildBottomText(Model_MessageLabelContent content)
    {
        var value = Clean(content.BottomText);
        if (value.Length == 0)
        {
            return (string.Empty, string.Empty);
        }

        var label = Clean(content.BottomLabel);
        if (
            string.Equals(
                label,
                Helper_PrintLabelsDocumentInputs.MessageBottomLabelPurchaseOrder,
                StringComparison.OrdinalIgnoreCase
            )
        )
        {
            var vendor = Clean(content.VendorName);
            return (
                $"{Helper_PrintLabelsDocumentInputs.MessageBottomLabelPurchaseOrder}: "
                    + Helper_LabelPurchaseOrderLine.FormatValue(value, "—"),
                vendor.Length > 0 ? $"Vendor: {vendor}" : string.Empty
            );
        }

        if (label.Length == 0)
        {
            label = Helper_PrintLabelsDocumentInputs.MessageBottomLabelAttention;
        }

        return ($"{label.TrimEnd(':', ' ')}: {value}", string.Empty);
    }

    private static string Clean(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : value.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ').Trim();

    private static Model_LabelTextElement Text(
        string name,
        double left,
        double top,
        double right,
        double bottom,
        double capHeightMillimeters,
        Enum_LabelAlignment alignment,
        string text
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
                FontFamily = "Arial",
                CapHeightMillimeters = capHeightMillimeters,
                Alignment = alignment,
                Bold = true,
                Colour = Color.Black,
            },
        };

    private static Model_LabelLineElement Rule(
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
