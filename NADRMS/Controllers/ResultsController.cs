using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NADRMS.Data;
using NADRMS.Models;
using NADRMS.Services;

namespace NADRMS.Controllers
{
    [Authorize]
    public class ResultsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IResultCalculationService _resultService;
        private readonly IPdfService _pdfService;

        public ResultsController(ApplicationDbContext context, IResultCalculationService resultService, IPdfService pdfService)
        {
            _context = context;
            _resultService = resultService;
            _pdfService = pdfService;
        }

        // GET: Results/Generate
        public async Task<IActionResult> Generate()
        {
            ViewBag.ExamList = new SelectList(
                await _context.Exams.OrderByDescending(e => e.Id).ToListAsync(), "Id", "ExamName");

            var classes = await _context.Classes
                .OrderBy(c => c.ClassOrder)
                .ThenBy(c => c.Id)
                .ToListAsync();
            ViewBag.ClassList = new SelectList(classes, "Id", "ClassName");

            ViewBag.SectionList = new SelectList(new List<Section>(), "Id", "SectionName");
            return View();
        }

        // POST: Results/Generate
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Generate(int examId, int classId, int sectionId)
        {
            if (examId == 0 || classId == 0 || sectionId == 0)
            {
                TempData["Error"] = "Please select Exam, Class and Section.";
                return RedirectToAction(nameof(Generate));
            }

            try
            {
                await _resultService.GenerateExamResultsForClassAsync(examId, classId, sectionId);
                TempData["Success"] = "Results generated successfully!";
                return RedirectToAction(nameof(Index), new { examId, classId, sectionId });
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error generating results: " + ex.Message;
                return RedirectToAction(nameof(Generate));
            }
        }

        // GET: Results/PublicSearch
        [AllowAnonymous]
        public async Task<IActionResult> PublicSearch()
        {
            var model = new ResultSearchViewModel();
            await PopulateSearchDropdowns(model);
            return View(model);
        }

        // POST: Results/PublicSearch
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PublicSearch(ResultSearchViewModel model)
        {
            if (ModelState.IsValid)
            {
                var student = await _context.Students
                    .FirstOrDefaultAsync(s => s.ClassId == model.ClassId
                                           && s.SectionId == model.SectionId
                                           && s.Roll == model.Roll
                                           && s.Session == model.Session);

                if (student == null)
                {
                    ModelState.AddModelError("", "Student not found. Please check details.");
                }
                else
                {
                    var examResult = await _context.ExamResults
                        .FirstOrDefaultAsync(er => er.StudentId == student.Id && er.ExamId == model.ExamId);

                    if (examResult == null)
                    {
                        ModelState.AddModelError("", "Result not found for the selected exam.");
                    }
                    else
                    {
                        return RedirectToAction(nameof(Transcript), new { id = examResult.Id });
                    }
                }
            }

            await PopulateSearchDropdowns(model);
            return View(model);
        }

