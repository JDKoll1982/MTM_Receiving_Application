using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_Receiving.Helpers;

/// <summary>
/// Fills in the scrap type the receiving label prints under the description.
/// </summary>
/// <remarks>
/// The label reads this from Infor Visual rather than from the queue: the label's own expression was
/// <c>Select p.USER_8 From dbo.PART Where p.ID = {part_id}</c>, and the queue table has no column for it.
/// It is looked up once per part on the tag rather than once per tag, so a receipt of five tags of the
/// same part is one query, and a lookup that fails prints no scrap line instead of stopping the print.
/// </remarks>
public static class Helper_ReceivingLabelScrapType
{
    private static readonly IReadOnlyList<Model_ReceivingLabelContent> s_none = (Model_ReceivingLabelContent[])[];

    /// <summary>How many parts are looked up at once, which keeps a large receipt off Infor Visual's queue.</summary>
    private const int LookupConcurrency = 4;

    /// <summary>
    /// Returns the same tags with each one's scrap type filled from the part's Infor Visual record.
    /// </summary>
    /// <remarks>
    /// One lookup per distinct part, and the parts are looked up together rather than one after another:
    /// each is an independent read against Infor Visual, and a receipt of several parts used to wait for
    /// every query in turn before the preview could open. The results are keyed without regard to case, so
    /// two spellings of one part share a lookup, and a part that cannot be read simply prints no line.
    /// </remarks>
    /// <param name="inforVisual">The read-only Infor Visual service; when null the tags are unchanged.</param>
    /// <param name="tags">The tags about to be printed.</param>
    /// <returns>The tags to print, with the scrap line filled where the part carries one.</returns>
    public static async Task<IReadOnlyList<Model_ReceivingLabelContent>> ApplyAsync(
        IService_InforVisual? inforVisual,
        IReadOnlyList<Model_ReceivingLabelContent> tags
    )
    {
        if (inforVisual is null || tags is null || tags.Count == 0)
        {
            return tags ?? s_none;
        }

        var partIds = tags
            .Select(tag => tag.PartId?.Trim() ?? string.Empty)
            .Where(partId => partId.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var scrapByPart = new ConcurrentDictionary<string, string>(
            StringComparer.OrdinalIgnoreCase
        );

        await Parallel.ForEachAsync(
            partIds,
            new ParallelOptions { MaxDegreeOfParallelism = LookupConcurrency },
            async (partId, _) =>
            {
                scrapByPart[partId] = await ReadScrapTypeAsync(inforVisual, partId);
            }
        );

        var filled = new List<Model_ReceivingLabelContent>(tags.Count);

        foreach (var tag in tags)
        {
            var partId = tag.PartId?.Trim() ?? string.Empty;
            var scrapType = partId.Length == 0
                ? string.Empty
                : scrapByPart.GetValueOrDefault(partId, string.Empty);

            filled.Add(
                string.IsNullOrWhiteSpace(scrapType)
                    ? tag
                    : tag with { ScrapType = scrapType }
            );
        }

        return filled;
    }

    private static async Task<string> ReadScrapTypeAsync(
        IService_InforVisual inforVisual,
        string partId
    )
    {
        try
        {
            var part = await inforVisual.GetPartByIDAsync(partId);

            return part.IsSuccess && part.Data is not null
                ? part.Data.ScrapType?.Trim() ?? string.Empty
                : string.Empty;
        }
        catch (Exception)
        {
            // Infor Visual being unreachable must not stop a print: the tag simply carries no scrap line.
            return string.Empty;
        }
    }
}
