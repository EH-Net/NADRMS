using System.ComponentModel.DataAnnotations;

namespace NADRMS.Models
{
    public class User
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Index Number is required.")]
        [Display(Name = "Index Number / Username")]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Role")]
        public string Role { get; set; } = "Teacher"; // SuperAdmin, Teacher, OfficeOperator

        public bool IsActive { get; set; } = true;

        // Audit Trail: কে পরিবর্তন করেছে তা ট্র্যাক করার জন্য
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public string? CreatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? UpdatedBy { get; set; }
    }
}