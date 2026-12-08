namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>
/// What came back from a label print run: whether anything was sent, how many tags went to the
/// printer, and why nothing did when the run stopped.
/// </summary>
/// <param name="WasPrinted">True when the operator printed from the preview.</param>
/// <param name="LabelsPrinted">How many tags were sent; zero when nothing was printed.</param>
/// <param name="Message">The reason nothing was printed, or <c>null</c> when the run succeeded.</param>
public sealed record Model_LabelPrintResult(bool WasPrinted, int LabelsPrinted, string? Message)
{
    /// <summary>The operator closed the preview without printing.</summary>
    /// <returns>The outcome to report; the caller supplies the wording.</returns>
    public static Model_LabelPrintResult Cancelled() => new(false, 0, null);

    /// <summary>The run printed this many tags.</summary>
    /// <param name="labelsPrinted">How many tags were sent.</param>
    /// <returns>The outcome to report.</returns>
    public static Model_LabelPrintResult Printed(int labelsPrinted) =>
        new(true, labelsPrinted, null);

    /// <summary>The run could not print, for the reason given.</summary>
    /// <param name="message">The reason, written for the operator.</param>
    /// <returns>The outcome to report.</returns>
    public static Model_LabelPrintResult Failed(string message) => new(false, 0, message);
}
