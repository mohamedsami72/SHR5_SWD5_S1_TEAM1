using System.Text.RegularExpressions;
using HealthCareHistory.Data;
using HealthCareHistory.Models;
using HealthCareHistory.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthCareHistory.Controllers;

public class AccountController : BaseController
{
    private readonly CryptoService _crypto;
    private readonly PasswordService _pwd;
    private static readonly Regex NidRx = new(@"^\d{14}$");
    private static readonly Regex PhoneRx = new(@"^\+?\d{8,15}$");

    public AccountController(AppDbContext db, Loc l, AuditService a, CryptoService c, PasswordService p) : base(db, l, a)
    { _crypto = c; _pwd = p; }

    private static string Norm(string? s) => (s ?? "").Replace(" ", "").Replace("-", "").Trim();

   
    [HttpGet]
    public IActionResult Login()
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        return View(new LoginVm());
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginVm m)
    {
        var hash = _crypto.HashId(Norm(m.NationalId));
        var u = await Db.Users.FirstOrDefaultAsync(x => x.NationalIdHash == hash);
        var password = m.Password ?? "";
        bool ok = false, temp = false;
        if (u != null && u.IsActive)
        {
            if (_pwd.Verify(password, u.PasswordHash)) ok = true;
            else
            {
                var now = DateTime.UtcNow;
                var resets = await Db.PasswordResets.Where(r => r.UserId == u.Id && !r.Used && r.ExpiresAt > now).ToListAsync();
                foreach (var r in resets)
                    if (_pwd.Verify(password, r.TempHash)) { r.Used = true; temp = true; ok = true; break; }
            }
        }
        if (!ok)
        {
            await Audit.Log(u?.Id, "LoginFailed");
            ModelState.AddModelError(string.Empty, L["err_login"]);
            return View(m);
        }
        if (temp) u!.MustChangePassword = true;
        await Db.SaveChangesAsync();
        await SignInAsync(u!);
        await Audit.Log(u!.Id, "Login");
        return u.MustChangePassword ? RedirectToAction(nameof(ChangePassword)) : RedirectToAction("Index", "Home");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            await CloseOpenSessionsAsync(UserId);
            await Audit.Log(UserId, "Logout");
        }
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    
    [HttpGet] public IActionResult RegisterPatient() => View(new RegisterPatientVm());

    [HttpPost]
    public async Task<IActionResult> RegisterPatient(RegisterPatientVm m)
    {
        var nid = Norm(m.NationalId);
        var phone = Norm(m.Phone);
        if (!NidRx.IsMatch(nid)) ModelState.AddModelError(string.Empty, L["err_nid"]);
        if (string.IsNullOrWhiteSpace(m.FullName)) ModelState.AddModelError(string.Empty, L["err_name"]);
        if (!PhoneRx.IsMatch(phone)) ModelState.AddModelError(string.Empty, L["err_phone"]);
        if (!PasswordService.IsStrong(m.Password)) ModelState.AddModelError(string.Empty, L["err_pwd_weak"]);
        if (m.Password != m.Confirm) ModelState.AddModelError(string.Empty, L["err_pwd_match"]);
        var hash = _crypto.HashId(nid);
        if (ModelState.IsValid && await Db.Users.AnyAsync(x => x.NationalIdHash == hash))
            ModelState.AddModelError(string.Empty, L["err_exists"]);
        if (!ModelState.IsValid) return View(m);

        var u = new AppUser
        {
            FullName = m.FullName!.Trim(), NationalIdHash = hash, NationalIdEnc = _crypto.EncryptString(nid),
            Phone = phone, Address = m.Address?.Trim(), PasswordHash = _pwd.Hash(m.Password!),
            Role = UserRole.Patient, IsActive = true, AccessToken = PasswordService.RandomToken()
        };
        Db.Users.Add(u);
        await Db.SaveChangesAsync();
        await Audit.Log(u.Id, "RegisterPatient");
        TempData["ok"] = L["registered_ok"];
        return RedirectToAction(nameof(Login));
    }

    
    [HttpGet] public IActionResult RegisterSpecialist() => View(new RegisterSpecialistVm());

    [HttpPost]
    public async Task<IActionResult> RegisterSpecialist(RegisterSpecialistVm m)
    {
        var nid = Norm(m.NationalId);
        var phone = Norm(m.Phone);
        var license = (m.LicenseNumber ?? "").Trim().ToUpperInvariant();
        if (!NidRx.IsMatch(nid)) ModelState.AddModelError(string.Empty, L["err_nid"]);
        if (!PhoneRx.IsMatch(phone)) ModelState.AddModelError(string.Empty, L["err_phone"]);
        if (m.Role == UserRole.Patient) ModelState.AddModelError(string.Empty, L["err_role"]);
        if (!PasswordService.IsStrong(m.Password)) ModelState.AddModelError(string.Empty, L["err_pwd_weak"]);
        if (m.Password != m.Confirm) ModelState.AddModelError(string.Empty, L["err_pwd_match"]);
        if (!ModelState.IsValid) return View(m);

        var hash = _crypto.HashId(nid);
        var lic = await Db.LicensedProfessionals.FirstOrDefaultAsync(x => x.NationalIdHash == hash && x.LicenseNumber == license && x.Role == m.Role);
        if (lic == null)
        {
            await Audit.Log(null, "RegisterSpecialistRejected");
            ModelState.AddModelError(string.Empty, L["err_not_licensed"]);
            return View(m);
        }
        if (await Db.Users.AnyAsync(x => x.NationalIdHash == hash))
        {
            ModelState.AddModelError(string.Empty, L["err_exists"]);
            return View(m);
        }
        var u = new AppUser
        {
            FullName = lic.FullName, NationalIdHash = hash, NationalIdEnc = _crypto.EncryptString(nid),
            Phone = phone, PasswordHash = _pwd.Hash(m.Password!), Role = m.Role, IsActive = false, LicenseNumber = license
        };
        Db.Users.Add(u);
        await Db.SaveChangesAsync();

        var code = PasswordService.RandomCode();
        Db.PhoneVerifications.Add(new PhoneVerification { UserId = u.Id, CodeHash = _crypto.HashId(code + ":" + u.Id), ExpiresAt = DateTime.UtcNow.AddMinutes(10) });
        Db.SmsMessages.Add(new SmsMessage { Phone = phone, Body = $"Health Care and History - verification code: {code}" });
        await Db.SaveChangesAsync();
        await Audit.Log(u.Id, "RegisterSpecialist", m.Role.ToString());
        TempData["verifyUser"] = u.Id.ToString();
        return RedirectToAction(nameof(VerifyPhone));
    }

    [HttpGet]
    public IActionResult VerifyPhone()
    {
        if (TempData.Peek("verifyUser") == null) return RedirectToAction(nameof(RegisterSpecialist));
        return View(new VerifyVm());
    }

    [HttpPost]
    public async Task<IActionResult> VerifyPhone(VerifyVm m)
    {
        if (!int.TryParse(TempData.Peek("verifyUser") as string, out var uid)) return RedirectToAction(nameof(RegisterSpecialist));
        var v = await Db.PhoneVerifications.Where(x => x.UserId == uid && !x.Used && x.ExpiresAt > DateTime.UtcNow)
            .OrderByDescending(x => x.Id).FirstOrDefaultAsync();
        if (v == null || v.Attempts >= 5)
        {
            ModelState.AddModelError(string.Empty, L["err_code_expired"]);
            return View(new VerifyVm());
        }
        v.Attempts++;
        if (v.CodeHash != _crypto.HashId((m.Code ?? "").Trim() + ":" + uid))
        {
            await Db.SaveChangesAsync();
            ModelState.AddModelError(string.Empty, L["err_code"]);
            return View(new VerifyVm());
        }
        v.Used = true;
        var user = await Db.Users.FirstAsync(x => x.Id == uid);
        user.IsActive = true;
        await Db.SaveChangesAsync();
        TempData.Remove("verifyUser");
        await Audit.Log(uid, "PhoneVerified");
        TempData["ok"] = L["verified_ok"];
        return RedirectToAction(nameof(Login));
    }

    
    [HttpGet] public IActionResult Forgot() => View(new ForgotVm());

    [HttpPost]
    public async Task<IActionResult> Forgot(ForgotVm m)
    {
        var hash = _crypto.HashId(Norm(m.NationalId));
        var u = await Db.Users.FirstOrDefaultAsync(x => x.NationalIdHash == hash && x.IsActive);
        if (u != null && Norm(u.Phone) == Norm(m.Phone))
        {
            var temp = PasswordService.RandomPassword(10);
            Db.PasswordResets.Add(new PasswordReset { UserId = u.Id, TempHash = _pwd.Hash(temp), ExpiresAt = DateTime.UtcNow.AddMinutes(15) });
            Db.SmsMessages.Add(new SmsMessage { Phone = u.Phone, Body = $"Health Care and History - temporary password (15 min): {temp}" });
            await Db.SaveChangesAsync();
            await Audit.Log(u.Id, "PasswordResetRequested");
        }
        TempData["ok"] = L["forgot_sent"];
        return RedirectToAction(nameof(Login));
    }

   
    [Authorize, HttpGet] public IActionResult ChangePassword() => View(new ChangePasswordVm());

    [Authorize, HttpPost]
    public async Task<IActionResult> ChangePassword(ChangePasswordVm m)
    {
        var u = await Db.Users.FirstAsync(x => x.Id == UserId);
        if (!u.MustChangePassword && !_pwd.Verify(m.CurrentPassword ?? "", u.PasswordHash))
            ModelState.AddModelError(string.Empty, L["err_current_pwd"]);
        if (!PasswordService.IsStrong(m.NewPassword)) ModelState.AddModelError(string.Empty, L["err_pwd_weak"]);
        if (m.NewPassword != m.Confirm) ModelState.AddModelError(string.Empty, L["err_pwd_match"]);
        if (!ModelState.IsValid) return View(new ChangePasswordVm());
        u.PasswordHash = _pwd.Hash(m.NewPassword!);
        u.MustChangePassword = false;
        await Db.SaveChangesAsync();
        await SignInAsync(u);
        await Audit.Log(u.Id, "PasswordChanged");
        TempData["ok"] = L["pwd_changed"];
        return RedirectToAction("Index", "Home");
    }

    [Authorize, HttpGet] public IActionResult ChangePhone() => View(new ChangePhoneVm());

    [Authorize, HttpPost]
    public async Task<IActionResult> ChangePhone(ChangePhoneVm m)
    {
        var u = await Db.Users.FirstAsync(x => x.Id == UserId);
        var phone = Norm(m.NewPhone);
        if (!_pwd.Verify(m.Password ?? "", u.PasswordHash)) ModelState.AddModelError(string.Empty, L["err_current_pwd"]);
        if (!PhoneRx.IsMatch(phone)) ModelState.AddModelError(string.Empty, L["err_phone"]);
        if (!ModelState.IsValid) return View(new ChangePhoneVm());
        u.Phone = phone;
        await Db.SaveChangesAsync();
        await Audit.Log(u.Id, "PhoneChanged");
        TempData["ok"] = L["phone_changed"];
        return RedirectToAction("Index", "Home");
    }
}
