using HealthCareHistory.Data;
using HealthCareHistory.Services;
using Microsoft.AspNetCore.Mvc;

namespace HealthCareHistory.Controllers;

public class HomeController : BaseController
{
    public HomeController(AppDbContext db, Loc l, AuditService a) : base(db, l, a) { }

    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            if (RoleName == "Patient") return RedirectToAction("Index", "Patient");
            if (IsSpecialist) return RedirectToAction("Index", "Scan");
        }
        return View();
    }

    public IActionResult SetLang(string lang, string? returnUrl)
    {
        Response.Cookies.Append("lang", lang == "en" ? "en" : "ar",
            new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1), IsEssential = true });
        return LocalRedirect(!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : "/");
    }

    public IActionResult Denied() => View();
    public IActionResult Error() => View();
}
