using System.Globalization;
using CMS.API.Models;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CMS.API.Documents;

/// <summary>
/// Partner-facing course sheet (課程簡介). Layout only — no I/O; callers pass a fully
/// hydrated <see cref="Course"/> (FK lookups + n-n lists, i.e. GetByIdAsync output).
///
/// Page anatomy (A4 portrait, 2cm margins, Noto Sans TC — embedded resources only):
///
///   ┌──────────────────────────────────────────────┐
///   │ 課程簡介 ・ www.uuu.com.tw     (brand slot*)  │ header p1 (slim variant on p2+)
///   │ ─────────────────────────────────────────── │
///   │ 課程名稱 22pt Bold                            │
///   │ 官方名稱 12pt grey (only when present)        │
///   │ 適合對象 / 課程目標          ("is this for me")│
///   │ 簡介代碼・原廠・課程群組・時數・定價・點數      │ logistics grid
///   │ 課程大綱 / 先備知識 / 教材 / 考證資訊 / 其他資訊│ depth (null → section collapses)
///   │ 相關認證 / 相關職務類別                        │
///   │ 公開課程網址：https://…                       │ closing block
///   │ 產生日期：yyyy/MM/dd        第 X 頁，共 Y 頁   │ footer, every page
///   └──────────────────────────────────────────────┘
///
/// * Brand slot is typographic v1 — swap in logo/colors when brand assets arrive (E7).
/// Curated allowlist (review U1): 主代碼/顯示順序/科目代碼/上架狀態/上架日期/下架日期/
/// 友善網址/備註/允許重聽 are deliberately NOT rendered — this is an external artifact.
/// Filename format lives in the client (course-detail.ts downloadPdf) AND in
/// CoursesController.GetPdf — keep the two in sync.
/// Layout iteration: use the skipped dev-harness fact in CoursePdfDocumentTests to
/// render a sample to disk in ~10s instead of login → click → download.
/// QuestPDF pinned at 2026.7.1 (yearly majors have changed API/licensing before).
/// </summary>
public static class CoursePdfDocument
{
    private const string FontFamily = "Noto Sans TC";
    private const string BrandLine = "課程簡介 ・ www.uuu.com.tw";

    /// <summary>Windows id first (target host), IANA fallback for non-Windows dev boxes.</summary>
    private static readonly TimeZoneInfo TaipeiTimeZone = ResolveTaipeiTimeZone();

    static CoursePdfDocument()
    {
        // Also set in Program.cs; required here so unit tests can render without hosting
        // the app. Environment-font fallback stays ENABLED (review C3): a host-font render
        // of a rare glyph beats a tofu box in a partner document.
        QuestPDF.Settings.License = LicenseType.Community;
        RegisterEmbeddedFont("CMS.API.Documents.Fonts.NotoSansTC-Regular.otf");
        RegisterEmbeddedFont("CMS.API.Documents.Fonts.NotoSansTC-Bold.otf");
    }

