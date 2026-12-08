using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;

namespace MTM_Receiving_Application.Module_Receiving.Helpers;

/// <summary>
/// Reduces the loads the operator just saved to the values the receiving label prints.
/// </summary>
/// <remarks>
/// The label reads the <c>receiving_label_data</c> columns, so this mapping follows the same rules the
/// queue insert uses: the quantity is rounded to a whole number, the transaction date is the receipt's
/// date, a blank location reads "Nothing Entered", and the "x of y" counter is the tag's position
/// among the tags for the same part. Keeping the two mappings aligned is what makes a natively printed
/// tag say exactly what a LABELVIEW tag would.
/// </remarks>
public static class Helper_ReceivingLabelContent
{
    /// <summary>What the queue stores, and so prints, when no location was entered.</summary>
    private const string DefaultLocation = "Nothing Entered";

    /// <summary>
    /// Builds one label's worth of values per load, in the order the loads are given.
    /// </summary>
    /// <param name="loads">The loads to print; the order becomes the print order.</param>
    /// <returns>The values for each tag.</returns>
    /// <exception cref="ArgumentNullException">The load list is missing.</exception>
    public static IReadOnlyList<Model_ReceivingLabelContent> Build(
        IEnumerable<Model_ReceivingLoad> loads
    )
    {
        ArgumentNullException.ThrowIfNull(loads);

        var ordered = loads.ToList();

        var partTotals = ordered
            .GroupBy(load => load.PartID, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);
        var partSequences = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        var contents = new List<Model_ReceivingLabelContent>(ordered.Count);

        foreach (var load in ordered)
        {
            var partId = load.PartID?.Trim() ?? string.Empty;

            if (!partSequences.TryGetValue(partId, out var sequence))
            {
                sequence = 0;
            }

            sequence++;
            partSequences[partId] = sequence;

            contents.Add(
                new Model_ReceivingLabelContent
                {
                    PartId = partId,
                    PartDescription = load.PartDescription?.Trim() ?? string.Empty,
                    PartType = load.PartType?.Trim() ?? string.Empty,
                    Quantity = Convert.ToInt32(
                        Math.Round(load.WeightQuantity, 0, MidpointRounding.AwayFromZero)
                    ),
                    UnitOfMeasure = string.IsNullOrWhiteSpace(load.UnitOfMeasure)
                        ? "EA"
                        : load.UnitOfMeasure.Trim(),
                    EmployeeNumber = load.EmployeeNumber,
                    TransactionDate = load.ReceivedDate.Date,
                    InitialLocation = string.IsNullOrWhiteSpace(load.InitialLocation)
                        ? DefaultLocation
                        : load.InitialLocation.Trim(),
                    UserSetVariableLabel = load.UserSetVariableFieldHeaderText,
                    UserSetVariable = load.UserSetVariable,
                    PackagesPerLoad = load.PackagesPerLoad,
                    PackageTypeName = string.IsNullOrWhiteSpace(load.PackageTypeName)
                        ? "Skid"
                        : load.PackageTypeName.Trim(),
                    WeightPerPackage = load.WeightPerPackage,
                    VendorName = load.PoVendor?.Trim(),
                    PoNumber = load.PoNumber?.Trim(),
                    HeatLotNumber = load.HeatLotNumber?.Trim() ?? string.Empty,
                    IsReprint = load.IsReprint,
                    SkidSequence = sequence,
                    SkidTotal = partTotals.TryGetValue(partId, out var total) ? total : sequence,
                    LotMarkGlyph = load.HeatShapeCode?.Trim() ?? string.Empty,
                    LotMarkFillColor = ResolveLotMarkColour(load.HeatColorCode),
                    LotMarkCaption = DescribeLotMark(load),
                }
            );
        }

        return contents;
    }

    /// <summary>
    /// The palette colour a lot's marking is filled with. A colour code the palette no longer offers still
    /// prints a visible circle, in gray, rather than an invisible one.
    /// </summary>
    private static Color ResolveLotMarkColour(string? colorCode) =>
        Model_LotMarkingPalette.FindColor(colorCode) is { } colour
            ? ColorTranslator.FromHtml(colour.HexToken)
            : Color.Gray;

    /// <summary>
    /// The words printed under the marking's circle, such as "Blue Circle", or empty when the lot carries
    /// no marking at all.
    /// </summary>
    private static string DescribeLotMark(Model_ReceivingLoad load)
    {
        if (string.IsNullOrWhiteSpace(load.HeatShapeCode))
        {
            return string.Empty;
        }

        var colourName = Model_LotMarkingPalette.FindColor(load.HeatColorCode)?.DisplayName ?? string.Empty;
        var shapeName = Model_LotMarkingPalette.FindShape(load.HeatShapeCode)?.DisplayName ?? string.Empty;

        if (colourName.Length == 0)
        {
            return shapeName;
        }

        return shapeName.Length == 0 ? colourName : $"{colourName} {shapeName}";
    }
}
