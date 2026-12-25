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
        [Display(Name = "Left Benches")]
        public int LeftBenches { get; set; } = 10;

        [Range(0, 100)]
        [Display(Name = "Right Benches")]
        public int RightBenches { get; set; } = 11;

        [Range(1, 5)]
        [Display(Name = "Students Per Bench")]
        public int StudentsPerBench { get; set; } = 2;

        // Assign Seats পেজে সেট হবে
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