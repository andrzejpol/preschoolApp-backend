using PreschoolApp.Models;

namespace PreschoolApp.DTO;

public record ReviewResponse(int Id, int StudentId, PersonResponse Author, string Content, DateTime CreatedAt)
{
    public static ReviewResponse From(Review review) => new(
        review.Id,
        review.StudentId,
        PersonResponse.From(review.User),
        review.Content,
        review.CreatedAt);
}
