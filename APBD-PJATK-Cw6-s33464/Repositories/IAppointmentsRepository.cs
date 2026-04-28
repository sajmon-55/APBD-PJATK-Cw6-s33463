using APBD_PJATK_Cw6_s33464.DTOs;

namespace APBD_PJATK_Cw6_s33464.Repositories;

public interface IAppointmentsRepository
{
    Task<IEnumerable<AppointmentListDto>> GetAppointmentsAsync(string? status, string? patientLastName);
    Task<AppointmentDetailsDto>? GetAppointmentByIdAsync(int id);
    Task<int> CreateAppointmentAsync(CreateAppointmentRequestDto request);
    Task<bool> UpdateAppointmentAsync(int id, UpdateAppointmentRequestDto request);
    Task<bool> DeleteAppointmentAsync(int id);
    
    Task<bool> IsDoctorAvailableAsync(int idDoctor, DateTime date, int? excludeAppointmentId = null);
    Task<string?> GetAppointmentStatusAsync(int id);
}