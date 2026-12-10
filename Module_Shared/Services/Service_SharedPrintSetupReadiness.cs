using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;

namespace MTM_Receiving_Application.Module_Shared.Services;

/// <summary>
/// Reads every print type's saved setup and names the ones that still have no printer, so the shell can
/// point an operator at the Printing settings page instead of letting the first print fail (FR-006, FR-041).
/// </summary>
/// <remarks>
/// A setup belongs to the operator, so this answers for whoever is signed in. A store that cannot be read
/// counts as unconfigured: the print would fail for the same reason, and the page it opens is where the
/// operator can see the store.
/// </remarks>
public sealed class Service_SharedPrintSetupReadiness : IService_SharedPrintSetupReadiness
{
    private readonly IService_SharedPrintSettings _settings;

    /// <summary>Creates the check.</summary>
    /// <param name="settings">Where each print type's setup is kept.</param>
    public Service_SharedPrintSetupReadiness(IService_SharedPrintSettings settings)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Model_PrintTypeDefinition>> FindUnconfiguredPrintTypesAsync(
        CancellationToken cancellationToken = default
    )
    {
        var unconfigured = new List<Model_PrintTypeDefinition>();

        foreach (var printType in PrintTypeCatalog.All)
        {
            cancellationToken.ThrowIfCancellationRequested();

            Model_PrintSetup setup;

            try
            {
                setup = await _settings.GetAsync(printType.Key);
            }
            catch (Exception)
            {
                unconfigured.Add(printType);
                continue;
            }

            if (string.IsNullOrWhiteSpace(setup.PrinterName))
            {
                unconfigured.Add(printType);
            }
        }

        return unconfigured;
    }
}
