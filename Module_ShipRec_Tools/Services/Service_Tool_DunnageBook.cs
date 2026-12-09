using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Reporting;
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_Dunnage.Helpers;
using MTM_Receiving_Application.Module_Dunnage.Models;
using MTM_Receiving_Application.Module_ShipRec_Tools.Contracts;
using MTM_Receiving_Application.Module_ShipRec_Tools.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;

namespace MTM_Receiving_Application.Module_ShipRec_Tools.Services;

/// <summary>
/// Loads dunnage master data and builds a paged 8.5x11 portrait "book" document from
/// the selected parts.
/// </summary>
public class Service_Tool_DunnageBook : IService_Tool_DunnageBook
{
    private const int CardsPerPage = 6;
    private const int TocEntriesPerPage = 32;

    private readonly IService_MySQL_Dunnage _dunnageService;
    private readonly IService_LoggingUtility _logger;

    private static readonly string s_fallbackImagePath = Path.Combine(
        AppContext.BaseDirectory,
        "Assets",
        "DunnageBookNoImage.png"
    );

    private static readonly string s_coverLogoPath = Path.Combine(
        AppContext.BaseDirectory,
        "Assets",
        "MTMLogo.jpg"
    );

    private const string PlaceholderSvgDataUri =
        "data:image/svg+xml;base64,"
        + "PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHdpZHRoPSI0MDAiIGhlaWdodD0iMzAwIj48cmVjdCB3aWR0aD0iMTAwJSIgaGVpZ2h0PSIxMDAlIiBmaWxsPSIjZTBlMGUwIi8+PHRleHQgeD0iNTAlIiB5PSI1MCUiIGZvbnQtZmFtaWx5PSJBcmlhbCIgZm9udC1zaXplPSIyNCIgZmlsbD0iIzkwOTA5MCIgdGV4dC1hbmNob3I9Im1pZGRsZSIgZG9taW5hbnQtYmFzZWxpbmU9Im1pZGRsZSI+Tm8gSW1hZ2U8L3RleHQ+PC9zdmc+";

