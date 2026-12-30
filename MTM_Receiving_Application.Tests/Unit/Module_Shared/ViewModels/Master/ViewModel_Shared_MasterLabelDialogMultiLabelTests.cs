using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Master;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.ViewModels.Master;

public sealed class ViewModel_Shared_MasterLabelDialogMultiLabelTests
{
    private const string Module = "Receiving";
    private const int OperatorEmployeeNumber = 12345;
    private const string OperatorName = "TEST-OPERATOR";

    [Fact]
    public async Task AddMasterLabel_ShouldNotTakeARowTwice_WhenTheRowIsAlreadyAssigned()
    {
        var viewModel = CreateViewModel(rows: new[] { CreateRow("1"), CreateRow("2") });
        viewModel.SourceRows[0].IsSelected = true;
        await viewModel.AddMasterLabelCommand.ExecuteAsync(null);

        var assignedRow = viewModel.SourceRows[0];
        assignedRow.IsAssigned.Should().BeTrue();
        assignedRow.CanSelect.Should().BeFalse("a row already in a card cannot be selected again");

        assignedRow.IsSelected = true;
        viewModel.SourceRows[1].IsSelected = true;
        await viewModel.AddMasterLabelCommand.ExecuteAsync(null);

        viewModel.PendingLabels.Should().HaveCount(2);
        viewModel.PendingLabels[0].Rows.Should().ContainSingle();
        viewModel.PendingLabels[1].Rows.Should().ContainSingle();
        viewModel
            .PendingLabels[1]
            .Rows.Should()
            .NotContain(row => row.SourceRowId == assignedRow.SourceRow.SourceRowId);
    }

    [Fact]
    public async Task AddMasterLabel_ShouldCountUpAndNotRenumber_WhenACardIsRemoved()
    {
        var viewModel = CreateViewModel(rows: Enumerable.Range(1, 5).Select(i => CreateRow($"{i}")).ToList());

        for (var index = 0; index < 5; index++)
        {
            viewModel.SourceRows[index].IsSelected = true;
            await viewModel.AddMasterLabelCommand.ExecuteAsync(null);
        }

        viewModel.PendingLabels.Select(label => label.LabelIndex).Should().Equal(1, 2, 3, 4, 5);

        var middle = viewModel.PendingLabels[2];
        viewModel.RemovePendingLabelCommand.Execute(middle);

        viewModel.PendingLabels.Select(label => label.LabelIndex).Should().Equal(1, 2, 4, 5);

        viewModel.SourceRows[2].IsAssigned.Should().BeFalse();
        viewModel.SourceRows[2].IsSelected = true;
        await viewModel.AddMasterLabelCommand.ExecuteAsync(null);

        viewModel
            .PendingLabels.Select(label => label.LabelIndex)
            .Should()
            .Equal(new[] { 1, 2, 4, 5, 6 }, "a later add must take the next unused index");
    }

    [Fact]
    public async Task AddMasterLabel_ShouldBuildFiveLabelsOf192_WhenTwentyRowsOf48AreSplit()
    {
        var rows = Enumerable.Range(1, 20).Select(i => CreateRow($"{i}", weight: 48m)).ToList();
        var viewModel = CreateViewModel(rows: rows);

        for (var label = 0; label < 5; label++)
        {
            for (var row = label * 4; row < label * 4 + 4; row++)
            {
                viewModel.SourceRows[row].IsSelected = true;
            }

            await viewModel.AddMasterLabelCommand.ExecuteAsync(null);
        }

        viewModel.PendingLabels.Should().HaveCount(5, "twenty rows at four rows per label");
        viewModel.PendingLabels.Should().OnlyContain(label => label.PieceQuantity == 192m);
        viewModel.PendingLabels.Should().OnlyContain(label => label.SourceRowCount == 4);
        viewModel
            .PendingLabels.SelectMany(label => label.Rows)
            .Select(row => row.SourceRowId)
            .Should()
            .OnlyHaveUniqueItems("no source row may appear in more than one master label");
        viewModel.PendingLabels.SelectMany(label => label.Rows).Should().HaveCount(20);
    }

