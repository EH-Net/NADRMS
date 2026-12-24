using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NADRMS.Models
{
    public class Subject
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Subject name is required.")]
        [StringLength(100)]
        public string SubjectName { get; set; } = string.Empty;

        [StringLength(10)]
        [Display(Name = "Subject Code")]
        public string? SubjectCode { get; set; }

        [Display(Name = "Subject Order")]
        public int SubjectOrder { get; set; } = 0;

        [Required]
        public int ClassId { get; set; }
        public Classes? Class { get; set; }

        [StringLength(50)]
        [Display(Name = "Group")]
        public string? Group { get; set; }

        public bool IsOptional { get; set; } = false;

        public bool WrittenOnly { get; set; } = false;
        public int WrittenFullMark { get; set; } = 0;
        public int CQFullMark { get; set; } = 0;
        public int MCQFullMark { get; set; } = 0;
        public bool IsPractical { get; set; } = false;
        public int PracticalFullMark { get; set; } = 0;

        // ===== Two-Paper Grouping =====
        [StringLength(100)]
        [Display(Name = "Paper Group")]
        public string? PaperGroup { get; set; }

        [Display(Name = "Paper No")]
        public int PaperNo { get; set; } = 1;

        public ICollection<Mark> Marks { get; set; } = new List<Mark>();
        public ICollection<ExamSubject> ExamSubjects { get; set; } = new List<ExamSubject>();
    }
}