    public Service_Tool_DunnageBook(
        IService_MySQL_Dunnage dunnageService,
        IService_LoggingUtility logger
    )
    {
        ArgumentNullException.ThrowIfNull(dunnageService);
        ArgumentNullException.ThrowIfNull(logger);
        _dunnageService = dunnageService;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<Model_Dao_Result<List<Model_Tool_DunnageBook_TypeGroup>>> LoadDunnageGroupsAsync()
    {
        try
        {
            var typesResult = await _dunnageService.GetAllTypesAsync();
            if (!typesResult.IsSuccess || typesResult.Data is null)
            {
                return Model_Dao_Result_Factory.Failure<List<Model_Tool_DunnageBook_TypeGroup>>(
                    typesResult.ErrorMessage
                );
            }

            var partsResult = await _dunnageService.GetAllPartsAsync();
            if (!partsResult.IsSuccess || partsResult.Data is null)
            {
                return Model_Dao_Result_Factory.Failure<List<Model_Tool_DunnageBook_TypeGroup>>(
                    partsResult.ErrorMessage
                );
            }

            var fieldsByType = await LoadCustomFieldsByTypeAsync(typesResult.Data);
            var groups = BuildGroups(typesResult.Data, partsResult.Data, fieldsByType);

            _logger.LogInfo($"Loaded {groups.Count} dunnage type group(s) for the book builder.");
            return Model_Dao_Result_Factory.Success(groups);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error loading dunnage groups: {ex.Message}", ex);
            return Model_Dao_Result_Factory.Failure<List<Model_Tool_DunnageBook_TypeGroup>>(
                $"Failed to load dunnage data: {ex.Message}",
                ex
            );
        }
    }

    /// <inheritdoc />
    public Task<Model_Dao_Result<Model_PrintDocument>> BuildBookAsync(
        IReadOnlyList<Model_Tool_DunnageBook_TypeGroup> typeGroups,
        Model_Tool_DunnageBook_Config config
    )
    {
        try
        {
            ArgumentNullException.ThrowIfNull(typeGroups);
            ArgumentNullException.ThrowIfNull(config);

            var title = string.IsNullOrWhiteSpace(config.CoverTitle)
                ? Model_Tool_DunnageBook_Config.DefaultCoverTitle
                : config.CoverTitle.Trim();

            var sections = typeGroups
                .Select(group => (
                    group.TypeName,
                    Entries: (IReadOnlyList<Model_Tool_DunnageBook_Entry>)
                        group
                            .Entries.Where(entry => entry.IsSelected)
                            .OrderBy(entry => entry.PartId, StringComparer.OrdinalIgnoreCase)
                            .ToList()
                ))
                .Where(section => section.Entries.Count > 0)
                .OrderBy(section => section.TypeName, StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (sections.Count == 0)
            {
                return Task.FromResult(
                    Model_Dao_Result_Factory.Failure<Model_PrintDocument>(
                        "No dunnage parts are selected. Select at least one part to generate the book."
                    )
                );
            }

            var fallbackPhoto = ReadImageBytes(s_fallbackImagePath);
            var coverLogo = config.IncludeCoverPage ? ReadImageBytes(s_coverLogoPath) : null;

            var bookSections = sections
                .Select(section => (section.TypeName, section.Entries))
                .ToList();

            // One document from the shared renderer, so the book the operator reviews is the book the
            // printer receives (FR-002, FR-003, FR-014, FR-017).
            var document = Helper_Tool_DunnageBookPrintDocument.Create(
                bookSections,
                config,
                coverLogo,
                fallbackPhoto,
                ReadPartImage
            );

            _logger.LogInfo(
                $"Built dunnage book '{title}' with {bookSections.Count} section(s) and "
                    + $"{bookSections.Sum(section => section.Item2.Count)} part(s)."
            );

            return Task.FromResult(Model_Dao_Result_Factory.Success(document));
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error building dunnage book: {ex.Message}", ex);
            return Task.FromResult(
                Model_Dao_Result_Factory.Failure<Model_PrintDocument>(
                    $"Failed to build the dunnage book: {ex.Message}",
                    ex
                )
            );
        }
    }

    /// <summary>
    /// Reads a part's photo from the shared root, or <c>null</c> when it has none or it cannot be read. The
    /// shared root is the source of truth, not the local cache, which is only refreshed at startup.
    /// </summary>
    private static byte[]? ReadPartImage(string? relativePath)
    {
        var absolute = Module_Dunnage.Helpers.Helper_DunnageImagePaths.GetAbsolutePath(relativePath)
            ?? relativePath;

        return ReadImageBytes(absolute);
    }

    /// <summary>Reads an image file's bytes, or <c>null</c> when it is missing or unreadable.</summary>
    private static byte[]? ReadImageBytes(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return null;
        }

        try
        {
            return File.ReadAllBytes(path);
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    private async Task<Dictionary<int, List<Model_CustomFieldDefinition>>> LoadCustomFieldsByTypeAsync(
        IReadOnlyList<Model_DunnageType> types
    )
    {
        var fieldsByType = new Dictionary<int, List<Model_CustomFieldDefinition>>();

        foreach (var type in types)
        {
            var fieldsResult = await _dunnageService.GetCustomFieldsByTypeAsync(type.Id);
            fieldsByType[type.Id] =
                fieldsResult.IsSuccess && fieldsResult.Data is not null
                    ? fieldsResult.Data.OrderBy(field => field.DisplayOrder).ToList()
                    : [];
        }

        return fieldsByType;
    }

    private static List<Model_Tool_DunnageBook_TypeGroup> BuildGroups(
        IReadOnlyList<Model_DunnageType> types,
        IReadOnlyList<Model_DunnagePart> parts,
        IReadOnlyDictionary<int, List<Model_CustomFieldDefinition>> fieldsByType
    )
    {
        var groups = new List<Model_Tool_DunnageBook_TypeGroup>();
        var partsByType = parts
            .GroupBy(part => part.TypeId)
            .ToDictionary(group => group.Key, group => group.ToList());

        foreach (var type in types.OrderBy(t => t.TypeName, StringComparer.OrdinalIgnoreCase))
        {
            if (!partsByType.TryGetValue(type.Id, out var typeParts))
            {
                continue;
            }

            fieldsByType.TryGetValue(type.Id, out var fields);
            groups.Add(CreateGroup(type.Id, type.TypeName, typeParts, fields ?? []));
        }

        if (partsByType.TryGetValue(0, out var unassignedParts))
        {
            groups.Add(CreateGroup(0, "Unassigned", unassignedParts, []));
        }

        return groups;
    }

    private static Model_Tool_DunnageBook_TypeGroup CreateGroup(
        int typeId,
        string typeName,
        IReadOnlyList<Model_DunnagePart> parts,
        IReadOnlyList<Model_CustomFieldDefinition> fields
    )
    {
        var group = new Model_Tool_DunnageBook_TypeGroup { TypeId = typeId, TypeName = typeName };

        foreach (var part in parts.OrderBy(p => p.PartId, StringComparer.OrdinalIgnoreCase))
        {
            var entry = new Model_Tool_DunnageBook_Entry(part)
            {
                Group = group,
                CustomFieldValues = part
                    .BuildLabeledValues(fields)
                    .Select(pair => new Model_Tool_DunnageBook_FieldValue
                    {
                        Label = pair.Key,
                        Value = pair.Value,
                    })
                    .ToList(),
            };

            group.Entries.Add(entry);
        }

        return group;
    }
}
