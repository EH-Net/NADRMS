using System.ComponentModel.DataAnnotations;

namespace NADRMS.Models
{
    public class Student
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Student name is required.")]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;        

        [StringLength(100)]
        [Display(Name = "Father's Name")]
        public string? FatherName { get; set; }

        [StringLength(100)]
        [Display(Name = "Mother's Name")]
        public string? MotherName { get; set; }

        [StringLength(10)]
        [Display(Name = "Gender")]
        public string? Gender { get; set; } // "Male" অথবা "Female"

        [Required]
        public int ClassId { get; set; }
        public Classes? Class { get; set; }

        [Required]
        public int SectionId { get; set; }
        public Section? Section { get; set; }

        [Required]
        [StringLength(20)]
        public string Roll { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string Session { get; set; } = string.Empty; // e.g.2026
        [StringLength(50)]
        [Display(Name = "Group")]
        public string? Group { get; set; } // Science, Arts, Commerce, General

        [StringLength(255)]
        [Display(Name = "Photo Path")]
        public string? PhotoPath { get; set; } // যেমন: /images/students/2501.jpg
        public string? CreatedBy { get; set; }
        public DateTime? CreatedAt { get; set; } = DateTime.Now;
        public string? UpdatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }
        // Navigation Properties
        public ICollection<Mark> Marks { get; set; } = new List<Mark>();
        public ICollection<ExamResult> ExamResults { get; set; } = new List<ExamResult>();
    }
}