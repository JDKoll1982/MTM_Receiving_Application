using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Data.SqlClient;

namespace MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;

/// <summary>
/// Classifies a failed Infor Visual read as unreachability versus a genuine query fault.
/// </summary>
/// <remarks>
/// Deliberately narrow, matching the Waitlist executor: only connectivity, timeout and login failures count
/// as unreachable. Script, syntax, permission and configuration errors surface as failures so the cache can
/// never mask them.
/// </remarks>
public static class Service_InforVisualErrorClassifier
{
    private static readonly HashSet<int> s_unreachableSqlErrorNumbers =
    [
        -2, 20, 53, 64, 121, 233, 258, 1231, 4060, 10053, 10054, 10060, 10061, 11001, 18456,
    ];

    /// <summary>Whether the exception means Infor Visual could not be reached or authenticated.</summary>
    public static bool IsUnreachable(Exception exception, bool callerCancelled)
    {
        ArgumentNullException.ThrowIfNull(exception);

        if (exception is OperationCanceledException)
        {
            return !callerCancelled;
        }

        if (exception is COMException || exception is TimeoutException)
        {
            return true;
        }

        if (exception is SqlException sqlException)
        {
            return s_unreachableSqlErrorNumbers.Contains(sqlException.Number);
        }

        return false;
    }
}
