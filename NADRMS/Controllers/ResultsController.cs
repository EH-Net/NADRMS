using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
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
        private const string SpecialPassGrade = "-";
        private const string DefaultNameEn = "Norshingpur Adarsha Dakhil Madrasah";
        private const string DefaultNameBn = "নরসিংপুর আদর্শ দাখিল মাদ্রাসা";

        private readonly ApplicationDbContext _context;
        private readonly IResultCalculationService _resultService;
        private readonly IPdfService _pdfService;
        private readonly IDataProtector _protector;

        public ResultsController(
            ApplicationDbContext context,
            IResultCalculationService resultService,
            IPdfService pdfService,
            IDataProtectionProvider protectionProvider)
        {
            _context = context;
            _resultService = resultService;
            _pdfService = pdfService;
            _protector = protectionProvider.CreateProtector("Results.Transcript");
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
                        var token = _protector.Protect(examResult.Id.ToString());
                        return RedirectToAction(nameof(Transcript), new { id = examResult.Id, token });
                    }
                }
            }

            await PopulateSearchDropdowns(model);
            return View(model);
        }

        private async Task PopulateSearchDropdowns(ResultSearchViewModel model)
        {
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
                    .Select(s => new SelectListItem { Value = s.Id.ToString(), Text = s.SectionName })
                    .ToListAsync();
            }
            else
            {
                model.SectionList = new List<SelectListItem>();
            }

            model.ExamList = await _context.Exams
                .OrderByDescending(e => e.Id)
                .Select(e => new SelectListItem { Value = e.Id.ToString(), Text = e.ExamName })
                .ToListAsync();

            var sessions = await _context.Students.Select(s => s.Session).Distinct().ToListAsync();
            model.SessionList = sessions.Select(s => new SelectListItem { Value = s, Text = s }).ToList();
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<JsonResult> GetSectionsByClassForSearch(int classId)
        {
            return await GetSections(classId);
        }

        [HttpGet]
        public async Task<JsonResult> GetSections(int classId)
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
                return RedirectToAction(nameof(Generate));

            var results = Rank(await SectionResults(examId.Value, classId.Value, sectionId.Value).ToListAsync());

            ViewBag.ExamName = await _context.Exams.Where(e => e.Id == examId).Select(e => e.ExamName).FirstOrDefaultAsync();
            ViewBag.ClassName = await _context.Classes.Where(c => c.Id == classId).Select(c => c.ClassName).FirstOrDefaultAsync();
            ViewBag.SectionName = await _context.Sections.Where(s => s.Id == sectionId).Select(s => s.SectionName).FirstOrDefaultAsync();

            return View(results);
        }

        // GET: Results/Transcript/5?token=...
        [AllowAnonymous]
        public async Task<IActionResult> Transcript(int? id, string? token)
        {
            if (id == null) return NotFound();

            // লগইন ছাড়া দেখতে হলে সঠিক token লাগবে
            if (User.Identity?.IsAuthenticated != true && !IsValidToken(id.Value, token))
                return NotFound();

            var examResult = await _context.ExamResults
                .Include(er => er.Student).ThenInclude(s => s.Class)
                .Include(er => er.Student).ThenInclude(s => s.Section)
                .Include(er => er.Exam)
                .Include(er => er.ExamResultDetails).ThenInclude(d => d.Subject)
                .FirstOrDefaultAsync(er => er.Id == id);

            if (examResult?.Student == null) return NotFound("Result not found.");

            var header = await GetTranscriptHeaderAsync();

            return View(await BuildTranscriptAsync(examResult, header));
        }

        // GET: Results/DownloadBulkTranscripts
        public async Task<IActionResult> DownloadBulkTranscripts(int examId, int classId, int sectionId)
        {
            var results = Rank(await SectionResults(examId, classId, sectionId)
                .Include(er => er.Student).ThenInclude(s => s.Class)
                .Include(er => er.Student).ThenInclude(s => s.Section)
                .ToListAsync());

            if (!results.Any())
            {
                TempData["Error"] = "No results found to download.";
                return RedirectToAction(nameof(Index), new { examId, classId, sectionId });
            }

            var header = await GetTranscriptHeaderAsync();

            var transcripts = new List<TranscriptViewModel>();
            foreach (var er in results)
            {
                if (er.Student == null) continue;
                transcripts.Add(await BuildTranscriptAsync(er, header));
            }

            var pdfBytes = _pdfService.GenerateBulkTranscriptPdf(transcripts);
            string fileName = $"Transcripts_{transcripts.FirstOrDefault()?.ClassName}_{transcripts.FirstOrDefault()?.SectionName}_{DateTime.Now:yyyyMMdd}.pdf";
            return File(pdfBytes, "application/pdf", fileName);
        }

        // GET: Results/MeritList
        public async Task<IActionResult> MeritList(int? examId, int? classId, int? sectionId)
        {
            if (examId == null || classId == null || sectionId == null)
                return RedirectToAction(nameof(Generate));


            var results = Rank(await SectionResults(examId.Value, classId.Value, sectionId.Value).ToListAsync());

            var setting = await _context.SystemSettings.FirstOrDefaultAsync();
            var exam = await _context.Exams.FindAsync(examId.Value);

            ViewBag.ExamId = examId;
            ViewBag.ClassId = classId;
            ViewBag.SectionId = sectionId;
            ViewBag.MadrasahNameEn = setting?.MadrasahNameEn ?? DefaultNameEn;
            ViewBag.MadrasahNameBn = setting?.MadrasahNameBn ?? DefaultNameBn;
            ViewBag.SuperintendentName = setting?.SuperintendentName ?? "Superintendent";
            ViewBag.ExamName = exam?.ExamName;
            ViewBag.Session = exam?.Session;
            ViewBag.ClassName = await _context.Classes.Where(c => c.Id == classId).Select(c => c.ClassName).FirstOrDefaultAsync();
            ViewBag.SectionName = await _context.Sections.Where(s => s.Id == sectionId).Select(s => s.SectionName).FirstOrDefaultAsync();
            ViewBag.TotalPassed = results.Count(r => r.IsPassed);
            ViewBag.TotalFailed = results.Count(r => !r.IsPassed);

            return View(results);
        }

        // GET: Results/TabulationSheet
        public async Task<IActionResult> TabulationSheet(int? examId, int? classId, int? sectionId)
        {
            if (examId == null || classId == null || sectionId == null)
                return RedirectToAction(nameof(Generate));

            var exam = await _context.Exams.FindAsync(examId);
            var cls = await _context.Classes.FindAsync(classId);
            var sec = await _context.Sections.FindAsync(sectionId);
            if (exam == null || cls == null || sec == null) return NotFound();

            var setting = await _context.SystemSettings.FirstOrDefaultAsync();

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

            var studentsList = await _context.Students
                .Where(s => s.ClassId == classId && s.SectionId == sectionId && s.Session == exam.Session)
                .ToListAsync();

            var students = studentsList.OrderBy(s => RollNumber(s.Roll)).ToList();
            var studentIds = students.Select(s => s.Id).ToList();

            var results = await _context.ExamResults
                .Include(er => er.ExamResultDetails).ThenInclude(d => d.Subject)
                .Where(er => er.ExamId == examId && studentIds.Contains(er.StudentId))
                .ToListAsync();

            var marks = await _context.Marks
                .Where(m => m.ExamId == examId && studentIds.Contains(m.StudentId))
                .ToListAsync();

            var model = new TabulationSheetViewModel
            {
                MadrasahNameEn = string.IsNullOrWhiteSpace(setting?.MadrasahNameEn) ? DefaultNameEn : setting!.MadrasahNameEn,
                MadrasahNameBn = string.IsNullOrWhiteSpace(setting?.MadrasahNameBn) ? DefaultNameBn : setting!.MadrasahNameBn,
                ExamName = exam.ExamName,
                Session = exam.Session,
                ClassName = cls.ClassName,
                SectionName = sec.SectionName,
                PublishDateText = setting?.PublishDateText ?? DateTime.Now.ToString("dd MMMM yyyy"),
                TotalStudents = students.Count
            };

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
                    WrittenFullMark = sub.WrittenFullMark,
                    CQFullMark = sub.CQFullMark,
                    MCQFullMark = sub.MCQFullMark,
                    PracticalFullMark = sub.PracticalFullMark
                });
            }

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
                    FailedSubjectCount = res == null ? 0 : CountFails(res),
                    HasAnyMark = studentMarks.Any()
                };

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
                        case SpecialPassGrade: break; // পাস, কিন্তু কোনো GPA ঘরে গণনা হবে না
                        default: model.GpaF++; break;
                    }
                }

                model.Rows.Add(row);
            }

            model.Rows = model.Rows
                .OrderByDescending(r => r.IsPassed)
                .ThenBy(r => r.IsPassed ? 0 : r.FailedSubjectCount)
                .ThenByDescending(r => r.TotalMarks)
                .ThenByDescending(r => r.GPA)
                .ThenBy(r => RollNumber(r.Roll))
                .ToList();

            if (model.Appeared > 0)
                model.PassPercentage = Math.Round((decimal)model.PassedAll * 100 / model.Appeared, 2);

            return View(model);
        }

        // GET: Results/Consideration
        public async Task<IActionResult> Consideration(int? examId, int? classId, int? sectionId)
        {
            if (examId == null || classId == null || sectionId == null)
                return RedirectToAction(nameof(Generate));

            var exam = await _context.Exams.FindAsync(examId);
            var cls = await _context.Classes.FindAsync(classId);
            var sec = await _context.Sections.FindAsync(sectionId);
            if (exam == null || cls == null || sec == null) return NotFound();

            var setting = await _context.SystemSettings.FirstOrDefaultAsync();
            var resultsList = await SectionResults(examId.Value, classId.Value, sectionId.Value).ToListAsync();

            var model = new ConsiderationViewModel
            {
                ExamId = examId.Value,
                ClassId = classId.Value,
                SectionId = sectionId.Value,
                MadrasahNameEn = setting?.MadrasahNameEn ?? DefaultNameEn,
                ExamName = exam.ExamName,
                ClassName = cls.ClassName,
                SectionName = sec.SectionName,
                Session = exam.Session,
                Items = resultsList
                    .OrderByDescending(er => er.IsPassed)
                    .ThenByDescending(er => er.TotalMarks)
                    .ThenBy(er => RollNumber(er.Student?.Roll))
                    .Select(er => new ConsiderationItem
                    {
                        ExamResultId = er.Id,
                        Roll = er.Student?.Roll,
                        Name = er.Student?.Name,
                        TotalMarks = er.TotalMarks,
                        GPA = er.GPA,
                        FinalGrade = er.FinalGrade,
                        IsPassed = er.IsPassed,
                        IsSpecialConsideration = er.IsSpecialConsideration,
                        FailCount = CountFails(er)
                    })
                    .ToList()
            };

            return View(model);
        }

        // POST: Results/Consideration
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Consideration(int examId, int classId, int sectionId, List<int> selectedIds)
        {
            if (examId == 0 || classId == 0 || sectionId == 0)
                return RedirectToAction(nameof(Generate));

            if (selectedIds.Count == 0)
            {
                TempData["Error"] = "কোনো শিক্ষার্থী নির্বাচন করা হয়নি।";
                return RedirectToAction(nameof(Consideration), new { examId, classId, sectionId });
            }

            var results = await SectionResults(examId, classId, sectionId)
                .Where(er => selectedIds.Contains(er.Id))
                .ToListAsync();

            int promoted = 0;
            foreach (var r in results)
            {
                if (r.IsPassed) continue; // শুধু FAILED → PASSED

                r.IsSpecialConsideration = true;
                r.IsPassed = true;
                r.GPA = 0;
                r.FinalGrade = SpecialPassGrade;
                r.ModifiedBy = User.Identity?.Name;
                r.ModifiedAt = DateTime.Now;
                promoted++;
            }

            await _context.SaveChangesAsync();

            await RecalculateMeritPositions(examId, classId, sectionId);

            TempData["Success"] = $"{promoted} জন শিক্ষার্থীকে বিশেষ বিবেচনায় পাস দেওয়া হয়েছে।";
            return RedirectToAction(nameof(MeritList), new { examId, classId, sectionId });
        }

        // ============================================================
        // Helpers
        // ============================================================
        private IQueryable<ExamResult> SectionResults(int examId, int classId, int sectionId)
        {
            return _context.ExamResults
                .Include(er => er.Student)
                .Include(er => er.Exam)
                .Include(er => er.ExamResultDetails).ThenInclude(d => d.Subject)
                .Where(er => er.ExamId == examId &&
                             _context.Students.Any(s => s.Id == er.StudentId
                                                     && s.ClassId == classId
                                                     && s.SectionId == sectionId));
        }

        // Optional বিষয় ফেল গণনায় ধরা হয় না
        private static int CountFails(ExamResult er) =>
            er.ExamResultDetails?.Count(d => !d.IsPassed && d.Subject != null && !d.Subject.IsOptional) ?? 0;
        
        private static int RollNumber(string? roll) =>
            int.TryParse(roll, out var number) ? number : int.MaxValue;

        private static List<ExamResult> Rank(IEnumerable<ExamResult> results) =>
            results
                .OrderBy(er => GetRankTier(er))
                .ThenBy(er => GetRankTier(er) == 2 ? CountFails(er) : 0)
                .ThenByDescending(er => er.TotalMarks)
                .ThenByDescending(er => er.GPA)
                .ThenBy(er => RollNumber(er.Student?.Roll))
                .ToList();
        private static int GetRankTier(ExamResult er)
        {          
            if (er.IsPassed && !er.IsSpecialConsideration) return 0;
           
            if (er.IsSpecialConsideration) return 1;
          
            return 2;
        }
        private async Task RecalculateMeritPositions(int examId, int classId, int sectionId)
        { 
            var ranked = Rank(await SectionResults(examId, classId, sectionId).ToListAsync());

            int position = 1;
            foreach (var er in ranked)
            {
                if (er.IsPassed)
                {
                    er.MeritPosition = position++;
                }
                else
                {
                    er.MeritPosition = 0;
                }
            }

            await _context.SaveChangesAsync();
        }

        private bool IsValidToken(int id, string? token)
        {
            if (string.IsNullOrEmpty(token)) return false;

            try
            {
                return _protector.Unprotect(token) == id.ToString();
            }
            catch (CryptographicException)
            {
                return false;
            }
        }

        private async Task<(string NameEn, string NameBn, string PublishDate, string ControllerName)> GetTranscriptHeaderAsync()
        {
            var setting = await _context.SystemSettings.FirstOrDefaultAsync();

            return (
                setting?.MadrasahNameEn ?? DefaultNameEn,
                setting?.MadrasahNameBn ?? DefaultNameBn,
                setting?.PublishDateText ?? DateTime.Now.ToString("dd MMMM yyyy"),
                setting?.ControllerName ?? "Controller of Examinations");
        }

        private async Task<TranscriptViewModel> BuildTranscriptAsync(
            ExamResult er,
            (string NameEn, string NameBn, string PublishDate, string ControllerName) header)
        {
            var student = er.Student!;

            return new TranscriptViewModel
            {
                MadrasahNameEn = header.NameEn,
                MadrasahNameBn = header.NameBn,
                PublishDateText = header.PublishDate,
                ControllerName = header.ControllerName,
                StudentName = student.Name ?? "",
                StudentPhotoPath = student.PhotoPath,
                FatherName = string.IsNullOrWhiteSpace(student.FatherName) ? "N/A" : student.FatherName,
                MotherName = string.IsNullOrWhiteSpace(student.MotherName) ? "N/A" : student.MotherName,
                ClassName = student.Class?.ClassName ?? "",
                SectionName = student.Section?.SectionName ?? "",
                Roll = student.Roll ?? "",
                Session = student.Session ?? "",
                ExamName = er.Exam?.ExamName ?? "",
                TotalMarks = er.TotalMarks,
                FullMarks = er.FullMarks,
                GPA = er.GPA,
                FinalGrade = er.FinalGrade,
                ResultStatus = er.IsPassed ? "PASSED" : "FAILED",
                IsSpecialConsideration = er.IsSpecialConsideration,
                MeritPosition = er.MeritPosition,
                FailedSubjectCount = CountFails(er),
                Rows = await BuildTranscriptRowsAsync(er)
            };
        }

        private async Task<List<TranscriptRowItem>> BuildTranscriptRowsAsync(ExamResult examResult)
        {
            var rows = new List<TranscriptRowItem>();

            var details = examResult.ExamResultDetails
                .Where(d => d.Subject != null)
                .OrderBy(d => d.Subject!.SubjectOrder)
                .ThenBy(d => d.SubjectId)
                .ToList();

            var marks = await _context.Marks
                .Where(m => m.StudentId == examResult.StudentId && m.ExamId == examResult.ExamId)
                .ToListAsync();

            var gradingScale = await _context.GradingScales
                .Include(gs => gs.GradeRanges)
                .FirstOrDefaultAsync();

            var groups = details.GroupBy(d =>
                string.IsNullOrWhiteSpace(d.Subject!.PaperGroup)
                    ? $"SINGLE_{d.SubjectId}"
                    : $"GROUP_{d.Subject!.PaperGroup}");

            foreach (var g in groups)
            {
                var list = g.OrderBy(x => x.Subject!.PaperNo).ToList();
                var d1 = list[0];
                var s1 = d1.Subject!;
                var m1 = marks.FirstOrDefault(x => x.SubjectId == s1.Id);

                if (list.Count == 1)
                {
                    rows.Add(new TranscriptRowItem
                    {
                        IsTwoPaper = false,
                        IsOptional = s1.IsOptional,
                        SubjectCode = s1.SubjectCode ?? "",
                        FullMarks = d1.FullMarks,
                        SubjectName = s1.SubjectName,
                        TheoryFirst = GetTheory(m1, s1),
                        MCQFirst = GetMCQ(m1, s1),
                        PracFirst = GetPrac(m1, s1),
                        Total = d1.ObtainedMarks,
                        Grade = d1.LetterGrade,
                        GradePoint = d1.GradePoint
                    });
                    continue;
                }

                var d2 = list[1];
                var s2 = d2.Subject!;
                var m2 = marks.FirstOrDefault(x => x.SubjectId == s2.Id);

                decimal combinedFull = d1.FullMarks + d2.FullMarks;
                decimal combinedObtained = d1.ObtainedMarks + d2.ObtainedMarks;

                string combinedGrade = "F";
                decimal combinedGP = 0;

                if (combinedFull > 0 && gradingScale != null)
                {
                    decimal pct = combinedObtained / combinedFull * 100m;

                    // 79.5 এর মতো ভগ্নাংশ যেন দুই রেঞ্জের ফাঁকে না পড়ে
                    var range = gradingScale.GradeRanges
                        .OrderByDescending(r => r.MinPercentage)
                        .FirstOrDefault(r => pct >= r.MinPercentage);
                    combinedGrade = range?.LetterGrade ?? "F";
                    combinedGP = range?.GradePoint ?? 0;
                }

                rows.Add(new TranscriptRowItem
                {
                    IsTwoPaper = true,
                    IsOptional = s1.IsOptional,
                    FirstPaperCode = s1.SubjectCode ?? "",
                    SecondPaperCode = s2.SubjectCode ?? "",
                    FullMarks = combinedFull,
                    FirstPaperName = s1.SubjectName,
                    SecondPaperName = s2.SubjectName,
                    TheoryFirst = GetTheory(m1, s1),
                    TheorySecond = GetTheory(m2, s2),
                    MCQFirst = GetMCQ(m1, s1),
                    MCQSecond = GetMCQ(m2, s2),
                    PracFirst = GetPrac(m1, s1),
                    PracSecond = GetPrac(m2, s2),
                    Total = combinedObtained,
                    Grade = combinedGrade,
                    GradePoint = combinedGP
                });
            }

            return rows;
        }

        private static string? GetTheory(Mark? m, Subject s)
        {
            if (m == null) return null;
            if (s.WrittenOnly) return m.WrittenMark?.ToString("0.##");
            return m.CQMark?.ToString("0.##");
        }

        private static string? GetMCQ(Mark? m, Subject s)
        {
            if (s.MCQFullMark <= 0 || m == null) return "-";
            return (m.MCQMark ?? 0).ToString("0.##");
        }

        private static string? GetPrac(Mark? m, Subject s)
        {
            if (!s.IsPractical || s.PracticalFullMark <= 0 || m == null) return "-";
            return (m.PracticalMark ?? 0).ToString("0.##");
        }
    }
}