using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NADRMS.Data;
using NADRMS.Models;
using System.Diagnostics;

namespace NADRMS.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var model = new DashboardViewModel
            {
                TotalStudents = await _context.Students.CountAsync(),
                TotalSubjects = await _context.Subjects.CountAsync(),
                TotalExams = await _context.Exams.CountAsync(),
                TotalUsers = await _context.Users.CountAsync(),
                TotalClasses = await _context.Classes.CountAsync(),
                TotalSections = await _context.Sections.CountAsync(),
                TotalResults = await _context.ExamResults.CountAsync(),
                TotalMarksEntries = await _context.Marks.CountAsync(),

                // সাম্প্রতিক ১০টি অ্যাক্টিভিটি লোড করা
                RecentActivities = await _context.ActivityLogs
                    .OrderByDescending(a => a.Timestamp)
                    .Take(10)
                    .ToListAsync()
            };

            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}