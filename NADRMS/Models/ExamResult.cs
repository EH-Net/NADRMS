using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NADRMS.Models
{
    public class ExamResult
    {
        public int Id { get; set; }

        public int StudentId { get; set; }
        public Student? Student { get; set; }

        public int ExamId { get; set; }
        public Exam? Exam { get; set; }

        [Column(TypeName = "decimal(8,2)")]
        public decimal TotalMarks { get; set; }

        [Column(TypeName = "decimal(8,2)")]
        public decimal FullMarks { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal Percentage { get; set; }

        [Column(TypeName = "decimal(3,2)")]
        public decimal GPA { get; set; }

        [StringLength(5)]
        public string FinalGrade { get; set; } = string.Empty;

        public bool IsPassed { get; set; }

        // নতুন প্রপার্টি: কতগুলো বিষয়ে ফেল করেছে
        [NotMapped] // ডেটাবেসে কলাম তৈরি হবে না, শুধু ক্যালকুলেশনের জন্য
        public int FailedSubjectCount { get; set; }


        public int MeritPosition { get; set; } // For section-wise merit
        public bool IsSpecialConsideration { get; set; } = false;
        public string? ModifiedBy { get; set; }
        public DateTime? ModifiedAt { get; set; }

        // Navigation Properties
        public ICollection<ExamResultDetail> ExamResultDetails { get; set; } = new List<ExamResultDetail>();
    }
}