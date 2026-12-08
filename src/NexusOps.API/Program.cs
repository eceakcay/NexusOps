using NexusOps.API.ExceptionHandlers;
using NexusOps.Application;
using NexusOps.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Scalar.AspNetCore;
using NexusOps.API.Communication.Tcp;

var builder = WebApplication.CreateBuilder(args);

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


var app = builder.Build();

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


app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program
{
}
