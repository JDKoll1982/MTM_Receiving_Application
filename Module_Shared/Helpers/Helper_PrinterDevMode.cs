using System;
using System.Drawing.Printing;
using System.Runtime.InteropServices;
using System.Text;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.Helpers;

/// <summary>
/// Applies one of a printer's Favorite Settings to a print job's <c>DEVMODE</c> without changing the
/// printer's stored defaults.
/// </summary>
public static class Helper_PrinterDevMode
{
    private const uint GmemMoveable = 0x0002;

    private const int ModelDevModePublicSize = 220;
    private const int KonicaPrivateMinimumLength = 1104;
    private const int KonicaPrivateChecksumOffset = 1200;
    private const int KonicaPrivateOrientationOffset = 1264;
    private const int KonicaPrivateSourceOffset = 1320;
    private const int KonicaPrivateMediaTypeOffset = 1322;
    private const int KonicaPrivateDuplexOffset = 4180;
    private const string KonicaUniversalSignature = "UPD_OWN";

    /// <summary>
    /// Applies one Favorite Setting to a document's printer settings without changing the printer's
    /// stored defaults.
    /// </summary>
    /// <param name="printerSettings">The settings a job will use.</param>
    /// <param name="favorite">The printer's Favorite Setting to apply.</param>
    /// <returns><c>true</c> when the favorite was applied (or is the printer's own default).</returns>
    public static bool TryApplyFavorite(
        PrinterSettings printerSettings,
        Model_PrinterFavoriteSetting favorite
    )
    {
        ArgumentNullException.ThrowIfNull(printerSettings);
        ArgumentNullException.ThrowIfNull(favorite);

        if (favorite.IsDefault)
        {
            return printerSettings.IsValid;
        }

        if (!printerSettings.IsValid)
        {
            return false;
        }

        var block = ReadDevMode(printerSettings);

        if (block is null || !PatchKonicaFavorite(block, favorite))
        {
            return false;
        }

        var handle = ToGlobalHandle(block);

        if (handle == IntPtr.Zero)
        {
            return false;
        }

        try
        {
            printerSettings.SetHdevmode(handle);
            return true;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return false;
        }
        finally
        {
            GlobalFree(handle);
        }
    }

    /// <summary>
    /// Reads the settings a printer's current job would use as a <c>DEVMODE</c> block.
    /// </summary>
    /// <param name="printerSettings">The settings to read from.</param>
    /// <returns>The block, or <c>null</c> when the printer is unusable or its settings cannot be read.</returns>
    public static byte[]? ReadDevMode(PrinterSettings printerSettings)
    {
        ArgumentNullException.ThrowIfNull(printerSettings);

        if (!printerSettings.IsValid)
        {
            return null;
        }

        var handle = printerSettings.GetHdevmode();

        if (handle == IntPtr.Zero)
        {
            return null;
        }

        try
        {
            var target = GlobalLock(handle);

            if (target == IntPtr.Zero)
            {
                return null;
            }

            try
            {
                var mode = Marshal.PtrToStructure<Model_DevModePublic>(target);
                var size = mode.Size + mode.DriverExtra;

                if (size <= 0 || size > 64 * 1024)
                {
                    return null;
                }

                var bytes = new byte[size];
                Marshal.Copy(target, bytes, 0, size);

                return bytes;
            }
            finally
            {
                GlobalUnlock(handle);
            }
        }
        finally
        {
            GlobalFree(handle);
        }
    }

