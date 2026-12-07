using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Settings.Core.Data;
using MTM_Receiving_Application.Module_Settings.Core.Services;

namespace MTM_Receiving_Application.Tests.Unit.Module_Settings.Core.Services;

/// <summary>
/// A primed snapshot is authoritative, so it has to learn every value written after it was taken —
/// otherwise a save in the settings UI reads back as the value the operator just replaced.
/// </summary>
public sealed class Service_SettingsRowSnapshotTests
{
    private const string ConnectionString =
        "Server=localhost;Database=unused;Uid=unused;Pwd=unused;";

    [Fact]
    public void StoreSystem_ShouldBeReadBackByFindSystem_WhenTheRowWasNotPrimedFromTheDatabase()
    {
        var snapshot = CreateSnapshot();

        snapshot.StoreSystem("System", "Core.LabelView.MainWindowButtonRows", "3", "Int", false, "TEST-USER");

        var row = snapshot.FindSystem("System", "Core.LabelView.MainWindowButtonRows");

        row.Should().NotBeNull();
        row!.SettingValue.Should().Be("3");
        row.Category.Should().Be("System");
        row.SettingKey.Should().Be("Core.LabelView.MainWindowButtonRows");
    }

    [Fact]
    public void StoreSystem_ShouldReplaceTheStoredValue_WhenTheSameKeyIsWrittenAgain()
    {
        var snapshot = CreateSnapshot();
        snapshot.StoreSystem("System", "Core.Theme", "Dark", "String", false, "TEST-USER");

        snapshot.StoreSystem("System", "Core.Theme", "Light", "String", false, "TEST-USER-2");

        var row = snapshot.FindSystem("System", "Core.Theme");

        row!.SettingValue.Should().Be("Light");
        row.UpdatedBy.Should().Be("TEST-USER-2");
    }

    [Fact]
    public void StoreUser_ShouldNotBeServed_WhenTheSnapshotWasPrimedForAnotherUser()
    {
        var snapshot = CreateSnapshot();

        snapshot.StoreUser(6229, "User", "Core.LabelView.MainWindowButtons", "[]", "Json", "TEST-USER");

        snapshot.FindUser(6229, "User", "Core.LabelView.MainWindowButtons").Should().BeNull();
    }

    private static Service_SettingsRowSnapshot CreateSnapshot()
    {
        return new Service_SettingsRowSnapshot(
            new Dao_SettingsCoreSystem(ConnectionString),
            new Dao_SettingsCoreUser(ConnectionString),
            new Mock<IService_LoggingUtility>().Object
        );
    }
}
