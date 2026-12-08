using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Master;
using MTM_Receiving_Application.Module_Shared.Models.Master;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.ViewModels.Master;

public sealed class ViewModel_Shared_MasterLabelDialogTests
{
    private const string Module = "Receiving";
    private const int OperatorEmployeeNumber = 12345;
    private const string OperatorName = "TEST-OPERATOR";

    [Fact]
    public async Task AddMasterLabel_ShouldCreateNothingAndReportSelectionRequired_WhenNoRowsAreSelected()
    {
        var viewModel = CreateViewModel(rows: new[] { CreateRow() });

        await viewModel.AddMasterLabelCommand.ExecuteAsync(null);

        viewModel.PendingLabels.Should().BeEmpty();
        viewModel.StatusMessage.Should().Be("Select at least one row to add a master label.");
    }

    [Fact]
    public async Task AddMasterLabel_ShouldRejectSelectionNamingDifferingFields_WhenRowsMixIdentity()
    {
        var rows = new[]
        {
            CreateRow(loadNumber: "1", partId: "TEST-PART-A", location: "TEST-LOC-A", poNumber: "TEST-PO-A"),
            CreateRow(
                loadNumber: "2",
                partId: "TEST-PART-B",
                location: "TEST-LOC-B",
                poNumber: "TEST-PO-B",
                workDate: new DateOnly(2026, 12, 8),
                employeeNumber: 9999
            ),
        };
        var viewModel = CreateViewModel(rows: rows);
        foreach (var row in viewModel.SourceRows)
        {
            row.IsSelected = true;
        }

        await viewModel.AddMasterLabelCommand.ExecuteAsync(null);

        viewModel.PendingLabels.Should().BeEmpty();
        viewModel.StatusMessage.Should().Contain("PO number");
        viewModel.StatusMessage.Should().Contain("part number");
        viewModel.StatusMessage.Should().Contain("location");
        viewModel.StatusMessage.Should().Contain("work date");
        viewModel.StatusMessage.Should().Contain("operator");
    }

    [Fact]
    public async Task AddMasterLabel_ShouldCreateOnePendingLabelWithExactSumAndIndex_WhenRowsAreSelected()
    {
        var rows = new[]
        {
            CreateRow(loadNumber: "1", weight: 48, lot: "LOT-A"),
            CreateRow(loadNumber: "2", weight: 48, lot: "LOT-B"),
            CreateRow(loadNumber: "3", weight: 48, lot: "LOT-C"),
        };
        var viewModel = CreateViewModel(rows: rows);
        foreach (var row in viewModel.SourceRows)
        {
            row.IsSelected = true;
        }

        await viewModel.AddMasterLabelCommand.ExecuteAsync(null);

        viewModel.PendingLabels.Should().ContainSingle();
        var pending = viewModel.PendingLabels[0];
        pending.PieceQuantity.Should().Be(144m);
        pending.SourceRowCount.Should().Be(3);
        pending.LabelIndex.Should().Be(1);
        viewModel.SourceRows.Should().OnlyContain(row => row.IsAssigned);
        viewModel.SourceRows.Should().OnlyContain(row => !row.IsSelected);
    }