    /// <summary>
    /// Writes the Favorite Setting's orientation, tray, media type and duplex into KONICA MINOLTA
    /// Universal PS's private DEVMODE tail and updates the driver's additive checksum.
    /// </summary>
    internal static bool PatchKonicaFavorite(
        byte[] block,
        Model_PrinterFavoriteSetting favorite
    )
    {
        ArgumentNullException.ThrowIfNull(block);
        ArgumentNullException.ThrowIfNull(favorite);

        var mode = FromBytes(block);

        if (
            mode.Size < ModelDevModePublicSize
            || mode.DriverExtra < KonicaPrivateMinimumLength
            || mode.Size + mode.DriverExtra > block.Length
            || !Encoding.Latin1
                .GetString(block)
                .Contains(KonicaUniversalSignature, StringComparison.Ordinal)
        )
        {
            return false;
        }

        var oldOrientation = BitConverter.ToUInt16(block, KonicaPrivateOrientationOffset);
        var oldSource = BitConverter.ToUInt16(block, KonicaPrivateSourceOffset);
        var oldMedia = BitConverter.ToUInt16(block, KonicaPrivateMediaTypeOffset);
        var oldDuplex = BitConverter.ToUInt16(block, KonicaPrivateDuplexOffset);
        var lowDelta = 0;
        var highDelta = 0;

        if (favorite.Orientation is > 0)
        {
            var orientation = unchecked((ushort)favorite.Orientation.Value);
            lowDelta += orientation - oldOrientation;
            BitConverter.GetBytes((short)orientation).CopyTo(block, 76);
            BitConverter.GetBytes(orientation).CopyTo(block, KonicaPrivateOrientationOffset);
        }

        if (favorite.PaperSource is > 0)
        {
            var source = unchecked((ushort)favorite.PaperSource.Value);
            lowDelta += source - oldSource;
            BitConverter.GetBytes((short)source).CopyTo(block, 88);
            BitConverter.GetBytes(source).CopyTo(block, KonicaPrivateSourceOffset);
        }

        if (favorite.MediaType is > 0 and <= ushort.MaxValue)
        {
            var media = (ushort)favorite.MediaType.Value;
            highDelta += media - oldMedia;
            BitConverter.GetBytes((uint)media).CopyTo(block, 196);
            BitConverter.GetBytes(media).CopyTo(block, KonicaPrivateMediaTypeOffset);
        }

        if (favorite.Duplex is > 0)
        {
            var duplex = unchecked((ushort)favorite.Duplex.Value);
            lowDelta += duplex - oldDuplex;
            BitConverter.GetBytes((short)duplex).CopyTo(block, 94);
            BitConverter.GetBytes(duplex).CopyTo(block, KonicaPrivateDuplexOffset);
        }

        if (lowDelta != 0 || highDelta != 0)
        {
            var checksum = BitConverter.ToUInt32(block, KonicaPrivateChecksumOffset);
            var low = ((checksum & 0xFFFF) + lowDelta) & 0xFFFF;
            var high = (((checksum >> 16) & 0xFFFF) + highDelta) & 0xFFFF;
            BitConverter
                .GetBytes(unchecked((uint)(((high & 0xFFFF) << 16) | (low & 0xFFFF))))
                .CopyTo(block, KonicaPrivateChecksumOffset);
        }

        return true;
    }

    private static Model_DevModePublic FromBytes(byte[] bytes)
    {
        var handle = GCHandle.Alloc(bytes, GCHandleType.Pinned);

        try
        {
            return Marshal.PtrToStructure<Model_DevModePublic>(handle.AddrOfPinnedObject());
        }
        finally
        {
            handle.Free();
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct Model_DevModePublic
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string DeviceName;

        public short SpecVersion;
        public short DriverVersion;
        public short Size;
        public short DriverExtra;
        public int Fields;
        public short Orientation;
        public short PaperSize;
        public short PaperLength;
        public short PaperWidth;
        public short Scale;
        public short Copies;
        public short DefaultSource;
        public short PrintQuality;
        public short Color;
        public short Duplex;
        public short YResolution;
        public short TTOption;
        public short Collate;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string FormName;

        public short LogPixels;
        public int BitsPerPel;
        public int PelsWidth;
        public int PelsHeight;
        public int DisplayFlags;
        public int DisplayFrequency;
        public int ICMMethod;
        public int ICMIntent;
        public int MediaType;
        public int DitherType;
        public int Reserved1;
        public int Reserved2;
        public int PanningWidth;
        public int PanningHeight;
    }

    private static IntPtr ToGlobalHandle(byte[] bytes)
    {
        var handle = GlobalAlloc(GmemMoveable, (UIntPtr)bytes.Length);

        if (handle == IntPtr.Zero)
        {
            return IntPtr.Zero;
        }

        var target = GlobalLock(handle);

        if (target == IntPtr.Zero)
        {
            GlobalFree(handle);
            return IntPtr.Zero;
        }

        try
        {
            Marshal.Copy(bytes, 0, target, bytes.Length);
        }
        finally
        {
            GlobalUnlock(handle);
        }

        return handle;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GlobalAlloc(uint flags, UIntPtr bytes);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GlobalFree(IntPtr handle);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GlobalLock(IntPtr handle);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalUnlock(IntPtr handle);
}