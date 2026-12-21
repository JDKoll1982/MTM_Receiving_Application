using System.Collections.Generic;
using System.ComponentModel;
using System.Threading;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_Scanner.Contracts;
using MTM_Receiving_Application.Module_Scanner.Models;
using MTM_Receiving_Application.Module_Scanner.ViewModels;
using MTM_Receiving_Application.Module_Shared.Contracts.Lookup;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Lookup;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;

namespace MTM_Receiving_Application.Tests.Unit.Module_Scanner.ViewModels;

public sealed class ViewModel_Scanner_WorkbenchTests
{
    // ── ScannerUpdate.md Task 6: baseline input states ───────────────────────────

    [Fact]
    public void BaselineInputStates_ShouldMatchScannerWorkflow_WhenTheWorkbenchIsFresh()
    {
        var viewModel = CreateWorkbenchViewModel();

        viewModel.IsPartEditable.Should().BeTrue();
        viewModel.HasSelectedSessionItem.Should().BeFalse();
        viewModel.IsSendEnabled.Should().BeFalse();
    }

    // ── Inventory window watch: Send gate ───────────────────────────────────────

    [Fact]
    public void IsRemoveSelectedEnabled_ShouldBeFalse_WhenNoLineIsSelected()
    {
        var viewModel = CreateWorkbenchViewModel();
        viewModel.IsInventoryWindowOpen = true;

        viewModel.IsRemoveSelectedEnabled.Should().BeFalse();
    }

    [Fact]
    public void IsRemoveSelectedEnabled_ShouldBeTrue_EvenWhenTheInventoryWindowIsClosed()
    {
        var viewModel = CreateWorkbenchViewModel();
        viewModel.SelectedSessionItem = new Model_ScannerBatchItem { ItemId = Guid.NewGuid() };
        viewModel.IsInventoryWindowOpen = false;

        // Remove Selected drops the row from this session and never reaches Infor Visual,
        // so the window being closed must not take it away.
        viewModel.IsInventoryWindowClosed.Should().BeTrue();
        viewModel.IsRemoveSelectedEnabled.Should().BeTrue();
    }

    [Fact]
    public void IsRemoveSelectedEnabled_ShouldBeTrue_WhenLineSelectedAndWindowOpen()
    {
        var viewModel = CreateWorkbenchViewModel();
        viewModel.SelectedSessionItem = new Model_ScannerBatchItem { ItemId = Guid.NewGuid() };
        viewModel.IsInventoryWindowOpen = true;

        viewModel.IsInventoryWindowClosed.Should().BeFalse();
        viewModel.IsRemoveSelectedEnabled.Should().BeTrue();
    }

    [Fact]
    public void IsSendEnabled_ShouldBeFalse_WhenTheInventoryWindowIsClosed()
    {
        var viewModel = CreateWorkbenchViewModel();
        viewModel.SelectedSessionItem = new Model_ScannerBatchItem
        {
            ValidationState = Enum_ScannerValidationState.Valid,
        };

        viewModel.IsInventoryWindowOpen = false;
        viewModel.IsSendEnabled.Should().BeFalse("Send types into that window");

        viewModel.IsInventoryWindowOpen = true;
        viewModel.IsSendEnabled.Should().BeTrue();
    }

    [Fact]
    public void SendCommand_ShouldNotExecute_WhileTheInventoryWindowIsClosed()
    {
        var viewModel = CreateWorkbenchViewModel();
        viewModel.SelectedSessionItem = new Model_ScannerBatchItem
        {
            ValidationState = Enum_ScannerValidationState.Valid,
        };

        viewModel.IsInventoryWindowOpen = false;
        viewModel.SendSelectedCommand.CanExecute(null).Should().BeFalse();

        viewModel.IsInventoryWindowOpen = true;
        viewModel.SendSelectedCommand.CanExecute(null).Should().BeTrue();
    }

    [Fact]
    public void InventoryWindowClosedMessage_ShouldExplainTheDisabledButton_WhileTheWindowIsClosed()
    {
        var viewModel = CreateWorkbenchViewModel();

        viewModel.InventoryWindowClosedMessage.Should()
            .Be("Inventory Transactions window is closed!");
    }

    [Fact]
    public async Task CheckInventoryWindowAsync_ShouldApplyTheExecutionServiceResult_WhenTheWindowReportsClosed()
    {
        var execution = new Mock<IService_ScannerExecution>();
        execution
            .Setup(service => service.IsInventoryWindowOpen(It.IsAny<Model_ScannerProfile>()))
            .Returns(false);

        var viewModel = CreateWorkbenchViewModel(execution: execution.Object);

        var firstCheck = await viewModel.CheckInventoryWindowAsync(new Model_ScannerProfile());

        firstCheck.Should().BeFalse();
        viewModel.IsInventoryWindowOpen.Should().BeFalse();

        execution
            .Setup(service => service.IsInventoryWindowOpen(It.IsAny<Model_ScannerProfile>()))
            .Returns(true);

        var secondCheck = await viewModel.CheckInventoryWindowAsync(new Model_ScannerProfile());

        secondCheck.Should().BeTrue();
        viewModel.IsInventoryWindowOpen.Should().BeTrue();
    }

    [Fact]
    public async Task CheckInventoryWindowAsync_ShouldResolveTheActiveProfile_WhenNoneIsPassed()
    {
        var workflow = new Mock<IService_ScannerWorkflow>();
        workflow
            .Setup(service => service.GetProfilesAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_ScannerProfile>
                    {
                        new() { ProfileName = "Default", IsDefaultForUser = true },
                    }
                )
            );

        var execution = new Mock<IService_ScannerExecution>();
        execution
            .Setup(service => service.IsInventoryWindowOpen(It.IsAny<Model_ScannerProfile>()))
            .Returns(true);

        var viewModel = CreateWorkbenchViewModel(workflow.Object, execution: execution.Object);

        var isOpen = await viewModel.CheckInventoryWindowAsync();

        isOpen.Should().BeTrue();
        workflow.Verify(
            service => service.GetProfilesAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Fact]
    public void ActivateThenDeactivate_ShouldStartAndStopTheWindowWatch_WithoutThrowing()
    {
        var execution = new Mock<IService_ScannerExecution>();
        execution
            .Setup(service => service.IsInventoryWindowOpen(It.IsAny<Model_ScannerProfile>()))
            .Returns(false);

        var viewModel = CreateWorkbenchViewModel(execution: execution.Object);

        var act = () =>
        {
            viewModel.Activate();
            viewModel.Deactivate();
            // A second cycle must not leave a live token behind.
            viewModel.Activate();
            viewModel.Deactivate();
        };

        act.Should().NotThrow();
    }

