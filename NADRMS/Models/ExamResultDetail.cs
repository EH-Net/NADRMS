using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NADRMS.Models
{
    public class ExamResultDetail
    {
        public int Id { get; set; }

        public int ExamResultId { get; set; }
        public ExamResult? ExamResult { get; set; }

        public int SubjectId { get; set; }
        public Subject? Subject { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal ObtainedMarks { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal FullMarks { get; set; }

        [Column(TypeName = "decimal(3,2)")]
        public decimal GradePoint { get; set; }

        [StringLength(5)]
        public string LetterGrade { get; set; } = string.Empty;

        public bool IsPassed { get; set; }
    }
}