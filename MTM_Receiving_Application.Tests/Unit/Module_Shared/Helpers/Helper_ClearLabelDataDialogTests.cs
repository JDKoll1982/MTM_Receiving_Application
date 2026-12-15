using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Dialogs;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Helpers;

public sealed class Helper_ClearLabelDataDialogTests
{
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    [InlineData(true, true, true)]
    public void IsDangerMode_ShouldRequireBothShiftAndAccess_ForEachCombination(
        bool clearAllRowsRequested,
        bool hasClearAllAccess,
        bool expected
    )
    {
        Helper_ClearLabelDataDialog
            .IsDangerMode(clearAllRowsRequested, hasClearAllAccess)
            .Should()
            .Be(expected);
    }

    [Fact]
    public void BuildRequest_ShouldUseDangerScope_WhenClearAllRequestedByAdmin()
    {
        var request = Helper_ClearLabelDataDialog.BuildRequest(
            title: "Clear Label Data",
            message: "Archive queued rows?",
            confirmText: "Clear",
            cancelText: "Cancel",
            clearAllRowsRequested: true,
            hasClearAllAccess: true,
            items: (Model_Shared_ClearLabelDataDialogItem[])[]
        );

        request.IsDangerMode.Should().BeTrue();
        request.ScopeLabel.Should().Be("Everyone's rows");
        request.ScopeDetail.Should().Contain("Admin / Developer");
    }

    [Fact]
    public void BuildRequest_ShouldUseOwnRowsScope_WhenClearAllRequestedWithoutAccess()
    {
        var request = Helper_ClearLabelDataDialog.BuildRequest(
            title: "Clear Label Data",
            message: "Archive queued rows?",
            confirmText: "Clear",
            cancelText: "Cancel",
            clearAllRowsRequested: true,
            hasClearAllAccess: false,
            items: (Model_Shared_ClearLabelDataDialogItem[])[]
        );

        request.IsDangerMode.Should().BeFalse();
        request.ScopeLabel.Should().Be("Your rows only");
        request.ScopeDetail.Should().Contain("Admin or Developer access required");
    }

    [Fact]
    public void ResolvedItemsSummary_ShouldUsePluralCount_WhenMultipleItemsProvided()
    {
        var request = new Model_Shared_ClearLabelDataDialogRequest
        {
            Items = (Model_Shared_ClearLabelDataDialogItem[])[
                new Model_Shared_ClearLabelDataDialogItem { Title = "A" },
                new Model_Shared_ClearLabelDataDialogItem { Title = "B" },
            ],
        };

        request.ResolvedItemsSummary.Should().Be("2 rows will be archived to history");
        request.HasItems.Should().BeTrue();
    }

    [Fact]
    public void ResolvedItemsSummary_ShouldUseSingularCount_WhenOneItemProvided()
    {
        var request = new Model_Shared_ClearLabelDataDialogRequest
        {
            Items = (Model_Shared_ClearLabelDataDialogItem[])[
                new Model_Shared_ClearLabelDataDialogItem { Title = "A" },
            ],
        };

        request.ResolvedItemsSummary.Should().Be("1 row will be archived to history");
    }

    [Fact]
    public async Task CanClearAllRowsAsync_ShouldInitializePrivileges_WhenNotAlreadyLoaded()
    {
        var userPrivileges = new Mock<IService_UserPrivileges>();
        userPrivileges.SetupGet(privileges => privileges.IsInitialized).Returns(false);
        userPrivileges.SetupGet(privileges => privileges.CurrentUserId).Returns((int?)null);
        userPrivileges
            .Setup(privileges => privileges.InitializeAsync(42))
            .ReturnsAsync(Model_Dao_Result_Factory.Success());
        userPrivileges.Setup(privileges => privileges.HasAnyRole("Admin", "Developer")).Returns(true);

        var result = await Helper_ClearLabelDataDialog.CanClearAllRowsAsync(
            userPrivileges.Object,
            42
        );

        result.Should().BeTrue();
        userPrivileges.Verify(privileges => privileges.InitializeAsync(42), Times.Once);
    }

    [Fact]
    public async Task CanClearAllRowsAsync_ShouldReturnFalse_WhenInitializationFails()
    {
        var userPrivileges = new Mock<IService_UserPrivileges>();
        userPrivileges.SetupGet(privileges => privileges.IsInitialized).Returns(false);
        userPrivileges
            .Setup(privileges => privileges.InitializeAsync(42))
            .ReturnsAsync(Model_Dao_Result_Factory.Failure("lookup failed"));

        var result = await Helper_ClearLabelDataDialog.CanClearAllRowsAsync(
            userPrivileges.Object,
            42
        );

        result.Should().BeFalse();
        userPrivileges.Verify(
            privileges => privileges.HasAnyRole(It.IsAny<string[]>()),
            Times.Never
        );
    }

    [Fact]
    public async Task CanClearAllRowsAsync_ShouldReturnFalse_WhenUserIsNotAdminOrDeveloper()
    {
        var userPrivileges = new Mock<IService_UserPrivileges>();
        userPrivileges.SetupGet(privileges => privileges.IsInitialized).Returns(true);
        userPrivileges.SetupGet(privileges => privileges.CurrentUserId).Returns(42);
        userPrivileges.Setup(privileges => privileges.HasAnyRole("Admin", "Developer")).Returns(false);

        var result = await Helper_ClearLabelDataDialog.CanClearAllRowsAsync(
            userPrivileges.Object,
            42
        );

        result.Should().BeFalse();
        userPrivileges.Verify(privileges => privileges.InitializeAsync(It.IsAny<int>()), Times.Never);
    }
}
