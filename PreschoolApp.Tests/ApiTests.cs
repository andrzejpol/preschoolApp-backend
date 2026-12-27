using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PreschoolApp.Data;
using PreschoolApp.Models;
using PreschoolApp.Tools;

namespace PreschoolApp.Tests
{
    // Sends real HTTP requests to the whole application, with an in-memory database.
    public class ApiTests
    {
        private const string Password = "test-password";

        private WebApplicationFactory<Program> _factory;

        [SetUp]
        public void SetUp()
        {
            var databaseName = $"PreschoolDb_{Guid.NewGuid()}";

            _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseSetting("AuthenticationConfiguration:JwtKey", "key-used-only-in-tests-0123456789-abcdef");
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<DbContextOptions<PreschoolDbContext>>();
                    services.RemoveAll<IDbContextOptionsConfiguration<PreschoolDbContext>>();
                    services.AddDbContext<PreschoolDbContext>(options => options.UseInMemoryDatabase(databaseName));
                });
            });

            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<PreschoolDbContext>();
            var hasher = new PasswordHasher();
            var salt = hasher.RandomSalt(8);

            User CreateUser(int id, string name, User.UserRole role) => new()
            {
                Id = id,
                FirstName = name,
                LastName = "Test",
                Email = $"{name}@example.test",
                Salt = salt,
                PasswordHash = hasher.Hash(Password, salt),
                Role = role
            };

            var teacher = CreateUser(2, "teacher", User.UserRole.Teacher);
            db.Users.AddRange(
                CreateUser(1, "admin", User.UserRole.Admin),
                teacher,
                CreateUser(3, "parent", User.UserRole.Parent),
                CreateUser(4, "otherparent", User.UserRole.Parent),
                CreateUser(5, "guest", User.UserRole.Guest));
            db.Students.Add(new Student
            {
                StudentId = 1, FirstName = "Jan", LastName = "Test", ParentId = 3,
                DateOfBirth = DateTime.UtcNow.AddYears(-4)
            });
            db.Reviews.Add(new Review { Id = 1, StudentId = 1, UserId = 2, Content = "Great progress" });
            db.Groups.Add(new Group { Id = 1, Name = "Motylki", TeacherGroups = [new TeacherGroup { Teacher = teacher }] });
            db.SaveChanges();
        }

        [TearDown]
        public void TearDown() => _factory.Dispose();

        private async Task<HttpClient> LogInAsync(string name)
        {
            var client = _factory.CreateClient();
            var response = await client.PostAsJsonAsync("/api/auth", new { email = $"{name}@example.test", password = Password });
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", body.GetProperty("token").GetString());
            return client;
        }

        [TestCase("admin@example.test", "wrong")]
        [TestCase("nobody@example.test", Password)]
        public async Task Login_ShouldReturn401ForBadCredentials(string email, string password)
        {
            var response = await _factory.CreateClient().PostAsJsonAsync("/api/auth", new { email, password });

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        }

        [TestCase("GET", "/api/groups")]
        [TestCase("DELETE", "/api/groups/1")]
        [TestCase("GET", "/api/students")]
        [TestCase("GET", "/api/events")]
        [TestCase("GET", "/api/attendance/2026-01-15")]
        [TestCase("GET", "/api/reviews/1")]
        [TestCase("GET", "/api/users")]
        [TestCase("PUT", "/api/users/5/role")]
        public async Task Endpoints_ShouldRequireToken(string method, string url)
        {
            var response = await _factory.CreateClient().SendAsync(new HttpRequestMessage(new HttpMethod(method), url));

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        }

        [TestCase("admin", "GET", "/api/students", HttpStatusCode.OK)]
        [TestCase("teacher", "GET", "/api/students", HttpStatusCode.OK)]
        [TestCase("parent", "GET", "/api/students", HttpStatusCode.Forbidden)]
        [TestCase("parent", "GET", "/api/groups", HttpStatusCode.OK)]
        [TestCase("admin", "GET", "/api/users", HttpStatusCode.OK)]
        [TestCase("teacher", "GET", "/api/users", HttpStatusCode.Forbidden)]
        [TestCase("guest", "PUT", "/api/users/5/role", HttpStatusCode.Forbidden)]
        [TestCase("guest", "GET", "/api/groups", HttpStatusCode.Forbidden)]
        [TestCase("teacher", "DELETE", "/api/groups/1", HttpStatusCode.Forbidden)]
        [TestCase("admin", "DELETE", "/api/groups/1", HttpStatusCode.NoContent)]
        [TestCase("parent", "GET", "/api/attendance/2026-01-15", HttpStatusCode.Forbidden)]
        [TestCase("parent", "GET", "/api/reviews/student/1", HttpStatusCode.OK)]
        [TestCase("otherparent", "GET", "/api/reviews/student/1", HttpStatusCode.NotFound)]
        [TestCase("otherparent", "GET", "/api/reviews/1", HttpStatusCode.NotFound)]
        public async Task Endpoints_ShouldRespectRoles(string user, string method, string url, HttpStatusCode expected)
        {
            var client = await LogInAsync(user);

            var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), url));

            Assert.That(response.StatusCode, Is.EqualTo(expected));
        }

        [TestCase("/api/students")]
        [TestCase("/api/students/1")]
        [TestCase("/api/reviews/student/1")]
        [TestCase("/api/groups")]
        [TestCase("/api/users")]
        public async Task Responses_ShouldNotContainPasswordData(string url)
        {
            var client = await LogInAsync("admin");

            var body = await client.GetStringAsync(url);

            Assert.That(body, Does.Contain("Test"));
            Assert.That(body, Does.Not.Contain("password").IgnoreCase);
            Assert.That(body, Does.Not.Contain("salt").IgnoreCase);
        }

        [Test]
        public async Task UpdateRole_ShouldApplyAfterLoggingInAgain()
        {
            var admin = await LogInAsync("admin");

            var response = await admin.PutAsJsonAsync("/api/users/5/role", new { role = "Teacher" });
            var formerGuest = await LogInAsync("guest");
            var students = await formerGuest.GetAsync("/api/students");

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(students.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }

        [TestCase(1, "Guest", HttpStatusCode.BadRequest, Description = "Own account")]
        [TestCase(5, "Director", HttpStatusCode.BadRequest, Description = "Unknown role")]
        [TestCase(5, 99, HttpStatusCode.BadRequest, Description = "Unknown role number")]
        [TestCase(999, "Parent", HttpStatusCode.NotFound, Description = "Unknown user")]
        public async Task UpdateRole_ShouldRejectInvalidRequests(int id, object role, HttpStatusCode expected)
        {
            var client = await LogInAsync("admin");

            var response = await client.PutAsJsonAsync($"/api/users/{id}/role", new { role });

            Assert.That(response.StatusCode, Is.EqualTo(expected));
        }

        [Test]
        public async Task AddStudent_ShouldReturnStudentWithAge()
        {
            var client = await LogInAsync("admin");
            var dateOfBirth = DateOnly.FromDateTime(DateTime.Today.AddYears(-5));

            var response = await client.PostAsJsonAsync("/api/students",
                new { firstName = "Ola", lastName = "Test", dateOfBirth, parentId = 3 });
            var student = await response.Content.ReadFromJsonAsync<JsonElement>();

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(student.GetProperty("age").GetInt32(), Is.EqualTo(5));
            Assert.That(student.GetProperty("parent").GetProperty("firstName").GetString(), Is.EqualTo("parent"));
        }

        [Test]
        public async Task AddStudent_ShouldRejectUnknownParent()
        {
            var client = await LogInAsync("admin");

            var response = await client.PostAsJsonAsync("/api/students",
                new { firstName = "Ola", lastName = "Test", dateOfBirth = "2021-05-05", parentId = 999 });

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test]
        public async Task AddEventAndReview_ShouldTakeTheAuthorFromTheToken()
        {
            var client = await LogInAsync("teacher");

            var eventResponse = await client.PostAsJsonAsync("/api/events", new
            {
                title = "Trip", group = "Motylki", eventDate = "2026-05-05",
                startTime = "10:00:00", endTime = "11:00:00", createdBy = 1
            });
            var reviewResponse = await client.PostAsJsonAsync("/api/reviews",
                new { studentId = 1, content = "Well done", userId = 1 });
            var createdEvent = await eventResponse.Content.ReadFromJsonAsync<JsonElement>();
            var review = await reviewResponse.Content.ReadFromJsonAsync<JsonElement>();

            Assert.That(createdEvent.GetProperty("createdBy").GetInt32(), Is.EqualTo(2));
            Assert.That(review.GetProperty("author").GetProperty("id").GetInt32(), Is.EqualTo(2));
        }
    }
}
