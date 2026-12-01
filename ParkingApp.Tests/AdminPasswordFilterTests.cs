using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ParkingApp.Api.Filters;
using ParkingApp.Models.Helpers;

namespace ParkingApp.Tests;

public sealed class AdminPasswordFilterTests
{
    private static ActionExecutingContext CreateContext(string? suppliedPassword, string configuredPassword)
    {
        var services = new ServiceCollection();
        services.AddSingleton(Options.Create(new AdminConfig { Password = configuredPassword }));
        var httpContext = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };

        if (suppliedPassword is not null)
        {
            httpContext.Request.Headers["X-Admin-Password"] = suppliedPassword;
        }

        var actionContext = new Microsoft.AspNetCore.Mvc.ActionContext(
            httpContext, new RouteData(), new ActionDescriptor());

        return new ActionExecutingContext(
            actionContext,
            [],
            new Dictionary<string, object?>(),
            controller: new object());
    }

    private static Task<ActionExecutedContext> Next() =>
        Task.FromResult(new ActionExecutedContext(
            new Microsoft.AspNetCore.Mvc.ActionContext(
                new DefaultHttpContext(), new RouteData(), new ActionDescriptor()),
            [],
            controller: new object()));

    [Fact]
    public async Task Correct_password_allows_the_action()
    {
        var filter = new RequireAdminPasswordAttribute();
        var context = CreateContext("secret", "secret");

        await filter.OnActionExecutionAsync(context, Next);

        Assert.Null(context.Result);
    }

    [Fact]
    public async Task Missing_password_is_rejected()
    {
        var filter = new RequireAdminPasswordAttribute();
        var context = CreateContext(null, "secret");

        await filter.OnActionExecutionAsync(context, Next);

        var result = Assert.IsType<Microsoft.AspNetCore.Mvc.ObjectResult>(context.Result);
        Assert.Equal(401, result.StatusCode);
        Assert.Same(ErrorMessages.Unauthorized, result.Value);
    }

    [Fact]
    public async Task Wrong_password_is_rejected()
    {
        var filter = new RequireAdminPasswordAttribute();
        var context = CreateContext("wrong", "secret");

        await filter.OnActionExecutionAsync(context, Next);

        var result = Assert.IsType<Microsoft.AspNetCore.Mvc.ObjectResult>(context.Result);
        Assert.Equal(401, result.StatusCode);
    }

    [Fact]
    public async Task Empty_configured_password_rejects_everything()
    {
        var filter = new RequireAdminPasswordAttribute();
        var context = CreateContext("", "");

        await filter.OnActionExecutionAsync(context, Next);

        Assert.NotNull(context.Result);
    }
}
