using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NADRMS.Data;
using NADRMS.Models;
using NADRMS.Services;

namespace NADRMS.Controllers
{
    [Authorize(Roles = "SuperAdmin")]
    public class ClassesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IActivityLogService _logService;

        public ClassesController(ApplicationDbContext context, IActivityLogService logService)
        {
            _context = context;
            _logService = logService;
        }

          // GET: Classes (সিরিয়াল অনুযায়ী সাজানো)
        public async Task<IActionResult> Index()
        {
            var classes = await _context.Classes
                .Include(c => c.Sections)
                .OrderBy(c => c.ClassOrder)
                .ThenBy(c => c.Id)
                .ToListAsync();

            return View(classes);
        }

        // GET: Classes/Create
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Classes model)
        {
            if (ModelState.IsValid)
            {
                var existingClass = await _context.Classes.AnyAsync(c => c.ClassName == model.ClassName);
                if (existingClass)
                {
                    ModelState.AddModelError("ClassName", "This class already exists.");
                    return View(model);
                }

                _context.Classes.Add(model);
                await _context.SaveChangesAsync();

                await _logService.LogAsync("Create", $"Created new class: {model.ClassName}");
                TempData["Success"] = "Class created successfully!";
                return RedirectToAction(nameof(Index));
            }
            return View(model);
        }

        // GET: Classes/AddSection/5
        public async Task<IActionResult> AddSection(int? id)
        {
            if (id == null) return NotFound();
            var classObj = await _context.Classes.FindAsync(id);
            if (classObj == null) return NotFound();

            ViewBag.ClassId = classObj.Id;
            ViewBag.ClassName = classObj.ClassName;
            return View();
        }

        // POST: Classes/AddSection
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddSection(int classId, string sectionName)
        {
            if (string.IsNullOrEmpty(sectionName))
            {
                TempData["Error"] = "Section name cannot be empty.";
                return RedirectToAction(nameof(AddSection), new { id = classId });
            }

            var section = new Section
            {
                ClassId = classId,
                SectionName = sectionName
            };

            _context.Sections.Add(section);
            await _context.SaveChangesAsync();

            await _logService.LogAsync("Create", $"Added section {sectionName} to class ID {classId}");
            TempData["Success"] = "Section added successfully!";
            return RedirectToAction(nameof(Index));
        }
        // GET: Classes/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var classObj = await _context.Classes.FindAsync(id);
            if (classObj == null) return NotFound();

            return View(classObj);
        }

        // POST: Classes/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Classes model)
        {
            if (id != model.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    var existingClass = await _context.Classes
                        .AnyAsync(c => c.Id != id && c.ClassName == model.ClassName);

                    if (existingClass)
                    {
                        ModelState.AddModelError("ClassName", "এই নামে ইতিমধ্যে একটি ক্লাস আছে।");
                        return View(model);
                    }

                    var classObj = await _context.Classes.FindAsync(id);
                    if (classObj == null) return NotFound();

                    classObj.ClassName = model.ClassName;
                    classObj.ClassOrder = model.ClassOrder;

                    _context.Update(classObj);
                    await _context.SaveChangesAsync();

                    await _logService.LogAsync("Update", $"Updated class: {classObj.ClassName} (Order: {classObj.ClassOrder})");
                    TempData["Success"] = "Class updated successfully!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ClassExists(model.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(model);
        }

        private bool ClassExists(int id)
        {
            return _context.Classes.Any(e => e.Id == id);
        }
       
    }
}