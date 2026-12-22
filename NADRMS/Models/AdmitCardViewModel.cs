namespace NADRMS.Models
{
    public class AdmitCardViewModel
    {
        public string MadrasahName { get; set; } = string.Empty;
        public string MadrasahNameBn { get; set; } = string.Empty;
        public string ExamName { get; set; } = string.Empty;
        public string ExamSession { get; set; } = string.Empty;
        public DateTime ExamDate { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public string Roll { get; set; } = string.Empty;
        public string ClassName { get; set; } = string.Empty;
        public string SectionName { get; set; } = string.Empty;
        public string Group { get; set; } = string.Empty;
        public string FatherName { get; set; } = string.Empty;
        public string MotherName { get; set; } = string.Empty;
        public string RoomName { get; set; } = string.Empty;
        public string RoomType { get; set; } = string.Empty;
        public int SeatNo { get; set; }
        public string BenchCode { get; set; } = string.Empty;
    }
}