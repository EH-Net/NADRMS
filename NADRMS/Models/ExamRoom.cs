using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NADRMS.Models
{
    public class ExamRoom
    {
        public int Id { get; set; }

        [Required]
        public int ExamId { get; set; }
        public Exam? Exam { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "Room Number")]
        public string RoomName { get; set; } = string.Empty;

        [Required]
        [StringLength(10)]
        [Display(Name = "Room Type")]
        public string RoomType { get; set; } = "Boys"; // Boys / Girls / Mixed

        [Required]
        [StringLength(20)]
        [Display(Name = "Shift")]
        public string Shift { get; set; } = "Morning"; // Morning / Afternoon

        [Range(0, 100)]
        public int LeftBenches { get; set; } = 5;

        [Range(0, 100)]
        public int RightBenches { get; set; } = 6;

        [Range(1, 5)]
        public int StudentsPerBench { get; set; } = 2;

        // প্রতিটি বেঞ্চের আলাদা ধারণক্ষমতা: যেমন "L:3,2;R:3,2"
        [StringLength(500)]
        public string? BenchConfig { get; set; }

        // সিলেক্ট করা ক্লাসের আইডি: যেমন "1,2,3"
        [StringLength(200)]
        public string? SelectedClassIds { get; set; }

        // বাম পাশে ছেলে ও ডান পাশে মেয়ে বসবে কিনা (Mixed রুমের জন্য)
        [Display(Name = "Boys Left / Girls Right")]
        public bool SplitGenderBySide { get; set; } = false;

        // পজিশন অনুযায়ী ক্লাস ম্যাপিং: যেমন "1:2,2:3,3:4,4:5" (Position:ClassId)
        [StringLength(200)]
        public string? PositionClassMapping { get; set; }


        // পুরোনো কোডের সাথে সামঞ্জস্যের জন্য
        public int? LeftSeatClassId { get; set; }
        public Classes? LeftSeatClass { get; set; }
        public int? CenterSeatClassId { get; set; }
        public Classes? CenterSeatClass { get; set; }
        public int? RightSeatClassId { get; set; }
        public Classes? RightSeatClass { get; set; }

        [StringLength(200)]
        public string? Remarks { get; set; }

        public ICollection<SeatPlan> SeatPlans { get; set; } = new List<SeatPlan>();

        [NotMapped] public int TotalBenches => LeftBenches + RightBenches;
        [NotMapped] public int TotalCapacity => TotalBenches * StudentsPerBench;
        [NotMapped] public int AssignedSeats => SeatPlans?.Count ?? 0;
        [NotMapped] public bool IsMixed => RoomType == "Mixed";
        [NotMapped]
        public bool HasClassMapping => LeftSeatClassId.HasValue && RightSeatClassId.HasValue &&
                                        (StudentsPerBench < 3 || CenterSeatClassId.HasValue);
    }
}