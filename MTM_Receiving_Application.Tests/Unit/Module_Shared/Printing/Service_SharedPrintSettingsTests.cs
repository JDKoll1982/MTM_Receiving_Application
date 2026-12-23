using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Systems;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Services;
using MTM_Receiving_Application.Module_Shared.Settings;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Settings.Core.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Printing;

/// <summary>
/// One store keyed by print type and operator: reads are total, the newer copy wins and is written back
/// to both, and a saved tray is ignored for the type that never uses one (FR-035 … FR-038, FR-044, FR-045).
/// </summary>
[Collection("print-setup-mirror")]
public sealed class Service_SharedPrintSettingsTests : IDisposable
{
    private const int OperatorId = 6229;

    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        "mtm-print-settings-" + Guid.NewGuid().ToString("N")
    );

    public Service_SharedPrintSettingsTests() =>
        Helper_SharedPrintSetupMirror.SetDirectoryPath(_directory);

    [Fact]
    public async Task GetAsync_ShouldReturnTheTypesDefaults_WhenNothingHasBeenStored()
    {
        var service = CreateService(new InMemorySettings());

        var setup = await service.GetAsync(PrintTypeCatalog.NormalLabelsKey);

        setup.PrinterName.Should().BeEmpty();
        setup.HasStoredSetup.Should().BeFalse();
        setup.Landscape.Should().BeTrue("the normal label stock is landscape by default");
    }

    [Fact]
    public async Task SaveAsync_ShouldKeepTheSetupUnderThePrintType_WhenTheOperatorPrints()
    {
        var store = new InMemorySettings();
        var service = CreateService(store);

        await service.SaveAsync(
            PrintTypeCatalog.NormalLabelsKey,
            new Model_PrintSetup { PrinterName = "Receiving Printer", Copies = 2 }
        );

        store.Writes.Should().ContainKey($"{OperatorId}|Printing|normal-labels.PrintSetup");
        store.Writes[$"{OperatorId}|Printing|normal-labels.PrintSetup"].Should().Contain("Receiving Printer");

        var reloaded = await service.GetAsync(PrintTypeCatalog.NormalLabelsKey);
        reloaded.PrinterName.Should().Be("Receiving Printer");
        reloaded.Copies.Should().Be(2);
        reloaded.SavedAt.Should().NotBeNull("every save is stamped so the two copies can be compared");
    }

    [Fact]
    public async Task GetAsync_ShouldReturnTheTypesDefaults_WhenTheStoredPayloadCannotBeRead()
    {
        var store = new InMemorySettings();
        store.Writes[$"{OperatorId}|Printing|normal-labels.PrintSetup"] = "{ not a setup";
        var service = CreateService(store);

        var setup = await service.GetAsync(PrintTypeCatalog.NormalLabelsKey);

        setup.PrinterName.Should().BeEmpty();
        setup.HasStoredSetup.Should().BeFalse();
    }

    [Fact]
    public async Task GetAsync_ShouldUseTheNewerMirrorAndWriteItBackToBoth_WhenTheTwoCopiesDiffer()
    {
        var store = new InMemorySettings();
        var older = new Model_PrintSetup
        {
            PrinterName = "Old Printer",
            SavedAt = DateTimeOffset.UtcNow.AddHours(-2),
        };
        var newer = new Model_PrintSetup
        {
            PrinterName = "New Printer",
            SavedAt = DateTimeOffset.UtcNow,
        };

        store.Writes[$"{OperatorId}|Printing|normal-labels.PrintSetup"] = older.ToJson();
        await Helper_SharedPrintSetupMirror.WriteAsync(
            OperatorId,
            PrintTypeCatalog.NormalLabelsKey,
            newer
        );

        var service = CreateService(store);
        var setup = await service.GetAsync(PrintTypeCatalog.NormalLabelsKey);

        setup.PrinterName.Should().Be("New Printer");
        store.Writes[$"{OperatorId}|Printing|normal-labels.PrintSetup"]
            .Should()
            .Contain("New Printer", "the winning copy is written back to the store of record");
    }

    [Fact]
    public async Task GetAsync_ShouldIgnoreASavedTray_WhenThePrintTypeUsesNoTray()
    {
        var store = new InMemorySettings();
        store.Writes[$"{OperatorId}|Printing|mini-labels.PrintSetup"] = new Model_PrintSetup
        {
            PrinterName = "Zebra",
            PaperSourceName = "Tray 2",
            PaperSourceRawKind = 7,
            SavedAt = DateTimeOffset.UtcNow,
        }.ToJson();

        var service = CreateService(store);
        var setup = await service.GetAsync(PrintTypeCatalog.MiniLabelsKey);

        setup.PrinterName.Should().Be("Zebra");
        setup.PaperSourceName.Should().BeEmpty();
        setup.PaperSourceRawKind.Should().Be(0);
    }

    [Fact]
    public async Task GetAsync_ShouldIgnoreASavedPaperType_WhenThePrintTypeUsesNoTray()
    {
        var store = new InMemorySettings();
        store.Writes[$"{OperatorId}|Printing|mini-labels.PrintSetup"] = new Model_PrintSetup
        {
            PrinterName = "Zebra",
            PaperTypeName = "Thick 3",
            PaperTypeRawKind = 260,
            SavedAt = DateTimeOffset.UtcNow,
        }.ToJson();

        var service = CreateService(store);
        var setup = await service.GetAsync(PrintTypeCatalog.MiniLabelsKey);

        setup.PrinterName.Should().Be("Zebra");
        setup.PaperTypeName.Should().BeEmpty();
        setup.PaperTypeRawKind.Should().Be(0);
    }

    [Fact]
    public async Task GetForJobAsync_ShouldUseTheDocumentsPreference_WhenNothingHasBeenSaved()
    {
        var service = CreateService(new InMemorySettings());

        var landscape = await service.GetForJobAsync(
            PrintTypeCatalog.NormalPrintPaperKey,
            preferredLandscape: true
        );

        landscape.Landscape.Should().BeTrue("nothing is saved, so the document decides");
    }

    [Fact]
    public async Task GetForJobAsync_ShouldKeepTheSavedOrientation_WhenTheOperatorHasSavedOne()
    {
        // A saved setup is the operator's own choice, so the document's preference does not override it
        // (FR-007).
        var store = new InMemorySettings();
        store.Writes[$"{OperatorId}|Printing|normal-print-paper.PrintSetup"] = new Model_PrintSetup
        {
            PrinterName = "Receiving Printer",
            Landscape = false,
            SavedAt = DateTimeOffset.UtcNow,
        }.ToJson();

        var service = CreateService(store);
        var setup = await service.GetForJobAsync(
            PrintTypeCatalog.NormalPrintPaperKey,
            preferredLandscape: true
        );

        setup.Landscape.Should().BeFalse("the saved setup outranks the document's preference");
    }

    [Fact]
    public async Task GetForJobAsync_ShouldKeepTheTypesDefault_WhenTheDocumentSaysNothing()
    {
        var service = CreateService(new InMemorySettings());

        var setup = await service.GetForJobAsync(
            PrintTypeCatalog.NormalPrintPaperKey,
            preferredLandscape: null
        );

        setup
            .Landscape.Should()
            .Be(
                PrintTypeCatalog.Get(PrintTypeCatalog.NormalPrintPaperKey).DefaultLandscape,
                "a document that does not care leaves the print type's own default in place"
            );
    }

    [Fact]
    public async Task MigrateLegacySetupsAsync_ShouldKeepTheNewerTarget_WhenTheLegacyRowIsOlder()
    {
        var store = new InMemorySettings();
        var legacy = new Model_PrintSetup
        {
            PrinterName = "Legacy Printer",
            SavedAt = DateTimeOffset.UtcNow.AddDays(-5),
        };
        var target = new Model_PrintSetup
        {
            PrinterName = "Current Printer",
            SavedAt = DateTimeOffset.UtcNow,
        };

        store.Writes[$"{OperatorId}|LabelPrinting|Receiving.PrintSetup"] = legacy.ToJson();
        store.Writes[$"{OperatorId}|Printing|normal-labels.PrintSetup"] = target.ToJson();

        var service = CreateService(store);
        var result = await service.MigrateLegacySetupsAsync();

        result.IsSuccess.Should().BeTrue();
        store.Writes[$"{OperatorId}|Printing|normal-labels.PrintSetup"]
            .Should()
            .Contain("Current Printer", "a newer target is never overwritten by an older legacy row");
        store.Writes.Should().ContainKey(
            $"{OperatorId}|LabelPrinting|Receiving.PrintSetup",
            "migration deletes nothing"
        );
    }

    [Fact]
    public async Task GetAsync_ShouldMoveALegacySetupToItsPrintType_WhenTheSetupIsFirstRead()
    {
        var store = new InMemorySettings();
        store.Writes[$"{OperatorId}|LabelPrinting|Receiving.PrintSetup"] = new Model_PrintSetup
        {
            PrinterName = "Legacy Printer",
            SavedAt = DateTimeOffset.UtcNow.AddDays(-1),
        }.ToJson();

        var service = CreateService(store);

        var setup = await service.GetAsync(PrintTypeCatalog.NormalLabelsKey);

        setup.PrinterName.Should().Be("Legacy Printer", "the legacy setup moves on the first read");
        store.Writes.Should().ContainKey(
            $"{OperatorId}|LabelPrinting|Receiving.PrintSetup",
            "migration deletes nothing"
        );
    }

    [Fact]
    public async Task GetAsync_ShouldNotMigrateAgain_WhenTheGuardSaysItHasRun()
    {
        var store = new InMemorySettings();
        store.Writes[$"{OperatorId}|Printing|{Service_SharedPrintSettings.MigrationCompletedKey}"] = "true";
        store.Writes[$"{OperatorId}|LabelPrinting|Receiving.PrintSetup"] = new Model_PrintSetup
        {
            PrinterName = "Legacy Printer",
            SavedAt = DateTimeOffset.UtcNow,
        }.ToJson();

        var service = CreateService(store);

        await service.GetAsync(PrintTypeCatalog.MiniLabelsKey);

        store.Writes.Should().NotContainKey(
            $"{OperatorId}|Printing|normal-labels.PrintSetup",
            "the seeded guard makes the migration once per operator (FR-044)"
        );
    }

    [Fact]
    public async Task GetAsync_ShouldStillReturnTheSetup_WhenTheMigrationCannotRun()
    {
        var store = new InMemorySettings();
        store.Writes[$"{OperatorId}|LabelPrinting|Receiving.PrintSetup"] = "{ not a setup";

        var service = CreateService(store);

        var setup = await service.GetAsync(PrintTypeCatalog.NormalLabelsKey);

        setup.Should().NotBeNull("a migration that cannot run never fails the read it rode in on");
    }

    [Fact]
    public async Task SaveAsync_ShouldNotWriteAnything_WhenNoOperatorIsSignedIn()
    {
        var store = new InMemorySettings();
        var service = CreateService(store, employeeNumber: 0);

        var result = await service.SaveAsync(
            PrintTypeCatalog.NormalLabelsKey,
            new Model_PrintSetup { PrinterName = "Receiving Printer" }
        );

        result.IsSuccess.Should().BeTrue();
        store.Writes.Should().BeEmpty();
    }

    public void Dispose()
    {
        Helper_SharedPrintSetupMirror.SetDirectoryPath(null);

        try
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, recursive: true);
            }
        }
        catch (IOException)
        {
            // A scratch folder that will not delete is not a test failure.
        }
    }

    private static Service_SharedPrintSettings CreateService(
        InMemorySettings store,
        int employeeNumber = OperatorId
    )
    {
        var settings = new Mock<IService_SettingsCoreFacade>();

        settings
            .Setup(service =>
                service.SetSettingAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<int?>()
                )
            )
            .ReturnsAsync(
                (string category, string key, string value, int? userId) =>
                {
                    store.Writes[$"{userId}|{category}|{key}"] = value;

                    return Model_Dao_Result_Factory.Success();
                }
            );

        settings
            .Setup(service =>
                service.GetSettingAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>())
            )
            .ReturnsAsync(
                (string category, string key, int? userId) =>
                {
                    var storeKey = $"{userId}|{category}|{key}";

                    return store.Writes.TryGetValue(storeKey, out var stored)
                        ? Model_Dao_Result_Factory.Success(new Model_SettingsValue { Value = stored })
                        : Model_Dao_Result_Factory.Failure<Model_SettingsValue>("not configured");
                }
            );

        var sessionManager = new Mock<IService_UserSessionManager>();
        sessionManager
            .SetupGet(manager => manager.CurrentSession)
            .Returns(
                new Model_UserSession { User = new Model_User { EmployeeNumber = employeeNumber } }
            );

        return new Service_SharedPrintSettings(
            settings.Object,
            sessionManager.Object,
            new Mock<IService_LoggingUtility>().Object
        );
    }

    private sealed class InMemorySettings
    {
        public Dictionary<string, string> Writes { get; } = [];
    }
}
