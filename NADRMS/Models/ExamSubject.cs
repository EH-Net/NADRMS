using System.ComponentModel.DataAnnotations;

namespace NADRMS.Models
{
    public class ExamSubject
    {
        public int Id { get; set; }

        public int ExamId { get; set; }
        public Exam? Exam { get; set; }

        public int ClassId { get; set; }
        public Classes? Class { get; set; }

        public int SubjectId { get; set; }
        public Subject? Subject { get; set; }
    }
}