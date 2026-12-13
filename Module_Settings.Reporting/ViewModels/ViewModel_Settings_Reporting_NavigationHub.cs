using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Settings.Core.Contracts.Services;
using MTM_Receiving_Application.Module_Settings.Core.Models;
using MTM_Receiving_Application.Module_Settings.Core.ViewModels;

namespace MTM_Receiving_Application.Module_Settings.Reporting.ViewModels;

public sealed partial class ViewModel_Settings_Reporting_NavigationHub
    : ViewModel_SettingsNavigationHubBase
{
    public ViewModel_Settings_Reporting_NavigationHub(
        IService_SettingsPagination pagination,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService
    )
        : base(pagination, errorHandler, logger, notificationService)
    {
        NavigationTitle = "Reporting Settings";
        CurrentStepTitle = NavigationTitle;

        SetSteps(
            new Model_SettingsNavigationStep(
                "Report PDF Output",
                typeof(Views.View_Settings_Reporting_PdfOutput)
            ),
            new Model_SettingsNavigationStep(
                "Email Recipients",
                typeof(Views.View_Settings_Reporting_EmailRecipients)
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
