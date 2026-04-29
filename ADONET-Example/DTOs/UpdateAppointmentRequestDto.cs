using System.ComponentModel.DataAnnotations;

namespace ADONET_Example.DTOs;

public class UpdateAppointmentRequestDto : CreateAppointmentRequestDto
{
    [Required]
    [MaxLength(30)]
    [RegularExpression("^(Scheduled|Completed|Cancelled)$", ErrorMessage = "Status musi być jednym z: Scheduled, Completed, Cancelled")]
    public string Status { get; set; } = string.Empty;

    [MaxLength(500, ErrorMessage = "Max 500 znaków.")]
    public string? InternalNotes { get; set; }
}