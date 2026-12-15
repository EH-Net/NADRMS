using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NADRMS.Data;
using NADRMS.Models;
using NADRMS.Services;

namespace NADRMS.Controllers
{
    [Authorize(Roles = "SuperAdmin,OfficeOperator,Teacher")]
    public class PromotionController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IActivityLogService _logService;

        public PromotionController(ApplicationDbContext context, IActivityLogService logService)
        {
            _context = context;
            _logService = logService;
        }

        // GET: Promotion/Index
        public async Task<IActionResult> Index()
        {
            ViewBag.ClassList = await _context.Classes
                .OrderBy(c => c.ClassOrder)
                .ThenBy(c => c.Id)
                .ToListAsync();

            ViewBag.ExamList = await _context.Exams
                .OrderByDescending(e => e.Id)
                .ToListAsync();

            return View();
        }

        // GET: Promotion/GetStudents
        [HttpGet]
        public async Task<JsonResult> GetStudents(int classId, int sectionId, int examId)
        {
            if (classId == 0 || sectionId == 0 || examId == 0)
            {
                return Json(new { students = new List<object>(), summary = new { total = 0, passed = 0, failed = 0 } });
            }

            var students = await _context.Students
                .Where(s => s.ClassId == classId && s.SectionId == sectionId)
                .OrderBy(s => s.Roll)
                .ToListAsync();

            // নির্বাচিত পরীক্ষার রেজাল্ট লোড করা
            var results = await _context.ExamResults
                .Include(er => er.ExamResultDetails)
                .Where(er => er.ExamId == examId && students.Select(s => s.Id).Contains(er.StudentId))
                .ToListAsync();

            var resultList = new List<object>();
            int passedCount = 0;
            int failedCount = 0;

            // মেরিট অনুযায়ী সাজানোর জন্য আগে লিস্ট তৈরি
            var tempData = students.Select(s =>
            {
                var res = results.FirstOrDefault(r => r.StudentId == s.Id);
                int failedSubjects = res != null && res.ExamResultDetails != null
                    ? res.ExamResultDetails.Count(d => !d.IsPassed)
                    : (res != null && !res.IsPassed ? 1 : 0);

                bool isPassed = res != null && res.IsPassed;
                if (isPassed) passedCount++;
                else failedCount++;

                return new
                {
                    id = s.Id,
                    name = s.Name,
                    oldRoll = s.Roll,
                    group = string.IsNullOrEmpty(s.Group) ? "Common" : s.Group,
                    session = s.Session,
                    totalMarks = res?.TotalMarks ?? 0,
                    gpa = res?.GPA ?? 0,
                    meritPosition = res?.MeritPosition ?? 0,
                    isPassed = isPassed,
                    failedSubjects = failedSubjects,
                    hasResult = res != null
                };
            })
            // মেরিট অনুযায়ী সাজানো: পাস আগে, তারপর Total Marks, GPA, MeritPosition
            .OrderByDescending(x => x.isPassed)
            .ThenByDescending(x => x.totalMarks)
            .ThenByDescending(x => x.gpa)
            .ToList();

            // অটো-সাজেস্ট নতুন রোল (1, 2, 3...) মেরিট অনুযায়ী
            int autoRoll = 1;
            foreach (var item in tempData)
            {
                resultList.Add(new
                {
                    item.id,
                    item.name,
                    item.oldRoll,
                    suggestedNewRoll = autoRoll.ToString(),
                    item.group,
                    item.session,
                    item.totalMarks,
                    item.gpa,
                    item.meritPosition,
                    item.isPassed,
                    item.failedSubjects,
                    item.hasResult
                });
                autoRoll++;
            }

            return Json(new
            {
                students = resultList,
                summary = new
                {
                    total = students.Count,
                    passed = passedCount,
                    failed = failedCount
                }
            });
        }
        // GET: Promotion/GetSections
        [HttpGet]
        public async Task<JsonResult> GetSections(int classId)
        {
            var sections = await _context.Sections
                .Where(s => s.ClassId == classId)
                .Select(s => new { id = s.Id, name = s.SectionName })
                .ToListAsync();
            return Json(sections);
        }
        // POST: Promotion/Promote
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Promote(int fromClassId, int fromSectionId, int toClassId, int toSectionId, string newSession, List<int> StudentIds, List<string> NewRolls)
        {
            if (StudentIds == null || !StudentIds.Any())
            {
                TempData["Error"] = "কোনো শিক্ষার্থী সিলেক্ট করা হয়নি।";
                return RedirectToAction(nameof(Index));
            }

            if (fromClassId == toClassId && fromSectionId == toSectionId && false)
            {
                TempData["Error"] = "একই ক্লাস ও সেকশনে প্রমোশন করা যাবে না।";
                return RedirectToAction(nameof(Index));
            }

            // নতুন রোলে ডুপ্লিকেট চেক (নিজেদের মধ্যে)
            var trimmedRolls = NewRolls.Select(r => r.Trim()).ToList();
            if (trimmedRolls.Distinct().Count() != trimmedRolls.Count)
            {
                TempData["Error"] = "নতুন রোলের তালিকায় একই রোল একাধিকবার দেওয়া হয়েছে। অনুগ্রহ করে সংশোধন করুন।";
                return RedirectToAction(nameof(Index));
            }

            int promotedCount = 0;
            int skippedCount = 0;
            var skipDetails = new List<string>();

            for (int i = 0; i < StudentIds.Count; i++)
            {
                var studentId = StudentIds[i];
                var newRoll = (i < NewRolls.Count && !string.IsNullOrWhiteSpace(NewRolls[i]))
                    ? NewRolls[i].Trim()
                    : null;

                // পুরোনো শিক্ষার্থীর রেকর্ড লোড করা (এটি পরিবর্তন করা হবে না)
                var oldStudent = await _context.Students.FindAsync(studentId);
                if (oldStudent == null) continue;

                // নতুন রোল খালি থাকলে পুরোনো রোলই ব্যবহার হবে
                string targetRoll = string.IsNullOrEmpty(newRoll) ? oldStudent.Roll : newRoll;

                // নতুন ক্লাস/সেকশন/সেশনে এই রোল আগে থেকেই আছে কিনা চেক
                var existing = await _context.Students.AnyAsync(s =>
                    s.ClassId == toClassId &&
                    s.SectionId == toSectionId &&
                    s.Roll == targetRoll &&
                    s.Session == newSession);

                if (existing)
                {
                    skippedCount++;
                    skipDetails.Add($"{oldStudent.Name} (রোল {targetRoll})");
                    continue;
                }

                // নতুন শিক্ষার্থী রেকর্ড তৈরি করা (পুরোনো রেকর্ড অক্ষত থাকবে)
                var newStudent = new Student
                {
                    Name = oldStudent.Name,                    
                    Group = oldStudent.Group,                    
                    ClassId = toClassId,
                    SectionId = toSectionId,
                    Roll = targetRoll,
                    Session = newSession,
                    CreatedBy = User.Identity?.Name,
                    CreatedAt = DateTime.Now
                };

                _context.Students.Add(newStudent);
                promotedCount++;
            }

            await _context.SaveChangesAsync();

            await _logService.LogAsync("Promote", $"{promotedCount} students promoted to Class {toClassId}, Session: {newSession} (Old records kept intact)");

            string msg = $"{promotedCount} জন শিক্ষার্থীর নতুন রেকর্ড তৈরি হয়েছে (পুরোনো রেকর্ড অক্ষত আছে)।";
            if (skippedCount > 0)
            {
                msg += $" {skippedCount} জন রোল দ্বন্দ্বের কারণে বাদ পড়েছে: {string.Join(", ", skipDetails)}";
            }
            TempData["Success"] = msg;

            return RedirectToAction(nameof(Index));
        }
    }
}