using APBD_PJATK_Cw6_s33464.DTOs;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace APBD_PJATK_Cw6_s33464.Repositories;

public class AppointmentsRepository : IAppointmentsRepository
{
    private readonly string _connectionString;

    public AppointmentsRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException(
            "Brak ConnectionString 'DefaultConnection' w konfiguracji!");
    }
    
    public async Task<IEnumerable<AppointmentListDto>> GetAppointmentsAsync(string? status, string? patientLastName)
    {
        var result = new List<AppointmentListDto>();
        await using var connection = new SqlConnection( _connectionString);
        await connection.OpenAsync();
        
        var sql = @"
            SELECT a.IdAppointment, a.AppointmentDate, a.Status, a.Reason, 
                   p.FirstName + ' ' + p.LastName AS PatientFullName, p.Email AS PatientEmail
            FROM dbo.Appointments a
            JOIN dbo.Patients p ON p.IdPatient = a.IdPatient
            WHERE (@Status IS NULL OR a.Status = @Status)
              AND (@PatientLastName IS NULL OR p.LastName = @PatientLastName)
            ORDER BY a.AppointmentDate;";
        
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Status", (object?)status ?? DBNull.Value);
        command.Parameters.AddWithValue("@PatientLastName",(object?)patientLastName ?? DBNull.Value);
        
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            result.Add(new AppointmentListDto
            {
                IdAppointment = reader.GetInt32(0),
                AppointmentDate = reader.GetDateTime(1),
                Status = reader.GetString(2),
                Reason = reader.GetString(3),
                PatientFullName = reader.GetString(4),
                PatientEmail = reader.GetString(5)
            });
        }
        return result;
    }

public async Task<AppointmentDetailsDto?> GetAppointmentByIdAsync(int id)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        var sql = @"
            SELECT a.IdAppointment, a.AppointmentDate, a.Status, a.Reason, a.InternalNotes, a.CreatedAt,
                   p.FirstName AS PatientFirstName, p.LastName AS PatientLastName, p.Email AS PatientEmail, p.Phone AS PatientPhone,
                   d.FirstName + ' ' + d.LastName AS DoctorFullName, d.LicenseNumber AS DoctorLicenseNumber
            FROM dbo.Appointments a
            JOIN dbo.Patients p ON a.IdPatient = p.IdPatient
            JOIN dbo.Doctors d ON a.IdDoctor = d.IdDoctor
            WHERE a.IdAppointment = @IdAppointment;";

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@IdAppointment", id);

        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;

        return new AppointmentDetailsDto
        {
            IdAppointment = reader.GetInt32(reader.GetOrdinal("IdAppointment")),
            AppointmentDate = reader.GetDateTime(reader.GetOrdinal("AppointmentDate")),
            Status = reader.GetString(reader.GetOrdinal("Status")),
            Reason = reader.GetString(reader.GetOrdinal("Reason")),
            InternalNotes = reader.IsDBNull(reader.GetOrdinal("InternalNotes")) ? string.Empty : reader.GetString(reader.GetOrdinal("InternalNotes")),
            CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            PatientFirstName = reader.GetString(reader.GetOrdinal("PatientFirstName")),
            PatientLastName = reader.GetString(reader.GetOrdinal("PatientLastName")),
            PatientEmail = reader.GetString(reader.GetOrdinal("PatientEmail")),
            PatientPhone = reader.IsDBNull(reader.GetOrdinal("PatientPhone")) ? string.Empty : reader.GetString(reader.GetOrdinal("PatientPhone")),
            DoctorFullName = reader.GetString(reader.GetOrdinal("DoctorFullName")),
            DoctorLicenseNumber = reader.GetString(reader.GetOrdinal("DoctorLicenseNumber"))
        };
    }

    public async Task<int> CreateAppointmentAsync(CreateAppointmentRequestDto request)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        var sql = @"
            INSERT INTO Appointments (IdPatient, IdDoctor, AppointmentDate, Reason, Status, CreatedAt)
            VALUES (@IdPatient, @IdDoctor, @AppointmentDate, @Reason, 'Scheduled', GETDATE());
            SELECT CAST(SCOPE_IDENTITY() as int);";

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@IdPatient", request.IdPatient);
        command.Parameters.AddWithValue("@IdDoctor", request.IdDoctor);
        command.Parameters.AddWithValue("@AppointmentDate", request.AppointmentDate);
        command.Parameters.AddWithValue("@Reason", request.Reason);

        return (int)await command.ExecuteScalarAsync();
    }

    public async Task<bool> UpdateAppointmentAsync(int id, UpdateAppointmentRequestDto request)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        var sql = @"
            UPDATE Appointments 
            SET IdPatient = @IdPatient, IdDoctor = @IdDoctor, AppointmentDate = @AppointmentDate, 
                Status = @Status, Reason = @Reason, InternalNotes = @InternalNotes
            WHERE IdAppointment = @Id";

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", id);
        command.Parameters.AddWithValue("@IdPatient", request.IdPatient);
        command.Parameters.AddWithValue("@IdDoctor", request.IdDoctor);
        command.Parameters.AddWithValue("@AppointmentDate", request.AppointmentDate);
        command.Parameters.AddWithValue("@Status", request.Status);
        command.Parameters.AddWithValue("@Reason", request.Reason);
        command.Parameters.AddWithValue("@InternalNotes", string.IsNullOrEmpty(request.InternalNotes) ? DBNull.Value : request.InternalNotes);

        var affectedRows = await command.ExecuteNonQueryAsync();
        return affectedRows > 0;
    }

    public async Task<bool> DeleteAppointmentAsync(int id)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        var sql = "DELETE FROM Appointments WHERE IdAppointment = @Id";
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", id);

        var affectedRows = await command.ExecuteNonQueryAsync();
        return affectedRows > 0;
    }

    public async Task<bool> IsDoctorAvailableAsync(int idDoctor, DateTime date, int? excludeAppointmentId = null)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        var sql = "SELECT COUNT(1) FROM Appointments WHERE IdDoctor = @IdDoctor AND AppointmentDate = @Date";
        if (excludeAppointmentId.HasValue) sql += " AND IdAppointment <> @IdExclude";

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@IdDoctor", idDoctor);
        command.Parameters.AddWithValue("@Date", date);
        if (excludeAppointmentId.HasValue) command.Parameters.AddWithValue("@IdExclude", excludeAppointmentId.Value);

        return (int)await command.ExecuteScalarAsync() == 0;
    }

    public async Task<string?> GetAppointmentStatusAsync(int id)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        var sql = "SELECT Status FROM Appointments WHERE IdAppointment = @Id";
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", id);

        var result = await command.ExecuteScalarAsync();
        return result?.ToString();
    }
}