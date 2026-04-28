using System.Data;
using System.Text;
using APBD_PJATK_Cw6_s33464.DTOs;
using APBD_PJATK_Cw6_s33464.Exceptions;
using Microsoft.Data.SqlClient;

namespace APBD_PJATK_Cw6_s33464.Services;

public class AppointmentService(IConfiguration configuration) : IAppointmentService
{
    public async Task<IEnumerable<AppointmentListDto>> GetAppointmentsAsync(string? status, string? patientLastName, CancellationToken cancellationToken = default)
    {
        var result = new List<AppointmentListDto>();
        
        var sqlCommand = new StringBuilder(@"
            SELECT a.IdAppointment, a.AppointmentDate, a.Status, a.Reason, 
                   p.FirstName + ' ' + p.LastName AS PatientFullName, p.Email AS PatientEmail
            FROM dbo.Appointments a
            JOIN dbo.Patients p ON p.IdPatient = a.IdPatient
        ");
        
        var conditions = new List<string>();
        var parameters = new List<SqlParameter>();

        if (status is not null)
        {
            conditions.Add("a.Status = @Status");
            parameters.Add(new SqlParameter("@Status", status));
        }

        if (patientLastName is not null)
        {
            conditions.Add("p.LastName = @PatientLastName");
            parameters.Add(new SqlParameter("@PatientLastName", patientLastName));
        }

        if (parameters.Count > 0)
        {
            sqlCommand.Append(" WHERE ");
            sqlCommand.Append(string.Join(" AND ", conditions));
        }
        
        sqlCommand.Append(" ORDER BY a.AppointmentDate;");

        await using var connection = new SqlConnection(configuration.GetConnectionString("DefaultConnection"));
        await using var command = new SqlCommand();

        command.Connection = connection;
        command.CommandText = sqlCommand.ToString();
        command.Parameters.AddRange(parameters.ToArray());

        await connection.OpenAsync(cancellationToken);
        
        var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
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

public async Task<AppointmentDetailsDto> GetAppointmentByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(configuration.GetConnectionString("DefaultConnection"));
        await using var command = new SqlCommand();

        command.Connection = connection;
        
        command.CommandText = @"
            SELECT a.IdAppointment, a.AppointmentDate, a.Status, a.Reason, a.InternalNotes, a.CreatedAt,
                   p.FirstName AS PatientFirstName, p.LastName AS PatientLastName, p.Email AS PatientEmail,
                   d.FirstName + ' ' + d.LastName AS DoctorFullName, d.LicenseNumber AS DoctorLicenseNumber
            FROM dbo.Appointments a
            JOIN dbo.Patients p ON a.IdPatient = p.IdPatient
            JOIN dbo.Doctors d ON a.IdDoctor = d.IdDoctor
            WHERE a.IdAppointment = @Id";
        
        command.Parameters.AddWithValue("@Id", id);

        await connection.OpenAsync(cancellationToken);
        var reader = await command.ExecuteReaderAsync(cancellationToken);

        if (!await reader.ReadAsync(cancellationToken))
        {
            throw new NotFoundException($"Wizyta o ID {id} nie istnieje.");
        }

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
            
            PatientPhone = "Brak numeru",
            
            DoctorFullName = reader.GetString(reader.GetOrdinal("DoctorFullName")),
            DoctorLicenseNumber = reader.GetString(reader.GetOrdinal("DoctorLicenseNumber"))
        };
    }

    public async Task<int> CreateAppointmentAsync(CreateAppointmentRequestDto request, CancellationToken cancellationToken = default)
    {
        if (request.AppointmentDate < DateTime.Now)
            throw new BadRequestException("Termin wizyty nie może być w przeszłości.");

        await using var connection = new SqlConnection(configuration.GetConnectionString("DefaultConnection"));
        await using var command = new SqlCommand();
        
        command.Connection = connection;
        await connection.OpenAsync(cancellationToken);

        command.CommandText = "SELECT 1 FROM Appointments WHERE IdDoctor = @IdDoctor AND AppointmentDate = @AppointmentDate";
        command.Parameters.AddWithValue("@IdDoctor", request.IdDoctor);
        command.Parameters.AddWithValue("@AppointmentDate", request.AppointmentDate);
        
        var exists = await command.ExecuteScalarAsync(cancellationToken);
        if (exists is not null)
            throw new ConflictException("Lekarz ma już zaplanowaną wizytę w tym terminie.");

        command.Parameters.Clear();

        try
        {
            command.CommandText = @"
                INSERT INTO Appointments (IdPatient, IdDoctor, AppointmentDate, Reason, Status, CreatedAt)
                OUTPUT INSERTED.IdAppointment
                VALUES (@IdPatient, @IdDoctor, @AppointmentDate, @Reason, 'Scheduled', GETDATE())";

            command.Parameters.AddWithValue("@IdPatient", request.IdPatient);
            command.Parameters.AddWithValue("@IdDoctor", request.IdDoctor);
            command.Parameters.AddWithValue("@AppointmentDate", request.AppointmentDate);
            command.Parameters.AddWithValue("@Reason", request.Reason);

            var newId = await command.ExecuteScalarAsync(cancellationToken);
            return (int)newId!;
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            throw new BadRequestException("Podany pacjent lub lekarz nie istnieje.");
        }
    }

