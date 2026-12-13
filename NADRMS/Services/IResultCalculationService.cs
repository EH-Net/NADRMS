using NADRMS.Models;

namespace NADRMS.Services
{
    public interface IResultCalculationService
    {
        // একটি শিক্ষার্থীর সম্পূর্ণ ফলাফল ক্যালকুলেট করা
        Task<ExamResult> CalculateStudentResultAsync(int studentId, int examId);

        // পুরো ক্লাসের ফলাফল জেনারেট করা
        Task GenerateExamResultsForClassAsync(int examId, int classId, int sectionId);
    }
}