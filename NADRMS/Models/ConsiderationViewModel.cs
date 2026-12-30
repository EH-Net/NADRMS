namespace NADRMS.Models
{
    public class ConsiderationViewModel
    {
        public int ExamId { get; set; }
        public int ClassId { get; set; }
        public int SectionId { get; set; }
        public string MadrasahNameEn { get; set; } = "";
        public string ExamName { get; set; } = "";
        public string ClassName { get; set; } = "";
        public string SectionName { get; set; } = "";
        public string Session { get; set; } = "";
        public List<ConsiderationItem> Items { get; set; } = new();
    }

    public class ConsiderationItem
    {
        public int ExamResultId { get; set; }
        public string Roll { get; set; } = "";
        public string Name { get; set; } = "";
        public decimal TotalMarks { get; set; }
        public decimal GPA { get; set; }
        public string FinalGrade { get; set; } = "";
        public bool IsPassed { get; set; }
        public bool IsSpecialConsideration { get; set; }
        public int FailCount { get; set; }
        public bool PromoteToPassed { get; set; }
    }
}