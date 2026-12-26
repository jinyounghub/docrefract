using System.Text.Json;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocRefract.Cli;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;
using W = DocumentFormat.OpenXml.Wordprocessing;

namespace DocRefract.Tests;

public sealed class ProjectConfigurationTests : IDisposable
{
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("docrefract-rules-");

    public void Dispose() => directory.Delete(recursive: true);

    [Fact]
    public void Only_Matched_Text_Is_Ignored_And_Command_Line_Policy_Wins()
    {
        const string config = """
            fail-on: [content, layout]
            ignore:
              literals: ['draft ', 'final ']
              patterns:
                - 'Generated at: \d\d:\d\d'
            """;
        var before = Docx("before", "draft Generated at: 08:12 Total: 120");
        var after = Docx("after", "final Generated at: 09:42 Total: 120");
        Assert.Equal(0, Run(config, before, after));
        Assert.Contains("Ignored by comparison rules: 1", Read("index.html"));
        var json = Read("diff.json");
        Assert.Equal(1, JsonDocument.Parse(json).RootElement.GetProperty("ignoredChanges").GetInt32());
        Assert.Equal(0, Run(config, before, after));
        Assert.Equal(json, Read("diff.json"));
        Assert.Equal(1, Run(null, before, after));
        Assert.DoesNotContain("ignoredChanges", Read("diff.json"));
        var changed = Docx("amount", "final Generated at: 09:42 Total: 125");
        Assert.Equal(1, Run(config, before, changed));
        Assert.Equal(0, Run(config, before, changed, "--fail-on", "layout"));
        Assert.Contains("Total: 125", Read("diff.json"));
    }

    [Theory]
    [InlineData(74, "2pt", 0)]
    [InlineData(75, "2pt", 1)]
    [InlineData(72.4, "0.2pt", 1)]
    public void Position_Tolerance_Is_Inclusive(double left, string tolerance, int expected)
    {
        var code = Run($"tolerance: {{position: {tolerance}}}", Pdf("a", 72), Pdf("b", left));
        Assert.Equal(expected, code);
        if (code == 0)
        {
            Assert.Contains("\"ignoredChanges\": 1", Read("diff.json"));
        }
    }

    [Theory]
    [InlineData(1, 130, 0)]
    [InlineData(2, 130, 1)]
    [InlineData(1, 90, 1)]
    public void Region_Requires_Both_Entire_Blocks_On_The_Configured_Page(int page, int width, int expected)
    {
        var config = $"ignore:\n  regions:\n    - {{ page: {page}, x: 70, y: 80, width: {width}, height: 35 }}";
        Assert.Equal(expected, Run(config, Pdf("a", 72), Pdf("b", 144)));
    }

    [Theory]
    [InlineData("unknown: 2")]
    [InlineData("fail-on: [content]\nfail-on: [format]")]
    [InlineData("fail-on: [visual]")]
    [InlineData("ignore: {patterns: ['.*']}")]
    [InlineData("ignore: {patterns: ['[']}")]
    [InlineData("ignore: {literals: &x [abc], patterns: *x}")]
    [InlineData("ignore: {regions: [{x: 1, page: 2}]}")]
    [InlineData("tolerance: {position: -1pt}")]
    [InlineData("tolerance: {position: 2px}")]
    [InlineData("fail-on: []")]
    [InlineData("fail-on: [any]\n---\nfail-on: [content]")]
    public void Invalid_Rules_Fail_Closed(string config)
    {
        var path = FixturePaths.Get("docx_text_before.docx");
        Assert.Equal(2, Run(config, path, path));
    }

    [Fact]
    public void Excessive_Config_Is_Rejected()
    {
        var path = FixturePaths.Get("docx_text_before.docx");
        Assert.Equal(2, Run("fail-on: [layout] #" + new string('a', 65536), path, path));
    }

    private string Read(string file) => File.ReadAllText(Path.Combine(directory.FullName, "out", file));

    private int Run(string? config, string before, string after, params string[] extra)
    {
        var args = new List<string> { before, after, "--out", Path.Combine(directory.FullName, "out") };
        if (config is not null)
        {
            var path = Path.Combine(directory.FullName, "docrefract.yml");
            File.WriteAllText(path, config);
            args.Add("--config");
            args.Add(path);
        }

        args.AddRange(extra);
        using var output = new StringWriter();
        using var error = new StringWriter();
        return CliApplication.Run(args.ToArray(), output, error);
    }

    private string Docx(string name, string text)
    {
        var path = Path.Combine(directory.FullName, name + ".docx");
        using var document = WordprocessingDocument.Create(path, WordprocessingDocumentType.Document);
        document.AddMainDocumentPart().Document = new W.Document(
            new W.Body(new W.Paragraph(new W.Run(new W.Text(text)))));
        return path;
    }

    private string Pdf(string name, double x)
    {
        var path = Path.Combine(directory.FullName, name + ".pdf");
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        builder.AddPage(600, 800).AddText("Total 120", 12, new PdfPoint(x, 700), font);
        File.WriteAllBytes(path, builder.Build());
        return path;
    }
}
