using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.Helpers;

/// <summary>
/// Reads and writes the machine-local <c>print-setups.local.json</c> mirror that sits under the
/// application's local data folder. The mirror holds one copy of each saved print setup, keyed by
/// operator and print type, so a repair made while the settings core is unreachable is kept and
/// written back when the core returns. It is a cache, never a second source of truth.
/// </summary>
public static class Helper_SharedPrintSetupMirror
{
    private static readonly JsonSerializerOptions s_writeOptions = new() { WriteIndented = true };

    private static readonly string s_defaultDirectoryPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MTM_Receiving_Application",
        "Printing"
    );

    private static string s_directoryPath = s_defaultDirectoryPath;

    /// <summary>Gets the folder the mirror file lives in.</summary>
    public static string DirectoryPath => s_directoryPath;

    /// <summary>Gets the absolute path of the mirror file.</summary>
    public static string FilePath => Path.Combine(s_directoryPath, "print-setups.local.json");

    /// <summary>
    /// Points the mirror at a different folder, so a test can keep its entries in a scratch directory.
    /// A blank value returns the mirror to its default folder.
    /// </summary>
    /// <param name="directoryPath">The folder to read and write the mirror file from.</param>
    public static void SetDirectoryPath(string? directoryPath)
    {
        s_directoryPath = string.IsNullOrWhiteSpace(directoryPath)
            ? s_defaultDirectoryPath
            : directoryPath.Trim();
    }

    /// <summary>
    /// Reads the setup the mirror holds for one operator and print type.
    /// </summary>
    /// <param name="operatorId">The signed-in operator's employee number.</param>
    /// <param name="printTypeKey">The print type's stable key.</param>
    /// <returns>The setup, or <c>null</c> when the file, the entry or its value is missing or unreadable.</returns>
    public static async Task<Model_PrintSetup?> ReadAsync(int operatorId, string printTypeKey)
    {
        if (operatorId <= 0 || string.IsNullOrWhiteSpace(printTypeKey))
        {
            return null;
        }

        try
        {
            var entries = await ReadEntriesAsync();

            if (
                !entries.TryGetValue(EntryKey(operatorId, printTypeKey), out var json)
                || string.IsNullOrWhiteSpace(json)
            )
            {
                return null;
            }

            var setup = Model_PrintSetup.FromJson(json);

            // Every save stamps the setup, so a value with neither a stamp nor a printer is a
            // half-written or corrupt row and is treated as no entry.
            return setup.SavedAt.HasValue || setup.HasStoredSetup ? setup : null;
        }
        catch
        {
            // A missing, unreadable or corrupt mirror is treated as no entry; the settings core stays
            // the truth and printing proceeds on defaults.
            return null;
        }
    }

    /// <summary>
    /// Writes one operator and print type's setup into the mirror. A failure is silently dropped: the
    /// mirror is a cache, and the settings core remains the source of truth.
    /// </summary>
    /// <param name="operatorId">The signed-in operator's employee number.</param>
    /// <param name="printTypeKey">The print type's stable key.</param>
    /// <param name="setup">The setup to cache.</param>
    public static async Task WriteAsync(int operatorId, string printTypeKey, Model_PrintSetup setup)
    {
        if (operatorId <= 0 || string.IsNullOrWhiteSpace(printTypeKey) || setup is null)
        {
            return;
        }

        try
        {
            var directory = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var entries = await ReadEntriesAsync();
            entries[EntryKey(operatorId, printTypeKey)] = setup.ToJson();

            await File.WriteAllTextAsync(FilePath, JsonSerializer.Serialize(entries, s_writeOptions));
        }
        catch
        {
            // The mirror is a cache; a write that fails is simply not cached.
        }
    }

    private static string EntryKey(int operatorId, string printTypeKey) =>
        $"{operatorId}|{printTypeKey}";

    private static async Task<Dictionary<string, string>> ReadEntriesAsync()
    {
        try
        {
            if (!File.Exists(FilePath))
            {
                return new Dictionary<string, string>();
            }

            var text = await File.ReadAllTextAsync(FilePath);

            return JsonSerializer.Deserialize<Dictionary<string, string>>(text)
                ?? new Dictionary<string, string>();
        }
        catch
        {
            // Never fail a caller because of a malformed or unreadable local file.
            return new Dictionary<string, string>();
        }
    }
}
