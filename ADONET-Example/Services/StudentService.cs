using System.Data;
using System.Text;
using ADONET_Example.DTOs;
using ADONET_Example.Exceptions;
using Microsoft.Data.SqlClient;

namespace ADONET_Example.Services;

public class StudentService(IConfiguration configuration) : IStudentService
{
    public async Task<IEnumerable<StudentDto>> GetAllAsync(string? firstName, string? lastName, CancellationToken cancellationToken)
    {
        var result = new List<StudentDto>();
        
        var sqlCommand = new StringBuilder("""
                                           select Id, FirstName, LastName, Pesel, Phone, Email 
                                           from student
                                           """);
        var conditions = new List<string>();
        var parameters = new List<SqlParameter>();

        if (firstName is not null)
        {
            conditions.Add("FirstName = @FirstName");
            parameters.Add(new SqlParameter("@FirstName", firstName));
        }

        if (lastName is not null)
        {
            conditions.Add("LastName = @LastName");
            parameters.Add(new SqlParameter("@LastName", lastName));
        }

        if (parameters.Count > 0)
        {
            sqlCommand.Append(" WHERE ");
            sqlCommand.Append(string.Join(" AND ", conditions));
        }
        
        await using var connection = new SqlConnection(configuration.GetConnectionString("Default"));
        await using var command = new SqlCommand();

        command.Connection = connection;
        command.CommandText = sqlCommand.ToString();
        command.Parameters.AddRange(parameters.ToArray());

        await connection.OpenAsync(cancellationToken);
        
        var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            result.Add(new StudentDto
            {
                Id = reader.GetInt32(0),
                FirstName = reader.GetString(1),
                LastName = reader.GetString(2),
                Pesel = reader.GetString(3),
                Phone = await reader.IsDBNullAsync(4, cancellationToken) ? null : reader.GetString(4),
                Email = await reader.IsDBNullAsync(5, cancellationToken) ? null : reader.GetString(5),
            });
        }
        
