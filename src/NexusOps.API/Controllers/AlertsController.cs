using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using NexusOps.Application.DTOs.Alerts;
using NexusOps.Application.Interfaces.Services;
using NexusOps.Domain.Enums;

namespace NexusOps.API.Controllers;

[ApiController]
[Route("api/alerts")]
public sealed class AlertsController : ControllerBase
{
    private readonly IAlertService _alertService;

    public AlertsController(IAlertService alertService)
    {
        _alertService = alertService;
    }

    [HttpPost]
    public async Task<ActionResult<AlertResponse>> Create(
        [FromBody] CreateAlertRequest request,
        CancellationToken cancellationToken)
    {
        var alert = await _alertService.CreateAsync(
            request,
            cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = alert.Id },
            alert);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AlertResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var alert = await _alertService.GetByIdAsync(
            id,
            cancellationToken);

        return Ok(alert);
    }

    [HttpGet("device/{deviceId:guid}")]
    public async Task<ActionResult<IReadOnlyList<AlertResponse>>>
        GetByDeviceId(
            Guid deviceId,
            CancellationToken cancellationToken)
    {
        var alerts = await _alertService.GetByDeviceIdAsync(
            deviceId,
            cancellationToken);

        return Ok(alerts);
    }

    [HttpGet("status")]
    public async Task<ActionResult<IReadOnlyList<AlertResponse>>>
        GetByStatus(
            [FromQuery, BindRequired] AlertStatus status,
            CancellationToken cancellationToken)
    {
        var alerts = await _alertService.GetByStatusAsync(
            status,
            cancellationToken);

        return Ok(alerts);
    }

    [HttpGet("severity")]
    public async Task<ActionResult<IReadOnlyList<AlertResponse>>>
        GetBySeverity(
            [FromQuery, BindRequired] AlertSeverity severity,
            CancellationToken cancellationToken)
    {
        var alerts = await _alertService.GetBySeverityAsync(
            severity,
            cancellationToken);

        return Ok(alerts);
    }

    [HttpPatch("{id:guid}/acknowledge")]
    public async Task<ActionResult<AlertResponse>> Acknowledge(
        Guid id,
        CancellationToken cancellationToken)
    {
        var alert = await _alertService.AcknowledgeAsync(
            id,
            cancellationToken);

        return Ok(alert);
    }

    [HttpPatch("{id:guid}/resolve")]
    public async Task<ActionResult<AlertResponse>> Resolve(
        Guid id,
        CancellationToken cancellationToken)
    {
        var alert = await _alertService.ResolveAsync(
            id,
            cancellationToken);

        return Ok(alert);
    }
}
