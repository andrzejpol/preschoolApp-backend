using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PreschoolApp.DTO;
using PreschoolApp.Models;
using PreschoolApp.Requests;
using PreschoolApp.Services.Interfaces;
using PreschoolApp.Tools;

namespace PreschoolApp.Controllers;

// The logged-in parent's own children. Staff use StudentsController.
[ApiController]
[Authorize(Roles = Roles.Parent)]
[Route("api/children")]
public class ChildrenController : ControllerBase
{
    private readonly IStudentService _studentService;
    private readonly IAbsenceService _absenceService;

    public ChildrenController(IStudentService studentService, IAbsenceService absenceService)
    {
        _studentService = studentService;
        _absenceService = absenceService;
    }

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    [HttpGet]
    public async Task<IActionResult> GetMyChildren()
    {
        var children = await _studentService.GetStudentsOfParentAsync(User.GetUserId());
        var absences = await _absenceService.GetAbsencesOfParentAsync(User.GetUserId(), Today);
        return Ok(children.Select(child => MyChildResponse.From(child, absences[child.StudentId])));
    }

    [HttpPost]
    public async Task<IActionResult> AddChild([FromBody] ChildRequest request)
    {
        var child = await _studentService.AddStudentAsync(
            request.ToStudent(User.GetUserId(), Student.EnrollmentStatus.Pending));
        return StatusCode(StatusCodes.Status201Created, MyChildResponse.From(child, []));
    }

    [HttpPut("{id}/absences/{date}")]
    public async Task<IActionResult> ReportAbsence(int id, DateOnly date)
    {
        if (date < Today) return PastDay();
        return await _absenceService.ReportAsync(User.GetUserId(), id, date) ? NoContent() : NotFound();
    }

    [HttpDelete("{id}/absences/{date}")]
    public async Task<IActionResult> WithdrawAbsence(int id, DateOnly date)
    {
        if (date < Today) return PastDay();
        return await _absenceService.WithdrawAsync(User.GetUserId(), id, date) ? NoContent() : NotFound();
    }

    private BadRequestObjectResult PastDay() => BadRequest(new { message = "Past days cannot be changed." });
}
