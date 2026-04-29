using System;
using System.ComponentModel.DataAnnotations;

namespace ADONET_Example.DTOs;

public class CreateAppointmentRequestDto
{
    [Required]
    public int IdPatient { get; set; }
        
    [Required]
    public int IdDoctor { get; set; }
        
    [Required]
    public DateTime AppointmentDate { get; set; }
        
    [Required]
    [MaxLength(250, ErrorMessage = "Max 250 znaków")]
    public string Reason { get; set; } = string.Empty;
}