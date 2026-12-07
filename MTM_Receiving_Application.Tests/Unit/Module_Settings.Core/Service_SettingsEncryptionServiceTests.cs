using System;
using System.IO;
using FluentAssertions;
using MTM_Receiving_Application.Module_Settings.Core.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Settings.Core;

/// <summary>
/// Covers the key ring behind sensitive settings. A value that cannot be decrypted must be reported
/// as unreadable — returning an empty string made a lost key look like a setting the operator had
/// cleared — and rotating a key must not make earlier values unreadable.
/// </summary>
public sealed class Service_SettingsEncryptionServiceTests : IDisposable
{
    private readonly string _keyDirectory = Path.Combine(
        Path.GetTempPath(),
        "TEST-settings-keys-" + Guid.NewGuid().ToString("N")
    );

    public void Dispose()
    {
        if (Directory.Exists(_keyDirectory))
        {
            Directory.Delete(_keyDirectory, recursive: true);
        }
    }

    [Fact]
    public void Encrypt_ShouldRoundTrip_WhenKeyRingIsNew()
    {
        var service = CreateService();

        var cipherText = service.Encrypt("secret-value");

        service.Decrypt(cipherText).Should().Be("secret-value");
    }

    [Fact]
    public void Encrypt_ShouldTagPayloadWithFirstVersion_WhenNoRotationHasHappened()
    {
        var service = CreateService();

        service.Encrypt("secret-value").Should().StartWith("v1:");
    }

    [Fact]
    public void Decrypt_ShouldReturnEmpty_WhenPayloadIsBlank()
    {
        var service = CreateService();

        service.Decrypt("   ").Should().BeEmpty();
    }

    [Fact]
    public void Decrypt_ShouldReturnNull_WhenPayloadIsNotBase64()
    {
        var service = CreateService();

        service.Decrypt("v1:not-base64").Should().BeNull();
    }

    [Fact]
    public void Decrypt_ShouldReturnNull_WhenCurrentKeyCannotBeUnprotected()
    {
        var service = CreateService();
        var cipherText = service.Encrypt("secret-value");

        File.WriteAllBytes(Path.Combine(_keyDirectory, "settings-key.bin"), [1, 2, 3]);

        // The key is regenerated on demand, so the value written under the lost key is unreadable.
        service.Decrypt(cipherText).Should().BeNull();
    }

    [Fact]
    public void Decrypt_ShouldReadEarlierValue_WhenKeyHasBeenRotated()
    {
        var service = CreateService();
        var beforeRotation = service.Encrypt("secret-value");

        service.RotateKey();

        service.Decrypt(beforeRotation).Should().Be("secret-value");
    }

    [Fact]
    public void Encrypt_ShouldTagPayloadWithNextVersion_WhenKeyHasBeenRotated()
    {
        var service = CreateService();
        service.Encrypt("secret-value");

        service.RotateKey();
        var afterRotation = service.Encrypt("other-value");

        afterRotation.Should().StartWith("v2:");
        service.Decrypt(afterRotation).Should().Be("other-value");
    }

    [Fact]
    public void Decrypt_ShouldReadValue_WhenPayloadCarriesNoVersionTag()
    {
        var service = CreateService();
        var tagged = service.Encrypt("secret-value");

        var untagged = tagged[(tagged.IndexOf(':') + 1)..];

        service.Decrypt(untagged).Should().Be("secret-value");
    }

    private Service_SettingsEncryptionService CreateService() => new(_keyDirectory);
}
