using PreschoolApp.DTO;

namespace PreschoolApp.Services.Interfaces;

public interface IParentService
{
    Task<List<ParentResponse>> GetParentsAsync();
}
