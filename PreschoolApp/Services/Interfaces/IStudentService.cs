using PreschoolApp.Models;

namespace PreschoolApp.Services.Interfaces;

public interface IStudentService
{
    Task<List<Student>> GetAllStudentsAsync();
    Task<List<Student>> GetStudentsOfParentAsync(int parentId);
    Task<Student> GetStudentByIdAsync(int studentId);
    Task<Student> AddStudentAsync(Student newStudent);
    Task<bool> UpdateStudentAsync(int studentId, Student updatedStudent);
    Task<bool> UpdateStatusAsync(int studentId, Student.EnrollmentStatus status);
    Task<SetGroupsResult> SetGroupsAsync(int studentId, IEnumerable<int> groupIds);
    Task<bool> DeleteStudentAsync(int studentId);
}