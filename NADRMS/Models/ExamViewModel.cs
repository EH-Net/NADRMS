using System.ComponentModel.DataAnnotations;

namespace NADRMS.Models
{
    public class ExamViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Exam Name is required.")]
        [StringLength(100)]
        [Display(Name = "Exam Name")]
        public string ExamName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Session is required.")]
        [StringLength(20)]
        [Display(Name = "Session")]
        public string Session { get; set; } = string.Empty;

        [Required(ErrorMessage = "Exam Date is required.")]
        [DataType(DataType.Date)]
        [Display(Name = "Exam Date")]
        public DateTime ExamDate { get; set; } = DateTime.Now;
    }
}