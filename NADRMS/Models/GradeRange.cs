using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NADRMS.Models
{
    public class GradeRange
    {
        public int Id { get; set; }

        public int GradingScaleId { get; set; }
        public GradingScale? GradingScale { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal MinPercentage { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal MaxPercentage { get; set; }

        [Required]
        [StringLength(5)]
        public string LetterGrade { get; set; } = string.Empty; // A+, A, etc.

        [Column(TypeName = "decimal(3,2)")]
        public decimal GradePoint { get; set; }
    }
}