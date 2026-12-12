using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.Repositories;

namespace BeamTextileERP.Web.Services;

/// <summary>
/// Provides a deterministic Data Protection key ring for stateless container deployments
/// where no external key store (e.g. PostgreSQL) is configured yet, preventing auth cookies
/// from invalidating across container restarts or horizontal instances.
/// </summary>
public sealed class DeterministicKeyRepository : IXmlRepository
{
    private readonly XElement _keyElement;

    public DeterministicKeyRepository(string secretSeed)
    {
        var keyBytes = SHA512.HashData(Encoding.UTF8.GetBytes(secretSeed));
        var guidBytes = SHA256.HashData(Encoding.UTF8.GetBytes(secretSeed + ":id"))[..16];
        var keyId = new Guid(guidBytes);
        var masterKeyBase64 = Convert.ToBase64String(keyBytes);

        _keyElement = new XElement("key",
            new XAttribute("id", keyId.ToString("D")),
            new XAttribute("version", "1"),
            new XElement("creationDate", "2026-01-01T00:00:00Z"),
            new XElement("activationDate", "2026-01-01T00:00:00Z"),
            new XElement("expirationDate", "2036-01-01T00:00:00Z"),
            new XElement("descriptor",
                new XAttribute(
                    "deserializerType",
                    "Microsoft.AspNetCore.DataProtection.AuthenticatedEncryption.ConfigurationModel.AuthenticatedEncryptorDescriptorDeserializer, Microsoft.AspNetCore.DataProtection, Version=8.0.0.0, Culture=neutral, PublicKeyToken=adb9793829ddae60"),
                new XElement("descriptor",
                    new XElement("encryption", new XAttribute("algorithm", "AES_256_CBC")),
                    new XElement("validation", new XAttribute("algorithm", "HMACSHA256")),
                    new XElement("masterKey",
                        new XElement("value", masterKeyBase64)))));
    }

    public IReadOnlyCollection<XElement> GetAllElements() => [_keyElement];

    public void StoreElement(XElement element, string friendlyName)
    {
        // Deterministic single-key repository for stateless fallback mode.
    }
}
