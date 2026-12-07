namespace MTM_Receiving_Application.Module_Settings.Core.Interfaces;

/// <summary>
/// Encrypts and decrypts sensitive settings values.
/// </summary>
public interface ISettingsEncryptionService
{
    /// <summary>Encrypts a value and tags it with the key version that produced it.</summary>
    string Encrypt(string plainText);

    /// <summary>
    /// Decrypts a value. Returns null when no key in the key ring can read the payload, so the caller
    /// can reset the setting instead of mistaking an unreadable value for an empty one.
    /// </summary>
    string? Decrypt(string cipherText);

    /// <summary>
    /// Starts a new key. The outgoing key is archived, so values written before the rotation stay readable.
    /// </summary>
    void RotateKey();
}
