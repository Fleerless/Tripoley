using System.Buffers.Text;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using Tripoley.Api.Billing;

namespace Tripoley.Api.Tests.Billing;

public sealed class AppleReceiptValidatorTests
{
    private const string BundleId = "com.jeffreyfleer.tripoley";

    [Fact]
    public void Validate_ForAGenuineSignedTransaction_ReturnsTheTransactionAndProduct()
    {
        using var chain = new CertificateChain();
        string jws = chain.SignTransaction(BundleId, "txn_123", "chips_1000");
        var validator = Validator(chain, BundleId);

        ValidatedPurchase? result = validator.Validate(jws);

        Assert.NotNull(result);
        Assert.Equal("txn_123", result.TransactionId);
        Assert.Equal("chips_1000", result.ProductId);
    }

    [Fact]
    public void Validate_WhenTheBundleIdDoesNotMatch_ReturnsNull()
    {
        using var chain = new CertificateChain();
        string jws = chain.SignTransaction("com.someone.else", "txn_123", "chips_1000");

        Assert.Null(Validator(chain, BundleId).Validate(jws));
    }

    [Fact]
    public void Validate_WhenTheLeafChainsToAnUntrustedRoot_ReturnsNull()
    {
        using var genuine = new CertificateChain();
        using var attacker = new CertificateChain();
        string jws = attacker.SignTransaction(BundleId, "txn_123", "chips_1000");

        Assert.Null(Validator(genuine, BundleId).Validate(jws));
    }

    [Fact]
    public void Validate_WhenThePayloadIsTamperedAfterSigning_ReturnsNull()
    {
        using var chain = new CertificateChain();
        string jws = chain.SignTransaction(BundleId, "txn_123", "chips_1000");
        string[] parts = jws.Split('.');
        string forgedPayload = Base64Url.EncodeToString(
            Encoding.UTF8.GetBytes($$"""{"bundleId":"{{BundleId}}","transactionId":"txn_123","productId":"chips_1000000"}"""));
        string tampered = $"{parts[0]}.{forgedPayload}.{parts[2]}";

        Assert.Null(Validator(chain, BundleId).Validate(tampered));
    }

    [Theory]
    [InlineData("not-a-jws")]
    [InlineData("only.two")]
    [InlineData("")]
    public void Validate_ForAMalformedToken_ReturnsNull(string token)
    {
        using var chain = new CertificateChain();

        Assert.Null(Validator(chain, BundleId).Validate(token));
    }

    [Fact]
    public void Validate_WhenNotConfigured_ReturnsNull()
    {
        using var chain = new CertificateChain();
        string jws = chain.SignTransaction(BundleId, "txn_123", "chips_1000");
        var validator = new AppleReceiptValidator(new AppleIapOptions(), new X509Certificate2Collection());

        Assert.False(validator.IsConfigured);
        Assert.Null(validator.Validate(jws));
    }

    private static AppleReceiptValidator Validator(CertificateChain chain, string bundleId) =>
        new(new AppleIapOptions { BundleId = bundleId }, new X509Certificate2Collection { chain.RootPublic });

    private sealed class CertificateChain : IDisposable
    {
        private readonly X509Certificate2 _root;
        private readonly X509Certificate2 _intermediate;
        private readonly X509Certificate2 _leaf;
        private readonly ECDsa _leafKey;

        public X509Certificate2 RootPublic { get; }

        public CertificateChain()
        {
            DateTimeOffset notBefore = DateTimeOffset.UtcNow.AddDays(-1);
            DateTimeOffset notAfter = DateTimeOffset.UtcNow.AddDays(1);

            using ECDsa rootKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var rootRequest = new CertificateRequest("CN=Test Apple Root", rootKey, HashAlgorithmName.SHA256);
            rootRequest.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
            rootRequest.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true));
            _root = rootRequest.CreateSelfSigned(notBefore, notAfter);
            RootPublic = X509CertificateLoader.LoadCertificate(_root.Export(X509ContentType.Cert));

            using ECDsa intermediateKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var intermediateRequest = new CertificateRequest("CN=Test Apple Intermediate", intermediateKey, HashAlgorithmName.SHA256);
            intermediateRequest.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
            intermediateRequest.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign, true));
            using X509Certificate2 intermediatePublic = intermediateRequest.Create(_root, notBefore, notAfter, Serial());
            _intermediate = intermediatePublic.CopyWithPrivateKey(intermediateKey);

            _leafKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var leafRequest = new CertificateRequest("CN=Test Apple Leaf", _leafKey, HashAlgorithmName.SHA256);
            leafRequest.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, false));
            _leaf = leafRequest.Create(_intermediate, notBefore, notAfter, Serial());
        }

        public string SignTransaction(string bundleId, string transactionId, string productId)
        {
            string header = Base64Url.EncodeToString(Encoding.UTF8.GetBytes(
                $$"""{"alg":"ES256","x5c":["{{Export(_leaf)}}","{{Export(_intermediate)}}","{{Export(_root)}}"]}"""));
            string payload = Base64Url.EncodeToString(Encoding.UTF8.GetBytes(
                $$"""{"bundleId":"{{bundleId}}","transactionId":"{{transactionId}}","productId":"{{productId}}"}"""));
            byte[] signature = _leafKey.SignData(
                Encoding.ASCII.GetBytes($"{header}.{payload}"),
                HashAlgorithmName.SHA256,
                DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
            return $"{header}.{payload}.{Base64Url.EncodeToString(signature)}";
        }

        private static string Export(X509Certificate2 certificate) =>
            Convert.ToBase64String(certificate.Export(X509ContentType.Cert));

        private static byte[] Serial() => RandomNumberGenerator.GetBytes(16);

        public void Dispose()
        {
            _leafKey.Dispose();
            _leaf.Dispose();
            _intermediate.Dispose();
            _root.Dispose();
            RootPublic.Dispose();
        }
    }
}
