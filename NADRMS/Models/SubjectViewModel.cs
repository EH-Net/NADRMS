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

        [Display(Name = "Subject Order")]
        public int SubjectOrder { get; set; } = 0;


        [Required(ErrorMessage = "Please select a Class.")]
        [Display(Name = "Class")]
        public int ClassId { get; set; }

        [Display(Name = "Is Optional Subject?")]
        public bool IsOptional { get; set; }

        [Display(Name = "Written Only?")]
        public bool WrittenOnly { get; set; }

        [Display(Name = "Written Full Mark")]
        public int WrittenFullMark { get; set; } = 0;

        [Display(Name = "CQ Full Mark")]
        public int CQFullMark { get; set; } = 0;

        [Display(Name = "MCQ Full Mark")]
        public int MCQFullMark { get; set; } = 0;

        [Display(Name = "Has Practical?")]
        public bool IsPractical { get; set; }

        [Display(Name = "Practical Full Mark")]
        public int PracticalFullMark { get; set; } = 0;
        [Display(Name = "Group")]
        public string? Group { get; set; }
       
        // Dropdown List
        public IEnumerable<SelectListItem>? ClassList { get; set; }
    }
}