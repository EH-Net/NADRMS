namespace NADRMS.Models
{
    public class TabulationSheetViewModel
    {
        public string MadrasahNameEn { get; set; } = "Norsingpur Adarsha Dakhil Madrasa";
        public string MadrasahNameBn { get; set; } = "নরসিংহপুর আদর্শ দাখিল মাদ্রাসা";
        public string ExamName { get; set; } = string.Empty;
        public string Session { get; set; } = string.Empty;
        public string ClassName { get; set; } = string.Empty;
        public string SectionName { get; set; } = string.Empty;
        public string PublishDateText { get; set; } = string.Empty;

        public int TotalStudents { get; set; }
        public int Appeared { get; set; }
        public int PassedAll { get; set; }
        public decimal PassPercentage { get; set; }
        public int FailedOneSubject { get; set; }
        public int FailedMultipleSubjects { get; set; }
        public int Absent { get; set; }

        public int GpaAPlus { get; set; }
        public int GpaA { get; set; }
        public int GpaAMinus { get; set; }
        public int GpaB { get; set; }
        public int GpaC { get; set; }
        public int GpaD { get; set; }
        public int GpaF { get; set; }

        public List<TabulationSubjectColumn> Subjects { get; set; } = new List<TabulationSubjectColumn>();
        public List<TabulationStudentRow> Rows { get; set; } = new List<TabulationStudentRow>();
    }

    public class TabulationSubjectColumn
    {
        public int SubjectId { get; set; }
        public string SubjectCode { get; set; } = string.Empty;
        public string SubjectName { get; set; } = string.Empty;
        public decimal FullMarks { get; set; }
        public bool WrittenOnly { get; set; }
        public bool IsPractical { get; set; }
        // নতুন যোগ 
        public int WrittenFullMark { get; set; }
        public int CQFullMark { get; set; }
        public int MCQFullMark { get; set; }
        public int PracticalFullMark { get; set; }
    }

    public class TabulationStudentRow
    {
        public int StudentId { get; set; }
        public string Roll { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public int MeritPosition { get; set; }
        public bool IsPassed { get; set; }
        public decimal TotalMarks { get; set; }
        public decimal FullMarks { get; set; }
        public decimal GPA { get; set; }
        public string FinalGrade { get; set; } = string.Empty;
        public int FailedSubjectCount { get; set; }
        public bool HasAnyMark { get; set; }

        public List<TabulationSubjectMark> SubjectMarks { get; set; } = new List<TabulationSubjectMark>();
    }

    public class TabulationSubjectMark
    {
        public int SubjectId { get; set; }
        public decimal? WrittenOrCQ { get; set; }
        public decimal? MCQ { get; set; }
        public decimal? Practical { get; set; }
        public decimal Total { get; set; }
        public decimal GradePoint { get; set; }
        public string LetterGrade { get; set; } = "-";
        public bool IsPassed { get; set; }
    }
}