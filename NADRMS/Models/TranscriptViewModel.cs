using System.ComponentModel.DataAnnotations.Schema;

namespace NADRMS.Models
{
    public class TranscriptViewModel
    {
        public string SubjectCode { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string FatherName { get; set; } = "N/A"; // Placeholder if not in DB
        public string MotherName { get; set; } = "N/A"; // Placeholder if not in DB
        public string ClassName { get; set; } = string.Empty;
        public string SectionName { get; set; } = string.Empty;
        public string Roll { get; set; } = string.Empty;
        public string Session { get; set; } = string.Empty;
        public string ExamName { get; set; } = string.Empty;

        public decimal TotalMarks { get; set; }
        public decimal FullMarks { get; set; }
        public decimal GPA { get; set; }
        public string FinalGrade { get; set; } = string.Empty;
        public string ResultStatus { get; set; } = string.Empty; // PASSED / FAILED
        public int MeritPosition { get; set; }        
        public int FailedSubjectCount { get; set; }
        public string MadrasahNameEn { get; set; } = "Norshingpur Adarsha Dakhil Madrasah";
        public string MadrasahNameBn { get; set; } = "নরসিংপুর আদর্শ দাখিল মাদ্রাসা";
        public string PublishDateText { get; set; } = string.Empty;
        public string ControllerName { get; set; } = string.Empty;

        public List<TranscriptDetailViewModel> Subjects { get; set; } = new List<TranscriptDetailViewModel>();
    }

    public class TranscriptDetailViewModel
    {
        public string SubjectName { get; set; } = string.Empty;
        public decimal FullMarks { get; set; }
        public decimal ObtainedMarks { get; set; }
        public string LetterGrade { get; set; } = string.Empty;
        public decimal GradePoint { get; set; }
    }
}