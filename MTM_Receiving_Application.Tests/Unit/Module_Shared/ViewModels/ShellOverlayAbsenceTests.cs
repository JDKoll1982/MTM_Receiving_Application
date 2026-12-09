using System;
using System.IO;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_Core.Models.UI;
using MTM_Receiving_Application.Module_Receiving.Settings;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.ViewModels;

/// <summary>
/// The Label Overlay is gone: no shell mode offers it and no settings category names it. The assertions read
/// the types by reflection so they still compile once the overlay's own types are deleted, and so a slot or a
/// key that creeps back fails this fixture rather than being found by a person (FR-047, FR-048).
/// </summary>
public sealed class ShellOverlayAbsenceTests
{
    [Fact]
    public void Model_ShellActionBarState_ShouldExposeNoOverlaySlot_WhenTheOverlayIsRetired()
    {
        typeof(Model_ShellActionBarState)
            .GetProperties()
            .Should()
            .NotContain(
                property => property.Name.Contains("Overlay", StringComparison.OrdinalIgnoreCase)
            );
    }

    [Fact]
    public void ViewModel_Shared_ShellActionBar_ShouldCarryNoOverlayMode_WhenTheOverlayIsRetired()
    {
        var members = typeof(ViewModel_Shared_ShellActionBar)
            .GetMembers()
            .Where(member => !member.Name.StartsWith('.'))

            // The type's own removal note in the XML doc is not a member, so only real members are read.
            .Select(member => member.Name)
            .ToList();

        members
            .Should()
            .NotContain(name => name.Contains("Overlay", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ReceivingSettingsKeys_ShouldNameNoOverlayKey_WhenTheOverlayIsRetired()
    {
        var nestedTypes = typeof(ReceivingSettingsKeys)
            .GetNestedTypes()
            .Select(type => type.Name)
            .ToList();

        nestedTypes
            .Should()
            .NotContain(name => name.Contains("Overlay", StringComparison.OrdinalIgnoreCase));

        var constants = typeof(ReceivingSettingsKeys)
            .GetFields()
            .Select(field => field.Name)
            .ToList();

        constants
            .Should()
            .NotContain(name => name.Contains("Overlay", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ReceivingSettingsDefaults_ShouldDefaultNoOverlayCaption_WhenTheOverlayIsRetired()
    {
        ReceivingSettingsDefaults
            .StringDefaults.Keys.Should()
            .NotContain(key => key.Contains("Overlay", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void SettingsManifest_ShouldListNoOverlaySetting_WhenTheOverlayIsRetired()
    {
        var manifestPath = Path.Combine(
            AppContext.BaseDirectory,
            "Module_Settings.Core",
            "Defaults",
            "settings.manifest.json"
        );

        // The manifest ships beside the settings module; when it is not on disk the fixture says so rather
        // than passing silently.
        File.Exists(manifestPath).Should().BeTrue(manifestPath);
        File.ReadAllText(manifestPath)
            .Should()
            .NotContain("LabelOverlay")
            .And.NotContain("Receiving.UiText.Shell.Overlay");
    }
}
