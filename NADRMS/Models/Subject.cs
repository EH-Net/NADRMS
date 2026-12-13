using System.ComponentModel.DataAnnotations;

namespace NADRMS.Models
{
    public class Subject
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Subject name is required.")]
        [StringLength(100)]
        public string SubjectName { get; set; } = string.Empty;

        [Display(Name = "Subject Order")]
        public int SubjectOrder { get; set; } = 0;

        [Required]
        public int ClassId { get; set; }
        public Classes? Class { get; set; }

        public bool IsOptional { get; set; } = false;

        // Mark Structure
        public bool WrittenOnly { get; set; } = false;
        public int WrittenFullMark { get; set; } = 0;

        public int CQFullMark { get; set; } = 0;
        public int MCQFullMark { get; set; } = 0;
        
        public bool IsPractical { get; set; } = false;
        public int PracticalFullMark { get; set; } = 0;
        [StringLength(50)]
        [Display(Name = "Group")]
        public string? Group { get; set; } // Science, Arts, Commerce (যদি Common Subject হয়, তবে এটি Null বা General থাকবে)
        public string? CreatedBy { get; set; }
        public DateTime? CreatedAt { get; set; } = DateTime.Now;
        public string? UpdatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }

        // Navigation Properties
        public ICollection<Mark> Marks { get; set; } = new List<Mark>();
        public ICollection<ExamSubject> ExamSubjects { get; set; } = new List<ExamSubject>();
    }
}