    // ── Per-row To/Qty validation (editable table columns) ──────────────────────
    private static Mock<IService_ScannerWorkflow> SetupUpsertWorkflow(
        Model_ScannerBatchSession session
    )
    {
        var workflow = new Mock<IService_ScannerWorkflow>();
        workflow
            .Setup(service =>
                service.UpsertBatchItemAsync(
                    It.IsAny<Model_ScannerBatchSession>(),
                    It.IsAny<Model_ScannerBatchItem>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync((Model_ScannerBatchSession current, Model_ScannerBatchItem item, CancellationToken _) =>
            {
                var index = current.Items.ToList().FindIndex(candidate => candidate.ItemId == item.ItemId);
                if (index >= 0)
                {
                    current.Items[index] = item;
                }
                else
                {
                    item.SequenceNumber = current.Items.Count + 1;
                    current.Items.Add(item);
                }

                current.RecalculateItemCounters();
                return Model_Dao_Result_Factory.Success(current);
            });
        return workflow;
    }

    [Fact]
    public async Task ValidateSessionItemAsync_ShouldSanitize_ToAndMarkValid()
    {
        var session = new Model_ScannerBatchSession { SessionId = Guid.NewGuid() };
        var item = new Model_ScannerBatchItem
        {
            ItemId = Guid.NewGuid(),
            SessionId = session.SessionId,
            SequenceNumber = 1,
            PayloadPartId = "MMCCS00740",
            PayloadFromWarehouse = "002",
            PayloadFromLocation = "V-A1-01",
            PayloadToWarehouse = "002",
            PayloadToLocation = "VA-A001",
            PayloadQuantity = "25",
        };
        session.Items.Add(item);

        var validation = new Mock<IService_ScannerValidation>();
        validation
            .Setup(service =>
                service.ValidateNewItemAsync(
                    It.IsAny<Model_ScannerItemValidationRequest>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new Model_ScannerItemValidationResult
                    {
                        State = Enum_ScannerValidationState.Valid,
                        CanonicalToLocation = "VA-A0-01",
                    }
                )
            );

        var viewModel = CreateWorkbenchViewModel(SetupUpsertWorkflow(session).Object, validation.Object);
        viewModel.CurrentSession = session;
        viewModel.SessionItems = [item];
        viewModel.SelectedSessionItem = item;
        viewModel.IsInventoryWindowOpen = true;

        var result = await viewModel.ValidateSessionItemAsync(item);

        result.Should().NotBeNull();
        item.PayloadToLocation.Should().Be("VA-A0-01");
        item.ValidationState.Should().Be(Enum_ScannerValidationState.Valid);
        viewModel.IsSendEnabled.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateSessionItemAsync_ShouldMarkInvalid_WhenDestinationEmpty()
    {
        var session = new Model_ScannerBatchSession { SessionId = Guid.NewGuid() };
        var item = new Model_ScannerBatchItem
        {
            ItemId = Guid.NewGuid(),
            SessionId = session.SessionId,
            SequenceNumber = 1,
            PayloadPartId = "MMCCS00740",
            PayloadFromWarehouse = "002",
            PayloadFromLocation = "V-A1-01",
            PayloadToWarehouse = "002",
            PayloadQuantity = "25",
        };
        session.Items.Add(item);

        var validation = new Mock<IService_ScannerValidation>();
        validation
            .Setup(service =>
                service.ValidateNewItemAsync(
                    It.IsAny<Model_ScannerItemValidationRequest>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new Model_ScannerItemValidationResult
                    {
                        State = Enum_ScannerValidationState.Invalid,
                    }
                )
            );

        var viewModel = CreateWorkbenchViewModel(SetupUpsertWorkflow(session).Object, validation.Object);
        viewModel.CurrentSession = session;
        viewModel.SessionItems = [item];
        viewModel.SelectedSessionItem = item;

        await viewModel.ValidateSessionItemAsync(item);

        item.ValidationState.Should().Be(Enum_ScannerValidationState.Invalid);
        viewModel.IsSendEnabled.Should().BeFalse();
    }

    [Fact]
    public async Task ValidateSessionItemAsync_ShouldNotReplaceSessionItems_WhenAnItemIsValidated()
    {
        var session = new Model_ScannerBatchSession { SessionId = Guid.NewGuid() };
        var item = new Model_ScannerBatchItem
        {
            ItemId = Guid.NewGuid(),
            SessionId = session.SessionId,
            SequenceNumber = 1,
            PayloadPartId = "MMCCS00740",
            PayloadFromWarehouse = "002",
            PayloadFromLocation = "V-A1-01",
            PayloadToWarehouse = "002",
            PayloadToLocation = "V-A0-01",
            PayloadQuantity = "25",
        };
        session.Items.Add(item);

        var validation = new Mock<IService_ScannerValidation>();
        validation
            .Setup(service =>
                service.ValidateNewItemAsync(
                    It.IsAny<Model_ScannerItemValidationRequest>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new Model_ScannerItemValidationResult { State = Enum_ScannerValidationState.Valid }
                )
            );

        var viewModel = CreateWorkbenchViewModel(SetupUpsertWorkflow(session).Object, validation.Object);
        viewModel.CurrentSession = session;
        viewModel.SessionItems = [item];
        viewModel.SelectedSessionItem = item;
        var sessionItemsBefore = viewModel.SessionItems;

        await viewModel.ValidateSessionItemAsync(item);

        // Regression guard: validation must NOT rebuild SessionItems, which destroyed the
        // ListViewItem containers and made the operator lose focus while tabbing.
        viewModel.SessionItems.Should().BeSameAs(sessionItemsBefore);
        viewModel.SelectedSessionItem.Should().BeSameAs(item);
        item.ValidationState.Should().Be(Enum_ScannerValidationState.Valid);
    }

    [Fact]
    public async Task ValidateSessionItemAsync_ShouldMarkQuantityTooHigh_WhenOverOnHand()
    {
        var session = new Model_ScannerBatchSession { SessionId = Guid.NewGuid() };
        var item = new Model_ScannerBatchItem
        {
            ItemId = Guid.NewGuid(),
            SessionId = session.SessionId,
            SequenceNumber = 1,
            PayloadPartId = "MMCCS00740",
            PayloadFromWarehouse = "002",
            PayloadFromLocation = "V-A1-01",
            PayloadToWarehouse = "002",
            PayloadToLocation = "V-A0-01",
            PayloadQuantity = "30",
            MaxQuantity = 25m,
        };
        session.Items.Add(item);

        var viewModel = CreateWorkbenchViewModel(
            SetupUpsertWorkflow(session).Object,
            new Mock<IService_ScannerValidation>().Object
        );
        viewModel.CurrentSession = session;
        viewModel.SessionItems = [item];
        viewModel.SelectedSessionItem = item;

        await viewModel.ValidateSessionItemAsync(item);

        item.ValidationState.Should().Be(Enum_ScannerValidationState.Invalid);
        item.StatusText.Should().Be("! Qty too High");
        item.StatusIsValid.Should().BeFalse();
        viewModel.IsSendEnabled.Should().BeFalse();
    }

    // ── Shared math quantity box: the committed answer is what gets validated ────

    [Theory]
    [InlineData("12*4", "48")]
    [InlineData("10/4", "3")]
    public async Task ValidateSessionItemAsync_ShouldValidateTheCommittedAnswer_WhenQuantityWasTypedAsMath(
        string typedExpression,
        string expectedCommittedQuantity
    )
    {
        // The shared quantity box reduces the typed math to a whole-number answer before the row
        // is validated, so the value the workflow sees is the answer, not the expression.
        Helper_SharedMathExpression
            .TryEvaluateWholeNumber(typedExpression, out var answer, out _)
            .Should()
            .BeTrue();
        Helper_SharedMathExpression.ToInputText(answer).Should().Be(expectedCommittedQuantity);

        var session = new Model_ScannerBatchSession { SessionId = Guid.NewGuid() };
        var item = new Model_ScannerBatchItem
        {
            ItemId = Guid.NewGuid(),
            SessionId = session.SessionId,
            SequenceNumber = 1,
            PayloadPartId = "MMCCS00740",
            PayloadFromWarehouse = "002",
            PayloadFromLocation = "V-A1-01",
            PayloadToWarehouse = "002",
            PayloadToLocation = "V-A0-01",
            PayloadQuantity = expectedCommittedQuantity,
        };
        session.Items.Add(item);

        Model_ScannerItemValidationRequest? capturedRequest = null;
        var validation = new Mock<IService_ScannerValidation>();
        validation
            .Setup(service =>
                service.ValidateNewItemAsync(
                    It.IsAny<Model_ScannerItemValidationRequest>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Callback<Model_ScannerItemValidationRequest, CancellationToken>(
                (request, _) => capturedRequest = request
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new Model_ScannerItemValidationResult
                    {
                        State = Enum_ScannerValidationState.Valid,
                        CanonicalToLocation = "V-A0-01",
                    }
                )
            );

        var viewModel = CreateWorkbenchViewModel(SetupUpsertWorkflow(session).Object, validation.Object);
        viewModel.CurrentSession = session;
        viewModel.SessionItems = [item];
        viewModel.SelectedSessionItem = item;

        await viewModel.ValidateSessionItemAsync(item);

        capturedRequest.Should().NotBeNull();
        capturedRequest!.Quantity.Should().Be(expectedCommittedQuantity);
        item.ValidationState.Should().Be(Enum_ScannerValidationState.Valid);
    }

    // ── Status button re-checks itself after the To / Qty cell validation runs ────

    [Fact]
    public async Task ValidateSessionItemAsync_ShouldRaiseStatusBindings_SoTheRowIconReChecks()
    {
        // The Status button binds StatusIsValid (icon color) and StatusText (tooltip) one-way, so
        // the row must notify after To / Qty validation for the icon to re-render.
        var session = new Model_ScannerBatchSession { SessionId = Guid.NewGuid() };
        var item = new Model_ScannerBatchItem
        {
            ItemId = Guid.NewGuid(),
            SessionId = session.SessionId,
            SequenceNumber = 1,
            PayloadPartId = "MMCCS00740",
            PayloadFromWarehouse = "002",
            PayloadFromLocation = "V-A1-01",
            PayloadToWarehouse = "002",
            PayloadToLocation = "V-A0-01",
            PayloadQuantity = "25",
        };
        session.Items.Add(item);

        var raised = new List<string>();
        ((INotifyPropertyChanged)item).PropertyChanged += (_, args) =>
            raised.Add(args.PropertyName ?? string.Empty);

        var validation = new Mock<IService_ScannerValidation>();
        validation
            .Setup(service =>
                service.ValidateNewItemAsync(
                    It.IsAny<Model_ScannerItemValidationRequest>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new Model_ScannerItemValidationResult
                    {
                        State = Enum_ScannerValidationState.Valid,
                        CanonicalToLocation = "V-A0-01",
                    }
                )
            );

        var viewModel = CreateWorkbenchViewModel(SetupUpsertWorkflow(session).Object, validation.Object);
        viewModel.CurrentSession = session;
        viewModel.SessionItems = [item];
        viewModel.SelectedSessionItem = item;
        item.ValidationState.Should().Be(Enum_ScannerValidationState.NotValidated);

        await viewModel.ValidateSessionItemAsync(item);

        raised.Should().Contain(nameof(Model_ScannerBatchItem.StatusIsValid));
        raised.Should().Contain(nameof(Model_ScannerBatchItem.StatusText));
        item.StatusIsValid.Should().BeTrue();
        item.StatusText.Should().Be("✅ Ready!");
    }

    [Fact]
    public async Task ValidateSessionItemAsync_ShouldRaiseStatusBindings_WhenTheRowGetsWorse()
    {
        // The reverse direction matters just as much: a row that was valid and becomes invalid
        // must repaint the icon red instead of leaving it green.
        var session = new Model_ScannerBatchSession { SessionId = Guid.NewGuid() };
        var item = new Model_ScannerBatchItem
        {
            ItemId = Guid.NewGuid(),
            SessionId = session.SessionId,
            SequenceNumber = 1,
            PayloadPartId = "MMCCS00740",
            PayloadFromWarehouse = "002",
            PayloadFromLocation = "V-A1-01",
            PayloadToWarehouse = "002",
            PayloadToLocation = "V-A0-01",
            PayloadQuantity = "25",
            MaxQuantity = 25m,
            ValidationState = Enum_ScannerValidationState.Valid,
        };
        session.Items.Add(item);

        var raised = new List<string>();
        ((INotifyPropertyChanged)item).PropertyChanged += (_, args) =>
            raised.Add(args.PropertyName ?? string.Empty);

        var viewModel = CreateWorkbenchViewModel(
            SetupUpsertWorkflow(session).Object,
            new Mock<IService_ScannerValidation>().Object
        );
        viewModel.CurrentSession = session;
        viewModel.SessionItems = [item];
        viewModel.SelectedSessionItem = item;

        // Editing the quantity above the on-hand amount is the Qty-cell validation path.
        item.PayloadQuantity = "30";
        await viewModel.ValidateSessionItemAsync(item);

        raised.Should().Contain(nameof(Model_ScannerBatchItem.StatusIsValid));
        item.StatusIsValid.Should().BeFalse();
        item.StatusText.Should().Be("! Qty too High");
        viewModel.IsSendEnabled.Should().BeFalse();
    }

    // ── ScannerUpdate.md Step 6b-a2: no-stock header error + part refocus ───────

    [Fact]
    public async Task PartValidationCompletedAsync_WithNoStock_ShouldShowHeaderErrorAndRefocusPart()
    {
        var workflow = new Mock<IService_ScannerWorkflow>();
        var validation = new Mock<IService_ScannerValidation>();
        validation
            .Setup(service => service.PartExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(true));
        validation
            .Setup(service =>
                service.GetLocationsWithStockAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<IReadOnlyList<Model_InforVisualMaterialLocationRow>>((Model_InforVisualMaterialLocationRow[])[])
            );

        var viewModel = CreateWorkbenchViewModel(workflow.Object, validation.Object);
        var partFocusRaised = false;
        viewModel.PartIdFocusRequested += () => partFocusRaised = true;

        await viewModel.PartValidationCompletedAsync("MMCCS00740");

        viewModel.IsHeaderErrorVisible.Should().BeTrue();
        viewModel.HeaderErrorText.Should().Contain("does not have any quantity");
        partFocusRaised.Should().BeTrue();
    }

    [Fact]
    public async Task PartValidationCompletedAsync_WithStock_ShouldPopulateListImmediately()
    {
        var session = new Model_ScannerBatchSession { SessionId = Guid.NewGuid() };
        var workflow = SetupUpsertWorkflow(session);
        workflow
            .Setup(service =>
                service.EnsureCurrentSessionAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<Guid>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success(session));

        var validation = new Mock<IService_ScannerValidation>();
        validation
            .Setup(service => service.PartExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(true));
        validation
            .Setup(service =>
                service.GetLocationsWithStockAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<IReadOnlyList<Model_InforVisualMaterialLocationRow>>(
                    (Model_InforVisualMaterialLocationRow[])[
                        new Model_InforVisualMaterialLocationRow
                        {
                            LocationId = "V-A1-01",
                            WarehouseCode = "002",
                            Quantity = 25m,
                        },
                    ]
                )
            );

        var viewModel = CreateWorkbenchViewModel(workflow.Object, validation.Object);
        viewModel.FromLocationInventoryPickerRequested += (_, _, _) =>
            Task.FromResult<IReadOnlyList<Model_ScannerStockPick>>(
                (Model_ScannerStockPick[])[new Model_ScannerStockPick { Location = "V-A1-01", Quantity = "25", OnHand = 25m }]
            );

        await viewModel.EnsureCurrentSessionAsync();
        await viewModel.PartValidationCompletedAsync("MMCCS00740");

        // The list populates immediately after the modal (no staging / Add step).
        viewModel.SessionItems.Should().HaveCount(1);
        var line = viewModel.SessionItems[0];
        line.PayloadFromLocation.Should().Be("V-A1-01");
        line.PayloadQuantity.Should().Be("25");
        line.PayloadToLocation.Should().BeEmpty();
        line.MaxQuantity.Should().Be(25m);
        line.ValidationState.Should().Be(Enum_ScannerValidationState.NotValidated);
        viewModel.NewPartId.Should().BeEmpty();
        viewModel.IsHeaderErrorVisible.Should().BeFalse();
    }

    [Fact]
    public async Task PartValidationCompletedAsync_WhenModalCancelled_ShouldClearPartAndClearRequested()
    {
        var workflow = new Mock<IService_ScannerWorkflow>();
        var validation = new Mock<IService_ScannerValidation>();
        validation
            .Setup(service => service.PartExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(true));
        validation
            .Setup(service =>
                service.GetLocationsWithStockAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<IReadOnlyList<Model_InforVisualMaterialLocationRow>>(
                    (Model_InforVisualMaterialLocationRow[])[new Model_InforVisualMaterialLocationRow { LocationId = "V-A1-01", Quantity = 25m }]
                )
            );

        var viewModel = CreateWorkbenchViewModel(workflow.Object, validation.Object);
        viewModel.FromLocationInventoryPickerRequested += (_, _, _) =>
            Task.FromResult<IReadOnlyList<Model_ScannerStockPick>>((Model_ScannerStockPick[])[]);
        var clearRaised = false;
        viewModel.PartIdClearRequested += () => clearRaised = true;

        await viewModel.PartValidationCompletedAsync("MMCCS00740");

        // Step 6b-a1-b: cancel must clear the part input so the shared lookup cannot
        // re-validate and reopen the modal, and must not add any lines.
        clearRaised.Should().BeTrue();
        viewModel.NewPartId.Should().BeEmpty();
        viewModel.SessionItems.Should().BeEmpty();
        viewModel.IsHeaderErrorVisible.Should().BeFalse();
    }

    [Fact]
    public async Task PartValidationCompletedAsync_WithMultiSelectPicks_ShouldPopulateAllTransactionLines()
    {
        var session = new Model_ScannerBatchSession { SessionId = Guid.NewGuid() };
        var workflow = SetupUpsertWorkflow(session);
        workflow
            .Setup(service =>
                service.EnsureCurrentSessionAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<Guid>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success(session));

        var validation = new Mock<IService_ScannerValidation>();
        validation
            .Setup(service => service.PartExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(true));
        validation
            .Setup(service =>
                service.GetLocationsWithStockAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<IReadOnlyList<Model_InforVisualMaterialLocationRow>>(
                    (Model_InforVisualMaterialLocationRow[])[
                        new Model_InforVisualMaterialLocationRow { LocationId = "V-A1-01", Quantity = 25m },
                        new Model_InforVisualMaterialLocationRow { LocationId = "V-F0-02", Quantity = 10m },
                    ]
                )
            );
        validation
            .Setup(service =>
                service.ValidateNewItemAsync(
                    It.IsAny<Model_ScannerItemValidationRequest>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new Model_ScannerItemValidationResult { State = Enum_ScannerValidationState.Valid }
                )
            );

        var viewModel = CreateWorkbenchViewModel(workflow.Object, validation.Object);
        viewModel.FromLocationInventoryPickerRequested += (_, _, _) =>
            Task.FromResult<IReadOnlyList<Model_ScannerStockPick>>(
                (Model_ScannerStockPick[])[
                    new Model_ScannerStockPick { Location = "V-A1-01", Quantity = "25", TransactionCount = 1 },
                    new Model_ScannerStockPick { Location = "V-F0-02", Quantity = "10", TransactionCount = 2 },
                ]
            );

        await viewModel.EnsureCurrentSessionAsync();
        await viewModel.PartValidationCompletedAsync("MMCCS00740");

        // 1 line from the first pick + 2 lines (qty 1 each) from the second pick,
        // all populated immediately after the modal with an empty destination.
        viewModel.SessionItems.Should().HaveCount(3);
        viewModel.SessionItems[0].PayloadFromLocation.Should().Be("V-A1-01");
        viewModel.SessionItems[0].PayloadQuantity.Should().Be("25");
        viewModel.SessionItems[0].PayloadToLocation.Should().BeEmpty();
        viewModel.SessionItems[1].PayloadFromLocation.Should().Be("V-F0-02");
        viewModel.SessionItems[1].PayloadQuantity.Should().Be("1");
        viewModel.SessionItems[2].PayloadFromLocation.Should().Be("V-F0-02");
        viewModel.SessionItems[2].PayloadQuantity.Should().Be("1");
        viewModel.NewPartId.Should().BeEmpty();
    }

    [Fact]
    public async Task LocationValidationCompletedAsync_WithParts_ShouldPopulateRows()
    {
        var session = new Model_ScannerBatchSession { SessionId = Guid.NewGuid() };
        var workflow = SetupUpsertWorkflow(session);
        workflow
            .Setup(service =>
                service.EnsureCurrentSessionAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<Guid>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success(session));

        var validation = new Mock<IService_ScannerValidation>();
        validation
            .Setup(service =>
                service.ValidateLocationAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new Model_ScannerLocationValidationResult { IsValid = true, CanonicalLocation = "V-F0-01" }
                )
            );
        validation
            .Setup(service =>
                service.GetPartsAtLocationAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<IReadOnlyList<Model_InforVisualMaterialLocationRow>>(
                    (Model_InforVisualMaterialLocationRow[])[
                        new Model_InforVisualMaterialLocationRow
                        {
                            PartId = "MMC0000650",
                            LocationId = "V-F0-01",
                            Quantity = 25m,
                        },
                    ]
                )
            );

        var viewModel = CreateWorkbenchViewModel(workflow.Object, validation.Object);
        viewModel.LocationPartsPickerRequested += (_, _) =>
            Task.FromResult<IReadOnlyList<Model_ScannerStockPick>>(
                (Model_ScannerStockPick[])[new Model_ScannerStockPick { PartId = "MMC0000650", OnHand = 25m, Quantity = "25" }]
            );

        await viewModel.EnsureCurrentSessionAsync();
        await viewModel.LocationValidationCompletedAsync("VF0-01");

        // Location search populates rows with the picked parts and the entered source location.
        viewModel.SessionItems.Should().HaveCount(1);
        var line = viewModel.SessionItems[0];
        line.PayloadPartId.Should().Be("MMC0000650");
        line.PayloadFromLocation.Should().Be("V-F0-01");
        line.MaxQuantity.Should().Be(25m);
        line.ValidationState.Should().Be(Enum_ScannerValidationState.NotValidated);
        viewModel.NewPartId.Should().BeEmpty();
    }

    [Fact]
    public async Task PartValidationCompletedAsync_WhenPartMissing_ShouldShowHeaderError()
    {
        var validation = new Mock<IService_ScannerValidation>();
        validation
            .Setup(service => service.PartExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(false));

        var viewModel = CreateWorkbenchViewModel(validation: validation.Object);

        await viewModel.PartValidationCompletedAsync("NOPE");

        viewModel.IsHeaderErrorVisible.Should().BeTrue();
    }

    // ── Header error (non-blocking, clearable) ──────────────────────────────────

    [Fact]
    public void ClearHeaderError_ShouldHideImmediately_WhenAnErrorIsShowing()
    {
        var viewModel = CreateWorkbenchViewModel();
        viewModel.ShowHeaderError("Some problem");

        viewModel.IsHeaderErrorVisible.Should().BeTrue();

        viewModel.ClearHeaderError();

        viewModel.IsHeaderErrorVisible.Should().BeFalse();
        viewModel.HeaderErrorText.Should().BeEmpty();
    }

    // ── ScannerUpdate.md Task 1/2b: input lockout during automation ─────────────

    [Fact]
    public void InputLockout_ShouldDisableInputs_WhenAutomationRuns()
    {
        var execution = new Mock<IService_ScannerExecution>();
        var viewModel = CreateWorkbenchViewModel(execution: execution.Object);

        execution.SetupGet(service => service.IsAutomationRunning).Returns(true);
        execution.Raise(
            service => service.PropertyChanged += null,
            new PropertyChangedEventArgs(nameof(IService_ScannerExecution.IsAutomationRunning))
        );

        viewModel.IsPartEditable.Should().BeFalse();
        viewModel.IsSendEnabled.Should().BeFalse();
    }

    // ── Send gating: only a validated selected line enables Send ────────────────

    [Fact]
    public void Deactivate_ShouldIgnoreAutomationChanges_WhenDeactivated()
    {
        var execution = new Mock<IService_ScannerExecution>();
        var viewModel = CreateWorkbenchViewModel(execution: execution.Object);

        viewModel.Deactivate();
        execution.SetupGet(service => service.IsAutomationRunning).Returns(true);
        execution.Raise(
            service => service.PropertyChanged += null,
            new PropertyChangedEventArgs(nameof(IService_ScannerExecution.IsAutomationRunning))
        );

        viewModel.IsPartEditable.Should().BeTrue();
    }

    [Fact]
    public void IsSendEnabled_ShouldBeTrueOnly_WhenSelectedLineIsValid()
    {
        var viewModel = CreateWorkbenchViewModel();
        viewModel.IsInventoryWindowOpen = true;

        var item = new Model_ScannerBatchItem { ValidationState = Enum_ScannerValidationState.Invalid };
        viewModel.SelectedSessionItem = item;
        viewModel.IsSendEnabled.Should().BeFalse();

        item.ValidationState = Enum_ScannerValidationState.Valid;
        viewModel.IsSendEnabled.Should().BeTrue();

        viewModel.SelectedSessionItem = null;
        viewModel.IsSendEnabled.Should().BeFalse();
    }

    [Fact]
    public void SendButtonText_ShouldAlwaysBeSend_WhateverTheSelectionState()
    {
        var viewModel = CreateWorkbenchViewModel();

        var item = new Model_ScannerBatchItem { ValidationState = Enum_ScannerValidationState.Invalid };
        viewModel.SelectedSessionItem = item;
        viewModel.SendButtonText.Should().Be("Send");

        item.ValidationState = Enum_ScannerValidationState.Valid;
        viewModel.SendButtonText.Should().Be("Send");

        viewModel.SelectedSessionItem = null;
        viewModel.SendButtonText.Should().Be("Send");
    }

    [Fact]
    public void SearchMode_ShouldSwitchLookupTypeLabelPlaceholder_AndClearPart()
    {
        var viewModel = CreateWorkbenchViewModel();
        viewModel.NewPartId = "MMCCS00740";

        viewModel.LookupType.Should().Be(Enum_SharedLookupType.PartNumber);
        viewModel.LookupHeaderText.Should().Be("Part");
        viewModel.LookupPlaceholderText.Should().Be("Enter part number");
        viewModel.LookupTrailingGlyph.Should().BeEmpty();

        viewModel.IsLocationModeEnabled = true;

        viewModel.SearchMode.Should().Be(Enum_ScannerSearchMode.Location);
        viewModel.LookupType.Should().Be(Enum_SharedLookupType.Location);
        viewModel.LookupHeaderText.Should().Be("Location");
        viewModel.LookupPlaceholderText.Should().Be("Enter location");
        viewModel.LookupTrailingGlyph.Should().Be("\uE707");
        viewModel.NewPartId.Should().BeEmpty();
    }

    [Fact]
    public async Task SendSelectedCommand_ShouldSendTheSelectedLine_Only()
    {
        var session = new Model_ScannerBatchSession { SessionId = Guid.NewGuid() };
        var item = new Model_ScannerBatchItem
        {
            ItemId = Guid.NewGuid(),
            SessionId = session.SessionId,
            SequenceNumber = 1,
            PayloadPartId = "MMCCS00740",
            PayloadQuantity = "5",
            PayloadFromWarehouse = "002",
            PayloadFromLocation = "V-A1-01",
            PayloadToWarehouse = "002",
            PayloadToLocation = "R-05",
            ValidationState = Enum_ScannerValidationState.Valid,
            ExecutionState = Enum_ScannerExecutionState.Waiting,
        };
        session.Items.Add(item);

        var execution = new Mock<IService_ScannerExecution>();
        execution
            .Setup(service =>
                service.SendSpecificItemAsync(
                    It.IsAny<Model_ScannerBatchSession>(),
                    It.IsAny<Model_ScannerBatchItem>(),
                    It.IsAny<Model_ScannerProfile>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success(new Model_ScannerExecutionOutcome { SentCount = 1 }));

        var validation = new Mock<IService_ScannerValidation>();
        validation
            .Setup(service =>
                service.TransferSavedSinceAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<decimal>(),
                    It.IsAny<DateTime>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success(false));

        var viewModel = CreateWorkbenchViewModel(
            new Mock<IService_ScannerWorkflow>().Object,
            validation.Object,
            execution.Object
        );
        viewModel.TransferConfirmTimeout = TimeSpan.FromMilliseconds(1);
        viewModel.TransferConfirmPollInterval = TimeSpan.FromMilliseconds(1);
        viewModel.CurrentSession = session;
        viewModel.SessionItems = [.. session.Items];
        viewModel.SelectedSessionItem = item;

        await viewModel.SendSelectedCommand.ExecuteAsync(null);

        execution.Verify(
            service => service.SendSpecificItemAsync(
                session,
                item,
                It.IsAny<Model_ScannerProfile>(),
                It.IsAny<CancellationToken>()
            ),
            Times.Once
        );
    }

    [Fact]
    public async Task SendSelectedCommand_ShouldNotSend_WhenSelectedLineInvalid()
    {
        var execution = new Mock<IService_ScannerExecution>();
        var session = new Model_ScannerBatchSession { SessionId = Guid.NewGuid() };
        var item = new Model_ScannerBatchItem
        {
            ItemId = Guid.NewGuid(),
            SessionId = session.SessionId,
            SequenceNumber = 1,
            PayloadPartId = "MMCCS00740",
            PayloadQuantity = "5",
            PayloadFromWarehouse = "002",
            PayloadFromLocation = "V-A1-01",
            PayloadToWarehouse = "002",
            PayloadToLocation = "R-05",
            ValidationState = Enum_ScannerValidationState.Invalid,
            ExecutionState = Enum_ScannerExecutionState.Waiting,
        };
        session.Items.Add(item);

        var viewModel = CreateWorkbenchViewModel(execution: execution.Object);
        viewModel.CurrentSession = session;
        viewModel.SessionItems = [.. session.Items];
        viewModel.SelectedSessionItem = item;

        await viewModel.SendSelectedCommand.ExecuteAsync(null);

        // Invalid line -> the "Validate" popup path (window root unavailable -> status);
        // the execution service must never be called.
        execution.Verify(
            service => service.SendSpecificItemAsync(
                It.IsAny<Model_ScannerBatchSession>(),
                It.IsAny<Model_ScannerBatchItem>(),
                It.IsAny<Model_ScannerProfile>(),
                It.IsAny<CancellationToken>()
            ),
            Times.Never
        );
    }

    [Fact]
    public async Task OpenInventoryCommand_ShouldOpenThe_InventoryWindow()
    {
        var execution = new Mock<IService_ScannerExecution>();
        execution
            .Setup(service =>
                service.OpenInventoryWindowAsync(
                    It.IsAny<Model_ScannerProfile>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var viewModel = CreateWorkbenchViewModel(execution: execution.Object);

        await viewModel.OpenInventoryCommand.ExecuteAsync(null);

        execution.Verify(
            service => service.OpenInventoryWindowAsync(
                It.IsAny<Model_ScannerProfile>(),
                It.IsAny<CancellationToken>()
            ),
            Times.Once
        );
    }

    // ── Clear List ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task ClearListCommand_ShouldEmptyTheCurrentList_WhenTheSessionHoldsItems()
    {
        var workflow = new Mock<IService_ScannerWorkflow>();
        var session = new Model_ScannerBatchSession { SessionId = Guid.NewGuid() };
        session.Items.Add(
            new Model_ScannerBatchItem
            {
                ItemId = Guid.NewGuid(),
                SessionId = session.SessionId,
                SequenceNumber = 1,
                PayloadPartId = "MMCCS00740",
            }
        );
        session.RecalculateItemCounters();

        workflow
            .Setup(service =>
                service.EnsureCurrentSessionAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<Guid>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success(session));
        workflow
            .Setup(service =>
                service.GetProfilesAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_ScannerProfile>())
            );
        workflow
            .Setup(service =>
                service.ReplaceSessionItemsAsync(
                    It.IsAny<Model_ScannerBatchSession>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                (Model_ScannerBatchSession session, CancellationToken _) =>
                    Model_Dao_Result_Factory.Success(session)
            );

        var viewModel = CreateWorkbenchViewModel(workflow.Object);
        await viewModel.EnsureCurrentSessionAsync();

        viewModel.SessionItems.Should().HaveCount(1);

        await viewModel.ClearListCommand.ExecuteAsync(null);

        viewModel.SessionItems.Should().BeEmpty();
        viewModel.HasActiveSession.Should().BeTrue();
    }

    // ── Remove Selected ─────────────────────────────────────────────────────────

    [Fact]
    public async Task RemoveSelectedSessionItemCommand_ShouldRemoveSelectedAndPersist_WhenAnItemIsSelected()
    {
        var workflow = new Mock<IService_ScannerWorkflow>();
        var session = new Model_ScannerBatchSession { SessionId = Guid.NewGuid() };
        var first = new Model_ScannerBatchItem
        {
            ItemId = Guid.NewGuid(),
            SessionId = session.SessionId,
            SequenceNumber = 1,
            PayloadPartId = "MMCCS00740",
        };
        var second = new Model_ScannerBatchItem
        {
            ItemId = Guid.NewGuid(),
            SessionId = session.SessionId,
            SequenceNumber = 2,
            PayloadPartId = "MMF0001",
        };
        session.Items.Add(first);
        session.Items.Add(second);
        session.RecalculateItemCounters();

        workflow
            .Setup(service =>
                service.EnsureCurrentSessionAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<Guid>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success(session));
        workflow
            .Setup(service =>
                service.GetProfilesAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_ScannerProfile>())
            );
        workflow
            .Setup(service =>
                service.ReplaceSessionItemsAsync(
                    It.IsAny<Model_ScannerBatchSession>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                (Model_ScannerBatchSession s, CancellationToken _) =>
                    Model_Dao_Result_Factory.Success(s)
            );

        var viewModel = CreateWorkbenchViewModel(workflow.Object);
        await viewModel.EnsureCurrentSessionAsync();

        viewModel.SelectedSessionItem = first;
        var removedId = first.ItemId;

        await viewModel.RemoveSelectedSessionItemCommand.ExecuteAsync(null);

        viewModel.SessionItems.Should().HaveCount(1);
        viewModel.SessionItems.Should().NotContain(item => item.ItemId == removedId);
        viewModel.HasSelectedSessionItem.Should().BeTrue();
    }

    // ── Edge-case fixes: part-not-found message, duplicates, reentrancy, skip-valid ──

    [Fact]
    public async Task PartValidationCompletedAsync_WhenPartDoesNotExist_ShouldShowPartNotFoundMessage()
    {
        var validation = new Mock<IService_ScannerValidation>();
        validation
            .Setup(service => service.PartExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(false));

        var viewModel = CreateWorkbenchViewModel(validation: validation.Object);
        var partFocusRaised = false;
        viewModel.PartIdFocusRequested += () => partFocusRaised = true;

        await viewModel.PartValidationCompletedAsync("NOPE123");

        // "Part not found" is a distinct message from "no stock in-house", and the part box
        // regains focus so the operator can correct the number.
        viewModel.IsHeaderErrorVisible.Should().BeTrue();
        viewModel.HeaderErrorText.Should().Contain("was not found");
        partFocusRaised.Should().BeTrue();
    }

    [Fact]
    public async Task PartValidationCompletedAsync_WithDuplicatePicksDeclined_ShouldNotAddLines()
    {
        var session = new Model_ScannerBatchSession { SessionId = Guid.NewGuid() };
        session.Items.Add(
            new Model_ScannerBatchItem
            {
                ItemId = Guid.NewGuid(),
                SessionId = session.SessionId,
                SequenceNumber = 1,
                PayloadPartId = "MMC0000650",
                PayloadFromWarehouse = "002",
                PayloadFromLocation = "V-A1-01",
                PayloadToWarehouse = "002",
                PayloadQuantity = "25",
            }
        );

        var validation = new Mock<IService_ScannerValidation>();
        validation
            .Setup(service => service.PartExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(true));
        validation
            .Setup(service =>
                service.GetLocationsWithStockAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<IReadOnlyList<Model_InforVisualMaterialLocationRow>>(
                    (Model_InforVisualMaterialLocationRow[])[new Model_InforVisualMaterialLocationRow { LocationId = "V-A1-01", Quantity = 25m }]
                )
            );

        var viewModel = CreateWorkbenchViewModel(validation: validation.Object);
        viewModel.CurrentSession = session;
        viewModel.SessionItems = [.. session.Items];
        viewModel.FromLocationInventoryPickerRequested += (_, _, _) =>
            Task.FromResult<IReadOnlyList<Model_ScannerStockPick>>(
                (Model_ScannerStockPick[])[new Model_ScannerStockPick { Location = "V-A1-01", Quantity = "25", OnHand = 25m }]
            );
        viewModel.DuplicateAddConfirmationRequested += _ => Task.FromResult(false);

        await viewModel.PartValidationCompletedAsync("MMC0000650");

        // The duplicate warning is declined, so nothing is added and the part box is cleared.
        viewModel.SessionItems.Should().HaveCount(1);
        viewModel.NewPartId.Should().BeEmpty();
    }

    [Fact]
    public async Task PartValidationCompletedAsync_WithDuplicatePicksConfirmed_ShouldAddLines()
    {
        var session = new Model_ScannerBatchSession { SessionId = Guid.NewGuid() };
        session.Items.Add(
            new Model_ScannerBatchItem
            {
                ItemId = Guid.NewGuid(),
                SessionId = session.SessionId,
                SequenceNumber = 1,
                PayloadPartId = "MMC0000650",
                PayloadFromWarehouse = "002",
                PayloadFromLocation = "V-A1-01",
                PayloadToWarehouse = "002",
                PayloadQuantity = "25",
            }
        );

        var validation = new Mock<IService_ScannerValidation>();
        validation
            .Setup(service => service.PartExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(true));
        validation
            .Setup(service =>
                service.GetLocationsWithStockAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<IReadOnlyList<Model_InforVisualMaterialLocationRow>>(
                    (Model_InforVisualMaterialLocationRow[])[new Model_InforVisualMaterialLocationRow { LocationId = "V-A1-01", Quantity = 25m }]
                )
            );

        var viewModel = CreateWorkbenchViewModel(SetupUpsertWorkflow(session).Object, validation.Object);
        viewModel.CurrentSession = session;
        viewModel.SessionItems = [.. session.Items];
        viewModel.FromLocationInventoryPickerRequested += (_, _, _) =>
            Task.FromResult<IReadOnlyList<Model_ScannerStockPick>>(
                (Model_ScannerStockPick[])[new Model_ScannerStockPick { Location = "V-A1-01", Quantity = "25", OnHand = 25m }]
            );
        viewModel.DuplicateAddConfirmationRequested += _ => Task.FromResult(true);

        await viewModel.PartValidationCompletedAsync("MMC0000650");

        // The duplicate warning is accepted, so the new line is added alongside the existing one.
        viewModel.SessionItems.Should().HaveCount(2);
    }

    [Fact]
    public async Task PartValidationCompletedAsync_ShouldIgnoreSecondRun_WhileFirstIsRunning()
    {
        var validation = new Mock<IService_ScannerValidation>();
        validation
            .Setup(service => service.PartExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(true));
        validation
            .Setup(service =>
                service.GetLocationsWithStockAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<IReadOnlyList<Model_InforVisualMaterialLocationRow>>(
                    (Model_InforVisualMaterialLocationRow[])[new Model_InforVisualMaterialLocationRow { LocationId = "V-A1-01", Quantity = 25m }]
                )
            );

        var viewModel = CreateWorkbenchViewModel(validation: validation.Object);
        var pickerGate = new TaskCompletionSource<IReadOnlyList<Model_ScannerStockPick>>(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        viewModel.FromLocationInventoryPickerRequested += (_, _, _) => pickerGate.Task;

        // Start the first validation; it reaches the picker and suspends (guard is now set).
        var firstRun = viewModel.PartValidationCompletedAsync("MMC0000650");

        // A second trigger while the first is in flight must be ignored entirely.
        await viewModel.PartValidationCompletedAsync("MMC0000650");

        pickerGate.SetResult((Model_ScannerStockPick[])[]);
        await firstRun;

        validation.Verify(
            service => service.PartExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Fact]
    public async Task CheckAllCommand_ShouldOnlyValidateRows_NotAlreadyValid()
    {
        var session = new Model_ScannerBatchSession { SessionId = Guid.NewGuid() };
        var validItem = new Model_ScannerBatchItem
        {
            ItemId = Guid.NewGuid(),
            SessionId = session.SessionId,
            SequenceNumber = 1,
            PayloadPartId = "MMC0000650",
            PayloadFromWarehouse = "002",
            PayloadFromLocation = "V-A1-01",
            PayloadToWarehouse = "002",
            PayloadToLocation = "R-05",
            PayloadQuantity = "5",
            ValidationState = Enum_ScannerValidationState.Valid,
        };
        var newItem = new Model_ScannerBatchItem
        {
            ItemId = Guid.NewGuid(),
            SessionId = session.SessionId,
            SequenceNumber = 2,
            PayloadPartId = "MMC0000651",
            PayloadFromWarehouse = "002",
            PayloadFromLocation = "V-A1-02",
            PayloadToWarehouse = "002",
            PayloadToLocation = "R-06",
            PayloadQuantity = "2",
            ValidationState = Enum_ScannerValidationState.NotValidated,
        };
        session.Items.Add(validItem);
        session.Items.Add(newItem);

        var validation = new Mock<IService_ScannerValidation>();
        validation
            .Setup(service =>
                service.ValidateNewItemAsync(
                    It.IsAny<Model_ScannerItemValidationRequest>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new Model_ScannerItemValidationResult { State = Enum_ScannerValidationState.Valid }
                )
            );

        var viewModel = CreateWorkbenchViewModel(SetupUpsertWorkflow(session).Object, validation.Object);
        viewModel.CurrentSession = session;
        viewModel.SessionItems = [.. session.Items];

        await viewModel.CheckAllCommand.ExecuteAsync(null);

        // Only the not-yet-valid row is validated; the already-valid row is left untouched.
        validation.Verify(
            service =>
                service.ValidateNewItemAsync(
                    It.IsAny<Model_ScannerItemValidationRequest>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
        newItem.ValidationState.Should().Be(Enum_ScannerValidationState.Valid);
        validItem.ValidationState.Should().Be(Enum_ScannerValidationState.Valid);
    }

    [Fact]
    public async Task RevalidateResumedValidItemsAsync_ShouldRevalidate_OnlyPreviouslyValidWaitingRows()
    {
        var session = new Model_ScannerBatchSession { SessionId = Guid.NewGuid() };
        var resumedValid = new Model_ScannerBatchItem
        {
            ItemId = Guid.NewGuid(),
            SessionId = session.SessionId,
            SequenceNumber = 1,
            PayloadPartId = "MMC0000650",
            PayloadFromWarehouse = "002",
            PayloadFromLocation = "V-A1-01",
            PayloadToWarehouse = "002",
            PayloadToLocation = "R-05",
            PayloadQuantity = "5",
            ValidationState = Enum_ScannerValidationState.Valid,
            ExecutionState = Enum_ScannerExecutionState.Waiting,
            MaxQuantity = null,
        };
        var notValidated = new Model_ScannerBatchItem
        {
            ItemId = Guid.NewGuid(),
            SessionId = session.SessionId,
            SequenceNumber = 2,
            PayloadPartId = "MMC0000651",
            PayloadFromWarehouse = "002",
            PayloadFromLocation = "V-A1-02",
            PayloadToWarehouse = "002",
            PayloadQuantity = "1",
            ValidationState = Enum_ScannerValidationState.NotValidated,
            ExecutionState = Enum_ScannerExecutionState.Waiting,
            MaxQuantity = null,
        };
        session.Items.Add(resumedValid);
        session.Items.Add(notValidated);

        var validation = new Mock<IService_ScannerValidation>();
        validation
            .Setup(service =>
                service.ValidateNewItemAsync(
                    It.IsAny<Model_ScannerItemValidationRequest>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new Model_ScannerItemValidationResult
                    {
                        State = Enum_ScannerValidationState.Valid,
                        MaxQuantity = 25m,
                    }
                )
            );

        var viewModel = CreateWorkbenchViewModel(SetupUpsertWorkflow(session).Object, validation.Object);
        viewModel.CurrentSession = session;
        viewModel.SessionItems = [.. session.Items];

        await viewModel.RevalidateResumedValidItemsAsync();

        // Only the resumed-valid waiting row is rechecked; it regains its on-hand guard.
        validation.Verify(
            service =>
                service.ValidateNewItemAsync(
                    It.IsAny<Model_ScannerItemValidationRequest>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
        resumedValid.MaxQuantity.Should().Be(25m);
        notValidated.MaxQuantity.Should().BeNull();
        notValidated.ValidationState.Should().Be(Enum_ScannerValidationState.NotValidated);
    }

    // ── Send confirmation: always ask Yes/No, one line per click ────────────────

    [Fact]
    public async Task SendSelectedCommand_WhenSent_ShouldShowPromptAndNotAutoRemove()
    {
        var session = new Model_ScannerBatchSession { SessionId = Guid.NewGuid() };
        var item = new Model_ScannerBatchItem
        {
            ItemId = Guid.NewGuid(),
            SessionId = session.SessionId,
            SequenceNumber = 1,
            PayloadPartId = "MMCCS00740",
            PayloadFromLocation = "V-A1-01",
            PayloadToLocation = "R-05",
            PayloadQuantity = "5",
            ValidationState = Enum_ScannerValidationState.Valid,
            ExecutionState = Enum_ScannerExecutionState.Waiting,
        };
        session.Items.Add(item);

        var execution = new Mock<IService_ScannerExecution>();
        execution
            .Setup(service =>
                service.SendSpecificItemAsync(
                    It.IsAny<Model_ScannerBatchSession>(),
                    It.IsAny<Model_ScannerBatchItem>(),
                    It.IsAny<Model_ScannerProfile>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success(new Model_ScannerExecutionOutcome { SentCount = 1 }));

        var workflow = new Mock<IService_ScannerWorkflow>();
        var viewModel = CreateWorkbenchViewModel(workflow.Object, execution: execution.Object);
        viewModel.CurrentSession = session;
        viewModel.SessionItems = [.. session.Items];
        viewModel.SelectedSessionItem = item;

        await viewModel.SendSelectedCommand.ExecuteAsync(null);

        // After a successful send the app must ask the operator (Yes/No) instead of
        // auto-removing the line or polling Infor Visual to decide for them.
        viewModel.IsSendPromptVisible.Should().BeTrue();
        viewModel.SessionItems.Should().HaveCount(1);
        workflow.Verify(
            service =>
                service.ReplaceSessionItemsAsync(
                    It.IsAny<Model_ScannerBatchSession>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
    }

    [Fact]
    public async Task ConfirmSavedCommand_ShouldClear_OnlyTheSentLineAndSelectTheNext()
    {
        var session = new Model_ScannerBatchSession { SessionId = Guid.NewGuid() };
        var first = new Model_ScannerBatchItem
        {
            ItemId = Guid.NewGuid(),
            SessionId = session.SessionId,
            SequenceNumber = 1,
            PayloadPartId = "MMCCS00740",
            PayloadFromLocation = "V-A1-01",
            PayloadToLocation = "R-05",
            PayloadQuantity = "5",
            ValidationState = Enum_ScannerValidationState.Valid,
            ExecutionState = Enum_ScannerExecutionState.Waiting,
        };
        var second = new Model_ScannerBatchItem
        {
            ItemId = Guid.NewGuid(),
            SessionId = session.SessionId,
            SequenceNumber = 2,
            PayloadPartId = "MMC0000650",
            PayloadFromLocation = "V-A1-02",
            PayloadToLocation = "R-06",
            PayloadQuantity = "2",
            ValidationState = Enum_ScannerValidationState.Valid,
            ExecutionState = Enum_ScannerExecutionState.Waiting,
        };
        session.Items.Add(first);
        session.Items.Add(second);

        var execution = new Mock<IService_ScannerExecution>();
        execution
            .Setup(service =>
                service.SendSpecificItemAsync(
                    It.IsAny<Model_ScannerBatchSession>(),
                    It.IsAny<Model_ScannerBatchItem>(),
                    It.IsAny<Model_ScannerProfile>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success(new Model_ScannerExecutionOutcome { SentCount = 1 }));

        var workflow = new Mock<IService_ScannerWorkflow>();
        workflow
            .Setup(service =>
                service.ReplaceSessionItemsAsync(
                    It.IsAny<Model_ScannerBatchSession>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                (Model_ScannerBatchSession current, CancellationToken _) =>
                    Model_Dao_Result_Factory.Success(current)
            );

        var viewModel = CreateWorkbenchViewModel(workflow.Object, execution: execution.Object);
        viewModel.CurrentSession = session;
        viewModel.SessionItems = [.. session.Items];
        viewModel.SelectedSessionItem = first;

        await viewModel.SendSelectedCommand.ExecuteAsync(null);
        await viewModel.ConfirmSavedCommand.ExecuteAsync(null);

        // Yes clears only the sent line, keeps the rest, and selects the next line.
        viewModel.IsSendPromptVisible.Should().BeFalse();
        viewModel.SessionItems.Should().HaveCount(1);
        viewModel.SessionItems.Should().ContainSingle().Which.ItemId.Should().Be(second.ItemId);
        viewModel.SelectedSessionItem.Should().NotBeNull();
        viewModel.SelectedSessionItem!.ItemId.Should().Be(second.ItemId);
    }

    [Fact]
    public async Task ConfirmNotSavedCommand_ShouldKeepTheLineWaiting_ForRetry()
    {
        var session = new Model_ScannerBatchSession { SessionId = Guid.NewGuid() };
        var first = new Model_ScannerBatchItem
        {
            ItemId = Guid.NewGuid(),
            SessionId = session.SessionId,
            SequenceNumber = 1,
            PayloadPartId = "MMCCS00740",
            PayloadFromLocation = "V-A1-01",
            PayloadToLocation = "R-05",
            PayloadQuantity = "5",
            ValidationState = Enum_ScannerValidationState.Valid,
            ExecutionState = Enum_ScannerExecutionState.Waiting,
        };
        session.Items.Add(first);

        var execution = new Mock<IService_ScannerExecution>();
        execution
            .Setup(service =>
                service.SendSpecificItemAsync(
                    It.IsAny<Model_ScannerBatchSession>(),
                    It.IsAny<Model_ScannerBatchItem>(),
                    It.IsAny<Model_ScannerProfile>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success(new Model_ScannerExecutionOutcome { SentCount = 1 }));

        var viewModel = CreateWorkbenchViewModel(SetupUpsertWorkflow(session).Object, execution: execution.Object);
        viewModel.CurrentSession = session;
        viewModel.SessionItems = [.. session.Items];
        viewModel.SelectedSessionItem = first;

        await viewModel.SendSelectedCommand.ExecuteAsync(null);

        // Simulate the real execution service having marked the line sent before the operator
        // reported the transfer did not save in Infor Visual.
        first.ExecutionState = Enum_ScannerExecutionState.Sent;
        first.SentUtc = DateTime.UtcNow;

        await viewModel.ConfirmNotSavedCommand.ExecuteAsync(null);

        // No keeps the line, restores it to never-sent so it can be sent again, and keeps the
        // rest of the list untouched.
        viewModel.IsSendPromptVisible.Should().BeFalse();
        viewModel.SessionItems.Should().HaveCount(1);
        first.ExecutionState.Should().Be(Enum_ScannerExecutionState.Waiting);
        first.SentUtc.Should().BeNull();
        viewModel.SelectedSessionItem.Should().BeSameAs(first);
    }

    // ── Location range (Location mode + range toggle) ───────────────────────────

    [Fact]
    public void LocationRange_ShouldReplaceTheSingleLookup_OnlyInLocationMode()
    {
        var viewModel = CreateWorkbenchViewModel();

        viewModel.IsLocationRangeToggleVisible.Should().BeFalse();
        viewModel.IsSingleLocationLookupVisible.Should().BeTrue();

        viewModel.IsLocationModeEnabled = true;
        viewModel.IsLocationRangeEnabled = true;

        viewModel.IsLocationRangeToggleVisible.Should().BeTrue();
        viewModel.IsLocationRangeInputVisible.Should().BeTrue();
        viewModel.IsSingleLocationLookupVisible.Should().BeFalse();
    }

    [Fact]
    public void LocationRange_ShouldReturnToTheSingleLookup_WhenSearchBySwitchesBackToPart()
    {
        var viewModel = CreateWorkbenchViewModel();
        viewModel.IsLocationModeEnabled = true;
        viewModel.IsLocationRangeEnabled = true;

        viewModel.IsLocationModeEnabled = false;

        viewModel.IsLocationRangeEnabled.Should().BeFalse();
        viewModel.IsLocationRangeInputVisible.Should().BeFalse();
        viewModel.IsSingleLocationLookupVisible.Should().BeTrue();
    }

    [Fact]
    public async Task LocationRangeValidationCompletedAsync_ShouldPopulateRows_FromEveryPickedLocation()
    {
        var session = new Model_ScannerBatchSession { SessionId = Guid.NewGuid() };
        var workflow = SetupUpsertWorkflow(session);
        workflow
            .Setup(service =>
                service.EnsureCurrentSessionAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<Guid>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success(session));

        var validation = new Mock<IService_ScannerValidation>();
        validation
            .Setup(service =>
                service.GetPartsAtLocationAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                (string locationId, string warehouseCode, CancellationToken _) =>
                    Model_Dao_Result_Factory.Success<IReadOnlyList<Model_InforVisualMaterialLocationRow>>(
                        (Model_InforVisualMaterialLocationRow[])[
                            new Model_InforVisualMaterialLocationRow
                            {
                                PartId = "MMC0000650",
                                LocationId = locationId,
                                WarehouseCode = warehouseCode,
                                Quantity = 25m,
                            },
                        ]
                    )
            );

        var locationRange = new Mock<IService_SharedLocationRange>();
        locationRange
            .Setup(service =>
                service.ResolveRangeAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new Model_SharedLocationRangeResult
                    {
                        StartLocation = "V-A0-01",
                        StopLocation = "V-A0-02",
                        Locations = ["V-A0-01", "V-A0-02"],
                    }
                )
            );

        var viewModel = CreateWorkbenchViewModel(
            workflow.Object,
            validation.Object,
            locationRange: locationRange.Object
        );
        viewModel.LocationRangePartsPickerRequested += (_, _) =>
            Task.FromResult<IReadOnlyList<Model_ScannerStockPick>>(
                (Model_ScannerStockPick[])[
                    new Model_ScannerStockPick
                    {
                        PartId = "MMC0000650",
                        Location = "V-A0-01",
                        OnHand = 25m,
                        Quantity = "10",
                    },
                    new Model_ScannerStockPick
                    {
                        PartId = "MMC0000651",
                        Location = "V-A0-02",
                        OnHand = 25m,
                        Quantity = "5",
                    },
                ]
            );

        await viewModel.EnsureCurrentSessionAsync();
        await viewModel.LocationRangeValidationCompletedAsync("va0-01", "V-A0-2");

        // Each pick keeps its own source location, and the canonical range is echoed back.
        viewModel.SessionItems.Should().HaveCount(2);
        viewModel.SessionItems[0].PayloadFromLocation.Should().Be("V-A0-01");
        viewModel.SessionItems[0].PayloadQuantity.Should().Be("10");
        viewModel.SessionItems[1].PayloadFromLocation.Should().Be("V-A0-02");
        viewModel.SessionItems[1].PayloadQuantity.Should().Be("5");
        viewModel.RangeStartLocation.Should().Be("V-A0-01");
        viewModel.RangeStopLocation.Should().Be("V-A0-02");
        viewModel.IsHeaderErrorVisible.Should().BeFalse();
    }

    [Fact]
    public async Task LocationRangeValidationCompletedAsync_ShouldShowHeaderError_WhenNoLocationExistsInRange()
    {
        var locationRange = new Mock<IService_SharedLocationRange>();
        locationRange
            .Setup(service =>
                service.ResolveRangeAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new Model_SharedLocationRangeResult
                    {
                        StartLocation = "V-A0-01",
                        StopLocation = "V-A0-05",
                    }
                )
            );

        var viewModel = CreateWorkbenchViewModel(locationRange: locationRange.Object);
        var pickerRequested = false;
        viewModel.LocationRangePartsPickerRequested += (_, _) =>
        {
            pickerRequested = true;
            return Task.FromResult<IReadOnlyList<Model_ScannerStockPick>>((Model_ScannerStockPick[])[]);
        };

        await viewModel.LocationRangeValidationCompletedAsync("V-A0-01", "V-A0-05");

        viewModel.IsHeaderErrorVisible.Should().BeTrue();
        viewModel.HeaderErrorText.Should().Contain("No warehouse locations exist");
        pickerRequested.Should().BeFalse();
    }

    [Fact]
    public async Task LocationRangeValidationCompletedAsync_ShouldShowHeaderError_WhenRangeCannotBeResolved()
    {
        var locationRange = new Mock<IService_SharedLocationRange>();
        locationRange
            .Setup(service =>
                service.ResolveRangeAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<Model_SharedLocationRangeResult>(
                    "'RECV' is not a recognizable start location."
                )
            );

        var viewModel = CreateWorkbenchViewModel(locationRange: locationRange.Object);

        await viewModel.LocationRangeValidationCompletedAsync("RECV", "V-A0-05");

        viewModel.IsHeaderErrorVisible.Should().BeTrue();
        viewModel.HeaderErrorText.Should().Contain("recognizable");
    }

    [Fact]
    public async Task LocationRangeValidationCompletedAsync_WhenPickerCancelled_ShouldAddNoRows()
    {
        var session = new Model_ScannerBatchSession { SessionId = Guid.NewGuid() };
        var validation = new Mock<IService_ScannerValidation>();
        validation
            .Setup(service =>
                service.GetPartsAtLocationAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<IReadOnlyList<Model_InforVisualMaterialLocationRow>>(
                    (Model_InforVisualMaterialLocationRow[])[new Model_InforVisualMaterialLocationRow { PartId = "MMC0000650", LocationId = "V-A0-01", Quantity = 5m }]
                )
            );

        var locationRange = new Mock<IService_SharedLocationRange>();
        locationRange
            .Setup(service =>
                service.ResolveRangeAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new Model_SharedLocationRangeResult
                    {
                        StartLocation = "V-A0-01",
                        StopLocation = "V-A0-01",
                        Locations = ["V-A0-01"],
                    }
                )
            );

        var viewModel = CreateWorkbenchViewModel(
            validation: validation.Object,
            locationRange: locationRange.Object
        );
        viewModel.CurrentSession = session;
        viewModel.SessionItems = [];
        viewModel.LocationRangePartsPickerRequested += (_, _) =>
            Task.FromResult<IReadOnlyList<Model_ScannerStockPick>>((Model_ScannerStockPick[])[]);

        await viewModel.LocationRangeValidationCompletedAsync("V-A0-01", "V-A0-01");

        viewModel.SessionItems.Should().BeEmpty();
        viewModel.IsHeaderErrorVisible.Should().BeFalse();
    }

    // ── Auto Mode ───────────────────────────────────────────────────────────────

    [Fact]
    public void AutoMode_ShouldStartOff_SoTheAutomationNeverSavesOnItsOwn()
    {
        var viewModel = CreateWorkbenchViewModel();

        viewModel.IsAutoModeEnabled.Should().BeFalse();
    }

    [Fact]
    public void TogglingAutoMode_ShouldTellTheAutomationAndSaveTheChoice_WhenAutoModeIsEnabled()
    {
        var execution = new Mock<IService_ScannerExecution>();
        var settingsCore = new Mock<IService_SettingsCoreFacade>();
        settingsCore
            .Setup(service =>
                service.SetSettingAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var viewModel = CreateWorkbenchViewModel(execution: execution.Object, settingsCore: settingsCore.Object);

        viewModel.IsAutoModeEnabled = true;

        execution.VerifySet(service => service.IsAutoModeEnabled = true, Times.AtLeastOnce);
        settingsCore.Verify(
            service =>
                service.SetSettingAsync(
                    "Scanner",
                    "Scanner.Automation.AutoModeEnabled",
                    "true"
                ),
            Times.Once
        );
    }

    [Fact]
    public async Task LoadAutoMode_ShouldApplyTheSavedValue_WithoutWritingItBack()
    {
        var execution = new Mock<IService_ScannerExecution>();
        var settingsCore = new Mock<IService_SettingsCoreFacade>();
        settingsCore
            .Setup(service =>
                service.GetSettingAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new MTM_Receiving_Application.Module_Settings.Core.Models.Model_SettingsValue
                    {
                        Value = "true",
                    }
                )
            );

        var viewModel = CreateWorkbenchViewModel(execution: execution.Object, settingsCore: settingsCore.Object);

        await viewModel.LoadAutoModeAsync();

        viewModel.IsAutoModeEnabled.Should().BeTrue();
        execution.VerifySet(service => service.IsAutoModeEnabled = true, Times.AtLeastOnce);
        settingsCore.Verify(
            service =>
                service.SetSettingAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()
                ),
            Times.Never,
            "loading the stored value must not write it straight back"
        );
    }

    [Fact]
    public async Task ConfirmNotSaved_ShouldTurnAutoModeOff_AfterASendIsRefused()
    {
        var (viewModel, execution, _) = await SentOnceWithAutoModeAsync();

        await viewModel.ConfirmNotSavedCommand.ExecuteAsync(null);

        viewModel.IsAutoModeEnabled.Should().BeFalse("a No is a full stop");
        execution.Verify(
            service =>
                service.SendSpecificItemAsync(
                    It.IsAny<Model_ScannerBatchSession>(),
                    It.IsAny<Model_ScannerBatchItem>(),
                    It.IsAny<Model_ScannerProfile>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once,
            "the next line must not be sent after a No"
        );
    }

    [Fact]
    public async Task ConfirmSaved_ShouldSendTheNextLineStraightAway_WhenAutoModeIsOn()
    {
        var (viewModel, execution, _) = await SentOnceWithAutoModeAsync();

        await viewModel.ConfirmSavedCommand.ExecuteAsync(null);

        viewModel.IsAutoModeEnabled.Should().BeTrue();
        execution.Verify(
            service =>
                service.SendSpecificItemAsync(
                    It.IsAny<Model_ScannerBatchSession>(),
                    It.IsAny<Model_ScannerBatchItem>(),
                    It.IsAny<Model_ScannerProfile>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Exactly(2),
            "a Yes means the save landed, so the next line goes out without another click"
        );
        viewModel.IsSendPromptVisible.Should().BeTrue("the second line waits on its own Yes/No");
    }

    [Fact]
    public async Task ConfirmSaved_ShouldStopAutoMode_WhenTheNextLineIsNotGreen()
    {
        var (viewModel, execution, second) = await SentOnceWithAutoModeAsync(secondIsValid: false);

        await viewModel.ConfirmSavedCommand.ExecuteAsync(null);

        viewModel.IsAutoModeEnabled.Should().BeFalse();
        viewModel.SelectedSessionItem.Should().BeSameAs(second, "the line stays selected so it can be fixed");
        execution.Verify(
            service =>
                service.SendSpecificItemAsync(
                    It.IsAny<Model_ScannerBatchSession>(),
                    It.IsAny<Model_ScannerBatchItem>(),
                    It.IsAny<Model_ScannerProfile>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once,
            "an unvalidated line must never reach Infor Visual"
        );
    }

    [Fact]
    public async Task ConfirmSaved_ShouldNotChain_WhenAutoModeIsOff()
    {
        var session = new Model_ScannerBatchSession { SessionId = Guid.NewGuid() };
        var first = NewBatchItem(session, sequence: 1, Enum_ScannerValidationState.Valid);
        var second = NewBatchItem(session, sequence: 2, Enum_ScannerValidationState.Valid);
        session.Items.Add(first);
        session.Items.Add(second);

        var execution = new Mock<IService_ScannerExecution>();
        execution
            .Setup(service =>
                service.SendSpecificItemAsync(
                    It.IsAny<Model_ScannerBatchSession>(),
                    It.IsAny<Model_ScannerBatchItem>(),
                    It.IsAny<Model_ScannerProfile>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success(new Model_ScannerExecutionOutcome { SentCount = 1 }));

        var workflow = new Mock<IService_ScannerWorkflow>();
        workflow
            .Setup(service =>
                service.ReplaceSessionItemsAsync(
                    It.IsAny<Model_ScannerBatchSession>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync((Model_ScannerBatchSession session, CancellationToken _) =>
                Model_Dao_Result_Factory.Success(session));

        var viewModel = CreateWorkbenchViewModel(workflow.Object, execution: execution.Object);
        viewModel.CurrentSession = session;
        viewModel.SessionItems = [.. session.Items];
        viewModel.SelectedSessionItem = first;
        viewModel.IsInventoryWindowOpen = true;

        await viewModel.SendSelectedCommand.ExecuteAsync(null);
        await viewModel.ConfirmSavedCommand.ExecuteAsync(null);

        execution.Verify(
            service =>
                service.SendSpecificItemAsync(
                    It.IsAny<Model_ScannerBatchSession>(),
                    It.IsAny<Model_ScannerBatchItem>(),
                    It.IsAny<Model_ScannerProfile>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once,
            "with Auto Mode off the operator still presses Send for each line"
        );
    }

    private static Model_ScannerBatchItem NewBatchItem(
        Model_ScannerBatchSession session,
        int sequence,
        Enum_ScannerValidationState validationState
    ) =>
        new()
        {
            ItemId = Guid.NewGuid(),
            SessionId = session.SessionId,
            SequenceNumber = sequence,
            PayloadPartId = "MMCCS00740",
            PayloadFromLocation = "V-A1-01",
            PayloadToLocation = "R-05",
            PayloadQuantity = "5",
            ValidationState = validationState,
            ExecutionState = Enum_ScannerExecutionState.Waiting,
        };

    /// <summary>
    /// A Workbench with two lines, Auto Mode already on, the first line sent and its Yes/No prompt
    /// waiting — the state every Auto Mode assertion starts from.
    /// </summary>
    private static async Task<(
        ViewModel_Scanner_Workbench ViewModel,
        Mock<IService_ScannerExecution> Execution,
        Model_ScannerBatchItem Second
    )> SentOnceWithAutoModeAsync(bool secondIsValid = true)
    {
        var session = new Model_ScannerBatchSession { SessionId = Guid.NewGuid() };
        var first = NewBatchItem(session, sequence: 1, Enum_ScannerValidationState.Valid);
        var second = NewBatchItem(
            session,
            sequence: 2,
            secondIsValid ? Enum_ScannerValidationState.Valid : Enum_ScannerValidationState.Invalid
        );
        session.Items.Add(first);
        session.Items.Add(second);

        var execution = new Mock<IService_ScannerExecution>();
        execution
            .Setup(service =>
                service.SendSpecificItemAsync(
                    It.IsAny<Model_ScannerBatchSession>(),
                    It.IsAny<Model_ScannerBatchItem>(),
                    It.IsAny<Model_ScannerProfile>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success(new Model_ScannerExecutionOutcome { SentCount = 1 }));

        var workflow = new Mock<IService_ScannerWorkflow>();
        workflow
            .Setup(service =>
                service.ReplaceSessionItemsAsync(
                    It.IsAny<Model_ScannerBatchSession>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync((Model_ScannerBatchSession sent, CancellationToken _) =>
                Model_Dao_Result_Factory.Success(sent));

        var settingsCore = new Mock<IService_SettingsCoreFacade>();
        settingsCore
            .Setup(service =>
                service.SetSettingAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var viewModel = CreateWorkbenchViewModel(
            workflow.Object,
            execution: execution.Object,
            settingsCore: settingsCore.Object
        );
        viewModel.CurrentSession = session;
        viewModel.SessionItems = [.. session.Items];
        viewModel.SelectedSessionItem = first;
        viewModel.IsInventoryWindowOpen = true;
        viewModel.IsAutoModeEnabled = true;

        await viewModel.SendSelectedCommand.ExecuteAsync(null);

        return (viewModel, execution, second);
    }

    // ── Helpers ─────────────────────────────────────────────────────────────────

    private static ViewModel_Scanner_Workbench CreateWorkbenchViewModel(
        IService_ScannerWorkflow? workflow = null,
        IService_ScannerValidation? validation = null,
        IService_ScannerExecution? execution = null,
        IService_SharedLocationRange? locationRange = null,
        IService_SettingsCoreFacade? settingsCore = null
    )
    {
        return new ViewModel_Scanner_Workbench(
            new Mock<IService_ScannerNavigation>().Object,
            workflow ?? new Mock<IService_ScannerWorkflow>().Object,
            validation ?? new Mock<IService_ScannerValidation>().Object,
            execution ?? new Mock<IService_ScannerExecution>().Object,
            new Mock<IService_ScannerHotkey>().Object,
            new Mock<IService_Window>().Object,
            locationRange ?? new Mock<IService_SharedLocationRange>().Object,
            settingsCore ?? new Mock<IService_SettingsCoreFacade>().Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object
        );
    }
}
