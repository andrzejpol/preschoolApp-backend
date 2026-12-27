using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PreschoolApp.DTO;
using PreschoolApp.Models;
using PreschoolApp.Requests;
using PreschoolApp.Services.Interfaces;
using PreschoolApp.Tools;

namespace PreschoolApp.Controllers;

[ApiController]
[Authorize(Roles = Roles.Staff)]
[Route("api/students")]
public class StudentsController : ControllerBase
{
    private readonly IStudentService _studentService;
    private readonly IUserService _userService;

    public StudentsController(IStudentService studentService, IUserService userService)
    {
        _studentService = studentService;
        _userService = userService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllStudents()
    {
        var students = await _studentService.GetAllStudentsAsync();
        return Ok(students.Select(StudentResponse.From));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetStudent(int id)
    {
        var student = await _studentService.GetStudentByIdAsync(id);
        if (student == null) return NotFound();
        return Ok(StudentResponse.From(student));
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPost]
    public async Task<IActionResult> AddStudent([FromBody] StudentRequest request)
    {
        if (await _userService.GetUserAsync(request.ParentId!.Value) == null) return UnknownParent();

        var student = await _studentService.AddStudentAsync(request.ToStudent());
        return CreatedAtAction(nameof(GetStudent), new { id = student.StudentId }, StudentResponse.From(student));
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateStudent(int id, [FromBody] StudentRequest request)
    {
        if (await _userService.GetUserAsync(request.ParentId!.Value) == null) return UnknownParent();

        var success = await _studentService.UpdateStudentAsync(id, request.ToStudent());
        if (!success) return NotFound();
        return NoContent();
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteStudent(int id)
    {
        var success = await _studentService.DeleteStudentAsync(id);
        if (!success) return NotFound();
        return NoContent();
    }

    private BadRequestObjectResult UnknownParent() => BadRequest(new { message = "Parent not found." });
}
