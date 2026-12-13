using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NADRMS.Data;
using NADRMS.Models;

namespace NADRMS.Controllers
{
    [Authorize(Roles = "SuperAdmin,Teacher")]
    public class MarksController : Controller
    {
        private readonly ApplicationDbContext _context;

        public MarksController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Marks/Entry
        public async Task<IActionResult> Entry(MarkSearchViewModel search)
        {
            var model = new MarkEntryPageViewModel { Search = search };
            await PopulateSearchDropdownsAsync(model.Search);

            if (search.ExamId.HasValue && search.ClassId.HasValue && search.SectionId.HasValue && search.SubjectId.HasValue)
            {
                model.ExamId = search.ExamId.Value;
                model.ClassId = search.ClassId.Value;
                model.SectionId = search.SectionId.Value;
                model.SubjectId = search.SubjectId.Value;

                // সিলেক্ট করা সাবজেক্টের ডিটেইলস বের করা
                model.SelectedSubject = await _context.Subjects.FindAsync(search.SubjectId.Value);

                // শিক্ষার্থীদের তালিকা বের করা (রোল অনুযায়ী সাজানো)
                var studentsList = await _context.Students
                    .Where(s => s.ClassId == search.ClassId && s.SectionId == search.SectionId)
                    .ToListAsync();

                // রোলকে Integer-এ কনভার্ট করে সাজানো
                var students = studentsList
                    .OrderBy(s => {
                        int rollNumber;
                        return int.TryParse(s.Roll, out rollNumber) ? rollNumber : int.MaxValue;
                    })
                    .ToList();

                // শিক্ষার্থীরা যদি ৯/১০ শ্রেণীর হয় এবং সাবজেক্টের গ্রুপ থাকে, তবে সেই গ্রুপের শিক্ষার্থীদের ফিল্টার করা
                if (model.SelectedSubject != null && !string.IsNullOrEmpty(model.SelectedSubject.Group))
                {
                    students = students.Where(s => s.Group == model.SelectedSubject.Group).ToList();
                }

                // সেভ করা নম্বর থাকলে তা বের করা
                var existingMarks = await _context.Marks
                    .Where(m => m.ExamId == search.ExamId && m.SubjectId == search.SubjectId)
                    .ToListAsync();

                foreach (var student in students)
                {
                    var mark = existingMarks.FirstOrDefault(m => m.StudentId == student.Id);

                    var studentVm = new StudentMarkEntryViewModel
                    {
                        StudentId = student.Id,
                        Roll = student.Roll,
                        StudentName = student.Name,
                        MarkId = mark?.Id,
                        WrittenMark = mark?.WrittenMark,
                        CQMark = mark?.CQMark,
                        MCQMark = mark?.MCQMark,
                        PracticalMark = mark?.PracticalMark,
                        TotalMarks = mark?.TotalMarks ?? 0
                    };
                    model.Students.Add(studentVm);
                }
            }

            return View(model);
        }

