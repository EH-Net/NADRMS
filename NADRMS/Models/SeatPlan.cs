using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NADRMS.Models
{
    public class SeatPlan
    {
        public int Id { get; set; }

        [Required] public int ExamId { get; set; }
        public Exam? Exam { get; set; }

        [Required] public int StudentId { get; set; }
        public Student? Student { get; set; }

        [Required] public int ExamRoomId { get; set; }
        public ExamRoom? ExamRoom { get; set; }

        public int SeatNo { get; set; }
        public int BenchSide { get; set; }
        public int BenchNumber { get; set; }
        public int PositionInBench { get; set; }

        [NotMapped]
        public string BenchCode
        {
            get
            {
                string side = BenchSide == 1 ? "L" : "R";
                return $"{side}-{BenchNumber}-P{PositionInBench}";
            }
        }
    }
}