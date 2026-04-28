using APBD_PJATK_Cw6_s33464.DTOs;

namespace APBD_PJATK_Cw6_s33464.Services;

public interface IAppointmentService
{
    Task<IEnumerable<AppointmentListDto>> GetAppointmentsAsync(string? status, string? patientLastName, CancellationToken cancellationToken = default);
    Task<AppointmentDetailsDto> GetAppointmentByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<int> CreateAppointmentAsync(CreateAppointmentRequestDto request, CancellationToken cancellationToken = default);
    Task<bool> UpdateAppointmentAsync(int id, UpdateAppointmentRequestDto request, CancellationToken cancellationToken = default);
    Task<bool> DeleteAppointmentAsync(int id, CancellationToken cancellationToken = default);
}