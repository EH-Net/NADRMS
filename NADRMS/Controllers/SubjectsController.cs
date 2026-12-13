using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NADRMS.Data;
using NADRMS.Models;

namespace NADRMS.Controllers
{
    [Authorize(Roles = "SuperAdmin,Teacher,OfficeOperator")]
    public class SubjectsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SubjectsController(ApplicationDbContext context)
        {
            _context = context;
        }
       
        // GET: Subjects (With Search Filter)
        public async Task<IActionResult> Index(int? classId)
        {
            // ViewBag-এ ক্লাস লিস্ট পাঠানো হচ্ছে ড্রপডাউনের জন্য
            ViewBag.ClassList = new SelectList(await _context.Classes.ToListAsync(), "Id", "ClassName", classId);

            // কুয়েরি তৈরি করা
            var query = _context.Subjects.Include(s => s.Class).AsQueryable();

            // যদি ক্লাস সিলেক্ট করা থাকে, তবে ফিল্টার করা
            if (classId.HasValue && classId > 0)
            {
                query = query.Where(s => s.ClassId == classId);
            }

            var subjects = await query.ToListAsync();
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
            if (ModelState.IsValid)
            {
                // Optional validation based on WrittenOnly/IsPractical
                if (model.WrittenOnly)
                {
                    model.CQFullMark = 0;
                    model.MCQFullMark = 0;
                }
                else
                {
                    model.WrittenFullMark = 0;
                }

                if (!model.IsPractical)
                {
                    model.PracticalFullMark = 0;
                }

                var subject = new Subject
                {
                    SubjectName = model.SubjectName,                   
                    SubjectOrder = model.SubjectOrder,
                    ClassId = model.ClassId,
                    IsOptional = model.IsOptional,
                    WrittenOnly = model.WrittenOnly,
                    WrittenFullMark = model.WrittenFullMark,
                    CQFullMark = model.CQFullMark,
                    MCQFullMark = model.MCQFullMark,
                    IsPractical = model.IsPractical,
                    PracticalFullMark = model.PracticalFullMark,
                    Group = model.Group,
                     // Audit Trail Data
                    CreatedBy = User.Identity?.Name,
                    CreatedAt = DateTime.Now
                };

                _context.Add(subject);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Subject created successfully!";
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
                SubjectOrder = subject.SubjectOrder,
                ClassId = subject.ClassId,
                IsOptional = subject.IsOptional,
                WrittenOnly = subject.WrittenOnly,
                WrittenFullMark = subject.WrittenFullMark,
                CQFullMark = subject.CQFullMark,
                MCQFullMark = subject.MCQFullMark,
                IsPractical = subject.IsPractical,
                PracticalFullMark = subject.PracticalFullMark,
                Group = subject.Group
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

            if (ModelState.IsValid)
            {
                try
                {
                    var subject = await _context.Subjects.FindAsync(id);
                    if (subject == null) return NotFound();

                    // Optional validation
                    if (model.WrittenOnly)
                    {
                        model.CQFullMark = 0;
                        model.MCQFullMark = 0;
                    }
                    else
                    {
                        model.WrittenFullMark = 0;
                    }

                    if (!model.IsPractical)
                    {
                        model.PracticalFullMark = 0;
                    }

                    subject.SubjectName = model.SubjectName;                   
                    subject.SubjectOrder = model.SubjectOrder;
                    subject.ClassId = model.ClassId;
                    subject.IsOptional = model.IsOptional;
                    subject.WrittenOnly = model.WrittenOnly;
                    subject.WrittenFullMark = model.WrittenFullMark;
                    subject.CQFullMark = model.CQFullMark;
                    subject.MCQFullMark = model.MCQFullMark;
                    subject.IsPractical = model.IsPractical;
                    subject.PracticalFullMark = model.PracticalFullMark;
                    subject.Group = model.Group;
                    // Audit Trail Data
                    subject.UpdatedBy = User.Identity?.Name;
                    subject.UpdatedAt = DateTime.Now;

                    _context.Update(subject);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Subject updated successfully!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!SubjectExists(model.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }

            PopulateClassDropdown(model);
            return View(model);
        }

        // GET: Subjects/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var subject = await _context.Subjects
                .Include(s => s.Class)
                .FirstOrDefaultAsync(m => m.Id == id);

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
                TempData["Success"] = "Subject deleted successfully!";
            }
            return RedirectToAction(nameof(Index));
        }

        private bool SubjectExists(int id)
        {
            return _context.Subjects.Any(e => e.Id == id);
        }

        private void PopulateClassDropdown(SubjectViewModel model)
        {
            model.ClassList = _context.Classes
                .Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.ClassName
                }).ToList();
        }
    }
}