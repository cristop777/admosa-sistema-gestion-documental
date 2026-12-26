
using Admosa.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;

namespace Admosa.Api.Middleware;

public class ActiveUserMiddleware
{
    private readonly RequestDelegate _next;

    public ActiveUserMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(
        HttpContext context,
        UserManager<ApplicationUser> userManager)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var userId = context.User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                context.Response.StatusCode =
                    StatusCodes.Status401Unauthorized;

                return;
            }

            var user = await userManager.FindByIdAsync(userId);

            if (user is null || !user.IsActive)
            {
                await context.SignOutAsync(
                    IdentityConstants.ApplicationScheme);

                context.Response.StatusCode =
                    StatusCodes.Status401Unauthorized;

                return;
            }
        }

        await _next(context);
    }
}
