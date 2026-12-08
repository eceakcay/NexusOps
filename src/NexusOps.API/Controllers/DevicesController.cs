using Microsoft.AspNetCore.Mvc;
using NexusOps.API.Contracts.Devices;
using NexusOps.Application.DTOs.Devices;
using NexusOps.Application.Interfaces.Services;

namespace NexusOps.API.Controllers;

[ApiController]
[Route("api/devices")]
public sealed class DevicesController : ControllerBase
{
    private readonly IDeviceService _deviceService;

    public DevicesController(IDeviceService deviceService)
    {
        _deviceService = deviceService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<DeviceResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        var devices = await _deviceService.GetAllAsync(
            cancellationToken);

        return Ok(devices);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<DeviceResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var device = await _deviceService.GetByIdAsync(
            id,
            cancellationToken);

        return Ok(device);
    }

    [HttpPost]
    public async Task<ActionResult<DeviceResponse>> Register(
        [FromBody] RegisterDeviceRequest request,
        CancellationToken cancellationToken)
    {
        var device = await _deviceService.RegisterAsync(
            request,
            cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = device.Id },
            device);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<DeviceResponse>> Update(
        Guid id,
        [FromBody] UpdateDeviceRequest request,
        CancellationToken cancellationToken)
    {
        var device = await _deviceService.UpdateAsync(
            id,
            request,
            cancellationToken);

        return Ok(device);
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<ActionResult<DeviceResponse>> ChangeStatus(
        Guid id,
        [FromBody] ChangeDeviceStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Status is null ||
            !Enum.IsDefined(request.Status.Value))
        {
            return BadRequest("Invalid device status.");
        }

        var device = await _deviceService.ChangeStatusAsync(
            id,
            request.Status.Value,
            cancellationToken);

        return Ok(device);
    }

    [HttpPost("{id:guid}/heartbeat")]
    public async Task<ActionResult<DeviceResponse>> RecordHeartbeat(
        Guid id,
        CancellationToken cancellationToken)
    {
        var device = await _deviceService.RecordHeartbeatAsync(
            id,
            cancellationToken);

        return Ok(device);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        await _deviceService.DeleteAsync(
            id,
            cancellationToken);

        return NoContent();
    }
}
