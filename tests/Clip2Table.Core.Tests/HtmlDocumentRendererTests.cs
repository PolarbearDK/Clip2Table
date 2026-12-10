using Clip2Table.Core.Rendering;
using Clip2Table.Core.Styling;

namespace Clip2Table.Core.Tests;

public class HtmlDocumentRendererTests
{
    private static readonly Layout E2 = BuiltInLayout.Create().ToLayout();

    private static readonly ParsedTable Table = new(["a", "b"], [["1", "2"]], [null, null]);

    [Fact]
    public void Single_table_matches_table_renderer()
    {
        Assert.Equal(HtmlTableRenderer.Render(Table, E2), HtmlDocumentRenderer.Render([new TableBlock(Table)], E2));
    }

    [Fact]
    public void Text_becomes_styled_paragraph()
    {
        var html = HtmlDocumentRenderer.Render([new TextBlock("Sales targets", false)], E2);

        Assert.Contains($"<p style=\"{E2.TextStyle}\">Sales targets</p>", html);
    }

    [Fact]
    public void Text_style_uses_layout_font_and_colour()
    {
        Assert.Contains("font-family:", E2.TextStyle);
        Assert.Contains("font-size:", E2.TextStyle);
        Assert.Contains("color:", E2.TextStyle);
    }

    [Fact]
    public void Heading_is_bold()
    {
        var html = HtmlDocumentRenderer.Render([new TextBlock("Milestone", true)], E2);

        Assert.Contains($"<p style=\"{E2.TextStyle};font-weight:bold\">Milestone</p>", html);
    }

    [Fact]
    public void Text_is_escaped()
    {
        var html = HtmlDocumentRenderer.Render([new TextBlock("a < b & \"c\"", false)], E2);

        Assert.Contains("a &lt; b &amp; &quot;c&quot;", html);
    }

    [Fact]
    public void Blocks_keep_order()
    {
        var html = HtmlDocumentRenderer.Render(
            [new TextBlock("before", false), new TableBlock(Table), new TextBlock("after", false)], E2);

        Assert.True(html.IndexOf("before", StringComparison.Ordinal) < html.IndexOf("<table", StringComparison.Ordinal));
        Assert.True(html.IndexOf("<table", StringComparison.Ordinal) < html.IndexOf("after", StringComparison.Ordinal));
    }
}
