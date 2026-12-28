using PreschoolApp.DTO;

namespace PreschoolApp.Services.Interfaces;

public enum SetGroupsResult
{
    Saved,
    TeacherNotFound,
    GroupNotFound
}

public interface ITeacherService
{
    Task<List<TeacherResponse>> GetTeachersAsync();
    Task<SetGroupsResult> SetGroupsAsync(int teacherId, IEnumerable<int> groupIds);
}
