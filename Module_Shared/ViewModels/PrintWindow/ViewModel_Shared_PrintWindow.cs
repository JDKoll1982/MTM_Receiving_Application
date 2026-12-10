using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.ViewModels.PrintWindow;

/// <summary>
/// The print window's shell: the pages this requester needs, the page on show, and the one signal that
/// closes the window. Every page it holds is a page of the same surface's print control, so a job the
/// window starts behaves exactly as it did when the control owned it.
/// </summary>
public partial class ViewModel_Shared_PrintWindow : ObservableObject
{
    private readonly TaskCompletionSource _completion = new(
        TaskCreationOptions.RunContinuationsAsynchronously
    );

    /// <summary>Creates the window for one surface's print control.</summary>
    /// <param name="printControl">The control that asked for the window.</param>
    public ViewModel_Shared_PrintWindow(ViewModel_Shared_PrintControl printControl)
    {
        PrintControl = printControl ?? throw new ArgumentNullException(nameof(printControl));
        Pages = new ObservableCollection<Model_PrintWindowPageDefinition>(printControl.WindowPages);
        _selectedPage = Pages.Count > 0 ? Pages[0] : null;
        _selectedPageViewModel = _selectedPage is null ? null : CreatePage(_selectedPage.Kind);
    }

    /// <summary>The control that asked for the window.</summary>
    public ViewModel_Shared_PrintControl PrintControl { get; }

    /// <summary>What this window prints, in the operator's words.</summary>
    public string Title => $"{PrintControl.PrimaryLabel} · {PrintControl.ScopeName}";

    /// <summary>The scope and its count, as the surface shows them.</summary>
    public string ScopeText => PrintControl.ScopeText;

    /// <summary>The pages this requester's window offers, its own page first.</summary>
    public ObservableCollection<Model_PrintWindowPageDefinition> Pages { get; }

    /// <summary>The page the window shows now.</summary>
    [ObservableProperty]
    private Model_PrintWindowPageDefinition? _selectedPage;

    /// <summary>True once the operator has closed the window.</summary>
    public Task Completion => _completion.Task;

    /// <summary>The view model of the page on show, which a change of <see cref="SelectedPage"/> replaces.</summary>
    public ViewModel_Shared_PrintWindowPage? SelectedPageViewModel
    {
        get => _selectedPageViewModel;
        private set => SetProperty(ref _selectedPageViewModel, value);
    }

    private ViewModel_Shared_PrintWindowPage? _selectedPageViewModel;

    /// <summary>Closes the window.</summary>
    public void Dismiss() => _completion.TrySetResult();

    partial void OnSelectedPageChanged(Model_PrintWindowPageDefinition? value)
    {
        if (value is not null)
        {
            SelectedPageViewModel = CreatePage(value.Kind);
        }
    }

    /// <summary>Opens the window on the page the requester needs, so a label job never lands on a report page.</summary>
    /// <param name="printControl">The control that asked for the window.</param>
    /// <param name="startPage">The page to show first, or the control's own page when nothing is named.</param>
    /// <returns>The window's view model, ready to host.</returns>
    public static ViewModel_Shared_PrintWindow For(
        ViewModel_Shared_PrintControl printControl,
        Enum_PrintWindowPage? startPage = null
    )
    {
        var window = new ViewModel_Shared_PrintWindow(printControl);

        if (startPage is null)
        {
            return window;
        }

        foreach (var page in window.Pages)
        {
            if (page.Kind == startPage)
            {
                window.SelectedPage = page;
                break;
            }
        }

        return window;
    }

    /// <summary>
    /// Puts the page of one kind on show, which is how a choice about another kind of print moves the
    /// operator to the page that describes it.
    /// </summary>
    /// <param name="kind">The page to show.</param>
    public void MoveTo(Enum_PrintWindowPage kind)
    {
        foreach (var page in Pages)
        {
            if (page.Kind == kind)
            {
                SelectedPage = page;
                return;
            }
        }
    }

    [RelayCommand]
    private void Close() => Dismiss();

    private ViewModel_Shared_PrintWindowPage CreatePage(Enum_PrintWindowPage kind)
    {
        var page = kind switch
        {
            Enum_PrintWindowPage.Labels => new ViewModel_Shared_PrintWindowPageLabels(PrintControl),
            Enum_PrintWindowPage.MiniLabels => new ViewModel_Shared_PrintWindowPageMiniLabels(
                PrintControl
            ),
            Enum_PrintWindowPage.Cards => new ViewModel_Shared_PrintWindowPageCards(PrintControl),
            Enum_PrintWindowPage.Settings => new ViewModel_Shared_PrintWindowPageSettings(
                PrintControl
            ),
            _ => (ViewModel_Shared_PrintWindowPage)
                new ViewModel_Shared_PrintWindowPageDocument(PrintControl),
        };

        page.ShowPage = MoveTo;

        return page;
    }
}
