using Microsoft.EntityFrameworkCore;
using NADRMS.Models;

namespace NADRMS.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        // DbSets
        public DbSet<Classes> Classes { get; set; }
        public DbSet<Section> Sections { get; set; }
        public DbSet<Student> Students { get; set; }
        public DbSet<Subject> Subjects { get; set; }
        public DbSet<Exam> Exams { get; set; }
        public DbSet<ExamSubject> ExamSubjects { get; set; }
        public DbSet<Mark> Marks { get; set; }
        public DbSet<GradingScale> GradingScales { get; set; }
        public DbSet<GradeRange> GradeRanges { get; set; }
        public DbSet<ResultPolicy> ResultPolicies { get; set; }
        public DbSet<ExamResult> ExamResults { get; set; }
        public DbSet<ExamResultDetail> ExamResultDetails { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<ActivityLog> ActivityLogs { get; set; }
        public DbSet<SystemSetting> SystemSettings { get; set; }
        public DbSet<ExamRoom> ExamRooms { get; set; }
        public DbSet<SeatPlan> SeatPlans { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // 1. Unique Constraint: ClassId + SectionId + Roll + Session (একই ক্লাস, সেকশন ও সেশনে একই রোল দুইবার হবে না)
            modelBuilder.Entity<Student>()
                .HasIndex(s => new { s.ClassId, s.SectionId, s.Roll, s.Session })
                .IsUnique();

            // 2. Unique Constraint: Prevent duplicate subject assignments in ExamSubject
            modelBuilder.Entity<ExamSubject>()
                .HasIndex(es => new { es.ExamId, es.ClassId, es.SubjectId })
                .IsUnique();

            // 3. Unique Constraint: Prevent duplicate marks for the same student, exam and subject
            modelBuilder.Entity<Mark>()
                .HasIndex(m => new { m.StudentId, m.ExamId, m.SubjectId })
                .IsUnique();

            // 4. Relationship: Class and Section (One-to-Many)
            modelBuilder.Entity<Section>()
                .HasOne(s => s.Class)
                .WithMany(c => c.Sections)
                .HasForeignKey(s => s.ClassId)
                .OnDelete(DeleteBehavior.Restrict); // Class ডিলিট করলে Section ডিলিট হবে না

            // 5. Relationship: Student and Section
            modelBuilder.Entity<Student>()
                .HasOne(s => s.Section)
                .WithMany(sec => sec.Students)
                .HasForeignKey(s => s.SectionId)
                .OnDelete(DeleteBehavior.Restrict);

            // 6. Relationship: Student and Class
            modelBuilder.Entity<Student>()
                .HasOne(s => s.Class)
                .WithMany(c => c.Students)
                .HasForeignKey(s => s.ClassId)
                .OnDelete(DeleteBehavior.Restrict);

            // 7. Relationship: Subject and Class
            modelBuilder.Entity<Subject>()
                .HasOne(s => s.Class)
                .WithMany(c => c.Subjects)
                .HasForeignKey(s => s.ClassId)
                .OnDelete(DeleteBehavior.Cascade);

            // 8. Relationship: ExamSubject
            modelBuilder.Entity<ExamSubject>()
                .HasOne(es => es.Exam)
                .WithMany(e => e.ExamSubjects)
                .HasForeignKey(es => es.ExamId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ExamSubject>()
                .HasOne(es => es.Class)
                .WithMany()
                .HasForeignKey(es => es.ClassId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ExamSubject>()
                .HasOne(es => es.Subject)
                .WithMany(s => s.ExamSubjects)
                .HasForeignKey(es => es.SubjectId)
                .OnDelete(DeleteBehavior.Restrict);

            // 9. Relationship: Marks
            modelBuilder.Entity<Mark>()
                .HasOne(m => m.Student)
                .WithMany(s => s.Marks)
                .HasForeignKey(m => m.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Mark>()
                .HasOne(m => m.Exam)
                .WithMany(e => e.Marks)
                .HasForeignKey(m => m.ExamId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Mark>()
                .HasOne(m => m.Subject)
                .WithMany(s => s.Marks)
                .HasForeignKey(m => m.SubjectId)
                .OnDelete(DeleteBehavior.Restrict);

            // 10. Relationship: Grading Scale and Grade Range
            modelBuilder.Entity<GradeRange>()
                .HasOne(gr => gr.GradingScale)
                .WithMany(gs => gs.GradeRanges)
                .HasForeignKey(gr => gr.GradingScaleId)
                .OnDelete(DeleteBehavior.Cascade);

            // 11. Relationship: ExamResult & ExamResultDetail
            modelBuilder.Entity<ExamResult>()
                .HasOne(er => er.Student)
                .WithMany(s => s.ExamResults)
                .HasForeignKey(er => er.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ExamResult>()
                .HasOne(er => er.Exam)
                .WithMany()
                .HasForeignKey(er => er.ExamId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ExamResultDetail>()
                .HasOne(erd => erd.ExamResult)
                .WithMany(er => er.ExamResultDetails)
                .HasForeignKey(erd => erd.ExamResultId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ExamResultDetail>()
                .HasOne(erd => erd.Subject)
                .WithMany()
                .HasForeignKey(erd => erd.SubjectId)
                .OnDelete(DeleteBehavior.Restrict);

            // SeatPlan Unique + Relationships
            modelBuilder.Entity<SeatPlan>()
                .HasIndex(sp => new { sp.ExamId, sp.StudentId }).IsUnique();

            // Exam → SeatPlan (Cascade বন্ধ করে Restrict করা হলো)
            modelBuilder.Entity<SeatPlan>()
                .HasOne(sp => sp.Exam).WithMany()
                .HasForeignKey(sp => sp.ExamId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SeatPlan>()
                .HasOne(sp => sp.Student).WithMany()
                .HasForeignKey(sp => sp.StudentId).OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<SeatPlan>()
                .HasOne(sp => sp.ExamRoom).WithMany(r => r.SeatPlans)
                .HasForeignKey(sp => sp.ExamRoomId).OnDelete(DeleteBehavior.Cascade);

            // ExamRoom Multiple Class Relations
            modelBuilder.Entity<ExamRoom>()
     .HasOne(r => r.Exam).WithMany()
     .HasForeignKey(r => r.ExamId).OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ExamRoom>()
                .HasOne(r => r.LeftSeatClass).WithMany()
                .HasForeignKey(r => r.LeftSeatClassId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ExamRoom>()
                .HasOne(r => r.CenterSeatClass).WithMany()
                .HasForeignKey(r => r.CenterSeatClassId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ExamRoom>()
                .HasOne(r => r.RightSeatClass).WithMany()
                .HasForeignKey(r => r.RightSeatClassId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SeatPlan>()
                .HasOne(sp => sp.ExamRoom).WithMany(r => r.SeatPlans)
                .HasForeignKey(sp => sp.ExamRoomId).OnDelete(DeleteBehavior.Cascade);
        }
    }
}