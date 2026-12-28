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

    public ChildrenController(IStudentService studentService)
    {
        _studentService = studentService;
    }

    [HttpGet]
    public async Task<IActionResult> GetMyChildren()
    {
        var children = await _studentService.GetStudentsOfParentAsync(User.GetUserId());
        return Ok(children.Select(ChildResponse.From));
    }

    [HttpPost]
    public async Task<IActionResult> AddChild([FromBody] ChildRequest request)
    {
        var child = await _studentService.AddStudentAsync(
            request.ToStudent(User.GetUserId(), Student.EnrollmentStatus.Pending));
        return StatusCode(StatusCodes.Status201Created, ChildResponse.From(child));
    }
}
