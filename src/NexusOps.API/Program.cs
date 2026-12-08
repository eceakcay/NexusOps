using NexusOps.API.ExceptionHandlers;
using NexusOps.Application;
using NexusOps.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Scalar.AspNetCore;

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
