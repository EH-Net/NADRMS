using Microsoft.AspNetCore.Hosting;
using NADRMS.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace NADRMS.Services
{
    public class PdfService : IPdfService
    {
        private readonly IWebHostEnvironment _env;

        public PdfService(IWebHostEnvironment env)
        {
            _env = env;
        }

        public byte[] GenerateBulkTranscriptPdf(List<TranscriptViewModel> transcripts)
        {
            var document = Document.Create(container =>
            {
                foreach (var t in transcripts)
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4);
                        page.Margin(10, Unit.Millimetre);
                        page.PageColor(Colors.White);
                        page.DefaultTextStyle(x => x.FontSize(9).FontFamily("Arial"));

                        // ============================================================
                        // HEADER
                        // ============================================================
                        page.Header().BorderBottom(1.5f).BorderColor(Colors.Black).PaddingBottom(5).Row(row =>
                        {
                            // Left: Student Photo
                            var photoBytes = LoadStudentPhoto(t.StudentPhotoPath);
                            if (photoBytes != null)
                            {
                                row.ConstantItem(62).Height(72).Image(photoBytes).FitArea();
                            }
                            else
                            {
                                row.ConstantItem(62).Height(72)
                                    .Border(1).BorderColor(Colors.Grey.Medium)
                                    .AlignCenter().AlignMiddle()
                                    .Text("Student\nPhoto").FontSize(7).FontColor(Colors.Grey.Medium);
                            }

                            // Center: Logo + Name + Transcript Title
                            row.RelativeItem().AlignCenter().Column(c =>
                            {
                                c.Item().AlignCenter().Height(38).Image("wwwroot/images/logo.png").FitHeight();
                                c.Item().AlignCenter().PaddingTop(2)
                                    .Text(t.MadrasahNameEn.ToUpper()).FontSize(13).Bold();
                                c.Item().AlignCenter().Text(t.MadrasahNameBn).FontSize(9);
                                c.Item().AlignCenter().PaddingTop(2)
                                    .Border(1.5f).BorderColor(Colors.Black)
                                    .PaddingHorizontal(10).PaddingVertical(2)
                                    .Text("ACADEMIC TRANSCRIPT").FontSize(10).Bold();
                                c.Item().AlignCenter().PaddingTop(2).Text(t.ExamName).FontSize(10).SemiBold();
                                c.Item().AlignCenter().Text($"Session: {t.Session}").FontSize(8);
                            });
                            
                        });

                        // ============================================================
                        // CONTENT
                        // ============================================================
                        page.Content().PaddingTop(8).Column(col =>
                        {
                       
                            // ---------- Student Info ----------
                            col.Item().Row(row =>
                            {
                                row.RelativeItem().Column(c =>
                                {
                                    c.Item().Text(text =>
                                    {
                                        text.Span("Name of Student: ").Bold().FontSize(9);
                                        text.Span(t.StudentName).FontSize(9);
                                    });

                                    c.Item().Text(text =>
                                    {
                                        text.Span("Father's Name: ").Bold().FontSize(9);
                                        text.Span(t.FatherName).FontSize(9);
                                    });

                                    c.Item().Text(text =>
                                    {
                                        text.Span("Mother's Name: ").Bold().FontSize(9);
                                        text.Span(t.MotherName).FontSize(9);
                                    });

                                    c.Item().Text(text =>
                                    {
                                        text.Span("Class: ").Bold().FontSize(9);
                                        text.Span(t.ClassName).FontSize(9);
                                    });
                                });

                                row.RelativeItem().Column(c =>
                                {
                                    c.Item().Text(text =>
                                    {
                                        text.Span("Roll No: ").Bold().FontSize(9);
                                        text.Span(t.Roll).FontSize(9);
                                    });

                                    c.Item().Text(text =>
                                    {
                                        text.Span("Section: ").Bold().FontSize(9);
                                        text.Span(t.SectionName).FontSize(9);
                                    });

                                    c.Item().Text(text =>
                                    {
                                        text.Span("Merit Position: ").Bold().FontSize(9);
                                        text.Span(t.MeritPosition > 0 ? t.MeritPosition.ToString() : "N/A").FontSize(9);
                                    });

                                    c.Item().Text(text =>
                                    {
                                        text.Span("Result Status: ").Bold().FontSize(9);
                                        text.Span(t.ResultStatus).Bold().FontSize(9)
                                            .FontColor(t.ResultStatus == "PASSED" ? Colors.Green.Darken2 : Colors.Red.Darken2);
                                        text.Span($" [GPA : {t.GPA:0.00}]").Bold().FontSize(9).FontColor(Colors.Blue.Darken2);
                                    });
                                });
                            });

                            col.Item().PaddingTop(10);

                            // ---------- MARKS TABLE ----------
                            col.Item().Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.ConstantColumn(44);   // Code
                                    columns.RelativeColumn(3);    // Subject Name
                                    columns.ConstantColumn(38);   // Full Marks
                                    columns.ConstantColumn(40);   // Theory
                                    columns.ConstantColumn(34);   // MCQ
                                    columns.ConstantColumn(40);   // Practical
                                    columns.ConstantColumn(38);   // Total
                                    columns.ConstantColumn(34);   // Grade
                                    columns.ConstantColumn(38);   // GP
                                });

                                // Header
                                table.Header(header =>
                                {
                                    header.Cell().Border(1).BorderColor(Colors.Black).Background(Colors.Green.Lighten4).Padding(3).AlignCenter().Text("SUBJECT\nCODE").FontSize(7).Bold();
                                    header.Cell().Border(1).BorderColor(Colors.Black).Background(Colors.Green.Lighten4).Padding(3).AlignCenter().Text("SUBJECT NAME").FontSize(7).Bold();
                                    header.Cell().Border(1).BorderColor(Colors.Black).Background(Colors.Green.Lighten4).Padding(3).AlignCenter().Text("FULL\nMARKS").FontSize(7).Bold();
                                    header.Cell().Border(1).BorderColor(Colors.Black).Background(Colors.Green.Lighten4).Padding(3).AlignCenter().Text("THEORY/CQ").FontSize(7).Bold();
                                    header.Cell().Border(1).BorderColor(Colors.Black).Background(Colors.Green.Lighten4).Padding(3).AlignCenter().Text("MCQ").FontSize(7).Bold();
                                    header.Cell().Border(1).BorderColor(Colors.Black).Background(Colors.Green.Lighten4).Padding(3).AlignCenter().Text("PRACTICAL").FontSize(7).Bold();
                                    header.Cell().Border(1).BorderColor(Colors.Black).Background(Colors.Green.Lighten4).Padding(3).AlignCenter().Text("TOTAL").FontSize(7).Bold();
                                    header.Cell().Border(1).BorderColor(Colors.Black).Background(Colors.Green.Lighten4).Padding(3).AlignCenter().Text("GRADE").FontSize(7).Bold();
                                    header.Cell().Border(1).BorderColor(Colors.Black).Background(Colors.Green.Lighten4).Padding(3).AlignCenter().Text("GRADE\nPOINT").FontSize(7).Bold();
                                });

                                // Rows
                                foreach (var row in t.Rows)
                                {
                                    // Code
                                    table.Cell().Border(1).BorderColor(Colors.Black).Padding(3).AlignCenter().Column(c =>
                                    {
                                        if (row.IsTwoPaper)
                                        {
                                            c.Item().Text(string.IsNullOrWhiteSpace(row.FirstPaperCode) ? "-" : row.FirstPaperCode).FontSize(8);
                                            c.Item().Text(string.IsNullOrWhiteSpace(row.SecondPaperCode) ? "-" : row.SecondPaperCode).FontSize(8);
                                        }
                                        else
                                        {
                                            c.Item().Text(string.IsNullOrWhiteSpace(row.SubjectCode) ? "-" : row.SubjectCode).FontSize(8);
                                        }
                                    });

                                    // Subject Name
                                    table.Cell().Border(1).BorderColor(Colors.Black).Padding(3).Column(c =>
                                    {
                                        if (row.IsTwoPaper)
                                        {
                                            c.Item().Text(row.FirstPaperName).FontSize(8);
                                            c.Item().Text(row.SecondPaperName).FontSize(8);
                                        }
                                        else
                                        {
                                            c.Item().Text(row.SubjectName).FontSize(8).SemiBold();
                                        }
                                        if (row.IsOptional)
                                            c.Item().Text("(4th Subject)").FontSize(7).Bold().FontColor(Colors.Blue.Darken2);
                                    });

                                    // Full Marks
                                    table.Cell().Border(1).BorderColor(Colors.Black).Padding(3).AlignCenter().AlignMiddle()
                                        .Text(row.FullMarks.ToString("0.##")).FontSize(8).Bold();

                                    // Theory
                                    table.Cell().Border(1).BorderColor(Colors.Black).Padding(3).AlignCenter().Column(c =>
                                    {
                                        if (row.IsTwoPaper)
                                        {
                                            c.Item().Text(row.TheoryFirst ?? "-").FontSize(8);
                                            c.Item().Text(row.TheorySecond ?? "-").FontSize(8);
                                        }
                                        else
                                        {
                                            c.Item().Text(row.TheoryFirst ?? "-").FontSize(8);
                                        }
                                    });

                                    // MCQ
                                    table.Cell().Border(1).BorderColor(Colors.Black).Padding(3).AlignCenter().Column(c =>
                                    {
                                        if (row.IsTwoPaper)
                                        {
                                            c.Item().Text(row.MCQFirst ?? "-").FontSize(8);
                                            c.Item().Text(row.MCQSecond ?? "-").FontSize(8);
                                        }
                                        else
                                        {
                                            c.Item().Text(row.MCQFirst ?? "-").FontSize(8);
                                        }
                                    });

                                    // Practical
                                    table.Cell().Border(1).BorderColor(Colors.Black).Padding(3).AlignCenter().Column(c =>
                                    {
                                        if (row.IsTwoPaper)
                                        {
                                            c.Item().Text(row.PracFirst ?? "-").FontSize(8);
                                            c.Item().Text(row.PracSecond ?? "-").FontSize(8);
                                        }
                                        else
                                        {
                                            c.Item().Text(row.PracFirst ?? "-").FontSize(8);
                                        }
                                    });

                                    // Total
                                    table.Cell().Border(1).BorderColor(Colors.Black).Padding(3).AlignCenter().AlignMiddle()
                                        .Text(row.Total.ToString("0.##")).FontSize(8).Bold();

                                    // Grade
                                    table.Cell().Border(1).BorderColor(Colors.Black).Padding(3).AlignCenter().AlignMiddle()
                                        .Text(row.Grade).FontSize(8).Bold()
                                        .FontColor(row.Grade == "F" ? Colors.Red.Darken2 : Colors.Black);

                                    // GP
                                    table.Cell().Border(1).BorderColor(Colors.Black).Padding(3).AlignCenter().AlignMiddle()
                                        .Text(row.GradePoint.ToString("0.00")).FontSize(8).Bold();
                                }

                                // Footer Row (2 + 1 + 3 + 1 + 2 = 9)
                                table.Cell().ColumnSpan(2).Border(1).BorderColor(Colors.Black).Background(Colors.Green.Lighten5).Padding(3).AlignRight().Text("Full Marks").FontSize(8).Bold();
                                table.Cell().Border(1).BorderColor(Colors.Black).Background(Colors.Green.Lighten5).Padding(3).AlignCenter().Text(t.FullMarks.ToString("0")).FontSize(8).Bold();
                                table.Cell().ColumnSpan(3).Border(1).BorderColor(Colors.Black).Background(Colors.Green.Lighten5).Padding(3).AlignRight().Text("Total Obtained").FontSize(8).Bold();
                                table.Cell().Border(1).BorderColor(Colors.Black).Background(Colors.Green.Lighten5).Padding(3).AlignCenter().Text(t.TotalMarks.ToString("0")).FontSize(8).Bold();
                                table.Cell().ColumnSpan(2).Border(1).BorderColor(Colors.Black).Background(Colors.Green.Lighten5).Padding(3).AlignRight().Text($"GPA: {t.GPA:0.00}").FontSize(8).Bold();
                            });
                        });

                        // ============================================================
                        // FOOTER
                        // ============================================================
                        page.Footer().PaddingTop(20).Row(row =>
                        {
                            // Left: Publication Date
                            row.RelativeItem().AlignBottom()
                                .Text($"Date of Publication of Results : {t.PublishDateText}")
                                .FontSize(8);

                            // Right: Name → Signature Line → Designation
                            row.RelativeItem().AlignRight().Column(c =>
                            {
                                // নাম
                                c.Item().AlignCenter().Text(t.ControllerName).FontSize(9).Bold();

                                // স্বাক্ষরের দাগ (নামের নিচে)
                                c.Item().AlignCenter().PaddingTop(2).PaddingBottom(2)
                                    .Width(110).LineHorizontal(1).LineColor(Colors.Black);

                                // পদবী
                                c.Item().AlignCenter().Text("Controller of Examinations").FontSize(8);
                            });
                        });
                    });
                }
            });

            return document.GeneratePdf();
        }

        private byte[]? LoadStudentPhoto(string? photoPath)
        {
            if (string.IsNullOrWhiteSpace(photoPath)) return null;
            string fullPath = Path.Combine(_env.WebRootPath, photoPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (!System.IO.File.Exists(fullPath)) return null;
            return System.IO.File.ReadAllBytes(fullPath);
        }
    }
}