using NexusOps.Application.DTOs.Telemetry;
using NexusOps.Application.Exceptions;
using NexusOps.Application.Interfaces;
using NexusOps.Application.Interfaces.Repositories;
using NexusOps.Application.Interfaces.Services;
using NexusOps.Application.Mappings;
using NexusOps.Domain.Entities;
using NexusOps.Domain.Enums;
using NexusOps.Domain.Exceptions;
using NexusOps.Application.Caching;
using NexusOps.Application.Interfaces.Caching;

namespace NexusOps.Application.Services;

public sealed class TelemetryService : ITelemetryService
{
    private readonly IDeviceRepository _deviceRepository;
    private readonly ITelemetryRepository _telemetryRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAlertEvaluationService _alertEvaluationService;

    private readonly ICacheService? _cacheService;

    private static readonly TimeSpan LatestTelemetryCacheDuration =
        TimeSpan.FromSeconds(30);

    public TelemetryService(
        IDeviceRepository deviceRepository,
        ITelemetryRepository telemetryRepository,
        IUnitOfWork unitOfWork,
        IAlertEvaluationService alertEvaluationService,
        ICacheService? cacheService = null)
    {
        _deviceRepository = deviceRepository;
        _telemetryRepository = telemetryRepository;
        _unitOfWork = unitOfWork;
        _alertEvaluationService = alertEvaluationService;
        _cacheService = cacheService;
    }



    public async Task<TelemetryResponse> RecordAsync(
        RecordTelemetryRequest request,
        CancellationToken cancellationToken = default)
    {
        var device = await GetDeviceOrThrowAsync(
            request.DeviceId,
            cancellationToken);

        ValidateMetricCompatibility(
            device.Type,
            request.MetricType);

        var telemetry = new Telemetry(
            request.DeviceId,
            request.MetricType,
            request.Value,
            request.Timestamp);

        device.RecordHeartbeat();

        await _telemetryRepository.AddAsync(
            telemetry,
            cancellationToken);

        _deviceRepository.Update(device);

        await _alertEvaluationService.EvaluateAsync(
            telemetry,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        if (_cacheService is not null)
        {
            var cacheKey = CacheKeys.LatestTelemetry(
                request.DeviceId,
                request.MetricType);

            await _cacheService.RemoveAsync(
                cacheKey,
                CancellationToken.None);
        }

        return telemetry.ToResponse();
    }



    public async Task<TelemetryResponse> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var telemetry = await _telemetryRepository.GetByIdAsync(
            id, cancellationToken);

        if (telemetry is null)
        {
            throw new NotFoundException(
                nameof(Telemetry), id);
        }

        return telemetry.ToResponse();
    }

    public async Task<IReadOnlyList<TelemetryResponse>> GetByDeviceIdAsync(
        Guid deviceId,
        CancellationToken cancellationToken = default)
    {
        await GetDeviceOrThrowAsync(
            deviceId, cancellationToken);

        var telemetryRecords =
            await _telemetryRepository.GetByDeviceIdAsync(
                deviceId, cancellationToken);

        return telemetryRecords
            .Select(telemetry => telemetry.ToResponse())
            .ToList();
    }

    public async Task<TelemetryResponse?> GetLatestAsync(
        Guid deviceId,
        MetricType metricType,
        CancellationToken cancellationToken = default)
    {
        var device = await GetDeviceOrThrowAsync(
            deviceId,
            cancellationToken);

        ValidateMetricCompatibility(
            device.Type,
            metricType);

        var cacheKey = CacheKeys.LatestTelemetry(
            deviceId,
            metricType);

        if (_cacheService is not null)
        {
            var cachedTelemetry =
                await _cacheService.GetAsync<TelemetryResponse>(
                    cacheKey,
                    cancellationToken);

            if (cachedTelemetry is not null)
            {
                return cachedTelemetry;
            }
        }

        var telemetry =
            await _telemetryRepository.GetLatestAsync(
                deviceId,
                metricType,
                cancellationToken);

        if (telemetry is null)
        {
            return null;
        }

        var response = telemetry.ToResponse();

        if (_cacheService is not null)
        {
            await _cacheService.SetAsync(
                cacheKey,
                response,
                LatestTelemetryCacheDuration,
                cancellationToken);
        }

        return response;
    }


    public async Task<IReadOnlyList<TelemetryResponse>> GetByDateRangeAsync(
        Guid deviceId,
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken = default)
    {
        ValidateDateRange(startDate, endDate);

        await GetDeviceOrThrowAsync(
            deviceId, cancellationToken);

        var telemetryRecords =
            await _telemetryRepository.GetByDateRangeAsync(
                deviceId,
                startDate,
                endDate,
                cancellationToken);

        return telemetryRecords
            .Select(telemetry => telemetry.ToResponse())
            .ToList();
    }

    private async Task<Device> GetDeviceOrThrowAsync(
        Guid deviceId,
        CancellationToken cancellationToken)
    {
        var device = await _deviceRepository.GetByIdAsync(
            deviceId, cancellationToken);

        return device
            ?? throw new NotFoundException(
                nameof(Device), deviceId);
    }

    private static void ValidateMetricCompatibility(
        DeviceType deviceType,
        MetricType metricType)
    {
        var isCompatible = (deviceType, metricType) switch
        {
            (DeviceType.TemperatureSensor,
                MetricType.Temperature) => true,

            (DeviceType.PressureSensor,
                MetricType.Pressure) => true,

            (DeviceType.EnergyMeter,
                MetricType.Energy) => true,

            (DeviceType.HumiditySensor,
                MetricType.Humidity) => true,

            (DeviceType.MotionSensor,
                MetricType.Motion) => true,

            _ => false
        };

        if (!isCompatible)
        {
            throw new DomainException(
                $"Metric type '{metricType}' is not compatible " +
                $"with device type '{deviceType}'.");
        }
    }

    private static void ValidateDateRange(
        DateTime startDate,
        DateTime endDate)
    {
        if (startDate.Kind != DateTimeKind.Utc ||
            endDate.Kind != DateTimeKind.Utc)
        {
            throw new DomainException(
                "Date range must be specified in UTC.");
        }

        if (startDate > endDate)
        {
            throw new DomainException(
                "Start date cannot be later than end date.");
        }
    }
}
