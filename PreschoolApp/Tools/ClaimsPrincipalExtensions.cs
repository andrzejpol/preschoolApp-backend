using System.Security.Claims;

namespace PreschoolApp.Tools;

public static class ClaimsPrincipalExtensions
{
    // The "Id" claim is set in AuthService when the token is created.
    public static int GetUserId(this ClaimsPrincipal user) => int.Parse(user.FindFirstValue("Id")!);
}
