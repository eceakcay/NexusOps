using NexusOps.API.ExceptionHandlers;
using NexusOps.Application;
using NexusOps.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Scalar.AspNetCore;
using NexusOps.API.Communication.Tcp;
using NexusOps.API.Communication.Grpc;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using NexusOps.API.BackgroundServices;
using NexusOps.API.Hubs;
using NexusOps.API.Services;
using NexusOps.Application.Interfaces.Services;
using NexusOps.Application.Interfaces.Caching;
using NexusOps.Infrastructure.Caching;
using NexusOps.Application.Interfaces.Messaging;
using NexusOps.Infrastructure.Messaging;
using Serilog;
using NexusOps.API.Middleware;
using NexusOps.API.Observability;
using NexusOps.API.Security;

var builder = WebApplication.CreateBuilder(args);

builder.AddNexusOpsLogging();

// Local gRPC development endpoints
if (builder.Environment.IsDevelopment() &&
    builder.Configuration.GetValue<bool>("Grpc:Enabled"))
{
    builder.WebHost.ConfigureKestrel(options =>
    {
        options.ListenLocalhost(5104, listenOptions =>
        {
            listenOptions.Protocols = HttpProtocols.Http1;
        });

        options.ListenLocalhost(5105, listenOptions =>
        {
            listenOptions.Protocols = HttpProtocols.Http2;
        });
    });
}


// Controllers
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var problemDetails =
                new ValidationProblemDetails(context.ModelState)
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Request Validation Failed",
                    Detail = "One or more validation errors occurred.",
                    Instance = context.HttpContext.Request.Path
                };

            problemDetails.Extensions["traceId"] =
                context.HttpContext.TraceIdentifier;

            var result = new BadRequestObjectResult(
                problemDetails);

            result.ContentTypes.Add(
                "application/problem+json");

            return result;
        };
    });


// OpenAPI
builder.Services.AddOpenApi();
builder.Services.AddGrpc();

// SignalR Real-Time Communication
builder.Services.AddSignalR();

builder.Services.AddSingleton<
    SignalRRealtimeNotifier>();

// RabbitMQ Messaging
builder.Services
    .AddOptions<RabbitMqOptions>()
    .BindConfiguration(
        RabbitMqOptions.SectionName)
    .Validate(options =>
        !options.Enabled ||
        (
            !string.IsNullOrWhiteSpace(
                options.HostName) &&
            !string.IsNullOrWhiteSpace(
                options.UserName) &&
            !string.IsNullOrWhiteSpace(
                options.Password) &&
            options.Port is >= 1 and <= 65535 &&
            options.PublishTimeoutSeconds > 0
        ),
        "Invalid RabbitMQ configuration.")
    .ValidateOnStart();

if (builder.Configuration.GetValue<bool>(
    "RabbitMQ:Enabled"))
{
    builder.Services.AddSingleton<
        IEventPublisher,
        RabbitMqEventPublisher>();

    builder.Services.AddHostedService<
        RabbitMqConsumerService>();
}

builder.Services.AddSingleton<
    IRealtimeNotifier,
    CompositeRealtimeNotifier>();


// Global Exception Handling
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// Application Layer
builder.Services.AddApplication();

// Database Configuration
var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Database connection string is missing.");

// Infrastructure Layer
builder.Services.AddInfrastructure(connectionString);

// Redis Distributed Caching
if (builder.Configuration.GetValue<bool>("Redis:Enabled"))
{
    builder.Services.AddStackExchangeRedisCache(options =>
    {
        options.Configuration =
            builder.Configuration["Redis:Configuration"];

        options.InstanceName =
            builder.Configuration["Redis:InstanceName"]
                ?? "nexusops:";
    });

    builder.Services.AddSingleton<
        ICacheService,
        RedisCacheService>();
}

// TCP Communication
builder.Services
    .AddOptions<TcpServerOptions>()
    .BindConfiguration(TcpServerOptions.SectionName)
    .Validate(options =>
        System.Net.IPAddress.TryParse(options.Host, out _),
        "Invalid TCP host address.")
    .Validate(options =>
        options.Port is >= 1 and <= 65535,
        "Invalid TCP port.")
    .Validate(options =>
        options.MaxConnections > 0 &&
        options.MaxMessageBytes > 0 &&
        options.IdleTimeoutSeconds > 0,
        "TCP limits must be greater than zero.")
    .ValidateOnStart();

builder.Services.AddScoped<TcpMessageHandler>();

builder.Services.AddHostedService<TcpServerService>();

// Device Monitoring
builder.Services
    .AddOptions<DeviceMonitoringOptions>()
    .BindConfiguration(
        DeviceMonitoringOptions.SectionName)
    .Validate(options =>
        options.OfflineTimeoutSeconds > 0,
        "Offline timeout must be greater than zero.")
    .Validate(options =>
        options.CheckIntervalSeconds > 0,
        "Check interval must be greater than zero.")
    .ValidateOnStart();

builder.Services
    .AddHostedService<DeviceMonitoringService>();


builder.AddNexusOpsHealthChecks();

builder.AddNexusOpsMetrics();

builder.AddNexusOpsAuthentication();

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();

app.UseSerilogRequestLogging();

// Global Exception Handling Middleware
app.UseExceptionHandler();

// Development Environment
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.MapScalarApiReference(options =>
    {
        options.WithTitle("NexusOps API");
    });
}


if (!app.Environment.IsDevelopment() ||
    !app.Configuration.GetValue<bool>("Grpc:Enabled"))
{
    app.UseHttpsRedirection();
}

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

if (app.Environment.IsDevelopment())
{
    app.MapHub<NexusOpsHub>("/hubs/nexusops");
}

if (app.Environment.IsDevelopment() &&
    app.Configuration.GetValue<bool>("Grpc:Enabled"))
{
    app.MapGrpcService<DeviceGrpcService>();
}

app.MapNexusOpsHealthChecks();

if (app.Environment.IsDevelopment())
{
    app.MapPrometheusScrapingEndpoint();
}

app.Run();

public partial class Program
{
}
