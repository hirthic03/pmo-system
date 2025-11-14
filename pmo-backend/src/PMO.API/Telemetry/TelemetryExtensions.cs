using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace PMO.API.Telemetry;

public static class TelemetryExtensions
{
    public const string ServiceName = "PMO.API";
    public const string ServiceVersion = "1.0.0";
    
    public static IServiceCollection AddTelemetry(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Create custom meters
        services.AddSingleton<Instrumentation>();
        
        // Add OpenTelemetry
        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource
                .AddService(
                    serviceName: ServiceName,
                    serviceVersion: ServiceVersion)
                .AddAttributes(new Dictionary<string, object>
                {
                    ["environment"] = configuration["Environment"] ?? "Development",
                    ["deployment"] = configuration["Deployment"] ?? "local"
                }))
            .WithTracing(tracing =>
            {
                tracing
                    .AddAspNetCoreInstrumentation(options =>
                    {
                        options.RecordException = true;
                        options.Filter = (httpContext) =>
                        {
                            // Don't trace health checks
                            return !httpContext.Request.Path.StartsWithSegments("/health");
                        };
                    })
                    .AddHttpClientInstrumentation()
                    .AddEntityFrameworkCoreInstrumentation(options =>
                    {
                        options.SetDbStatementForText = true;
                        options.SetDbStatementForStoredProcedure = true;
                    })
                    .AddRedisInstrumentation()
                    .AddSource("PMO.*");

                var otlpEndpoint = configuration["OTLP:Endpoint"];
                if (!string.IsNullOrEmpty(otlpEndpoint))
                {
                    tracing.AddOtlpExporter(options =>
                    {
                        options.Endpoint = new Uri(otlpEndpoint);
                        options.Protocol = OtlpExportProtocol.Grpc;
                    });
                }
                else
                {
                    tracing.AddConsoleExporter();
                }
            })
            .WithMetrics(metrics =>
            {
                metrics
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation()
                    .AddMeter("PMO.*")
                    .AddView("http.server.request.duration",
                        new ExplicitBucketHistogramConfiguration
                        {
                            Boundaries = new double[] { 0, 0.005, 0.01, 0.025, 0.05,
                                0.075, 0.1, 0.25, 0.5, 0.75, 1, 2.5, 5, 7.5, 10 }
                        });

                var prometheusEndpoint = configuration["Prometheus:Endpoint"];
                if (!string.IsNullOrEmpty(prometheusEndpoint))
                {
                    metrics.AddPrometheusExporter();
                }
                
                var otlpEndpoint = configuration["OTLP:Endpoint"];
                if (!string.IsNullOrEmpty(otlpEndpoint))
                {
                    metrics.AddOtlpExporter(options =>
                    {
                        options.Endpoint = new Uri(otlpEndpoint);
                        options.Protocol = OtlpExportProtocol.Grpc;
                    });
                }
                else
                {
                    metrics.AddConsoleExporter();
                }
            });
        
        return services;
    }
}

public class Instrumentation : IDisposable
{
    internal const string ActivitySourceName = "PMO.Instrumentation";
    internal const string MeterName = "PMO.Metrics";
    
    private readonly Meter meter;
    
    public ActivitySource ActivitySource { get; }
    public Counter<long> DocumentsProcessed { get; }
    public Counter<long> DocumentsFailed { get; }
    public Histogram<double> DocumentProcessingDuration { get; }
    public Counter<long> ProjectsCreated { get; }
    public UpDownCounter<long> ActiveProjects { get; }
    public ObservableGauge<long> TotalDocuments { get; }
    
    public Instrumentation()
    {
        string? version = typeof(Instrumentation).Assembly.GetName().Version?.ToString();
        ActivitySource = new ActivitySource(ActivitySourceName, version);
        meter = new Meter(MeterName, version);
        
        DocumentsProcessed = meter.CreateCounter<long>(
            "pmo.documents.processed",
            unit: "documents",
            description: "Number of documents successfully processed");
        
        DocumentsFailed = meter.CreateCounter<long>(
            "pmo.documents.failed",
            unit: "documents",
            description: "Number of documents that failed processing");
        
        DocumentProcessingDuration = meter.CreateHistogram<double>(
            "pmo.document.processing.duration",
            unit: "seconds",
            description: "Duration of document processing");
        
        ProjectsCreated = meter.CreateCounter<long>(
            "pmo.projects.created",
            unit: "projects",
            description: "Number of projects created");
        
        ActiveProjects = meter.CreateUpDownCounter<long>(
            "pmo.projects.active",
            unit: "projects",
            description: "Number of active projects");
        
        TotalDocuments = meter.CreateObservableGauge<long>(
            "pmo.documents.total",
            () => GetTotalDocuments(),
            unit: "documents",
            description: "Total number of documents in the system");
    }
    
    private long GetTotalDocuments()
    {
        // This would query the database in a real implementation
        return 0;
    }
    
    public void Dispose()
    {
        ActivitySource?.Dispose();
        meter?.Dispose();
    }
}