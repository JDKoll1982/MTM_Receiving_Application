using System.Collections.Generic;
using System.Threading.Tasks;

namespace MTM_Receiving_Application.Module_Reporting.Contracts;

/// <summary>
/// Supplies the stored part photo paths used by the Dunnage cards in the report PDF.
/// </summary>
public interface IService_ReportingDunnageImages
{
    /// <summary>
    /// Returns part id to absolute image path for dunnage parts that have their own stored photo.
    /// Parts without a photo are omitted, and the dictionary is case-insensitive.
    /// </summary>
    public Task<IReadOnlyDictionary<string, string>> GetPartImagePathsAsync();
}
