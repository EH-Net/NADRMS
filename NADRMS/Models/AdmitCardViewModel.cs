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
        public string? StudentPhotoPath { get; set; }

        public string RoomName { get; set; } = string.Empty;
        public string RoomType { get; set; } = string.Empty;
        public string Shift { get; set; } = string.Empty;
        public int SeatNo { get; set; }
        public string BenchCode { get; set; } = string.Empty;

        public string PrincipalName { get; set; } = "Superintendent";
        public string ControllerName { get; set; } = "Controller of Examinations";

        public List<AdmitSubjectItem> Subjects { get; set; } = new List<AdmitSubjectItem>();
    }

    public class AdmitSubjectItem
    {
        public string SubjectCode { get; set; } = string.Empty;
        public string SubjectName { get; set; } = string.Empty;
    }
}