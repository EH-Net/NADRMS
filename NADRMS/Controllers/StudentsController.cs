using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NADRMS.Data;
using NADRMS.Models;
using NADRMS.Services;
using Microsoft.AspNetCore.Hosting;


namespace NADRMS.Controllers
{
    [Authorize(Roles = "SuperAdmin,Teacher,OfficeOperator")]
    public class StudentsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IActivityLogService _logService;
        private readonly IWebHostEnvironment _env;


        public StudentsController(ApplicationDbContext context, IActivityLogService logService, IWebHostEnvironment env)
        {
            _context = context;
            _logService = logService;
            _env = env;
        }

        // GET: Students (With Search Filter)
        public async Task<IActionResult> Index(int? classId, int? sectionId, string session, string roll, string name)
        {
            // ক্লাসগুলো ClassOrder অনুযায়ী সাজানো
            var orderedClasses = await _context.Classes
                .OrderBy(c => c.ClassOrder)
                .ThenBy(c => c.Id)
                .ToListAsync();

            ViewBag.ClassList = new SelectList(orderedClasses, "Id", "ClassName", classId);

            if (classId.HasValue)
            {
                ViewBag.SectionList = new SelectList(
                    await _context.Sections.Where(s => s.ClassId == classId).ToListAsync(),
                    "Id", "SectionName", sectionId);
            }
            else
            {
                ViewBag.SectionList = new SelectList(new List<Section>(), "Id", "SectionName");
            }

            ViewBag.SessionList = new SelectList(
                await _context.Students.Select(s => s.Session).Distinct().ToListAsync(), session);

            var query = _context.Students
                .Include(s => s.Class)
                .Include(s => s.Section)
                .AsQueryable();

            if (classId.HasValue && classId > 0)
                query = query.Where(s => s.ClassId == classId);

            if (sectionId.HasValue && sectionId > 0)
                query = query.Where(s => s.SectionId == sectionId);

            if (!string.IsNullOrEmpty(session))
                query = query.Where(s => s.Session == session);

            if (!string.IsNullOrEmpty(roll))
                query = query.Where(s => s.Roll.Contains(roll));

            if (!string.IsNullOrEmpty(name))
                query = query.Where(s => s.Name.Contains(name));

            var studentsList = await query.ToListAsync();
            var students = studentsList
                .OrderBy(s =>
                {
                    int rollNumber;
                    return int.TryParse(s.Roll, out rollNumber) ? rollNumber : int.MaxValue;
                })
                .ToList();

            return View(students);
        }
        private async Task<string?> SavePhotoAsync(IFormFile? photoFile)
        {
            if (photoFile == null || photoFile.Length == 0) return null;

            // ফোল্ডার তৈরি
            string uploadsFolder = Path.Combine(_env.WebRootPath, "images", "students");
            if (!Directory.Exists(uploadsFolder))
                Directory.CreateDirectory(uploadsFolder);

            // এক্সটেনশন চেক
            string ext = Path.GetExtension(photoFile.FileName).ToLower();
            string[] allowed = { ".jpg", ".jpeg", ".png", ".webp" };
            if (!allowed.Contains(ext)) return null;

            // ফাইলের নাম (unique)
            string fileName = $"{Guid.NewGuid():N}{ext}";
            string filePath = Path.Combine(uploadsFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await photoFile.CopyToAsync(stream);
            }

            return $"/images/students/{fileName}";
        }
        // GET: Students/Create
        public IActionResult Create()
        {
            var model = new StudentViewModel();
            PopulateDropDowns(model);
            return View(model);
        }

        // POST: Students/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(StudentViewModel model)
        {
            if (ModelState.IsValid)
            {
                var existingStudent = await _context.Students.AnyAsync(s =>
                    s.ClassId == model.ClassId &&
                    s.SectionId == model.SectionId &&
                    s.Roll == model.Roll &&
                    s.Session == model.Session);

                if (existingStudent)
                {
                    ModelState.AddModelError("Roll", "This Roll already exists in this Class, Section and Session.");
                    PopulateDropDowns(model);
                    return View(model);
                }
                string? photoPath = await SavePhotoAsync(model.PhotoFile);
                var student = new Student
                {
                    Name = model.Name,
                    FatherName = model.FatherName,
                    MotherName = model.MotherName,
                    Gender = model.Gender, // <-- নতুন যোগ করুন
                    ClassId = model.ClassId,
                    SectionId = model.SectionId,
                    Roll = model.Roll,
                    Session = model.Session,
                    Group = model.Group,
                    PhotoPath = photoPath, // <-- নতুন যোগ
                    CreatedBy = User.Identity?.Name,
                    CreatedAt = DateTime.Now
                };

                _context.Add(student);
                await _context.SaveChangesAsync();
                await _logService.LogAsync("Create", $"Created student {student.Name} (Roll: {student.Roll})");
                TempData["Success"] = "Student created successfully!";
                return RedirectToAction(nameof(Index));
            }

            PopulateDropDowns(model);
            return View(model);
        }

        // GET: Students/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var student = await _context.Students.FindAsync(id);
            if (student == null) return NotFound();

