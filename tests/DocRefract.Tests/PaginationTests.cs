using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocRefract.Core;
using DocRefract.Core.Model;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;
using W = DocumentFormat.OpenXml.Wordprocessing;

namespace DocRefract.Tests;

public sealed class PaginationTests : IDisposable
{
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("docrefract-layout-");

    public void Dispose() => directory.Delete(recursive: true);

    [Theory]
    [InlineData(144, "Total 120", 0, 0, 0, 1)]
    [InlineData(144, "Total 120", 255, 0, 1, 1)]
    [InlineData(144, "Total 125", 0, 1, 0, 1)]
    [InlineData(72, "Total 1200", 0, 1, 0, 0)]
    [InlineData(72, "Total 120", 0, 0, 0, 0)]
    public void Pdf_Movement_Is_Independent_Of_Text_And_Color(
        int x, string text, int red, int content, int format, int layout)
    {
        var result = Compare(
            Pdf("before", 72, "Total 120", 0),
            Pdf("after", x, text, (byte)red));
        Assert.Equal(content, result.Report.Summary.Content);
        Assert.Equal(format, result.Report.Summary.Format);
        Assert.Equal(layout, result.Report.Summary.Layout);
        Assert.Equal(layout == 1, result.PolicyFailed);
        Assert.All(result.Report.Changes, change =>
        {
            Assert.Equal("page[0001]/block[0001]", change.AfterAnchor);
            Assert.Equal(ChangeOperation.Replace, change.Operation);
        });
    }

    [Theory]
    [InlineData("keepNext")]
    [InlineData("keepLines")]
    [InlineData("pageBreakBefore")]
    public void Pagination_Respects_False_Defaults_And_Overrides(string property)
    {
        W.OnOffType Flag(bool enabled)
        {
            W.OnOffType flag = property switch
            {
                "keepNext" => new W.KeepNext(),
                "keepLines" => new W.KeepLines(),
                _ => new W.PageBreakBefore(),
            };
            flag.Val = enabled;
            return flag;
        }

        string FileFor(string name, bool? enabled, bool inherited = false) =>
            Docx(name, new W.Paragraph(
                enabled is null ? new W.ParagraphProperties() : new W.ParagraphProperties(Flag(enabled.Value)),
                new W.Run(new W.Text("Total"))), inherited ? Flag(true) : null);

        var off = FileFor("off", false);
        Assert.True(Compare(off, FileFor("on", true)).PolicyFailed);
        Assert.Empty(Compare(off, FileFor("absent", null)).Report.Changes);
        Assert.True(Compare(FileFor("inherited", null, true), FileFor("override", false, true)).PolicyFailed);
        Assert.False(Compare(FileFor("inherited", null, true), FileFor("same", true, true)).PolicyFailed);
    }

    [Fact]
    public void Break_Position_Changes_Are_Layout_Only()
    {
        static W.Break Page() => new() { Type = W.BreakValues.Page };
        var before = Docx("before", new W.Paragraph(new W.Run(new W.Text("Item"), Page(), new W.Text("Total"))));
        var after = Docx("after", new W.Paragraph(new W.Run(new W.Text("ItemTotal"), Page())));
        Assert.Equal(ChangeCategory.Layout, Assert.Single(Compare(before, after).Report.Changes).Category);
    }

    private static ComparisonResult Compare(string a, string b) =>
        new ComparisonService().Compare(a, b, new ComparisonOptions { FailOn = new HashSet<ChangeCategory> { ChangeCategory.Layout } });

    private string Pdf(string name, int x, string text, byte red)
    {
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        var page = builder.AddPage(600, 800);
        page.SetTextAndFillColor(red, 0, 0);
        page.AddText(text, 12, new PdfPoint(x, 700), font);
        var path = Path.Combine(directory.FullName, name + ".pdf");
        File.WriteAllBytes(path, builder.Build());
        return path;
    }

    private string Docx(string name, W.Paragraph paragraph, W.OnOffType? inherited = null)
    {
        var path = Path.Combine(directory.FullName, name + ".docx");
        using var document = WordprocessingDocument.Create(path, WordprocessingDocumentType.Document);
        var main = document.AddMainDocumentPart();
        main.Document = new W.Document(new W.Body(paragraph));
        if (inherited is not null)
        {
            main.AddNewPart<StyleDefinitionsPart>().Styles = new W.Styles(
                new W.Style(new W.StyleParagraphProperties(inherited)) { StyleId = "Base", Type = W.StyleValues.Paragraph },
                new W.Style(new W.BasedOn { Val = "Base" }) { StyleId = "Normal", Type = W.StyleValues.Paragraph, Default = true });
        }

        return path;
    }
}
