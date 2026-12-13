using System;
using System.Collections.Generic;
using System.Linq;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.Helpers;

/// <summary>
/// Which pages a job actually makes, and how many: the chosen span of the document, then each of those
/// pages as many times as the setup asks for, in the order they were supplied (FR-024, FR-025, FR-009).
/// </summary>
/// <remarks>
/// The copies are made here, as extra pages, rather than handed to the printer as a copy count. The
/// printer's own copies would be invisible to the preview, so the operator would review one page and
/// receive it twice; making them pages means what was reviewed is what arrives.
/// </remarks>
public static class Helper_PrintPagePlan
{
    /// <summary>
    /// Expands a document's pages into the pages the job will make.
    /// </summary>
    /// <param name="pages">The document's pages, in the order the surface supplied them.</param>
    /// <param name="range">The pages the operator asked for, or <c>null</c> for all of them.</param>
    /// <param name="copies">How many copies of each page to make, held between one and fifty.</param>
    /// <returns>The pages to draw, in the order they will print.</returns>
    public static IReadOnlyList<Model_LabelLayout> Expand(
        IReadOnlyList<Model_LabelLayout> pages,
        Model_PrintPageRange? range,
        int copies
    )
    {
        if (pages.Count == 0)
        {
            return (Model_LabelLayout[])[];
        }

        var perCopy = Math.Clamp(copies, 1, Model_PrintSetup.MaximumCopies);

        var plan = new List<Model_LabelLayout>(pages.Count * perCopy);

        for (var page = 0; page < pages.Count; page++)
        {
            if (range is not null && !range.Includes(page + 1, pages.Count))
            {
                continue;
            }

            for (var copy = 0; copy < perCopy; copy++)
            {
                plan.Add(pages[page]);
            }
        }

        return plan;
    }
}
