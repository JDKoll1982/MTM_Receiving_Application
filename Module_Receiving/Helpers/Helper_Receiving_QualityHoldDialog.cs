using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Core.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;

namespace MTM_Receiving_Application.Module_Receiving.Helpers;

/// <summary>
/// The one quality-hold dialog and its wording, shared by Manual Entry and Edit Mode so both entry paths
/// confirm a hold the same way. The initial hold notice stays distinct from the save-time acknowledgement.
/// </summary>
/// <remarks>
/// Every dialog takes its theme from the host window through
/// <see cref="Helper_UI_ContentDialogTheme.ApplyTheme"/> and inherits its text colours and size, so no
/// literal colour or font size is set here. Cancel is the default button on every prompt.
/// </remarks>
public static class Helper_Receiving_QualityHoldDialog
{
    /// <summary>Title of the notice shown when a restricted part is first entered.</summary>
    public const string HoldNoticeTitle = "Quality Hold Required";

    /// <summary>Primary button of the initial hold notice.</summary>
    public const string HoldNoticeApprovalText = "I Understand - Will Contact Quality";

    /// <summary>Cancel button of the initial hold notice.</summary>
    public const string HoldNoticeCancelText = "Cancel Entry";

    /// <summary>Title of the acknowledgement shown before restricted loads are saved.</summary>
    public const string AcknowledgementTitle = "Final Quality Hold Confirmation";

    /// <summary>Primary button of the save-time acknowledgement, identical for Manual Entry and Edit Mode.</summary>
    public const string AcknowledgementApprovalText = "Yes - Save Now";

    /// <summary>Cancel button of the save-time acknowledgement, the safe choice.</summary>
    public const string AcknowledgementCancelText = "No - Cancel Save";

    /// <summary>
    /// The initial hold notice text: what the hold means and what the operator must do now. It never asks
    /// for the save-time acknowledgement, which is a separate dialog.
    /// </summary>
    /// <param name="partId">The restricted part.</param>
    /// <param name="restrictionType">The hold restriction type, when known.</param>
    public static string BuildHoldNoticeText(string? partId, string? restrictionType)
    {
        var part = string.IsNullOrWhiteSpace(partId) ? "This part" : partId.Trim();
        var restriction = string.IsNullOrWhiteSpace(restrictionType)
            ? string.Empty
            : $" ({restrictionType.Trim()})";

        return $"{part}{restriction} requires a quality hold.\n\n"
            + "Contact Quality now. Quality must inspect and accept this load before it is saved.\n\n"
            + "Do not sign paperwork until Quality accepts. You will be asked to confirm again before the load is saved.";
    }

    /// <summary>
    /// The save-time acknowledgement text: the loads that still need a hold acknowledgement and the confirm
    /// question. Distinct from the initial notice so the operator confirms a separate step.
    /// </summary>
    /// <param name="loadsWithHolds">The loads that still require a hold acknowledgement.</param>
    public static string BuildAcknowledgementText(
        IReadOnlyList<Model_ReceivingLoad> loadsWithHolds
    )
    {
        ArgumentNullException.ThrowIfNull(loadsWithHolds);

        var builder = new StringBuilder()
            .Append("Confirm Quality has inspected and accepted every load listed below.")
            .Append("\n\n");

        foreach (var load in loadsWithHolds)
        {
            if (load is null)
            {
                continue;
            }

            builder
                .Append("  \u2022 ")
                .Append(string.IsNullOrWhiteSpace(load.PartID) ? "Unknown part" : load.PartID.Trim());

            if (!string.IsNullOrWhiteSpace(load.QualityHoldRestrictionType))
            {
                builder.Append(" (").Append(load.QualityHoldRestrictionType.Trim()).Append(')');
            }

            builder.Append('\n');
        }

        return builder
            .Append("\nOnly save when Quality has accepted each load.")
            .ToString();
    }

    /// <summary>Builds the themed initial hold notice dialog for one restricted part.</summary>
    /// <param name="xamlRoot">The host window's XamlRoot.</param>
    /// <param name="partId">The restricted part.</param>
    /// <param name="restrictionType">The hold restriction type, when known.</param>
    public static ContentDialog BuildHoldNoticeDialog(
        XamlRoot xamlRoot,
        string? partId,
        string? restrictionType
    )
    {
        return BuildDialog(
            xamlRoot,
            HoldNoticeTitle,
            BuildHoldNoticeText(partId, restrictionType),
            HoldNoticeApprovalText,
            HoldNoticeCancelText
        );
    }

    /// <summary>Builds the themed save-time acknowledgement dialog for the loads with holds.</summary>
    /// <param name="xamlRoot">The host window's XamlRoot.</param>
    /// <param name="loadsWithHolds">The loads that still require a hold acknowledgement.</param>
    public static ContentDialog BuildAcknowledgementDialog(
        XamlRoot xamlRoot,
        IReadOnlyList<Model_ReceivingLoad> loadsWithHolds
    )
    {
        return BuildDialog(
            xamlRoot,
            AcknowledgementTitle,
            BuildAcknowledgementText(loadsWithHolds),
            AcknowledgementApprovalText,
            AcknowledgementCancelText
        );
    }

    /// <summary>
    /// Shows the initial hold notice. True when the operator acknowledged the notice; false when cancelled.
    /// </summary>
    /// <param name="xamlRoot">The host window's XamlRoot.</param>
    /// <param name="partId">The restricted part.</param>
    /// <param name="restrictionType">The hold restriction type, when known.</param>
    public static async Task<bool> ShowHoldNoticeAsync(
        XamlRoot xamlRoot,
        string? partId,
        string? restrictionType
    )
    {
        var dialog = BuildHoldNoticeDialog(xamlRoot, partId, restrictionType);

        return await dialog.ShowAsync() == ContentDialogResult.Primary;
    }

    /// <summary>
    /// Shows the save-time acknowledgement. True when the operator approved the save; false when cancelled.
    /// </summary>
    /// <param name="xamlRoot">The host window's XamlRoot.</param>
    /// <param name="loadsWithHolds">The loads that still require a hold acknowledgement.</param>
    public static async Task<bool> ShowAcknowledgementAsync(
        XamlRoot xamlRoot,
        IReadOnlyList<Model_ReceivingLoad> loadsWithHolds
    )
    {
        var dialog = BuildAcknowledgementDialog(xamlRoot, loadsWithHolds);

        return await dialog.ShowAsync() == ContentDialogResult.Primary;
    }

    private static ContentDialog BuildDialog(
        XamlRoot xamlRoot,
        string title,
        string text,
        string primaryButtonText,
        string closeButtonText
    )
    {
        ArgumentNullException.ThrowIfNull(xamlRoot);

        var dialog = new ContentDialog
        {
            Title = title,
            Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap },
            PrimaryButtonText = primaryButtonText,
            CloseButtonText = closeButtonText,
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = xamlRoot,
        };

        Helper_UI_ContentDialogTheme.ApplyTheme(dialog, xamlRoot);
        return dialog;
    }
}
