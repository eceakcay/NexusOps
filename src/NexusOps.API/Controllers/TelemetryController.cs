using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using NexusOps.Application.DTOs.Telemetry;
using NexusOps.Application.Interfaces.Services;
using NexusOps.Domain.Enums;
using NexusOps.API.Contracts.Telemetry;

namespace NexusOps.API.Controllers;

[ApiController]
[Route("api/telemetry")]
public sealed class TelemetryController : ControllerBase
{
    private readonly ITelemetryService _telemetryService;

    public TelemetryController(
        ITelemetryService telemetryService)
    {
        _telemetryService = telemetryService;
    }

    [HttpPost]
    public async Task<ActionResult<TelemetryResponse>> Record(
        [FromBody] RecordTelemetryApiRequest request,
        CancellationToken cancellationToken)
    {
        var applicationRequest = new RecordTelemetryRequest(
            request.DeviceId!.Value,
            request.MetricType!.Value,
            request.Value!.Value,
            request.Timestamp!.Value);

        var telemetry = await _telemetryService.RecordAsync(
            applicationRequest,
            cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = telemetry.Id },
            telemetry);
    }


    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TelemetryResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var telemetry = await _telemetryService.GetByIdAsync(
            id,
            cancellationToken);

        return Ok(telemetry);
    }

    [HttpGet("device/{deviceId:guid}")]
    public async Task<ActionResult<IReadOnlyList<TelemetryResponse>>>
        GetByDeviceId(
            Guid deviceId,
            CancellationToken cancellationToken)
    {
        var telemetryRecords =
            await _telemetryService.GetByDeviceIdAsync(
                deviceId,
                cancellationToken);

        return Ok(telemetryRecords);
    }

    [HttpGet("device/{deviceId:guid}/latest")]
    public async Task<ActionResult<TelemetryResponse>> GetLatest(
        Guid deviceId,
        [FromQuery, BindRequired] MetricType metricType,
        CancellationToken cancellationToken)
    {
        var telemetry = await _telemetryService.GetLatestAsync(
            deviceId,
            metricType,
            cancellationToken);

        if (telemetry is null)
        {
            return NotFound();
        }

        return Ok(telemetry);
    }

    [HttpGet("device/{deviceId:guid}/range")]
    public async Task<ActionResult<IReadOnlyList<TelemetryResponse>>>
        GetByDateRange(
            Guid deviceId,
            [FromQuery, BindRequired] DateTime startDate,
            [FromQuery, BindRequired] DateTime endDate,
            CancellationToken cancellationToken)
    {
        var telemetryRecords =
            await _telemetryService.GetByDateRangeAsync(
                deviceId,
                startDate,
                endDate,
                cancellationToken);

        return Ok(telemetryRecords);
    }
}
