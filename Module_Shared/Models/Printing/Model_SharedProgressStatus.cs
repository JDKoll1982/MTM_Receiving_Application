namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// One line of progress for work that takes long enough to explain itself: what is happening now, an
/// optional sentence about it, and an optional fraction when the work can count itself.
/// </summary>
/// <param name="Status">What is happening, in the operator's words.</param>
/// <param name="Detail">A sentence under the status, or empty when there is nothing more to say.</param>
/// <param name="Fraction">
/// How much of the work is done, from 0 to 1, or <c>null</c> while the work cannot count itself. A
/// fraction turns the bar from indeterminate into a progress bar.
/// </param>
public sealed record Model_SharedProgressStatus(
    string Status,
    string Detail = "",
    double? Fraction = null
);
