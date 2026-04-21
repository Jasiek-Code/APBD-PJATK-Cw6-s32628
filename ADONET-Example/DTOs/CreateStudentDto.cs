using System.ComponentModel.DataAnnotations;

namespace ADONET_Example.DTOs;

public class CreateStudentDto
{
    [Required, MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;
    
    [Required, MaxLength(100)]
    public string LastName { get; set; } = string.Empty;
    
    [Length(11, 11)]
    public string Pesel { get; set; } = string.Empty;
    
    [MaxLength(100), RegularExpression("^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\\.[a-zA-Z]{2,}$")]
    public string? Email { get; set; }
    
    [MaxLength(9)]
    public string? Phone { get; set; }

    public IEnumerable<int>? Courses { get; set; }
}