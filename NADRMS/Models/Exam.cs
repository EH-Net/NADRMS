using System.ComponentModel.DataAnnotations;

namespace NADRMS.Models
{
    public class Exam
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Exam name is required.")]
        [StringLength(100)]
        public string ExamName { get; set; } = string.Empty; // e.g., Half Yearly 2026

        [Required]
        [StringLength(20)]
        public string Session { get; set; } = string.Empty;

        [DataType(DataType.Date)]
        public DateTime ExamDate { get; set; }

        // Navigation Properties
        public ICollection<ExamSubject> ExamSubjects { get; set; } = new List<ExamSubject>();
        public ICollection<Mark> Marks { get; set; } = new List<Mark>();
    }
}