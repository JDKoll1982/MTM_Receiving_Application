using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.ViewModels;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Views;

public sealed class View_Receiving_NonPOEntrySavedReferenceTests
{
    private const string UpdatedBy = "TEST-USER";

    // ── FR-035: each delete button is named for the reference it removes ─────────────────────────

    [Fact]
    public void DeleteAccessibleName_ShouldNameItsSavedReference_ForEachSavedRow()
    {
        var row = new Model_ReceivingNonPOEntryRow(
            new Model_ReceivingNonPOEntry { Id = 1, Value = "STOCK REPLENISHMENT" }
        );

        row.DeleteAccessibleName.Should().Be("Remove saved reference STOCK REPLENISHMENT");
        row.CancelAccessibleName.Should().Be("Keep saved reference STOCK REPLENISHMENT");
    }

    // ── FR-035: deletion asks first, inline, and Cancel is the safe choice ───────────────────────

    [Fact]
    public async Task RequestDelete_ShouldAskInlineWithoutDeleting_WhenTheRowDeleteIsPressed()
    {
        var service = ReceivingService(
            new Model_ReceivingNonPOEntry { Id = 1, Value = "STOCK REPLENISHMENT" },
            new Model_ReceivingNonPOEntry { Id = 2, Value = "SAMPLE RUN" }
        );
        var viewModel = CreateViewModel(service);
        await viewModel.InitializeAsync();
        var row = viewModel.SavedEntries[0];

        viewModel.RequestDeleteCommand.Execute(row);

        row.IsDeletePromptOpen.Should().BeTrue();
        row.IsDeleteButtonEnabled.Should().BeFalse();
        viewModel.SavedEntries.Should().HaveCount(2);
        service.Verify(s => s.DeleteNonPOEntryAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task CancelDelete_ShouldCloseThePromptAndKeepTheReference_WhenCancelIsChosen()
    {
        var service = ReceivingService(
            new Model_ReceivingNonPOEntry { Id = 1, Value = "STOCK REPLENISHMENT" }
        );
        var viewModel = CreateViewModel(service);
        await viewModel.InitializeAsync();
        var row = viewModel.SavedEntries[0];
        viewModel.RequestDeleteCommand.Execute(row);

        viewModel.CancelDeleteCommand.Execute(row);

        row.IsDeletePromptOpen.Should().BeFalse();
        row.IsDeleteButtonEnabled.Should().BeTrue();
        viewModel.SavedEntries.Should().ContainSingle().Which.Should().BeSameAs(row);
        service.Verify(s => s.DeleteNonPOEntryAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task RequestDelete_ShouldCloseTheEarlierPrompt_WhenAnotherRowAsksToBeRemoved()
    {
        var service = ReceivingService(
            new Model_ReceivingNonPOEntry { Id = 1, Value = "STOCK REPLENISHMENT" },
            new Model_ReceivingNonPOEntry { Id = 2, Value = "SAMPLE RUN" }
        );
        var viewModel = CreateViewModel(service);
        await viewModel.InitializeAsync();
        var first = viewModel.SavedEntries[0];
        var second = viewModel.SavedEntries[1];

        viewModel.RequestDeleteCommand.Execute(first);
        viewModel.RequestDeleteCommand.Execute(second);

        first.IsDeletePromptOpen.Should().BeFalse();
        first.IsDeleteButtonEnabled.Should().BeTrue();
        second.IsDeletePromptOpen.Should().BeTrue();
    }

    // ── FR-035: a pending delete disables the button and a double click is ignored ───────────────

    [Fact]
    public async Task ConfirmDeleteAsync_ShouldDisableTheRowDelete_WhileTheDeleteIsInFlight()
    {
        var service = ReceivingService(
            new Model_ReceivingNonPOEntry { Id = 1, Value = "STOCK REPLENISHMENT" }
        );
        var deleteGate = new TaskCompletionSource<Model_Dao_Result>();
        service.Setup(s => s.DeleteNonPOEntryAsync(1)).Returns(deleteGate.Task);
        var viewModel = CreateViewModel(service);
        await viewModel.InitializeAsync();
        var row = viewModel.SavedEntries[0];
        viewModel.RequestDeleteCommand.Execute(row);

        var delete = viewModel.ConfirmDeleteAsync(row);

        row.IsDeletePending.Should().BeTrue();
        row.IsDeleteButtonEnabled.Should().BeFalse();
        row.IsDeletePromptOpen.Should().BeFalse();
        row.IsDeleteRetryVisible.Should().BeFalse();

        deleteGate.SetResult(Model_Dao_Result_Factory.Success());
        await delete;

        viewModel.SavedEntries.Should().BeEmpty();
    }

    [Fact]
    public async Task ConfirmDeleteAsync_ShouldIgnoreASecondDelete_WhenTheFirstDeleteIsStillInFlight()
    {
        var service = ReceivingService(
            new Model_ReceivingNonPOEntry { Id = 1, Value = "STOCK REPLENISHMENT" }
        );
        var deleteGate = new TaskCompletionSource<Model_Dao_Result>();
        service.Setup(s => s.DeleteNonPOEntryAsync(1)).Returns(deleteGate.Task);
        var viewModel = CreateViewModel(service);
        await viewModel.InitializeAsync();
        var row = viewModel.SavedEntries[0];

        var first = viewModel.ConfirmDeleteAsync(row);
        var second = viewModel.ConfirmDeleteAsync(row);
        deleteGate.SetResult(Model_Dao_Result_Factory.Success());
        await Task.WhenAll(first, second);

        service.Verify(s => s.DeleteNonPOEntryAsync(1), Times.Once);
        viewModel.SavedEntries.Should().BeEmpty();
    }

    // ── FR-035: removal moves to the next row ────────────────────────────────────────────────────

    [Fact]
    public async Task ConfirmDeleteAsync_ShouldMoveToTheNextRow_WhenTheSavedReferenceIsRemoved()
    {
        var service = ReceivingService(
            new Model_ReceivingNonPOEntry { Id = 1, Value = "FIRST" },
            new Model_ReceivingNonPOEntry { Id = 2, Value = "SECOND" },
            new Model_ReceivingNonPOEntry { Id = 3, Value = "THIRD" }
        );
        service
            .Setup(s => s.DeleteNonPOEntryAsync(2))
            .ReturnsAsync(Model_Dao_Result_Factory.Success());
        var viewModel = CreateViewModel(service);
        await viewModel.InitializeAsync();
        var removedCount = 0;
        viewModel.RowRemoved += (_, _) => removedCount++;

        await viewModel.ConfirmDeleteAsync(viewModel.SavedEntries[1]);

        removedCount.Should().Be(1);
        viewModel.LastRemovedRowIndex.Should().Be(1);
        viewModel.SavedEntries.Select(row => row.Value).Should().Equal("FIRST", "THIRD");
        viewModel.SavedEntries[viewModel.LastRemovedRowIndex].Value.Should().Be("THIRD");
    }

    // ── FR-035: a failed delete keeps the row and shows its retry ────────────────────────────────

    [Fact]
    public async Task ConfirmDeleteAsync_ShouldKeepTheRowWithAVisibleRetry_WhenTheDeleteFails()
    {
        var service = ReceivingService(
            new Model_ReceivingNonPOEntry { Id = 1, Value = "STOCK REPLENISHMENT" }
        );
        service
            .SetupSequence(s => s.DeleteNonPOEntryAsync(1))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure(
                    "Duplicate entry sp_DeleteNonPOEntry on server MTMFG"
                )
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success());
        var viewModel = CreateViewModel(service);
        await viewModel.InitializeAsync();
        var row = viewModel.SavedEntries[0];
        var removedCount = 0;
        viewModel.RowRemoved += (_, _) => removedCount++;

        await viewModel.ConfirmDeleteAsync(row);

        removedCount.Should().Be(0);
        viewModel.SavedEntries.Should().ContainSingle().Which.Should().BeSameAs(row);
        row.IsDeleteFailed.Should().BeTrue();
        row.IsDeleteRetryVisible.Should().BeTrue();
        row.DeleteFailureText.Should().Contain("Retry");
        row.DeleteFailureText.Should().Contain("Reference ");
        row.DeleteFailureText.Should().NotContain("sp_DeleteNonPOEntry");

        await viewModel.ConfirmDeleteAsync(row);

        removedCount.Should().Be(1);
        viewModel.SavedEntries.Should().BeEmpty();
        row.IsDeleteRetryVisible.Should().BeFalse();
        service.Verify(s => s.DeleteNonPOEntryAsync(1), Times.Exactly(2));
    }

    // ── FR-035: the row markup and the focus move after removal are wired ───────────────────────

    [Fact]
    public void NonPOEntryDialogXaml_ShouldBindEachRowDeleteToItsAccessibleName_ForEachRowButton()
    {
        var content = File.ReadAllText(
            FindRepoFile(
                Path.Combine("Module_Receiving", "Views", "View_Receiving_Dialog_NonPOEntry.xaml")
            )
        );

        Regex.Matches(content, "AutomationProperties\\.Name=\"\\{x:Bind DeleteAccessibleName\\}\"")
            .Count.Should()
            .Be(3, "the row delete, its inline confirmation and its retry each name the reference");
        content.Should().Contain("AutomationProperties.Name=\"{x:Bind CancelAccessibleName}\"");
        content.Should().Contain("x:Bind IsDeletePromptOpen");
        content.Should().Contain("x:Bind IsDeleteRetryVisible");
        content.Should().Contain("x:Bind DeleteFailureText");
        content.Should().Contain("IsEnabled=\"{x:Bind IsDeleteButtonEnabled, Mode=OneWay}\"");
        content.Should().Contain("OnCancelDeleteEntryClick");
        content.Should().Contain("Content=\"Cancel\"");
    }

    [Fact]
    public void NonPOEntryDialogCodeBehind_ShouldMoveFocusToTheNextRow_WhenARowIsRemoved()
    {
        var codeBehind = File.ReadAllText(
            FindRepoFile(
                Path.Combine(
                    "Module_Receiving",
                    "Views",
                    "View_Receiving_Dialog_NonPOEntry.xaml.cs"
                )
            )
        );

        codeBehind.Should().Contain("ViewModel.RowRemoved += OnRowRemoved");
        codeBehind.Should().Contain("ViewModel.LastRemovedRowIndex");
        codeBehind.Should().Contain("SavedEntriesList.SelectedIndex = nextIndex");
        codeBehind.Should().Contain("Focus(FocusState.Programmatic)");
    }

    private static Mock<IService_MySQL_Receiving> ReceivingService(
        params Model_ReceivingNonPOEntry[] entries
    )
    {
        var service = new Mock<IService_MySQL_Receiving>();
        service
            .Setup(s => s.GetNonPOEntriesAsync())
            .ReturnsAsync(Model_Dao_Result_Factory.Success(new List<Model_ReceivingNonPOEntry>(entries)));
        service
            .Setup(s => s.GetNonPOPartDefaultAsync(It.IsAny<string>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success<string?>(null));
        return service;
    }

    private static ViewModel_Receiving_NonPOEntryDialog CreateViewModel(
        Mock<IService_MySQL_Receiving> service
    )
    {
        var errorHandler = new Mock<IService_ErrorHandler>();
        errorHandler
            .Setup(s =>
                s.LogErrorAsync(
                    It.IsAny<string>(),
                    It.IsAny<Enum_ErrorSeverity>(),
                    It.IsAny<Exception?>()
                )
            )
            .Returns(Task.CompletedTask);

        return new ViewModel_Receiving_NonPOEntryDialog(
            service.Object,
            errorHandler.Object,
            null,
            UpdatedBy
        );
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
