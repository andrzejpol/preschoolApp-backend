using Microsoft.EntityFrameworkCore;
using PreschoolApp.Data;
using PreschoolApp.DTO;
using PreschoolApp.Models;
using PreschoolApp.Services.Interfaces;

namespace PreschoolApp.Services;

// A parent is a user with the Parent role; this service adds their children.
public class ParentService : IParentService
{
    private readonly PreschoolDbContext _dbContext;

    public ParentService(PreschoolDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<ParentResponse>> GetParentsAsync()
    {
        var parents = await _dbContext.Users
            .Where(u => u.Role == User.UserRole.Parent)
            .OrderBy(u => u.LastName).ThenBy(u => u.FirstName)
            .ToListAsync();

        // User.Children is not mapped to ParentId, so the students are read directly.
        var students = await _dbContext.Students.ToListAsync();
        var children = students.ToLookup(s => s.ParentId);

        return parents
            .Select(p => new ParentResponse(
                p.Id, p.FirstName, p.LastName, p.Email,
                children[p.Id]
                    .OrderBy(c => c.FirstName)
                    .Select(c => new ChildResponse(c.StudentId, c.FirstName, c.LastName, c.Age))
                    .ToList()))
            .ToList();
    }
}
