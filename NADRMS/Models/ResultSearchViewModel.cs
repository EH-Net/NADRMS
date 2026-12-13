using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace NADRMS.Models
{
    public class ResultSearchViewModel
    {
        [Required(ErrorMessage = "Class is required.")]
        [Display(Name = "Class")]
        public int ClassId { get; set; }

        [Required(ErrorMessage = "Section is required.")]
        [Display(Name = "Section")]
        public int SectionId { get; set; }

        [Required(ErrorMessage = "Roll is required.")]
        [Display(Name = "Roll")]
        public string Roll { get; set; } = string.Empty;

        [Required(ErrorMessage = "Session is required.")]
        [Display(Name = "Session")]
        public string Session { get; set; } = string.Empty;

        [Required(ErrorMessage = "Exam is required.")]
        [Display(Name = "Exam")]
        public int ExamId { get; set; }

        // Dropdowns
        public IEnumerable<SelectListItem>? ClassList { get; set; }
        public IEnumerable<SelectListItem>? SectionList { get; set; }
        public IEnumerable<SelectListItem>? ExamList { get; set; }
        public IEnumerable<SelectListItem>? SessionList { get; set; }
    }
}