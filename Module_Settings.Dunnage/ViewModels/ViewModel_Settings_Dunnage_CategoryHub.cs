using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Settings.Core.Contracts.Services;
using MTM_Receiving_Application.Module_Settings.Core.Models;
using MTM_Receiving_Application.Module_Settings.Core.ViewModels;

namespace MTM_Receiving_Application.Module_Settings.Dunnage.ViewModels;

public sealed partial class ViewModel_Settings_Dunnage_CategoryHub
    : ViewModel_SettingsNavigationHubBase
{
    public ViewModel_Settings_Dunnage_CategoryHub(
        IService_SettingsPagination pagination,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService
    )
        : base(pagination, errorHandler, logger, notificationService)
    {
        NavigationTitle = "Non-Inventoried Labels Settings";
        CurrentStepTitle = NavigationTitle;

        SetSteps(
            new Model_SettingsNavigationStep(
                "Personal Defaults",
                typeof(Views.View_Settings_Dunnage_PersonalDefaults)
            ),
            new Model_SettingsNavigationStep(
                "Image Assets",
                typeof(Views.View_Settings_Dunnage_ImageAssets)
            ),
            new Model_SettingsNavigationStep(
                "Image Presentation",
                typeof(Views.View_Settings_Dunnage_ImagePresentation)
            ),
            new Model_SettingsNavigationStep(
                "Workflow Visuals",
                typeof(Views.View_Settings_Dunnage_WorkflowVisuals)
            ),
            new Model_SettingsNavigationStep(
                "Keyboard Shortcuts",
                typeof(Views.View_Settings_Dunnage_KeyboardShortcuts)
            ),
            new Model_SettingsNavigationStep(
                "Label Files",
                typeof(Views.View_Settings_Dunnage_LabelPaths)
            ),
            new Model_SettingsNavigationStep(
                "Waitlist Names",
                typeof(Views.View_Settings_Dunnage_WaitlistNames)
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
