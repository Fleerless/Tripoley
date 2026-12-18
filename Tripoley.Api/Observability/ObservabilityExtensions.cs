namespace Tripoley.Api.Observability;

using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

public static class ObservabilityExtensions
{
    public static IHostApplicationBuilder AddObservability(this IHostApplicationBuilder builder, string appVersion)
    {
        bool isDevelopment = builder.Environment.IsDevelopment();
        bool exportConfigured = !string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]);
        double sampleRatio = builder.Configuration.GetValue<double?>("Otel:TracesSampleRatio")
            ?? (isDevelopment ? 1.0 : 0.05);

        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.IncludeFormattedMessage = true;
            logging.IncludeScopes = true;
            if (!exportConfigured && isDevelopment)
                logging.AddConsoleExporter();
        });

        var otel = builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource
                .AddService(serviceName: "tripoley-api", serviceVersion: appVersion)
                .AddAttributes([new("deployment.environment", builder.Environment.EnvironmentName)]))
            .WithTracing(tracing => tracing
                .SetSampler(new ParentBasedSampler(new TraceIdRatioBasedSampler(sampleRatio)))
                .AddAspNetCoreInstrumentation(options =>
                    options.Filter = context => !ObservabilityHelpers.IsHealthCheckRequest(context.Request.Path))
                .AddHttpClientInstrumentation()
                .AddSource("Npgsql")
                .AddSource(TripoleyTelemetry.HubActivitySourceName))
            .WithMetrics(metrics => metrics
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation()
                .AddMeter(TripoleyTelemetry.MeterName));

        if (exportConfigured)
            otel.UseOtlpExporter();
        else if (isDevelopment)
            otel.WithTracing(tracing => tracing.AddConsoleExporter())
                .WithMetrics(metrics => metrics.AddConsoleExporter());

        return builder;
    }
}
