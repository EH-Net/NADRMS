using NADRMS.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Microsoft.AspNetCore.Hosting;

namespace NADRMS.Services
{
    public class PdfService : IPdfService
    {
        private readonly IWebHostEnvironment _env;

        public PdfService(IWebHostEnvironment env)
        {
            _env = env;
        }
        private byte[]? LoadStudentPhoto(string? photoPath)
        {
            if (string.IsNullOrWhiteSpace(photoPath)) return null;

            string fullPath = Path.Combine(_env.WebRootPath, photoPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (!System.IO.File.Exists(fullPath)) return null;

            return System.IO.File.ReadAllBytes(fullPath);
        }
        public byte[] GenerateBulkTranscriptPdf(List<TranscriptViewModel> transcripts)
        {
            var document = Document.Create(container =>
            {
                foreach (var transcript in transcripts)
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4);
                        page.Margin(1.5f, Unit.Centimetre);
                        page.PageColor(Colors.White);
                        page.DefaultTextStyle(x => x.FontSize(11).FontFamily("Arial"));

                        // ==========================================
                        // ১. হেডার (লোগো, মাদ্রাসার নাম ও সেশন — সব CENTER)
                        // ==========================================
                        page.Header().Column(col =>
                        {
                            col.Item().Row(row =>
                            {
                                // Left: Student Photo
                                var photoBytes = LoadStudentPhoto(transcript.StudentPhotoPath);
                                if (photoBytes != null)
                                {
                                    row.ConstantItem(70).Height(85).Image(photoBytes).FitArea();
                                }
                                else
                                {
                                    row.ConstantItem(70).Height(85).Border(1).BorderColor(Colors.Grey.Medium)
                                       .AlignCenter().AlignMiddle().Text("Student\nPhoto").FontSize(8).FontColor(Colors.Grey.Medium);
                                }

                                // Middle: Logo + Name + Transcript Title
                                row.RelativeItem().AlignCenter().Column(c =>
                                {
                                    c.Item().AlignCenter().Height(45).Image("wwwroot/images/logo.png").FitHeight();
                                    c.Item().AlignCenter().Text(transcript.MadrasahNameEn.ToUpper()).FontSize(14).Bold().ClampLines(1);
                                    c.Item().AlignCenter().Text(transcript.MadrasahNameBn).FontSize(10);
                                    c.Item().AlignCenter().Text("ACADEMIC TRANSCRIPT").FontSize(11).Bold();
                                    c.Item().AlignCenter().Text($"{transcript.ExamName}").FontSize(10).SemiBold();
                                    c.Item().AlignCenter().Text($"Session: {transcript.Session}").FontSize(9);
                                });

                                // Right: Empty or Grading Scale
                                row.ConstantItem(70);
                            });
                        });

                        // ==========================================
                        // ২. কন্টেন্ট (শিক্ষার্থীর তথ্য ও মার্কস টেবিল)
                        // ==========================================
                        page.Content().PaddingVertical(10).Column(col =>
                        {
                            // শিক্ষার্থীর তথ্য (২ কলামে)
                            col.Item().Row(row =>
                            {
                                row.RelativeItem().Column(c =>
                                {
                                    c.Item().Text($"Name of Student: {transcript.StudentName}").Bold();
                                    c.Item().Text($"Father's Name: {transcript.FatherName}");
                                    c.Item().Text($"Mother's Name: {transcript.MotherName}");
                                    c.Item().Text($"Class: {transcript.ClassName}");
                                });
                                row.RelativeItem().Column(c =>
                                {
                                    c.Item().Text($"Roll No: {transcript.Roll}").Bold();
                                    c.Item().Text($"Section: {transcript.SectionName}");
                                    c.Item().Text($"Merit Position: {(transcript.MeritPosition > 0 ? transcript.MeritPosition.ToString() : "N/A")}");

                                    // Result Status ও GPA
                                    c.Item().Text(text =>
                                    {
                                        text.Span("Result Status: ").Bold();
                                        text.Span(transcript.ResultStatus).Bold().FontColor(transcript.ResultStatus == "PASSED" ? Colors.Green.Darken2 : Colors.Red.Darken2);
                                        text.Span($" [GPA: {transcript.GPA:0.00}]").Bold().FontColor(Colors.Blue.Darken2);
                                    });
                                });
                            });

                            col.Item().PaddingTop(15);
                            // MARK TABLE
                            col.Item().Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn(3);   // Subject
                                    columns.ConstantColumn(45);  // Theory
                                    //columns.ConstantColumn(45);  // Full Marks
                                    columns.ConstantColumn(40);  // MCQ
                                    columns.ConstantColumn(45);  // Prac
                                    columns.ConstantColumn(45);  // Total
                                    columns.ConstantColumn(40);  // Grade
                                    columns.ConstantColumn(40);  // GP
                                });

                                table.Header(header =>
                                {
                                    header.Cell().Border(1).Background(Colors.Green.Lighten4).Padding(4).Text("SUBJECT NAME").Bold();
                                    header.Cell().Border(1).Background(Colors.Green.Lighten4).Padding(4).AlignCenter().Text("THEORY").Bold();
                                    //header.Cell().Border(1).Background(Colors.Green.Lighten4).Padding(4).AlignCenter().Text("FULL MARKS").Bold();
                                    header.Cell().Border(1).Background(Colors.Green.Lighten4).Padding(4).AlignCenter().Text("MCQ").Bold();
                                    header.Cell().Border(1).Background(Colors.Green.Lighten4).Padding(4).AlignCenter().Text("PRAC/CA").Bold();
                                    header.Cell().Border(1).Background(Colors.Green.Lighten4).Padding(4).AlignCenter().Text("TOTAL").Bold();
                                    header.Cell().Border(1).Background(Colors.Green.Lighten4).Padding(4).AlignCenter().Text("GRADE").Bold();
                                    header.Cell().Border(1).Background(Colors.Green.Lighten4).Padding(4).AlignCenter().Text("GP").Bold();
                                });

                                foreach (var row in transcript.Rows)
                                {
                                    table.Cell().Border(1).Padding(4).Column(c =>
                                    {
                                        if (row.IsTwoPaper)
                                        {
                                            c.Item().Text(row.FirstPaperName);
                                            c.Item().Text(row.SecondPaperName);
                                        }
                                        else
                                        {
                                            c.Item().Text(row.SubjectName).SemiBold();
                                        }
                                        if (row.IsOptional)
                                            c.Item().Text("(4th Subject)").Bold().FontColor(Colors.Blue.Darken2);
                                    });

                                    table.Cell().Border(1).Padding(4).AlignCenter().Column(c =>
                                    {
                                        if (row.IsTwoPaper) { c.Item().Text(row.TheoryFirst ?? "-"); c.Item().Text(row.TheorySecond ?? "-"); }
                                        else c.Item().Text(row.TheoryFirst ?? "-");
                                    });

                                    table.Cell().Border(1).Padding(4).AlignCenter().Column(c =>
                                    {
                                        if (row.IsTwoPaper) { c.Item().Text(row.MCQFirst ?? "-"); c.Item().Text(row.MCQSecond ?? "-"); }
                                        else c.Item().Text(row.MCQFirst ?? "-");
                                    });

                                    table.Cell().Border(1).Padding(4).AlignCenter().Column(c =>
                                    {
                                        if (row.IsTwoPaper) { c.Item().Text(row.PracFirst ?? "-"); c.Item().Text(row.PracSecond ?? "-"); }
                                        else c.Item().Text(row.PracFirst ?? "-");
                                    });

                                    table.Cell().Border(1).Padding(4).AlignCenter().AlignMiddle().Text(row.Total.ToString("0.##")).Bold();
                                    table.Cell().Border(1).Padding(4).AlignCenter().AlignMiddle().Text(row.Grade).Bold()
                                        .FontColor(row.Grade == "F" ? Colors.Red.Darken2 : Colors.Black);
                                    table.Cell().Border(1).Padding(4).AlignCenter().AlignMiddle().Text(row.GradePoint.ToString("0.00")).Bold();
                                }
                            });
                        });

                        // ==========================================
                        // ৩. ফুটার (স্বাক্ষর)
                        // ==========================================
                        // ==========================================
                        // ৩. ফুটার (স্বাক্ষর)
                        // ==========================================
                        page.Footer().Column(col =>
                        {
                            col.Item().PaddingTop(30).Row(row =>
                            {
                                // বাম দিক: প্রকাশের তারিখ
                                row.RelativeItem().AlignLeft().Column(c =>
                                {
                                    c.Item().Text($"Date of Publication of Results : {transcript.PublishDateText}").FontSize(10);
                                });

                                // ডান দিক: কন্ট্রোলার অব এক্সামিনেশন
                                row.RelativeItem().AlignRight().Column(c =>
                                {
                                    c.Item().AlignCenter().Text(transcript.ControllerName).Bold().FontSize(11);
                                    c.Item().AlignCenter().Text("__________________________").FontSize(10);
                                    c.Item().AlignCenter().Text("Controller of Examinations").FontSize(10);
                                });
                            });
                        });
                    });
                }
            });

            return document.GeneratePdf();
        }
    }
}