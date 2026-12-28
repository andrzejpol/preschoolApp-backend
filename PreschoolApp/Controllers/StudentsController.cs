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
        return Ok(students.Where(CanSee).Select(StudentResponse.From));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetStudent(int id)
    {
        var student = await _studentService.GetStudentByIdAsync(id);
        if (student == null || !CanSee(student)) return NotFound();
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
    [HttpPut("{id}/status")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateStudentStatusRequest request)
    {
        var success = await _studentService.UpdateStatusAsync(id, request.Status!.Value);
        if (!success) return NotFound();
        return NoContent();
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPut("{id}/groups")]
    public async Task<IActionResult> SetGroups(int id, [FromBody] GroupIdsRequest request)
    {
        return await _studentService.SetGroupsAsync(id, request.GroupIds!) switch
        {
            SetGroupsResult.PersonNotFound => NotFound(),
            SetGroupsResult.GroupNotFound => BadRequest(new { message = "One of the groups does not exist." }),
            _ => NoContent()
        };
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteStudent(int id)
    {
        var success = await _studentService.DeleteStudentAsync(id);
        if (!success) return NotFound();
        return NoContent();
    }

    // Applications are for admins only; teachers see the children who were accepted.
    private bool CanSee(Student student) =>
        student.Status == Student.EnrollmentStatus.Approved || User.IsInRole(Roles.Admin);

    private BadRequestObjectResult UnknownParent() => BadRequest(new { message = "Parent not found." });
}
