using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NADRMS.Data;
using NADRMS.Models;
using NADRMS.Services;

namespace NADRMS.Controllers
{
    [Authorize(Roles = "SuperAdmin,Teacher,OfficeOperator")]
    public class SubjectsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IActivityLogService _logService;

        public SubjectsController(ApplicationDbContext context, IActivityLogService logService)
        {
            _context = context;
            _logService = logService;
        }

        // GET: Subjects
        public async Task<IActionResult> Index(int? classId)
        {
            ViewBag.ClassList = new SelectList(
                await _context.Classes.OrderBy(c => c.ClassOrder).ThenBy(c => c.Id).ToListAsync(),
                "Id", "ClassName", classId);

            var query = _context.Subjects.Include(s => s.Class).AsQueryable();
            if (classId.HasValue && classId > 0) query = query.Where(s => s.ClassId == classId);

            var subjects = await query
                .OrderBy(s => s.Class!.ClassOrder)
                .ThenBy(s => s.SubjectOrder)
                .ThenBy(s => s.Id)
                .ToListAsync();

            return View(subjects);
        }

        // GET: Subjects/Create
        public IActionResult Create()
        {
            var model = new SubjectViewModel();
            PopulateClassDropdown(model);
            return View(model);
        }

        // POST: Subjects/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SubjectViewModel model)
        {
            if (model.IsTwoPaper && (!model.PaperNo.HasValue || model.PaperNo == 0))
            {
                ModelState.AddModelError("PaperNo", "First Paper অথবা Second Paper সিলেক্ট করুন।");
            }

            if (ModelState.IsValid)
            {
                if (model.WrittenOnly) { model.CQFullMark = 0; model.MCQFullMark = 0; }
                else { model.WrittenFullMark = 0; }
                if (!model.IsPractical) model.PracticalFullMark = 0;

                string? paperGroup = null;
                string finalName = model.SubjectName.Trim();

                if (model.IsTwoPaper)
                {
                    // একই ক্লাসে একই পত্র আগে থেকে আছে কিনা চেক
                    string baseGroup = GetBasePaperGroup(finalName);
                    bool dup = await _context.Subjects.AnyAsync(s =>
                        s.ClassId == model.ClassId &&
                        s.PaperGroup == baseGroup &&
                        s.PaperNo == model.PaperNo!.Value);

                    if (dup)
                    {
                        ModelState.AddModelError("PaperNo", $"'{baseGroup}' এর {(model.PaperNo == 1 ? "First" : "Second")} Paper আগেই তৈরি করা আছে।");
                        PopulateClassDropdown(model);
                        return View(model);
                    }

                    paperGroup = baseGroup;
                    string suffix = model.PaperNo == 1 ? "1st Paper" : "2nd Paper";

                    // নামের শেষে ১ম/২য় পত্র না থাকলে স্বয়ংক্রিয়ভাবে যোগ করে দেওয়া
                    if (!finalName.Contains("1st", StringComparison.OrdinalIgnoreCase) &&
                        !finalName.Contains("2nd", StringComparison.OrdinalIgnoreCase) &&
                        !finalName.EndsWith("-I", StringComparison.OrdinalIgnoreCase) &&
                        !finalName.EndsWith("-II", StringComparison.OrdinalIgnoreCase))
                    {
                        finalName = $"{baseGroup} {suffix}";
                    }
                }

                var subject = new Subject
                {
                    SubjectName = finalName,
                    SubjectCode = model.SubjectCode,
                    SubjectOrder = model.SubjectOrder,
                    ClassId = model.ClassId,
                    Group = model.Group,
                    IsOptional = model.IsOptional,
                    WrittenOnly = model.WrittenOnly,
                    WrittenFullMark = model.WrittenFullMark,
                    CQFullMark = model.CQFullMark,
                    MCQFullMark = model.MCQFullMark,
                    IsPractical = model.IsPractical,
                    PracticalFullMark = model.PracticalFullMark,
                    PaperGroup = paperGroup,
                    PaperNo = model.IsTwoPaper ? model.PaperNo!.Value : 1
                };

                _context.Subjects.Add(subject);
                await _context.SaveChangesAsync();
                await _logService.LogAsync("Create", $"Created subject '{subject.SubjectName}'");
                TempData["Success"] = "বিষয় সফলভাবে সেভ হয়েছে!";
                return RedirectToAction(nameof(Index));
            }

            PopulateClassDropdown(model);
            return View(model);
        }

