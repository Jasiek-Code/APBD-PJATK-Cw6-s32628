using ADONET_Example.DTOs;

namespace ADONET_Example.Services;

public interface IStudentService
{
    Task<IEnumerable<StudentDto>> GetAllAsync(string? firstName, string? lastName, CancellationToken cancellationToken = default);
    Task<StudentDetailsDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<StudentDetailsDto> AddAsync(CreateStudentDto dto, CancellationToken cancellationToken = default);
    Task RemoveAsync(int id, CancellationToken cancellationToken = default);
    Task UpdateAsync(int id, UpdateStudentDto dto, CancellationToken cancellationToken = default);
}