using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PreschoolApp.Models;
using PreschoolApp.Requests;
using PreschoolApp.Services.Interfaces;
using PreschoolApp.Tools;

namespace PreschoolApp.Controllers;

[ApiController]
[Authorize(Roles = Roles.Staff)]
[Route("api/attendance")]
public class AttendanceController : ControllerBase
{
    private readonly IAttendanceService _attendanceService;

    public AttendanceController(IAttendanceService attendanceService)
    {
        _attendanceService = attendanceService;
    }

    private int? TeacherId => User.IsInRole(Roles.Admin) ? null : User.GetUserId();

    [HttpGet("{date}")]
    public async Task<IActionResult> GetAttendance(DateOnly date) =>
        Ok(await _attendanceService.GetAttendanceAsync(date, TeacherId));

    [HttpPut("{date}")]
    public async Task<IActionResult> SetAttendance(DateOnly date, [FromBody] List<AttendanceRequest> request)
    {
        if (date > DateOnly.FromDateTime(DateTime.Today))
        {
            return BadRequest(new { message = "Attendance cannot be marked in advance." });
        }

        var presence = new Dictionary<int, bool>();
        foreach (var entry in request) presence[entry.ChildId!.Value] = entry.IsPresent!.Value;

        var saved = await _attendanceService.SetAttendanceAsync(date, TeacherId, presence);
        return saved ? NoContent() : BadRequest(new { message = "One of the children is not in your groups." });
    }
}
