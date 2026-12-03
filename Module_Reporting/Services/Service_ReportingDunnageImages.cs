using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_Reporting.Contracts;

namespace MTM_Receiving_Application.Module_Reporting.Services;

/// <summary>
/// Resolves dunnage part photos through the dunnage module's service boundary so the report PDF
/// can add a card for each part that has a stored image.
/// </summary>
public class Service_ReportingDunnageImages : IService_ReportingDunnageImages
{
    private readonly IService_MySQL_Dunnage _dunnageService;
    private readonly IService_DunnageImageStorage _imageStorage;
    private readonly IService_LoggingUtility _logger;

    public Service_ReportingDunnageImages(
        IService_MySQL_Dunnage dunnageService,
        IService_DunnageImageStorage imageStorage,
        IService_LoggingUtility logger
    )
    {
        _dunnageService =
            dunnageService ?? throw new ArgumentNullException(nameof(dunnageService));
        _imageStorage = imageStorage ?? throw new ArgumentNullException(nameof(imageStorage));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<IReadOnlyDictionary<string, string>> GetPartImagePathsAsync()
    {
        var imagePaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            var partsResult = await _dunnageService.GetAllPartsAsync();
            if (!partsResult.IsSuccess || partsResult.Data is null)
            {
                if (!partsResult.IsSuccess)
                {
                    _logger.LogError(
                        $"Could not read dunnage parts for the report images: {partsResult.ErrorMessage}"
                    );
                }

                return imagePaths;
            }

            foreach (var part in partsResult.Data)
            {
                if (
                    string.IsNullOrWhiteSpace(part.PartId)
                    || string.IsNullOrWhiteSpace(part.ImagePath)
                )
                {
                    continue;
                }

                var absoluteImagePath = _imageStorage.GetDisplayAbsolutePath(part.ImagePath);
                if (string.IsNullOrWhiteSpace(absoluteImagePath))
                {
                    continue;
                }

                imagePaths[part.PartId.Trim()] = absoluteImagePath;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(
                $"Error resolving dunnage part images for the report: {ex.Message}",
                ex,
                nameof(Service_ReportingDunnageImages)
            );
        }

        return imagePaths;
    }
}
