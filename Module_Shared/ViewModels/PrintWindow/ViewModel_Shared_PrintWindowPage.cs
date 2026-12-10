using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.ViewModels.PrintWindow;

/// <summary>
/// One page of the print window. A page owns the wording its own kind of print needs; the actions, the
/// busy state and the one result strip come from the surface's print control, so a job behaves the same
/// whichever page asked for it.
/// </summary>
public partial class ViewModel_Shared_PrintWindowPage : ObservableObject
{
    /// <summary>Creates a page for one surface's print control.</summary>
    /// <param name="printControl">The control whose actions this page offers.</param>
    /// <param name="kind">Which page this is.</param>
    protected ViewModel_Shared_PrintWindowPage(
        ViewModel_Shared_PrintControl printControl,
        Enum_PrintWindowPage kind
    )
    {
        PrintControl = printControl ?? throw new ArgumentNullException(nameof(printControl));
        Kind = kind;
    }

    /// <summary>The surface's print control, which owns every action this page offers.</summary>
    public ViewModel_Shared_PrintControl PrintControl { get; }

    /// <summary>Which page this is.</summary>
    public Enum_PrintWindowPage Kind { get; }

    /// <summary>The wording the window's navigation shows for this page.</summary>
    public string Title => Model_PrintWindowPageDefinition.TitleFor(Kind);

    /// <summary>The line at the top of the page, naming what prints.</summary>
    public virtual string Headline => Title;

    /// <summary>What this page's job will print, in the operator's words.</summary>
    public virtual string SummaryText => PrintControl.ScopeText;

    /// <summary>What the operator should know about this kind of print before pressing Print.</summary>
    public virtual string GuidanceText => string.Empty;

    /// <summary>How many labels, cards or records the job holds.</summary>
    public int ScopeCount => PrintControl.ScopeCount;

    /// <summary>
    /// Whether this kind of job can lose one of its pages: a label or a card can, a table document
    /// cannot, and a page that cannot hides the whole replacement row.
    /// </summary>
    public virtual bool ShowsSingleLabelReplacement => true;

    /// <summary>The wording on the one-page replacement's number box.</summary>
    public virtual string SinglePageHeader => "Label number";

    /// <summary>The wording on the one-page replacement's button.</summary>
    public virtual string SinglePageActionText => "Print one label";

    /// <summary>How much this job will print, in the words of its own kind of print.</summary>
    public virtual string CountText =>
        ScopeCount == 1 ? "1 page will print." : $"{ScopeCount} pages will print.";

    /// <summary>
    /// The actions the surface offers beside its own print, in its own order. The preview has its own
    /// button, and a choice that is about this page is already the page's own print.
    /// </summary>
    public IReadOnlyList<Model_PrintControlItem> SecondaryActions =>
        ActionsMatching(isFallback: false);

    /// <summary>
    /// The choices that leave the application, such as the LABELVIEW path. They are shown below the
    /// job's own actions so they are never mistaken for the ordinary print.
    /// </summary>
    public IReadOnlyList<Model_PrintControlItem> FallbackActions => ActionsMatching(isFallback: true);

    /// <summary>Whether any of the job's own actions is offered.</summary>
    public Microsoft.UI.Xaml.Visibility SecondaryActionsVisibility =>
        SecondaryActions.Count > 0
            ? Microsoft.UI.Xaml.Visibility.Visible
            : Microsoft.UI.Xaml.Visibility.Collapsed;

    /// <summary>Whether any fallback is offered.</summary>
    public Microsoft.UI.Xaml.Visibility FallbackVisibility =>
        FallbackActions.Count > 0
            ? Microsoft.UI.Xaml.Visibility.Visible
            : Microsoft.UI.Xaml.Visibility.Collapsed;

    /// <summary>Whether the page has a summary worth the space it takes.</summary>
    public Microsoft.UI.Xaml.Visibility SummaryVisibility =>
        string.IsNullOrWhiteSpace(SummaryText)
            ? Microsoft.UI.Xaml.Visibility.Collapsed
            : Microsoft.UI.Xaml.Visibility.Visible;

    /// <summary>Whether the page has a count worth the space it takes.</summary>
    public Microsoft.UI.Xaml.Visibility CountVisibility =>
        string.IsNullOrWhiteSpace(CountText)
            ? Microsoft.UI.Xaml.Visibility.Collapsed
            : Microsoft.UI.Xaml.Visibility.Visible;

    /// <summary>Whether the page has guidance worth the space it takes.</summary>
    public Microsoft.UI.Xaml.Visibility GuidanceVisibility =>
        string.IsNullOrWhiteSpace(GuidanceText)
            ? Microsoft.UI.Xaml.Visibility.Collapsed
            : Microsoft.UI.Xaml.Visibility.Visible;

