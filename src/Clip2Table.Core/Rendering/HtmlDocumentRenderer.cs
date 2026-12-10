using System.Text;

namespace Clip2Table.Core.Rendering;

/// <summary>Renders tables and the text around them, in order. A lone table renders as <see cref="HtmlTableRenderer"/> does.</summary>
public static class HtmlDocumentRenderer
{
    public static string Render(IReadOnlyList<DocumentBlock> blocks, Layout layout)
    {
        if (blocks is [TableBlock only])
        {
            return HtmlTableRenderer.Render(only.Table, layout);
        }

        var sb = new StringBuilder();
        foreach (var block in blocks)
        {
            switch (block)
            {
                case TableBlock table:
                    sb.Append(HtmlTableRenderer.Render(table.Table, layout));
                    break;
                case TextBlock text:
                    sb.Append("<p style=\"").Append(layout.TextStyle)
                      .Append(text.IsHeading ? ";font-weight:bold" : "").Append("\">")
                      .Append(HtmlTableRenderer.Escape(text.Text)).Append("</p>");
                    break;
            }
        }

        return sb.ToString();
    }
}
