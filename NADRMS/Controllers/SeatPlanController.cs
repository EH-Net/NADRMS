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
    public class SeatPlanController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IActivityLogService _logService;

        public SeatPlanController(ApplicationDbContext context, IActivityLogService logService)
        {
            _context = context;
            _logService = logService;
        }

        // ============================================================
        // INDEX
        // ============================================================
        public async Task<IActionResult> Index(int? examId)
        {
            ViewBag.ExamList = new SelectList(
                await _context.Exams.OrderByDescending(e => e.Id).ToListAsync(),
                "Id", "ExamName", examId);

            if (!examId.HasValue) return View(new List<ExamRoom>());

            var exam = await _context.Exams.FindAsync(examId.Value);
            if (exam == null) return NotFound();

            ViewBag.ExamId = examId;
            ViewBag.ExamName = exam.ExamName;
            ViewBag.Session = exam.Session;

            var rooms = await _context.ExamRooms
                .Include(r => r.SeatPlans)
                .Include(r => r.LeftSeatClass)
                .Include(r => r.CenterSeatClass)
                .Include(r => r.RightSeatClass)
                .Where(r => r.ExamId == examId)
                .OrderBy(r => r.Shift).ThenBy(r => r.RoomType).ThenBy(r => r.RoomName)
                .ToListAsync();

            return View(rooms);
        }

        // ============================================================
        // CREATE ROOM
        // ============================================================
        [HttpGet]
        public IActionResult CreateRoom(int? examId)
        {
            if (examId == null) return RedirectToAction(nameof(Index));

            ViewBag.ExamId = examId;
            ViewBag.ExamName = _context.Exams.Where(e => e.Id == examId).Select(e => e.ExamName).FirstOrDefault();

            return View(new ExamRoom
            {
                ExamId = examId.Value,
                LeftBenches = 5,
                RightBenches = 6,
                StudentsPerBench = 2,
                RoomType = "Boys",
                Shift = "Morning"
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateRoom(ExamRoom model)
        {
            ModelState.Remove("LeftSeatClassId");
            ModelState.Remove("CenterSeatClassId");
            ModelState.Remove("RightSeatClassId");

            if (ModelState.IsValid)
            {
                // একই শিফটে একই রুম নম্বর দুইবার নয়
                bool dup = await _context.ExamRooms.AnyAsync(r =>
                    r.ExamId == model.ExamId &&
                    r.RoomName == model.RoomName &&
                    r.Shift == model.Shift);

                if (dup)
                {
                    ModelState.AddModelError("RoomName", "এই শিফটে এই নম্বরে একটি রুম ইতিমধ্যে আছে।");
                    ViewBag.ExamId = model.ExamId;
                    ViewBag.ExamName = await _context.Exams.Where(e => e.Id == model.ExamId).Select(e => e.ExamName).FirstOrDefaultAsync();
                    return View(model);
                }

                _context.ExamRooms.Add(model);
                await _context.SaveChangesAsync();
                await _logService.LogAsync("Create", $"Room '{model.RoomName}' ({model.RoomType}, {model.Shift}) added (Exam {model.ExamId})");
                TempData["Success"] = "রুম সফলভাবে তৈরি হয়েছে!";
                return RedirectToAction(nameof(Index), new { examId = model.ExamId });
            }

            ViewBag.ExamId = model.ExamId;
            ViewBag.ExamName = await _context.Exams.Where(e => e.Id == model.ExamId).Select(e => e.ExamName).FirstOrDefaultAsync();
            return View(model);
        }

        // ============================================================
        // EDIT ROOM
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> EditRoom(int? id)
        {
            if (id == null) return NotFound();
            var room = await _context.ExamRooms.FindAsync(id);
            if (room == null) return NotFound();

            ViewBag.ExamId = room.ExamId;
            ViewBag.ExamName = await _context.Exams.Where(e => e.Id == room.ExamId).Select(e => e.ExamName).FirstOrDefaultAsync();
            return View(room);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditRoom(int id, ExamRoom model)
        {
            if (id != model.Id) return NotFound();
            ModelState.Remove("LeftSeatClassId");
            ModelState.Remove("CenterSeatClassId");
            ModelState.Remove("RightSeatClassId");

            if (ModelState.IsValid)
            {
                var room = await _context.ExamRooms.FindAsync(id);
                if (room == null) return NotFound();

                room.RoomName = model.RoomName;
                room.RoomType = model.RoomType;
                room.Shift = model.Shift;
                room.LeftBenches = model.LeftBenches;
                room.RightBenches = model.RightBenches;
                room.StudentsPerBench = model.StudentsPerBench;
                room.Remarks = model.Remarks;

                _context.Update(room);
                await _context.SaveChangesAsync();
                TempData["Success"] = "রুম আপডেট হয়েছে!";
                return RedirectToAction(nameof(Index), new { examId = room.ExamId });
            }

            ViewBag.ExamId = model.ExamId;
            ViewBag.ExamName = await _context.Exams.Where(e => e.Id == model.ExamId).Select(e => e.ExamName).FirstOrDefaultAsync();
            return View(model);
        }

        // ============================================================
        // DELETE ROOM
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteRoom(int id)
        {
            var room = await _context.ExamRooms.FindAsync(id);
            if (room != null)
            {
                int examId = room.ExamId;
                _context.ExamRooms.Remove(room);
                await _context.SaveChangesAsync();
                TempData["Success"] = "রুম ডিলিট হয়েছে।";
                return RedirectToAction(nameof(Index), new { examId });
            }
            return RedirectToAction(nameof(Index));
        }

        // ============================================================
        // ASSIGN
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> Assign(int? examId)
        {
            if (examId == null) return RedirectToAction(nameof(Index));

            var exam = await _context.Exams.FindAsync(examId);
            if (exam == null) return NotFound();

            ViewBag.ExamId = examId;
            ViewBag.ExamName = exam.ExamName;
            ViewBag.Session = exam.Session;

            var classes = await _context.Classes.OrderBy(c => c.ClassOrder).ThenBy(c => c.Id).ToListAsync();
            ViewBag.ClassList = new SelectList(classes, "Id", "ClassName");

            var rooms = await _context.ExamRooms
                .Include(r => r.SeatPlans)
                .Include(r => r.LeftSeatClass)
                .Include(r => r.CenterSeatClass)
                .Include(r => r.RightSeatClass)
                .Where(r => r.ExamId == examId)
                .OrderBy(r => r.Shift).ThenBy(r => r.RoomType).ThenBy(r => r.RoomName)
                .ToListAsync();

            return View(rooms);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignNow(int examId, int roomId, int? leftClassId, int? centerClassId, int? rightClassId)
        {
            var exam = await _context.Exams.FindAsync(examId);
            var room = await _context.ExamRooms.Include(r => r.SeatPlans).FirstOrDefaultAsync(r => r.Id == roomId);
            if (exam == null || room == null) return NotFound();

            bool hasCenter = room.StudentsPerBench >= 3;

            if (!leftClassId.HasValue || !rightClassId.HasValue)
            {
                TempData["Error"] = "Left Class এবং Right Class অবশ্যই সিলেক্ট করতে হবে।";
                return RedirectToAction(nameof(Assign), new { examId });
            }
            if (hasCenter && !centerClassId.HasValue)
            {
                TempData["Error"] = "এই রুমে প্রতি বেঞ্চে ৩ জন — Center Class সিলেক্ট করুন।";
                return RedirectToAction(nameof(Assign), new { examId });
            }

            room.LeftSeatClassId = leftClassId;
            room.CenterSeatClassId = hasCenter ? centerClassId : null;
            room.RightSeatClassId = rightClassId;

            if (room.SeatPlans != null && room.SeatPlans.Any())
                _context.SeatPlans.RemoveRange(room.SeatPlans);
            await _context.SaveChangesAsync();

            // ===== Boys = শুধু ছেলে, Girls = শুধু মেয়ে, Mixed = ছেলে+মেয়ে উভয়ই =====
            bool isMixed = room.RoomType == "Mixed";
            string? genderFilter = room.RoomType == "Boys" ? "Male"
                                 : room.RoomType == "Girls" ? "Female"
                                 : null;

            async Task<List<Student>> LoadClassStudents(int classId)
            {
                var q = _context.Students
                    .Where(s => s.ClassId == classId && s.Session == exam.Session);

                if (!isMixed && !string.IsNullOrEmpty(genderFilter))
                    q = q.Where(s => s.Gender == genderFilter);

                var list = await q.ToListAsync();
                return list.OrderBy(s => { int r; return int.TryParse(s.Roll, out r) ? r : int.MaxValue; }).ToList();
            }

            var leftStudents = await LoadClassStudents(leftClassId.Value);
            var centerStudents = hasCenter ? await LoadClassStudents(centerClassId!.Value) : new List<Student>();
            var rightStudents = await LoadClassStudents(rightClassId.Value);

            var benches = new List<(int Side, int BenchNo)>();
            for (int b = 1; b <= room.LeftBenches; b++) benches.Add((1, b));
            for (int b = 1; b <= room.RightBenches; b++) benches.Add((2, b));

            int li = 0, ci = 0, ri = 0, seatSerial = 0;

            foreach (var bench in benches)
            {
                // Position 1 = Left Seat
                if (li < leftStudents.Count)
                {
                    seatSerial++;
                    _context.SeatPlans.Add(new SeatPlan
                    {
                        ExamId = examId,
                        StudentId = leftStudents[li].Id,
                        ExamRoomId = room.Id,
                        SeatNo = seatSerial,
                        BenchSide = bench.Side,
                        BenchNumber = bench.BenchNo,
                        PositionInBench = 1
                    });
                    li++;
                }

                if (hasCenter)
                {
                    // Position 2 = Center Seat
                    if (ci < centerStudents.Count)
                    {
                        seatSerial++;
                        _context.SeatPlans.Add(new SeatPlan
                        {
                            ExamId = examId,
                            StudentId = centerStudents[ci].Id,
                            ExamRoomId = room.Id,
                            SeatNo = seatSerial,
                            BenchSide = bench.Side,
                            BenchNumber = bench.BenchNo,
                            PositionInBench = 2
                        });
                        ci++;
                    }

                    // Position 3 = Right Seat
                    if (ri < rightStudents.Count)
                    {
                        seatSerial++;
                        _context.SeatPlans.Add(new SeatPlan
                        {
                            ExamId = examId,
                            StudentId = rightStudents[ri].Id,
                            ExamRoomId = room.Id,
                            SeatNo = seatSerial,
                            BenchSide = bench.Side,
                            BenchNumber = bench.BenchNo,
                            PositionInBench = 3
                        });
                        ri++;
                    }
                }
                else
                {
                    // 2 per bench → Position 2 = Right Seat
                    if (ri < rightStudents.Count)
                    {
                        seatSerial++;
                        _context.SeatPlans.Add(new SeatPlan
                        {
                            ExamId = examId,
                            StudentId = rightStudents[ri].Id,
                            ExamRoomId = room.Id,
                            SeatNo = seatSerial,
                            BenchSide = bench.Side,
                            BenchNumber = bench.BenchNo,
                            PositionInBench = 2
                        });
                        ri++;
                    }
                }
            }

            await _context.SaveChangesAsync();

            int total = li + ci + ri;
            string msg = $"Room {room.RoomName} ({room.Shift}): {total} জনের সিট বরাদ্দ সম্পন্ন। " +
                         (hasCenter ? $"(L:{li} C:{ci} R:{ri}) — ৩ জন/বেঞ্চ" : $"(L:{li} R:{ri}) — ২ জন/বেঞ্চ");
            if (li < leftStudents.Count) msg += $" ⚠️ Left: {leftStudents.Count - li} বাদ";
            if (hasCenter && ci < centerStudents.Count) msg += $" ⚠️ Center: {centerStudents.Count - ci} বাদ";
            if (ri < rightStudents.Count) msg += $" ⚠️ Right: {rightStudents.Count - ri} বাদ";

            await _logService.LogAsync("Create", $"Seats assigned for Room '{room.RoomName}' ({room.Shift}): {total}");
            TempData["Success"] = msg;
            return RedirectToAction(nameof(Assign), new { examId });
        }

        // ============================================================
        // CLEAR ROOM
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ClearRoom(int roomId, int examId)
        {
            var plans = await _context.SeatPlans.Where(sp => sp.ExamRoomId == roomId).ToListAsync();
            _context.SeatPlans.RemoveRange(plans);
            await _context.SaveChangesAsync();
            TempData["Success"] = "রুমের সব বরাদ্দ মুছে ফেলা হয়েছে।";
            return RedirectToAction(nameof(Assign), new { examId });
        }

        // ============================================================
        // LAYOUT
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> Layout(int examId)
        {
            var exam = await _context.Exams.FindAsync(examId);
            if (exam == null) return NotFound();

            ViewBag.ExamName = exam.ExamName;
            ViewBag.Session = exam.Session;
            ViewBag.ExamId = examId;

            var rooms = await _context.ExamRooms
                .Include(r => r.SeatPlans).ThenInclude(sp => sp.Student)
                .Include(r => r.LeftSeatClass)
                .Include(r => r.CenterSeatClass)
                .Include(r => r.RightSeatClass)
                .Where(r => r.ExamId == examId)
                .OrderBy(r => r.Shift).ThenBy(r => r.RoomType).ThenBy(r => r.RoomName)
                .ToListAsync();

            return View(rooms);
        }

        // ============================================================
        // SINGLE ADMIT CARD
        // ============================================================
        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> AdmitCard(int id)
        {
            var sp = await _context.SeatPlans
                .Include(x => x.Student).ThenInclude(s => s!.Class)
                .Include(x => x.Student).ThenInclude(s => s!.Section)
                .Include(x => x.Exam)
                .Include(x => x.ExamRoom)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (sp == null) return NotFound();

            var setting = await _context.SystemSettings.FirstOrDefaultAsync();
            var subjects = await GetSubjectsForAdmitAsync(sp.ExamId, sp.Student!.ClassId, sp.Student.Group);

            var vm = new AdmitCardViewModel
            {
                MadrasahName = setting?.MadrasahNameEn ?? "Norsingpur Adarsha Dakhil Madrasah",
                MadrasahNameBn = setting?.MadrasahNameBn ?? "নরসিংপুর আদর্শ দাখিল মাদ্রাসা",
                ExamName = sp.Exam?.ExamName ?? "",
                ExamSession = sp.Exam?.Session ?? "",
                ExamDate = sp.Exam?.ExamDate ?? DateTime.Now,
                StudentName = sp.Student?.Name ?? "",
                Roll = sp.Student?.Roll ?? "",
                ClassName = sp.Student?.Class?.ClassName ?? "",
                SectionName = sp.Student?.Section?.SectionName ?? "",
                Group = string.IsNullOrWhiteSpace(sp.Student?.Group) ? "Common" : sp.Student!.Group,
                FatherName = string.IsNullOrWhiteSpace(sp.Student?.FatherName) ? "N/A" : sp.Student!.FatherName,
                MotherName = string.IsNullOrWhiteSpace(sp.Student?.MotherName) ? "N/A" : sp.Student!.MotherName,
                StudentPhotoPath = sp.Student?.PhotoPath,
                RoomName = sp.ExamRoom?.RoomName ?? "",
                RoomType = sp.ExamRoom?.RoomType ?? "",
                Shift = sp.ExamRoom?.Shift ?? "Morning",
                SeatNo = sp.SeatNo,
                BenchCode = sp.BenchCode,
                PrincipalName = setting?.SuperintendentName ?? "Principal",
                ControllerName = setting?.ControllerName ?? "Controller of Examinations",
                Subjects = subjects
            };
            return View(vm);
        }

        // ============================================================
        // ALL ADMIT CARDS (with Class / Section / Roll filter)
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> AllAdmitCards(int? examId, int? classId, int? sectionId, string? roll)
        {
            ViewBag.ExamList = new SelectList(
                await _context.Exams.OrderByDescending(e => e.Id).ToListAsync(),
                "Id", "ExamName", examId);

            ViewBag.ClassList = new SelectList(
                await _context.Classes.OrderBy(c => c.ClassOrder).ThenBy(c => c.Id).ToListAsync(),
                "Id", "ClassName", classId);

            if (classId.HasValue && classId > 0)
            {
                ViewBag.SectionList = new SelectList(
                    await _context.Sections.Where(s => s.ClassId == classId).OrderBy(s => s.SectionName).ToListAsync(),
                    "Id", "SectionName", sectionId);
            }
            else
            {
                ViewBag.SectionList = new SelectList(new List<Section>(), "Id", "SectionName");
            }

            ViewBag.ExamId = examId;
            ViewBag.ClassId = classId;
            ViewBag.SectionId = sectionId;
            ViewBag.Roll = roll ?? "";

            if (!examId.HasValue)
                return View(new List<AdmitCardViewModel>());

            var exam = await _context.Exams.FindAsync(examId.Value);
            if (exam == null) return NotFound();

            ViewBag.ExamName = exam.ExamName;
            ViewBag.ExamSession = exam.Session;

            var setting = await _context.SystemSettings.FirstOrDefaultAsync();

            // Base query
            var plansQuery = _context.SeatPlans
                .Include(sp => sp.Student).ThenInclude(s => s!.Class)
                .Include(sp => sp.Student).ThenInclude(s => s!.Section)
                .Include(sp => sp.ExamRoom)
                .Where(sp => sp.ExamId == examId.Value && sp.Student != null);

            // Filter: Class
            if (classId.HasValue && classId > 0)
                plansQuery = plansQuery.Where(sp => sp.Student!.ClassId == classId.Value);

            // Filter: Section
            if (sectionId.HasValue && sectionId > 0)
                plansQuery = plansQuery.Where(sp => sp.Student!.SectionId == sectionId.Value);

            // Filter: Roll (contains)
            if (!string.IsNullOrWhiteSpace(roll))
            {
                var rollTrim = roll.Trim();
                plansQuery = plansQuery.Where(sp => sp.Student!.Roll.Contains(rollTrim));
            }

            var plans = await plansQuery.ToListAsync();

            // Sort by Class → Section → Roll (numeric)
            plans = plans
                .OrderBy(sp => sp.Student!.Class != null ? sp.Student.Class.ClassOrder : int.MaxValue)
                .ThenBy(sp => sp.Student!.Section != null ? sp.Student.Section.SectionName : "")
                .ThenBy(sp =>
                {
                    int r;
                    return int.TryParse(sp.Student!.Roll, out r) ? r : int.MaxValue;
                })
                .ToList();

            // Build AdmitCardViewModel list
            var cards = new List<AdmitCardViewModel>();
            foreach (var sp in plans)
            {
                var subjects = await GetSubjectsForAdmitAsync(examId.Value, sp.Student!.ClassId, sp.Student.Group);

                cards.Add(new AdmitCardViewModel
                {
                    MadrasahName = setting?.MadrasahNameEn ?? "Norsingpur Adarsha Dakhil Madrasah",
                    MadrasahNameBn = setting?.MadrasahNameBn ?? "নরসিংপুর আদর্শ দাখিল মাদ্রাসা",
                    ExamName = exam.ExamName,
                    ExamSession = exam.Session,
                    ExamDate = exam.ExamDate,
                    StudentName = sp.Student?.Name ?? "",
                    Roll = sp.Student?.Roll ?? "",
                    ClassName = sp.Student?.Class?.ClassName ?? "",
                    SectionName = sp.Student?.Section?.SectionName ?? "",
                    Group = string.IsNullOrWhiteSpace(sp.Student?.Group) ? "Common" : sp.Student!.Group,
                    FatherName = string.IsNullOrWhiteSpace(sp.Student?.FatherName) ? "N/A" : sp.Student!.FatherName,
                    MotherName = string.IsNullOrWhiteSpace(sp.Student?.MotherName) ? "N/A" : sp.Student!.MotherName,
                    StudentPhotoPath = sp.Student?.PhotoPath,
                    RoomName = sp.ExamRoom?.RoomName ?? "",
                    RoomType = sp.ExamRoom?.RoomType ?? "",
                    Shift = sp.ExamRoom?.Shift ?? "Morning",
                    SeatNo = sp.SeatNo,
                    BenchCode = sp.BenchCode,
                    PrincipalName = setting?.SuperintendentName ?? "Principal",
                    ControllerName = setting?.ControllerName ?? "Controller of Examinations",
                    Subjects = subjects
                });
            }

            return View(cards);
        }

        // হেল্পার: Exam + Class + Group অনুযায়ী সাবজেক্টের তালিকা
        private async Task<List<AdmitSubjectItem>> GetSubjectsForAdmitAsync(int examId, int classId, string? studentGroup)
        {
            var examSubjects = await _context.ExamSubjects
                .Include(es => es.Subject)
                .Where(es => es.ExamId == examId && es.ClassId == classId)
                .ToListAsync();

            var filtered = examSubjects
                .Where(es => es.Subject != null)
                .Select(es => es.Subject!)
                .Where(s => string.IsNullOrWhiteSpace(s.Group) ||
                            (!string.IsNullOrWhiteSpace(studentGroup) && s.Group == studentGroup))
                .OrderBy(s => s.SubjectOrder)
                .ThenBy(s => s.Id)
                .ToList();

            return filtered.Select(s => new AdmitSubjectItem
            {
                SubjectCode = s.SubjectCode ?? "-",
                SubjectName = s.SubjectName
            }).ToList();
        }

        [HttpGet]
        public async Task<IActionResult> DeskLabel(int? examId, int? roomId)
        {
            ViewBag.ExamList = new SelectList(
                await _context.Exams.OrderByDescending(e => e.Id).ToListAsync(),
                "Id", "ExamName", examId);

            if (!examId.HasValue)
            {
                ViewBag.RoomList = new SelectList(new List<ExamRoom>(), "Id", "RoomName");
                return View(new List<SeatPlan>());
            }

            var exam = await _context.Exams.FindAsync(examId.Value);
            if (exam == null) return NotFound();

            var setting = await _context.SystemSettings.FirstOrDefaultAsync();

            ViewBag.ExamId = examId;
            ViewBag.RoomId = roomId;
            ViewBag.ExamName = exam.ExamName;
            ViewBag.ExamSession = exam.Session;

            ViewBag.MadrasahName = setting?.MadrasahNameEn ?? "Norshingpur Adarsha Dakhil Madrasah";
            ViewBag.MadrasahNameBn = setting?.MadrasahNameBn ?? "নরসিংপুর আদর্শ দাখিল মাদ্রাসা";
            ViewBag.Address = setting?.BoardName ?? "Norsingpur,Dowarabazar,Sunamganj"; 
            var rooms = await _context.ExamRooms
                .Where(r => r.ExamId == examId)
                .OrderBy(r => r.Shift).ThenBy(r => r.RoomType).ThenBy(r => r.RoomName)
                .ToListAsync();
            ViewBag.RoomList = new SelectList(rooms, "Id", "RoomName", roomId);

            var query = _context.SeatPlans
    .Include(sp => sp.Student).ThenInclude(s => s!.Class)
    .Include(sp => sp.Student).ThenInclude(s => s!.Section)
    .Include(sp => sp.ExamRoom)
    .Where(sp => sp.ExamId == examId && sp.Student != null);
            if (roomId.HasValue && roomId > 0)
                query = query.Where(sp => sp.ExamRoomId == roomId);

            var plans = await query
                .OrderBy(sp => sp.ExamRoom!.Shift)
                .ThenBy(sp => sp.ExamRoom!.RoomName)
                .ThenBy(sp => sp.SeatNo)
                .ToListAsync();

            return View(plans);
        }
    }
}