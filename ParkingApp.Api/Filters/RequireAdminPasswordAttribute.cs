using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;
using ParkingApp.Models.Helpers;

namespace ParkingApp.Api.Filters;

/// <summary>
/// Gates an action behind the shared admin password, supplied via the
/// X-Admin-Password header. Minimal, no-session check — matches "just a
/// password" for a trusted-LAN-only admin surface (see admin-spot-management
/// design.md for why this isn't full ASP.NET Core authentication).
/// </summary>
public class RequireAdminPasswordAttribute : Attribute, IAsyncActionFilter
{
    private const string HeaderName = "X-Admin-Password";

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var adminConfig = context.HttpContext.RequestServices.GetRequiredService<IOptions<AdminConfig>>().Value;

        var suppliedPassword = context.HttpContext.Request.Headers[HeaderName].ToString();

        if (string.IsNullOrEmpty(adminConfig.Password) ||
            !string.Equals(suppliedPassword, adminConfig.Password, StringComparison.Ordinal))
        {
            context.Result = new ObjectResult(ErrorMessages.Unauthorized) { StatusCode = 401 };
            return;
        }

        await next();
    }
}