    [Fact]
    public async Task Counts_ShouldTrackTheSplit_WhenRowsMoveIntoPendingLabels()
    {
        var viewModel = CreateViewModel(rows: Enumerable.Range(1, 6).Select(i => CreateRow($"{i}")).ToList());
        viewModel.UnassignedCount.Should().Be(6);
        viewModel.PendingCount.Should().Be(0);

        viewModel.SourceRows[0].IsSelected = true;
        viewModel.SourceRows[1].IsSelected = true;
        await viewModel.AddMasterLabelCommand.ExecuteAsync(null);

        viewModel.UnassignedCount.Should().Be(4);
        viewModel.PendingCount.Should().Be(1);

        viewModel.RemovePendingLabelCommand.Execute(viewModel.PendingLabels[0]);

        viewModel.UnassignedCount.Should().Be(6);
        viewModel.PendingCount.Should().Be(0);
    }

    [Fact]
    public void Initialize_ShouldPullArchivedRows_WhenTheLabelDataWasJustCleared()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var viewModel = CreateViewModel(
            rows: Array.Empty<Model_MasterLabelSourceRow>(),
            historyLoader: (from, to, partId) =>
                Task.FromResult<IReadOnlyList<Model_MasterLabelSourceRow>>(
                    new[] { CreateRow("HIST-1", workDate: today), CreateRow("HIST-2", workDate: today) }
                )
        );