    [Fact]
    public async Task SaveAndPrint_ShouldWriteOneLabelPerCardAndLaunch_WhenCardsExist()
    {
        var masterLabelData = new Mock<IService_MasterLabelData>();
        masterLabelData
            .Setup(service =>
                service.SaveAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<Model_MasterLabel>>())
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success());
        var labelViewLauncher = new Mock<IService_LabelViewLauncher>();
        labelViewLauncher
            .Setup(service => service.LaunchOrFocusLabelAsync(It.IsAny<string>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var rows = new[]
        {
            CreateRow(loadNumber: "1", weight: 48),
            CreateRow(loadNumber: "2", weight: 48),
            CreateRow(loadNumber: "3", weight: 48),
            CreateRow(loadNumber: "4", weight: 48),
        };
        var viewModel = CreateViewModel(
            masterLabelData,
            labelViewLauncher,
            rows,
            "C:\\labels\\master.lbl"
        );

        viewModel.SourceRows[0].IsSelected = true;
        viewModel.SourceRows[1].IsSelected = true;
        await viewModel.AddMasterLabelCommand.ExecuteAsync(null);

        viewModel.SourceRows[2].IsSelected = true;
        viewModel.SourceRows[3].IsSelected = true;
        await viewModel.AddMasterLabelCommand.ExecuteAsync(null);

        await viewModel.SaveAndPrintCommand.ExecuteAsync(null);

        masterLabelData.Verify(
            service =>
                service.SaveAsync(
                    Module,
                    It.Is<IReadOnlyList<Model_MasterLabel>>(labels =>
                        labels.Count == 2
                        && labels[0].LabelIndex == 1
                        && labels[1].LabelIndex == 2
                        && labels.All(label => label.PieceQuantity == 96m)
                    )
                ),
            Times.Once
        );
        labelViewLauncher.Verify(
            service => service.LaunchOrFocusLabelAsync("C:\\labels\\master.lbl"),
            Times.Once
        );
    }

    [Fact]
    public async Task SaveAndPrint_ShouldSaveAndReportNotConfigured_WhenPathIsEmpty()
    {
        var masterLabelData = new Mock<IService_MasterLabelData>();
        masterLabelData
            .Setup(service =>
                service.SaveAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<Model_MasterLabel>>())
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success());
        var labelViewLauncher = new Mock<IService_LabelViewLauncher>();

        var viewModel = CreateViewModel(
            masterLabelData,
            labelViewLauncher,
            new[] { CreateRow() },
            string.Empty
        );
        viewModel.SourceRows[0].IsSelected = true;
        await viewModel.AddMasterLabelCommand.ExecuteAsync(null);

        await viewModel.SaveAndPrintCommand.ExecuteAsync(null);

        masterLabelData.Verify(
            service =>
                service.SaveAsync(
                    Module,
                    It.Is<IReadOnlyList<Model_MasterLabel>>(labels => labels.Count == 1)
                ),
            Times.Once
        );
        labelViewLauncher.Verify(
            service => service.LaunchOrFocusLabelAsync(It.IsAny<string>()),
            Times.Never
        );
        viewModel.StatusMessage.Should().Contain("Saved 1 master label(s)");
        viewModel.StatusMessage.Should().Contain("not configured");
        viewModel.WantsLabelPathSettings.Should().BeFalse("nothing was asked for yet");

        viewModel.RequestLabelPathSettingsCommand.Execute(null);

        viewModel
            .WantsLabelPathSettings.Should()
            .BeTrue("the calling module opens its label path settings after the dialog closes");
    }

    [Fact]
    public async Task SaveAndPrint_ShouldNotWriteAgain_WhenTheSameSessionIsSavedTwice()
    {
        var masterLabelData = new Mock<IService_MasterLabelData>();
        masterLabelData
            .Setup(service =>
                service.SaveAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<Model_MasterLabel>>())
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success());
        var labelViewLauncher = new Mock<IService_LabelViewLauncher>();
        labelViewLauncher
            .Setup(service => service.LaunchOrFocusLabelAsync(It.IsAny<string>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var viewModel = CreateViewModel(
            masterLabelData,
            labelViewLauncher,
            new[] { CreateRow(loadNumber: "1", weight: 48) },
            "C:\\labels\\master.lbl"
        );
        viewModel.SourceRows[0].IsSelected = true;
        await viewModel.AddMasterLabelCommand.ExecuteAsync(null);

        await viewModel.SaveAndPrintCommand.ExecuteAsync(null);
        await viewModel.SaveAndPrintCommand.ExecuteAsync(null);

        viewModel.PendingLabels.Should().BeEmpty();
        viewModel.PendingCount.Should().Be(0);
        masterLabelData.Verify(
            service =>
                service.SaveAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<Model_MasterLabel>>()),
            Times.Once
        );
        labelViewLauncher.Verify(
            service => service.LaunchOrFocusLabelAsync(It.IsAny<string>()),
            Times.Once
        );
    }

    [Fact]
    public void PendingLabel_ShouldNotExposePayloadStrings_WhenRowsAreAssigned()
    {
        var rows = new[]
        {
            CreateRow(loadNumber: "1", lot: "LOT-A"),
            CreateRow(loadNumber: "2", lot: "LOT-B"),
        };
        var viewModel = CreateViewModel(rows: rows);
        viewModel.SourceRows[0].IsSelected = true;
        viewModel.SourceRows[1].IsSelected = true;
        viewModel.AddMasterLabelCommand.ExecuteAsync(null).GetAwaiter().GetResult();

        var pending = viewModel.PendingLabels[0];
        pending.LotNumbersDisplay.Should().Be("LOT-A, LOT-B");

        typeof(Model_MasterLabelPendingViewModel)
            .GetProperties()
            .Select(property => property.Name)
            .Should()
            .NotContain(nameof(Model_MasterLabel.LotNumbers))
            .And.NotContain(nameof(Model_MasterLabel.RowData));
    }

