using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace NADRMS.Models
{
    // ১. সার্চ ফিল্টার
    public class MarkSearchViewModel
    {
        [Display(Name = "Exam")]
        public int? ExamId { get; set; }

        [Display(Name = "Class")]
        public int? ClassId { get; set; }

        [Display(Name = "Section")]
        public int? SectionId { get; set; }

        [Display(Name = "Subject")]
        public int? SubjectId { get; set; }

        // Dropdowns
        public IEnumerable<SelectListItem>? ExamList { get; set; }
        public IEnumerable<SelectListItem>? ClassList { get; set; }
        public IEnumerable<SelectListItem>? SectionList { get; set; }
        public IEnumerable<SelectListItem>? SubjectList { get; set; }
    }

    // ২. শিক্ষার্থীর নম্বর এন্ট্রি
    public class StudentMarkEntryViewModel
    {
        public int StudentId { get; set; }
        public string Roll { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;

        public int? MarkId { get; set; } // Nullable if new entry

        [Column(TypeName = "decimal(5,2)")]
        public decimal? WrittenMark { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal? CQMark { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal? MCQMark { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal? PracticalMark { get; set; }

        public decimal TotalMarks { get; set; }
    }

    // ৩. সম্পূর্ণ পেজের ডেটা
    public class MarkEntryPageViewModel
    {
        public MarkSearchViewModel Search { get; set; } = new MarkSearchViewModel();
        public Subject? SelectedSubject { get; set; }
        public List<StudentMarkEntryViewModel> Students { get; set; } = new List<StudentMarkEntryViewModel>();

        // Save করার জন্য কনটেক্সট
        public int ExamId { get; set; }
        public int ClassId { get; set; }
        public int SectionId { get; set; }
        public int SubjectId { get; set; }
    }
}