using APBD_PJATK_Cw6_s33464.DTOs;
using APBD_PJATK_Cw6_s33464.Exceptions;
using APBD_PJATK_Cw6_s33464.Services;
using Microsoft.AspNetCore.Mvc;

namespace APBD_PJATK_Cw6_s33464.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AppointmentsController(IAppointmentService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAppointments([FromQuery] string? status, [FromQuery] string? patientLastName, CancellationToken cancellationToken)
    {
        var result = await service.GetAppointmentsAsync(status, patientLastName, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{idAppointment}")]
    public async Task<IActionResult> GetAppointment([FromRoute] int idAppointment, CancellationToken cancellationToken)
    {
        try
        {
            var appointment = await service.GetAppointmentByIdAsync(idAppointment, cancellationToken);
            return Ok(appointment);
        }
        catch (NotFoundException ex)
        {
            return NotFound(new ErrorResponseDto { Message = ex.Message });
        }
    }

    [HttpPost]
    public async Task<IActionResult> CreateAppointment(CreateAppointmentRequestDto request, CancellationToken cancellationToken)
    {
        try
        {
            var newId = await service.CreateAppointmentAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetAppointment), new { idAppointment = newId }, null);
        }
        catch (BadRequestException ex)
        {
            return BadRequest(new ErrorResponseDto { Message = ex.Message });
        }
        catch (ConflictException ex)
        {
            return Conflict(new ErrorResponseDto { Message = ex.Message });
        }
    }

    [HttpPut("{idAppointment}")]
    public async Task<IActionResult> UpdateAppointment([FromRoute]int idAppointment, [FromBody]UpdateAppointmentRequestDto request, CancellationToken cancellationToken)
    {
        try
        {
            await service.UpdateAppointmentAsync(idAppointment, request, cancellationToken);
            return Ok();
        }
        catch (NotFoundException ex)
        {
            return NotFound(new ErrorResponseDto { Message = ex.Message });
        }
        catch (BadRequestException ex)
        {
            return BadRequest(new ErrorResponseDto { Message = ex.Message });
        }
        catch (ConflictException ex)
        {
            return Conflict(new ErrorResponseDto { Message = ex.Message });
        }
    }

    [HttpDelete("{idAppointment}")]
    public async Task<IActionResult> DeleteAppointment(int idAppointment, CancellationToken cancellationToken)
    {
        try
        {
            await service.DeleteAppointmentAsync(idAppointment, cancellationToken);
            return NoContent();
        }
        catch (NotFoundException ex)
        {
            return NotFound(new ErrorResponseDto { Message = ex.Message });
        }
        catch (ConflictException ex)
        {
            return Conflict(new ErrorResponseDto { Message = ex.Message });
        }
    }
}