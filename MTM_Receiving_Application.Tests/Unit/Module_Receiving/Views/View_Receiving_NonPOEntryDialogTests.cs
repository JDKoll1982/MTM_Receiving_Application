using System;
using System.Collections.Generic;
using System.IO;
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

public sealed class View_Receiving_NonPOEntryDialogTests
{
    private const string UpdatedBy = "TEST-USER";

    // ── FR-025: a late default never overwrites typing and confirmation waits for the default ──

    [Fact]
    public async Task InitializeAsync_ShouldKeepTheTypedReference_WhenThePartDefaultArrivesLate()
    {
        var service = ReceivingService();
        var storedDefault = new TaskCompletionSource<Model_Dao_Result<string?>>();
        service.Setup(s => s.GetNonPOPartDefaultAsync("MMC650")).Returns(storedDefault.Task);
        var viewModel = CreateViewModel(service, partId: "MMC650");

        var initialize = viewModel.InitializeAsync();
        viewModel.ReferenceText = "OPERATOR TYPED";
        viewModel.IsInitialDefaultKnown.Should().BeFalse();
        viewModel.IsConfirmEnabled.Should().BeFalse();

        storedDefault.SetResult(Model_Dao_Result_Factory.Success<string?>("STORED DEFAULT"));
        await initialize;

        viewModel.ReferenceText.Should().Be("OPERATOR TYPED");
        viewModel.IsInitialDefaultKnown.Should().BeTrue();
        viewModel.IsConfirmEnabled.Should().BeTrue();
    }

