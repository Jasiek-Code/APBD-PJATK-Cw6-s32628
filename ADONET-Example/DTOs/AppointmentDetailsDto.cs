using System;

namespace ADONET_Example.DTOs;

public class AppointmentDetailsDto : AppointmentListDto
{
    public string PatientPhone { get; set; } = string.Empty;
    public string DoctorFullName { get; set; } = string.Empty;
    public string DoctorLicenseNumber { get; set; } = string.Empty;
    public string SpecializationName { get; set; } = string.Empty;
    public string? InternalNotes { get; set; } 
    public DateTime CreatedAt { get; set; }
}