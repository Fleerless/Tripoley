namespace Tripoley.Api.Billing;

public sealed class IapOptions
{
    public const string SectionName = "Iap";

    public AppleIapOptions Apple { get; init; } = new();
    public GoogleIapOptions Google { get; init; } = new();
}

public sealed class AppleIapOptions
{
    public string BundleId { get; init; } = "";
    public string RootCertificatePem { get; init; } = "";
}

public sealed class GoogleIapOptions
{
    public string PackageName { get; init; } = "";
    public string ServiceAccountJson { get; init; } = "";
}
