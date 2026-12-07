using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_Settings.Dunnage.ViewModels;

namespace MTM_Receiving_Application.Tests.Unit.Module_Settings.Dunnage.ViewModels;

public sealed class ViewModel_Settings_Dunnage_LabelPathsTests
{
    [Fact]
    public async Task SaveAsync_ShouldReadBackMasterPath_WhenReloaded()
    {
        var userLabelSettings = new FakeDunnageUserLabelSettings();
        var masterPath = @"TEST-C:\Labels\master-dunnage.lbl";

        var viewModel = CreateViewModel(userLabelSettings);
        await WaitForLoadAsync(viewModel);

        viewModel.MasterLabelPath = masterPath;
        await viewModel.SaveCommand.ExecuteAsync(null);

        var reloaded = CreateViewModel(userLabelSettings);
        await WaitForLoadAsync(reloaded);

        reloaded.MasterLabelPath.Should().Be(masterPath);
    }

    [Fact]
    public async Task SaveAsync_ShouldSaveEmptyValue_WhenMasterLabelPathIsEmpty()
    {
        var userLabelSettings = new FakeDunnageUserLabelSettings();
        var viewModel = CreateViewModel(userLabelSettings);
        await WaitForLoadAsync(viewModel);

        viewModel.MasterLabelPath = string.Empty;
        await viewModel.SaveCommand.ExecuteAsync(null);

        userLabelSettings.MasterPath.Should().BeEmpty();
        viewModel.StatusMessage.Should().Contain("saved");
    }

    [Fact]
    public async Task SaveAsync_ShouldRejectInvalidPath_WhenMasterLabelPathIsNonEmptyAndInvalid()
    {
        var userLabelSettings = new FakeDunnageUserLabelSettings();
        var viewModel = CreateViewModel(userLabelSettings, isPathValid: false);
        await WaitForLoadAsync(viewModel);

        viewModel.MasterLabelPath = @"TEST-C:\Labels\not-a-valid-master.lbl";
        await viewModel.SaveCommand.ExecuteAsync(null);

        userLabelSettings.MasterPath.Should().BeEmpty();
        viewModel
            .StatusMessage.Should()
            .Be("Master Label must point to an existing .lbl file.");
    }

    private static ViewModel_Settings_Dunnage_LabelPaths CreateViewModel(
        FakeDunnageUserLabelSettings userLabelSettings,
        bool isPathValid = true
    )
    {
        var launcherMock = new Mock<IService_LabelViewLauncher>();
        launcherMock
            .Setup(launcher => launcher.IsLabelFilePathValid(It.IsAny<string>()))
            .Returns(isPathValid);
        launcherMock
            .Setup(launcher => launcher.OpenFolderForPathAsync(It.IsAny<string?>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        return new ViewModel_Settings_Dunnage_LabelPaths(
            userLabelSettings,
            launcherMock.Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object
        );
    }

    private static async Task WaitForLoadAsync(ViewModel_Settings_Dunnage_LabelPaths viewModel)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (
            viewModel.StatusMessage == "Loading settings..." && DateTime.UtcNow < deadline
        )
        {
            await Task.Delay(10);
        }

        viewModel.StatusMessage.Should().NotBe("Loading settings...");
    }

    private sealed class FakeDunnageUserLabelSettings : IService_DunnageUserLabelSettings
    {
        public string MasterPath { get; private set; } = string.Empty;

        public Task<string> GetDunnageLabelPathAsync()
        {
            return Task.FromResult(string.Empty);
        }

        public Task<string> GetMasterLabelPathAsync()
        {
            return Task.FromResult(MasterPath);
        }

        public Task SaveDunnageLabelPathAsync(string path)
        {
            return Task.CompletedTask;
        }

        public Task SaveMasterLabelPathAsync(string path)
        {
            MasterPath = path ?? string.Empty;
            return Task.CompletedTask;
        }

        public Task<string> GetMiniDunnageLabelPathAsync()
        {
            return Task.FromResult(string.Empty);
        }

        public Task SaveMiniDunnageLabelPathAsync(string path)
        {
            return Task.CompletedTask;
        }
    }
}
