using System.ComponentModel.DataAnnotations;

namespace NADRMS.Models
{
    public class Section
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Section name is required.")]
        [StringLength(10)]
        public string SectionName { get; set; } = string.Empty; // e.g., A, B, C

        public int ClassId { get; set; }
        public Classes? Class { get; set; }

        // Navigation Properties
        public ICollection<Student> Students { get; set; } = new List<Student>();
    }
}