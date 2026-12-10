namespace Clip2Table.Core.Parsing;

public static class TableDetector
{
    public static ParsedTable? Detect(string? text, ParseMode mode)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        return BoxTableParser.Parse(text, mode)
            ?? MarkdownTableParser.Parse(text, mode)
            ?? DelimitedParser.Parse(text, mode);
    }

    /// <summary>
    /// Like <see cref="Detect"/>, but box tables may be surrounded by text, which is kept as text blocks.
    /// Markdown and delimited tables must still be the whole text.
    /// </summary>
    public static IReadOnlyList<DocumentBlock>? DetectDocument(string? text, ParseMode mode)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        if (BoxTableParser.ParseDocument(text, mode) is { } blocks)
        {
            return blocks;
        }

        return (MarkdownTableParser.Parse(text, mode) ?? DelimitedParser.Parse(text, mode)) is { } table
            ? [new TableBlock(table)]
            : null;
    }
}
