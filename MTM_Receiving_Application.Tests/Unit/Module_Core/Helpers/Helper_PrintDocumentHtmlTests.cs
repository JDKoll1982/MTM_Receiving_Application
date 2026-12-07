using FluentAssertions;
using MTM_Receiving_Application.Module_Core.Helpers;
using MTM_Receiving_Application.Module_Core.Models.Reporting;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Core.Helpers;

/// <summary>
/// Covers the one HTML page every print surface builds, so a report previewed and the same report
/// printed or saved as a PDF are the same document.
/// </summary>
public sealed class Helper_PrintDocumentHtmlTests
{
    [Fact]
    public void BuildPage_ShouldRenderEverySection_WhenTheDocumentIsComplete()
    {
        var document = new Model_FormattedReportDocument
        {
            DocumentTitle = "Batch Report",
            HtmlFragment = "<h1>Batch</h1><p>MMC000659</p>",
            PageCss = "@page { size: Letter portrait; }",
        };

        var html = Helper_PrintDocumentHtml.BuildPage(document, autoPrint: false);

        html.Should().Contain("<!DOCTYPE html>");
        html.Should().Contain("<title>Batch Report</title>");
        html.Should().Contain(document.PageCss);
        html.Should().Contain(document.HtmlFragment);
        html.Should().Contain("print-color-adjust: exact");
    }

    [Fact]
    public void BuildPage_ShouldEscapeTheTitle_WhenItContainsMarkup()
    {
        var document = new Model_FormattedReportDocument
        {
            DocumentTitle = "<script>alert(1)</script>",
            HtmlFragment = "<p>ok</p>",
        };

        var html = Helper_PrintDocumentHtml.BuildPage(document, autoPrint: false);

        html.Should().NotContain("<title><script>");
        html.Should().Contain("&lt;script&gt;");
    }

    [Fact]
    public void BuildPage_ShouldAddThePrintScript_OnlyWhenThePageShouldPrintOnOpen()
    {
        var document = new Model_FormattedReportDocument
        {
            DocumentTitle = "Batch Report",
            HtmlFragment = "<p>ok</p>",
        };

        var printable = Helper_PrintDocumentHtml.BuildPage(document, autoPrint: true);
        var silent = Helper_PrintDocumentHtml.BuildPage(document, autoPrint: false);

        printable.Should().Contain("window.print();");
        silent.Should().NotContain("window.print();");
        silent.Should().Contain(document.HtmlFragment);
        printable.Should().Contain(document.HtmlFragment);
    }

    [Fact]
    public void BuildPage_ShouldFallBackToTheDefaultPageCss_WhenTheDocumentCarriesNone()
    {
        var document = new Model_FormattedReportDocument
        {
            DocumentTitle = "Batch Report",
            HtmlFragment = "<p>ok</p>",
        };

        var html = Helper_PrintDocumentHtml.BuildPage(document, autoPrint: false);

        html.Should().Contain("@page { size: Letter portrait; margin: 0.3in; }");
    }
}
