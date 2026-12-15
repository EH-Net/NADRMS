using System.ComponentModel.DataAnnotations;

namespace NADRMS.Models
{
    public class Classes
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Class name is required.")]
        [StringLength(50)]
        public string ClassName { get; set; } = string.Empty; // e.g., Class 6, Class 7
        public int ClassOrder { get; set; } = 0;

        // Navigation Properties
        public ICollection<Student> Students { get; set; } = new List<Student>();
        public ICollection<Subject> Subjects { get; set; } = new List<Subject>();
        public ICollection<Section> Sections { get; set; } = new List<Section>();
    }
}