using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using PreschoolApp.Models;

namespace PreschoolApp.Requests;

public class UpdateStudentStatusRequest
{
    [Required]
    [EnumDataType(typeof(Student.EnrollmentStatus))]
    [JsonConverter(typeof(JsonStringEnumConverter<Student.EnrollmentStatus>))]
    public Student.EnrollmentStatus? Status { get; set; }
}