    /// <summary>Today's date in Taipei — the host timezone must never shift 產生日期.</summary>
    public static DateOnly TaipeiToday()
        => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTime.UtcNow, TaipeiTimeZone));

    /// <summary>Renders the course sheet; returns the PDF bytes.</summary>
    public static byte[] Render(Course course)
    {
        var generatedOn = TaipeiToday();

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.DefaultTextStyle(style => style.FontFamily(FontFamily).FontSize(10.5f).LineHeight(1.5f));

                page.Header().Column(header =>
                {
                    // Page 1: brand block. Page 2+: slim reminder line instead.
                    header.Item().ShowOnce().Column(brand =>
                    {
                        brand.Item().Text(BrandLine).FontSize(11).Bold();
                        brand.Item().PaddingTop(4).LineHorizontal(0.75f).LineColor(Colors.Grey.Darken2);
                    });
                    header.Item().SkipOnce().Column(slim =>
                    {
                        slim.Item().Text(course.Title).FontSize(9).FontColor(Colors.Grey.Darken1);
                        slim.Item().PaddingTop(2).LineHorizontal(0.5f).LineColor(Colors.Grey.Lighten1);
                    });
                });

                page.Content().PaddingTop(12).Column(content =>
                {
                    content.Spacing(14);

                    // ① Title block.
                    content.Item().Column(title =>
                    {
                        title.Item().Text(course.Title).FontSize(22).Bold();
                        if (!string.IsNullOrWhiteSpace(course.OfficialTitle))
                        {
                            title.Item().Text(course.OfficialTitle).FontSize(12).FontColor(Colors.Grey.Darken1);
                        }
                    });

                    // ② "Is this for me" — the reader's first question.
                    TextSection(content, "適合對象", course.Target);
                    TextSection(content, "課程目標", course.Objective);

                    // ③ Logistics grid (curated: no admin metadata).
                    content.Item().EnsureSpace(60).Column(section =>
                    {
                        SectionHeading(section, "課程資訊");
                        section.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.ConstantColumn(70);
                                columns.RelativeColumn();
                                columns.ConstantColumn(70);
                                columns.RelativeColumn();
                            });

                            var cells = new List<(string Label, string Value)>
                            {
                                ("簡介代碼", course.CourseId),
                                ("時數", $"{course.Hour} 小時"),
                            };
                            if (course.Partner is not null)
                            {
                                cells.Add(("原廠", course.Partner.Name));
                            }
                            cells.Add(("定價", $"NT$ {course.ListPrice.ToString("N0", CultureInfo.InvariantCulture)}"));
                            if (course.CourseGroup is not null)
                            {
                                cells.Add(("課程群組", course.CourseGroup.Description));
                            }
                            if (course.LearningCredit > 0)
                            {
                                cells.Add(("點數", course.LearningCredit.ToString("0.##", CultureInfo.InvariantCulture)));
                            }

                            foreach (var (label, value) in cells)
                            {
                                table.Cell().PaddingBottom(4).Text(label).SemiBold().FontColor(Colors.Grey.Darken2);
                                table.Cell().PaddingBottom(4).PaddingRight(10).Text(value);
                            }
                        });
                    });

                    // ④ Depth — long text flows across pages; null section collapses.
                    TextSection(content, "課程大綱", course.Outline);
                    TextSection(content, "先備知識", course.Prerequisites);
                    TextSection(content, "教材", course.Material);
                    TextSection(content, "考證資訊", course.TowardCertOrExam);
                    TextSection(content, "其他資訊", course.OtherInfo);

                    if (course.Certifications.Count > 0)
                    {
                        TextSection(content, "相關認證",
                            string.Join("、", course.Certifications.Select(c => c.Title)));
                    }

                    if (course.JobCategories.Count > 0)
                    {
                        TextSection(content, "相關職務類別",
                            string.Join("、", course.JobCategories.Select(j => j.Description)));
                    }

                    // ⑤ Closing block — where the reader acts (URL text, no QR in v1).
                    var publicUrl = $"https://www.uuu.com.tw/Course/Show/{course.Pkid}/{course.CourseId}";
                    content.Item().EnsureSpace(40).Column(closing =>
                    {
                        SectionHeading(closing, "公開課程網址");
                        closing.Item().Hyperlink(publicUrl).Text(publicUrl).FontColor(Colors.Blue.Darken2);
                    });
                });

                page.Footer().Row(footer =>
                {
                    footer.RelativeItem()
                        .Text($"產生日期：{generatedOn:yyyy/MM/dd}")
                        .FontSize(8).FontColor(Colors.Grey.Darken1);
                    footer.RelativeItem().AlignRight().Text(text =>
                    {
                        text.DefaultTextStyle(style => style.FontSize(8).FontColor(Colors.Grey.Darken1));
                        text.Span("第 ");
                        text.CurrentPageNumber();
                        text.Span(" 頁，共 ");
                        text.TotalPages();
                        text.Span(" 頁");
                    });
                });
            });
        }).GeneratePdf();
    }

    /// <summary>13pt bold heading over a hairline rule; EnsureSpace keeps it off page bottoms.</summary>
    private static void SectionHeading(ColumnDescriptor column, string heading)
    {
        column.Item().Text(heading).FontSize(13).Bold();
        column.Item().PaddingBottom(6).LineHorizontal(0.5f).LineColor(Colors.Grey.Lighten1);
    }

    /// <summary>A heading + body-text section; collapses entirely when the value is empty.</summary>
    private static void TextSection(ColumnDescriptor content, string heading, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        content.Item().EnsureSpace(60).Column(section =>
        {
            SectionHeading(section, heading);
            section.Item().Text(value);
        });
    }

    private static void RegisterEmbeddedFont(string resourceName)
    {
        using var stream = typeof(CoursePdfDocument).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException(
                $"Embedded font resource '{resourceName}' not found — check <EmbeddedResource> in CMS.API.csproj.");
        FontManager.RegisterFont(stream);
    }

    private static TimeZoneInfo ResolveTaipeiTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Taipei Standard Time");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Asia/Taipei");
        }
    }
}
