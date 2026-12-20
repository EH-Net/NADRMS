using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NADRMS.Data;
using NADRMS.Models;
using NADRMS.Services;

namespace NADRMS.Controllers
{
    [Authorize(Roles = "SuperAdmin")]
    public class SettingsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IActivityLogService _logService;

        public SettingsController(ApplicationDbContext context, IActivityLogService logService)
        {
            _context = context;
            _logService = logService;
        }

        // GET: Settings/Index
        public async Task<IActionResult> Index()
        {
            var general = await _context.SystemSettings.FirstOrDefaultAsync();
            if (general == null)
            {
                general = new SystemSetting();
                _context.SystemSettings.Add(general);
                await _context.SaveChangesAsync();
            }

            var policy = await _context.ResultPolicies.FirstOrDefaultAsync();
            if (policy == null)
            {
                policy = new ResultPolicy { PolicyName = "Default Policy", PassMark = 33.00m, FailIfAnySubjectFails = true, DecimalPlacesForGPA = 2 };
                _context.ResultPolicies.Add(policy);
                await _context.SaveChangesAsync();
            }

            var scale = await _context.GradingScales.Include(gs => gs.GradeRanges).FirstOrDefaultAsync();
            if (scale == null)
            {
                scale = new GradingScale { ScaleName = "Dakhil Grading" };
                _context.GradingScales.Add(scale);
                await _context.SaveChangesAsync();
            }

            var model = new SettingsViewModel
            {
                General = general,
                Policy = policy,
                Scale = scale,
                GradeRanges = scale.GradeRanges.OrderByDescending(g => g.MinPercentage).ToList(),
                TotalClasses = await _context.Classes.CountAsync(),
                TotalSections = await _context.Sections.CountAsync(),
                TotalSubjects = await _context.Subjects.CountAsync()
            };

            return View(model);
        }

        // POST: Settings/SaveGeneral
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveGeneral([Bind(Prefix = "General")] SystemSetting model)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "প্রতিষ্ঠানের তথ্য সঠিকভাবে পূরণ করুন।";
                return RedirectToAction(nameof(Index));
            }

            var setting = await _context.SystemSettings.FirstOrDefaultAsync();
            if (setting == null)
            {
                setting = new SystemSetting();
                _context.SystemSettings.Add(setting);
            }

            setting.MadrasahNameEn = model.MadrasahNameEn;
            setting.MadrasahNameBn = model.MadrasahNameBn;
            setting.BoardName = model.BoardName;
            setting.CurrentSession = model.CurrentSession;
            setting.PublishDateText = model.PublishDateText;
            setting.ControllerName = model.ControllerName;
            setting.SuperintendentName = model.SuperintendentName;
            setting.UpdatedAt = DateTime.Now;
            setting.UpdatedBy = User.Identity?.Name;

            await _context.SaveChangesAsync();
            await _logService.LogAsync("Update", "Updated General System Settings");

            TempData["Success"] = "প্রতিষ্ঠানের তথ্য ও সেশন সেটিংস সফলভাবে সেভ হয়েছে!";
            return RedirectToAction(nameof(Index));
        }

        // POST: Settings/SavePolicy
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SavePolicy(ResultPolicy model)
        {
            var policy = await _context.ResultPolicies.FirstOrDefaultAsync();
            if (policy == null)
            {
                policy = new ResultPolicy { PolicyName = "Default Policy" };
                _context.ResultPolicies.Add(policy);
            }

            policy.PassMark = model.PassMark > 0 ? model.PassMark : 33.00m;
            policy.FailIfAnySubjectFails = model.FailIfAnySubjectFails;
            policy.DecimalPlacesForGPA = model.DecimalPlacesForGPA is >= 0 and <= 4 ? model.DecimalPlacesForGPA : 2;

            await _context.SaveChangesAsync();
            await _logService.LogAsync("Update", $"Updated Result Policy (PassMark: {policy.PassMark}, FailIfAny: {policy.FailIfAnySubjectFails})");

            TempData["Success"] = "রেজাল্ট পলিসি সফলভাবে আপডেট হয়েছে!";
            return RedirectToAction(nameof(Index));
        }

        // POST: Settings/AddGradeRange
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddGradeRange(decimal minPercentage, decimal maxPercentage, string letterGrade, decimal gradePoint)
        {
            if (string.IsNullOrWhiteSpace(letterGrade) || maxPercentage < minPercentage)
            {
                TempData["Error"] = "গ্রেড রেঞ্জের তথ্য সঠিক নয়।";
                return RedirectToAction(nameof(Index));
            }

            var scale = await _context.GradingScales.FirstOrDefaultAsync();
            if (scale == null)
            {
                scale = new GradingScale { ScaleName = "Dakhil Grading" };
                _context.GradingScales.Add(scale);
                await _context.SaveChangesAsync();
            }

            var range = new GradeRange
            {
                GradingScaleId = scale.Id,
                MinPercentage = minPercentage,
                MaxPercentage = maxPercentage,
                LetterGrade = letterGrade.Trim(),
                GradePoint = gradePoint
            };

            _context.GradeRanges.Add(range);
            await _context.SaveChangesAsync();

            await _logService.LogAsync("Create", $"Added Grade Range: {letterGrade} ({minPercentage}% - {maxPercentage}%)");
            TempData["Success"] = "নতুন গ্রেড রেঞ্জ যোগ হয়েছে!";
            return RedirectToAction(nameof(Index));
        }

        // POST: Settings/EditGradeRange
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditGradeRange(int id, decimal minPercentage, decimal maxPercentage, string letterGrade, decimal gradePoint)
        {
            var range = await _context.GradeRanges.FindAsync(id);
            if (range == null)
            {
                TempData["Error"] = "গ্রেড রেঞ্জ পাওয়া যায়নি।";
                return RedirectToAction(nameof(Index));
            }

            range.MinPercentage = minPercentage;
            range.MaxPercentage = maxPercentage;
            range.LetterGrade = letterGrade.Trim();
            range.GradePoint = gradePoint;

            _context.Update(range);
            await _context.SaveChangesAsync();

            await _logService.LogAsync("Update", $"Updated Grade Range: {letterGrade} ({minPercentage}% - {maxPercentage}%)");
            TempData["Success"] = "গ্রেড রেঞ্জ আপডেট হয়েছে!";
            return RedirectToAction(nameof(Index));
        }

        // POST: Settings/DeleteGradeRange
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteGradeRange(int id)
        {
            var range = await _context.GradeRanges.FindAsync(id);
            if (range != null)
            {
                string grade = range.LetterGrade;
                _context.GradeRanges.Remove(range);
                await _context.SaveChangesAsync();
                await _logService.LogAsync("Delete", $"Deleted Grade Range: {grade}");
                TempData["Success"] = "গ্রেড রেঞ্জ ডিলিট হয়েছে!";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}