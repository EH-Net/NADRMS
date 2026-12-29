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
        // INDEX — Exam অনুযায়ী রুমের তালিকা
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

            ViewBag.AllClasses = await _context.Classes
                .OrderBy(c => c.ClassOrder).ThenBy(c => c.Id)
                .ToListAsync();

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
        // ROOMFLOW (GET) — ৫ ধাপের রুম সেটআপ ও আসন বণ্টন
        // ============================================================
        [HttpGet]
        public async Task<IActionResult> RoomFlow(int? examId, int? selectedRoomId)
        {
            ViewBag.ExamList = new SelectList(
                await _context.Exams.OrderByDescending(e => e.Id).ToListAsync(),
                "Id", "ExamName", examId);

            if (!examId.HasValue)
            {
                ViewBag.ClassList = new List<Classes>();
                ViewBag.Rooms = new List<ExamRoom>();
                return View(new List<SeatPlan>());
            }

            var exam = await _context.Exams.FindAsync(examId.Value);
            if (exam == null) return NotFound();

            ViewBag.ExamId = examId.Value;
            ViewBag.ExamName = exam.ExamName;
            ViewBag.Session = exam.Session;

            var classes = await _context.Classes
                .OrderBy(c => c.ClassOrder).ThenBy(c => c.Id)
                .ToListAsync();
            ViewBag.ClassList = classes;

            var rooms = await _context.ExamRooms
                .Where(r => r.ExamId == examId.Value)
                .OrderBy(r => r.Shift).ThenBy(r => r.RoomType).ThenBy(r => r.RoomName)
                .ToListAsync();
            ViewBag.Rooms = rooms;

            int? currentRoomId = selectedRoomId ?? rooms.FirstOrDefault()?.Id;
            ViewBag.SelectedRoomId = currentRoomId;

            var selectedRoom = rooms.FirstOrDefault(r => r.Id == currentRoomId);

            var (leftCaps, rightCaps) = ParseBenchConfig(
                selectedRoom?.BenchConfig,
                selectedRoom?.LeftBenches ?? 0,
                selectedRoom?.RightBenches ?? 0,
                selectedRoom?.StudentsPerBench ?? 2);

            ViewBag.LeftCaps = leftCaps;
            ViewBag.RightCaps = rightCaps;

            int maxBenchCap = Math.Max(
                leftCaps.DefaultIfEmpty(2).Max(),
                rightCaps.DefaultIfEmpty(2).Max());
            ViewBag.MaxBenchCap = maxBenchCap;

            var posMap = new Dictionary<int, int>();
            if (!string.IsNullOrWhiteSpace(selectedRoom?.PositionClassMapping))
            {
                foreach (var part in selectedRoom.PositionClassMapping.Split(',', StringSplitOptions.RemoveEmptyEntries))
                {
                    var kv = part.Split(':', 2);
                    if (kv.Length == 2 &&
                        int.TryParse(kv[0], out int pos) &&
                        int.TryParse(kv[1], out int cid))
                    {
                        posMap[pos] = cid;
                    }
                }
            }
            ViewBag.PositionClassMap = posMap;

            var seatPlans = new List<SeatPlan>();
            if (currentRoomId.HasValue)
            {
                seatPlans = await _context.SeatPlans
                    .Include(sp => sp.Student).ThenInclude(s => s!.Class)
                    .Include(sp => sp.Student).ThenInclude(s => s!.Section)
                    .Include(sp => sp.ExamRoom)
                    .Where(sp => sp.ExamRoomId == currentRoomId.Value)
                    .OrderBy(sp => sp.BenchSide)
                    .ThenBy(sp => sp.BenchNumber)
                    .ThenBy(sp => sp.PositionInBench)
                    .ToListAsync();
            }

            return View(seatPlans);
        }

        // ============================================================
        // ROOMFLOW STEP 3: রুম সেভ
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveRoomFlow(int examId, string roomName, string shift, string roomType, string benchConfig, bool splitGenderBySide = false)
        {
            if (string.IsNullOrWhiteSpace(roomName))
            {
                TempData["Error"] = "রুম নম্বর দিন।";
                return RedirectToAction(nameof(RoomFlow), new { examId });
            }

            bool dup = await _context.ExamRooms.AnyAsync(r =>
                r.ExamId == examId && r.RoomName == roomName.Trim() && r.Shift == shift);

            if (dup)
            {
                TempData["Error"] = "এই শিফটে এই নম্বরে একটি রুম ইতিমধ্যে আছে।";
                return RedirectToAction(nameof(RoomFlow), new { examId });
            }

            var (leftCaps, rightCaps) = ParseBenchConfig(benchConfig, 0, 0, 2);
            int maxCap = Math.Max(
                leftCaps.DefaultIfEmpty(2).Max(),
                rightCaps.DefaultIfEmpty(2).Max());

            var room = new ExamRoom
            {
                ExamId = examId,
                RoomName = roomName.Trim(),
                Shift = shift,
                RoomType = roomType,
                LeftBenches = leftCaps.Count,
                RightBenches = rightCaps.Count,
                StudentsPerBench = maxCap,
                BenchConfig = $"L:{string.Join(",", leftCaps)};R:{string.Join(",", rightCaps)}",
                SplitGenderBySide = splitGenderBySide
            };

            _context.ExamRooms.Add(room);
            await _context.SaveChangesAsync();
            await _logService.LogAsync("Create", $"Room '{room.RoomName}' ({room.RoomType}, {room.Shift}) added via RoomFlow");

            TempData["Success"] = $"রুম {room.RoomName} ({room.Shift}) সফলভাবে সেভ হয়েছে!";
            return RedirectToAction(nameof(RoomFlow), new { examId, selectedRoomId = room.Id });
        }

        // ============================================================
        // ROOMFLOW STEP 5: আসন বণ্টন
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignRoomFlow(
            int examId, int roomId,
            List<int>? classIds,
            int? pos1ClassId, int? pos2ClassId, int? pos3ClassId, int? pos4ClassId)
        {
            var exam = await _context.Exams.FindAsync(examId);
            var room = await _context.ExamRooms.Include(r => r.SeatPlans).FirstOrDefaultAsync(r => r.Id == roomId);
            if (exam == null || room == null) return NotFound();

            // পজিশন ম্যাপিং তৈরি
            var posMap = new Dictionary<int, int?>();
            if (pos1ClassId.HasValue && pos1ClassId > 0) posMap[1] = pos1ClassId;
            if (pos2ClassId.HasValue && pos2ClassId > 0) posMap[2] = pos2ClassId;
            if (pos3ClassId.HasValue && pos3ClassId > 0) posMap[3] = pos3ClassId;
            if (pos4ClassId.HasValue && pos4ClassId > 0) posMap[4] = pos4ClassId;

            bool usePositionMapping = posMap.Any();

            var neededClassIds = usePositionMapping
                ? posMap.Values.Where(v => v.HasValue).Select(v => v!.Value).Distinct().ToList()
                : (classIds ?? new List<int>());

            if (!neededClassIds.Any())
            {
                TempData["Error"] = "অন্তত একটি ক্লাস (অথবা পজিশন ম্যাপিং) সিলেক্ট করুন।";
                return RedirectToAction(nameof(RoomFlow), new { examId, selectedRoomId = roomId });
            }

            var (leftCaps, rightCaps) = ParseBenchConfig(room.BenchConfig, room.LeftBenches, room.RightBenches, room.StudentsPerBench);

            string? genderFilter = room.RoomType == "Boys" ? "Male"
                                 : room.RoomType == "Girls" ? "Female"
                                 : null;

            // এই পরীক্ষায় অন্য রুমে যারা আসন পেয়েছে তাদের বাদ দিন
            var seatedElsewhere = _context.SeatPlans
                .Where(sp => sp.ExamId == examId && sp.ExamRoomId != roomId)
                .Select(sp => sp.StudentId);

            var studentsList = await _context.Students
                .Include(s => s.Class)
                .Where(s => neededClassIds.Contains(s.ClassId)
                         && s.Session == exam.Session
                         && !seatedElsewhere.Contains(s.Id))
                .ToListAsync();

            if (!string.IsNullOrEmpty(genderFilter))
                studentsList = studentsList.Where(s => s.Gender == genderFilter).ToList();

            int totalStudentsLoaded = studentsList.Count;

            if (totalStudentsLoaded == 0)
            {
                TempData["Error"] = "আসন দেওয়ার মতো কোনো শিক্ষার্থী নেই (সবাই হয়তো অন্য রুমে আসন পেয়েছে)।";
                return RedirectToAction(nameof(RoomFlow), new { examId, selectedRoomId = roomId });
            }

            room.PositionClassMapping = usePositionMapping
                ? string.Join(",", posMap.Where(x => x.Value.HasValue).Select(x => $"{x.Key}:{x.Value}"))
                : null;

            if (classIds != null && classIds.Any())
                room.SelectedClassIds = string.Join(",", classIds);

            // পুরনো প্ল্যান মুছুন — নতুন প্ল্যানের সাথে একবারেই সেভ হবে
            if (room.SeatPlans != null && room.SeatPlans.Any())
                _context.SeatPlans.RemoveRange(room.SeatPlans.ToList());

            var benchSlots = new List<(int Side, int BenchNo, int Capacity)>();
            for (int i = 0; i < leftCaps.Count; i++) benchSlots.Add((1, i + 1, leftCaps[i]));
            for (int i = 0; i < rightCaps.Count; i++) benchSlots.Add((2, i + 1, rightCaps[i]));

            int seatSerial = 0;
            int placedCount = 0;
            string extraMsg = "";

            if (room.SplitGenderBySide)
            {
                var boys = studentsList
                    .Where(s => s.Gender == "Male")
                    .OrderBy(s => s.Class != null ? s.Class.ClassOrder : int.MaxValue)
                    .ThenBy(s => s.ClassId)
                    .ThenBy(s => { int r; return int.TryParse(s.Roll, out r) ? r : int.MaxValue; })
                    .ToList();

                var girls = studentsList
                    .Where(s => s.Gender == "Female")
                    .OrderBy(s => s.Class != null ? s.Class.ClassOrder : int.MaxValue)
                    .ThenBy(s => s.ClassId)
                    .ThenBy(s => { int r; return int.TryParse(s.Roll, out r) ? r : int.MaxValue; })
                    .ToList();

                var unknown = studentsList
                    .Where(s => string.IsNullOrEmpty(s.Gender))
                    .ToList();

                int boyIdx = 0, girlIdx = 0;

                foreach (var bench in benchSlots)
                {
                    var queue = bench.Side == 1 ? boys : girls;
                    int idx = bench.Side == 1 ? boyIdx : girlIdx;

                    for (int pos = 1; pos <= bench.Capacity && idx < queue.Count; pos++)
                    {
                        seatSerial++;
                        _context.SeatPlans.Add(new SeatPlan
                        {
                            ExamId = examId,
                            StudentId = queue[idx].Id,
                            ExamRoomId = room.Id,
                            SeatNo = seatSerial,
                            BenchSide = bench.Side,
                            BenchNumber = bench.BenchNo,
                            PositionInBench = pos
                        });
                        placedCount++;
                        idx++;
                    }

                    if (bench.Side == 1) boyIdx = idx;
                    else girlIdx = idx;
                }

                extraMsg = $" বাম পাশে ছেলে: {boyIdx} জন, ডান পাশে মেয়ে: {girlIdx} জন।";
                if (boyIdx < boys.Count) extraMsg += $" ⚠️ ছেলেদের {boys.Count - boyIdx} জন বাম পাশে আসন পায়নি।";
                if (girlIdx < girls.Count) extraMsg += $" ⚠️ মেয়েদের {girls.Count - girlIdx} জন ডান পাশে আসন পায়নি।";
                if (unknown.Any()) extraMsg += $" ⚠️ {unknown.Count} জনের Gender নেই।";
            }
            else
            {
                var queues = studentsList
                    .GroupBy(s => s.ClassId)
                    .ToDictionary(
                        g => g.Key,
                        g => new Queue<Student>(g
                            .OrderBy(s => { int r; return int.TryParse(s.Roll, out r) ? r : int.MaxValue; })
                            .ToList())
                    );

                var sequentialList = studentsList
                    .OrderBy(s => s.Class != null ? s.Class.ClassOrder : int.MaxValue)
                    .ThenBy(s => s.ClassId)
                    .ThenBy(s => { int r; return int.TryParse(s.Roll, out r) ? r : int.MaxValue; })
                    .ToList();
                int seqIdx = 0;

                foreach (var bench in benchSlots)
                {
                    for (int pos = 1; pos <= bench.Capacity; pos++)
                    {
                        Student? studentToPlace = null;

                        if (usePositionMapping)
                        {
                            if (posMap.TryGetValue(pos, out int? mappedClassId) && mappedClassId.HasValue)
                            {
                                if (queues.TryGetValue(mappedClassId.Value, out var q) && q.Count > 0)
                                    studentToPlace = q.Dequeue();
                            }
                        }
                        else
                        {
                            if (seqIdx < sequentialList.Count)
                            {
                                studentToPlace = sequentialList[seqIdx];
                                seqIdx++;
                            }
                        }

                        if (studentToPlace != null)
                        {
                            seatSerial++;
                            _context.SeatPlans.Add(new SeatPlan
                            {
                                ExamId = examId,
                                StudentId = studentToPlace.Id,
                                ExamRoomId = room.Id,
                                SeatNo = seatSerial,
                                BenchSide = bench.Side,
                                BenchNumber = bench.BenchNo,
                                PositionInBench = pos
                            });
                            placedCount++;
                        }
                    }
                }
            }

            await _context.SaveChangesAsync();

            int totalCapacity = benchSlots.Sum(b => b.Capacity);
            string msg = $"{placedCount} জন শিক্ষার্থীর আসন বণ্টন সম্পন্ন হয়েছে (মোট ধারণক্ষমতা: {totalCapacity})।{extraMsg}";
            int unplaced = totalStudentsLoaded - placedCount;
            if (!room.SplitGenderBySide && unplaced > 0)
                msg += $" ⚠️ {unplaced} জন আসন না পেয়ে বাদ পড়েছে।";

            await _logService.LogAsync("Create", $"Seats assigned for Room '{room.RoomName}' ({room.Shift}): {placedCount}");
            TempData["Success"] = msg;
            return RedirectToAction(nameof(RoomFlow), new { examId, selectedRoomId = roomId });
        }

        // ============================================================
        // CLEAR ROOM ASSIGNMENTS
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ClearRoom(int roomId, int examId)
        {
            var plans = await _context.SeatPlans.Where(sp => sp.ExamRoomId == roomId).ToListAsync();
            _context.SeatPlans.RemoveRange(plans);
            await _context.SaveChangesAsync();
            TempData["Success"] = "রুমের সব বরাদ্দ মুছে ফেলা হয়েছে।";
            return RedirectToAction(nameof(RoomFlow), new { examId, selectedRoomId = roomId });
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
        // ALL ADMIT CARDS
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

            var plansQuery = _context.SeatPlans
                .Include(sp => sp.Student).ThenInclude(s => s!.Class)
                .Include(sp => sp.Student).ThenInclude(s => s!.Section)
                .Include(sp => sp.ExamRoom)
                .Where(sp => sp.ExamId == examId.Value && sp.Student != null);

            if (classId.HasValue && classId > 0)
                plansQuery = plansQuery.Where(sp => sp.Student!.ClassId == classId.Value);

            if (sectionId.HasValue && sectionId > 0)
                plansQuery = plansQuery.Where(sp => sp.Student!.SectionId == sectionId.Value);

            if (!string.IsNullOrWhiteSpace(roll))
            {
                var rollTrim = roll.Trim();
                plansQuery = plansQuery.Where(sp => sp.Student!.Roll.Contains(rollTrim));
            }

            var plans = await plansQuery.ToListAsync();

            plans = plans
                .OrderBy(sp => sp.Student!.Class != null ? sp.Student.Class.ClassOrder : int.MaxValue)
                .ThenBy(sp => sp.Student!.Section != null ? sp.Student.Section.SectionName : "")
                .ThenBy(sp => { int r; return int.TryParse(sp.Student!.Roll, out r) ? r : int.MaxValue; })
                .ToList();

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

        // ============================================================
        // DESK LABEL
        // ============================================================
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

        // ============================================================
        // HELPERS
        // ============================================================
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

        private (List<int> Left, List<int> Right) ParseBenchConfig(string? config, int fallbackLeft, int fallbackRight, int fallbackPerBench)
        {
            var left = new List<int>();
            var right = new List<int>();

            if (!string.IsNullOrWhiteSpace(config))
            {
                var parts = config.Split(';', StringSplitOptions.RemoveEmptyEntries);
                foreach (var part in parts)
                {
                    var kv = part.Split(':', 2);
                    if (kv.Length != 2) continue;

                    var caps = kv[1].Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(x => int.TryParse(x.Trim(), out int v) ? Math.Clamp(v, 1, 4) : 2)
                        .ToList();

                    if (kv[0].Trim().Equals("L", StringComparison.OrdinalIgnoreCase))
                        left.AddRange(caps);
                    else if (kv[0].Trim().Equals("R", StringComparison.OrdinalIgnoreCase))
                        right.AddRange(caps);
                }
            }

            if (!left.Any() && fallbackLeft > 0)
                for (int i = 0; i < fallbackLeft; i++) left.Add(Math.Clamp(fallbackPerBench, 1, 4));

            if (!right.Any() && fallbackRight > 0)
                for (int i = 0; i < fallbackRight; i++) right.Add(Math.Clamp(fallbackPerBench, 1, 4));

            return (left, right);
        }
    }
}