using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PreschoolApp.DTO;
using PreschoolApp.Models;
using PreschoolApp.Requests;
using PreschoolApp.Services.Interfaces;
using PreschoolApp.Tools;

namespace PreschoolApp.Controllers;

[ApiController]
[Authorize(Roles = Roles.Everyone)]
[Route("api/events")]
public class EventsController : ControllerBase
{
    private readonly IEventService _eventService;

    public EventsController(IEventService eventService)
    {
        _eventService = eventService;
    }
    
    [HttpGet]
    public async Task<IActionResult> GetAllEvents()
    {
        var events = await _eventService.GetAllEventsAsync();
        return Ok(events.Select(EventResponse.From));
    }
    
    [HttpGet("{id}")]
    public async Task<IActionResult> GetEvent(int id)
    {
        var eventItem = await _eventService.GetEventByIdAsync(id);
        if (eventItem == null) return NotFound();
        return Ok(EventResponse.From(eventItem));
    }
    
    [Authorize(Roles = Roles.Staff)]
    [HttpPost]
    public async Task<IActionResult> CreateEvent([FromBody] EventRequest request)
    {
        var createdEvent = await _eventService.CreateEventAsync(request.ToEvent(User.GetUserId()));
        return CreatedAtAction(nameof(GetEvent), new { id = createdEvent.EventId }, EventResponse.From(createdEvent));
    }
    
    [Authorize(Roles = Roles.Staff)]
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateEvent(int id, [FromBody] EventRequest request)
    {
        var success = await _eventService.UpdateEventAsync(id, request.ToEvent(User.GetUserId()));
        if (!success) return NotFound();
        return NoContent();
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteEvent(int id)
    {
        var success = await _eventService.DeleteEventAsync(id);
        if (!success) return NotFound();
        return NoContent();
    }
}