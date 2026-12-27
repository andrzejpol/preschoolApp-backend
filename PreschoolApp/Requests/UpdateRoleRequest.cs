using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using PreschoolApp.Models;

namespace PreschoolApp.Requests;

public class UpdateRoleRequest
{
    [Required]
    [EnumDataType(typeof(User.UserRole))]
    [JsonConverter(typeof(JsonStringEnumConverter<User.UserRole>))]
    public User.UserRole? Role { get; set; }
}
