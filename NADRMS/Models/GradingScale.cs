using System.ComponentModel.DataAnnotations;

namespace NADRMS.Models
{
    public class GradingScale
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string ScaleName { get; set; } = "Default Scale"; // e.g., Dakhil Grading

        public ICollection<GradeRange> GradeRanges { get; set; } = new List<GradeRange>();
    }
}