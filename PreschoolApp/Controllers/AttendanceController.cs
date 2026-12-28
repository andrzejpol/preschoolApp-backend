namespace PreschoolApp.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PreschoolApp.DTO;
using PreschoolApp.Models;
using PreschoolApp.Requests;
using PreschoolApp.Services.Interfaces;

[ApiController]
[Authorize(Roles = Roles.Staff)]
[Route("api/attendance")]
public class AttendanceController : ControllerBase
{
    private readonly IAttendanceService _attendanceService;
    private readonly IStudentService _studentService;

    public AttendanceController(IAttendanceService attendanceService, IStudentService studentService)
    {
        _attendanceService = attendanceService;
        _studentService = studentService;
    }

    [HttpGet("{date}")]
    public async Task<IActionResult> GetAttendanceByDate([FromRoute] DateOnly date)
    {
        var attendances = await _attendanceService.GetAttendanceByDateAsync(date.ToDateTime(TimeOnly.MinValue));
        return Ok(attendances.Select(AttendanceResponse.From));
    }

    [HttpPost]
    public async Task<IActionResult> UpdateAttendance([FromBody] List<AttendanceRequest> request)
    {
        foreach (var childId in request.Select(a => a.ChildId!.Value).Distinct())
        {
            if (await _studentService.GetStudentByIdAsync(childId) is not { Status: Student.EnrollmentStatus.Approved })
            {
                return BadRequest(new { message = $"Student {childId} not found." });
            }
        }

        await _attendanceService.UpdateAttendanceAsync(request.Select(a => a.ToAttendance()).ToList());
        return NoContent();
    }
}
