using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NADRMS.Data;
using NADRMS.Models;

namespace NADRMS.Controllers
{
    [Authorize]
    public class ExamsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ExamsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Exams
        public async Task<IActionResult> Index()
        {
            var exams = await _context.Exams.ToListAsync();
            return View(exams);
        }

        // GET: Exams/Create
        public IActionResult Create()
        {
            return View(new ExamViewModel());
        }

        // POST: Exams/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ExamViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Check if exam with same name and session exists
                var existingExam = await _context.Exams.AnyAsync(e => e.ExamName == model.ExamName && e.Session == model.Session);
                if (existingExam)
                {
                    ModelState.AddModelError("ExamName", "An exam with this name and session already exists.");
                    return View(model);
                }

                var exam = new Exam
                {
                    ExamName = model.ExamName,
                    Session = model.Session,
                    ExamDate = model.ExamDate
                };

                _context.Add(exam);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Exam created successfully!";
                return RedirectToAction(nameof(Index));
            }
            return View(model);
        }

        // GET: Exams/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var exam = await _context.Exams.FindAsync(id);
            if (exam == null) return NotFound();

            var model = new ExamViewModel
            {
                Id = exam.Id,
                ExamName = exam.ExamName,
                Session = exam.Session,
                ExamDate = exam.ExamDate
            };

            return View(model);
        }

        // POST: Exams/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ExamViewModel model)
        {
            if (id != model.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    var exam = await _context.Exams.FindAsync(id);
                    if (exam == null) return NotFound();

                    var existingExam = await _context.Exams.AnyAsync(e => e.Id != id && e.ExamName == model.ExamName && e.Session == model.Session);
                    if (existingExam)
                    {
                        ModelState.AddModelError("ExamName", "An exam with this name and session already exists.");
                        return View(model);
                    }

                    exam.ExamName = model.ExamName;
                    exam.Session = model.Session;
                    exam.ExamDate = model.ExamDate;

                    _context.Update(exam);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Exam updated successfully!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ExamExists(model.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(model);
        }

        // GET: Exams/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var exam = await _context.Exams.FirstOrDefaultAsync(m => m.Id == id);
            if (exam == null) return NotFound();

            return View(exam);
        }

        // POST: Exams/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var exam = await _context.Exams.FindAsync(id);
            if (exam != null)
            {
                _context.Exams.Remove(exam);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Exam deleted successfully!";
            }
            return RedirectToAction(nameof(Index));
        }

        private bool ExamExists(int id)
        {
            return _context.Exams.Any(e => e.Id == id);
        }

        // GET: Exams/ManageSubjects/5
       
        // GET: Exams/ManageSubjects/5 (Modified to load ClassList)
        public async Task<IActionResult> ManageSubjects(int? id)
        {
            if (id == null) return NotFound();

            var exam = await _context.Exams
                .Include(e => e.ExamSubjects)
                .ThenInclude(es => es.Subject)
                .ThenInclude(s => s.Class)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (exam == null) return NotFound();

            ViewBag.ExamId = exam.Id;
            ViewBag.ExamName = exam.ExamName;
            ViewBag.ClassList = await _context.Classes.ToListAsync(); // Pass Class List for dropdown

            var assignedSubjects = exam.ExamSubjects.ToList();
            return View(assignedSubjects);
        }

        // POST: Exams/AssignSubject
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignSubject(int ExamId, int SubjectId)
        {
            if (SubjectId == 0)
            {
                TempData["Error"] = "Please select a subject.";
                return RedirectToAction(nameof(ManageSubjects), new { id = ExamId });
            }

            var subject = await _context.Subjects.FindAsync(SubjectId);
            if (subject == null) return NotFound();

            // Check if already assigned
            var exists = await _context.ExamSubjects.AnyAsync(es => es.ExamId == ExamId && es.SubjectId == SubjectId);
            if (exists)
            {
                TempData["Error"] = "This subject is already assigned to this exam.";
                return RedirectToAction(nameof(ManageSubjects), new { id = ExamId });
            }

            var examSubject = new ExamSubject
            {
                ExamId = ExamId,
                ClassId = subject.ClassId,
                SubjectId = SubjectId
            };

            _context.ExamSubjects.Add(examSubject);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Subject assigned successfully!";
            return RedirectToAction(nameof(ManageSubjects), new { id = ExamId });
        }

        [HttpGet]
        public async Task<JsonResult> GetSubjectsByClassForExam(int classId, int examId)
        {
            var subjects = await _context.Subjects
                .Where(s => s.ClassId == classId)
                .Select(s => new { id = s.Id, name = s.SubjectName })
                .ToListAsync();

            var assignedSubjectIds = await _context.ExamSubjects
                .Where(es => es.ExamId == examId && es.ClassId == classId)
                .Select(es => es.SubjectId)
                .ToListAsync();

            // যে সাবজেক্টগুলো আগেই এসাইন করা আছে, সেগুলোকে চিহ্নিত করা
            var result = subjects.Select(s => new
            {
                id = s.id,
                name = s.name,
                isAssigned = assignedSubjectIds.Contains(s.id)
            }).ToList();

            return Json(result);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignBulkSubjects(int ExamId, int ClassId, List<int> SubjectIds)
        {
            if (SubjectIds == null || !SubjectIds.Any())
            {
                TempData["Error"] = "Please select at least one subject.";
                return RedirectToAction(nameof(ManageSubjects), new { id = ExamId });
            }

            var existingSubjectIds = await _context.ExamSubjects
                .Where(es => es.ExamId == ExamId && es.ClassId == ClassId)
                .Select(es => es.SubjectId)
                .ToListAsync();

            var newExamSubjects = new List<ExamSubject>();

            foreach (var subjectId in SubjectIds)
            {
                if (!existingSubjectIds.Contains(subjectId))
                {
                    newExamSubjects.Add(new ExamSubject
                    {
                        ExamId = ExamId,
                        ClassId = ClassId,
                        SubjectId = subjectId
                    });
                }
            }

            if (newExamSubjects.Any())
            {
                _context.ExamSubjects.AddRange(newExamSubjects);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"{newExamSubjects.Count} subjects assigned successfully!";
            }
            else
            {
                TempData["Error"] = "Selected subjects are already assigned.";
            }

            return RedirectToAction(nameof(ManageSubjects), new { id = ExamId });
        }
        // POST: Exams/RemoveSubject
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveSubject(int id, int examId)
        {
            var examSubject = await _context.ExamSubjects.FindAsync(id);
            if (examSubject != null)
            {
                _context.ExamSubjects.Remove(examSubject);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Subject removed successfully!";
            }
            return RedirectToAction(nameof(ManageSubjects), new { id = examId });
        }

        // API: Get Subjects by Class
        [HttpGet]
        public async Task<JsonResult> GetSubjectsByClass(int classId)
        {
            var subjects = await _context.Subjects
                .Where(s => s.ClassId == classId)
                .Select(s => new { id = s.Id, name = s.SubjectName })
                .ToListAsync();
            return Json(subjects);
        }

    }
}