using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PreschoolApp.Models;
using PreschoolApp.Requests;
using PreschoolApp.Services.Interfaces;
using PreschoolApp.Tools;

namespace PreschoolApp.Controllers;

[ApiController]
[Authorize(Roles = Roles.Everyone)]
[Route("api/announcements")]
public class AnnouncementsController : ControllerBase
{
    private readonly IAnnouncementService _announcementService;

    public AnnouncementsController(IAnnouncementService announcementService)
    {
        _announcementService = announcementService;
    }

    private int? TeacherId => User.IsInRole(Roles.Admin) ? null : User.GetUserId();

    [HttpGet]
    public async Task<IActionResult> GetAnnouncements() => Ok(User.IsInRole(Roles.Parent)
        ? await _announcementService.GetForParentAsync(User.GetUserId())
        : await _announcementService.GetForStaffAsync(TeacherId));

    [HttpGet("unread")]
    [Authorize(Roles = Roles.TeacherOrParent)]
    public async Task<IActionResult> CountUnread() =>
        Ok(new { count = await _announcementService.CountUnreadAsync(User.GetUserId(), User.IsInRole(Roles.Teacher)) });

    [HttpGet("groups")]
    [Authorize(Roles = Roles.Staff)]
    public async Task<IActionResult> GetGroups() => Ok(await _announcementService.GetGroupsAsync(TeacherId));

    [HttpPost]
    [Authorize(Roles = Roles.Staff)]
    public async Task<IActionResult> Add([FromBody] AnnouncementRequest request)
    {
        var announcement = await _announcementService.AddAsync(User.GetUserId(), TeacherId, request);
        return announcement == null
            ? BadRequest(new { message = "You cannot write to this group." })
            : StatusCode(StatusCodes.Status201Created, announcement);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Staff)]
    public async Task<IActionResult> Delete(int id) =>
        await _announcementService.DeleteAsync(User.GetUserId(), TeacherId, id) ? NoContent() : NotFound();

    [HttpPut("{id:int}/read")]
    [Authorize(Roles = Roles.TeacherOrParent)]
    public async Task<IActionResult> MarkAsRead(int id) =>
        await _announcementService.MarkAsReadAsync(User.GetUserId(), User.IsInRole(Roles.Teacher), id) ? NoContent() : NotFound();
}
