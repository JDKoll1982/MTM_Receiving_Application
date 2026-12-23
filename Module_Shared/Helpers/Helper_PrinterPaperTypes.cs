using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.Helpers;

/// <summary>
/// Reads the paper types a printer driver advertises through <c>DeviceCapabilities</c>.
/// </summary>
/// <remarks>
/// The names and the driver's <c>dmMediaType</c> values come from two parallel capability queries;
/// they are paired by index because the driver lists them in the same order. A driver that does not
/// support media types returns no choices rather than failing the printing settings page.
/// </remarks>
public static class Helper_PrinterPaperTypes
{
    private const ushort DcMediaTypeNames = 34;
    private const ushort DcMediaTypes = 35;
    private const int MediaTypeNameCharacters = 64;

    /// <summary>
    /// Reads the paper types a printer reports, or an empty list when it reports none or cannot be asked.
    /// </summary>
    /// <param name="printerName">The installed printer whose driver is asked.</param>
    /// <returns>The offered paper types, in the driver's order.</returns>
    public static IReadOnlyList<Model_PrinterPaperType> Read(string printerName)
    {
        if (string.IsNullOrWhiteSpace(printerName))
        {
            return [];
        }

        var device = printerName.Trim();

        try
        {
            var nameCount = DeviceCapabilities(
                device,
                null,
                DcMediaTypeNames,
                IntPtr.Zero,
                IntPtr.Zero
            );
            var valueCount = DeviceCapabilities(
                device,
                null,
                DcMediaTypes,
                IntPtr.Zero,
                IntPtr.Zero
            );

            if (nameCount <= 0 || valueCount <= 0)
            {
                return [];
            }

            var nameBuffer = Marshal.AllocHGlobal(nameCount * MediaTypeNameCharacters * sizeof(char));
            var valueBuffer = Marshal.AllocHGlobal(valueCount * sizeof(uint));

            try
            {
                var namesRead = DeviceCapabilities(
                    device,
                    null,
                    DcMediaTypeNames,
                    nameBuffer,
                    IntPtr.Zero
                );
                var valuesRead = DeviceCapabilities(
                    device,
                    null,
                    DcMediaTypes,
                    valueBuffer,
                    IntPtr.Zero
                );
                var count = Math.Min(Math.Min(namesRead, valuesRead), Math.Min(nameCount, valueCount));

                if (count <= 0)
                {
                    return [];
                }

                var offered = new List<Model_PrinterPaperType>(count);

                for (var index = 0; index < count; index++)
                {
                    var name = Marshal
                        .PtrToStringUni(
                            IntPtr.Add(
                                nameBuffer,
                                index * MediaTypeNameCharacters * sizeof(char)
                            ),
                            MediaTypeNameCharacters
                        )
                        ?.TrimEnd('\0')
                        .Trim();
                    var rawKind = unchecked((uint)Marshal.ReadInt32(valueBuffer, index * sizeof(uint)));

                    if (string.IsNullOrWhiteSpace(name) || rawKind == 0)
                    {
                        continue;
                    }

                    offered.Add(new Model_PrinterPaperType(name, rawKind));
                }

                return offered;
            }
            finally
            {
                Marshal.FreeHGlobal(nameBuffer);
                Marshal.FreeHGlobal(valueBuffer);
            }
        }
        catch (Exception ex)
            when (ex is Win32Exception or EntryPointNotFoundException or DllNotFoundException)
        {
            return [];
        }
    }

    [DllImport(
        "winspool.drv",
        EntryPoint = "DeviceCapabilitiesW",
        SetLastError = true,
        CharSet = CharSet.Unicode
    )]
    private static extern int DeviceCapabilities(
        string device,
        string? port,
        ushort capability,
        IntPtr output,
        IntPtr devMode
    );
}
