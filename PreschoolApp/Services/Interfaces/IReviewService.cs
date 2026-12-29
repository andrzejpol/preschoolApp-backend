using PreschoolApp.Models;

namespace PreschoolApp.Services.Interfaces;

public interface IReviewService
{
    Task<Review> AddReviewAsync(Review review);
    Task<Review> GetReviewByIdAsync(int id);
    Task<List<Review>> GetReviewsForStudentAsync(int studentId);

    // Only the author can change the text. Returns false when they have no such review.
    Task<bool> UpdateReviewAsync(int authorId, int id, string content);

    // Null authorId is for admins, who can delete any review.
    Task<bool> DeleteReviewAsync(int? authorId, int id);
}