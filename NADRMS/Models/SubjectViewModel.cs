using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace NADRMS.Models
{
    public class SubjectViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Subject Name is required.")]
        [StringLength(100)]
        [Display(Name = "Subject Name")]
        public string SubjectName { get; set; } = string.Empty;

        [StringLength(10)]
        [Display(Name = "Subject Code")]
        public string? SubjectCode { get; set; }

        [Display(Name = "Subject Order")]
        public int SubjectOrder { get; set; } = 0;

        [Required(ErrorMessage = "Please select a Class.")]
        [Display(Name = "Class")]
        public int ClassId { get; set; }

        [Display(Name = "Group")]
        public string? Group { get; set; }

        [Display(Name = "Optional / 4th Subject")]
        public bool IsOptional { get; set; }

        [Display(Name = "Written Only")]
        public bool WrittenOnly { get; set; }
        public int WrittenFullMark { get; set; } = 0;

        [Display(Name = "CQ Full Mark")]
        public int CQFullMark { get; set; } = 0;

        [Display(Name = "MCQ Full Mark")]
        public int MCQFullMark { get; set; } = 0;

        [Display(Name = "Has Practical")]
        public bool IsPractical { get; set; }
        public int PracticalFullMark { get; set; } = 0;

        // ===== Two Paper =====
        [Display(Name = "Is Two Paper? (দুই পত্রের বিষয়?)")]
        public bool IsTwoPaper { get; set; }

        [Display(Name = "Paper (পত্র নির্বাচন করুন)")]
        public int? PaperNo { get; set; } // 1 = First Paper, 2 = Second Paper

        public IEnumerable<SelectListItem>? ClassList { get; set; }
    }
}