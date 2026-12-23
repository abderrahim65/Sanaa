using System.Security.Cryptography;

namespace SANAA.Api.Application.Services;

public sealed class CatalogueVersionProvider
{
    public string Version { get; }

    public CatalogueVersionProvider()
    {
        var cataloguePath = Path.Combine(AppContext.BaseDirectory, "data", "catalogue.json");
        if (!File.Exists(cataloguePath))
        {
            throw new FileNotFoundException(
                $"The shared catalogue was not found at '{cataloguePath}'.",
                cataloguePath);
        }

        var fingerprint = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(cataloguePath)))
            .ToLowerInvariant();
        Version = $"catalogue-{fingerprint[..12]}";
    }
}
