using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Http;

namespace NADRMS.Models
{
    public class StudentViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Student Name is required.")]
        [StringLength(100)]
        [Display(Name = "Student Name")]
        public string Name { get; set; } = string.Empty;

        // ঐচ্ছিক
        [StringLength(100)]
        [Display(Name = "Father's Name")]
        public string? FatherName { get; set; }

        // ঐচ্ছিক
        [StringLength(100)]
        [Display(Name = "Mother's Name")]
        public string? MotherName { get; set; }

        [Display(Name = "Gender")]
        public string? Gender { get; set; }

        [Required(ErrorMessage = "Please select a Class.")]
        [Display(Name = "Class")]
        public int ClassId { get; set; }

        [Required(ErrorMessage = "Please select a Section.")]
        [Display(Name = "Section")]
        public int SectionId { get; set; }

        [Required(ErrorMessage = "Roll is required.")]
        [StringLength(20)]
        [Display(Name = "Roll Number")]
        public string Roll { get; set; } = string.Empty;

        [Required(ErrorMessage = "Session is required.")]
        [StringLength(20)]
        [Display(Name = "Session")]
        public string Session { get; set; } = string.Empty;
        [Display(Name = "Group")]
        public string? Group { get; set; }

        [Display(Name = "Student Photo")]
        public IFormFile? PhotoFile { get; set; }

        public string? ExistingPhotoPath { get; set; }

        // Dropdown Lists
        public IEnumerable<SelectListItem>? ClassList { get; set; }
        public IEnumerable<SelectListItem>? SectionList { get; set; }
    }
}