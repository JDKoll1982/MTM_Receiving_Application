using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.Settings;
using MTM_Receiving_Application.Module_Receiving.ViewModels;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;

/// <summary>
/// Builds a batch window over fixed rows, with the part and location lookups answered by stubs.
/// </summary>
internal static class TestSupport_BatchEditViewModelFactory
{
    internal static IService_InforVisual CreateInforVisual(
        bool exactPartMatch,
        bool fuzzyMatch,
        bool locationExists,
        bool lookupFails,
        Task<Model_Dao_Result<Model_InforVisualPart?>>? pendingPartLookup,
        bool locationLookupFails = false
    )
    {
        var inforVisual = new Mock<IService_InforVisual>();

        inforVisual
            .Setup(service => service.GetPartByIDAsync(It.IsAny<string>()))
            .Returns(
                pendingPartLookup
                    ?? Task.FromResult(
                        lookupFails
                            ? Model_Dao_Result_Factory.Failure<Model_InforVisualPart?>(
                                "lookup unavailable"
                            )
                            : Model_Dao_Result_Factory.Success<Model_InforVisualPart?>(
                                exactPartMatch
                                    ? new Model_InforVisualPart
                                    {
                                        PartID = "MMC000767",
                                        Description = "COIL 0.250 X 48",
                                        UnitOfMeasure = "LB",
                                        PartType = "Coil",
                                    }
                                    : null
                            )
                    )
            );

        inforVisual
            .Setup(service => service.FuzzySearchPartsAsync(It.IsAny<string>()))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<List<Model_FuzzySearchResult>>(
                    fuzzyMatch
                        ? new List<Model_FuzzySearchResult>
                        {
                            new() { Key = "MMC000767", Label = "MMC000767" },
                        }
                        : new List<Model_FuzzySearchResult>()
                )
            );

        inforVisual
            .Setup(service =>
                service.LocationExistsAsync(It.IsAny<string>(), It.IsAny<string>())
            )
            .ReturnsAsync(
                locationLookupFails
                    ? Model_Dao_Result_Factory.Failure<bool>("location lookup unavailable")
                    : Model_Dao_Result_Factory.Success(locationExists)
            );

        return inforVisual.Object;
    }

    internal static IService_QualityHoldWarning CreateQualityHold(bool restrictedPart)
    {
        var qualityHold = new Mock<IService_QualityHoldWarning>();
        qualityHold
            .Setup(service => service.IsRestrictedPart(It.IsAny<string?>()))
            .Returns(restrictedPart);
        return qualityHold.Object;
    }

    internal static IService_ReceivingSettings CreateSettings()
    {
        var settings = new Mock<IService_ReceivingSettings>();
        settings
            .Setup(service => service.GetStringAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync(
                (string key, int? _) =>
                    ReceivingSettingsDefaults.StringDefaults.TryGetValue(key, out var value)
                        ? value
                        : string.Empty
            );
        settings
            .Setup(service => service.GetIntAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync(
                (string key, int? _) =>
                    ReceivingSettingsDefaults.IntDefaults.TryGetValue(key, out var value)
                        ? value
                        : 0
            );
        settings
            .Setup(service => service.GetBoolAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync(false);

        return settings.Object;
    }

    internal static ViewModel_Receiving_BatchEdit Create(
        IReadOnlyList<Model_ReceivingLoad> rows,
        bool exactPartMatch = true,
        bool fuzzyMatch = false,
        bool restrictedPart = false,
        bool locationExists = true,
        bool lookupFails = false,
        Task<Model_Dao_Result<Model_InforVisualPart?>>? pendingPartLookup = null,
        bool locationLookupFails = false,
        Enum_DataSourceType sourceMode = Enum_DataSourceType.Memory
    )
    {
        return new ViewModel_Receiving_BatchEdit(
            rows,
            sourceMode,
            CreateInforVisual(
                exactPartMatch,
                fuzzyMatch,
                locationExists,
                lookupFails,
                pendingPartLookup,
                locationLookupFails
            ),
            CreateQualityHold(restrictedPart),
            CreateSettings(),
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object
        );
    }

    internal static List<Model_ReceivingLoad> Rows(
        int count = 3,
        decimal weight = 45500m,
        int packagesPerLoad = 1)
    {
        return Enumerable
            .Range(1, count)
            .Select(index => new Model_ReceivingLoad
            {
                LoadNumber = index,
                PartID = "MMC000659",
                HeatLotNumber = "25-1043",
                InitialLocation = "V-F0-07",
                WeightQuantity = weight,
                PackagesPerLoad = packagesPerLoad,
            })
            .ToList();
    }
}
