using System;

namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// Which pages of a document a print job covers: every page, the page on screen, or a chosen span.
/// </summary>
public enum Enum_PrintPageRangeKind
{
    /// <summary>Every page of the document.</summary>
    All = 0,

    /// <summary>The single page currently shown.</summary>
    Current = 1,

    /// <summary>A span from a first page to a last page.</summary>
    Custom = 2,
}

/// <summary>
/// The pages of a document a print job covers. A custom range is refused when its last page comes
/// before its first or runs past the document's page count.
/// </summary>
public sealed class Model_PrintPageRange
{
    /// <summary>Creates an all-pages range.</summary>
    public Model_PrintPageRange()
    {
    }

    /// <summary>Creates a range with the given choice and page span.</summary>
    /// <param name="kind">Which of the three choices this range is.</param>
    /// <param name="firstPage">The first page of a custom range, one-based.</param>
    /// <param name="lastPage">The last page of a custom range, one-based.</param>
    public Model_PrintPageRange(Enum_PrintPageRangeKind kind, int firstPage, int lastPage)
    {
        Kind = kind;
        FirstPage = firstPage;
        LastPage = lastPage;
    }

    /// <summary>Which of the three choices this range is.</summary>
    public Enum_PrintPageRangeKind Kind { get; set; } = Enum_PrintPageRangeKind.All;

    /// <summary>The first page of a custom range, one-based.</summary>
    public int FirstPage { get; set; }

    /// <summary>The last page of a custom range, one-based.</summary>
    public int LastPage { get; set; }

    /// <summary>
    /// Whether a page of a document falls inside this range, for deciding what actually prints.
    /// </summary>
    /// <param name="pageNumber">The page, one-based.</param>
    /// <param name="pageCount">How many pages the document has.</param>
    /// <returns><c>true</c> when the page is part of the job.</returns>
    public bool Includes(int pageNumber, int pageCount) =>
        Kind switch
        {
            Enum_PrintPageRangeKind.All => true,
            Enum_PrintPageRangeKind.Current => pageNumber == FirstPage,
            Enum_PrintPageRangeKind.Custom =>
                pageNumber >= Math.Max(1, FirstPage) && pageNumber <= Math.Min(pageCount, LastPage),
            _ => true,
        };

    /// <summary>
    /// Whether the range is acceptable against a document of <paramref name="pageCount"/> pages.
    /// Only a custom range is checked; the other two choices are always acceptable.
    /// </summary>
    /// <param name="pageCount">How many pages the document has.</param>
    /// <param name="reason">Why the range is refused, or <c>null</c> when it is acceptable.</param>
    /// <returns><c>true</c> when the range can be printed; otherwise <c>false</c>.</returns>
    public bool TryValidate(int pageCount, out string? reason)
    {
        if (Kind != Enum_PrintPageRangeKind.Custom)
        {
            reason = null;
            return true;
        }

        if (LastPage < FirstPage)
        {
            reason = "The last page comes before the first page.";
            return false;
        }

        if (LastPage > pageCount)
        {
            reason = $"The last page is past the end of the document, which has {pageCount} pages.";
            return false;
        }

        reason = null;
        return true;
    }
}