        // GET: Subjects/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var subject = await _context.Subjects.FindAsync(id);
            if (subject == null) return NotFound();

            var model = new SubjectViewModel
            {
                Id = subject.Id,
                SubjectName = subject.SubjectName,
                SubjectCode = subject.SubjectCode,
                SubjectOrder = subject.SubjectOrder,
                ClassId = subject.ClassId,
                Group = subject.Group,
                IsOptional = subject.IsOptional,
                WrittenOnly = subject.WrittenOnly,
                WrittenFullMark = subject.WrittenFullMark,
                CQFullMark = subject.CQFullMark,
                MCQFullMark = subject.MCQFullMark,
                IsPractical = subject.IsPractical,
                PracticalFullMark = subject.PracticalFullMark,
                IsTwoPaper = !string.IsNullOrWhiteSpace(subject.PaperGroup),
                PaperNo = subject.PaperNo
            };

            PopulateClassDropdown(model);
            return View(model);
        }

        // POST: Subjects/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, SubjectViewModel model)
        {
            if (id != model.Id) return NotFound();

            if (model.IsTwoPaper && (!model.PaperNo.HasValue || model.PaperNo == 0))
            {
                ModelState.AddModelError("PaperNo", "First Paper অথবা Second Paper সিলেক্ট করুন।");
            }

            if (ModelState.IsValid)
            {
                var subject = await _context.Subjects.FindAsync(id);
                if (subject == null) return NotFound();

                if (model.WrittenOnly) { model.CQFullMark = 0; model.MCQFullMark = 0; }
                else { model.WrittenFullMark = 0; }
                if (!model.IsPractical) model.PracticalFullMark = 0;

                subject.SubjectName = model.SubjectName;
                subject.SubjectCode = model.SubjectCode;
                subject.SubjectOrder = model.SubjectOrder;
                subject.ClassId = model.ClassId;
                subject.Group = model.Group;
                subject.IsOptional = model.IsOptional;
                subject.WrittenOnly = model.WrittenOnly;
                subject.WrittenFullMark = model.WrittenFullMark;
                subject.CQFullMark = model.CQFullMark;
                subject.MCQFullMark = model.MCQFullMark;
                subject.IsPractical = model.IsPractical;
                subject.PracticalFullMark = model.PracticalFullMark;

                if (model.IsTwoPaper)
                {
                    string baseGroup = GetBasePaperGroup(model.SubjectName);
                    subject.PaperGroup = baseGroup;
                    subject.PaperNo = model.PaperNo!.Value;
                }
                else
                {
                    subject.PaperGroup = null;
                    subject.PaperNo = 1;
                }

                _context.Update(subject);
                await _context.SaveChangesAsync();
                TempData["Success"] = "বিষয় আপডেট হয়েছে!";
                return RedirectToAction(nameof(Index));
            }

            PopulateClassDropdown(model);
            return View(model);
        }

        // GET: Subjects/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var subject = await _context.Subjects.Include(s => s.Class).FirstOrDefaultAsync(m => m.Id == id);
            if (subject == null) return NotFound();
            return View(subject);
        }

        // POST: Subjects/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var subject = await _context.Subjects.FindAsync(id);
            if (subject != null)
            {
                _context.Subjects.Remove(subject);
                await _context.SaveChangesAsync();
                TempData["Success"] = "বিষয় ডিলিট হয়েছে!";
            }
            return RedirectToAction(nameof(Index));
        }

        private void PopulateClassDropdown(SubjectViewModel model)
        {
            model.ClassList = _context.Classes
                .OrderBy(c => c.ClassOrder).ThenBy(c => c.Id)
                .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.ClassName })
                .ToList();
        }

        // "Bangla 1st Paper" / "Bangla-I" → "Bangla"
        private string GetBasePaperGroup(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "TwoPaper";

            string clean = name.Trim();
            string[] suffixes = {
                " 1st Paper", " 2nd Paper", "1st Paper", "2nd Paper",
                " - 1st Paper", " - 2nd Paper",
                "-I", "-II", "-1", "-2", " 1st", " 2nd"
            };

            foreach (var suf in suffixes)
            {
                if (clean.EndsWith(suf, StringComparison.OrdinalIgnoreCase))
                    return clean[..^suf.Length].Trim();
            }
            return clean;
        }
    }
}