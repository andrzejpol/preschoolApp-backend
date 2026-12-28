using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PreschoolApp.Models;
using PreschoolApp.Requests;
using PreschoolApp.Services.Interfaces;

namespace PreschoolApp.Controllers;

[ApiController]
[Authorize(Roles = Roles.Admin)]
[Route("api/teachers")]
public class TeachersController : ControllerBase
{
    private readonly ITeacherService _teacherService;

    public TeachersController(ITeacherService teacherService)
    {
        _teacherService = teacherService;
    }

    [HttpGet]
    public async Task<IActionResult> GetTeachers() => Ok(await _teacherService.GetTeachersAsync());

    [HttpPut("{id}/groups")]
    public async Task<IActionResult> SetGroups(int id, [FromBody] TeacherGroupsRequest request)
    {
        return await _teacherService.SetGroupsAsync(id, request.GroupIds!) switch
        {
            SetGroupsResult.TeacherNotFound => NotFound(),
            SetGroupsResult.GroupNotFound => BadRequest(new { message = "One of the groups does not exist." }),
            _ => NoContent()
        };
    }
}
