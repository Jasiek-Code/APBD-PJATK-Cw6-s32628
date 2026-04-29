using System.Data;
using ADONET_Example.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace ADONET_Example.Controllers;

    [Route("api/[controller]")]
    [ApiController]
    public class AppointmentsController : ControllerBase
    {
        private readonly string _connectionString;

        public AppointmentsController(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection") 
                ?? throw new InvalidOperationException("Nie ma connection stringa.");
        }
        
        [HttpGet]
        public async Task<IActionResult> GetAppointments([FromQuery] string? status, [FromQuery] string? patientLastName)
        {
            var appointments = new List<AppointmentListDto>();

            await using var connection = new SqlConnection(_connectionString);
            await using var command = new SqlCommand(@"
                SELECT 
                    a.IdAppointment, 
                    a.AppointmentDate, 
                    a.Status, 
                    a.Reason, 
                    p.FirstName + N' ' + p.LastName AS PatientFullName, 
                    p.Email AS PatientEmail
                FROM dbo.Appointments a
                JOIN dbo.Patients p ON p.IdPatient = a.IdPatient
                WHERE (@Status IS NULL OR a.Status = @Status)
                  AND (@PatientLastName IS NULL OR p.LastName = @PatientLastName)
                ORDER BY a.AppointmentDate;
            ", connection);

            command.Parameters.Add("@Status", SqlDbType.NVarChar).Value = (object?)status ?? DBNull.Value;
            command.Parameters.Add("@PatientLastName", SqlDbType.NVarChar).Value = (object?)patientLastName ?? DBNull.Value;

            await connection.OpenAsync();
            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                appointments.Add(new AppointmentListDto
                {
                    IdAppointment = reader.GetInt32(reader.GetOrdinal("IdAppointment")),
                    AppointmentDate = reader.GetDateTime(reader.GetOrdinal("AppointmentDate")),
                    Status = reader.GetString(reader.GetOrdinal("Status")),
                    Reason = reader.GetString(reader.GetOrdinal("Reason")),
                    PatientFullName = reader.GetString(reader.GetOrdinal("PatientFullName")),
                    PatientEmail = reader.GetString(reader.GetOrdinal("PatientEmail"))
                });
            }

            return Ok(appointments);
        }
        
        [HttpGet("{idAppointment:int}")]
        public async Task<IActionResult> GetAppointment(int idAppointment)
        {
            await using var connection = new SqlConnection(_connectionString);
            await using var command = new SqlCommand(@"
                SELECT 
                    a.IdAppointment, 
                    a.AppointmentDate, 
                    a.Status, 
                    a.Reason, 
                    a.InternalNotes, 
                    a.CreatedAt,
                    p.FirstName + N' ' + p.LastName AS PatientFullName, 
                    p.Email AS PatientEmail, 
                    p.PhoneNumber AS PatientPhone,
                    d.FirstName + N' ' + d.LastName AS DoctorFullName, 
                    d.LicenseNumber AS DoctorLicenseNumber,
                    s.Name AS SpecializationName
                FROM dbo.Appointments a
                JOIN dbo.Patients p ON p.IdPatient = a.IdPatient
                JOIN dbo.Doctors d ON d.IdDoctor = a.IdDoctor
                JOIN dbo.Specializations s ON d.IdSpecialization = s.IdSpecialization
                WHERE a.IdAppointment = @IdAppointment;
            ", connection);

            command.Parameters.Add("@IdAppointment", SqlDbType.Int).Value = idAppointment;

            await connection.OpenAsync();
            await using var reader = await command.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
            {
                return NotFound(new ErrorResponseDto { Message = "Nie znaleziono wizyty o podanym ID." });
            }

            var appointmentDetails = new AppointmentDetailsDto
            {
                IdAppointment = reader.GetInt32(reader.GetOrdinal("IdAppointment")),
                AppointmentDate = reader.GetDateTime(reader.GetOrdinal("AppointmentDate")),
                Status = reader.GetString(reader.GetOrdinal("Status")),
                Reason = reader.GetString(reader.GetOrdinal("Reason")),
                PatientFullName = reader.GetString(reader.GetOrdinal("PatientFullName")),
                PatientEmail = reader.GetString(reader.GetOrdinal("PatientEmail")),
                PatientPhone = reader.GetString(reader.GetOrdinal("PatientPhone")),
                DoctorFullName = reader.GetString(reader.GetOrdinal("DoctorFullName")),
                DoctorLicenseNumber = reader.GetString(reader.GetOrdinal("DoctorLicenseNumber")),
                SpecializationName = reader.GetString(reader.GetOrdinal("SpecializationName")),
                InternalNotes = reader.IsDBNull(reader.GetOrdinal("InternalNotes")) ? null : reader.GetString(reader.GetOrdinal("InternalNotes")),
                CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt"))
            };

            return Ok(appointmentDetails);
        }
        
        [HttpPost]
        public async Task<IActionResult> CreateAppointment([FromBody] CreateAppointmentRequestDto request)
        {
            if (request.AppointmentDate < DateTime.Now)
            {
                return BadRequest(new ErrorResponseDto { Message = "Termin wizyty nie może być w przeszłości." });
            }

            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            await using var checkConflictCmd = new SqlCommand(@"
                SELECT COUNT(1) FROM dbo.Appointments 
                WHERE IdDoctor = @IdDoctor AND AppointmentDate = @AppointmentDate AND Status != 'Cancelled';
            ", connection);
            
            checkConflictCmd.Parameters.Add("@IdDoctor", SqlDbType.Int).Value = request.IdDoctor;
            checkConflictCmd.Parameters.Add("@AppointmentDate", SqlDbType.DateTime2).Value = request.AppointmentDate;

            var conflictsCount = (int)(await checkConflictCmd.ExecuteScalarAsync() ?? 0);
            if (conflictsCount > 0)
            {
                return Conflict(new ErrorResponseDto { Message = "Lekarz ma już zaplanowaną wizytę w tym terminie." });
            }

            await using var insertCmd = new SqlCommand(@"
                INSERT INTO dbo.Appointments (IdPatient, IdDoctor, AppointmentDate, Status, Reason)
                OUTPUT INSERTED.IdAppointment
                VALUES (@IdPatient, @IdDoctor, @AppointmentDate, 'Scheduled', @Reason);
            ", connection);

            insertCmd.Parameters.Add("@IdPatient", SqlDbType.Int).Value = request.IdPatient;
            insertCmd.Parameters.Add("@IdDoctor", SqlDbType.Int).Value = request.IdDoctor;
            insertCmd.Parameters.Add("@AppointmentDate", SqlDbType.DateTime2).Value = request.AppointmentDate;
            insertCmd.Parameters.Add("@Reason", SqlDbType.NVarChar).Value = request.Reason;

            var newId = (int)(await insertCmd.ExecuteScalarAsync() ?? 0);

            return CreatedAtAction(nameof(GetAppointment), new { idAppointment = newId }, request);
        }
        
        [HttpPut("{idAppointment:int}")]
        public async Task<IActionResult> UpdateAppointment([FromRoute] int idAppointment, [FromBody] UpdateAppointmentRequestDto request)
        {
            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            await using var getCurrentCmd = new SqlCommand(@"
                SELECT Status, AppointmentDate 
                FROM dbo.Appointments 
                WHERE IdAppointment = @IdAppointment;
            ", connection);
            getCurrentCmd.Parameters.Add("@IdAppointment", SqlDbType.Int).Value = idAppointment;

            string currentStatus;
            DateTime currentDate;

            await using (var reader = await getCurrentCmd.ExecuteReaderAsync())
            {
                if (!await reader.ReadAsync())
                {
                    return NotFound(new ErrorResponseDto { Message = "Wizyta nie istnieje." });
                }
                
                currentStatus = reader.GetString(reader.GetOrdinal("Status"));
                currentDate = reader.GetDateTime(reader.GetOrdinal("AppointmentDate"));
            }

            if (currentStatus == "Completed")
            {
                return Conflict(new ErrorResponseDto { Message = "Nie można modyfikować wizyty o statusie Completed." });
            }

            if (currentDate != request.AppointmentDate) 
            {
                await using var checkConflictCmd = new SqlCommand(@"
                    SELECT COUNT(1) FROM dbo.Appointments 
                    WHERE IdDoctor = @IdDoctor 
                      AND AppointmentDate = @AppointmentDate 
                      AND Status != 'Cancelled' 
                      AND IdAppointment != @IdAppointment;
                ", connection);

                checkConflictCmd.Parameters.Add("@IdDoctor", SqlDbType.Int).Value = request.IdDoctor;
                checkConflictCmd.Parameters.Add("@AppointmentDate", SqlDbType.DateTime2).Value = request.AppointmentDate;
                checkConflictCmd.Parameters.Add("@IdAppointment", SqlDbType.Int).Value = idAppointment;

                var conflicts = (int)(await checkConflictCmd.ExecuteScalarAsync() ?? 0);
                if (conflicts > 0)
                {
                    return Conflict(new ErrorResponseDto { Message = "Lekarz ma już zaplanowaną wizytę w tym terminie." });
                }
            }

            await using var updateCmd = new SqlCommand(@"
                UPDATE dbo.Appointments
                SET 
                    IdPatient = @IdPatient,
                    IdDoctor = @IdDoctor,
                    AppointmentDate = @AppointmentDate,
                    Status = @Status,
                    Reason = @Reason,
                    InternalNotes = @InternalNotes
                WHERE IdAppointment = @IdAppointment;
            ", connection);

            updateCmd.Parameters.Add("@IdAppointment", SqlDbType.Int).Value = idAppointment;
            updateCmd.Parameters.Add("@IdPatient", SqlDbType.Int).Value = request.IdPatient;
            updateCmd.Parameters.Add("@IdDoctor", SqlDbType.Int).Value = request.IdDoctor;
            updateCmd.Parameters.Add("@AppointmentDate", SqlDbType.DateTime2).Value = request.AppointmentDate;
            updateCmd.Parameters.Add("@Status", SqlDbType.NVarChar).Value = request.Status;
            updateCmd.Parameters.Add("@Reason", SqlDbType.NVarChar).Value = request.Reason;
            
            updateCmd.Parameters.Add("@InternalNotes", SqlDbType.NVarChar).Value = 
                string.IsNullOrWhiteSpace(request.InternalNotes) ? DBNull.Value : request.InternalNotes;

            await updateCmd.ExecuteNonQueryAsync();

            return Ok();
        }
        
        [HttpDelete("{idAppointment:int}")]
        public async Task<IActionResult> DeleteAppointment([FromRoute] int idAppointment)
        {
            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            await using var getStatusCmd = new SqlCommand(@"
                SELECT Status 
                FROM dbo.Appointments 
                WHERE IdAppointment = @IdAppointment;
            ", connection);
            getStatusCmd.Parameters.Add("@IdAppointment", SqlDbType.Int).Value = idAppointment;

            var status = (string?)await getStatusCmd.ExecuteScalarAsync();

            if (status == null)
            {
                return NotFound(new ErrorResponseDto { Message = "Wizyta nie istnieje." });
            }

            if (status == "Completed")
            {
                return Conflict(new ErrorResponseDto { Message = "Nie można usunąć wizyty o statusie Completed." });
            }

            await using var deleteCmd = new SqlCommand(@"
                DELETE FROM dbo.Appointments 
                WHERE IdAppointment = @IdAppointment;
            ", connection);
            deleteCmd.Parameters.Add("@IdAppointment", SqlDbType.Int).Value = idAppointment;
            
            await deleteCmd.ExecuteNonQueryAsync();

            return NoContent();
        }
    }