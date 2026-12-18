namespace Tripoley.Api.Observability;

using Microsoft.AspNetCore.Http;

public static class ObservabilityHelpers
{
    public static bool IsHealthCheckRequest(PathString path) =>
        path.StartsWithSegments("/health");
}
