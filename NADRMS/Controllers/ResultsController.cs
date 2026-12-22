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

            var resultsList = await _context.ExamResults
     .Include(er => er.Student)
     .Include(er => er.Exam)
     .Include(er => er.ExamResultDetails)
     .Where(er => er.ExamId == examId &&
                  _context.Students.Any(s => s.Id == er.StudentId && s.ClassId == classId && s.SectionId == sectionId))
     .ToListAsync();

            var results = resultsList
                .OrderByDescending(er => er.IsPassed)
                .ThenBy(er => er.IsPassed ? 0 : er.ExamResultDetails.Count(d => !d.IsPassed))
                .ThenByDescending(er => er.TotalMarks)
                .ThenByDescending(er => er.GPA)
                .ThenBy(er =>
                {
                    int r = int.MaxValue;
                    if (er.Student != null && int.TryParse(er.Student.Roll, out int parsed)) r = parsed;
                    return r;
                })
                .ToList();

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

            var setting = await _context.SystemSettings.FirstOrDefaultAsync();

            var model = new TranscriptViewModel
            {
                MadrasahNameEn = setting?.MadrasahNameEn ?? "Norshingpur Adarsha Dakhil Madrasah",
                MadrasahNameBn = setting?.MadrasahNameBn ?? "নরসিংপুর আদর্শ দাখিল মাদ্রাসা",
                PublishDateText = setting?.PublishDateText ?? DateTime.Now.ToString("dd MMMM yyyy"),
                ControllerName = setting?.ControllerName ?? "Controller of Examinations",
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
            var resultsList = await _context.ExamResults
    .Include(er => er.Student).ThenInclude(s => s.Class)
    .Include(er => er.Student).ThenInclude(s => s.Section)
    .Include(er => er.Exam)
    .Include(er => er.ExamResultDetails).ThenInclude(erd => erd.Subject)
    .Where(er => er.ExamId == examId &&
                 _context.Students.Any(s => s.Id == er.StudentId && s.ClassId == classId && s.SectionId == sectionId))
    .ToListAsync();

            // পাস আগে → ফেলকৃতদের মধ্যে কম বিষয় ফেল আগে → বেশি নম্বর আগে → বেশি GPA আগে → ছোট রোল আগে
            var results = resultsList
                .OrderByDescending(er => er.IsPassed)
                .ThenBy(er => er.IsPassed ? 0 : er.ExamResultDetails.Count(d => !d.IsPassed))
                .ThenByDescending(er => er.TotalMarks)
                .ThenByDescending(er => er.GPA)
                .ThenBy(er =>
                {
                    int r = int.MaxValue;
                    if (er.Student != null && int.TryParse(er.Student.Roll, out int parsed)) r = parsed;
                    return r;
                })
                .ToList();

            if (!results.Any())
            {
                TempData["Error"] = "No results found to download.";
                return RedirectToAction(nameof(Index), new { examId, classId, sectionId });
            }
            var setting = await _context.SystemSettings.FirstOrDefaultAsync();

            var transcripts = results.Select(examResult => new TranscriptViewModel
            {
                MadrasahNameEn = setting?.MadrasahNameEn ?? "Norshingpur Adarsha Dakhil Madrasah",
                MadrasahNameBn = setting?.MadrasahNameBn ?? "নরসিংপুর আদর্শ দাখিল মাদ্রাসা",
                PublishDateText = setting?.PublishDateText ?? DateTime.Now.ToString("dd MMMM yyyy"),
                ControllerName = setting?.ControllerName ?? "Controller of Examinations",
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
                        SubjectName = erd.Subject?.SubjectName ?? "",
                        FullMarks = erd.FullMarks,
                        ObtainedMarks = erd.ObtainedMarks,
                        LetterGrade = erd.LetterGrade,
                        GradePoint = erd.GradePoint
                    }).ToList()
            }).ToList();

            var pdfBytes = _pdfService.GenerateBulkTranscriptPdf(transcripts);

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

            var resultsList = await _context.ExamResults
     .Include(er => er.Student)
     .Include(er => er.Exam)
     .Include(er => er.ExamResultDetails)
     .Where(er => er.ExamId == examId &&
                  _context.Students.Any(s => s.Id == er.StudentId && s.ClassId == classId && s.SectionId == sectionId))
     .ToListAsync();

            var results = resultsList
                .OrderByDescending(er => er.IsPassed)
                .ThenBy(er => er.IsPassed ? 0 : er.ExamResultDetails.Count(d => !d.IsPassed))
                .ThenByDescending(er => er.TotalMarks)
                .ThenByDescending(er => er.GPA)
                .ThenBy(er =>
                {
                    int r = int.MaxValue;
                    if (er.Student != null && int.TryParse(er.Student.Roll, out int parsed)) r = parsed;
                    return r;
                })
                .ToList();

            var setting = await _context.SystemSettings.FirstOrDefaultAsync();
            ViewBag.MadrasahNameEn = setting?.MadrasahNameEn ?? "Norshingpur Adarsha Dakhil Madrasah";
            ViewBag.MadrasahNameBn = setting?.MadrasahNameBn ?? "নরসিংপুর আদর্শ দাখিল মাদ্রাসা";
            ViewBag.SuperintendentName = setting?.SuperintendentName ?? "Superintendent";
            ViewBag.ExamName = await _context.Exams.Where(e => e.Id == examId).Select(e => e.ExamName).FirstOrDefaultAsync();
            ViewBag.ClassName = await _context.Classes.Where(c => c.Id == classId).Select(c => c.ClassName).FirstOrDefaultAsync();
            ViewBag.SectionName = await _context.Sections.Where(s => s.Id == sectionId).Select(s => s.SectionName).FirstOrDefaultAsync();
            ViewBag.Session = await _context.Exams.Where(e => e.Id == examId).Select(e => e.Session).FirstOrDefaultAsync();
            ViewBag.TotalPassed = results.Count(r => r.IsPassed);
            ViewBag.TotalFailed = results.Count(r => !r.IsPassed);
            return View(results);
        }


        // GET: Results/TabulationSheet
        public async Task<IActionResult> TabulationSheet(int? examId, int? classId, int? sectionId)
        {
            if (examId == null || classId == null || sectionId == null)
            {
                return RedirectToAction(nameof(Generate));
            }

            var exam = await _context.Exams.FindAsync(examId);
            var cls = await _context.Classes.FindAsync(classId);
            var sec = await _context.Sections.FindAsync(sectionId);
            if (exam == null || cls == null || sec == null) return NotFound();

            var setting = await _context.SystemSettings.FirstOrDefaultAsync();

            // ১. পরীক্ষার সাথে যুক্ত সাবজেক্টগুলো (SubjectOrder অনুযায়ী)
            var examSubjects = await _context.ExamSubjects
                .Include(es => es.Subject)
                .Where(es => es.ExamId == examId && es.ClassId == classId)
                .ToListAsync();

            var orderedSubjects = examSubjects
                .Select(es => es.Subject)
                .Where(s => s != null)
                .OrderBy(s => s!.SubjectOrder)
                .ThenBy(s => s!.Id)
                .ToList();

            // ২. শিক্ষার্থীদের তালিকা (রোল অনুযায়ী)
            var studentsList = await _context.Students
                .Where(s => s.ClassId == classId && s.SectionId == sectionId && s.Session == exam.Session)
                .ToListAsync();

            var students = studentsList
                .OrderBy(s =>
                {
                    int r;
                    return int.TryParse(s.Roll, out r) ? r : int.MaxValue;
                })
                .ToList();

            var studentIds = students.Select(s => s.Id).ToList();

            // ৩. রেজাল্ট ডেটা লোড
            var results = await _context.ExamResults
                .Include(er => er.ExamResultDetails)
                .Where(er => er.ExamId == examId && studentIds.Contains(er.StudentId))
                .ToListAsync();

            // ৪. নম্বর এন্ট্রির ডেটা লোড
            var marks = await _context.Marks
                .Where(m => m.ExamId == examId && studentIds.Contains(m.StudentId))
                .ToListAsync();

            var model = new TabulationSheetViewModel
            {
                MadrasahNameEn = string.IsNullOrWhiteSpace(setting?.MadrasahNameEn) ? "Norsingpur Adarsha Dakhil Madrasa" : setting!.MadrasahNameEn,
                MadrasahNameBn = string.IsNullOrWhiteSpace(setting?.MadrasahNameBn) ? "নরসিংহপুর আদর্শ দাখিল মাদ্রাসা" : setting!.MadrasahNameBn,
                ExamName = exam.ExamName,
                Session = exam.Session,
                ClassName = cls.ClassName,
                SectionName = sec.SectionName,
                PublishDateText = setting?.PublishDateText ?? DateTime.Now.ToString("dd MMMM yyyy"),
                TotalStudents = students.Count
            };

            // সাবজেক্ট কলাম তৈরি
            foreach (var sub in orderedSubjects)
            {
                decimal fullMark = 0;
                if (sub!.WrittenOnly) fullMark += sub.WrittenFullMark;
                else fullMark += (sub.CQFullMark + sub.MCQFullMark);
                if (sub.IsPractical) fullMark += sub.PracticalFullMark;

                model.Subjects.Add(new TabulationSubjectColumn
                {
                    SubjectId = sub.Id,
                    SubjectName = sub.SubjectName,
                    FullMarks = fullMark,
                    WrittenOnly = sub.WrittenOnly,
                    IsPractical = sub.IsPractical,
                    // নতুন যোগ করুন
                    WrittenFullMark = sub.WrittenFullMark,
                    CQFullMark = sub.CQFullMark,
                    MCQFullMark = sub.MCQFullMark,
                    PracticalFullMark = sub.PracticalFullMark
                });
            }

            // প্রতিটি শিক্ষার্থীর রো তৈরি
            foreach (var student in students)
            {
                var res = results.FirstOrDefault(r => r.StudentId == student.Id);
                var studentMarks = marks.Where(m => m.StudentId == student.Id).ToList();

                var row = new TabulationStudentRow
                {
                    StudentId = student.Id,
                    Roll = student.Roll,
                    StudentName = student.Name,
                    MeritPosition = res?.MeritPosition ?? 0,
                    IsPassed = res?.IsPassed ?? false,
                    TotalMarks = res?.TotalMarks ?? 0,
                    FullMarks = res?.FullMarks ?? model.Subjects.Sum(s => s.FullMarks),
                    GPA = res?.GPA ?? 0,
                    FinalGrade = res?.FinalGrade ?? "F",
                    FailedSubjectCount = res?.ExamResultDetails != null
                        ? res.ExamResultDetails.Count(d => !d.IsPassed)
                        : 0
                };

                bool hasAnyMark = studentMarks.Any();
                row.HasAnyMark = hasAnyMark;

                foreach (var subCol in model.Subjects)
                {
                    var detail = res?.ExamResultDetails?.FirstOrDefault(d => d.SubjectId == subCol.SubjectId);
                    var mark = studentMarks.FirstOrDefault(m => m.SubjectId == subCol.SubjectId);

                    decimal? writtenOrCq = null;
                    decimal? mcq = null;
                    decimal? practical = null;
                    decimal total = 0;

                    if (mark != null)
                    {
                        if (subCol.WrittenOnly)
                        {
                            writtenOrCq = mark.WrittenMark;
                        }
                        else
                        {
                            writtenOrCq = mark.CQMark;
                            mcq = mark.MCQMark;
                        }

                        if (subCol.IsPractical)
                            practical = mark.PracticalMark;

                        total = mark.TotalMarks;
                    }

                    row.SubjectMarks.Add(new TabulationSubjectMark
                    {
                        SubjectId = subCol.SubjectId,
                        WrittenOrCQ = writtenOrCq,
                        MCQ = mcq,
                        Practical = practical,
                        Total = total,
                        GradePoint = detail?.GradePoint ?? 0,
                        LetterGrade = detail?.LetterGrade ?? "-",
                        IsPassed = detail?.IsPassed ?? false
                    });
                }

                if (row.HasAnyMark) model.Appeared++;
                else model.Absent++;

                if (row.IsPassed)
                {
                    model.PassedAll++;
                }
                else if (row.HasAnyMark)
                {
                    if (row.FailedSubjectCount == 1) model.FailedOneSubject++;
                    else if (row.FailedSubjectCount > 1) model.FailedMultipleSubjects++;
                }

                if (row.HasAnyMark)
                {
                    switch (row.FinalGrade)
                    {
                        case "A+": model.GpaAPlus++; break;
                        case "A": model.GpaA++; break;
                        case "A-": model.GpaAMinus++; break;
                        case "B": model.GpaB++; break;
                        case "C": model.GpaC++; break;
                        case "D": model.GpaD++; break;
                        default: model.GpaF++; break;
                    }
                }

                model.Rows.Add(row);
            }

           
            // মেধাক্রম অনুযায়ী সাজানো
            // পাস আগে → ফেলকৃতদের মধ্যে কম বিষয় ফেল আগে → বেশি নম্বর আগে → বেশি GPA আগে → ছোট রোল আগে
            model.Rows = model.Rows
                .OrderByDescending(r => r.IsPassed)
                .ThenBy(r => r.IsPassed ? 0 : r.FailedSubjectCount)
                .ThenByDescending(r => r.TotalMarks)
                .ThenByDescending(r => r.GPA)
                .ThenBy(r =>
                {
                    int rn;
                    return int.TryParse(r.Roll, out rn) ? rn : int.MaxValue;
                })
                .ToList();

            if (model.Appeared > 0)
                model.PassPercentage = Math.Round((decimal)model.PassedAll * 100 / model.Appeared, 2);

            return View(model);
        }
    }
}