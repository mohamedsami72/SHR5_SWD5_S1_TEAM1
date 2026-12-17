using System.Security.Claims;
using HealthCareHistory.Data;
using HealthCareHistory.Models;
using HealthCareHistory.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthCareHistory.Controllers;

public static class RoleSets { public const string Specialists = "Doctor,Pharmacist,Nurse,LabDoctor"; }

public abstract class BaseController : Controller
{
    protected readonly AppDbContext Db;
    protected readonly Loc L;
    protected readonly AuditService Audit;

    protected BaseController(AppDbContext db, Loc l, AuditService audit) { Db = db; L = l; Audit = audit; }

    protected int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    protected string RoleName => User.FindFirstValue(ClaimTypes.Role) ?? "";
    protected bool IsSpecialist => new[] { "Doctor", "Pharmacist", "Nurse", "LabDoctor" }.Contains(RoleName);

    protected async Task SignInAsync(AppUser u)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, u.Id.ToString()),
            new(ClaimTypes.Name, u.FullName),
            new(ClaimTypes.Role, u.Role.ToString()),
            new("mustchange", u.MustChangePassword ? "1" : "0")
        };
        var id = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(id));
    }

    protected async Task CloseOpenSessionsAsync(int specialistId)
    {
        var open = await Db.FileSessions.Where(s => s.SpecialistId == specialistId && s.ClosedAt == null).ToListAsync();
        foreach (var s in open) s.ClosedAt = DateTime.UtcNow;
        if (open.Count > 0) await Db.SaveChangesAsync();
    }
}
