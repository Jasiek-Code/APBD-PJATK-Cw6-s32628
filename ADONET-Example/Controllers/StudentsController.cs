using ADONET_Example.DTOs;
using ADONET_Example.Exceptions;
using ADONET_Example.Services;
using Microsoft.AspNetCore.Mvc;

namespace ADONET_Example.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StudentsController(IStudentService service) : ControllerBase
{

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? firstName, 
        [FromQuery] string? lastName, 
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetAllAsync(firstName, lastName, cancellationToken));
    }
    
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetByIdAsync(
        [FromRoute] int id,
        CancellationToken cancellationToken = default
    )
    {
        try
        {
            return Ok(await service.GetByIdAsync(id, cancellationToken));
        }
        catch (NotFoundException e)
        {
            return NotFound(e.Message);
        }
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsync(
        [FromBody] CreateStudentDto dto,
        CancellationToken cancellationToken
    )
    {
        try
        {
            var newStudent = await service.AddAsync(dto, cancellationToken);
            return Created($"/api/students/{newStudent.Id}", newStudent);
        }
        catch (NotFoundException e)
        {
            return NotFound(e.Message);
        }
        catch (ConflictException e)
        {
            return Conflict(e.Message);
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteAsync(
        [FromRoute] int id,
        CancellationToken cancellationToken = default
    )
    {
        try
        {
            await service.RemoveAsync(id, cancellationToken);
            return NoContent();
        }
        catch (NotFoundException e)
        {
            return NotFound(e.Message);
        }
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateAsync(
        [FromRoute] int id,
        [FromBody] UpdateStudentDto dto,
        CancellationToken cancellationToken = default
    )
    {
        try
        {
            await service.UpdateAsync(id, dto, cancellationToken);
            return NoContent();
        }
        catch (NotFoundException e)
        {
            return NotFound(e.Message);
        }
    }
}