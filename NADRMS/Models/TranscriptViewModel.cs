using System.ComponentModel.DataAnnotations.Schema;

namespace NADRMS.Models
{
    public class TranscriptViewModel
    {
        public string MadrasahNameEn { get; set; } = "Norsingpur Adarsha Dakhil Madrasah";
        public string MadrasahNameBn { get; set; } = "নরসিংপুর আদর্শ দাখিল মাদ্রাসা";
        public string ExamName { get; set; } = string.Empty;
        public string Session { get; set; } = string.Empty;
        public string PublishDateText { get; set; } = string.Empty;
        public string ControllerName { get; set; } = string.Empty;

        public string StudentName { get; set; } = string.Empty;
        public string FatherName { get; set; } = string.Empty;
        public string MotherName { get; set; } = string.Empty;
        public string Roll { get; set; } = string.Empty;
        public string ClassName { get; set; } = string.Empty;
        public string SectionName { get; set; } = string.Empty;

        public decimal TotalMarks { get; set; }
        public decimal FullMarks { get; set; }
        public decimal GPA { get; set; }
        public string FinalGrade { get; set; } = string.Empty;
        public string ResultStatus { get; set; } = string.Empty;
        public bool IsSpecialConsideration { get; set; }
        public int FailedSubjectCount { get; set; }
        public int MeritPosition { get; set; }
        public string Comments { get; set; } = string.Empty;
        public string? StudentPhotoPath { get; set; }

        // Grading Scale (উপরে ডানদিকে দেখানোর জন্য)
        public List<GradeRangeItem> GradeRanges { get; set; } = new List<GradeRangeItem>();

        // টেবিলের প্রতিটি রো (একক অথবা দুই-পত্রের গ্রুপ)
        public List<TranscriptRowItem> Rows { get; set; } = new List<TranscriptRowItem>();
    }

    public class GradeRangeItem
    {
        public decimal MinPercentage { get; set; }
        public decimal MaxPercentage { get; set; }
        public string LetterGrade { get; set; } = string.Empty;
        public decimal GradePoint { get; set; }
    }

    public class TranscriptRowItem
    {
        public bool IsTwoPaper { get; set; }
        public bool IsOptional { get; set; } // 4th Subject
        // দুই পত্রের আলাদা কোড
        public string FirstPaperCode { get; set; } = string.Empty;
        public string SecondPaperCode { get; set; } = string.Empty;

        // একক বিষয়ের কোড / Full Marks
        public string SubjectCode { get; set; } = string.Empty;
        public decimal FullMarks { get; set; }      

        public string SubjectName { get; set; } = string.Empty;      // একক হলে
        public string FirstPaperName { get; set; } = string.Empty;   // Two Paper: ১ম পত্রের নাম
        public string SecondPaperName { get; set; } = string.Empty;  // Two Paper: ২য় পত্রের নাম

        public string? TheoryFirst { get; set; }
        public string? TheorySecond { get; set; }

        public string? MCQFirst { get; set; }
        public string? MCQSecond { get; set; }

        public string? PracFirst { get; set; }
        public string? PracSecond { get; set; }

        public decimal Total { get; set; }
        public string Grade { get; set; } = string.Empty;
        public decimal GradePoint { get; set; }
    }
}