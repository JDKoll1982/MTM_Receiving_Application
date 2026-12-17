using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Systems;
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_Dunnage.Models;
using MTM_Receiving_Application.Module_Dunnage.ViewModels;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Dunnage.ViewModels;

/// <summary>
/// The Mini Part Labels window: the operator's queue and its history, the search and tick totals, and
/// the quantity-to-cut-label print.
/// </summary>
public sealed class ViewModel_Dunnage_MiniPartLabelsTests
{
    private const int s_operatorEmployeeNumber = 4321;

    [Fact]
    public async Task InitializeAsync_ShouldListOnlyTheOperatorsQueuedLoads_WhenTheWindowOpens()
    {
        var dunnage = CreateDunnageService(
            active:
            (Model_DunnageLoad[])[
                Load("TEST-MINE", 5m, s_operatorEmployeeNumber),
                Load("TEST-OTHER", 3m, 9999),
            ]
        );
        var viewModel = CreateViewModel(dunnage);

        await viewModel.InitializeAsync();

        viewModel.Rows.Should().ContainSingle();
        viewModel.Rows[0].PartId.Should().Be("TEST-MINE");
        viewModel.Rows[0].IsSelected.Should().BeTrue();
        viewModel.Rows[0].CutLabels.Should().Be(5);
        viewModel.Rows[0].Sheets.Should().Be(2);
        viewModel.SelectedSummaryText.Should().Be("5 cut label(s) · 2 sheet(s) (1 full + 1 with 1)");
    }

    [Fact]
    public async Task InitializeAsync_ShouldLeaveHistoryRowsUnticked_WhenHistoryIsSwitchedOn()
    {
        var dunnage = CreateDunnageService(
            active: (Model_DunnageLoad[])[Load("TEST-MINE", 5m, s_operatorEmployeeNumber)],
            history: (Model_DunnageLoad[])[Load("TEST-ARCHIVED", 4m, 9999)]
        );
        var viewModel = CreateViewModel(dunnage);
        await viewModel.InitializeAsync();

        viewModel.IsHistory = true;
        await viewModel.ReloadSourceAsync();

        viewModel.Rows.Should().ContainSingle();
        viewModel.Rows[0].PartId.Should().Be("TEST-ARCHIVED");
        viewModel.Rows[0].IsSelected.Should().BeFalse();
        viewModel.SelectedSummaryText.Should().Be("No lines ticked");
        dunnage.Verify(
            service =>
                service.GetLoadsByDateRangeAsync(
                    It.Is<DateTime>(start => start == DateTime.Today.AddDays(-7)),
                    It.Is<DateTime>(end => end.Date == DateTime.Today)
                ),
            Times.AtLeastOnce
        );
    }

    [Fact]
    public async Task SearchText_ShouldFilterFuzzilyAcrossEveryColumn_WhenTextChanges()
    {
        var dunnage = CreateDunnageService(
            active:
            (Model_DunnageLoad[])[
                Load(
                    "TEST-40X48",
                    5m,
                    s_operatorEmployeeNumber,
                    location: "TEST-RACK-A",
                    poNumber: "PO-073284"
                ),
                Load(
                    "TEST-ABC123",
                    3m,
                    s_operatorEmployeeNumber,
                    location: "TEST-DOCK",
                    poNumber: "PO-999999"
                ),
            ]
        );
        var viewModel = CreateViewModel(dunnage);
        await viewModel.InitializeAsync();

        viewModel.SearchText = "40x";
        viewModel.Rows.Should().ContainSingle();
        viewModel.Rows[0].PartId.Should().Be("TEST-40X48");

        viewModel.SearchText = "rack";
        viewModel.Rows.Should().ContainSingle();
        viewModel.Rows[0].PartId.Should().Be("TEST-40X48");

        viewModel.SearchText = "abc|999";
        viewModel.Rows.Should().ContainSingle();
        viewModel.Rows[0].PartId.Should().Be("TEST-ABC123");

        viewModel.SearchText = "zzz";
        viewModel.Rows.Should().BeEmpty();
        viewModel.HasNoRows.Should().BeTrue();
        viewModel.EmptyStateText.Should().Be("No lines match the search.");
    }

    [Fact]
    public async Task SelectedSummaryText_ShouldNameTwelveFullSheetsAndOneTwoUpSheet_WhenFiftyLabelsAreTicked()
    {
        var dunnage = CreateDunnageService(
            active: (Model_DunnageLoad[])[Load("TEST-40X48", 50m, s_operatorEmployeeNumber)]
        );
        var viewModel = CreateViewModel(dunnage);

        await viewModel.InitializeAsync();

        viewModel.SelectedSummaryText.Should().Contain("50 cut label(s)");
        viewModel.SelectedSummaryText.Should().Contain("12 full + 1 with 2");
    }

