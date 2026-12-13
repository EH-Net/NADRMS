using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NADRMS.Data;

namespace NADRMS.Controllers
{
    [Authorize(Roles = "SuperAdmin")]
    public class ActivityLogController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ActivityLogController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string searchUser, string searchAction)
        {
            var query = _context.ActivityLogs.AsQueryable();

            if (!string.IsNullOrEmpty(searchUser))
            {
                query = query.Where(l => l.UserName.Contains(searchUser));
            }

            if (!string.IsNullOrEmpty(searchAction))
            {
                query = query.Where(l => l.Action == searchAction);
            }

            var logs = await query.OrderByDescending(l => l.Timestamp).Take(500).ToListAsync();

            ViewBag.SearchUser = searchUser;
            ViewBag.SearchAction = searchAction;

            return View(logs);
        }
    }
}