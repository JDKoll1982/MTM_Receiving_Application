using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Receiving.Models;

namespace MTM_Receiving_Application.Module_Receiving.Helpers;

/// <summary>
/// Turns a failure into a safe operator message: one short unique incident code, the text
/// <c>Reference {incident}</c> with no provider, procedure, server or exception content, and a restricted
/// log entry linked to the same code.
/// </summary>
/// <remarks>
/// Screens display only the helper's text. The original detail goes to the restricted log through
/// <see cref="IService_ErrorHandler.LogErrorAsync"/> so no call site has to scrub an exception by hand.
/// </remarks>
public static class Helper_Receiving_OperatorMessage
{
    // Crockford-style alphabet: no I, L, O or U, so a code read aloud cannot be confused with 1 or 0.
    private const string IncidentAlphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
    private const int IncidentLength = 8;
    private const int IncidentByteCount = 5;

    /// <summary>Mints a short unique incident code, eight characters from a 40-bit random value.</summary>
    public static string CreateIncidentCode()
    {
        Span<byte> bytes = stackalloc byte[IncidentByteCount];
        RandomNumberGenerator.Fill(bytes);

        Span<char> code = stackalloc char[IncidentLength];
        uint buffer = 0;
        var bits = 0;
        var index = 0;

        foreach (var value in bytes)
        {
            buffer = (buffer << 8) | value;
            bits += 8;

            while (bits >= 5 && index < IncidentLength)
            {
                bits -= 5;
                code[index++] = IncidentAlphabet[(int)((buffer >> bits) & 31)];
            }
        }

        return new string(code[..index]);
    }

    /// <summary>
    /// Builds the operator text from a safe action sentence and the incident code. The action sentence is
    /// the caller's own copy; no provider or exception text is ever added here.
    /// </summary>
    /// <param name="operatorAction">The safe sentence naming the outcome and the recovery action.</param>
    /// <param name="incidentCode">The incident code minted for this failure.</param>
    public static string BuildOperatorMessage(string operatorAction, string incidentCode)
    {
        if (string.IsNullOrWhiteSpace(incidentCode))
        {
            throw new ArgumentException("An incident code is required.", nameof(incidentCode));
        }

        var action = operatorAction?.Trim() ?? string.Empty;

        if (action.Length == 0)
        {
            return $"Reference {incidentCode}.";
        }

        var endsSentence = action[^1] is '.' or '!' or '?';

        return endsSentence
            ? $"{action} Reference {incidentCode}."
            : $"{action}. Reference {incidentCode}.";
    }

    /// <summary>
    /// Mints an incident code, builds the safe operator message and logs the original detail under the same
    /// code. The returned result carries the code, the operator text and the retry flag.
    /// </summary>
    /// <param name="errorHandler">The restricted log sink.</param>
    /// <param name="operatorAction">The safe sentence naming the outcome and the recovery action.</param>
    /// <param name="exception">The exception that caused the failure, when there was one.</param>
    /// <param name="canRetry">True when retrying can succeed; false when the operator must change something first.</param>
    /// <param name="detail">Extra original detail for the log, when the exception does not carry it.</param>
    public static async Task<Model_ReceivingIncidentResult> DescribeFailureAsync(
        IService_ErrorHandler errorHandler,
        string operatorAction,
        Exception? exception = null,
        bool canRetry = true,
        string? detail = null
    )
    {
        ArgumentNullException.ThrowIfNull(errorHandler);

        var incidentCode = CreateIncidentCode();
        var operatorMessage = BuildOperatorMessage(operatorAction, incidentCode);

        await errorHandler.LogErrorAsync(
            BuildLogEntry(incidentCode, operatorAction, exception, detail),
            Enum_ErrorSeverity.Error,
            exception
        );

        return new Model_ReceivingIncidentResult
        {
            IncidentCode = incidentCode,
            OperatorMessage = operatorMessage,
            CanRetry = canRetry,
        };
    }

    /// <summary>
    /// The same safe message for a failed DAO result: the result's error message and exception go to the
    /// restricted log under the incident code, and the operator sees only the code and the recovery action.
    /// </summary>
    /// <param name="errorHandler">The restricted log sink.</param>
    /// <param name="operatorAction">The safe sentence naming the outcome and the recovery action.</param>
    /// <param name="result">The failed DAO result.</param>
    /// <param name="canRetry">True when retrying can succeed; false when the operator must change something first.</param>
    public static Task<Model_ReceivingIncidentResult> DescribeFailureAsync(
        IService_ErrorHandler errorHandler,
        string operatorAction,
        Model_Dao_Result result,
        bool canRetry = true
    )
    {
        ArgumentNullException.ThrowIfNull(result);

        return DescribeFailureAsync(
            errorHandler,
            operatorAction,
            result.Exception,
            canRetry,
            result.ErrorMessage
        );
    }

    private static string BuildLogEntry(
        string incidentCode,
        string? operatorAction,
        Exception? exception,
        string? detail
    )
    {
        var summary = string.IsNullOrWhiteSpace(operatorAction)
            ? "Receiving operation failed"
            : operatorAction.Trim();
        var original = !string.IsNullOrWhiteSpace(detail)
            ? detail.Trim()
            : exception?.Message?.Trim();

        var entry = new StringBuilder()
            .Append("Incident ")
            .Append(incidentCode)
            .Append(": ")
            .Append(summary);

        if (!string.IsNullOrEmpty(original))
        {
            entry.Append(" | ").Append(original);
        }

        return entry.ToString();
    }
}