    [Fact]
    public async Task PrintAsync_ShouldSendTheTickedLinesWithTheirCutLabelQuantities_WhenTheOperatorPrints()
    {
        IReadOnlyList<Model_MiniPartLabelContent>? printed = null;
        var labelPrinting = new Mock<IService_LabelPrinting>();
        labelPrinting
            .Setup(service =>
                service.PreviewMiniPartLabelSheetsAsync(
                    It.IsAny<IReadOnlyList<Model_MiniPartLabelContent>>(),
                    It.IsAny<IntPtr>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Returns(
                (IReadOnlyList<Model_MiniPartLabelContent> lines, IntPtr _, CancellationToken _) =>
                {
                    printed = lines;
                    return Task.FromResult(
                        new Model_PrintJobResult
                        {
                            JobId = "job-test",
                            Outcome = Enum_PrintJobOutcome.Sent,
                            PrintTypeKey = "mini-labels",
                            PrinterName = "TEST-PRINTER",
                            PageCount = 13,
                        }
                    );
                }
            );
        var dunnage = CreateDunnageService(
            active:
            (Model_DunnageLoad[])[
                Load("TEST-40X48", 50m, s_operatorEmployeeNumber),
                Load("TEST-DO-NOT-PRINT", 3m, s_operatorEmployeeNumber),
            ]
        );
        var viewModel = CreateViewModel(dunnage, labelPrinting);
        await viewModel.InitializeAsync();
        viewModel.Rows.Single(row => row.PartId == "TEST-DO-NOT-PRINT").IsSelected = false;

        await viewModel.PrintAsync();

        printed.Should().NotBeNull();
        printed!.Should().ContainSingle();
        printed[0].PartId.Should().Be("TEST-40X48");
        printed[0].Quantity.Should().Be(50m);
        viewModel.StatusMessage.Should().Contain("13 labels");
        viewModel.StatusMessage.Should().Contain("TEST-PRINTER");
    }

    [Fact]
    public async Task PrintCommand_ShouldBeDisabled_WhenNoLineIsTicked()
    {
        var dunnage = CreateDunnageService(
            active: (Model_DunnageLoad[])[Load("TEST-40X48", 5m, s_operatorEmployeeNumber)]
        );
        var viewModel = CreateViewModel(dunnage, new Mock<IService_LabelPrinting>());
        await viewModel.InitializeAsync();

        viewModel.DeselectAllCommand.Execute(null);

        viewModel.SelectedCount.Should().Be(0);
        viewModel.CanPrint.Should().BeFalse();
        viewModel.PrintCommand.CanExecute(null).Should().BeFalse();
    }

    [Fact]
    public async Task Row_ShouldRoundAFractionalQuantityUp_WhenTheCutLabelCountIsRead()
    {
        var dunnage = CreateDunnageService(
            active: (Model_DunnageLoad[])[Load("TEST-40X48", 5.2m, s_operatorEmployeeNumber)]
        );
        var viewModel = CreateViewModel(dunnage);

        await viewModel.InitializeAsync();

        viewModel.Rows[0].CutLabels.Should().Be(6);
        viewModel.Rows[0].Sheets.Should().Be(2);
    }

    private static Mock<IService_MySQL_Dunnage> CreateDunnageService(
        IReadOnlyList<Model_DunnageLoad> active,
        IReadOnlyList<Model_DunnageLoad>? history = null
    )
    {
        var dunnage = new Mock<IService_MySQL_Dunnage>();
        dunnage
            .Setup(service => service.GetActiveLabelDataAsync())
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<List<Model_DunnageLoad>>(active.ToList())
            );
        dunnage
            .Setup(service =>
                service.GetLoadsByDateRangeAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<List<Model_DunnageLoad>>(
                    (history ?? (Model_DunnageLoad[])[]).ToList()
                )
            );
        return dunnage;
    }

    private static ViewModel_Dunnage_MiniPartLabels CreateViewModel(
        Mock<IService_MySQL_Dunnage> dunnage,
        Mock<IService_LabelPrinting>? labelPrinting = null
    )
    {
        var sessionManager = new Mock<IService_UserSessionManager>();
        sessionManager
            .SetupGet(service => service.CurrentSession)
            .Returns(
                new Model_UserSession(
                    new Model_User { EmployeeNumber = s_operatorEmployeeNumber }
                )
            );

        return new ViewModel_Dunnage_MiniPartLabels(
            dunnage.Object,
            (labelPrinting ?? new Mock<IService_LabelPrinting>()).Object,
            sessionManager.Object
        );
    }

    private static Model_DunnageLoad Load(
        string partId,
        decimal quantity,
        int employeeNumber,
        string location = "TEST-LOCATION",
        string poNumber = "PO-123456"
    ) =>
        new()
        {
            LoadUuid = Guid.NewGuid(),
            PartId = partId,
            TypeName = "Test Type",
            Quantity = quantity,
            QuantityType = "Skid",
            PoNumber = poNumber,
            Location = location,
            ReceivedDate = DateTime.Today,
            EmployeeNumber = employeeNumber,
            CreatedBy = employeeNumber.ToString(),
        };
}
