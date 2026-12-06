using System;
using System.Globalization;

namespace MTM_Receiving_Application.Module_Receiving.Helpers;

/// <summary>
/// Mints the batch identity <c>B-YYYYMMDD-NNN</c>.
/// </summary>
/// <remarks>
/// The sequence is session-wide rather than per view, so recreating the Edit Mode page does not
/// restart the numbering and two batches minted in the same second cannot collide. It restarts when
/// the date changes, which is why the last date is remembered beside the counter.
/// </remarks>
public static class Helper_ReceivingBatchId
{
    private static readonly object s_gate = new();
    private static DateOnly s_lastDate;
    private static int s_lastSequence;

    /// <summary>
    /// Mints the next identity for <paramref name="localDate"/>.
    /// </summary>
    /// <param name="localDate">The day the batch belongs to, in local time.</param>
    public static string Next(DateTime localDate)
    {
        var date = DateOnly.FromDateTime(localDate);
        int sequence;

        lock (s_gate)
        {
            if (date != s_lastDate)
            {
                s_lastDate = date;
                s_lastSequence = 0;
            }

            s_lastSequence++;
            sequence = s_lastSequence;
        }

        return Format(date, sequence);
    }

    /// <summary>
    /// Formats one identity without touching the counter, so a caller that already knows the
    /// sequence can reproduce the pinned shape.
    /// </summary>
    public static string Format(DateOnly date, int sequence)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sequence);

        return string.Create(
            CultureInfo.InvariantCulture,
            $"B-{date:yyyyMMdd}-{sequence:000}"
        );
    }
}
