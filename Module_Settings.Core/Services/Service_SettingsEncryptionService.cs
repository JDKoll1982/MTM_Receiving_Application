using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;

namespace MTM_Receiving_Application.Module_Settings.Core.Services;

/// <summary>
/// Encrypts sensitive settings values with AES-256 and a DPAPI-protected key ring.
/// Each payload names the key version that produced it, so a rotated key keeps the values written
/// before the rotation readable instead of turning every sensitive setting blank.
/// </summary>
public class Service_SettingsEncryptionService : ISettingsEncryptionService
{
    private const int KeySize = 32; // 256-bit
    private const string CurrentKeyFileName = "settings-key.bin";
    private const string ArchivedKeyFilePrefix = "settings-key.v";
    private const string KeyFileExtension = ".bin";
    private const char VersionSeparator = ':';
    private const char VersionPrefix = 'v';

    private static readonly string s_defaultKeyDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MTM_Receiving_Application",
        "Settings"
    );

    private readonly string _keyDirectory;

    public Service_SettingsEncryptionService()
        : this(s_defaultKeyDirectory) { }

    /// <summary>Lets a test point the key ring at a scratch folder.</summary>
    public Service_SettingsEncryptionService(string keyDirectory) => _keyDirectory = keyDirectory;

    public string Encrypt(string plainText)
    {
        var version = ReadCurrentKeyVersion();
        var key = TryUnprotect(CurrentKeyPath);

        if (key is null)
        {
            // A current key file that exists but will not unprotect came from another Windows account or a
            // lost DPAPI blob. Move it aside before writing a new one: it is the only copy of the key that
            // wrote the values already stored, and a restored profile could still read those with it.
            if (File.Exists(CurrentKeyPath))
            {
                MoveAsideUnreadableKey(CurrentKeyPath);
            }

            key = PersistKey(CurrentKeyPath);
        }

        using var aes = Aes.Create();
        aes.Key = key;
        aes.GenerateIV();

        using var encryptor = aes.CreateEncryptor();
        var plainBytes = Encoding.UTF8.GetBytes(plainText ?? string.Empty);
        var cipherBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);

        var payload = new byte[aes.IV.Length + cipherBytes.Length];
        Buffer.BlockCopy(aes.IV, 0, payload, 0, aes.IV.Length);
        Buffer.BlockCopy(cipherBytes, 0, payload, aes.IV.Length, cipherBytes.Length);

        return string.Concat(
            VersionPrefix,
            version.ToString(CultureInfo.InvariantCulture),
            VersionSeparator,
            Convert.ToBase64String(payload)
        );
    }

    public string? Decrypt(string cipherText)
    {
        if (string.IsNullOrWhiteSpace(cipherText))
        {
            return string.Empty;
        }

        var (version, body) = SplitEnvelope(cipherText);
        if (version is null)
        {
            return DecryptWithAnyKnownKey(body);
        }

        var key = ReadKeyForVersion(version.Value);
        return key is null
            ? Fail($"key version {version.Value} is not in the key ring", version)
            : DecryptPayload(key, body, version);
    }

    public void RotateKey()
    {
        var outgoingVersion = ReadCurrentKeyVersion();
        var currentPath = CurrentKeyPath;

        if (File.Exists(currentPath))
        {
            Directory.CreateDirectory(_keyDirectory);
            File.Copy(currentPath, ArchivedKeyPath(outgoingVersion), overwrite: true);
        }

        PersistKey(currentPath);
    }

    /// <summary>Payloads written before keys were versioned carry no tag, so every known key is tried.</summary>
    private string? DecryptWithAnyKnownKey(string body)
    {
        for (var version = ReadCurrentKeyVersion(); version >= 1; version--)
        {
            var key = ReadKeyForVersion(version);
            if (key is null)
            {
                continue;
            }

            var plainText = DecryptPayload(key, body, version);
            if (plainText is not null)
            {
                return plainText;
            }
        }

        return null;
    }

    private string? DecryptPayload(byte[] key, string body, int? version)
    {
        try
        {
            var payload = Convert.FromBase64String(body);

            using var aes = Aes.Create();
            aes.Key = key;

            var ivLength = aes.BlockSize / 8;
            if (payload.Length <= ivLength)
            {
                return Fail("payload is shorter than the IV", version);
            }

            var iv = new byte[ivLength];
            var cipherBytes = new byte[payload.Length - ivLength];

            Buffer.BlockCopy(payload, 0, iv, 0, ivLength);
            Buffer.BlockCopy(payload, ivLength, cipherBytes, 0, cipherBytes.Length);

            aes.IV = iv;
            using var decryptor = aes.CreateDecryptor();
            var plainBytes = decryptor.TransformFinalBlock(cipherBytes, 0, cipherBytes.Length);

            return Encoding.UTF8.GetString(plainBytes);
        }
        catch (FormatException ex)
        {
            return Fail($"invalid base64 payload. {ex.Message}", version);
        }
        catch (CryptographicException ex)
        {
            return Fail($"crypto error. {ex.Message}", version);
        }
        catch (ArgumentException ex)
        {
            return Fail($"invalid payload. {ex.Message}", version);
        }
    }

    private static string? Fail(string reason, int? version)
    {
        System.Diagnostics.Trace.TraceError(
            "Settings decrypt failed (key version "
                + (version?.ToString(CultureInfo.InvariantCulture) ?? "unversioned")
                + $"): {reason}"
        );
        return null;
    }

    private static (int? Version, string Body) SplitEnvelope(string cipherText)
    {
        var separator = cipherText.IndexOf(VersionSeparator);
        if (separator < 2 || cipherText[0] != VersionPrefix)
        {
            return (null, cipherText);
        }

        return int.TryParse(
            cipherText.AsSpan(1, separator - 1),
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out var version
        )
            ? (version, cipherText[(separator + 1)..])
            : (null, cipherText);
    }

    /// <summary>The current key is one past the newest archived key, so a rotation needs no pointer file.</summary>
    private int ReadCurrentKeyVersion()
    {
        var highestArchived = ReadArchivedVersions().DefaultIfEmpty(0).Max();
        return highestArchived + 1;
    }

    private IReadOnlyList<int> ReadArchivedVersions() =>
        Directory.Exists(_keyDirectory)
            ? Directory
                .EnumerateFiles(_keyDirectory, ArchivedKeyFilePrefix + "*" + KeyFileExtension)
                .Select(path => ParseArchivedVersion(Path.GetFileNameWithoutExtension(path)))
                .Where(version => version is not null)
                .Select(version => version!.Value)
                .ToList()
            : Array.Empty<int>();

    private static int? ParseArchivedVersion(string fileNameWithoutExtension)
    {
        if (!fileNameWithoutExtension.StartsWith(ArchivedKeyFilePrefix, StringComparison.Ordinal))
        {
            return null;
        }

        return int.TryParse(
            fileNameWithoutExtension.AsSpan(ArchivedKeyFilePrefix.Length),
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out var version
        )
            ? version
            : null;
    }

    /// <summary>
    /// Returns null when that version has no key file, or when its file cannot be unprotected. Only
    /// <see cref="Encrypt"/> ever creates a key: a read that minted one would silently replace the key that
    /// wrote every stored value, which is what made a lost key ring look like unreadable settings.
    /// </summary>
    private byte[]? ReadKeyForVersion(int version)
    {
        var isCurrent = version == ReadCurrentKeyVersion();

        return TryUnprotect(isCurrent ? CurrentKeyPath : ArchivedKeyPath(version));
    }

    /// <summary>
    /// Keeps a key file that will not unprotect instead of overwriting it. The name deliberately does not
    /// match the <c>settings-key.v*</c> archive pattern, so it is never counted as a key version.
    /// </summary>
    private void MoveAsideUnreadableKey(string path)
    {
        try
        {
            var target = Path.Combine(
                _keyDirectory,
                Path.GetFileNameWithoutExtension(path)
                    + ".unreadable."
                    + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff", CultureInfo.InvariantCulture)
                    + KeyFileExtension
            );

            File.Move(path, target, overwrite: true);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private static byte[]? TryUnprotect(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            var protectedKey = File.ReadAllBytes(path);
            return ProtectedData.Unprotect(protectedKey, null, DataProtectionScope.CurrentUser);
        }
        catch (CryptographicException ex)
        {
            System.Diagnostics.Trace.TraceError(
                $"Settings key unprotect failed for '{Path.GetFileName(path)}'. {ex.Message}"
            );
            return null;
        }
        catch (IOException ex)
        {
            System.Diagnostics.Trace.TraceError(
                $"Settings key read failed for '{Path.GetFileName(path)}'. {ex.Message}"
            );
            return null;
        }
    }

    private byte[] PersistKey(string path)
    {
        Directory.CreateDirectory(_keyDirectory);

        var key = RandomNumberGenerator.GetBytes(KeySize);
        File.WriteAllBytes(path, ProtectedData.Protect(key, null, DataProtectionScope.CurrentUser));
        return key;
    }

    private string CurrentKeyPath => Path.Combine(_keyDirectory, CurrentKeyFileName);

    private string ArchivedKeyPath(int version) =>
        Path.Combine(
            _keyDirectory,
            ArchivedKeyFilePrefix + version.ToString(CultureInfo.InvariantCulture) + KeyFileExtension
        );
}
