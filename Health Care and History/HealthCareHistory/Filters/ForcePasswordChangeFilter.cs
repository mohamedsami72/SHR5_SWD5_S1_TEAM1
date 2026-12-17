using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace HealthCareHistory.Filters;

public class ForcePasswordChangeFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext ctx, ActionExecutionDelegate next)
    {
        var user = ctx.HttpContext.User;
        if (user.Identity?.IsAuthenticated == true && user.FindFirst("mustchange")?.Value == "1")
        {
            var c = ctx.RouteData.Values["controller"] as string;
            var a = ctx.RouteData.Values["action"] as string;
            bool allowed = (c == "Account" && (a == "ChangePassword" || a == "Logout")) || (c == "Home" && a == "SetLang");
            if (!allowed)
            {
                ctx.Result = new RedirectToActionResult("ChangePassword", "Account", null);
                return;
            }
        }
        await next();
    }
}
