namespace ADONET_Example.DTOs;

public class StudentDetailsDto
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string Pesel { get; set; } = string.Empty;
    public IEnumerable<StudentCourseDto> Courses { get; set; } = [];
}