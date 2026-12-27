namespace PreschoolApp.Models;

// Role names for [Authorize(Roles = ...)], which only accepts constants.
public static class Roles
{
    public const string Admin = nameof(User.UserRole.Admin);
    public const string Staff = Admin + "," + nameof(User.UserRole.Teacher);
    public const string Everyone = Staff + "," + nameof(User.UserRole.Parent);
}
