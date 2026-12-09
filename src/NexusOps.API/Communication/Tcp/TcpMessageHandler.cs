using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using NexusOps.API.Communication.Tcp.Models;
using NexusOps.API.Contracts.Devices;
using NexusOps.API.Contracts.Telemetry;
using NexusOps.Application.DTOs.Devices;
using NexusOps.Application.DTOs.Telemetry;
using NexusOps.Application.Exceptions;
using NexusOps.Application.Interfaces.Services;
using NexusOps.Domain.Exceptions;

namespace NexusOps.API.Communication.Tcp;

public sealed class TcpMessageHandler
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    private readonly IDeviceService _deviceService;
    private readonly ITelemetryService _telemetryService;
    private readonly ILogger<TcpMessageHandler> _logger;

    public TcpMessageHandler(
        IDeviceService deviceService,
        ITelemetryService telemetryService,
        ILogger<TcpMessageHandler> logger)
    {
        _deviceService = deviceService;
        _telemetryService = telemetryService;
        _logger = logger;
    }

    public async Task<TcpResponse> HandleAsync(
        string message,
        CancellationToken cancellationToken)
    {
        var messageType = "unknown";

        try
        {
            var request = JsonSerializer.Deserialize<TcpRequest>(
                message,
                JsonOptions);

            if (request is null ||
                string.IsNullOrWhiteSpace(request.Type))
            {
                return new TcpResponse(
                    false,
                    messageType,
                    "Invalid message type.");
            }

            messageType = request.Type
                .Trim()
                .ToLowerInvariant();

            return messageType switch
            {
                "register" => await RegisterAsync(
                    request.Payload,
                    cancellationToken),

                "heartbeat" => await HeartbeatAsync(
                    request.Payload,
                    cancellationToken),

                "telemetry" => await RecordTelemetryAsync(
                    request.Payload,
                    cancellationToken),

                _ => new TcpResponse(
                    false,
                    messageType,
                    "Unsupported message type.")
            };
        }
        catch (JsonException)
        {
            return new TcpResponse(
                false,
                messageType,
                "Invalid JSON message or payload.");
        }
        catch (ValidationException exception)
        {
            return new TcpResponse(
                false,
                messageType,
                exception.Message);
        }
        catch (NotFoundException exception)
        {
            return new TcpResponse(
                false,
                messageType,
                exception.Message);
        }
        catch (DomainException exception)
        {
            return new TcpResponse(
                false,
                messageType,
                exception.Message);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "TCP message processing failed. Type: {Type}",
                messageType);

            return new TcpResponse(
                false,
                messageType,
                "An unexpected error occurred.");
        }
    }

    private async Task<TcpResponse> RegisterAsync(
        JsonElement payload,
        CancellationToken cancellationToken)
    {
        var request =
            DeserializeAndValidate<RegisterDeviceApiRequest>(
                payload);

        var applicationRequest = new RegisterDeviceRequest(
            request.Name!,
            request.Type!.Value,
            request.Location!);

        var device = await _deviceService.RegisterAsync(
            applicationRequest,
            cancellationToken);

        return new TcpResponse(
            true,
            "register",
            "Device registered.",
            device);
    }

    private async Task<TcpResponse> HeartbeatAsync(
        JsonElement payload,
        CancellationToken cancellationToken)
    {
        var request =
            DeserializeAndValidate<TcpHeartbeatRequest>(
                payload);

        var device =
            await _deviceService.RecordHeartbeatAsync(
                request.DeviceId!.Value,
                cancellationToken);

        return new TcpResponse(
            true,
            "heartbeat",
            "Heartbeat recorded.",
            device);
    }

    private async Task<TcpResponse> RecordTelemetryAsync(
        JsonElement payload,
        CancellationToken cancellationToken)
    {
        var request =
            DeserializeAndValidate<RecordTelemetryApiRequest>(
                payload);

        var applicationRequest = new RecordTelemetryRequest(
            request.DeviceId!.Value,
            request.MetricType!.Value,
            request.Value!.Value,
            request.Timestamp!.Value);

        var telemetry = await _telemetryService.RecordAsync(
            applicationRequest,
            cancellationToken);

        return new TcpResponse(
            true,
            "telemetry",
            "Telemetry recorded.",
            telemetry);
    }

    private static T DeserializeAndValidate<T>(
        JsonElement payload)
        where T : class
    {
        if (payload.ValueKind != JsonValueKind.Object)
        {
            throw new ValidationException(
                "Payload must be a JSON object.");
        }

        var request = payload.Deserialize<T>(JsonOptions)
            ?? throw new ValidationException(
                "Payload cannot be empty.");

        var validationResults =
            new List<ValidationResult>();

        var validationContext =
            new ValidationContext(request);

        var isValid = Validator.TryValidateObject(
            request,
            validationContext,
            validationResults,
            validateAllProperties: true);

        if (!isValid)
        {
            var errors = string.Join(
                "; ",
                validationResults.Select(
                    result => result.ErrorMessage));

            throw new ValidationException(errors);
        }

        return request;
    }
}