    public async Task<bool> UpdateAppointmentAsync(int id, UpdateAppointmentRequestDto request, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(configuration.GetConnectionString("DefaultConnection"));
        await using var command = new SqlCommand();
        
        command.Connection = connection;
        await connection.OpenAsync(cancellationToken);

        command.CommandText = "SELECT Status, AppointmentDate FROM Appointments WHERE IdAppointment = @Id";
        command.Parameters.AddWithValue("@Id", id);
        
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            throw new NotFoundException($"Wizyta o ID {id} nie istnieje.");

        var currentStatus = reader.GetString(0);
        var currentDate = reader.GetDateTime(1);
        await reader.CloseAsync();

        if (currentStatus == "Completed" && currentDate != request.AppointmentDate)
            throw new ConflictException("Nie można zmienić terminu zakończonej wizyty.");

        command.Parameters.Clear();

        command.CommandText = "SELECT 1 FROM Appointments WHERE IdDoctor = @IdDoctor AND AppointmentDate = @AppointmentDate AND IdAppointment <> @Id";
        command.Parameters.AddWithValue("@IdDoctor", request.IdDoctor);
        command.Parameters.AddWithValue("@AppointmentDate", request.AppointmentDate);
        command.Parameters.AddWithValue("@Id", id);
        
        var exists = await command.ExecuteScalarAsync(cancellationToken);
        if (exists is not null)
            throw new ConflictException("Lekarz ma już zaplanowaną wizytę w tym terminie.");

        command.Parameters.Clear();

        try
        {
            command.CommandText = @"
                UPDATE Appointments 
                SET IdPatient = @IdPatient, IdDoctor = @IdDoctor, AppointmentDate = @AppointmentDate, 
                    Status = @Status, Reason = @Reason, InternalNotes = @InternalNotes
                WHERE IdAppointment = @Id";

            command.Parameters.AddWithValue("@Id", id);
            command.Parameters.AddWithValue("@IdPatient", request.IdPatient);
            command.Parameters.AddWithValue("@IdDoctor", request.IdDoctor);
            command.Parameters.AddWithValue("@AppointmentDate", request.AppointmentDate);
            command.Parameters.AddWithValue("@Status", request.Status);
            command.Parameters.AddWithValue("@Reason", request.Reason);
            command.Parameters.AddWithValue("@InternalNotes", string.IsNullOrEmpty(request.InternalNotes) ? DBNull.Value : request.InternalNotes);

            await command.ExecuteNonQueryAsync(cancellationToken);
            return true;
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            throw new BadRequestException("Podany pacjent lub lekarz nie istnieje.");
        }
    }

    public async Task<bool> DeleteAppointmentAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(configuration.GetConnectionString("DefaultConnection"));
        await using var command = new SqlCommand();
        
        command.Connection = connection;
        await connection.OpenAsync(cancellationToken);

        command.CommandText = "SELECT Status FROM Appointments WHERE IdAppointment = @Id";
        command.Parameters.AddWithValue("@Id", id);

        var status = await command.ExecuteScalarAsync(cancellationToken);
        
        if (status is null)
            throw new NotFoundException($"Wizyta o ID {id} nie istnieje.");

        if (status.ToString() == "Completed")
            throw new ConflictException("Nie można usunąć zakończonej wizyty.");

        command.Parameters.Clear();

        command.CommandText = "DELETE FROM Appointments WHERE IdAppointment = @Id";
        command.Parameters.AddWithValue("@Id", id);
        await command.ExecuteNonQueryAsync(cancellationToken);

        return true;
    }
}