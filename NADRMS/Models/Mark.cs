using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NADRMS.Models
{
    public class Mark
    {
        public int Id { get; set; }

        public int StudentId { get; set; }
        public Student? Student { get; set; }

        public int ExamId { get; set; }
        public Exam? Exam { get; set; }

        public int SubjectId { get; set; }
        public Subject? Subject { get; set; }

        // Obtained Marks
        [Column(TypeName = "decimal(5,2)")]
        public decimal? WrittenMark { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal? CQMark { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal? MCQMark { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal? PracticalMark { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal TotalMarks { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime? CreatedAt { get; set; } = DateTime.Now;
        public string? UpdatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}