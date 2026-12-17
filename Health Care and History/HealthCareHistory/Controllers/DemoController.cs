using HealthCareHistory.Data;
using HealthCareHistory.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthCareHistory.Controllers;

public class DemoController : BaseController
{
    private readonly IConfiguration _cfg;
    public DemoController(AppDbContext db, Loc l, AuditService a, IConfiguration cfg) : base(db, l, a) { _cfg = cfg; }

    public async Task<IActionResult> Outbox()
    {
        if (!_cfg.GetValue<bool>("Demo:Enabled")) return NotFound();
        var list = await Db.SmsMessages.OrderByDescending(x => x.CreatedAt).Take(30).ToListAsync();
        return View(list);
    }
}
