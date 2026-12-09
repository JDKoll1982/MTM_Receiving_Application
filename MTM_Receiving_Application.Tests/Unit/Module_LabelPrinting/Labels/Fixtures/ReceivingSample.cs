using System;
using System.Drawing;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Labels.Fixtures;

/// <summary>
/// The fixed receiving payload every label fixture reads, and the one
/// <c>LabelReceiving.Reference.png</c> was captured from before any print code changed. It carries a lot
/// marking on purpose, because the marking, the narrow ID column, the part-type caption, the blue
/// created-by line and the scrap line are the attributes parity is checked on (FR-074, FR-021).
/// </summary>
public static class ReceivingSample
{
    /// <summary>The logo path the fixtures pass so nothing depends on the deployed asset.</summary>
    public static string MissingLogoPath { get; } =
        System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            "mtm-label-tests",
            "no-logo.png"
        );

    /// <summary>The tag the reference rendering was produced from.</summary>
    /// <returns>The tag's values.</returns>
    public static Model_ReceivingLabelContent Tag() =>
        new()
        {
            PartId = "TEST-961614",
            PartDescription = "TEST-Nut, Weld M8",
            PartType = "Coil",
            Quantity = 2400,
            UnitOfMeasure = "LBS",
            EmployeeNumber = 6229,
            TransactionDate = new DateTime(2026, 12, 8, 8, 15, 0, DateTimeKind.Local),
            InitialLocation = "TEST-RECV DESK",
            PackagesPerLoad = 1,
            PackageTypeName = "Boxes",
            WeightPerPackage = 2400m,
            VendorName = "TEST-Facil North America Inc",
            PoNumber = "TEST-066868",
            HeatLotNumber = "TEST-TC093B908",
            SkidSequence = 1,
            SkidTotal = 2,
            ScrapType = "TEST-No Lube Oil",
            LotMarkGlyph = "⭕",
            LotMarkFillColor = ColorTranslator.FromHtml("#1E6FD9"),
            LotMarkCaption = "Blue Circle",
        };
}
