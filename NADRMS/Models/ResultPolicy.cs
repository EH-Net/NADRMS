using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NADRMS.Models
{
    public class ResultPolicy
    {
        public int Id { get; set; }

        [Required]
        public string PolicyName { get; set; } = "Default Policy";

        [Column(TypeName = "decimal(5,2)")]
        public decimal PassMark { get; set; } = 33.00m; // Minimum pass mark

        public bool FailIfAnySubjectFails { get; set; } = true;

        public int DecimalPlacesForGPA { get; set; } = 2;
    }
}