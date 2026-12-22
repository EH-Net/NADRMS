using Microsoft.EntityFrameworkCore;
using NADRMS.Data;
using NADRMS.Models;

namespace NADRMS.Services
{
    public class ResultCalculationService : IResultCalculationService
    {
        private readonly ApplicationDbContext _context;

        public ResultCalculationService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<ExamResult> CalculateStudentResultAsync(int studentId, int examId)
        {
            // ১. ডাটাবেস থেকে প্রয়োজনীয় ডেটা লোড করা
            var student = await _context.Students
                .Include(s => s.Class)
                .Include(s => s.Section)
                .FirstOrDefaultAsync(s => s.Id == studentId);

            if (student == null) throw new Exception("Student not found.");

            // পরীক্ষার সাথে যুক্ত সাবজেক্টগুলো বের করা (শিক্ষার্থীর গ্রুপ অনুযায়ী)
            var examSubjects = await _context.ExamSubjects
                .Include(es => es.Subject)
                .Where(es => es.ExamId == examId && es.ClassId == student.ClassId)
                .OrderBy(es => es.Subject.SubjectOrder)
                .ToListAsync();

            // যদি শিক্ষার্থীর গ্রুপ থাকে (Class 9/10), তবে শুধু সেই গ্রুপের সাবজেক্টগুলো নিন
            if (!string.IsNullOrEmpty(student.Group))
            {
                examSubjects = examSubjects
                    .Where(es => string.IsNullOrEmpty(es.Subject.Group) || es.Subject.Group == student.Group)
                    .ToList();
            }
            else
            {
                // যদি গ্রুপ না থাকে (Class 6-8), তবে শুধু Common সাবজেক্টগুলো নিন
                examSubjects = examSubjects
                    .Where(es => string.IsNullOrEmpty(es.Subject.Group))
                    .ToList();
            }

            // শিক্ষার্থীর মার্কগুলো বের করা
            var marks = await _context.Marks
                .Where(m => m.StudentId == studentId && m.ExamId == examId)
                .ToListAsync();

            // গ্রেডিং স্কেল এবং পলিসি লোড করা
            var policy = await _context.ResultPolicies.FirstOrDefaultAsync() ?? new ResultPolicy();
            var gradingScale = await _context.GradingScales
                .Include(gs => gs.GradeRanges)
                .FirstOrDefaultAsync();

            if (gradingScale == null) throw new Exception("Grading scale not configured.");

            // ২. ক্যালকুলেশন ভ্যারিয়েবল
            decimal totalObtained = 0;
            decimal totalFullMarks = 0;
            decimal totalGradePoints = 0;
            int subjectCount = 0;
            bool isFailedInAnySubject = false;
            int failedCount = 0; // ফেল করা বিষয়ের সংখ্যা ট্র্যাক করার জন্য

            var resultDetails = new List<ExamResultDetail>();

            // ৩. প্রতিটি সাবজেক্টের জন্য লুপ
            foreach (var es in examSubjects)
            {
                var subject = es.Subject;
                var mark = marks.FirstOrDefault(m => m.SubjectId == subject.Id);

                // সাবজেক্টের ফুল মার্ক বের করা
                decimal subjectFullMark = 0;
                if (subject.WrittenOnly) subjectFullMark += subject.WrittenFullMark;
                else subjectFullMark += (subject.CQFullMark + subject.MCQFullMark);

                if (subject.IsPractical) subjectFullMark += subject.PracticalFullMark;

                decimal obtainedMark = mark?.TotalMarks ?? 0;

                // পার্সেন্টেজ এবং গ্রেড বের করা
                decimal percentage = subjectFullMark > 0 ? (obtainedMark / subjectFullMark) * 100 : 0;

                var gradeRange = gradingScale.GradeRanges
                    .FirstOrDefault(gr => percentage >= gr.MinPercentage && percentage <= gr.MaxPercentage);

                string letterGrade = gradeRange?.LetterGrade ?? "F";
                decimal gradePoint = gradeRange?.GradePoint ?? 0;
                bool isPassed = percentage >= policy.PassMark;

                if (!isPassed)
                {
                    isFailedInAnySubject = true;
                    failedCount++; // যদি ফেল করে তবে সংখ্যা ১ বাড়বে
                }

                // রেজাল্ট ডিটেইলস তৈরি
                resultDetails.Add(new ExamResultDetail
                {
                    SubjectId = subject.Id,
                    ObtainedMarks = obtainedMark,
                    FullMarks = subjectFullMark,
                    LetterGrade = letterGrade,
                    GradePoint = gradePoint,
                    IsPassed = isPassed
                });

                // ফাইনাল টোটালের জন্য যোগ করা
                totalObtained += obtainedMark;
                totalFullMarks += subjectFullMark;
                totalGradePoints += gradePoint;
                subjectCount++;
            }

            // ৪. ফাইনাল GPA এবং রেজাল্ট ক্যালকুলেশন
            decimal finalPercentage = totalFullMarks > 0 ? (totalObtained / totalFullMarks) * 100 : 0;

            decimal finalGPA = subjectCount > 0 ? (totalGradePoints / subjectCount) : 0;
            finalGPA = Math.Round(finalGPA, policy.DecimalPlacesForGPA);

            // ফেল পলিসি চেক (যদি কোনো একটাতে ফেল করে এবং পলিসি থাকে)
            bool finalIsPassed = true;
            if (policy.FailIfAnySubjectFails && isFailedInAnySubject)
            {
                finalIsPassed = false;
                finalGPA = 0; // ফেল করলে GPA 0
            }
            else if (finalPercentage < policy.PassMark)
            {
                finalIsPassed = false;
                finalGPA = 0;
            }

            // ফাইনাল গ্রেড (GPA থেকে)
            string finalGrade = "F";
            if (finalIsPassed)
            {
                // সবচেয়ে কাছাকাছি গ্রেড পয়েন্ট খোঁজা
                var finalGradeRange = gradingScale.GradeRanges
                    .OrderByDescending(gr => gr.GradePoint)
                    .FirstOrDefault(gr => finalGPA >= gr.GradePoint);
                finalGrade = finalGradeRange?.LetterGrade ?? "F";
            }

            // ৫. ExamResult অবজেক্ট তৈরি বা আপডেট করা
            var existingResult = await _context.ExamResults
                .Include(er => er.ExamResultDetails)
                .FirstOrDefaultAsync(er => er.StudentId == studentId && er.ExamId == examId);

            if (existingResult != null)
            {
                // পুরানো ডিটেইলস ডিলিট করে নতুন যোগ করা (সহজ উপায়)
                _context.ExamResultDetails.RemoveRange(existingResult.ExamResultDetails);
                existingResult.ExamResultDetails.Clear();

                existingResult.TotalMarks = totalObtained;
                existingResult.FullMarks = totalFullMarks;
                existingResult.Percentage = finalPercentage;
                existingResult.GPA = finalGPA;
                existingResult.FinalGrade = finalGrade;
                existingResult.IsPassed = finalIsPassed;
                existingResult.FailedSubjectCount = failedCount; // এখানে ফেল করা বিষয়ের সংখ্যা সেভ হচ্ছে
                existingResult.ExamResultDetails = resultDetails;
            }
            else
            {
                var newResult = new ExamResult
                {
                    StudentId = studentId,
                    ExamId = examId,
                    TotalMarks = totalObtained,
                    FullMarks = totalFullMarks,
                    Percentage = finalPercentage,
                    GPA = finalGPA,
                    FinalGrade = finalGrade,
                    IsPassed = finalIsPassed,
                    FailedSubjectCount = failedCount, // এখানে ফেল করা বিষয়ের সংখ্যা সেভ হচ্ছে
                    ExamResultDetails = resultDetails
                };
                _context.ExamResults.Add(newResult);
            }

            return existingResult ?? _context.ExamResults.Local.FirstOrDefault(er => er.StudentId == studentId && er.ExamId == examId);
        }

