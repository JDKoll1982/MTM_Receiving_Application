using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Reporting;
using MTM_Receiving_Application.Module_Reporting.Models;
using MTM_Receiving_Application.Module_Reporting.Services;
using MTM_Receiving_Application.Module_Reporting.Settings;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Settings.Core.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Reporting.Services;

/// <summary>
/// The reporting settings wrapper: what it reads back, what it writes, and the defaults it keeps when a
/// stored value is missing or unusable.
/// </summary>
public sealed class Service_ReportingSettingsTests
{
    [Fact]
    public async Task GetPreviewSettingsAsync_ShouldReadTheStoredModeAndModulePreferences_WhenBothAreStored()
    {
        var storedModuleSettings = new Dictionary<string, Model_ReportingPreviewModuleSettings>
        {
            ["Receiving"] = new()
            {
                IsIncluded = false,
                SelectedSortOptionKey = nameof(Model_ReportRow.Quantity),
                SelectedSortDirection = Enum_ReportingPreviewSortDirection.Descending,
                IncludedColumnKeys = [nameof(Model_ReportRow.PartNumber)],
            },
        };

        var settings = new Mock<IService_SettingsCoreFacade>();
        settings
            .Setup(facade =>
                facade.GetSettingAsync(
                    ReportingSettingsKeys.Category,
                    ReportingSettingsKeys.Preview.RowDisplayMode,
                    null
                )
            )
            .ReturnsAsync(Value("UniquePartNumbersPerDay"));
        settings
            .Setup(facade =>
                facade.GetSettingAsync(
                    ReportingSettingsKeys.Category,
                    ReportingSettingsKeys.Preview.ModulePreferencesJson,
                    null
                )
            )
            .ReturnsAsync(Value(JsonSerializer.Serialize(storedModuleSettings)));

        var model = await new Service_ReportingSettings(settings.Object).GetPreviewSettingsAsync();

        model.RowDisplayMode.Should().Be(Enum_ReportingPreviewRowDisplayMode.UniquePartNumbersPerDay);
        model.ModuleSettings.Should().ContainKey("Receiving");
        model.ModuleSettings["Receiving"].IsIncluded.Should().BeFalse();
        model
            .ModuleSettings["Receiving"]
            .IncludedColumnKeys.Should()
            .Equal(nameof(Model_ReportRow.PartNumber));
    }

    [Fact]
    public async Task GetPreviewSettingsAsync_ShouldKeepTheDefaults_WhenTheStoredJsonIsNotUsable()
    {
        var settings = new Mock<IService_SettingsCoreFacade>();
        settings
            .Setup(facade =>
                facade.GetSettingAsync(
                    ReportingSettingsKeys.Category,
                    ReportingSettingsKeys.Preview.RowDisplayMode,
                    null
                )
            )
            .ReturnsAsync(Value("NotARowDisplayMode"));
        settings
            .Setup(facade =>
                facade.GetSettingAsync(
                    ReportingSettingsKeys.Category,
                    ReportingSettingsKeys.Preview.ModulePreferencesJson,
                    null
                )
            )
            .ReturnsAsync(Value("{not json"));

        var model = await new Service_ReportingSettings(settings.Object).GetPreviewSettingsAsync();

        model.RowDisplayMode.Should().Be(Enum_ReportingPreviewRowDisplayMode.RawRows);
        model.ModuleSettings.Should().BeEmpty();
    }

    [Fact]
    public async Task SavePreviewSettingsAsync_ShouldStopAtTheFirstFailure_WhenTheModeCannotBeWritten()
    {
        var settings = new Mock<IService_SettingsCoreFacade>();
        settings
            .Setup(facade =>
                facade.SetSettingAsync(
                    ReportingSettingsKeys.Category,
                    ReportingSettingsKeys.Preview.RowDisplayMode,
                    It.IsAny<string>(),
                    It.IsAny<int?>()
                )
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Failure("the row mode was rejected"));

        var result = await new Service_ReportingSettings(settings.Object)
            .SavePreviewSettingsAsync(new Model_ReportingPreviewSettings());

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("rejected");
        settings.Verify(
            facade =>
                facade.SetSettingAsync(
                    ReportingSettingsKeys.Category,
                    ReportingSettingsKeys.Preview.ModulePreferencesJson,
                    It.IsAny<string>(),
                    It.IsAny<int?>()
                ),
            Times.Never,
            "a failed first write is the answer; nothing after it can succeed"
        );
    }

