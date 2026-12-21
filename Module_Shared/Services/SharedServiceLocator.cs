using MTM_Receiving_Application.Module_Shared.Contracts;

namespace MTM_Receiving_Application.Module_Shared.Services;

/// <summary>
/// Static accessor for XAML-instantiated behaviours that cannot receive dependency injection.
/// The application sets it once during startup.
/// </summary>
public static class SharedServiceLocator
{
    /// <summary>Gets or sets the service the tooltip behaviour resolves tooltips through.</summary>
    public static IService_SharedTooltip? TooltipService { get; set; }
}