        return result;
    }

    public async Task<StudentDetailsDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        StudentDetailsDto? result = null;
        List<StudentCourseDto> studentCourses = [];
        
        const string sqlCommand = """
                                  select s.Id, s.FirstName, s.LastName, s.Pesel, s.Phone, s.Email, c.Id, c.Name, sc.Grade
                                  from student s
                                  left join studentcourse sc on s.Id = sc.StudentId
                                  left join course c on sc.CourseId = c.Id
                                  where s.Id = @Id
                                  """;
        
        await using var connection = new SqlConnection(configuration.GetConnectionString("Default"));
        await using var command = new SqlCommand();
        
        command.Connection = connection;
        command.CommandText = sqlCommand;
        command.Parameters.AddWithValue("@Id", id);

        await connection.OpenAsync(cancellationToken);

        var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            result ??= new StudentDetailsDto
            {
                Id = reader.GetInt32(0),
                FirstName = reader.GetString(1),
                LastName = reader.GetString(2),
                Pesel = reader.GetString(3),
                Phone = reader.IsDBNull(4) ? null : reader.GetString(4),
                Email = reader.IsDBNull(5) ? null : reader.GetString(5),
            };

            if (!reader.IsDBNull(6))
            {
                studentCourses.Add(MapCourse(reader));
            }
        }

        if (result is null)
        {
            throw new NotFoundException($"Student with id {id} not found");
        }
        
        result.Courses = studentCourses;
        return result;

        StudentCourseDto MapCourse(SqlDataReader r) => new() { Id = r.GetInt32(6), Name = r.GetString(7), Grade = r.IsDBNull(8) ? null : (double)r.GetDecimal(8) };
    }

    public async Task<StudentDetailsDto> AddAsync(CreateStudentDto dto, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(configuration.GetConnectionString("Default"));
        await using var command = new SqlCommand();
        
        await connection.OpenAsync(cancellationToken);
        
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        command.Connection = connection;
        command.Transaction = (SqlTransaction)transaction;

        try
        {
            List<(int, string)> courses = [];

            command.CommandText = "select id, name from course where id = @Id";
            foreach (var courseId in dto.Courses ?? [])
            {
                command.Parameters.AddWithValue("@Id", courseId);
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                if (!await reader.ReadAsync(cancellationToken))
                {
                    throw new NotFoundException($"Course with id {courseId} not found");
                }

                courses.Add((reader.GetInt32(0), reader.GetString(1)));

                command.Parameters.Clear();
            }

            command.CommandText = "select 1 from student where pesel = @Pesel";
            command.Parameters.AddWithValue("@Pesel", dto.Pesel);
            var studentExists = await command.ExecuteScalarAsync(cancellationToken);

            if (studentExists is not null)
            {
                throw new ConflictException($"Student with pesel {dto.Pesel} already exists");
            }

            command.Parameters.Clear();

            command.CommandText = """
                                  insert into student (firstname, lastname, pesel, phone, email)
                                  output inserted.Id
                                  values (@FirstName, @LastName, @Pesel, @Phone, @Email)
                                  """;

            command.Parameters.AddWithValue("@FirstName", dto.FirstName);
            command.Parameters.AddWithValue("@LastName", dto.LastName);
            command.Parameters.AddWithValue("@Pesel", dto.Pesel);
            command.Parameters.AddWithValue("@Phone", dto.Phone);
            command.Parameters.AddWithValue("@Email", dto.Email);

            var studentId = await command.ExecuteScalarAsync(cancellationToken);
            command.Parameters.Clear();

            command.CommandText = """
                                  insert into studentcourse (StudentId, CourseId, Grade)
                                  values (@StudentId, @CourseId, null)
                                  """;

            foreach (var course in courses)
            {
                command.Parameters.AddWithValue("@StudentId", studentId);
                command.Parameters.AddWithValue("@CourseId", course.Item1);
                await command.ExecuteNonQueryAsync(cancellationToken);

                command.Parameters.Clear();
            }

            await transaction.CommitAsync(cancellationToken);

            return new StudentDetailsDto
            {
                Id = (int)studentId!,
                FirstName = dto.FirstName,
                LastName = dto.LastName,
                Pesel = dto.Pesel,
                Phone = dto.Phone,
                Email = dto.Email,
                Courses = courses.Select(e => new StudentCourseDto
                {
                    Id = e.Item1,
                    Name = e.Item2,
                    Grade = null
                })
            };
        }
        catch (Exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task RemoveAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(configuration.GetConnectionString("Default"));
        await using var command = new SqlCommand();
        
        command.Connection = connection;
        
        await connection.OpenAsync(cancellationToken);
        
        command.CommandText = "select 1 from student where id = @Id";
        command.Parameters.AddWithValue("@Id", id);

        var exists = await command.ExecuteScalarAsync(cancellationToken);
        
        if (exists is null)
        {
            throw new NotFoundException($"Student with id {id} not found");
        }
        command.Parameters.Clear();
        

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        command.Transaction = (SqlTransaction)transaction;

        try
        {
            command.CommandText = "delete from studentcourse where StudentId = @StudentId";
            command.Parameters.AddWithValue("@StudentId", id);
            await command.ExecuteNonQueryAsync(cancellationToken);
            
            command.Parameters.Clear();
            
            command.CommandText = "delete from student where id = @Id";
            command.Parameters.AddWithValue("@Id", id);
            await command.ExecuteNonQueryAsync(cancellationToken);
            
            await transaction.CommitAsync(cancellationToken);
        }
        catch (Exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task UpdateAsync(int id, UpdateStudentDto dto, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(configuration.GetConnectionString("Default"));
        await using var command = new SqlCommand();
        
        command.Connection = connection;
        await connection.OpenAsync(cancellationToken);
        
        command.CommandText = "select 1 from student where id = @Id";
        command.Parameters.AddWithValue("@Id", id);

        var exists = await command.ExecuteScalarAsync(cancellationToken);
        if (exists is null)
        {
            throw new NotFoundException($"Student with id {id} not found");
        }
        
        command.Parameters.Clear();
        
        command.CommandText = """
                              update student set
                              firstname = @FirstName,
                              lastname = @LastName,
                              pesel = @Pesel,
                              phone = @Phone,
                              email = @Email
                              where id = @Id
                              """;
        
        command.Parameters.AddWithValue("@FirstName", dto.FirstName);
        command.Parameters.AddWithValue("@LastName", dto.LastName);
        command.Parameters.AddWithValue("@Pesel", dto.Pesel);
        command.Parameters.AddWithValue("@Phone", dto.Phone);
        command.Parameters.AddWithValue("@Email", dto.Email);
        command.Parameters.AddWithValue("@Id", id);
        
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}