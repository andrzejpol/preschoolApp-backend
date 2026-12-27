using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;
using PreschoolApp.Controllers;
using PreschoolApp.DTO;
using PreschoolApp.Models;
using PreschoolApp.Services.Interfaces;

namespace PreschoolApp.Tests
{
    public class StudentsControllerTests
    {
        private Mock<IStudentService> _mockStudentService;
        private StudentsController _controller;

        [SetUp]
        public void SetUp()
        {
            _mockStudentService = new Mock<IStudentService>();
            _controller = new StudentsController(_mockStudentService.Object, Mock.Of<IUserService>());
        }

        [Test]
        public async Task GetAllStudents_ShouldReturnOkWithStudents()
        {
            // Arrange
            var parent = new User { Id = 3, FirstName = "Eve", LastName = "Doe" };
            var mockStudents = new List<Student>
            {
                new Student { StudentId = 1, FirstName = "John", LastName = "Doe", Parent = parent },
                new Student { StudentId = 2, FirstName = "Jane", LastName = "Smith", Parent = parent }
            };

            _mockStudentService.Setup(service => service.GetAllStudentsAsync())
                .ReturnsAsync(mockStudents);

            // Act
            var result = await _controller.GetAllStudents();

            // Assert
            Assert.That(result, Is.InstanceOf<OkObjectResult>());
            var okResult = result as OkObjectResult;
            Assert.That(okResult, Is.Not.Null);
            Assert.That(okResult.StatusCode, Is.EqualTo(200));
            var students = ((IEnumerable<StudentResponse>)okResult.Value!).ToList();
            Assert.That(students.Select(s => s.FirstName), Is.EqualTo(new[] { "John", "Jane" }));
            Assert.That(students[0].Parent.FirstName, Is.EqualTo("Eve"));
        }
    }
}