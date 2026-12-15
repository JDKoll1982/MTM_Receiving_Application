using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Shared.Models.Dialogs;

namespace MTM_Receiving_Application.Module_Shared.Helpers;

/// <summary>
/// Decides the scope and appearance of the shared Clear Label Data confirmation modal.
/// </summary>
public static class Helper_ClearLabelDataDialog
{
    /// <summary>
    /// Returns true only when the signed-in operator has Admin or Developer access to clear
    /// everyone's queued rows.
    /// </summary>
    public static async Task<bool> CanClearAllRowsAsync(
        IService_UserPrivileges? userPrivileges,
        int employeeNumber
    )
    {
        if (userPrivileges is null || employeeNumber <= 0)
        {
            return false;
        }

        if (!userPrivileges.IsInitialized || userPrivileges.CurrentUserId != employeeNumber)
        {
            var initializeResult = await userPrivileges.InitializeAsync(employeeNumber);
            if (!initializeResult.IsSuccess)
            {
                return false;
            }
        }

        return userPrivileges.HasAnyRole("Admin", "Developer");
    }

    /// <summary>
    /// True only when Shift requested clear-all and the signed-in operator is allowed to run it.
    /// </summary>
    public static bool IsDangerMode(bool clearAllRowsRequested, bool hasClearAllAccess) =>
        clearAllRowsRequested && hasClearAllAccess;

    public static Model_Shared_ClearLabelDataDialogRequest BuildRequest(
        string title,
        string message,
        string confirmText,
        string cancelText,
        bool clearAllRowsRequested,
        bool hasClearAllAccess,
        IReadOnlyList<Model_Shared_ClearLabelDataDialogItem> items,
        string? itemsSummary = null,
        string? notice = null
    )
    {
        var isDangerMode = IsDangerMode(clearAllRowsRequested, hasClearAllAccess);
        var scopeDetail = isDangerMode
            ? "Admin / Developer clear-all mode"
            : clearAllRowsRequested
                ? "Clear-all unavailable - Admin or Developer access required"
                : "Signed-in operator's rows";

        return new Model_Shared_ClearLabelDataDialogRequest
        {
            Title = title,
            Message = message,
            ScopeLabel = isDangerMode ? "Everyone's rows" : "Your rows only",
            ScopeDetail = scopeDetail,
            ConfirmText = confirmText,
            CancelText = cancelText,
            ItemsSummary = itemsSummary ?? string.Empty,
            Notice = notice,
            IsDangerMode = isDangerMode,
            Items = items,
        };
    }
}
