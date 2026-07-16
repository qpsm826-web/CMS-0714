using System.Text;
using CMS.API.Documents;
using CMS.API.Models;
using UglyToad.PdfPig;

namespace CMS.API.Tests.Documents;

/// <summary>
/// Renders real PDFs (no mocks — CoursePdfDocument is layout-only and needs no I/O).
/// PDF bytes are nondeterministic across runs: assert the %PDF- magic, sizes, and
/// extracted text — never byte snapshots.
/// </summary>
public class CoursePdfDocumentTests
{
    private static Course FullCourse() => new()
    {
        Pkid = 1,
        Title = "Alpha 課程",
        OfficialTitle = "Official Alpha Course",
        CourseId = "C001",
        ProdCourseId = "ZZEXCLPROD",
        FriendlyUrl = "zz-excluded-url",
        DisplayOrder = 99,
        PartnerPkid = 10,
        CourseGroupPkid = 20,
        PublishStatusPkid = 1,
        ScheduleOn = new DateOnly(2026, 1, 1),
        ScheduleOff = new DateOnly(2036, 1, 1),
        Hour = 8,
        ListPrice = 10000,
        LearningCredit = 1.5m,
        Material = "教材內容",
        Objective = "課程目標內容",
        Target = "適合對象內容",
        Prerequisites = "先備知識內容",
        Outline = "課程大綱內容",
        TowardCertOrExam = "考證資訊內容",
        Note = "ZZEXCLUDEDNOTEZZ",
        OtherInfo = "其他資訊內容",
        CanRepeat = true,
        Partner = new PartnerLookup { Pkid = 10, Name = "Acme" },
        CourseGroup = new CourseGroupLookup { Pkid = 20, Description = "認證班" },
        PublishStatus = new PublishStatusLookup { Pkid = 1, Description = "已發布" },
        Certifications = [new CertificationLookup { Pkid = 1, Title = "MCSA", PartnerPkid = 10 }],
        JobCategories = [new JobCategoryLookup { Pkid = 1, Description = "IT 管理" }],
    };

    [Fact]
    public void Render_FullCourse_ProducesPdf()
    {
        var bytes = CoursePdfDocument.Render(FullCourse());

        Assert.True(bytes.Length > 1024);
        Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(bytes, 0, 5));
    }

    /// <summary>
    /// The 2am-Friday test: ugliest plausible data must render, not throw a
    /// DocumentLayoutException. Glyph checking is forced on so missing-glyph tofu fails
    /// here instead of shipping silently in a partner document (deterministic on this
    /// project's single Windows build/dev host).
    /// </summary>
    [Fact]
    public void Render_HostileCourse_DoesNotThrow()
    {
        var hostile = FullCourse();
        hostile.OfficialTitle = null;
        hostile.CourseGroup = null;
        hostile.CourseGroupPkid = null;
        hostile.Material = null;
        hostile.Objective = null;
        hostile.Target = null;
        hostile.Prerequisites = null;
        hostile.TowardCertOrExam = null;
        hostile.Note = null;
        hostile.OtherInfo = null;
        hostile.Certifications = [];
        hostile.JobCategories = [];
        hostile.LearningCredit = 0;
        hostile.Title = string.Concat(Enumerable.Repeat("超長課程名稱測試堃犇龘", 8));
        // 10k-char outline including an unbreakable 500-char token (no break opportunities).
        hostile.Outline =
            string.Concat(Enumerable.Repeat("課程大綱段落，包含罕見字：堃、犇、龘、彧、翀。", 200))
            + new string('W', 500);

        var wasChecking = QuestPDF.Settings.CheckIfAllTextGlyphsAreAvailable;
        QuestPDF.Settings.CheckIfAllTextGlyphsAreAvailable = true;
        try
        {
            var bytes = CoursePdfDocument.Render(hostile);
            Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(bytes, 0, 5));
        }
        finally
        {
            QuestPDF.Settings.CheckIfAllTextGlyphsAreAvailable = wasChecking;
        }
    }

    /// <summary>
    /// Review decision U1: internal admin fields must not appear in the partner artifact.
    /// Excluded VALUES carry ASCII markers (immune to CJK extraction quirks); excluded
    /// LABELS are asserted absent as well. pkid legitimately appears inside the public URL.
    /// </summary>
    [Fact]
    public void Render_ExcludedAdminFields_AbsentFromPdfText()
    {
        var course = FullCourse();
        course.CourseId = "CTEST"; // letters only — see extraction caveat above
        var bytes = CoursePdfDocument.Render(course);

        using var pdf = PdfDocument.Open(bytes);
        var text = string.Join("\n", pdf.GetPages().Select(p => p.Text));

        // Included content sanity checks (ASCII/letter-based only: PdfPig extracts some
        // digits from QuestPDF subset fonts as spaces and some CJK as Kangxi-radical
        // codepoints — the glyphs render correctly; extraction is the unreliable part).
        Assert.Contains("Alpha", text);
        Assert.Contains("CTEST", text);
        Assert.Contains("Acme", text);
        Assert.Contains("NT$", text);
        Assert.Contains("www.uuu.com.tw/Course/Show/", text);

        // Excluded values (U1 allowlist).
        Assert.DoesNotContain("ZZEXCLPROD", text);       // 科目代碼
        Assert.DoesNotContain("zz-excluded-url", text);  // 友善網址
        Assert.DoesNotContain("ZZEXCLUDEDNOTEZZ", text); // 備註
        // Excluded labels.
        Assert.DoesNotContain("主代碼", text);
        Assert.DoesNotContain("顯示順序", text);
        Assert.DoesNotContain("上架狀態", text);
        Assert.DoesNotContain("上架日期", text);
        Assert.DoesNotContain("下架日期", text);
        Assert.DoesNotContain("允許重聽", text);
    }

    /// <summary>
    /// Dev harness, not a test — remove Skip to render a sample sheet for layout
    /// iteration (~10s loop instead of login → click → download). Writes to %TEMP%.
    /// </summary>
    [Fact(Skip = "Dev harness — remove Skip to render a sample PDF to %TEMP%\\course-sheet-sample.pdf")]
    public void DevHarness_RenderSampleToTemp()
    {
        var path = Path.Combine(Path.GetTempPath(), "course-sheet-sample.pdf");
        File.WriteAllBytes(path, CoursePdfDocument.Render(FullCourse()));
    }
}
