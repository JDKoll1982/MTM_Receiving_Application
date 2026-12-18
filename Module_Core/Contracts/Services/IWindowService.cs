using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;

namespace MTM_Receiving_Application.Module_Core.Contracts.Services;

public interface IService_Window
{
    public XamlRoot? GetXamlRoot();

    public Task<bool> NavigateToSettingsPageAsync(Type pageType);

    /// <summary>
    /// Opens a main-navigation route with the same scanner allow-list check, draft clearing,
    /// navigation selection and header update the navigation pane uses.
    /// </summary>
    /// <param name="routeTag">The navigation route tag.</param>
    /// <returns>True when navigation succeeded.</returns>
    public Task<bool> NavigateToRouteTagAsync(string routeTag);
}
