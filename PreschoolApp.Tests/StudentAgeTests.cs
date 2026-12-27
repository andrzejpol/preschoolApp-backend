using PreschoolApp.Models;

namespace PreschoolApp.Tests
{
    public class StudentAgeTests
    {
        [TestCase(0, 5)]
        [TestCase(-1, 5)]
        [TestCase(1, 4)]
        public void Age_ShouldChangeOnTheBirthday(int birthdayInDays, int expectedAge)
        {
            var student = new Student { DateOfBirth = DateTime.Today.AddDays(birthdayInDays).AddYears(-5) };

            Assert.That(student.Age, Is.EqualTo(expectedAge));
        }
    }
}
