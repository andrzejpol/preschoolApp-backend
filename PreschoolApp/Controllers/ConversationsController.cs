using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PreschoolApp.Models;
using PreschoolApp.Requests;
using PreschoolApp.Services.Interfaces;
using PreschoolApp.Tools;

namespace PreschoolApp.Controllers;

// Admins have no access on purpose: parents write here about health and family matters.
[ApiController]
[Authorize(Roles = Roles.Parent + "," + Roles.Teacher)]
[Route("api/conversations")]
public class ConversationsController : ControllerBase
{
    private readonly IConversationService _conversationService;

    public ConversationsController(IConversationService conversationService)
    {
        _conversationService = conversationService;
    }

    [HttpGet]
    public async Task<IActionResult> GetConversations() =>
        Ok(await _conversationService.GetConversationsAsync(User.GetUserId()));

    [HttpGet("unread")]
    public async Task<IActionResult> CountUnread() =>
        Ok(new { count = await _conversationService.CountUnreadAsync(User.GetUserId()) });

    [HttpGet("{childId:int}/messages")]
    public async Task<IActionResult> GetMessages(int childId, [FromQuery] int? before)
    {
        var messages = await _conversationService.GetMessagesAsync(User.GetUserId(), childId, before);
        return messages == null ? NotFound() : Ok(messages);
    }

    [HttpPost("{childId:int}/messages")]
    public async Task<IActionResult> Send(int childId, [FromBody] MessageRequest request)
    {
        var message = await _conversationService.SendAsync(User.GetUserId(), childId, request.Content);
        return message == null ? NotFound() : StatusCode(StatusCodes.Status201Created, message);
    }

    [HttpPut("{childId:int}/read")]
    public async Task<IActionResult> MarkAsRead(int childId, [FromBody] MarkAsReadRequest request)
    {
        var marked = await _conversationService.MarkAsReadAsync(
            User.GetUserId(), childId, request.LastMessageId!.Value);
        return marked ? NoContent() : NotFound();
    }
}