    [Fact]
    public async Task CreateFirstLabel_ShouldTakeThreeOperatorActions_WhenOperatorBuildsAndConfirms()
    {
        var masterLabelData = new Mock<IService_MasterLabelData>();
        masterLabelData
            .Setup(service =>
                service.SaveAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<Model_MasterLabel>>())
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success());
        var labelViewLauncher = new Mock<IService_LabelViewLauncher>();
        labelViewLauncher
            .Setup(service => service.LaunchOrFocusLabelAsync(It.IsAny<string>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var viewModel = CreateViewModel(
            masterLabelData,
            labelViewLauncher,
            new[] { CreateRow(loadNumber: "1", weight: 48) },
            "C:\\labels\\master.lbl"
        );

        // Action 1: select the row. Action 2: add it. Action 3: confirm.
        viewModel.SourceRows[0].IsSelected = true;
        await viewModel.AddMasterLabelCommand.ExecuteAsync(null);
        await viewModel.SaveAndPrintCommand.ExecuteAsync(null);

        masterLabelData.Verify(
            service =>
                service.SaveAsync(
                    Module,
                    It.Is<IReadOnlyList<Model_MasterLabel>>(labels =>
                        labels.Count == 1 && labels[0].LabelIndex == 1
                    )
                ),
            Times.Once
        );
        labelViewLauncher.Verify(
            service => service.LaunchOrFocusLabelAsync("C:\\labels\\master.lbl"),
            Times.Once
        );
    }

    [Fact]
    public async Task Confirm_ShouldOpenConfiguredFile_WhenSaveSucceeds()
    {
        var masterLabelData = new Mock<IService_MasterLabelData>();
        masterLabelData
            .Setup(service =>
                service.SaveAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<Model_MasterLabel>>())
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success());
        var labelViewLauncher = new Mock<IService_LabelViewLauncher>();
        labelViewLauncher
            .Setup(service => service.LaunchOrFocusLabelAsync(It.IsAny<string>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        const string path = "C:\\labels\\configured-master.lbl";
        var viewModel = CreateViewModel(
            masterLabelData,
            labelViewLauncher,
            new[] { CreateRow() },
            path
        );
        viewModel.SourceRows[0].IsSelected = true;
        await viewModel.AddMasterLabelCommand.ExecuteAsync(null);

        await viewModel.SaveAndPrintCommand.ExecuteAsync(null);

        labelViewLauncher.Verify(service => service.LaunchOrFocusLabelAsync(path), Times.Once);
    }

    private static Model_MasterLabelSourceRow CreateRow(
        string loadNumber = "1",
        decimal weight = 48,
        string lot = "LOT-A",
        string partId = "TEST-PART",
        string location = "TEST-LOC",
        string poNumber = "TEST-PO",
        DateOnly? workDate = null,
        int employeeNumber = OperatorEmployeeNumber
    )
    {
        return new Model_MasterLabelSourceRow
        {
            Module = Module,
            SourceRowId = Guid.NewGuid().ToString(),
            LoadNumber = loadNumber,
            WeightQuantity = weight,
            HeatLotNumber = lot,
            InitialLocation = location,
            PoNumber = poNumber,
            PartId = partId,
            Location = location,
            WorkDate = workDate ?? new DateOnly(2026, 12, 7),
            OperatorEmployeeNumber = employeeNumber,
        };
    }

    private static ViewModel_Shared_MasterLabelDialog CreateViewModel(
        Mock<IService_MasterLabelData>? masterLabelData = null,
        Mock<IService_LabelViewLauncher>? labelViewLauncher = null,
        IReadOnlyList<Model_MasterLabelSourceRow>? rows = null,
        string masterLabelPath = "C:\\labels\\master.lbl"
    )
    {
        var viewModel = new ViewModel_Shared_MasterLabelDialog(
            (masterLabelData ?? new Mock<IService_MasterLabelData>()).Object,
            (labelViewLauncher ?? new Mock<IService_LabelViewLauncher>()).Object
        );
        viewModel
            .InitializeAsync(
                Module,
                OperatorEmployeeNumber,
                OperatorName,
                rows ?? Array.Empty<Model_MasterLabelSourceRow>(),
                masterLabelPath
            )
            .GetAwaiter()
            .GetResult();
        return viewModel;
    }
}
