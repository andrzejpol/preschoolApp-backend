using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PreschoolApp.DTO;
using PreschoolApp.Models;
using PreschoolApp.Requests;
using PreschoolApp.Services.Interfaces;

namespace PreschoolApp.Controllers
{
    [ApiController]
    [Authorize(Roles = Roles.Everyone)]
    [Route("api/groups")]
    public class GroupsController : ControllerBase
    {
        private readonly IGroupService _groupService;

        public GroupsController(IGroupService groupService)
        {
            _groupService = groupService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllGroups()
        {
            var groups = await _groupService.GetAllGroupsAsync();
            return Ok(groups.Select(GroupResponse.From));
        }
        
        [HttpGet("{id}")]
        public async Task<IActionResult> GetGroup(int id)
        {
            try
            {
                var groupItem = await _groupService.GetGroupByIdAsync(id);
                return Ok(GroupResponse.From(groupItem));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An unexpected error occurred.", details = ex.Message });
            }
        }
        
        [Authorize(Roles = Roles.Admin)]
        [HttpPost]
        public async Task<IActionResult> CreateGroup([FromBody] GroupRequest groupRequest)
        {
            var group = new Group
            {
                Name = groupRequest.GroupName,
                CreatedAt = DateTime.UtcNow,
                TeacherGroups = new List<TeacherGroup>(),
                StudentGroups = new List<StudentGroup>()
            };
            
            var createdGroup = await _groupService.CreateGroupAsync(group);
            return Ok(GroupResponse.From(createdGroup));
        }

        [Authorize(Roles = Roles.Admin)]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateGroup(int id, [FromBody] GroupRequest groupRequest)
        {
            var success = await _groupService.UpdateGroupAsync(id, new Group { Name = groupRequest.GroupName });
            if (!success) return NotFound();
            return NoContent();
        }

        [Authorize(Roles = Roles.Admin)]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteGroup(int id)
        {
            var success = await _groupService.DeleteGroupAsync(id);
            if(!success) return NotFound();
            return NoContent();
        }
    }
}