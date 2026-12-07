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
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Services;

/// <summary>
/// Covers the printed record of a batch: every section FR-059 names, the out-of-balance statement,
/// and the difference between "balanced" and "never checked".
/// </summary>
public sealed class Service_ReceivingBatchReportTests
{
    [Fact]
    public void Build_ShouldCarryHeaderTransferChangesReconciliationAndSignature_WhenTheBatchIsComplete()
    {
        var createdUtc = DateTime.UtcNow;
        var batch = Batch(createdUtc);
        var document = new Service_ReceivingBatchReport().Build(batch, Skids(), tolerance: 25m);

        document.DocumentTitle.Should().Be("Batch Report");
        document.HtmlFragment.Should().Contain(batch.BatchId);
        document.HtmlFragment.Should().Contain(
            createdUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
        );
        document.HtmlFragment.Should().Contain(">42<");
        document.HtmlFragment.Should().Contain("Memory");

        document.HtmlFragment.Should().Contain("MMC000659");
        document.HtmlFragment.Should().Contain("MMC000767");
        document.HtmlFragment.Should().Contain("PO-001043");
        document.HtmlFragment.Should().Contain("154,540");

        document.HtmlFragment.Should().Contain("V-F0-07");
        document.HtmlFragment.Should().Contain("25-1043");
        document.HtmlFragment.Should().Contain("V-F0-09");
        document.HtmlFragment.Should().Contain("25-1088");
        document.HtmlFragment.Should().Contain("1,000");
        document.HtmlFragment.Should().Contain("2,000");

        document.HtmlFragment.Should().Contain("does not balance");
        document.HtmlFragment.Should().Contain(
            ReceivingSettingsDefaults.StringDefaults[
                ReceivingSettingsKeys.BatchEdit.UiText.ReportSignatureLine
            ]
        );
    }

    [Fact]
    public void Build_ShouldWriteOneChangeRowPerSkid_WhenTheBatchCarriedThree()
    {
        var document = new Service_ReceivingBatchReport().Build(Batch(DateTime.UtcNow), Skids(), 25m);

        var changeRows = document
            .HtmlFragment.Split("<tr>", StringSplitOptions.RemoveEmptyEntries)
            .Count(row => row.Contains("<td>V-", StringComparison.Ordinal));

        changeRows.Should().Be(3);
    }

    [Fact]
    public void Build_ShouldSayNotChecked_WhenNoExpectedTotalWasEntered()
    {
        var batch = Batch(DateTime.UtcNow);
        batch.ExpectedTotal = null;
        batch.Variance = null;

        var document = new Service_ReceivingBatchReport().Build(batch, Skids(), 25m);

        document.HtmlFragment.Should().Contain(
            ReceivingSettingsDefaults.StringDefaults[
                ReceivingSettingsKeys.BatchEdit.UiText.ReportNotChecked
            ]
        );
        document.HtmlFragment.Should().NotContain("Balanced");
        document.HtmlFragment.Should().NotContain("does not balance");
    }

    [Fact]
    public void Build_ShouldSayBalanced_WhenTheTotalsAgree()
    {
        var batch = Batch(DateTime.UtcNow);
        batch.SelectedTotal = 154540m;
        batch.Variance = 0m;

        var document = new Service_ReceivingBatchReport().Build(batch, Skids(), 25m);

        document.HtmlFragment.Should().Contain(
            ReceivingSettingsDefaults.StringDefaults[ReceivingSettingsKeys.BatchEdit.UiText.Balanced]
        );
        document.HtmlFragment.Should().NotContain("does not balance");
    }

    [Fact]
    public void Build_ShouldSayWithinTolerance_WhenTheVarianceIsInsideTheConfiguredTolerance()
    {
        var batch = Batch(DateTime.UtcNow);
        batch.SelectedTotal = 154530m;
        batch.Variance = -10m;

        var document = new Service_ReceivingBatchReport().Build(batch, Skids(), 25m);

        document.HtmlFragment.Should().Contain(
            ReceivingSettingsDefaults.StringDefaults[
                ReceivingSettingsKeys.BatchEdit.UiText.WithinTolerance
            ]
        );
        document.HtmlFragment.Should().NotContain("does not balance");
    }

    [Fact]
    public void Build_ShouldEscapeStoredText_WhenAHeatLotContainsMarkup()
    {
        var skids = Skids();
        skids[0].HeatLotNumber = "<script>alert(1)</script>";

        var document = new Service_ReceivingBatchReport().Build(Batch(DateTime.UtcNow), skids, 25m);

        document.HtmlFragment.Should().NotContain("<script>alert(1)</script>");
        document.HtmlFragment.Should().ContainEquivalentOf("&lt;script&gt;alert(1)&lt;/script&gt;");
    }

    [Fact]
    public void Build_ShouldCarryTheSameFactsInPlainText_WhenThePreviewFallsBack()
    {
        var batch = Batch(DateTime.UtcNow);
        var document = new Service_ReceivingBatchReport().Build(batch, Skids(), 25m);

        document.PlainText.Should().Contain(batch.BatchId);
        document.PlainText.Should().Contain("MMC000659");
        document.PlainText.Should().Contain("V-F0-07");
        document.PlainText.Should().Contain("does not balance");
    }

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
