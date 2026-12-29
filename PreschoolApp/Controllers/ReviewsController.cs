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
[Route("api/reviews")]
public class ReviewsController : ControllerBase
{
    private readonly IReviewService _reviewService;
    private readonly IStudentService _studentService;

    public ReviewsController(IReviewService reviewService, IStudentService studentService)
    {
        _reviewService = reviewService;
        _studentService = studentService;
    }

    // Endpoint: Dodawanie opinii (autorem jest zalogowany użytkownik)
    [Authorize(Roles = Roles.Staff)]
    [HttpPost]
    public async Task<IActionResult> AddReview([FromBody] AddReviewRequest request)
    {
        if (await _studentService.GetStudentByIdAsync(request.StudentId) is not { Status: Student.EnrollmentStatus.Approved })
        {
            return BadRequest(new { message = "Student not found." });
        }

        var createdReview = await _reviewService.AddReviewAsync(new Review
        {
            StudentId = request.StudentId,
            UserId = User.GetUserId(),
            Content = request.Content,
        });

        // Pobieramy ponownie, żeby odpowiedź zawierała autora
        var review = await _reviewService.GetReviewByIdAsync(createdReview.Id);
        return CreatedAtAction(nameof(GetReview), new { id = review.Id }, ReviewResponse.From(review));
    }

    // Endpoint: Pobranie opinii po ID
    [HttpGet("{id}")]
    public async Task<IActionResult> GetReview(int id)
    {
        var review = await _reviewService.GetReviewByIdAsync(id);
        if (review == null || !CanRead(review.Student))
        {
            return NotFound(new { message = "Review not found." });
        }

        return Ok(ReviewResponse.From(review));
    }

    // Endpoint: Pobranie opinii dla danego ucznia
    [HttpGet("student/{studentId}")]
    public async Task<IActionResult> GetReviewsForStudent(int studentId)
    {
        var student = await _studentService.GetStudentByIdAsync(studentId);
        if (student == null || !CanRead(student))
        {
            return NotFound(new { message = "Student not found." });
        }

        var reviews = await _reviewService.GetReviewsForStudentAsync(studentId);
        return Ok(reviews.Select(ReviewResponse.From));
    }

    [Authorize(Roles = Roles.Staff)]
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateReview(int id, [FromBody] UpdateReviewRequest request) =>
        await _reviewService.UpdateReviewAsync(User.GetUserId(), id, request.Content) ? NoContent() : NotFound();

    [Authorize(Roles = Roles.Staff)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteReview(int id) =>
        await _reviewService.DeleteReviewAsync(User.IsInRole(Roles.Admin) ? null : User.GetUserId(), id)
            ? NoContent()
            : NotFound();

    // Rodzic widzi tylko opinie o swoich dzieciach
    private bool CanRead(Student student) =>
        !User.IsInRole(nameof(PreschoolApp.Models.User.UserRole.Parent)) || student.ParentId == User.GetUserId();
}