        public async Task GenerateExamResultsForClassAsync(int examId, int classId, int sectionId)
        {
            var students = await _context.Students
                .Where(s => s.ClassId == classId && s.SectionId == sectionId)
                .ToListAsync();

            foreach (var student in students)
            {
                await CalculateStudentResultAsync(student.Id, examId);
            }
            await _context.SaveChangesAsync();

            // মেরিট পজিশন আপডেট
            // অর্ডার: পাস আগে → ফেলকৃতদের মধ্যে কম বিষয় ফেল আগে → বেশি নম্বর আগে → বেশি GPA আগে → ছোট রোল আগে
            var resultsList = await _context.ExamResults
                .Include(er => er.Student)
                .Include(er => er.ExamResultDetails)   // ফেল কাউন্টের জন্য দরকার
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

            int rank = 0;
            decimal? prevTotal = null;
            decimal? prevGpa = null;
            int? prevFailedCount = null;
            bool? prevPassed = null;

            for (int i = 0; i < results.Count; i++)
            {
                var cur = results[i];
                int curFailed = cur.IsPassed ? 0 : cur.ExamResultDetails.Count(d => !d.IsPassed);

                // টাই: পাস/ফেল স্ট্যাটাস, ফেল কাউন্ট, Total Marks, GPA — সবই আগের জনের সমান হলে
                bool isTie = prevPassed.HasValue &&
                             prevPassed == cur.IsPassed &&
                             prevFailedCount == curFailed &&
                            prevTotal == cur.TotalMarks &&
                             prevGpa == cur.GPA;

                if (!isTie) rank = i + 1;

                // ⚠️ ফেলকৃতদের জন্য MeritPosition = 0 (মেরিট নম্বর দেওয়া হয় না)
                results[i].MeritPosition = results[i].IsPassed ? rank : 0;

                prevPassed = cur.IsPassed;
                prevFailedCount = curFailed;
                prevTotal = cur.TotalMarks;
                prevGpa = cur.GPA;
            }

            await _context.SaveChangesAsync();
        }
    }
}