        viewModel.SourceRows.Should().HaveCount(2, "the archive is the only source left");
        viewModel.CanLoadHistory.Should().BeTrue();
        viewModel.StatusMessage.Should().Contain("Loaded 2 earlier row(s)");
    }

    [Fact]
    public void FilterPart_ShouldSuggestPartsFromTheRange_WhenTheLoaderSuppliesThem()
    {
        var viewModel = CreateViewModel(
            rows: new[] { CreateRow("1", partId: "QUEUED-PART") },
            partSuggestionLoader: static (from, to) =>
                Task.FromResult<IReadOnlyList<string>>(new[] { "HISTORY-PART" })
        );

        viewModel.PartSuggestions.Should().BeEquivalentTo("QUEUED-PART", "HISTORY-PART");

        viewModel.FilterPart = "history";

        viewModel.PartSuggestions.Should().Equal("HISTORY-PART");
        viewModel.SourceRows.Should().BeEmpty("no loaded row carries that part");
    }

    [Fact]
    public void FilterPart_ShouldNarrowTheRowList_WhenTheOperatorTypesAPartNumber()
    {
        var viewModel = CreateViewModel(
            rows: new[]
            {
                CreateRow("1", partId: "MMC0000853"),
                CreateRow("2", partId: "C420-1-GM"),
                CreateRow("3", partId: "MMC0000853"),
            }
        );

        viewModel.SourceRows.Should().HaveCount(3);

        viewModel.FilterPart = "mmc";

        viewModel.SourceRows.Should().HaveCount(2);
        viewModel.UnassignedCount.Should().Be(2);
        viewModel.PartSuggestions.Should().Equal("MMC0000853");

        viewModel.ClearFilterCommand.Execute(null);

        viewModel.SourceRows.Should().HaveCount(3);
        viewModel.FilterPart.Should().BeEmpty();
        viewModel.PartSuggestions.Should().HaveCount(2);
    }

    [Fact]
    public void DateRangeText_ShouldNameBothEnds_WhenTheOperatorChoosesARange()
    {
        var viewModel = CreateViewModel(rows: new[] { CreateRow("1") });

        viewModel.FilterFrom = new DateTimeOffset(new DateTime(2026, 12, 1));
        viewModel.FilterTo = new DateTimeOffset(new DateTime(2026, 12, 9));

        viewModel.DateRangeText.Should().Be("12/01/2026 - 12/09/2026");
    }

    [Fact]
    public void DateRangeText_ShouldSayAnyDate_WhenAnEndOfTheRangeIsMissing()
    {
        var viewModel = CreateViewModel(rows: new[] { CreateRow("1") });

        viewModel.FilterFrom = null;
        viewModel.FilterTo = new DateTimeOffset(new DateTime(2026, 12, 9));

        viewModel.DateRangeText.Should().Be("Any date");
    }

    [Fact]
    public void DateRangeText_ShouldNotifyTheButton_WhenAnEndOfTheRangeChanges()
    {
        var viewModel = CreateViewModel(rows: new[] { CreateRow("1") });
        var changes = new List<string?>();
        viewModel.PropertyChanged += (_, args) => changes.Add(args.PropertyName);

        viewModel.FilterTo = new DateTimeOffset(new DateTime(2026, 12, 9));

        changes.Should().Contain(nameof(ViewModel_Shared_MasterLabelDialog.DateRangeText));
    }

    [Fact]
    public async Task SelectedCount_ShouldFollowTheTicksAndClear_WhenRowsAreConsumedIntoALabel()
    {
        var viewModel = CreateViewModel(
            rows: Enumerable.Range(1, 3).Select(i => CreateRow($"{i}")).ToList()
        );

        viewModel.SelectedCount.Should().Be(0);
        viewModel.CanAddMasterLabel.Should().BeFalse("nothing is ticked yet");

        viewModel.SourceRows[0].IsSelected = true;
        viewModel.SourceRows[1].IsSelected = true;

        viewModel.SelectedCount.Should().Be(2);
        viewModel.CanAddMasterLabel.Should().BeTrue();

        await viewModel.AddMasterLabelCommand.ExecuteAsync(null);

        viewModel.SelectedCount.Should().Be(0, "the consumed rows lose their ticks");
        viewModel.CanAddMasterLabel.Should().BeFalse();
        viewModel.HasPendingLabels.Should().BeTrue();
        viewModel.HasNoPendingLabels.Should().BeFalse();
    }

    [Fact]
    public async Task SaveAndPrint_ShouldCallNeitherServiceNorLauncher_WhenNoCardsExist()
    {
        var masterLabelData = new Mock<IService_MasterLabelData>();
        var labelViewLauncher = new Mock<IService_LabelViewLauncher>();
        var viewModel = CreateViewModel(
            masterLabelData: masterLabelData,
            labelViewLauncher: labelViewLauncher,
            rows: new[] { CreateRow("1") }
        );

        await viewModel.SaveAndPrintCommand.ExecuteAsync(null);

        masterLabelData.Verify(
            service =>
                service.SaveAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<Model_MasterLabel>>()),
            Times.Never
        );
        labelViewLauncher.Verify(
            service => service.LaunchOrFocusLabelAsync(It.IsAny<string>()),
            Times.Never
        );
        viewModel.PendingLabels.Should().BeEmpty();
    }

    private static Model_MasterLabelSourceRow CreateRow(
        string loadNumber,
        decimal weight = 48m,
        string partId = "TEST-PART",
        DateOnly? workDate = null,
        int operatorEmployeeNumber = OperatorEmployeeNumber,
        string packageTypeName = "",
        int packagesPerLoad = 0,
        decimal weightPerPackage = 0m,
        string unitOfMeasure = "",
        string poNumber = "TEST-PO"
    ) =>
        new()
        {
            Module = Module,
            SourceRowId = $"TEST-{loadNumber}",
            LoadNumber = loadNumber,
            WeightQuantity = weight,
            PackageTypeName = packageTypeName,
            PackagesPerLoad = packagesPerLoad,
            WeightPerPackage = weightPerPackage,
            UnitOfMeasure = unitOfMeasure,
            HeatLotNumber = $"TEST-LOT-{loadNumber}",
            InitialLocation = "TEST-LOC",
            PoNumber = poNumber,
            PartId = partId,
            Location = "TEST-LOC",
            WorkDate = workDate ?? new DateOnly(2026, 12, 7),
            OperatorEmployeeNumber = operatorEmployeeNumber,
        };

    [Fact]
    public async Task PrintControl_ShouldPrintOneRowPerPartAndPoLine_WhenTheSelectedRowsMixPartsAndPos()
    {
        var masterLabelData = new Mock<IService_MasterLabelData>();
        masterLabelData
            .Setup(service =>
                service.SaveAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<Model_MasterLabel>>())
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var seen = new List<Model_PrintPreviewRequest>();
        var launcher = new Mock<IService_SharedPrintPreviewLauncher>();
        launcher
            .Setup(service => service.ShowAsync(It.IsAny<Model_PrintPreviewRequest>()))
            .Callback<Model_PrintPreviewRequest>(seen.Add)
            .ReturnsAsync(
                new Model_PrintJobResult
                {
                    JobId = "job-test",
                    Outcome = Enum_PrintJobOutcome.Sent,
                    PrinterName = "Receiving Printer",
                    PageCount = 1,
                }
            );

        var rows = new[]
        {
            CreateRow("1", weight: 48m, partId: "TEST-PART-A", poNumber: "TEST-PO-A"),
            CreateRow("2", weight: 48m, partId: "TEST-PART-B", poNumber: "TEST-PO-B"),
        };
        var viewModel = CreateViewModel(
            masterLabelData: masterLabelData,
            rows: rows,
            printPreviewLauncher: launcher
        );
        foreach (var row in viewModel.SourceRows)
        {
            row.IsSelected = true;
        }

        await viewModel.AddMasterLabelCommand.ExecuteAsync(null);
        await viewModel.PrintControl.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        var page = seen.Single().Document.Pages.Should().ContainSingle().Subject;
        var texts = page.Elements.OfType<Model_LabelTextElement>().ToList();
        texts.Should().Contain(element => element.Name == "Row1PartId" && element.Text == "TEST-PART-A");
        texts.Should().Contain(element => element.Name == "Row1PoNumber" && element.Text == "TEST-PO-A");
        texts.Should().Contain(element => element.Name == "Row2PartId" && element.Text == "TEST-PART-B");
        texts.Should().Contain(element => element.Name == "Row2PoNumber" && element.Text == "TEST-PO-B");
        texts.Should().Contain(element => element.Name == "TotalLine" && element.Text == "TOTAL: 2 PART NUMBERS · 96 PCS");
    }

    [Fact]
    public async Task PrintControl_ShouldPrintPackageSummary_WhenRowsCarryPackageDetails()
    {
        var masterLabelData = new Mock<IService_MasterLabelData>();
        masterLabelData
            .Setup(service =>
                service.SaveAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<Model_MasterLabel>>())
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var seen = new List<Model_PrintPreviewRequest>();
        var launcher = new Mock<IService_SharedPrintPreviewLauncher>();
        launcher
            .Setup(service => service.ShowAsync(It.IsAny<Model_PrintPreviewRequest>()))
            .Callback<Model_PrintPreviewRequest>(seen.Add)
            .ReturnsAsync(
                new Model_PrintJobResult
                {
                    JobId = "job-test",
                    Outcome = Enum_PrintJobOutcome.Sent,
                    PrinterName = "Receiving Printer",
                    PageCount = 1,
                }
            );

        var rows = new[]
        {
            CreateRow("1", weight: 300m, packageTypeName: "Boxes", packagesPerLoad: 5, weightPerPackage: 60m, unitOfMeasure: "EA"),
            CreateRow("2", weight: 18m, packageTypeName: "Boxes", packagesPerLoad: 1, weightPerPackage: 18m, unitOfMeasure: "EA"),
        };
        var viewModel = CreateViewModel(
            masterLabelData: masterLabelData,
            rows: rows,
            printPreviewLauncher: launcher
        );
        foreach (var row in viewModel.SourceRows)
        {
            row.IsSelected = true;
        }

        await viewModel.AddMasterLabelCommand.ExecuteAsync(null);
        await viewModel.PrintControl.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        var page = seen.Single().Document.Pages.Should().ContainSingle().Subject;
        page.Elements
            .OfType<Model_LabelTextElement>()
            .Should()
            .Contain(element =>
                element.Name == "Left3TextBox"
                && element.Text == "Boxes: 6 (5 @ 60 EA, 1 @ 18 EA)"
            );
    }

    [Fact]
    public async Task PrintControl_ShouldReportASend_WhenTheRowsAreSavedAndTheLayoutPrints()
    {
        var masterLabelData = new Mock<IService_MasterLabelData>();
        masterLabelData
            .Setup(service =>
                service.SaveAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<Model_MasterLabel>>())
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var labelViewLauncher = new Mock<IService_LabelViewLauncher>();

        var seen = new List<Model_PrintPreviewRequest>();
        var launcher = new Mock<IService_SharedPrintPreviewLauncher>();
        launcher
            .Setup(service => service.ShowAsync(It.IsAny<Model_PrintPreviewRequest>()))
            .Callback<Model_PrintPreviewRequest>(seen.Add)
            .ReturnsAsync(
                new Model_PrintJobResult
                {
                    JobId = "job-test",
                    Outcome = Enum_PrintJobOutcome.Sent,
                    PrinterName = "Receiving Printer",
                    PageCount = 1,
                }
            );

        var viewModel = CreateViewModel(
            masterLabelData: masterLabelData,
            labelViewLauncher: labelViewLauncher,
            rows: new[] { CreateRow("1") },
            printPreviewLauncher: launcher
        );

        viewModel.SourceRows[0].IsSelected = true;
        await viewModel.AddMasterLabelCommand.ExecuteAsync(null);

        await viewModel.PrintControl.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        // The rows are written first, then the tag is printed on the application's own master layout, so
        // the strip can say the paper went out (T104).
        masterLabelData.Verify(
            service =>
                service.SaveAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<Model_MasterLabel>>()),
            Times.Once
        );
        seen.Should().ContainSingle();
        seen[0].Document.Kind.Should().Be(Enum_PrintDocumentKind.Label);
        seen[0].Document.Pages.Should().HaveCount(1);

        // LABELVIEW is not launched by the native path, and its path is still offered by name.
        labelViewLauncher.Verify(
            service => service.LaunchOrFocusLabelAsync(It.IsAny<string>()),
            Times.Never
        );
        viewModel
            .PrintControl.MenuItems.Should()
            .Contain(item => item.Label == "Open the label file in LABELVIEW");
    }

    [Fact]
    public async Task PrintControl_ShouldMarkTheWeld_WhenTheWeldedListNamesTheSavedPart()
    {
        var masterLabelData = new Mock<IService_MasterLabelData>();
        masterLabelData
            .Setup(service =>
                service.SaveAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<Model_MasterLabel>>())
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var seen = new List<Model_PrintPreviewRequest>();
        var launcher = new Mock<IService_SharedPrintPreviewLauncher>();
        launcher
            .Setup(service => service.ShowAsync(It.IsAny<Model_PrintPreviewRequest>()))
            .Callback<Model_PrintPreviewRequest>(seen.Add)
            .ReturnsAsync(
                new Model_PrintJobResult
                {
                    JobId = "job-test",
                    Outcome = Enum_PrintJobOutcome.Sent,
                    PrinterName = "Receiving Printer",
                    PageCount = 1,
                }
            );

        var viewModel = CreateViewModel(
            masterLabelData: masterLabelData,
            rows: new[] { CreateRow("1", partId: "TEST-MMC0000887") },
            printPreviewLauncher: launcher,
            weldedPartsLoader: () =>
                Task.FromResult<IReadOnlySet<string>?>(
                    new HashSet<string>((string[])["test-mmc0000887"], StringComparer.OrdinalIgnoreCase)
                )
        );

        viewModel.SourceRows[0].IsSelected = true;
        await viewModel.AddMasterLabelCommand.ExecuteAsync(null);
        await viewModel.PrintControl.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        var page = seen.Single().Document.Pages.Should().ContainSingle().Subject;

        page.Elements
            .OfType<Model_LabelImageElement>()
            .Single(image => image.Name == "WeldImage")
            .ImagePath.Should()
            .EndWith("Weld.png");
        page.Elements
            .OfType<Model_LabelTextElement>()
            .Should()
            .Contain(element => element.Name == "WeldCaption" && element.Text == "Requires Welding");
    }

    private static ViewModel_Shared_MasterLabelDialog CreateViewModel(
        Mock<IService_MasterLabelData>? masterLabelData = null,
        Mock<IService_LabelViewLauncher>? labelViewLauncher = null,
        IReadOnlyList<Model_MasterLabelSourceRow>? rows = null,
        Func<DateOnly, DateOnly, Task<IReadOnlyList<string>>>? partSuggestionLoader = null,
        Func<
            DateOnly,
            DateOnly,
            string?,
            Task<IReadOnlyList<Model_MasterLabelSourceRow>>
        >? historyLoader = null,
        Mock<IService_SharedPrintPreviewLauncher>? printPreviewLauncher = null,
        Func<Task<IReadOnlySet<string>?>>? weldedPartsLoader = null
    )
    {
        var viewModel = new ViewModel_Shared_MasterLabelDialog(
            (masterLabelData ?? new Mock<IService_MasterLabelData>()).Object,
            (labelViewLauncher ?? new Mock<IService_LabelViewLauncher>()).Object,
            printPreviewLauncher?.Object
        );
        viewModel
            .InitializeAsync(
                Module,
                OperatorEmployeeNumber,
                OperatorName,
                rows ?? Array.Empty<Model_MasterLabelSourceRow>(),
                "C:\\labels\\master.lbl",
                historyLoader,
                partSuggestionLoader,
                weldedPartsLoader
            )
            .GetAwaiter()
            .GetResult();
        return viewModel;
    }
}
