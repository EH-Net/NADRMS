namespace NADRMS.Models
{
    public class SettingsViewModel
    {
        public SystemSetting General { get; set; } = new SystemSetting();
        public ResultPolicy Policy { get; set; } = new ResultPolicy();
        public GradingScale Scale { get; set; } = new GradingScale();
        public List<GradeRange> GradeRanges { get; set; } = new List<GradeRange>();

        public int TotalClasses { get; set; }
        public int TotalSections { get; set; }
        public int TotalSubjects { get; set; }
    }
}