        // হেল্পার মেথড: ড্রপডাউন লোড করার জন্য
        private async Task PopulateSearchDropdowns(ResultSearchViewModel model)
        {
            // ClassList ClassOrder অনুযায়ী সাজানো
            var classes = await _context.Classes
                .OrderBy(c => c.ClassOrder)
                .ThenBy(c => c.Id)
                .ToListAsync();

            model.ClassList = classes
                .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.ClassName })
                .ToList();

            if (model.ClassId > 0)
            {
                model.SectionList = await _context.Sections
                    .Where(s => s.ClassId == model.ClassId)
                    .Select(s => new SelectListItem { Value = s.Id.ToString(), Text = s.SectionName }).ToListAsync();
            }
            else
            {
                model.SectionList = new List<SelectListItem>();
            }

            model.ExamList = await _context.Exams
                .OrderByDescending(e => e.Id)
                .Select(e => new SelectListItem { Value = e.Id.ToString(), Text = e.ExamName }).ToListAsync();

            var sessions = await _context.Students.Select(s => s.Session).Distinct().ToListAsync();
            model.SessionList = sessions.Select(s => new SelectListItem { Value = s, Text = s }).ToList();
        }

        // AJAX: ক্লাস সিলেক্ট করলে সেকশন লোড হবে
        [HttpGet]
        [AllowAnonymous]
        public async Task<JsonResult> GetSectionsByClassForSearch(int classId)
        {
            var sections = await _context.Sections
                .Where(s => s.ClassId == classId)
                .Select(s => new { id = s.Id, name = s.SectionName })
                .ToListAsync();
            return Json(sections);
        }

        // GET: Results/Index (রেজাল্ট লিস্ট)
        public async Task<IActionResult> Index(int? examId, int? classId, int? sectionId)
        {
            if (examId == null || classId == null || sectionId == null)
            {
                return RedirectToAction(nameof(Generate));
            }

            var results = await _context.ExamResults
                .Include(er => er.Student)
                .Include(er => er.Exam)
                .Include(er => er.ExamResultDetails)
                .Where(er => er.ExamId == examId &&
                             _context.Students.Any(s => s.Id == er.StudentId && s.ClassId == classId && s.SectionId == sectionId))
                .OrderBy(er => er.MeritPosition == 0 ? 9999 : er.MeritPosition)
                .ToListAsync();

            ViewBag.ExamName = await _context.Exams.Where(e => e.Id == examId).Select(e => e.ExamName).FirstOrDefaultAsync();
            ViewBag.ClassName = await _context.Classes.Where(c => c.Id == classId).Select(c => c.ClassName).FirstOrDefaultAsync();
            ViewBag.SectionName = await _context.Sections.Where(s => s.Id == sectionId).Select(s => s.SectionName).FirstOrDefaultAsync();

            return View(results);
        }

        // AJAX: Load Sections
        [HttpGet]
        public async Task<JsonResult> GetSections(int classId)
        {
            var sections = await _context.Sections
                .Where(s => s.ClassId == classId)
                .Select(s => new { id = s.Id, name = s.SectionName })
                .ToListAsync();
            return Json(sections);
        }

        // GET: Results/Transcript/5 (ExamResult Id)
        [AllowAnonymous]
        public async Task<IActionResult> Transcript(int? id)
        {
            if (id == null) return NotFound();

            var examResult = await _context.ExamResults
                .Include(er => er.Student)
                    .ThenInclude(s => s.Class)
                .Include(er => er.Student)
                    .ThenInclude(s => s.Section)
                .Include(er => er.Exam)
                .Include(er => er.ExamResultDetails)
                    .ThenInclude(erd => erd.Subject)
                .FirstOrDefaultAsync(er => er.Id == id);

            if (examResult == null) return NotFound("Result not found.");

            var model = new TranscriptViewModel
            {
                StudentName = examResult.Student?.Name ?? "",
                FatherName = string.IsNullOrWhiteSpace(examResult.Student?.FatherName) ? "N/A" : examResult.Student.FatherName,
                MotherName = string.IsNullOrWhiteSpace(examResult.Student?.MotherName) ? "N/A" : examResult.Student.MotherName,
                ClassName = examResult.Student?.Class?.ClassName ?? "",
                SectionName = examResult.Student?.Section?.SectionName ?? "",
                Roll = examResult.Student?.Roll ?? "",
                Session = examResult.Student?.Session ?? "",
                ExamName = examResult.Exam?.ExamName ?? "",
                TotalMarks = examResult.TotalMarks,
                FullMarks = examResult.FullMarks,
                GPA = examResult.GPA,
                FinalGrade = examResult.FinalGrade,
                ResultStatus = examResult.IsPassed ? "PASSED" : "FAILED",
                MeritPosition = examResult.MeritPosition,
                FailedSubjectCount = examResult.ExamResultDetails != null
                                     ? examResult.ExamResultDetails.Count(d => !d.IsPassed)
                                     : 0,
                Subjects = examResult.ExamResultDetails
                    .OrderBy(erd => erd.Subject != null ? erd.Subject.SubjectOrder : 0)
                    .Select(erd => new TranscriptDetailViewModel
                    {
                        //SubjectCode = erd.Subject?.SubjectCode ?? "",
                        SubjectName = erd.Subject?.SubjectName ?? "",
                        FullMarks = erd.FullMarks,
                        ObtainedMarks = erd.ObtainedMarks,
                        LetterGrade = erd.LetterGrade,
                        GradePoint = erd.GradePoint
                    }).ToList()
            };

            return View(model);
        }

        // GET: Results/DownloadBulkTranscripts
        public async Task<IActionResult> DownloadBulkTranscripts(int examId, int classId, int sectionId)
        {
            var results = await _context.ExamResults
                .Include(er => er.Student).ThenInclude(s => s.Class)
                .Include(er => er.Student).ThenInclude(s => s.Section)
                .Include(er => er.Exam)
                .Include(er => er.ExamResultDetails).ThenInclude(erd => erd.Subject)
                .Where(er => er.ExamId == examId &&
                             _context.Students.Any(s => s.Id == er.StudentId && s.ClassId == classId && s.SectionId == sectionId))
                .OrderBy(er => er.MeritPosition)
                .ToListAsync();

            if (!results.Any())
            {
                TempData["Error"] = "No results found to download.";
                return RedirectToAction(nameof(Index), new { examId, classId, sectionId });
            }

            var transcripts = results.Select(examResult => new TranscriptViewModel
            {
                StudentName = examResult.Student?.Name ?? "",
                FatherName = string.IsNullOrWhiteSpace(examResult.Student?.FatherName) ? "N/A" : examResult.Student.FatherName,
                MotherName = string.IsNullOrWhiteSpace(examResult.Student?.MotherName) ? "N/A" : examResult.Student.MotherName,
                ClassName = examResult.Student?.Class?.ClassName ?? "",
                SectionName = examResult.Student?.Section?.SectionName ?? "",
                Roll = examResult.Student?.Roll ?? "",
                Session = examResult.Student?.Session ?? "",
                ExamName = examResult.Exam?.ExamName ?? "",
                TotalMarks = examResult.TotalMarks,
                FullMarks = examResult.FullMarks,
                GPA = examResult.GPA,
                FinalGrade = examResult.FinalGrade,
                ResultStatus = examResult.IsPassed ? "PASSED" : "FAILED",
                MeritPosition = examResult.MeritPosition,
                FailedSubjectCount = examResult.ExamResultDetails != null
                                     ? examResult.ExamResultDetails.Count(d => !d.IsPassed)
                                     : 0,
                Subjects = examResult.ExamResultDetails
                    .OrderBy(erd => erd.Subject != null ? erd.Subject.SubjectOrder : 0)
                    .Select(erd => new TranscriptDetailViewModel
                    {
                        //SubjectCode = erd.Subject?.SubjectCode ?? "",
                        SubjectName = erd.Subject?.SubjectName ?? "",
                        FullMarks = erd.FullMarks,
                        ObtainedMarks = erd.ObtainedMarks,
                        LetterGrade = erd.LetterGrade,
                        GradePoint = erd.GradePoint
                    }).ToList()
            }).ToList();

            // PDF তৈরি করা
            var pdfBytes = _pdfService.GenerateBulkTranscriptPdf(transcripts);

            // ফাইল ডাউনলোড করা
            string fileName = $"Transcripts_{transcripts.FirstOrDefault()?.ClassName}_{transcripts.FirstOrDefault()?.SectionName}_{DateTime.Now:yyyyMMdd}.pdf";
            return File(pdfBytes, "application/pdf", fileName);
        }

        // GET: Results/MeritList
        public async Task<IActionResult> MeritList(int? examId, int? classId, int? sectionId)
        {
            if (examId == null || classId == null || sectionId == null)
            {
                return RedirectToAction(nameof(Generate));
            }

            var results = await _context.ExamResults
                .Include(er => er.Student)
                .Include(er => er.Exam)
                .Include(er => er.ExamResultDetails)
                .Where(er => er.ExamId == examId &&
                             _context.Students.Any(s => s.Id == er.StudentId && s.ClassId == classId && s.SectionId == sectionId))
                .OrderByDescending(er => er.IsPassed)
                .ThenByDescending(er => er.TotalMarks)
                .ThenByDescending(er => er.GPA)
                .ToListAsync();

            ViewBag.ExamName = await _context.Exams.Where(e => e.Id == examId).Select(e => e.ExamName).FirstOrDefaultAsync();
            ViewBag.ClassName = await _context.Classes.Where(c => c.Id == classId).Select(c => c.ClassName).FirstOrDefaultAsync();
            ViewBag.SectionName = await _context.Sections.Where(s => s.Id == sectionId).Select(s => s.SectionName).FirstOrDefaultAsync();
            ViewBag.Session = await _context.Exams.Where(e => e.Id == examId).Select(e => e.Session).FirstOrDefaultAsync();
            ViewBag.TotalPassed = results.Count(r => r.IsPassed);
            ViewBag.TotalFailed = results.Count(r => !r.IsPassed);
            return View(results);
        }
    }
}