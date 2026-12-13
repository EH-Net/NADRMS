namespace NADRMS.Models
{
    public class DashboardViewModel
    {
        public int TotalStudents { get; set; }
        public int TotalSubjects { get; set; }
        public int TotalExams { get; set; }
        public int TotalUsers { get; set; }
        public int TotalClasses { get; set; }
        public int TotalSections { get; set; }
        public int TotalResults { get; set; }
        public int TotalMarksEntries { get; set; }

        // সাম্প্রতিক কার্যক্রম
        public List<ActivityLog> RecentActivities { get; set; } = new List<ActivityLog>();
    }
}