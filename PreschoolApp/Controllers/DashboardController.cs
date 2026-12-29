using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PreschoolApp.Models;
using PreschoolApp.Services.Interfaces;
using PreschoolApp.Tools;

namespace PreschoolApp.Controllers;

[ApiController]
[Authorize(Roles = Roles.Staff)]
[Route("api/dashboard")]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    // The date comes from the client, because the server may be in another time zone.
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery, Required] DateOnly? date) =>
        Ok(await _dashboardService.GetAsync(date!.Value, User.IsInRole(Roles.Admin) ? null : User.GetUserId()));
}
