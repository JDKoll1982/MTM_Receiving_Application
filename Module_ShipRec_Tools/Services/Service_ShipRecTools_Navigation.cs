using System;
using System.Collections.Generic;
using System.Linq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_ShipRec_Tools.Contracts;
using MTM_Receiving_Application.Module_ShipRec_Tools.Enums;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;

namespace MTM_Receiving_Application.Module_ShipRec_Tools.Services;

/// <summary>
/// Manages the tool registry and routing for the ShipRec Tools module.
/// Built-in tools are registered in RegisterBuiltInTools().
/// Add new tools by calling RegisterTool() or adding to RegisterBuiltInTools().
/// </summary>
public class Service_ShipRecTools_Navigation : IService_ShipRecTools_Navigation
{
    private readonly IService_LoggingUtility _logger;
    private readonly object _requestedToolLock = new();
    private string? _requestedToolKey;
    private readonly Dictionary<string, Model_ToolDefinition> _toolRegistry = new(
        StringComparer.OrdinalIgnoreCase
    );

    public Service_ShipRecTools_Navigation(IService_LoggingUtility logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
        RegisterBuiltInTools();
    }

    /// <inheritdoc />
    public IReadOnlyList<Model_ToolDefinition> GetToolsByCategory(Enum_ToolCategory category)
    {
        return _toolRegistry
            .Values.Where(t => t.Category == category && t.IsAvailable)
            .OrderBy(t => t.Title)
            .ToList();
    }

    /// <inheritdoc />
    public IReadOnlyList<Model_ToolDefinition> GetAllTools()
    {
        return _toolRegistry
            .Values.Where(t => t.IsAvailable)
            .OrderBy(t => t.Category)
            .ThenBy(t => t.Title)
            .ToList();
    }

    /// <inheritdoc />
    public Model_ToolDefinition? GetToolByKey(string toolKey)
    {
        return _toolRegistry.TryGetValue(toolKey, out var tool) ? tool : null;
    }

    /// <inheritdoc />
    public void RegisterTool(Model_ToolDefinition tool)
    {
        ArgumentNullException.ThrowIfNull(tool);

        if (string.IsNullOrWhiteSpace(tool.ToolKey))
        {
            throw new ArgumentException("Tool key cannot be empty.", nameof(tool));
        }

        _toolRegistry[tool.ToolKey] = tool;
        _logger.LogInfo($"Registered ShipRec tool: {tool.ToolKey} ({tool.Title})");
    }

    /// <inheritdoc />
    public void RequestTool(string toolKey)
    {
        lock (_requestedToolLock)
        {
            _requestedToolKey = string.IsNullOrWhiteSpace(toolKey) ? null : toolKey.Trim();
        }
    }

    /// <inheritdoc />
    public string? ConsumeRequestedTool()
    {
        lock (_requestedToolLock)
        {
            var toolKey = _requestedToolKey;
            _requestedToolKey = null;
            return toolKey;
        }
    }

    private void RegisterBuiltInTools()
    {
        RegisterTool(
            new Model_ToolDefinition
            {
                ToolKey = "OutsideServiceHistory",
                Title = "Outside Service History",
                Description = "Search outside service history by part or vendor.",
                IconGlyph = "\uE7C1",
                Category = Enum_ToolCategory.Lookup,
                IsAvailable = true,
            }
        );

        RegisterTool(
            new Model_ToolDefinition
            {
                ToolKey = "MaterialAvailabilityBoard",
                Title = "Stock & Supply",
                Description =
                    "Search by location or part number to review stock position and incoming material.",
                IconGlyph = "\uE81C",
                Category = Enum_ToolCategory.Analysis,
                IsAvailable = true,
            }
        );

        RegisterTool(
            new Model_ToolDefinition
            {
                ToolKey = "POLineSpecSearch",
                Title = "PO Line Spec Search",
                Description =
                    "Search PO line binary specs and related line fields using weighted fuzzy ranking.",
                IconGlyph = "\uE721",
                Category = Enum_ToolCategory.Analysis,
                IsAvailable = true,
            }
        );

        RegisterTool(
            new Model_ToolDefinition
            {
                ToolKey = "DunnageBook",
                Title = "Non-Inventoried Book",
                Description =
                    "Select non-inventoried parts and generate a printable 8.5 x 11 book with a cover page and table of contents.",
                IconGlyph = "\uE736",
                Category = Enum_ToolCategory.Utilities,
                IsAvailable = true,
            }
        );

        RegisterTool(
            new Model_ToolDefinition
            {
                ToolKey = "WeldedCoils",
                Title = "Welded Coils",
                Description =
                    "Maintain the list of coils that need the inner diameter welded before they go on the press cradle.",
                IconGlyph = "\uE7BA",
                Category = Enum_ToolCategory.Utilities,
                IsAvailable = true,
            }
        );

        RegisterTool(
            new Model_ToolDefinition
            {
                ToolKey = "ReceivingAnalytics",
                Title = "Receiving Analytics",
                Description =
                    "Chart receiving history (past received) vs incoming items by date and category.",
                IconGlyph = "\uE9D9",
                Category = Enum_ToolCategory.Analysis,
                IsAvailable = true,
            }
        );

        RegisterTool(
            new Model_ToolDefinition
            {
                ToolKey = "DeliverySchedule",
                Title = "Delivery Schedule",
                Description =
                    "Review the receiving schedule by PO line with date, scope, and state filters.",
                IconGlyph = "\uE9D2",
                Category = Enum_ToolCategory.Analysis,
                IsAvailable = true,
            }
        );

        RegisterTool(
            new Model_ToolDefinition
            {
                ToolKey = "HeatLotManagement",
                Title = "Heat / Lot Management",
                Description =
                    "Look up a lot's shape and color marking, correct it, and choose which parts are marked.",
                IconGlyph = "\uE790",
                Category = Enum_ToolCategory.Utilities,
                IsAvailable = true,
            }
        );
    }
}