            var model = new StudentViewModel
            {
                Id = student.Id,
                Name = student.Name,
                FatherName = student.FatherName,
                MotherName = student.MotherName,
                Gender = student.Gender, // <-- নতুন যোগ করুন
                ClassId = student.ClassId,
                SectionId = student.SectionId,
                Roll = student.Roll,
                Session = student.Session,
                Group = student.Group,
                ExistingPhotoPath = student.PhotoPath // <-- নতুন
            };

            PopulateDropDowns(model);
            return View(model);
        }

        // POST: Students/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, StudentViewModel model)
        {
            if (id != model.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    var student = await _context.Students.FindAsync(id);
                    if (student == null) return NotFound();

                    var existingStudent = await _context.Students.AnyAsync(s =>
                        s.Id != id &&
                        s.ClassId == model.ClassId &&
                        s.SectionId == model.SectionId &&
                        s.Roll == model.Roll &&
                        s.Session == model.Session);

                    if (existingStudent)
                    {
                        ModelState.AddModelError("Roll", "This Roll already exists in this Class, Section and Session.");
                        PopulateDropDowns(model);
                        return View(model);
                    }

                  
                    // পুরোনো ছবি থাকলে রাখা, নতুন দিলে রিপ্লেস
                    if (model.PhotoFile != null && model.PhotoFile.Length > 0)
                    {
                        string? newPhoto = await SavePhotoAsync(model.PhotoFile);
                        if (!string.IsNullOrEmpty(newPhoto))
                        {
                            // পুরোনো ফাইল ডিলিট
                            if (!string.IsNullOrEmpty(student.PhotoPath))
                            {
                                string oldFile = Path.Combine(_env.WebRootPath, student.PhotoPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                                if (System.IO.File.Exists(oldFile))
                                    System.IO.File.Delete(oldFile);
                            }
                            student.PhotoPath = newPhoto;
                        }
                    }                    
                   
                    student.Name = model.Name;
                    student.FatherName = model.FatherName;
                    student.MotherName = model.MotherName;
                    student.Gender = model.Gender; 
                    student.ClassId = model.ClassId;
                    student.SectionId = model.SectionId;
                    student.Roll = model.Roll;
                    student.Session = model.Session;
                    student.Group = model.Group;

                    student.UpdatedBy = User.Identity?.Name;
                    student.UpdatedAt = DateTime.Now;

                    _context.Update(student);
                    await _context.SaveChangesAsync();
                    await _logService.LogAsync("Update", $"Updated student {student.Name} (Roll: {student.Roll})");
                    TempData["Success"] = "Student updated successfully!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!StudentExists(model.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }

            PopulateDropDowns(model);
            return View(model);
        }

        // POST: Students/BulkDelete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkDelete(List<int> studentIds)
        {
            if (studentIds == null || !studentIds.Any())
            {
                TempData["Error"] = "ডিলিট করার জন্য কোনো শিক্ষার্থী সিলেক্ট করা হয়নি।";
                return RedirectToAction(nameof(Index));
            }

            var students = await _context.Students
                .Where(s => studentIds.Contains(s.Id))
                .ToListAsync();

            if (!students.Any())
            {
                TempData["Error"] = "নির্বাচিত শিক্ষার্থীরা পাওয়া যায়নি।";
                return RedirectToAction(nameof(Index));
            }

            _context.Students.RemoveRange(students);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"{students.Count} জন শিক্ষার্থী সফলভাবে ডিলিট করা হয়েছে।";

            return RedirectToAction(nameof(Index));
        }

        // GET: Students/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var student = await _context.Students
                .Include(s => s.Class)
                .Include(s => s.Section)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (student == null) return NotFound();

            return View(student);
        }

        // POST: Students/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var student = await _context.Students.FindAsync(id);
            if (student != null)
            {
                _context.Students.Remove(student);
                await _context.SaveChangesAsync();
                await _logService.LogAsync("Delete", $"Deleted student {student.Name} (Roll: {student.Roll})");
                TempData["Success"] = "Student deleted successfully!";
            }
            return RedirectToAction(nameof(Index));
        }

        private bool StudentExists(int id)
        {
            return _context.Students.Any(e => e.Id == id);
        }

        // Helper method to load Dropdowns (ClassList ClassOrder অনুযায়ী)
        private void PopulateDropDowns(StudentViewModel model)
        {
            model.ClassList = _context.Classes
                .OrderBy(c => c.ClassOrder)
                .ThenBy(c => c.Id)
                .Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.ClassName
                }).ToList();

            if (model.ClassId > 0)
            {
                model.SectionList = _context.Sections
                    .Where(s => s.ClassId == model.ClassId)
                    .Select(s => new SelectListItem
                    {
                        Value = s.Id.ToString(),
                        Text = s.SectionName
                    }).ToList();
            }
            else
            {
                model.SectionList = new List<SelectListItem>();
            }
        }

        // API Endpoint for AJAX to load sections based on Class selection
        [HttpGet]
        public async Task<JsonResult> GetSectionsByClass(int classId)
        {
            var sections = await _context.Sections
                .Where(s => s.ClassId == classId)
                .Select(s => new { id = s.Id, name = s.SectionName })
                .ToListAsync();
            return Json(sections);
        }
    }
}