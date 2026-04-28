using APBD_PJATK_Cw6_s33464.DTOs;
using APBD_PJATK_Cw6_s33464.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace APBD_PJATK_Cw6_s33464.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AppointmentsController : ControllerBase
{
    private readonly IAppointmentsRepository _repository;

    public AppointmentsController(IAppointmentsRepository repository)
    {
        _repository = repository;
    }

    [HttpGet]
    public async Task<IActionResult> GetAppointments([FromQuery] string? status,
        [FromQuery] string? patientLastName)
    {
        var result = await _repository.GetAppointmentsAsync(status, patientLastName);
        return Ok(result);
    }

    [HttpGet("{idAppointment}")]
    public async Task<IActionResult> GetAppointment(int idAppointment)
    {
        var appointment = await _repository.GetAppointmentByIdAsync(idAppointment);
        if  (appointment == null) 
            return NotFound(new ErrorResponseDto { Message = "Appointment not found" });
        return Ok(appointment);
    }

    [HttpPost]
    public async Task<IActionResult> CreateAppointment([FromBody] CreateAppointmentRequestDto request)
    {
        if (request.AppointmentDate < DateTime.Now)
            return BadRequest(new ErrorResponseDto { Message = "Termin wizyty nie może być w przeszłości." });

        if (!await _repository.IsDoctorAvailableAsync(request.IdDoctor, request.AppointmentDate))
            return Conflict(new ErrorResponseDto { Message = "Lekarz ma już zaplanowaną wizytę w tym terminie." });

        try
        {
            var newId = await _repository.CreateAppointmentAsync(request);
            return CreatedAtAction(nameof(GetAppointment), new { idAppointment = newId }, null);
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            return BadRequest(new ErrorResponseDto { Message = "Podany pacjent lub lekarz nie istnieje." });
        }
    }
    [HttpPut("{idAppointment}")]
    public async Task<IActionResult> UpdateAppointment(int idAppointment, UpdateAppointmentRequestDto request)
    {
        var currentAppointment = await _repository.GetAppointmentByIdAsync(idAppointment);
        if (currentAppointment == null)
            return NotFound(new ErrorResponseDto { Message = "Wizyta o podanym ID nie istnieje." });

        if (currentAppointment.Status == "Completed" && currentAppointment.AppointmentDate != request.AppointmentDate)
            return Conflict(new ErrorResponseDto { Message = "Nie można zmienić terminu zakończonej wizyty." });

        if (!await _repository.IsDoctorAvailableAsync(request.IdDoctor, request.AppointmentDate, idAppointment))
            return Conflict(new ErrorResponseDto { Message = "Lekarz ma już zaplanowaną wizytę w tym terminie." });

        try
        {
            await _repository.UpdateAppointmentAsync(idAppointment, request);
            return Ok();
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            return BadRequest(new ErrorResponseDto { Message = "Podany pacjent lub lekarz nie istnieje." });
        }
    }

    [HttpDelete("{idAppointment}")]
    public async Task<IActionResult> DeleteAppointment(int idAppointment)
    {
        var currentStatus = await _repository.GetAppointmentStatusAsync(idAppointment);
        
        if (currentStatus == null)
            return NotFound(new ErrorResponseDto { Message = "Wizyta o podanym ID nie istnieje." });

        if (currentStatus == "Completed")
            return Conflict(new ErrorResponseDto { Message = "Nie można usunąć zakończonej wizyty." });

        await _repository.DeleteAppointmentAsync(idAppointment);
        
        return NoContent();
    }
}