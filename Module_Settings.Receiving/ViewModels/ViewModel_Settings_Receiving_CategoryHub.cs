using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Settings.Core.Contracts.Services;
using MTM_Receiving_Application.Module_Settings.Core.Models;
using MTM_Receiving_Application.Module_Settings.Core.ViewModels;

namespace MTM_Receiving_Application.Module_Settings.Receiving.ViewModels;

public sealed partial class ViewModel_Settings_Receiving_CategoryHub
    : ViewModel_SettingsNavigationHubBase
{
    public ViewModel_Settings_Receiving_CategoryHub(
        IService_SettingsPagination pagination,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService
    )
        : base(pagination, errorHandler, logger, notificationService)
    {
        NavigationTitle = "Receiving Settings";
        CurrentStepTitle = NavigationTitle;

        SetSteps(
            new Model_SettingsNavigationStep(
                "Entry Defaults",
                typeof(Views.View_Settings_Receiving_EntryDefaults)
            ),
            new Model_SettingsNavigationStep(
                "Validation Rules",
                typeof(Views.View_Settings_Receiving_ValidationRules)
            ),
            new Model_SettingsNavigationStep(
                "Part Formatting",
                typeof(Views.View_Settings_Receiving_PartFormatting)
            ),
            new Model_SettingsNavigationStep(
                "Workflow Defaults",
                typeof(Views.View_Settings_Receiving_WorkflowDefaults)
            ),
            new Model_SettingsNavigationStep(
                "Keyboard Shortcuts",
                typeof(Views.View_Settings_Receiving_KeyboardShortcuts)
            ),
            new Model_SettingsNavigationStep(
                "Custom Vendor Variables",
                typeof(Views.View_Settings_Receiving_VendorVariables)
            ),
            new Model_SettingsNavigationStep(
                "Welded Part Numbers",
                typeof(Views.View_Settings_Receiving_WeldedParts)
            ),
            new Model_SettingsNavigationStep(
                "Label Files",
                typeof(Views.View_Settings_Receiving_LabelPaths)
            )
        );
    }

    public void Save()
    {
        // Nothing to save: each step page persists its own settings.
    }

    public void Reset()
    {
        // Nothing to reset: each step page resets its own fields.
    }

    public void Cancel()
    {
        // Nothing to cancel: opening a step page does not change hub state.
    }

    public void Back()
    {
        // Nothing to do: this hub page has no footer back action of its own.
    }

    public void Next()
    {
        // Nothing to do: this hub page has no footer next action of its own.
    }
}
