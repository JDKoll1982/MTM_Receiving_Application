using System;
using System.Collections.Generic;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;

namespace MTM_Receiving_Application.Module_LabelPrinting.Services;

/// <summary>
/// Resolves the free-hand blank label type to a layout and a saved print setup.
/// </summary>
public static class Helper_BlankLabelCatalog
{
    public const string DefaultTypeName = "Receiving";

    public const int MaximumLabels = Model_PrintSetup.MaximumCopies;

    public static IReadOnlyList<string> SuggestedTypeNames { get; } =
        (string[])["Receiving", "Mini Receiving", "Master Receiving", "Dunnage", "Mini Dunnage", "Volvo"];

    public static Model_BlankLabelTypeDefinition Resolve(string? blankLabelType)
    {
        var trimmed = blankLabelType?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            return Receiving();
        }

        return Normalize(trimmed) switch
        {
            "receiving" or "receivinglabel" or "normalreceiving" or "receivingnormal" => Receiving(),
            "minireceiving" or "receivingmini" or "receivingminilabel" => new(
                Enum_BlankLabelType.ReceivingMini,
                "Mini Receiving",
                LabelCatalog.ReceivingMiniKey,
                IsCustom: false
            ),
            "master" or "masterreceiving" or "receivingmaster" or "masterlabel" => new(
                Enum_BlankLabelType.Master,
                "Master Receiving",
                LabelCatalog.MasterKey,
                IsCustom: false
            ),
            "dunnage" or "dunnagelabel" => new(
                Enum_BlankLabelType.Dunnage,
                "Dunnage",
                LabelCatalog.DunnageKey,
                IsCustom: false
            ),
            "minidunnage" or "dunnagemini" or "dunnageminilabel" => new(
                Enum_BlankLabelType.DunnageMini,
                "Mini Dunnage",
                LabelCatalog.DunnageMiniKey,
                IsCustom: false
            ),
            "volvo" or "volvolabel" => new(
                Enum_BlankLabelType.Volvo,
                "Volvo",
                LabelCatalog.VolvoKey,
                IsCustom: false
            ),
            _ => new(
                Enum_BlankLabelType.Receiving,
                trimmed,
                LabelCatalog.ReceivingKey,
                IsCustom: true
            ),
        };
    }

    public static int ClampLabelCount(int labelCount) =>
        Math.Clamp(labelCount, 1, MaximumLabels);

    private static Model_BlankLabelTypeDefinition Receiving() =>
        new(Enum_BlankLabelType.Receiving, DefaultTypeName, LabelCatalog.ReceivingKey, IsCustom: false);

    private static string Normalize(string value)
    {
        var buffer = new System.Text.StringBuilder(value.Length);
        foreach (var character in value)
        {
            if (!char.IsWhiteSpace(character) && character is not '-' and not '_')
            {
                buffer.Append(char.ToLowerInvariant(character));
            }
        }

        return buffer.ToString();
    }
}
