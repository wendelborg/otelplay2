var builder = DistributedApplication.CreateBuilder(args);

var backend = builder.AddProject<Projects.otelplay2>("backend")
    .WithArgs("--otel");

builder.AddViteApp("frontend", "../frontend")
    .WithReference(backend)
    .WaitFor(backend);

builder.Build().Run();
