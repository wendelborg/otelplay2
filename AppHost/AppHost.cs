var builder = DistributedApplication.CreateBuilder(args);

var collector = builder.AddContainer("otelcol", "otel/opentelemetry-collector-contrib", "0.116.0")
    .WithBindMount("../otelcol", "/etc/otelcol", isReadOnly: true)
    .WithArgs("--config=/etc/otelcol/config.yaml")
    .WithHttpEndpoint(targetPort: 4318, name: "otlp-http")
    .WithOtlpExporter();

var backend = builder.AddProject<Projects.otelplay2>("backend", launchProfileName: "http")
    .WithArgs("--otel")
    .WithEndpoint("http", e =>
    {
        e.Port = 5095;
        e.IsProxied = false;
    })
    .WithReference(collector.GetEndpoint("otlp-http"))
    .WaitFor(collector);

builder.AddViteApp("frontend", "../frontend")
    .WithReference(backend)
    .WaitFor(backend);

builder.Build().Run();