    private IReadOnlyList<Model_PrintControlItem> ActionsMatching(bool isFallback) =>
        PrintControl
            .MenuItems.Where(item =>
                !item.IsPrimaryAction
                && item.IsFallback == isFallback
                && item.OpensPage != Kind
                && !string.Equals(
                    item.ActionKey,
                    ViewModel_Shared_PrintControl.PreviewActionKey,
                    StringComparison.Ordinal
                )
            )
            .ToList();

    /// <summary>Whether the surface offered one action at all.</summary>
    /// <param name="actionKey">The action key to look for.</param>
    /// <returns><c>true</c> when the surface offered the action.</returns>
    public bool Offers(string actionKey) =>
        PrintControl.MenuItems.Any(item =>
            string.Equals(item.ActionKey, actionKey, StringComparison.Ordinal)
        );

    /// <summary>
    /// Whether this page prints anything at all. The setup page owns no job, so it shows neither Print
    /// nor Preview in the window's footer.
    /// </summary>
    public virtual bool OffersPrimaryPrint => true;

    /// <summary>Whether the footer's Print button belongs on this page.</summary>
    public Microsoft.UI.Xaml.Visibility PrimaryPrintVisibility =>
        OffersPrimaryPrint
            ? Microsoft.UI.Xaml.Visibility.Visible
            : Microsoft.UI.Xaml.Visibility.Collapsed;

    /// <summary>
    /// The key this page's Print button runs. A page that prints a different kind of thing from the
    /// surface's ordinary print says which of the surface's actions sends it.
    /// </summary>
    public virtual string PrintActionKey => ViewModel_Shared_PrintControl.PrintActionKey;

    /// <summary>
    /// How this page asks the window to show another of its pages, set by the window when the page is
    /// built. Without it a page can still run its own actions, it just cannot move the operator.
    /// </summary>
    public Action<Enum_PrintWindowPage>? ShowPage { get; set; }

    /// <summary>True when the surface offers the preview, which is not the same as printing.</summary>
    public Microsoft.UI.Xaml.Visibility PreviewVisibility =>
        OffersPrimaryPrint && Offers(ViewModel_Shared_PrintControl.PreviewActionKey)
            ? Microsoft.UI.Xaml.Visibility.Visible
            : Microsoft.UI.Xaml.Visibility.Collapsed;

    /// <summary>Prints the job this page describes.</summary>
    /// <returns>A task that completes when the job's outcome is known.</returns>
    [RelayCommand]
    private async Task PrintAsync() => await PrintControl.RunAsync(PrintActionKey);

    /// <summary>Shows the document without sending it.</summary>
    /// <returns>A task that completes when the preview has closed.</returns>
    [RelayCommand]
    private async Task PreviewAsync() =>
        await PrintControl.RunAsync(ViewModel_Shared_PrintControl.PreviewActionKey);

    /// <summary>Repeats the job that went out last, with the setup it used.</summary>
    /// <returns>A task that completes when the repeat's outcome is known.</returns>
    [RelayCommand]
    private async Task PrintAgainAsync() => await PrintControl.PrintAgainAsync();

    /// <summary>Opens or closes the detail behind the result sentence.</summary>
    [RelayCommand]
    private void ToggleDetails() => PrintControl.ToggleDetailsCommand.Execute(null);

    /// <summary>Runs the surface's own action again, which is where a refused setup is corrected.</summary>
    /// <returns>A task that completes when the second attempt has finished.</returns>
    [RelayCommand]
    private async Task ReconfigureAsync() => await PrintControl.ReconfigureAsync();

    /// <summary>Keeps this machine's printer defaults for this print type.</summary>
    /// <returns>A task that completes when the defaults have been kept.</returns>
    [RelayCommand]
    private async Task UsePrinterDefaultsAsync() => await PrintControl.UsePrinterDefaultsAsync();

    /// <summary>Reprints the one page of the retained job the operator named.</summary>
    /// <returns>A task that completes when the reprint's outcome is known.</returns>
    [RelayCommand]
    private async Task ReplaceSingleLabelAsync() =>
        await PrintControl.ReplaceSingleLabelCommand.ExecuteAsync(null);

    /// <summary>Opens the printing help topic this print type points at.</summary>
    /// <returns>A task that completes when the topic has been asked for.</returns>
    [RelayCommand]
    private async Task OpenHelpAsync() => await PrintControl.OpenHelpAsync();

    /// <summary>Runs one of the surface's own actions by its key.</summary>
    /// <param name="actionKey">The action key the surface named.</param>
    /// <returns>A task that completes when the action has finished.</returns>
    public Task RunAsync(string actionKey)
    {
        // A choice that is about another kind of print shows that page instead of sending it from here,
        // so the operator reads what will print before it prints.
        var item = PrintControl.MenuItems.FirstOrDefault(candidate =>
            string.Equals(candidate.ActionKey, actionKey, StringComparison.Ordinal)
        );

        if (item?.OpensPage is { } page && ShowPage is not null)
        {
            ShowPage(page);
            return Task.CompletedTask;
        }

        return PrintControl.RunAsync(actionKey);
    }
}
