var builder = DistributedApplication.CreateBuilder(args);

var backend = builder.AddProject<Projects.otelplay2>("backend", launchProfileName: "http")
    .WithArgs("--otel")
    .WithEndpoint("http", e =>
    {
        e.Port = 5095;
        e.IsProxied = false;
    });

builder.AddViteApp("frontend", "../frontend")
    .WithReference(backend)
    .WaitFor(backend)
    .WithBrowserLogs();

builder.Build().Run();
