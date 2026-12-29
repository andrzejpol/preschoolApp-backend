using PreschoolApp.DTO;

namespace PreschoolApp.Services.Interfaces;

public interface IDashboardService
{
    // The week runs from Monday to Friday and contains the given date. Without a teacherId it is for an admin.
    Task<DashboardResponse> GetAsync(DateOnly date, int? teacherId);
}
