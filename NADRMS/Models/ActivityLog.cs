using System.ComponentModel.DataAnnotations;

namespace NADRMS.Models
{
    public class ActivityLog
    {
        public int Id { get; set; }

        [Required]
        public string UserName { get; set; } = string.Empty;

        [Required]
        public string Action { get; set; } = string.Empty; // e.g., "Create", "Update", "Delete"

        public string Details { get; set; } = string.Empty; // e.g., "Created student Rahim (Roll: 5)"

        public DateTime Timestamp { get; set; } = DateTime.Now;
    }
}