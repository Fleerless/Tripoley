using System.Buffers.Text;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace Tripoley.Api.Billing;

public sealed class AppleReceiptValidator : IAppleReceiptValidator
{
    private readonly string bundleId;
    private readonly X509Certificate2Collection trustedRoots;

    public AppleReceiptValidator(IOptions<IapOptions> options)
        : this(options.Value.Apple, LoadRoots(options.Value.Apple.RootCertificatePem))
    {
    }

    internal AppleReceiptValidator(AppleIapOptions apple, X509Certificate2Collection trustedRoots)
    {
        bundleId = apple.BundleId;
        this.trustedRoots = trustedRoots;
    }

    public bool IsConfigured => !string.IsNullOrEmpty(bundleId) && trustedRoots.Count > 0;

    public ValidatedPurchase? Validate(string signedTransaction)
    {
        if (!IsConfigured) return null;

        string[] parts = signedTransaction.Split('.');
        if (parts.Length != 3) return null;

        try
        {
            string[]? chain = ReadCertificateChain(parts[0]);
            if (chain is null || chain.Length == 0) return null;

            using var leaf = X509CertificateLoader.LoadCertificate(Convert.FromBase64String(chain[0]));
            var intermediates = new X509Certificate2Collection();
            for (int i = 1; i < chain.Length; i++)
                intermediates.Add(X509CertificateLoader.LoadCertificate(Convert.FromBase64String(chain[i])));

            try
            {
                if (!ChainsToTrustedRoot(leaf, intermediates)) return null;
                if (!SignatureIsValid(leaf, parts[0], parts[1], parts[2])) return null;

                return ReadPayload(parts[1]);
            }
            finally
            {
                foreach (X509Certificate2 intermediate in intermediates) intermediate.Dispose();
            }
        }
        catch (Exception exception) when (exception is FormatException or CryptographicException or JsonException)
        {
            return null;
        }
    }

    private static string[]? ReadCertificateChain(string encodedHeader)
    {
        using var header = JsonDocument.Parse(Base64Url.DecodeFromChars(encodedHeader));
        if (!header.RootElement.TryGetProperty("x5c", out JsonElement x5c) || x5c.ValueKind != JsonValueKind.Array)
            return null;
        return x5c.EnumerateArray().Select(element => element.GetString() ?? "").ToArray();
    }

    private bool ChainsToTrustedRoot(X509Certificate2 leaf, X509Certificate2Collection intermediates)
    {
        using var chain = new X509Chain();
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        chain.ChainPolicy.CustomTrustStore.AddRange(trustedRoots);
        chain.ChainPolicy.ExtraStore.AddRange(intermediates);
        return chain.Build(leaf);
    }

    private static bool SignatureIsValid(X509Certificate2 leaf, string encodedHeader, string encodedPayload, string encodedSignature)
    {
        using ECDsa? publicKey = leaf.GetECDsaPublicKey();
        if (publicKey is null) return false;

        byte[] signingInput = Encoding.ASCII.GetBytes($"{encodedHeader}.{encodedPayload}");
        byte[] signature = Base64Url.DecodeFromChars(encodedSignature);
        return publicKey.VerifyData(signingInput, signature, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
    }

    private ValidatedPurchase? ReadPayload(string encodedPayload)
    {
        using var payload = JsonDocument.Parse(Base64Url.DecodeFromChars(encodedPayload));
        JsonElement root = payload.RootElement;

        if (!root.TryGetProperty("bundleId", out JsonElement bundle) || bundle.GetString() != bundleId)
            return null;
        if (!root.TryGetProperty("transactionId", out JsonElement transaction) || transaction.GetString() is not { } transactionId)
            return null;
        if (!root.TryGetProperty("productId", out JsonElement product) || product.GetString() is not { } productId)
            return null;

        return new ValidatedPurchase(transactionId, productId);
    }

    private static X509Certificate2Collection LoadRoots(string pem)
    {
        var roots = new X509Certificate2Collection();
        if (!string.IsNullOrWhiteSpace(pem))
            roots.ImportFromPem(pem);
        return roots;
    }
}
