using Grpc.Core;
using NexusOps.Application.Exceptions;
using NexusOps.Application.Interfaces.Services;
using NexusOps.Domain.Enums;
using NexusOps.Domain.Exceptions;
using NexusOps.Grpc.Contracts;
using Timestamp = Google.Protobuf.WellKnownTypes.Timestamp;

using ApplicationRegisterRequest =
    NexusOps.Application.DTOs.Devices.RegisterDeviceRequest;

using ApplicationTelemetryRequest =
    NexusOps.Application.DTOs.Telemetry.RecordTelemetryRequest;

using ApplicationDeviceResponse =
    NexusOps.Application.DTOs.Devices.DeviceResponse;

namespace NexusOps.API.Communication.Grpc;

public sealed class DeviceGrpcService
    : DeviceGateway.DeviceGatewayBase
{
    private readonly IDeviceService _deviceService;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DeviceGrpcService> _logger;

    public DeviceGrpcService(
        IDeviceService deviceService,
        IServiceScopeFactory scopeFactory,
        ILogger<DeviceGrpcService> logger)
    {
        _deviceService = deviceService;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public override async Task<DeviceReply> RegisterDevice(
        RegisterDeviceRequest request,
        ServerCallContext context)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.Name) ||
                request.Name.Length > 200)
            {
                throw new RpcException(
                    new Status(
                        StatusCode.InvalidArgument,
                        "Invalid device name."));
            }

            if (string.IsNullOrWhiteSpace(request.Location) ||
                request.Location.Length > 250)
            {
                throw new RpcException(
                    new Status(
                        StatusCode.InvalidArgument,
                        "Invalid device location."));
            }

            var deviceType = (DeviceType)request.Type;

            if (!Enum.IsDefined(deviceType))
            {
                throw new RpcException(
                    new Status(
                        StatusCode.InvalidArgument,
                        "Invalid device type."));
            }

            var applicationRequest =
                new ApplicationRegisterRequest(
                    request.Name,
                    deviceType,
                    request.Location);

            var device = await _deviceService.RegisterAsync(
                applicationRequest,
                context.CancellationToken);

            return MapDevice(device);
        }
        catch (DomainException exception)
        {
            throw new RpcException(
                new Status(
                    StatusCode.InvalidArgument,
                    exception.Message));
        }
    }

    public override async Task<DeviceReply> Heartbeat(
        HeartbeatRequest request,
        ServerCallContext context)
    {
        try
        {
            var deviceId = ParseDeviceId(
                request.DeviceId);

            var device =
                await _deviceService.RecordHeartbeatAsync(
                    deviceId,
                    context.CancellationToken);

            return MapDevice(device);
        }
        catch (NotFoundException exception)
        {
            throw new RpcException(
                new Status(
                    StatusCode.NotFound,
                    exception.Message));
        }
        catch (DomainException exception)
        {
            throw new RpcException(
                new Status(
                    StatusCode.InvalidArgument,
                    exception.Message));
        }
    }

    public override async Task<TelemetryReply> SendTelemetry(
        TelemetryRequest request,
        ServerCallContext context)
    {
        return await RecordTelemetryAsync(
            request,
            context.CancellationToken);
    }

    public override async Task<TelemetryStreamReply>
        StreamTelemetry(
            IAsyncStreamReader<TelemetryRequest> requestStream,
            ServerCallContext context)
    {
        var acceptedCount = 0;
        var rejectedCount = 0;

        while (await requestStream.MoveNext(
            context.CancellationToken))
        {
            try
            {
                await RecordTelemetryAsync(
                    requestStream.Current,
                    context.CancellationToken);

                acceptedCount++;
            }
            catch (RpcException exception)
                when (
                    exception.StatusCode ==
                        StatusCode.InvalidArgument ||
                    exception.StatusCode ==
                        StatusCode.NotFound)
            {
                rejectedCount++;

                _logger.LogWarning(
                    "Telemetry stream item rejected: {Message}",
                    exception.Status.Detail);
            }
        }

        return new TelemetryStreamReply
        {
            AcceptedCount = acceptedCount,
            RejectedCount = rejectedCount,
            Message = "Telemetry stream completed."
        };
    }

    private async Task<TelemetryReply> RecordTelemetryAsync(
        TelemetryRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var deviceId = ParseDeviceId(
                request.DeviceId);

            var metricType = (MetricType)request.MetricType;

            if (!Enum.IsDefined(metricType))
            {
                throw new RpcException(
                    new Status(
                        StatusCode.InvalidArgument,
                        "Invalid metric type."));
            }

            if (!request.HasValue ||
                !double.IsFinite(request.Value))
            {
                throw new RpcException(
                    new Status(
                        StatusCode.InvalidArgument,
                        "A finite telemetry value is required."));
            }

            if (request.Timestamp is null)
            {
                throw new RpcException(
                    new Status(
                        StatusCode.InvalidArgument,
                        "Timestamp is required."));
            }

            var timestamp = request.Timestamp.ToDateTime();

            var applicationRequest =
                new ApplicationTelemetryRequest(
                    deviceId,
                    metricType,
                    request.Value,
                    timestamp);

            await using var scope =
                _scopeFactory.CreateAsyncScope();

            var telemetryService =
                scope.ServiceProvider
                    .GetRequiredService<ITelemetryService>();

            var telemetry =
                await telemetryService.RecordAsync(
                    applicationRequest,
                    cancellationToken);

            return new TelemetryReply
            {
                Id = telemetry.Id.ToString(),
                DeviceId = telemetry.DeviceId.ToString(),
                MetricType = (int)telemetry.MetricType,
                Value = telemetry.Value,
                Timestamp = Timestamp.FromDateTime(
                    telemetry.Timestamp)
            };
        }
        catch (NotFoundException exception)
        {
            throw new RpcException(
                new Status(
                    StatusCode.NotFound,
                    exception.Message));
        }
        catch (DomainException exception)
        {
            throw new RpcException(
                new Status(
                    StatusCode.InvalidArgument,
                    exception.Message));
        }
        catch (ArgumentException)
        {
            throw new RpcException(
                new Status(
                    StatusCode.InvalidArgument,
                    "Invalid telemetry arguments."));
        }
        catch (InvalidOperationException)
        {
            throw new RpcException(
                new Status(
                    StatusCode.InvalidArgument,
                    "Invalid telemetry timestamp or operation."));
        }
    }

    private static Guid ParseDeviceId(string value)
    {
        if (!Guid.TryParse(value, out var deviceId) ||
            deviceId == Guid.Empty)
        {
            throw new RpcException(
                new Status(
                    StatusCode.InvalidArgument,
                    "Invalid device ID."));
        }

        return deviceId;
    }

    private static DeviceReply MapDevice(
        ApplicationDeviceResponse device)
    {
        return new DeviceReply
        {
            Id = device.Id.ToString(),
            Name = device.Name,
            Type = (int)device.Type,
            Status = (int)device.Status,
            Location = device.Location
        };
    }
}
