using NADRMS.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace NADRMS.Services
{
    public class PdfService : IPdfService
    {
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
                            // লোগো সেন্টারে
                            col.Item().AlignCenter().Height(70).Image("wwwroot/images/logo.png").FitHeight();

                            // মাদ্রাসার নাম (বড়, বোল্ড, সেন্টার)
                            col.Item().PaddingTop(5).AlignCenter()
                                .Text(transcript.MadrasahNameEn.ToUpper())
                                .FontSize(16).Bold().ClampLines(1);

                            // Academic Transcript - Exam Name
                            col.Item().AlignCenter()
                                .Text($"Academic Transcript - {transcript.ExamName}")
                                .FontSize(12).SemiBold();

                            // Session
                            col.Item().AlignCenter()
                                .Text($"Session: {transcript.Session}")
                                .FontSize(10);

                            // নিচের দাগ
                            col.Item().PaddingTop(10).LineHorizontal(1).LineColor(Colors.Black);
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

                            // মার্কস টেবিল
                            col.Item().Table(table =>
                            {
                                // কলাম ডিফাইন
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.ConstantColumn(30);  // SL
                                    columns.RelativeColumn(3);   // Subject Name
                                    columns.ConstantColumn(60);  // Full Marks
                                    columns.ConstantColumn(60);  // Obtained
                                    columns.ConstantColumn(50);  // Grade
                                    columns.ConstantColumn(50);  // GP
                                });

                                // টেবিল হেডার (সবুজ ব্যাকগ্রাউন্ড)
                                table.Header(header =>
                                {
                                    header.Cell().Background(Colors.Green.Lighten4).Border(1).BorderColor(Colors.Black).Padding(5).AlignCenter().Text("SL").Bold();
                                    header.Cell().Background(Colors.Green.Lighten4).Border(1).BorderColor(Colors.Black).Padding(5).Text("Subject Name").Bold();
                                    header.Cell().Background(Colors.Green.Lighten4).Border(1).BorderColor(Colors.Black).Padding(5).AlignCenter().Text("Full Marks").Bold();
                                    header.Cell().Background(Colors.Green.Lighten4).Border(1).BorderColor(Colors.Black).Padding(5).AlignCenter().Text("Obtained").Bold();
                                    header.Cell().Background(Colors.Green.Lighten4).Border(1).BorderColor(Colors.Black).Padding(5).AlignCenter().Text("Grade").Bold();
                                    header.Cell().Background(Colors.Green.Lighten4).Border(1).BorderColor(Colors.Black).Padding(5).AlignCenter().Text("GP").Bold();
                                });

                                // টেবিল ডেটা
                                int sl = 1;
                                decimal totalFullMarks = 0;
                                decimal totalObtainedMarks = 0;

                                foreach (var sub in transcript.Subjects)
                                {
                                    table.Cell().Border(1).BorderColor(Colors.Black).Padding(5).AlignCenter().Text(sl.ToString());
                                    table.Cell().Border(1).BorderColor(Colors.Black).Padding(5).Text(sub.SubjectName);
                                    table.Cell().Border(1).BorderColor(Colors.Black).Padding(5).AlignCenter().Text(sub.FullMarks.ToString("0"));
                                    table.Cell().Border(1).BorderColor(Colors.Black).Padding(5).AlignCenter().Text(sub.ObtainedMarks.ToString("0")).SemiBold();

                                    // গ্রেড F হলে লাল রঙ
                                    table.Cell().Border(1).BorderColor(Colors.Black).Padding(5).AlignCenter().Text(sub.LetterGrade).Bold().FontColor(sub.LetterGrade == "F" ? Colors.Red.Darken2 : Colors.Black);
                                    table.Cell().Border(1).BorderColor(Colors.Black).Padding(5).AlignCenter().Text(sub.GradePoint.ToString("0.00"));

                                    sl++;
                                    totalFullMarks += sub.FullMarks;
                                    totalObtainedMarks += sub.ObtainedMarks;
                                }

                                // টোটাল রো (Footer of the table)
                                table.Cell().ColumnSpan(2).Border(1).BorderColor(Colors.Black).Padding(5).AlignRight().Text("Total:").Bold();
                                table.Cell().Border(1).BorderColor(Colors.Black).Padding(5).AlignCenter().Text(totalFullMarks.ToString("0")).Bold();
                                table.Cell().Border(1).BorderColor(Colors.Black).Padding(5).AlignCenter().Text(totalObtainedMarks.ToString("0")).Bold();
                                table.Cell().Border(1).BorderColor(Colors.Black).Padding(5).AlignCenter().Text("-").Bold();
                                table.Cell().Border(1).BorderColor(Colors.Black).Padding(5).AlignCenter().Text("-").Bold();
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