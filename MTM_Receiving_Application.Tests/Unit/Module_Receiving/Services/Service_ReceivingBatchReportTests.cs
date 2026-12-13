using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.Reprint;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.Services;
using MTM_Receiving_Application.Module_Receiving.Settings;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Services;

/// <summary>
/// Covers the printed record of a batch: every section FR-059 names, the balance statement, and the
/// difference between "balanced" and "never checked".
/// </summary>
public sealed class Service_ReceivingBatchReportTests
{
    [Fact]
    public void Build_ShouldCarryHeaderTransferChangesReconciliationAndSignature_WhenTheBatchIsComplete()
    {
        var createdUtc = DateTime.UtcNow;
        var batch = Batch(createdUtc);
        var document = new Service_ReceivingBatchReport().Build(batch, Skids(), tolerance: 25m);

        document.Title.Should().Be("Batch Report");

        var texts = Texts(document);

        texts.Should().Contain(batch.BatchId);
        texts.Should().Contain(
            createdUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.CurrentCulture)
        );
        texts.Should().Contain("Working memory");
        texts.Should().Contain("MMC000659");
        texts.Should().Contain("MMC000767");
        texts.Should().Contain("PO-001043, PO-001044");
        texts.Should().Contain("154540");
        texts.Should().Contain("V-F0-07");
        texts.Should().Contain("25-1043");
        texts.Should().Contain("V-F0-09");
        texts.Should().Contain("25-1088");
        texts.Should().Contain("1000");
        texts.Should().Contain("2000");
        texts.Should()
            .Contain(
                ReceivingSettingsDefaults.StringDefaults[
                    ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportSignatureLine
                ]
            );
    }

    [Fact]
    public void Build_ShouldWriteOneChangeRowPerSkid_WhenTheBatchCarriedThree()
    {
        var document = new Service_ReceivingBatchReport().Build(Batch(DateTime.UtcNow), Skids(), 25m);

        var rows = document
            .Blocks!.Where(block => block.Rows is not null)
            .SelectMany(block => block.Rows!)
            .Where(row => row.Count > 0 && row[0].StartsWith("V-", StringComparison.Ordinal))
            .ToList();

        rows.Should().HaveCount(3);
    }

    [Fact]
    public void Build_ShouldSayNotChecked_WhenNoExpectedTotalWasEntered()
    {
        var batch = Batch(DateTime.UtcNow);
        batch.ExpectedTotal = null;
        batch.Variance = null;

        var document = new Service_ReceivingBatchReport().Build(batch, Skids(), 25m);

        var texts = Texts(document);

        texts.Should()
            .Contain(
                ReceivingSettingsDefaults.StringDefaults[
                    ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportNotChecked
                ]
            );
        texts.Should()
            .NotContain(
                ReceivingSettingsDefaults.StringDefaults[
                    ReceivingSettingsKeys.BatchEdit.UiTextKeys.Balanced
                ]
            );
    }

    [Fact]
    public void Build_ShouldSayBalanced_WhenTheTotalsAgree()
    {
        var batch = Batch(DateTime.UtcNow);
        batch.SelectedTotal = 154540m;
        batch.Variance = 0m;

        var document = new Service_ReceivingBatchReport().Build(batch, Skids(), 25m);

        var texts = Texts(document);

        texts.Should()
            .Contain(
                ReceivingSettingsDefaults.StringDefaults[
                    ReceivingSettingsKeys.BatchEdit.UiTextKeys.Balanced
                ]
            );
        texts.Should()
            .NotContain(
                ReceivingSettingsDefaults.StringDefaults[
                    ReceivingSettingsKeys.BatchEdit.UiTextKeys.DoesNotBalance
                ]
            );
    }

    [Fact]
    public void Build_ShouldSayWithinTolerance_WhenTheVarianceIsInsideTheConfiguredTolerance()
    {
        var batch = Batch(DateTime.UtcNow);
        batch.SelectedTotal = 154530m;
        batch.Variance = -10m;

        var document = new Service_ReceivingBatchReport().Build(batch, Skids(), 25m);

        Texts(document)
            .Should()
            .Contain(text =>
                text.StartsWith(
                    ReceivingSettingsDefaults.StringDefaults[
                        ReceivingSettingsKeys.BatchEdit.UiTextKeys.WithinTolerance
                    ],
                    StringComparison.Ordinal
                )
            );
    }

    [Fact]
    public void Build_ShouldSayDoesNotBalanceOver_WhenTheSelectionExceedsTheExpectedTotal()
    {
        var batch = Batch(DateTime.UtcNow);
        batch.SelectedTotal = 154600m;
        batch.Variance = 60m;

        var document = new Service_ReceivingBatchReport().Build(batch, Skids(), 25m);

        Texts(document)
            .Should()
            .Contain(text =>
                text.StartsWith(
                    ReceivingSettingsDefaults.StringDefaults[
                        ReceivingSettingsKeys.BatchEdit.UiTextKeys.DoesNotBalance
                    ],
                    StringComparison.Ordinal
                )
                && text.Contains(
                    ReceivingSettingsDefaults.StringDefaults[
                        ReceivingSettingsKeys.BatchEdit.UiTextKeys.Over
                    ],
                    StringComparison.Ordinal
                )
            );
    }

    [Fact]
    public void Build_ShouldCarryStoredTextAsData_WhenAHeatLotContainsMarkup()
    {
        var skids = Skids();
        skids[0].HeatLotNumber = "<script>alert(1)</script>";

        var document = new Service_ReceivingBatchReport().Build(Batch(DateTime.UtcNow), skids, 25m);

        // The value is data in the document, so the renderer draws it as text and never interprets it.
        Texts(document)
            .Should()
            .Contain(text => text.Contains("<SCRIPT>ALERT(1)</SCRIPT>", StringComparison.OrdinalIgnoreCase));
    }

    private static List<string> Texts(Model_PrintDocument document) =>
        (document.Blocks ?? (Model_PrintBlock[])[])
            .Select(block => block.Text ?? string.Empty)
            .Concat(
                (document.Blocks ?? (Model_PrintBlock[])[])
                    .Where(block => block.Rows is not null)
                    .SelectMany(block => block.Rows!)
                    .SelectMany(row => row)
            )
            .Where(text => text.Length > 0)
            .ToList();

    private static Model_ReprintBatchHandoff Batch(DateTime createdUtc) =>
        new()
        {
            BatchId = "B-20261204-001",
            SourceModule = "Module_Receiving",
            SourcePartId = "MMC000659",
            TargetPartId = "MMC000767",
            AffectedLoadIds = ["L1", "L2", "L3"],
            AffectedLocations = ["V-F0-07", "V-F0-09"],
            SelectedTotal = 136500m,
            ExpectedTotal = 154540m,
            Variance = -18040m,
            CreatedUtc = createdUtc,
            CreatedByUserId = 42,
            SourceMode = Enum_DataSourceType.Memory,
        };

    private static List<Model_ReceivingLoad> Skids() =>
    [
        new()
        {
            LoadNumber = 1,
            PartID = "MMC000767",
            PoNumber = "PO-1043",
            WeightQuantity = 1000m,
            InitialLocation = "V-F0-07",
            HeatLotNumber = "25-1043",
        },
        new()
        {
            LoadNumber = 2,
            PartID = "MMC000767",
            PoNumber = "PO-1043",
            WeightQuantity = 2000m,
            InitialLocation = "V-F0-09",
            HeatLotNumber = "25-1088",
        },
        new()
        {
            LoadNumber = 3,
            PartID = "MMC000767",
            PoNumber = "PO-1044",
            WeightQuantity = 3000m,
            InitialLocation = "V-F1-02",
            HeatLotNumber = "25-1090",
        },
    ];
}
