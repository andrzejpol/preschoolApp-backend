using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Channels;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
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
            db.Groups.Add(new Group { Id = 2, Name = "Biedronki" });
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
        [TestCase("PUT", "/api/attendance/2026-01-15")]
        [TestCase("GET", "/api/reviews/1")]
        [TestCase("PUT", "/api/reviews/1")]
        [TestCase("DELETE", "/api/reviews/1")]
        [TestCase("GET", "/api/users")]
        [TestCase("PUT", "/api/users/5/role")]
        [TestCase("GET", "/api/teachers")]
        [TestCase("GET", "/api/parents")]
        [TestCase("GET", "/api/children")]
        [TestCase("POST", "/api/children")]
        [TestCase("PUT", "/api/children/1/absences")]
        [TestCase("DELETE", "/api/children/1/absences?from=2999-01-01&to=2999-01-01")]
        [TestCase("PUT", "/api/teachers/2/groups")]
        [TestCase("GET", "/api/conversations")]
        [TestCase("POST", "/api/conversations/1/messages")]
        [TestCase("GET", "/api/announcements")]
        [TestCase("POST", "/api/announcements")]
        [TestCase("DELETE", "/api/announcements/1")]
        [TestCase("GET", "/api/dashboard?date=2026-01-15")]
        [TestCase("GET", "/api/children/1/card")]
        [TestCase("PUT", "/api/children/1/card")]
        [TestCase("GET", "/api/students/1/card")]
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
        [TestCase("teacher", "GET", "/api/teachers", HttpStatusCode.Forbidden)]
        [TestCase("teacher", "GET", "/api/parents", HttpStatusCode.Forbidden)]
        [TestCase("parent", "GET", "/api/parents", HttpStatusCode.Forbidden)]
        [TestCase("parent", "GET", "/api/children", HttpStatusCode.OK)]
        [TestCase("teacher", "GET", "/api/children", HttpStatusCode.Forbidden)]
        [TestCase("guest", "POST", "/api/children", HttpStatusCode.Forbidden)]
        [TestCase("teacher", "PUT", "/api/children/1/absences", HttpStatusCode.Forbidden)]
        [TestCase("parent", "DELETE", "/api/children/1/absences", HttpStatusCode.BadRequest)]
        [TestCase("parent", "DELETE", "/api/children/1/absences?from=2020-01-01&to=2999-01-01", HttpStatusCode.BadRequest)]
        [TestCase("parent", "DELETE", "/api/children/1/absences?from=2999-01-01&to=2999-12-31", HttpStatusCode.NoContent)]
        [TestCase("otherparent", "DELETE", "/api/children/1/absences?from=2999-01-01&to=2999-01-01", HttpStatusCode.NotFound)]
        [TestCase("teacher", "PUT", "/api/students/1/status", HttpStatusCode.Forbidden)]
        [TestCase("parent", "GET", "/api/dashboard?date=2026-01-15", HttpStatusCode.Forbidden)]
        [TestCase("teacher", "GET", "/api/dashboard", HttpStatusCode.BadRequest)]
        [TestCase("parent", "GET", "/api/children/1/card", HttpStatusCode.OK)]
        [TestCase("otherparent", "GET", "/api/children/1/card", HttpStatusCode.NotFound)]
        [TestCase("teacher", "GET", "/api/children/1/card", HttpStatusCode.Forbidden)]
        [TestCase("admin", "PUT", "/api/children/1/card", HttpStatusCode.Forbidden)]
        [TestCase("parent", "GET", "/api/students/1/card", HttpStatusCode.Forbidden)]
        [TestCase("guest", "GET", "/api/students/1/card", HttpStatusCode.Forbidden)]
        [TestCase("teacher", "GET", "/api/students/1/card", HttpStatusCode.Forbidden)]
        [TestCase("admin", "GET", "/api/students/1/card", HttpStatusCode.OK)]
        [TestCase("admin", "GET", "/api/students/99/card", HttpStatusCode.NotFound)]
        [TestCase("admin", "GET", "/api/conversations", HttpStatusCode.Forbidden)]
        [TestCase("admin", "GET", "/api/conversations/1/messages", HttpStatusCode.Forbidden)]
        [TestCase("guest", "GET", "/api/conversations/unread", HttpStatusCode.Forbidden)]
        [TestCase("parent", "GET", "/api/conversations/1/messages", HttpStatusCode.OK)]
        [TestCase("otherparent", "GET", "/api/conversations/1/messages", HttpStatusCode.NotFound)]
        [TestCase("guest", "GET", "/api/announcements", HttpStatusCode.Forbidden)]
        [TestCase("parent", "POST", "/api/announcements", HttpStatusCode.Forbidden)]
        [TestCase("parent", "GET", "/api/announcements/groups", HttpStatusCode.Forbidden)]
        [TestCase("admin", "GET", "/api/announcements/unread", HttpStatusCode.Forbidden)]
        [TestCase("admin", "PUT", "/api/announcements/1/read", HttpStatusCode.Forbidden)]
        [TestCase("teacher", "PUT", "/api/announcements/1/read", HttpStatusCode.NotFound)]
        [TestCase("parent", "PUT", "/api/announcements/1/read", HttpStatusCode.NotFound)]
        [TestCase("parent", "DELETE", "/api/announcements/1", HttpStatusCode.Forbidden)]
        [TestCase("admin", "DELETE", "/api/announcements/1", HttpStatusCode.NotFound)]
        [TestCase("parent", "PUT", "/api/students/1/status", HttpStatusCode.Forbidden)]
        [TestCase("teacher", "PUT", "/api/students/1/groups", HttpStatusCode.Forbidden)]
        [TestCase("parent", "PUT", "/api/students/1/groups", HttpStatusCode.Forbidden)]
        [TestCase("teacher", "PUT", "/api/teachers/2/groups", HttpStatusCode.Forbidden)]
        [TestCase("guest", "GET", "/api/groups", HttpStatusCode.Forbidden)]
        [TestCase("teacher", "DELETE", "/api/groups/1", HttpStatusCode.Forbidden)]
        [TestCase("admin", "DELETE", "/api/groups/1", HttpStatusCode.NoContent)]
        [TestCase("parent", "GET", "/api/attendance/2026-01-15", HttpStatusCode.Forbidden)]
        [TestCase("parent", "PUT", "/api/attendance/2026-01-15", HttpStatusCode.Forbidden)]
        [TestCase("teacher", "GET", "/api/attendance/2026-01-15", HttpStatusCode.OK)]
        [TestCase("teacher", "GET", "/api/attendance/yesterday", HttpStatusCode.BadRequest)]
        [TestCase("parent", "GET", "/api/reviews/student/1", HttpStatusCode.OK)]
        [TestCase("otherparent", "GET", "/api/reviews/student/1", HttpStatusCode.NotFound)]
        [TestCase("otherparent", "GET", "/api/reviews/1", HttpStatusCode.NotFound)]
        [TestCase("parent", "PUT", "/api/reviews/1", HttpStatusCode.Forbidden)]
        [TestCase("parent", "DELETE", "/api/reviews/1", HttpStatusCode.Forbidden)]
        [TestCase("teacher", "DELETE", "/api/reviews/1", HttpStatusCode.NoContent)]
        [TestCase("admin", "DELETE", "/api/reviews/1", HttpStatusCode.NoContent)]
        [TestCase("admin", "DELETE", "/api/reviews/99", HttpStatusCode.NotFound)]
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
        [TestCase("/api/teachers")]
        [TestCase("/api/parents")]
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

        [TestCase("Teacher")]
        [TestCase("Admin")]
        [TestCase("Guest")]
        public async Task UpdateRole_ShouldKeepTheRoleOfAParentWithChildren(string role)
        {
            var id = await ApplyForChildAsync();
            var admin = await LogInAsync("admin");
            async Task<HttpStatusCode> ChangeRoleAsync(int userId, string newRole) =>
                (await admin.PutAsJsonAsync($"/api/users/{userId}/role", new { role = newRole })).StatusCode;

            // One has an accepted child, the other a child waiting for a decision.
            Assert.That(await ChangeRoleAsync(3, role), Is.EqualTo(HttpStatusCode.Conflict));
            Assert.That(await ChangeRoleAsync(4, role), Is.EqualTo(HttpStatusCode.Conflict));
            Assert.That(await ChangeRoleAsync(3, "Parent"), Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That((await (await LogInAsync("parent")).GetAsync("/api/children")).StatusCode, Is.EqualTo(HttpStatusCode.OK));

            await admin.PutAsJsonAsync($"/api/students/{id}/status", new { status = "Rejected" });
            Assert.That(await ChangeRoleAsync(4, role), Is.EqualTo(HttpStatusCode.NoContent));
        }

        private static async Task<string[]> GetTeachersAsync(HttpClient client)
        {
            var teachers = await client.GetFromJsonAsync<JsonElement>("/api/teachers");
            return teachers.EnumerateArray()
                .Select(t => t.GetProperty("firstName").GetString() + ": " + string.Join(", ",
                    t.GetProperty("groups").EnumerateArray().Select(g => g.GetProperty("name").GetString())))
                .ToArray();
        }

        [Test]
        public async Task Teachers_ShouldBeUsersWithTheTeacherRole()
        {
            var client = await LogInAsync("admin");

            Assert.That(await GetTeachersAsync(client), Is.EqualTo(new[] { "teacher: Motylki" }));

            await client.PutAsJsonAsync("/api/users/5/role", new { role = "Teacher" });

            Assert.That(await GetTeachersAsync(client), Is.EquivalentTo(new[] { "teacher: Motylki", "guest: " }));
        }

        [TestCase(new[] { 1, 2 }, "teacher: Biedronki, Motylki")]
        [TestCase(new[] { 2, 2 }, "teacher: Biedronki")]
        [TestCase(new int[0], "teacher: ")]
        public async Task SetGroups_ShouldReplaceTheGroups(int[] groupIds, string expected)
        {
            var client = await LogInAsync("admin");

            var response = await client.PutAsJsonAsync("/api/teachers/2/groups", new { groupIds });

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(await GetTeachersAsync(client), Is.EqualTo(new[] { expected }));
        }

        [TestCase(3, "{\"groupIds\":[1]}", HttpStatusCode.NotFound, Description = "Not a teacher")]
        [TestCase(2, "{\"groupIds\":[1,999]}", HttpStatusCode.BadRequest, Description = "Unknown group")]
        [TestCase(2, "{}", HttpStatusCode.BadRequest, Description = "Missing list")]
        public async Task SetGroups_ShouldRejectInvalidRequests(int id, string json, HttpStatusCode expected)
        {
            var client = await LogInAsync("admin");

            var response = await client.PutAsync($"/api/teachers/{id}/groups",
                new StringContent(json, System.Text.Encoding.UTF8, "application/json"));

            Assert.That(response.StatusCode, Is.EqualTo(expected));
            Assert.That(await GetTeachersAsync(client), Is.EqualTo(new[] { "teacher: Motylki" }));
        }

        [Test]
        public async Task UpdateRole_ShouldTakeGroupsFromAFormerTeacher()
        {
            var client = await LogInAsync("admin");

            await client.PutAsJsonAsync("/api/users/2/role", new { role = "Parent" });
            var groups = await client.GetFromJsonAsync<JsonElement>("/api/groups");

            Assert.That(groups.EnumerateArray().Select(g => g.GetProperty("supervisor").GetString()), Is.All.Empty);
        }

        [Test]
        public async Task Parents_ShouldBeUsersWithTheParentRoleAndTheirChildren()
        {
            var client = await LogInAsync("admin");
            await client.PutAsJsonAsync("/api/users/5/role", new { role = "Parent" });

            var parents = await client.GetFromJsonAsync<JsonElement>("/api/parents");
            var summary = parents.EnumerateArray().Select(p =>
                p.GetProperty("firstName").GetString() + ": " + string.Join(", ",
                    p.GetProperty("children").EnumerateArray().Select(c =>
                        $"{c.GetProperty("firstName").GetString()} {c.GetProperty("age").GetInt32()}")));

            Assert.That(summary, Is.EquivalentTo(new[] { "parent: Jan 4", "otherparent: ", "guest: " }));
        }

        // Applies for a child as "otherparent" and returns its id.
        private async Task<int> ApplyForChildAsync()
        {
            var parent = await LogInAsync("otherparent");
            var response = await parent.PostAsJsonAsync("/api/children", new
            {
                firstName = "Zosia", lastName = "Test", dateOfBirth = "2022-05-05",
                // Ignored: the parent comes from the token and the status is always Pending.
                parentId = 3, status = "Approved"
            });
            var child = await response.Content.ReadFromJsonAsync<JsonElement>();

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(child.GetProperty("status").GetString(), Is.EqualTo("Pending"));
            return child.GetProperty("id").GetInt32();
        }

        private static async Task<string[]> GetNamesAsync(HttpClient client, string url)
        {
            var people = await client.GetFromJsonAsync<JsonElement>(url);
            return people.EnumerateArray()
                .Select(p => $"{p.GetProperty("firstName").GetString()}: {p.GetProperty("status").GetString()}")
                .ToArray();
        }

        [Test]
        public async Task Application_ShouldBeVisibleOnlyToItsParentAndAdmins()
        {
            var id = await ApplyForChildAsync();

            Assert.That(await GetNamesAsync(await LogInAsync("otherparent"), "/api/children"), Is.EqualTo(new[] { "Zosia: Pending" }));
            Assert.That(await GetNamesAsync(await LogInAsync("parent"), "/api/children"), Is.EqualTo(new[] { "Jan: Approved" }));
            Assert.That(await GetNamesAsync(await LogInAsync("admin"), "/api/students"),
                Is.EquivalentTo(new[] { "Jan: Approved", "Zosia: Pending" }));

            var teacher = await LogInAsync("teacher");
            Assert.That(await GetNamesAsync(teacher, "/api/students"), Is.EqualTo(new[] { "Jan: Approved" }));
            Assert.That((await teacher.GetAsync($"/api/students/{id}")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            var review = await teacher.PostAsJsonAsync("/api/reviews", new { studentId = id, content = "Too early" });
            Assert.That(review.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [TestCase("Approved", 2)]
        [TestCase("Rejected", 1)]
        public async Task UpdateStatus_ShouldDecideWhetherTeachersSeeTheChild(string status, int visibleToTeacher)
        {
            var id = await ApplyForChildAsync();
            var admin = await LogInAsync("admin");

            var response = await admin.PutAsJsonAsync($"/api/students/{id}/status", new { status });

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(await GetNamesAsync(await LogInAsync("otherparent"), "/api/children"), Is.EqualTo(new[] { $"Zosia: {status}" }));
            Assert.That(await GetNamesAsync(await LogInAsync("teacher"), "/api/students"), Has.Length.EqualTo(visibleToTeacher));
        }

        [TestCase("/api/students/999/status", "Approved", HttpStatusCode.NotFound)]
        [TestCase("/api/students/1/status", "Maybe", HttpStatusCode.BadRequest)]
        [TestCase("/api/students/1/status", null, HttpStatusCode.BadRequest)]
        public async Task UpdateStatus_ShouldRejectInvalidRequests(string url, string? status, HttpStatusCode expected)
        {
            var client = await LogInAsync("admin");

            var response = await client.PutAsJsonAsync(url, new { status });

            Assert.That(response.StatusCode, Is.EqualTo(expected));
        }

        private static async Task<string> GetGroupsOfJanAsync(HttpClient client)
        {
            var student = await client.GetFromJsonAsync<JsonElement>("/api/students/1");
            return string.Join(", ", student.GetProperty("groups").EnumerateArray().Select(g => g.GetProperty("name").GetString()));
        }

        [Test]
        public async Task SetStudentGroups_ShouldReplaceTheGroups()
        {
            var client = await LogInAsync("admin");

            foreach (var (groupIds, expected) in new[]
                     {
                         (new[] { 1 }, "Motylki"), (new[] { 1, 2, 2 }, "Biedronki, Motylki"),
                         (new[] { 2 }, "Biedronki"), (Array.Empty<int>(), "")
                     })
            {
                var response = await client.PutAsJsonAsync("/api/students/1/groups", new { groupIds });

                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
                Assert.That(await GetGroupsOfJanAsync(client), Is.EqualTo(expected));
            }
        }

        [TestCase(999, "{\"groupIds\":[1]}", HttpStatusCode.NotFound)]
        [TestCase(1, "{\"groupIds\":[2,999]}", HttpStatusCode.BadRequest)]
        [TestCase(1, "{}", HttpStatusCode.BadRequest)]
        public async Task SetStudentGroups_ShouldRejectInvalidRequests(int id, string json, HttpStatusCode expected)
        {
            var client = await LogInAsync("admin");
            await client.PutAsJsonAsync("/api/students/1/groups", new { groupIds = new[] { 1 } });

            var response = await client.PutAsync($"/api/students/{id}/groups",
                new StringContent(json, System.Text.Encoding.UTF8, "application/json"));

            Assert.That(response.StatusCode, Is.EqualTo(expected));
            Assert.That(await GetGroupsOfJanAsync(client), Is.EqualTo("Motylki"));
        }

        [Test]
        public async Task Groups_ShouldBeOnlyForAcceptedChildren()
        {
            var id = await ApplyForChildAsync();
            var client = await LogInAsync("admin");
            var groups = new { groupIds = new[] { 1 } };

            var response = await client.PutAsJsonAsync($"/api/students/{id}/groups", groups);
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));

            await client.PutAsJsonAsync("/api/students/1/groups", groups);
            await client.PutAsJsonAsync("/api/students/1/status", new { status = "Rejected" });
            Assert.That(await GetGroupsOfJanAsync(client), Is.EqualTo(""));
        }

        private const string CardUrl = "/api/children/1/card";

        private static object CardPerson(string fullName, bool isEmergencyContact = true, bool canPickUp = false) =>
            new { fullName, relation = "Family", phone = "+48 600 100 200", isEmergencyContact, canPickUp };

        // For example "nuts: Ewa, Jan"; "null: " is a card that nobody has filled in.
        private static async Task<string> GetCardAsync(HttpClient client, string url)
        {
            var card = await client.GetFromJsonAsync<JsonElement>(url);
            var people = card.GetProperty("people").EnumerateArray().Select(p => p.GetProperty("fullName").GetString());
            return $"{card.GetProperty("allergies").GetRawText().Trim('"')}: {string.Join(", ", people)}";
        }

        [Test]
        public async Task Card_ShouldBeWrittenByTheParentAndReadByTheStaffOfTheChild()
        {
            var parent = await LogInAsync("parent");
            var admin = await LogInAsync("admin");
            var teacher = await LogInAsync("teacher");
            async Task<bool> HasCardAsync() =>
                (await parent.GetFromJsonAsync<JsonElement>("/api/children"))[0].GetProperty("hasCard").GetBoolean();
            Assert.That(await GetCardAsync(parent, CardUrl), Is.EqualTo("null: "));
            Assert.That(await HasCardAsync(), Is.False);

            var response = await parent.PutAsJsonAsync(CardUrl, new
            {
                allergies = " nuts ", healthNotes = "Asthma",
                people = new[] { CardPerson("Zofia"), CardPerson("Adam", false, true) }
            });
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(await HasCardAsync(), Is.True);
            Assert.That(await GetCardAsync(admin, "/api/students/1/card"), Is.EqualTo("nuts: Zofia, Adam"));

            await SetGroupsOfJanAsync(admin, 1);
            Assert.That(await GetCardAsync(teacher, "/api/students/1/card"), Is.EqualTo("nuts: Zofia, Adam"));
            await SetGroupsOfJanAsync(admin, 2);
            Assert.That((await teacher.GetAsync("/api/students/1/card")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));

            // Saving again replaces the people instead of adding to them.
            await parent.PutAsJsonAsync(CardUrl, new { hasNoAllergies = true, people = new[] { CardPerson("Ewa") } });
            Assert.That(await GetCardAsync(parent, CardUrl), Is.EqualTo(": Ewa"));
            using var scope = _factory.Services.CreateScope();
            Assert.That(scope.ServiceProvider.GetRequiredService<PreschoolDbContext>().Set<CardPerson>().Count(), Is.EqualTo(1));
        }

        [Test]
        public async Task Card_ShouldBeOnlyForTheParentsOwnAcceptedChildren()
        {
            var card = new { hasNoAllergies = true, people = new[] { CardPerson("Ewa") } };
            var id = await ApplyForChildAsync();
            var other = await LogInAsync("otherparent");

            foreach (var childId in new[] { 1, id })
            {
                var response = await other.PutAsJsonAsync($"/api/children/{childId}/card", card);
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            }
            var asAdmin = await (await LogInAsync("admin")).GetAsync($"/api/students/{id}/card");
            Assert.That(asAdmin.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        }

        private const string ValidPerson =
            "{\"fullName\":\"Ewa\",\"relation\":\"Aunt\",\"phone\":\"600100200\",\"isEmergencyContact\":true}";

        [TestCase("\"people\":[" + ValidPerson + "]", Description = "Nothing about allergies")]
        [TestCase("\"allergies\":\"nuts\",\"hasNoAllergies\":true,\"people\":[" + ValidPerson + "]", Description = "Contradiction")]
        [TestCase("\"hasNoAllergies\":true", Description = "No people")]
        [TestCase("\"hasNoAllergies\":true,\"people\":[]", Description = "Empty people")]
        [TestCase("\"hasNoAllergies\":true,\"people\":[" + ValidPerson + ",null]", Description = "Null person")]
        [TestCase("\"hasNoAllergies\":true,\"people\":[{\"fullName\":\"Ewa\",\"relation\":\"Aunt\",\"phone\":\"600100200\",\"canPickUp\":true}]", Description = "No emergency contact")]
        [TestCase("\"hasNoAllergies\":true,\"people\":[" + ValidPerson + ",{\"fullName\":\"Jan\",\"relation\":\"Uncle\",\"phone\":\"600100200\"}]", Description = "Person without a purpose")]
        [TestCase("\"hasNoAllergies\":true,\"people\":[{\"fullName\":\"Ewa\",\"relation\":\"Aunt\",\"phone\":\"call me\",\"isEmergencyContact\":true}]", Description = "Wrong phone")]
        public async Task Card_ShouldRejectIncompleteData(string json)
        {
            var parent = await LogInAsync("parent");
            var content = new StringContent($"{{{json}}}", System.Text.Encoding.UTF8, "application/json");

            Assert.That((await parent.PutAsync(CardUrl, content)).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(await GetCardAsync(parent, CardUrl), Is.EqualTo("null: "));
        }

        private const string AttendanceUrl = "/api/attendance/2026-01-15";

        // For example "Motylki: Jan True; Biedronki: ".
        private static async Task<string> GetAttendanceAsync(HttpClient client, string url = AttendanceUrl)
        {
            var groups = await client.GetFromJsonAsync<JsonElement>(url);
            return string.Join("; ", groups.EnumerateArray().Select(g =>
                g.GetProperty("name").GetString() + ": " + string.Join(", ", g.GetProperty("children").EnumerateArray()
                    .Select(c => $"{c.GetProperty("firstName").GetString()} {c.GetProperty("isPresent")}"))));
        }

        private static async Task SetGroupsOfJanAsync(HttpClient admin, params int[] groupIds) =>
            await admin.PutAsJsonAsync("/api/students/1/groups", new { groupIds });

        [Test]
        public async Task Attendance_ShouldShowATeacherOnlyTheirGroups()
        {
            var admin = await LogInAsync("admin");
            await SetGroupsOfJanAsync(admin, 1, 2);

            Assert.That(await GetAttendanceAsync(await LogInAsync("teacher")), Is.EqualTo("Motylki: Jan "));
            Assert.That(await GetAttendanceAsync(admin), Is.EqualTo("Biedronki: Jan ; Motylki: Jan "));
        }

        [Test]
        public async Task Attendance_ShouldKeepOneEntryPerChildAndDay()
        {
            await SetGroupsOfJanAsync(await LogInAsync("admin"), 1);
            var teacher = await LogInAsync("teacher");

            foreach (var isPresent in new[] { true, false })
            {
                var response = await teacher.PutAsJsonAsync(AttendanceUrl, new[] { new { childId = 1, isPresent } });

                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
                Assert.That(await GetAttendanceAsync(teacher), Is.EqualTo($"Motylki: Jan {isPresent}"));
            }

            Assert.That(await GetAttendanceAsync(teacher, "/api/attendance/2026-01-16"), Is.EqualTo("Motylki: Jan "));
            using var scope = _factory.Services.CreateScope();
            Assert.That(scope.ServiceProvider.GetRequiredService<PreschoolDbContext>().Attendances.Count(), Is.EqualTo(1));
        }

        [Test]
        public async Task Attendance_ShouldRejectAChildFromAnotherGroup()
        {
            var admin = await LogInAsync("admin");
            await SetGroupsOfJanAsync(admin, 2);
            var entries = new[] { new { childId = 1, isPresent = true } };

            var asTeacher = await (await LogInAsync("teacher")).PutAsJsonAsync(AttendanceUrl, entries);
            Assert.That(asTeacher.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(await GetAttendanceAsync(admin), Is.EqualTo("Biedronki: Jan ; Motylki: "));

            var asAdmin = await admin.PutAsJsonAsync(AttendanceUrl, entries);
            Assert.That(asAdmin.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        }

        // The numbers, then "present/absent" for every day of the week.
        private static async Task<string> GetDashboardAsync(HttpClient client, string date = "2026-01-15")
        {
            var data = await client.GetFromJsonAsync<JsonElement>($"/api/dashboard?date={date}");
            var numbers = new[] { "children", "childrenInGroups", "parents", "groups", "teachers", "withoutGroup", "applications" }
                .Select(name => data.GetProperty(name).ToString());
            var days = data.GetProperty("week").EnumerateArray().Select(d => $"{d.GetProperty("present")}/{d.GetProperty("absent")}");
            return $"{string.Join(",", numbers)} {string.Join(" ", days)}";
        }

        [Test]
        public async Task Dashboard_ShouldShowATeacherOnlyTheirGroups()
        {
            var admin = await LogInAsync("admin");
            var teacher = await LogInAsync("teacher");
            await ApplyForChildAsync();
            Assert.That(await GetDashboardAsync(admin), Is.EqualTo("1,0,2,2,1,1,1 0/0 0/0 0/0 0/0 0/0"));

            // Two groups of the same child must not count them twice.
            await SetGroupsOfJanAsync(admin, 1, 2);
            await admin.PutAsJsonAsync(AttendanceUrl, new[] { new { childId = 1, isPresent = true } });
            await admin.PutAsJsonAsync("/api/attendance/2026-01-12", new[] { new { childId = 1, isPresent = false } });
            await admin.PutAsJsonAsync("/api/attendance/2026-01-19", new[] { new { childId = 1, isPresent = true } });
            Assert.That(await GetDashboardAsync(admin), Is.EqualTo("1,1,2,2,1,0,1 0/1 0/0 0/0 1/0 0/0"));
            Assert.That(await GetDashboardAsync(teacher), Is.EqualTo("1,1,1,1,,, 0/1 0/0 0/0 1/0 0/0"));

            await SetGroupsOfJanAsync(admin, 2);
            Assert.That(await GetDashboardAsync(teacher), Is.EqualTo("0,0,0,1,,, 0/0 0/0 0/0 0/0 0/0"));
        }

        [TestCase("2026-01-12", "2026-01-12")]
        [TestCase("2026-01-18", "2026-01-12")]
        [TestCase("2026-01-19", "2026-01-19")]
        public async Task Dashboard_ShouldStartTheWeekOnMonday(string date, string monday)
        {
            var data = await (await LogInAsync("admin")).GetFromJsonAsync<JsonElement>($"/api/dashboard?date={date}");

            Assert.That(data.GetProperty("week")[0].GetProperty("date").GetString(), Is.EqualTo(monday));
            Assert.That(data.GetProperty("week").GetArrayLength(), Is.EqualTo(5));
        }

        [TestCase("/api/attendance/2999-01-01", "[{\"childId\":1,\"isPresent\":true}]", Description = "Future")]
        [TestCase(AttendanceUrl, "[{\"childId\":999,\"isPresent\":true}]", Description = "Unknown child")]
        [TestCase(AttendanceUrl, "[{\"childId\":1}]", Description = "Missing presence")]
        public async Task Attendance_ShouldRejectInvalidRequests(string url, string json)
        {
            var client = await LogInAsync("admin");

            var response = await client.PutAsync(url, new StringContent(json, System.Text.Encoding.UTF8, "application/json"));

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test]
        public async Task Absence_ShouldBeVisibleToTheTeacherUntilWithdrawn()
        {
            await SetGroupsOfJanAsync(await LogInAsync("admin"), 1);
            var parent = await LogInAsync("parent");
            var teacher = await LogInAsync("teacher");
            var today = DateTime.Today.ToString("yyyy-MM-dd");
            var day = new { from = today, to = today };

            async Task<(string Absences, bool Reported)> GetStateAsync()
            {
                var children = await parent.GetFromJsonAsync<JsonElement>("/api/children");
                var groups = await teacher.GetFromJsonAsync<JsonElement>($"/api/attendance/{today}");
                var child = groups[0].GetProperty("children")[0];

                // The teacher still has to mark the child.
                Assert.That(child.GetProperty("isPresent").ValueKind, Is.EqualTo(JsonValueKind.Null));
                return (string.Join(", ", children[0].GetProperty("absences").EnumerateArray().Select(d => d.GetString())),
                    child.GetProperty("absenceReported").GetBoolean());
            }

            Assert.That(await GetStateAsync(), Is.EqualTo(("", false)));

            // Reporting the same day twice is harmless.
            await parent.PutAsJsonAsync("/api/children/1/absences", day);
            var repeated = await parent.PutAsJsonAsync("/api/children/1/absences", day);
            Assert.That(repeated.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(await GetStateAsync(), Is.EqualTo((today, true)));

            await parent.DeleteAsync($"/api/children/1/absences?from={today}&to={today}");
            Assert.That(await GetStateAsync(), Is.EqualTo(("", false)));
        }

        [Test]
        public async Task Absence_ShouldCoverARangeAndAllowWithdrawingAPart()
        {
            var parent = await LogInAsync("parent");

            async Task<string> GetDaysAsync()
            {
                var children = await parent.GetFromJsonAsync<JsonElement>("/api/children");
                return string.Join(" ", children[0].GetProperty("absences").EnumerateArray().Select(d => d.GetString()![5..]));
            }

            await parent.PutAsJsonAsync("/api/children/1/absences", new { from = "2999-01-30", to = "2999-02-02" });
            Assert.That(await GetDaysAsync(), Is.EqualTo("01-30 01-31 02-01 02-02"));

            // An overlapping report only adds the missing days.
            await parent.PutAsJsonAsync("/api/children/1/absences", new { from = "2999-02-01", to = "2999-02-03" });
            Assert.That(await GetDaysAsync(), Is.EqualTo("01-30 01-31 02-01 02-02 02-03"));

            await parent.DeleteAsync("/api/children/1/absences?from=2999-01-31&to=2999-02-01");
            Assert.That(await GetDaysAsync(), Is.EqualTo("01-30 02-02 02-03"));
        }

        [TestCase("parent", "2020-01-01", "2999-01-01", HttpStatusCode.BadRequest, Description = "Past")]
        [TestCase("parent", "2999-01-02", "2999-01-01", HttpStatusCode.BadRequest, Description = "Reversed")]
        [TestCase("parent", "2999-01-01", null, HttpStatusCode.BadRequest, Description = "No last day")]
        [TestCase("parent", "2999-01-01", "2999-03-04", HttpStatusCode.BadRequest, Description = "63 days")]
        [TestCase("parent", "2999-01-01", "2999-03-03", HttpStatusCode.NoContent, Description = "62 days")]
        [TestCase("otherparent", "2999-01-01", "2999-01-01", HttpStatusCode.NotFound, Description = "Someone else's child")]
        public async Task ReportAbsence_ShouldValidateTheRange(string user, string from, string? to, HttpStatusCode expected)
        {
            var client = await LogInAsync(user);

            var response = await client.PutAsJsonAsync("/api/children/1/absences", new { from, to });

            Assert.That(response.StatusCode, Is.EqualTo(expected));
        }

        [Test]
        public async Task Absence_ShouldBeOnlyForAcceptedChildren()
        {
            var id = await ApplyForChildAsync();
            var parent = await LogInAsync("otherparent");

            var response = await parent.PutAsJsonAsync($"/api/children/{id}/absences", new { from = "2999-01-01", to = "2999-01-01" });

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        }

        private const string MessagesUrl = "/api/conversations/1/messages";

        private static async Task<int> SendAsync(HttpClient client, string content)
        {
            var response = await client.PostAsJsonAsync(MessagesUrl, new { content });
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        }

        // "author: content" of every message, from the oldest.
        private static async Task<string> GetMessagesAsync(HttpClient client, string url = MessagesUrl)
        {
            var messages = await client.GetFromJsonAsync<JsonElement>(url);
            return string.Join("; ", messages.EnumerateArray().Select(m =>
                $"{m.GetProperty("author").GetProperty("firstName").GetString()}: {m.GetProperty("content").GetString()}"));
        }

        private static async Task<int> CountUnreadAsync(HttpClient client)
        {
            var total = (await client.GetFromJsonAsync<JsonElement>("/api/conversations/unread")).GetProperty("count").GetInt32();
            var conversations = await client.GetFromJsonAsync<JsonElement>("/api/conversations");
            Assert.That(conversations.EnumerateArray().Sum(c => c.GetProperty("unreadCount").GetInt32()), Is.EqualTo(total));
            return total;
        }

        [Test]
        public async Task Conversation_ShouldBeSharedByTheParentAndTheTeachers()
        {
            await SetGroupsOfJanAsync(await LogInAsync("admin"), 1, 2);
            var parent = await LogInAsync("parent");
            var teacher = await LogInAsync("teacher");

            await SendAsync(parent, "  Jan slept badly  ");
            await SendAsync(teacher, "Thank you");

            foreach (var client in new[] { parent, teacher })
            {
                Assert.That(await GetMessagesAsync(client), Is.EqualTo("parent: Jan slept badly; teacher: Thank you"));
                var conversation = (await client.GetFromJsonAsync<JsonElement>("/api/conversations"))[0];
                Assert.That(conversation.GetProperty("firstName").GetString(), Is.EqualTo("Jan"));
                Assert.That(conversation.GetProperty("parent").GetProperty("firstName").GetString(), Is.EqualTo("parent"));
                Assert.That(conversation.GetProperty("teachers").EnumerateArray().Select(t => t.GetProperty("id").GetInt32()),
                    Is.EqualTo(new[] { 2 }));
                Assert.That(conversation.GetProperty("groups").GetArrayLength(), Is.EqualTo(2));
                Assert.That(conversation.GetProperty("lastMessage").GetProperty("content").GetString(), Is.EqualTo("Thank you"));
            }

            Assert.That((await (await LogInAsync("otherparent")).GetFromJsonAsync<JsonElement>("/api/conversations"))
                .GetArrayLength(), Is.Zero);
        }

        [Test]
        public async Task Conversation_ShouldCountOnlyUnreadMessagesOfOthers()
        {
            await SetGroupsOfJanAsync(await LogInAsync("admin"), 1);
            var parent = await LogInAsync("parent");
            var teacher = await LogInAsync("teacher");
            Task<HttpResponseMessage> ReadAsync(int lastMessageId) =>
                teacher.PutAsJsonAsync("/api/conversations/1/read", new { lastMessageId });

            var first = await SendAsync(parent, "One");
            await SendAsync(parent, "Two");
            Assert.That(await CountUnreadAsync(parent), Is.Zero);
            Assert.That(await CountUnreadAsync(teacher), Is.EqualTo(2));

            Assert.That((await ReadAsync(first)).StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(await CountUnreadAsync(teacher), Is.EqualTo(1));

            // A number from the future must not hide messages that come later, and an old one must not undo reading.
            await ReadAsync(999_999);
            await ReadAsync(first);
            Assert.That(await CountUnreadAsync(teacher), Is.Zero);
            await SendAsync(parent, "Three");
            Assert.That(await CountUnreadAsync(teacher), Is.EqualTo(1));
        }

        [Test]
        public async Task Conversation_ShouldFollowTheGroupsOfTheChild()
        {
            var admin = await LogInAsync("admin");
            var parent = await LogInAsync("parent");
            var teacher = await LogInAsync("teacher");
            await SetGroupsOfJanAsync(admin, 1);
            await SendAsync(parent, "Hello");

            // Nobody teaches group 2, so the parent keeps the history but has no one to write to.
            await SetGroupsOfJanAsync(admin, 2);

            Assert.That(await GetMessagesAsync(parent), Is.EqualTo("parent: Hello"));
            Assert.That((await parent.PostAsJsonAsync(MessagesUrl, new { content = "Anyone?" })).StatusCode,
                Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That((await teacher.GetAsync(MessagesUrl)).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That((await teacher.PostAsJsonAsync(MessagesUrl, new { content = "Hi" })).StatusCode,
                Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That((await teacher.PutAsJsonAsync("/api/conversations/1/read", new { lastMessageId = 1 })).StatusCode,
                Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(await CountUnreadAsync(teacher), Is.Zero);
        }

        private const string HubUrl = "/api/hubs/messages";

        // Collects the ids of children whose conversations have changed, and 0 for announcements.
        private async Task<(HubConnection Connection, ChannelReader<int> Changes)> ListenAsync(HttpClient client)
        {
            var changes = Channel.CreateUnbounded<int>();
            var connection = new HubConnectionBuilder()
                .WithUrl(new Uri(_factory.Server.BaseAddress, HubUrl), options =>
                {
                    options.Transports = HttpTransportType.LongPolling;
                    options.HttpMessageHandlerFactory = _ => _factory.Server.CreateHandler();
                    // In the address, as browsers do it.
                    options.Url = new Uri($"{options.Url}?access_token={client.DefaultRequestHeaders.Authorization!.Parameter}");
                })
                .Build();
            connection.On<int>("ConversationChanged", childId => changes.Writer.TryWrite(childId));
            connection.On("AnnouncementsChanged", () => changes.Writer.TryWrite(0));
            await connection.StartAsync();
            return (connection, changes.Reader);
        }

        [Test]
        public async Task Conversation_ShouldNotifyOnlyThePeopleWhoTakePartInIt()
        {
            await SetGroupsOfJanAsync(await LogInAsync("admin"), 1);
            var parent = await LogInAsync("parent");
            var teacher = await LogInAsync("teacher");
            var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10)).Token;
            var (parentConnection, parentChanges) = await ListenAsync(parent);
            var (teacherConnection, teacherChanges) = await ListenAsync(teacher);
            var (otherConnection, otherChanges) = await ListenAsync(await LogInAsync("otherparent"));
            await using var _ = parentConnection;
            await using var __ = teacherConnection;
            await using var ___ = otherConnection;

            var id = await SendAsync(parent, "Hello");
            Assert.That(await teacherChanges.ReadAsync(timeout), Is.EqualTo(1));
            Assert.That(await parentChanges.ReadAsync(timeout), Is.EqualTo(1));

            // Reading concerns only the reader.
            await teacher.PutAsJsonAsync("/api/conversations/1/read", new { lastMessageId = id });
            Assert.That(await teacherChanges.ReadAsync(timeout), Is.EqualTo(1));
            await Task.Delay(200, timeout);
            Assert.That(parentChanges.TryRead(out var _), Is.False);
            Assert.That(otherChanges.TryRead(out var _), Is.False);
        }

        [TestCase("parent", HttpStatusCode.OK)]
        [TestCase("admin", HttpStatusCode.OK)]
        [TestCase("guest", HttpStatusCode.Forbidden)]
        [TestCase(null, HttpStatusCode.Unauthorized)]
        public async Task Hub_ShouldRespectRoles(string? user, HttpStatusCode expected)
        {
            var token = user == null ? "" : (await LogInAsync(user)).DefaultRequestHeaders.Authorization!.Parameter;

            var response = await _factory.CreateClient()
                .PostAsync($"{HubUrl}/negotiate?negotiateVersion=1&access_token={token}", null);

            Assert.That(response.StatusCode, Is.EqualTo(expected));
        }

        [Test]
        public async Task TokenInTheAddress_ShouldWorkOnlyForTheHub()
        {
            var token = (await LogInAsync("parent")).DefaultRequestHeaders.Authorization!.Parameter;

            var response = await _factory.CreateClient().GetAsync($"/api/conversations?access_token={token}");

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        }

        private static async Task<int> AnnounceAsync(HttpClient client, int? groupId, string title)
        {
            var response = await client.PostAsJsonAsync("/api/announcements", new { groupId, title, content = "Details" });
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        }

        // "title for group: read/parents" for the staff and "title for group: isRead" for parents, from the newest.
        // What a teacher has not read is marked with "new".
        private static async Task<string> GetAnnouncementsAsync(HttpClient client)
        {
            var announcements = await client.GetFromJsonAsync<JsonElement>("/api/announcements");
            return string.Join("; ", announcements.EnumerateArray().Select(a =>
                $"{a.GetProperty("title")} for {(a.GetProperty("group").ValueKind == JsonValueKind.Null ? "all" : a.GetProperty("group"))}: "
                + (a.GetProperty("parentCount").ValueKind != JsonValueKind.Null
                    ? $"{a.GetProperty("readCount")}/{a.GetProperty("parentCount")}"
                      + (a.GetProperty("isRead").ValueKind == JsonValueKind.False ? " new" : "")
                    : a.GetProperty("isRead"))));
        }

        private static async Task<int> CountUnreadAnnouncementsAsync(HttpClient client) =>
            (await client.GetFromJsonAsync<JsonElement>("/api/announcements/unread")).GetProperty("count").GetInt32();

        [Test]
        public async Task Announcements_ShouldReachOnlyTheirGroupAndCountReaders()
        {
            var admin = await LogInAsync("admin");
            await SetGroupsOfJanAsync(admin, 1);
            var teacher = await LogInAsync("teacher");
            var parent = await LogInAsync("parent");
            // A parent without an accepted child gets nothing.
            var other = await LogInAsync("otherparent");

            var trip = await AnnounceAsync(teacher, 1, "  Trip  ");
            var secret = await AnnounceAsync(admin, 2, "Ladybirds");
            await AnnounceAsync(admin, null, "Closed");

            Assert.That(await GetAnnouncementsAsync(parent), Is.EqualTo("Closed for all: False; Trip for Motylki: False"));
            Assert.That(await GetAnnouncementsAsync(other), Is.Empty);
            Assert.That(await CountUnreadAnnouncementsAsync(parent), Is.EqualTo(2));

            foreach (var _ in new[] { 1, 2 })
            {
                var read = await parent.PutAsync($"/api/announcements/{trip}/read", null);
                Assert.That(read.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            }

            Assert.That((await parent.PutAsync($"/api/announcements/{secret}/read", null)).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That((await other.PutAsync($"/api/announcements/{trip}/read", null)).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(await CountUnreadAnnouncementsAsync(parent), Is.EqualTo(1));
            Assert.That(await GetAnnouncementsAsync(teacher), Is.EqualTo("Closed for all: 0/1 new; Trip for Motylki: 1/1"));
            Assert.That(await GetAnnouncementsAsync(admin),
                Is.EqualTo("Closed for all: 0/1; Ladybirds for Biedronki: 0/0; Trip for Motylki: 1/1"));

            // Someone who left the group is neither a recipient nor a reader.
            await SetGroupsOfJanAsync(admin);
            Assert.That(await GetAnnouncementsAsync(teacher), Is.EqualTo("Closed for all: 0/1 new; Trip for Motylki: 0/0"));
        }

        [Test]
        public async Task Announcements_ShouldCountAsUnreadForTeachersOfTheGroup()
        {
            var admin = await LogInAsync("admin");
            await admin.PutAsJsonAsync("/api/users/5/role", new { role = "Teacher" });
            var teacher = await LogInAsync("teacher");
            // Has no groups, so gets only what is for the whole preschool.
            var newTeacher = await LogInAsync("guest");
            var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10)).Token;
            var (teacherConnection, teacherChanges) = await ListenAsync(teacher);
            var (newConnection, newChanges) = await ListenAsync(newTeacher);
            await using var _ = teacherConnection;
            await using var __ = newConnection;

            var trip = await AnnounceAsync(admin, 1, "Trip");
            Assert.That(await teacherChanges.ReadAsync(timeout), Is.Zero);
            await Task.Delay(200, timeout);
            Assert.That(newChanges.TryRead(out var _), Is.False);
            var closed = await AnnounceAsync(admin, null, "Closed");
            Assert.That(await teacherChanges.ReadAsync(timeout), Is.Zero);
            Assert.That(await newChanges.ReadAsync(timeout), Is.Zero);
            // Their own announcement is not news.
            await AnnounceAsync(teacher, 1, "Photos");

            Assert.That(await CountUnreadAnnouncementsAsync(teacher), Is.EqualTo(2));
            Assert.That(await CountUnreadAnnouncementsAsync(newTeacher), Is.EqualTo(1));
            Assert.That((await newTeacher.PutAsync($"/api/announcements/{trip}/read", null)).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));

            Assert.That((await teacher.PutAsync($"/api/announcements/{closed}/read", null)).StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(await CountUnreadAnnouncementsAsync(teacher), Is.EqualTo(1));
            // The numbers are still only about parents.
            Assert.That(await GetAnnouncementsAsync(teacher),
                Is.EqualTo("Photos for Motylki: 0/0; Closed for all: 0/1; Trip for Motylki: 0/0 new"));
        }

        [TestCase("teacher", "{\"groupId\":2,\"title\":\"T\",\"content\":\"C\"}")]
        [TestCase("teacher", "{\"title\":\"T\",\"content\":\"C\"}")]
        [TestCase("admin", "{\"groupId\":99,\"title\":\"T\",\"content\":\"C\"}")]
        [TestCase("admin", "{\"title\":\" \",\"content\":\"C\"}")]
        [TestCase("admin", "{\"title\":\"T\"}")]
        public async Task AddAnnouncement_ShouldRejectInvalidRequests(string user, string json)
        {
            var response = await (await LogInAsync(user)).PostAsync("/api/announcements",
                new StringContent(json, System.Text.Encoding.UTF8, "application/json"));

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test]
        public async Task DeleteAnnouncement_ShouldBeForTheAuthorAndAdmins()
        {
            var admin = await LogInAsync("admin");
            await SetGroupsOfJanAsync(admin, 1);
            var teacher = await LogInAsync("teacher");
            var parent = await LogInAsync("parent");
            var closed = await AnnounceAsync(admin, null, "Closed");
            var trip = await AnnounceAsync(teacher, 1, "Trip");
            var photos = await AnnounceAsync(teacher, 1, "Photos");
            var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10)).Token;
            var (parentConnection, parentChanges) = await ListenAsync(parent);
            var (teacherConnection, teacherChanges) = await ListenAsync(teacher);
            await using var _ = parentConnection;
            await using var __ = teacherConnection;

            async Task<HttpStatusCode> Delete(HttpClient client, int id) =>
                (await client.DeleteAsync($"/api/announcements/{id}")).StatusCode;

            Assert.That(await Delete(teacher, closed), Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(await Delete(teacher, trip), Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(await parentChanges.ReadAsync(timeout), Is.Zero);
            Assert.That(await teacherChanges.ReadAsync(timeout), Is.Zero);
            Assert.That(await Delete(teacher, trip), Is.EqualTo(HttpStatusCode.NotFound));

            // The author learns that an admin has deleted the announcement.
            Assert.That(await Delete(admin, photos), Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(await teacherChanges.ReadAsync(timeout), Is.Zero);
            Assert.That(await GetAnnouncementsAsync(parent), Is.EqualTo("Closed for all: False"));
            Assert.That(await CountUnreadAnnouncementsAsync(parent), Is.EqualTo(1));
        }

        [TestCase("teacher", "Motylki")]
        [TestCase("admin", "Biedronki, Motylki")]
        public async Task AnnouncementGroups_ShouldBeThoseThePersonCanWriteTo(string user, string expected)
        {
            var groups = await (await LogInAsync(user)).GetFromJsonAsync<JsonElement>("/api/announcements/groups");

            Assert.That(string.Join(", ", groups.EnumerateArray().Select(g => g.GetProperty("name"))), Is.EqualTo(expected));
        }

        [Test]
        public async Task Announcement_ShouldNotifyItsParentsAndThenTheAuthor()
        {
            await SetGroupsOfJanAsync(await LogInAsync("admin"), 1);
            var parent = await LogInAsync("parent");
            var teacher = await LogInAsync("teacher");
            var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10)).Token;
            var (parentConnection, parentChanges) = await ListenAsync(parent);
            var (teacherConnection, teacherChanges) = await ListenAsync(teacher);
            var (otherConnection, otherChanges) = await ListenAsync(await LogInAsync("otherparent"));
            await using var _ = parentConnection;
            await using var __ = teacherConnection;
            await using var ___ = otherConnection;

            var id = await AnnounceAsync(teacher, 1, "Trip");
            Assert.That(await parentChanges.ReadAsync(timeout), Is.Zero);
            Assert.That(await teacherChanges.ReadAsync(timeout), Is.Zero);

            await parent.PutAsync($"/api/announcements/{id}/read", null);
            Assert.That(await parentChanges.ReadAsync(timeout), Is.Zero);
            Assert.That(await teacherChanges.ReadAsync(timeout), Is.Zero);
            await Task.Delay(200, timeout);
            Assert.That(otherChanges.TryRead(out var _), Is.False);
        }

        [Test]
        public async Task Messages_ShouldComeInPages()
        {
            await SetGroupsOfJanAsync(await LogInAsync("admin"), 1);
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<PreschoolDbContext>();
                db.Messages.AddRange(Enumerable.Range(1, 52).Select(id =>
                    new Message { Id = id, ChildId = 1, SenderId = 3, Content = $"{id}" }));
                db.SaveChanges();
            }

            var teacher = await LogInAsync("teacher");
            var newest = (await GetMessagesAsync(teacher)).Split("; ");
            Assert.That((newest.Length, newest[0], newest[^1]), Is.EqualTo((50, "parent: 3", "parent: 52")));
            Assert.That(await GetMessagesAsync(teacher, $"{MessagesUrl}?before=3"), Is.EqualTo("parent: 1; parent: 2"));
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase(null)]
        [TestCase("long")]
        public async Task SendMessage_ShouldRejectInvalidContent(string? content)
        {
            await SetGroupsOfJanAsync(await LogInAsync("admin"), 1);
            var parent = await LogInAsync("parent");

            var response = await parent.PostAsJsonAsync(MessagesUrl,
                new { content = content == "long" ? new string('a', 2001) : content });

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test]
        public async Task AddChild_ShouldRejectAFutureDateOfBirth()
        {
            var client = await LogInAsync("parent");

            var response = await client.PostAsJsonAsync("/api/children",
                new { firstName = "Zosia", lastName = "Test", dateOfBirth = "2999-01-01" });

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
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
        public async Task Review_ShouldBeChangedOnlyByItsAuthor()
        {
            var admin = await LogInAsync("admin");
            await admin.PutAsJsonAsync("/api/users/5/role", new { role = "Teacher" });
            var otherTeacher = await LogInAsync("guest");
            var teacher = await LogInAsync("teacher");
            var changed = new { content = "Sings well" };
            async Task<string?> GetContentAsync() =>
                (await teacher.GetFromJsonAsync<JsonElement>("/api/reviews/1")).GetProperty("content").GetString();

            foreach (var client in new[] { otherTeacher, admin })
            {
                Assert.That((await client.PutAsJsonAsync("/api/reviews/1", changed)).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            }
            Assert.That((await otherTeacher.DeleteAsync("/api/reviews/1")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            foreach (var content in new[] { " ", new string('x', 501) })
            {
                var invalid = await teacher.PutAsJsonAsync("/api/reviews/1", new { content });
                Assert.That(invalid.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            }
            Assert.That(await GetContentAsync(), Is.EqualTo("Great progress"));

            Assert.That((await teacher.PutAsJsonAsync("/api/reviews/1", changed)).StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(await GetContentAsync(), Is.EqualTo("Sings well"));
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
