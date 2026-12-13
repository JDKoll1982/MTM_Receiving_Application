using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Settings.Core.Contracts.Services;
using MTM_Receiving_Application.Module_Settings.Core.Models;
using MTM_Receiving_Application.Module_Settings.Core.ViewModels;

namespace MTM_Receiving_Application.Module_Settings.Dunnage.ViewModels;

public sealed partial class ViewModel_Settings_Dunnage_NavigationHub
    : ViewModel_SettingsNavigationHubBase
{
    public ViewModel_Settings_Dunnage_NavigationHub(
        IService_SettingsPagination pagination,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService
    )
        : base(pagination, errorHandler, logger, notificationService)
    {
        NavigationTitle = "Non-Inventoried Labels Navigation";
        CurrentStepTitle = NavigationTitle;

        SetSteps(
            new Model_SettingsNavigationStep(
                "Overview",
                typeof(Views.View_Settings_Dunnage_SettingsOverview)
            ),
            new Model_SettingsNavigationStep(
                "User Preferences",
                typeof(Views.View_Settings_Dunnage_UserPreferences)
            ),
            new Model_SettingsNavigationStep("UI/UX", typeof(Views.View_Settings_Dunnage_UiUx)),
            new Model_SettingsNavigationStep(
                "Workflow",
                typeof(Views.View_Settings_Dunnage_Workflow)
            ),
            new Model_SettingsNavigationStep(
                "Permissions",
                typeof(Views.View_Settings_Dunnage_Permissions)
            ),
            new Model_SettingsNavigationStep("Audit", typeof(Views.View_Settings_Dunnage_Audit))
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