    [Fact]
    public async Task InitializeAsync_ShouldApplyTheStoredDefault_WhenTheFieldIsUntouched()
    {
        var service = ReceivingService();
        service
            .Setup(s => s.GetNonPOEntriesAsync())
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_ReceivingNonPOEntry>
                    {
                        new() { Id = 7, Value = "STORED DEFAULT" },
                    }
                )
            );
        service
            .Setup(s => s.GetNonPOPartDefaultAsync("MMC650"))
            .ReturnsAsync(Model_Dao_Result_Factory.Success<string?>("STORED DEFAULT"));
        var viewModel = CreateViewModel(service, partId: "MMC650");

        await viewModel.InitializeAsync();

        viewModel.ReferenceText.Should().Be("STORED DEFAULT");
        viewModel.SelectedSavedEntry.Should().NotBeNull();
        viewModel.SelectedSavedEntry!.Value.Should().Be("STORED DEFAULT");
        viewModel.IsInitialDefaultKnown.Should().BeTrue();
        viewModel.IsConfirmEnabled.Should().BeTrue();
    }

    [Fact]
    public async Task ConfirmAsync_ShouldDoNothing_WhenTheInitialDefaultIsStillBeingRead()
    {
        var service = ReceivingService();
        var storedDefault = new TaskCompletionSource<Model_Dao_Result<string?>>();
        service.Setup(s => s.GetNonPOPartDefaultAsync("MMC650")).Returns(storedDefault.Task);
        var viewModel = CreateViewModel(service, partId: "MMC650");
        var acceptedCount = 0;
        viewModel.Accepted += (_, _) => acceptedCount++;

        var initialize = viewModel.InitializeAsync();
        viewModel.ReferenceText = "TYPED REF";
        await viewModel.ConfirmAsync();

        service.Verify(
            s => s.SaveNonPOEntryAsync(It.IsAny<string>(), It.IsAny<string>()),
            Times.Never
        );
        viewModel.Result.Should().BeNull();
        acceptedCount.Should().Be(0);

        storedDefault.SetResult(Model_Dao_Result_Factory.Success<string?>(null));
        await initialize;
        viewModel.IsConfirmEnabled.Should().BeTrue();
    }

    // ── FR-026: a failed write keeps the dialog open with the typed values and a retry ─────────

    [Fact]
    public async Task ConfirmAsync_ShouldKeepTheTypedValuesAndRetry_WhenSavingTheReferenceToListFails()
    {
        var service = ReceivingService();
        service
            .SetupSequence(s => s.SaveNonPOEntryAsync("STOCK REPLENISHMENT", UpdatedBy))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure(
                    "Duplicate entry sp_SaveNonPOEntry on server MTMFG"
                )
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success());
        var viewModel = CreateViewModel(service, partId: null);
        await viewModel.InitializeAsync();
        viewModel.ReferenceText = "STOCK REPLENISHMENT";
        viewModel.SaveForNextTime = true;
        var acceptedCount = 0;
        viewModel.Accepted += (_, _) => acceptedCount++;

        await viewModel.ConfirmAsync();

        viewModel.Result.Should().BeNull();
        acceptedCount.Should().Be(0);
        viewModel.ReferenceText.Should().Be("STOCK REPLENISHMENT");
        viewModel.HasFailure.Should().BeTrue();
        viewModel.FailureMessage.Should().Contain("Retry");
        viewModel.FailureMessage.Should().Contain("Reference ");
        viewModel.FailureMessage.Should().NotContain("sp_SaveNonPOEntry");
        viewModel.IsConfirmEnabled.Should().BeTrue();

        await viewModel.ConfirmAsync();

        viewModel.Result.Should().Be("STOCK REPLENISHMENT");
        acceptedCount.Should().Be(1);
        viewModel.HasFailure.Should().BeFalse();
        service.Verify(
            s => s.SaveNonPOEntryAsync("STOCK REPLENISHMENT", UpdatedBy),
            Times.Exactly(2)
        );
    }

    [Fact]
    public async Task ConfirmAsync_ShouldRetryOnlyTheFailedWrite_WhenUpdatingThePartDefaultFails()
    {
        var service = ReceivingService();
        service
            .Setup(s => s.SaveNonPOEntryAsync("NEW REF", UpdatedBy))
            .ReturnsAsync(Model_Dao_Result_Factory.Success());
        service
            .SetupSequence(s => s.SaveNonPOPartDefaultAsync("MMC650", "NEW REF", UpdatedBy))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure("update failed sp_SaveNonPOPartDefault")
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success());
        var viewModel = CreateViewModel(service, partId: "MMC650");
        await viewModel.InitializeAsync();
        viewModel.ReferenceText = "NEW REF";
        viewModel.SaveForNextTime = true;
        viewModel.UpdatePartDefault = true;

        await viewModel.ConfirmAsync();

        viewModel.Result.Should().BeNull();
        viewModel.ReferenceText.Should().Be("NEW REF");
        viewModel.HasFailure.Should().BeTrue();
        viewModel.FailureMessage.Should().Contain("Retry");
        viewModel.IsConfirmEnabled.Should().BeTrue();

        await viewModel.ConfirmAsync();

        viewModel.Result.Should().Be("NEW REF");
        service.Verify(s => s.SaveNonPOEntryAsync("NEW REF", UpdatedBy), Times.Once);
        service.Verify(
            s => s.SaveNonPOPartDefaultAsync("MMC650", "NEW REF", UpdatedBy),
            Times.Exactly(2)
        );
    }

    [Fact]
    public async Task ConfirmAsync_ShouldAskTheOverwriteInline_WhenThePartHasADifferentStoredDefault()
    {
        var service = ReceivingService();
        service
            .Setup(s => s.GetNonPOPartDefaultAsync("MMC650"))
            .ReturnsAsync(Model_Dao_Result_Factory.Success<string?>("OLD REF"));
        service
            .Setup(s => s.SaveNonPOEntryAsync("NEW REF", UpdatedBy))
            .ReturnsAsync(Model_Dao_Result_Factory.Success());
        service
            .Setup(s => s.SaveNonPOPartDefaultAsync("MMC650", "NEW REF", UpdatedBy))
            .ReturnsAsync(Model_Dao_Result_Factory.Success());
        var viewModel = CreateViewModel(service, partId: "MMC650");
        await viewModel.InitializeAsync();
        viewModel.ReferenceText = "NEW REF";
        viewModel.SaveForNextTime = true;
        viewModel.UpdatePartDefault = true;
        var acceptedCount = 0;
        viewModel.Accepted += (_, _) => acceptedCount++;

        await viewModel.ConfirmAsync();

        viewModel.Result.Should().BeNull();
        acceptedCount.Should().Be(0);
        viewModel.IsOverwritePromptVisible.Should().BeTrue();
        viewModel.OverwritePromptText.Should().Contain("OLD REF");
        viewModel.OverwritePromptText.Should().Contain("NEW REF");
        service.Verify(
            s =>
                s.SaveNonPOPartDefaultAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()
                ),
            Times.Never
        );
        service.Verify(s => s.SaveNonPOEntryAsync("NEW REF", UpdatedBy), Times.Once);

        await viewModel.ConfirmOverwriteAsync();

        viewModel.Result.Should().Be("NEW REF");
        acceptedCount.Should().Be(1);
        viewModel.IsOverwritePromptVisible.Should().BeFalse();
        service.Verify(
            s => s.SaveNonPOPartDefaultAsync("MMC650", "NEW REF", UpdatedBy),
            Times.Once
        );
    }

    [Fact]
    public async Task ConfirmOverwriteAsync_ShouldKeepTheOverwritePromptAndTypedValue_WhenTheDefaultUpdateFails()
    {
        var service = ReceivingService();
        service
            .Setup(s => s.GetNonPOPartDefaultAsync("MMC650"))
            .ReturnsAsync(Model_Dao_Result_Factory.Success<string?>("OLD REF"));
        service
            .SetupSequence(s => s.SaveNonPOPartDefaultAsync("MMC650", "NEW REF", UpdatedBy))
            .ReturnsAsync(Model_Dao_Result_Factory.Failure("update failed"))
            .ReturnsAsync(Model_Dao_Result_Factory.Success());
        var viewModel = CreateViewModel(service, partId: "MMC650");
        await viewModel.InitializeAsync();
        viewModel.ReferenceText = "NEW REF";
        viewModel.SaveForNextTime = false;
        viewModel.UpdatePartDefault = true;
        await viewModel.ConfirmAsync();
        viewModel.IsOverwritePromptVisible.Should().BeTrue();

        await viewModel.ConfirmOverwriteAsync();

        viewModel.Result.Should().BeNull();
        viewModel.ReferenceText.Should().Be("NEW REF");
        viewModel.IsOverwritePromptVisible.Should().BeTrue();
        viewModel.HasFailure.Should().BeTrue();
        viewModel.FailureMessage.Should().Contain("Retry");

        await viewModel.ConfirmOverwriteAsync();

        viewModel.Result.Should().Be("NEW REF");
        viewModel.IsOverwritePromptVisible.Should().BeFalse();
        service.Verify(
            s => s.SaveNonPOPartDefaultAsync("MMC650", "NEW REF", UpdatedBy),
            Times.Exactly(2)
        );
    }

    [Fact]
    public async Task KeepExistingDefaultCommand_ShouldAcceptTheTypedReference_WhenTheStoredDefaultIsKept()
    {
        var service = ReceivingService();
        service
            .Setup(s => s.GetNonPOPartDefaultAsync("MMC650"))
            .ReturnsAsync(Model_Dao_Result_Factory.Success<string?>("OLD REF"));
        var viewModel = CreateViewModel(service, partId: "MMC650");
        await viewModel.InitializeAsync();
        viewModel.ReferenceText = "NEW REF";
        viewModel.SaveForNextTime = false;
        viewModel.UpdatePartDefault = true;
        await viewModel.ConfirmAsync();
        viewModel.IsOverwritePromptVisible.Should().BeTrue();

        viewModel.KeepExistingDefaultCommand.Execute(null);

        viewModel.Result.Should().Be("NEW REF");
        viewModel.IsOverwritePromptVisible.Should().BeFalse();
        service.Verify(
            s =>
                s.SaveNonPOPartDefaultAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()
                ),
            Times.Never
        );
    }

    [Fact]
    public async Task ConfirmAsync_ShouldOnlySaveToList_WhenTheDefaultOptInIsOff()
    {
        var service = ReceivingService();
        service
            .Setup(s => s.SaveNonPOEntryAsync("REF ONLY", UpdatedBy))
            .ReturnsAsync(Model_Dao_Result_Factory.Success());
        var viewModel = CreateViewModel(service, partId: "MMC650");
        await viewModel.InitializeAsync();
        viewModel.ReferenceText = "REF ONLY";
        viewModel.SaveForNextTime = true;
        viewModel.UpdatePartDefault = false;

        await viewModel.ConfirmAsync();

        viewModel.Result.Should().Be("REF ONLY");
        service.Verify(s => s.SaveNonPOEntryAsync("REF ONLY", UpdatedBy), Times.Once);
        service.Verify(
            s =>
                s.SaveNonPOPartDefaultAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()
                ),
            Times.Never
        );
    }

    [Fact]
    public async Task ConfirmAsync_ShouldOnlyUpdateTheDefault_WhenTheListOptInIsOff()
    {
        var service = ReceivingService();
        service
            .Setup(s => s.SaveNonPOPartDefaultAsync("MMC650", "DEFAULT ONLY", UpdatedBy))
            .ReturnsAsync(Model_Dao_Result_Factory.Success());
        var viewModel = CreateViewModel(service, partId: "MMC650");
        await viewModel.InitializeAsync();
        viewModel.ReferenceText = "DEFAULT ONLY";
        viewModel.SaveForNextTime = false;
        viewModel.UpdatePartDefault = true;

        await viewModel.ConfirmAsync();

        viewModel.Result.Should().Be("DEFAULT ONLY");
        service.Verify(
            s => s.SaveNonPOEntryAsync(It.IsAny<string>(), It.IsAny<string>()),
            Times.Never
        );
        service.Verify(
            s => s.SaveNonPOPartDefaultAsync("MMC650", "DEFAULT ONLY", UpdatedBy),
            Times.Once
        );
    }

    [Fact]
    public void NonPOEntryDialogXaml_ShouldShowTheOverwriteAndOptInsInline_WithinTheSameDialog()
    {
        var content = File.ReadAllText(
            FindRepoFile(
                Path.Combine("Module_Receiving", "Views", "View_Receiving_Dialog_NonPOEntry.xaml")
            )
        );

        content.Should().Contain("x:Name=\"OverwritePanel\"");
        content.Should().Contain("ViewModel.IsOverwritePromptVisible");
        content.Should().Contain("x:Name=\"OverwriteButton\"");
        content.Should().Contain("x:Name=\"KeepExistingButton\"");
        content.Should().Contain("OnOverwriteClick");
        content.Should().Contain("OnKeepExistingClick");
        content.Should().Contain("x:Name=\"SaveForNextTimeCheckBox\"");
        content.Should().Contain("x:Name=\"UpdatePartDefaultCheckBox\"");
        Regex.Matches(content, "<ContentDialog(?!\\.)")
            .Count.Should()
            .Be(1, "the overwrite decision is answered inside the same dialog, never in a second one");
    }

    private static Mock<IService_MySQL_Receiving> ReceivingService()
    {
        var service = new Mock<IService_MySQL_Receiving>();
        service
            .Setup(s => s.GetNonPOEntriesAsync())
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_ReceivingNonPOEntry>())
            );
        service
            .Setup(s => s.GetNonPOPartDefaultAsync(It.IsAny<string>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success<string?>(null));
        return service;
    }

    private static ViewModel_Receiving_NonPOEntryDialog CreateViewModel(
        Mock<IService_MySQL_Receiving> service,
        string? partId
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
            partId,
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