        // POST: Marks/Save
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(MarkEntryPageViewModel model)
        {
            // মডেল স্টেট ভ্যালিডেশন ইগনোর করা হচ্ছে কারণ ডাইনামিক ফিল্ডের জন্য 
            // আমরা ম্যানুয়ালি ভ্যালিডেশন করব
            ModelState.Clear();

            var subject = await _context.Subjects.FindAsync(model.SubjectId);
            if (subject == null) return NotFound("Subject not found.");

            bool hasErrors = false;

            foreach (var studentVm in model.Students)
            {
                // ভ্যালিডেশন: নম্বর ফুল মার্কের চেয়ে বেশি হলে
                if (subject.WrittenOnly)
                {
                    if (studentVm.WrittenMark > subject.WrittenFullMark) hasErrors = true;
                }
                else
                {
                    if (studentVm.CQMark > subject.CQFullMark) hasErrors = true;
                    if (studentVm.MCQMark > subject.MCQFullMark) hasErrors = true;
                }

                if (subject.IsPractical)
                {
                    if (studentVm.PracticalMark > subject.PracticalFullMark) hasErrors = true;
                }

                if (hasErrors)
                {
                    TempData["Error"] = "Obtained marks cannot be greater than Full Marks.";
                    return RedirectToAction(nameof(Entry), new { ExamId = model.ExamId, ClassId = model.ClassId, SectionId = model.SectionId, SubjectId = model.SubjectId });
                }

                // নম্বর ক্যালকুলেশন
                decimal total = 0;
                if (subject.WrittenOnly && studentVm.WrittenMark.HasValue)
                    total += studentVm.WrittenMark.Value;

                if (!subject.WrittenOnly)
                {
                    if (studentVm.CQMark.HasValue) total += studentVm.CQMark.Value;
                    if (studentVm.MCQMark.HasValue) total += studentVm.MCQMark.Value;
                }

                if (subject.IsPractical && studentVm.PracticalMark.HasValue)
                    total += studentVm.PracticalMark.Value;

                studentVm.TotalMarks = total;

                // ডেটাবেসে সেভ বা আপডেট
                if (studentVm.MarkId.HasValue && studentVm.MarkId > 0)
                {
                    // Update
                    var existingMark = await _context.Marks.FindAsync(studentVm.MarkId);
                    if (existingMark != null)
                    {
                        existingMark.WrittenMark = studentVm.WrittenMark;
                        existingMark.CQMark = studentVm.CQMark;
                        existingMark.MCQMark = studentVm.MCQMark;
                        existingMark.PracticalMark = studentVm.PracticalMark;
                        existingMark.TotalMarks = total;

                        // Audit Trail Data
                        existingMark.UpdatedBy = User.Identity?.Name;
                        existingMark.UpdatedAt = DateTime.Now;

                        _context.Update(existingMark);
                    }
                }
                else
                {
                    // Insert (শুধুমাত্র যদি কোনো নম্বর দেওয়া হয়)
                    if (studentVm.WrittenMark.HasValue || studentVm.CQMark.HasValue || studentVm.MCQMark.HasValue || studentVm.PracticalMark.HasValue)
                    {
                        var newMark = new Mark
                        {
                            StudentId = studentVm.StudentId,
                            ExamId = model.ExamId,
                            SubjectId = model.SubjectId,
                            WrittenMark = studentVm.WrittenMark,
                            CQMark = studentVm.CQMark,
                            MCQMark = studentVm.MCQMark,
                            PracticalMark = studentVm.PracticalMark,
                            TotalMarks = total,

                            // Audit Trail Data
                            CreatedBy = User.Identity?.Name,
                            CreatedAt = DateTime.Now
                        };
                        _context.Marks.Add(newMark);
                    }
                }
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Marks saved successfully!";

            return RedirectToAction(nameof(Entry), new { ExamId = model.ExamId, ClassId = model.ClassId, SectionId = model.SectionId, SubjectId = model.SubjectId });
        }

        // ড্রপডাউন লোড করার হেল্পার মেথড
        private async Task PopulateSearchDropdownsAsync(MarkSearchViewModel search)
        {
            search.ExamList = await _context.Exams.Select(e => new SelectListItem { Value = e.Id.ToString(), Text = e.ExamName }).ToListAsync();
            search.ClassList = await _context.Classes.Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.ClassName }).ToListAsync();

            if (search.ClassId.HasValue)
            {
                search.SectionList = await _context.Sections
                    .Where(s => s.ClassId == search.ClassId)
                    .Select(s => new SelectListItem { Value = s.Id.ToString(), Text = s.SectionName }).ToListAsync();

                search.SubjectList = await _context.Subjects
                    .Where(s => s.ClassId == search.ClassId)
                    .Select(s => new SelectListItem { Value = s.Id.ToString(), Text = s.SubjectName }).ToListAsync();
            }
            else
            {
                search.SectionList = new List<SelectListItem>();
                search.SubjectList = new List<SelectListItem>();
            }
        }

        // AJAX: ক্লাস সিলেক্ট করলে সেকশন এবং সাবজেক্ট লোড হবে
        [HttpGet]
        public async Task<JsonResult> GetSectionsAndSubjects(int classId)
        {
            var sections = await _context.Sections.Where(s => s.ClassId == classId)
                .Select(s => new { id = s.Id, name = s.SectionName }).ToListAsync();

            var subjects = await _context.Subjects.Where(s => s.ClassId == classId)
                .Select(s => new { id = s.Id, name = s.SubjectName }).ToListAsync();

            return Json(new { sections, subjects });
        }
    }
}