using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PreschoolApp.Models;
using PreschoolApp.Requests;
using PreschoolApp.Services.Interfaces;
using PreschoolApp.Tools;

namespace PreschoolApp.Controllers;

[ApiController]
[Route("api")]
public class ChildCardsController : ControllerBase
{
    private readonly IChildCardService _childCardService;

    public ChildCardsController(IChildCardService childCardService)
    {
        _childCardService = childCardService;
    }

    [Authorize(Roles = Roles.Parent)]
    [HttpGet("children/{id}/card")]
    public async Task<IActionResult> GetMyChildCard(int id)
    {
        var card = await _childCardService.GetForParentAsync(User.GetUserId(), id);
        return card == null ? NotFound() : Ok(card);
    }

    [Authorize(Roles = Roles.Parent)]
    [HttpPut("children/{id}/card")]
    public async Task<IActionResult> SaveCard(int id, [FromBody] ChildCardRequest request) =>
        await _childCardService.SaveAsync(User.GetUserId(), id, request) ? NoContent() : NotFound();

    // Teachers see every accepted child, but health and contact details only in their own groups.
    [Authorize(Roles = Roles.Staff)]
    [HttpGet("students/{id}/card")]
    public async Task<IActionResult> GetStudentCard(int id)
    {
        var card = await _childCardService.GetAsync(id);
        if (card == null) return NotFound();

        var canRead = User.IsInRole(Roles.Admin) || await _childCardService.IsInGroupOfAsync(User.GetUserId(), id);
        return canRead ? Ok(card) : Forbid();
    }
}
