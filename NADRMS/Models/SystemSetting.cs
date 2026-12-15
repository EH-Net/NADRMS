using System.ComponentModel.DataAnnotations;

namespace NADRMS.Models
{
    public class SystemSetting
    {
        public int Id { get; set; }

        [Required]
        [StringLength(150)]
        [Display(Name = "Madrasah Name (English)")]
        public string MadrasahNameEn { get; set; } = "Norsingpur Adarsha Dakhil Madrasa";

        [Required]
        [StringLength(150)]
        [Display(Name = "মাদ্রাসার নাম (বাংলা)")]
        public string MadrasahNameBn { get; set; } = "নরসিংহপুর আদর্শ দাখিল মাদ্রাসা";

        [StringLength(100)]
        [Display(Name = "Board / Authority")]
        public string? BoardName { get; set; } = "Ministry of Education, Bangladesh";

        [Required]
        [StringLength(20)]
        [Display(Name = "Current Default Session")]
        public string CurrentSession { get; set; } = "2026";

        [StringLength(150)]
        [Display(Name = "Result Publish Date Text")]
        public string? PublishDateText { get; set; } = "23 December 2026";

        [StringLength(100)]
        [Display(Name = "Controller Name")]
        public string? ControllerName { get; set; } = "MD. MORTUJ ALI";

        [StringLength(100)]
        [Display(Name = "Superintendent Name")]
        public string? SuperintendentName { get; set; } = "MD. SADIKUR RAHMAN";

        public DateTime? UpdatedAt { get; set; }
        public string? UpdatedBy { get; set; }
    }
}