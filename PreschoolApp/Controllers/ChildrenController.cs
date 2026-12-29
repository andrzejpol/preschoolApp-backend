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
    // Keeps one request from filling the table by mistake; longer absences take several reports.
    private const int MaxDaysAtOnce = 62;

    private readonly IStudentService _studentService;
    private readonly IAbsenceService _absenceService;
    private readonly IChildCardService _childCardService;

    public ChildrenController(
        IStudentService studentService, IAbsenceService absenceService, IChildCardService childCardService)
    {
        _studentService = studentService;
        _absenceService = absenceService;
        _childCardService = childCardService;
    }

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    [HttpGet]
    public async Task<IActionResult> GetMyChildren()
    {
        var children = await _studentService.GetStudentsOfParentAsync(User.GetUserId());
        var absences = await _absenceService.GetAbsencesOfParentAsync(User.GetUserId(), Today);
        var withCard = await _childCardService.GetChildrenWithCardAsync(User.GetUserId());
        return Ok(children.Select(child =>
            MyChildResponse.From(child, absences[child.StudentId], withCard.Contains(child.StudentId))));
    }

    [HttpPost]
    public async Task<IActionResult> AddChild([FromBody] ChildRequest request)
    {
        var child = await _studentService.AddStudentAsync(
            request.ToStudent(User.GetUserId(), Student.EnrollmentStatus.Pending));
        return StatusCode(StatusCodes.Status201Created, MyChildResponse.From(child, [], false));
    }

    [HttpPut("{id}/absences")]
    public async Task<IActionResult> ReportAbsence(int id, [FromBody] AbsenceRequest request)
    {
        var (from, to) = (request.From!.Value, request.To!.Value);
        if (to.DayNumber - from.DayNumber >= MaxDaysAtOnce)
        {
            return BadRequest(new { message = $"Report up to {MaxDaysAtOnce} days at once." });
        }

        return await _absenceService.ReportAsync(User.GetUserId(), id, from, to) ? NoContent() : NotFound();
    }

    [HttpDelete("{id}/absences")]
    public async Task<IActionResult> WithdrawAbsence(int id, [FromQuery] AbsenceRequest request)
    {
        var withdrawn = await _absenceService.WithdrawAsync(
            User.GetUserId(), id, request.From!.Value, request.To!.Value);
        return withdrawn ? NoContent() : NotFound();
    }
}
