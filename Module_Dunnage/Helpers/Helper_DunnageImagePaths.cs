using System;
using System.IO;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;

namespace MTM_Receiving_Application.Module_Dunnage.Helpers;

/// <summary>
/// Centralizes resolution of Dunnage image files stored under the configured Dunnage image root.
/// </summary>
public static class Helper_DunnageImagePaths
{
    private static readonly string s_defaultSharedRootFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MTM_Receiving_Application",
        "DunnageImages"
    );
    private static readonly string s_defaultLocalCacheRootFolder = Path.Combine(
        AppContext.BaseDirectory,
        "Assets",
        "DunnageImages"
    );

    private static string s_sharedRootFolder = s_defaultSharedRootFolder;
    private static string s_localCacheRootFolder = s_defaultLocalCacheRootFolder;

    public static string RootFolder => s_sharedRootFolder;

    public static string SharedRootFolder => s_sharedRootFolder;

    public static string LocalCacheRootFolder => s_localCacheRootFolder;

    public static void SetRootFolder(string? configuredRootFolder)
    {
        s_sharedRootFolder = string.IsNullOrWhiteSpace(configuredRootFolder)
            ? s_defaultSharedRootFolder
            : configuredRootFolder.Trim();
    }

    public static void SetLocalCacheRootFolder(string? localCacheRootFolder)
    {
        s_localCacheRootFolder = string.IsNullOrWhiteSpace(localCacheRootFolder)
            ? s_defaultLocalCacheRootFolder
            : localCacheRootFolder.Trim();
    }

    public static void EnsureLocalCacheFolder()
    {
        Directory.CreateDirectory(s_localCacheRootFolder);
    }

    public static string? GetAbsolutePath(string? relativeImagePath)
    {
        if (string.IsNullOrWhiteSpace(relativeImagePath))
        {
            return null;
        }

        var normalizedPath = relativeImagePath.Replace('/', Path.DirectorySeparatorChar);

        if (Path.IsPathRooted(normalizedPath))
        {
            return normalizedPath;
        }

        return Path.Combine(SharedRootFolder, normalizedPath);
    }

    public static string? GetCachedAbsolutePath(string? relativeImagePath)
    {
        if (string.IsNullOrWhiteSpace(relativeImagePath))
        {
            return null;
        }

        var normalizedPath = relativeImagePath.Replace('/', Path.DirectorySeparatorChar);
        if (Path.IsPathRooted(normalizedPath))
        {
            return normalizedPath;
        }

        return Path.Combine(LocalCacheRootFolder, normalizedPath);
    }

    public static string? GetDisplayAbsolutePath(string? relativeImagePath)
    {
        if (string.IsNullOrWhiteSpace(relativeImagePath))
        {
            return null;
        }

        var cachedPath = GetCachedAbsolutePath(relativeImagePath);
        if (string.IsNullOrWhiteSpace(cachedPath) is false && File.Exists(cachedPath))
        {
            return cachedPath;
        }

        return GetAbsolutePath(relativeImagePath);
    }

    public static ImageSource? CreateImageSource(string? relativeImagePath, int? decodePixelWidth = null)
    {
        var absolutePath = GetDisplayAbsolutePath(relativeImagePath);
        if (string.IsNullOrWhiteSpace(absolutePath) || File.Exists(absolutePath) is false)
        {
            return null;
        }

        var image = new BitmapImage();
        if (decodePixelWidth.HasValue && decodePixelWidth.Value > 0)
        {
            // Decode straight to thumbnail size so large photos never sit in memory at full resolution.
            image.DecodePixelWidth = decodePixelWidth.Value;
        }

        image.UriSource = new Uri(absolutePath);
        return image;
    }
}