    [Fact]
    public async Task SavePreviewSettingsAsync_ShouldSerialiseTheModulePreferences_WhenBothWritesSucceed()
    {
        var writes = new Dictionary<string, string>();
        var settings = new Mock<IService_SettingsCoreFacade>();
        settings
            .Setup(facade =>
                facade.SetSettingAsync(
                    ReportingSettingsKeys.Category,
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<int?>()
                )
            )
            .Callback<string, string, string, int?>((_, key, value, _) => writes[key] = value)
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var result = await new Service_ReportingSettings(settings.Object)
            .SavePreviewSettingsAsync(
                new Model_ReportingPreviewSettings
                {
                    RowDisplayMode = Enum_ReportingPreviewRowDisplayMode.RawRows,
                    ModuleSettings = new Dictionary<string, Model_ReportingPreviewModuleSettings>(
                        StringComparer.OrdinalIgnoreCase
                    )
                    {
                        ["Dunnage"] = new() { IsIncluded = false },
                    },
                }
            );

        result.IsSuccess.Should().BeTrue();
        writes[ReportingSettingsKeys.Preview.RowDisplayMode]
            .Should()
            .Be(nameof(Enum_ReportingPreviewRowDisplayMode.RawRows));

        var roundTripped = JsonSerializer.Deserialize<
            Dictionary<string, Model_ReportingPreviewModuleSettings>
        >(writes[ReportingSettingsKeys.Preview.ModulePreferencesJson]);

        roundTripped.Should().ContainKey("Dunnage");
        roundTripped!["Dunnage"].IsIncluded.Should().BeFalse();
    }

    [Fact]
    public async Task GetPdfSaveFolderAsync_ShouldReturnTheStoredFolder_WhenOneIsStored()
    {
        var settings = FallbackSettings(Value("  D:\\Reports  "));

        var folder = await new Service_ReportingSettings(settings.Object).GetPdfSaveFolderAsync();

        folder.Should().Be("D:\\Reports", "a folder path is stored and returned without its padding");
    }

    [Fact]
    public async Task GetPdfSaveFolderAsync_ShouldFallBackToTheDefaultFolder_WhenNothingIsStored()
    {
        var settings = new Mock<IService_SettingsCoreFacade>();
        settings
            .Setup(facade =>
                facade.GetSettingAsync(
                    ReportingSettingsKeys.Category,
                    ReportingSettingsKeys.Output.PdfSaveFolder,
                    null
                )
            )
            .ReturnsAsync(Value("   "));

        var folder = await new Service_ReportingSettings(settings.Object).GetPdfSaveFolderAsync();

        folder.Should().Be(ReportingSettingsKeys.DefaultPdfSaveFolder);
    }

    [Fact]
    public async Task SavePdfSaveFolderAsync_ShouldRejectABlankFolder_WhenThePathIsEmpty()
    {
        var settings = new Mock<IService_SettingsCoreFacade>();

        var result = await new Service_ReportingSettings(settings.Object)
            .SavePdfSaveFolderAsync("   ");

        result.IsSuccess.Should().BeFalse();
        settings.Verify(
            facade =>
                facade.SetSettingAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<int?>()
                ),
            Times.Never
        );
    }

    [Fact]
    public async Task SavePdfSaveFolderAsync_ShouldStoreTheTrimmedFolder_WhenAPathIsGiven()
    {
        string? stored = null;
        var settings = new Mock<IService_SettingsCoreFacade>();
        settings
            .Setup(facade =>
                facade.SetSettingAsync(
                    ReportingSettingsKeys.Category,
                    ReportingSettingsKeys.Output.PdfSaveFolder,
                    It.IsAny<string>(),
                    It.IsAny<int?>()
                )
            )
            .Callback<string, string, string, int?>((_, _, value, _) => stored = value)
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var result = await new Service_ReportingSettings(settings.Object)
            .SavePdfSaveFolderAsync("  D:\\Reports  ");

        result.IsSuccess.Should().BeTrue();
        stored.Should().Be("D:\\Reports");
    }

    private static Model_Dao_Result<Model_SettingsValue> Value(string value) =>
        Model_Dao_Result_Factory.Success(
            new Model_SettingsValue { Category = ReportingSettingsKeys.Category, Value = value }
        );

    private static Mock<IService_SettingsCoreFacade> FallbackSettings(
        Model_Dao_Result<Model_SettingsValue> result
    )
    {
        var settings = new Mock<IService_SettingsCoreFacade>();
        settings
            .Setup(facade =>
                facade.GetSettingAsync(
                    ReportingSettingsKeys.Category,
                    ReportingSettingsKeys.Output.PdfSaveFolder,
                    null
                )
            )
            .ReturnsAsync(result);
        return settings;
    }
}
