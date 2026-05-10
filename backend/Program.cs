using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Scalar.AspNetCore;
using Serilog;
using Serilog.Sinks.OpenTelemetry;

var builder = WebApplication.CreateBuilder(args);

var otelEnabled = args.Contains("--otel") || args.Contains("-o");

builder.Services.AddSerilog((services, lc) =>
{
    lc.ReadFrom.Services(services)
      .Enrich.FromLogContext()
      .WriteTo.Console();

    if (otelEnabled)
    {
        lc.WriteTo.OpenTelemetry(o =>
        {
            o.Endpoint = Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT")
                ?? "http://localhost:4317";
            o.Protocol = Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_PROTOCOL") switch
            {
                "http/protobuf" => OtlpProtocol.HttpProtobuf,
                _ => OtlpProtocol.Grpc,
            };
            var headers = Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_HEADERS");
            if (!string.IsNullOrWhiteSpace(headers))
            {
                foreach (var pair in headers.Split(',', StringSplitOptions.RemoveEmptyEntries))
                {
                    var parts = pair.Split('=', 2);
                    if (parts.Length == 2)
                        o.Headers[parts[0].Trim()] = parts[1].Trim();
                }
            }
            o.ResourceAttributes = new Dictionary<string, object>
            {
                ["service.name"] = "otelplay2"
            };
        });
    }
});

if (otelEnabled)
{
    builder.Services.AddOpenTelemetry()
        .ConfigureResource(r => r.AddService("otelplay2"))
        .WithTracing(t => t
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation())
        .WithMetrics(m => m
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddRuntimeInstrumentation())
        .UseOtlpExporter();
}

builder.Services.AddHttpClient("otelcol");

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
        .AllowAnyOrigin()
        .AllowAnyMethod()
        .AllowAnyHeader()));
}

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseCors();
    app.MapOpenApi();
    app.MapScalarApiReference();
    app.MapGet("/", () => Results.Redirect("/scalar/v1"));
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

var collectorBase =
    builder.Configuration["services:otelcol:otlp-http:0"]
    ?? Environment.GetEnvironmentVariable("services__otelcol__otlp-http__0")
    ?? "http://localhost:4318";

app.MapPost("/otel/v1/{signal}", async (
    string signal,
    HttpRequest req,
    IHttpClientFactory httpFactory,
    ILogger<Program> logger,
    CancellationToken ct) =>
{
    if (signal is not ("traces" or "logs" or "metrics"))
        return Results.NotFound();

    // TODO: enforce caller auth here (e.g. [Authorize] or middleware) and
    // enrich the OTLP payload with the authenticated user's attributes
    // (user.id, tenant.id, ...) before forwarding.

    using var client = httpFactory.CreateClient("otelcol");
    using var forwarded = new HttpRequestMessage(HttpMethod.Post,
        $"{collectorBase.TrimEnd('/')}/v1/{signal}");
    forwarded.Content = new StreamContent(req.Body);
    if (!string.IsNullOrEmpty(req.ContentType))
        forwarded.Content.Headers.TryAddWithoutValidation("Content-Type", req.ContentType);
    if (req.Headers.TryGetValue("Content-Encoding", out var enc) && enc.Count > 0)
        forwarded.Content.Headers.TryAddWithoutValidation("Content-Encoding", enc.ToString());

    using var response = await client.SendAsync(forwarded, HttpCompletionOption.ResponseHeadersRead, ct);
    if (!response.IsSuccessStatusCode)
        logger.LogWarning("Collector returned {Status} for /v1/{Signal}", (int)response.StatusCode, signal);
    return Results.StatusCode((int)response.StatusCode);
});

app.MapGet("/weatherforecast", () =>
{
    var forecast =  Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast");

app.Run();

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}
