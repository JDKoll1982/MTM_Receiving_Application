using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Models;

/// <summary>
/// A history record whose heat/lot is blank keeps that blank in storage and is shown in Edit Mode with
/// the <c>Nothing Entered</c> display fallback (FR-006).
/// </summary>
public sealed class Model_ReceivingLoadHistoryMappingTests
{
    [Fact]
    public void HeatLotNumberDisplay_ShouldShowTheNothingEnteredFallback_WhenTheHistoryRowHeatIsBlank()
    {
        var load = CreateBlankHeatHistoryRow();

        load.HeatLotNumber.Should().BeEmpty("the stored heat/lot stays blank");
        load.HeatLotNumberDisplay.Should().Be(Model_ReceivingLoad.HeatLotDisplayFallback);
        load.HeatLotNumberDisplay.Should().Be("Nothing Entered");
    }

    [Fact]
    public async Task SaveAsync_ShouldKeepTheBlankHeatAndWriteNothing_WhenTheHistoryRowWasNotEdited()
    {
        var row = CreateBlankHeatHistoryRow();
        var mysql = new Mock<IService_MySQL_Receiving>();
        mysql
            .Setup(service =>
                service.GetAllReceivingLoadsAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_ReceivingLoad> { row }
                )
            );

        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            new[] { row },
            mysqlService: mysql.Object
        );
        await viewModel.LoadFromHistoryCommand.ExecuteAsync(null);
        viewModel.CurrentDataSource.Should().Be(Enum_DataSourceType.History);

        await viewModel.SaveCommand.ExecuteAsync(null);

        mysql.Verify(
            service =>
                service.ApplyEditBatchAsync(
                    It.IsAny<Enum_DataSourceType>(),
                    It.IsAny<IReadOnlyList<Model_ReceivingLoad>>(),
                    It.IsAny<IReadOnlyDictionary<string, IReadOnlyList<string>>>(),
                    It.IsAny<IReadOnlyList<Model_ReceivingLoad>>()
                ),
            Times.Never
        );
        row.HeatLotNumber.Should().BeEmpty("the fallback is display-only and never written to storage");
        row.HeatLotNumberDisplay.Should().Be("Nothing Entered");
        viewModel.StatusMessage.Should().Be("No changes to save.");
    }

    [Fact]
    public void EditModeView_ShouldBindTheHeatLotCellToTheDisplayFallback_WhenTheHeatIsBlank()
    {
        var markup = File.ReadAllText(
            FindRepoFile(
                Path.Combine("Module_Receiving", "Views", "View_Receiving_EditMode.xaml")
            )
        );
        var columnMarkup = HeatLotColumnMarkup(markup);

        columnMarkup
            .Should()
            .Contain(
                "HeatLotNumberDisplay",
                "the Edit Mode cell shows the Nothing Entered fallback for a blank heat/lot"
            );
        columnMarkup
            .Should()
            .Contain(
                "HeatLotNumber, Mode=TwoWay",
                "editing the cell still writes the stored heat/lot, not the fallback text"
            );
        columnMarkup
            .Should()
            .NotContain(
                "HeatLotNumberDisplay, Mode=TwoWay",
                "the fallback text must never become a stored value"
            );
    }

    private static Model_ReceivingLoad CreateBlankHeatHistoryRow() =>
        new()
        {
            LoadNumber = 1,
            HistoryRecordID = 7001,
            LoadID = Guid.Empty,
            PartID = "TEST-PART-HEAT",
            WeightQuantity = 1000m,
            HeatLotNumber = string.Empty,
            InitialLocation = "V-F0-07",
            PackagesPerLoad = 1,
        };

    private static string HeatLotColumnMarkup(string markup)
    {
        const string header =
            "Header=\"{x:Bind ViewModel.EditModeColumnHeatLotText, Mode=OneWay}\"";
        const string templateClose = "</controls:DataGridTemplateColumn>";

        var headerIndex = markup.IndexOf(header, StringComparison.Ordinal);
        headerIndex
            .Should()
            .BeGreaterThanOrEqualTo(0, "the grid keeps the heat/lot column header");

        var columnStart = markup.LastIndexOf("<controls:DataGrid", headerIndex, StringComparison.Ordinal);
        columnStart
            .Should()
            .BeGreaterThanOrEqualTo(0, "the header sits inside the grid column element");

        if (markup.AsSpan(columnStart).StartsWith("<controls:DataGridTemplateColumn"))
        {
            var closeIndex = markup.IndexOf(templateClose, headerIndex, StringComparison.Ordinal);
            closeIndex
                .Should()
                .BeGreaterThanOrEqualTo(0, "the template heat/lot column is closed");
            return markup[columnStart..(closeIndex + templateClose.Length)];
        }

        var selfCloseIndex = markup.IndexOf("/>", headerIndex, StringComparison.Ordinal);
        selfCloseIndex
            .Should()
            .BeGreaterThanOrEqualTo(0, "the text heat/lot column is closed");
        return markup[columnStart..(selfCloseIndex + 2)];
    }

    private static string FindRepoFile(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException(
            $"Could not find {relativePath} walking up from {AppContext.BaseDirectory}"
        );
    }
}
