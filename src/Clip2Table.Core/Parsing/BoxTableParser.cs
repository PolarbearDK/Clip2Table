namespace Clip2Table.Core.Parsing;

internal static class BoxTableParser
{
    private static readonly char[] Verticals = ['│', '┃', '║'];
    private static readonly char[] Horizontals = ['─', '━', '═'];
    private static readonly char[] BottomCorners = ['└', '╰', '╚', '┗', '╘', '╙', '┕', '┖'];

    /// <summary>Parses text that is exactly one box table.</summary>
    public static ParsedTable? Parse(string text, ParseMode mode) =>
        ParseDocument(text, mode) is [TableBlock only] ? only.Table : null;

    /// <summary>
    /// Splits text into box tables and the lines of text around them, in order.
    /// Returns <c>null</c> when no table is found.
    /// </summary>
    public static IReadOnlyList<DocumentBlock>? ParseDocument(string text, ParseMode mode)
    {
        var lines = TextLines.Split(text).Select(line => line.Trim()).ToList();
        var blocks = new List<DocumentBlock>();
        var i = 0;
        while (i < lines.Count)
        {
            if (IsBorder(lines[i]) && !IsBottom(lines[i]) && FindTableEnd(lines, i) is { } end)
            {
                // A table that fails to parse stays text as a whole: retrying from a border inside it would
                // promote a data row to header, and rescanning it per border is quadratic.
                var tableLines = lines[i..(end + 1)];
                if (ParseTable(tableLines, mode) is { } table)
                {
                    blocks.Add(new TableBlock(table));
                }
                else
                {
                    tableLines.ForEach(line => AddText(blocks, line));
                }

                i = end + 1;
                continue;
            }

            AddText(blocks, lines[i]);
            i++;
        }

        return blocks.Any(block => block is TableBlock) ? blocks : null;
    }

    /// <summary>
    /// The index of the border that closes the table starting at <paramref name="start"/>: the first bottom
    /// border, or else the last border before a line that is neither border nor row.
    /// </summary>
    private static int? FindTableEnd(List<string> lines, int start)
    {
        int? last = null;
        for (var j = start + 1; j < lines.Count && (IsBorder(lines[j]) || IsContent(lines[j])); j++)
        {
            if (IsBorder(lines[j]))
            {
                last = j;
                if (IsBottom(lines[j]))
                {
                    break;
                }
            }
        }

        return last;
    }

    private static void AddText(List<DocumentBlock> blocks, string line)
    {
        // Blank lines and lines drawn only with box characters (rules, stray borders) carry no text.
        if (line.All(c => char.IsWhiteSpace(c) || IsBoxDrawing(c)))
        {
            return;
        }

        var stripped = line.Trim(Horizontals).Trim();
        blocks.Add(new TextBlock(stripped, IsHeading: stripped != line));
    }

    /// <summary>Parses table lines whose first and last line are borders.</summary>
    private static ParsedTable? ParseTable(List<string> lines, ParseMode mode)
    {
        var blocks = new List<List<List<string>>>();
        var current = new List<List<string>>();
        foreach (var line in lines)
        {
            if (IsBorder(line))
            {
                if (current.Count > 0)
                {
                    blocks.Add(current);
                    current = [];
                }
            }
            else
            {
                var cells = line[1..^1].Split(Verticals).ToList();
                if (current.Count > 0 && current[0].Count != cells.Count)
                {
                    return null;
                }

                current.Add(cells);
            }
        }

        var rows = new List<IReadOnlyList<string>>();
        if (blocks.Count == 1)
        {
            rows.AddRange(blocks[0]);
        }
        else if (blocks.Count == 2)
        {
            rows.Add(Join(blocks[0]));
            rows.AddRange(blocks[1]);
        }
        else
        {
            rows.AddRange(blocks.Select(Join));
        }

        var stripped = rows
            .Select(row => (IReadOnlyList<string>)row.Select(cell => InlineMarkdown.Strip(cell.Trim())).ToList())
            .ToList();

        return RowShaper.Shape(stripped, mode);
    }

    private static bool IsBorder(string line) =>
        line.IndexOfAny(Horizontals) >= 0
        && line.All(c => char.IsWhiteSpace(c) || IsBoxDrawing(c));

    private static bool IsBoxDrawing(char c) => c is >= '─' and <= '╿';

    private static bool IsBottom(string line) => BottomCorners.Contains(line[0]);

    private static bool IsContent(string line) =>
        line.Length >= 2 && Verticals.Contains(line[0]) && Verticals.Contains(line[^1]);

    private static List<string> Join(List<List<string>> block)
    {
        var joined = new List<string>();
        for (var column = 0; column < block[0].Count; column++)
        {
            joined.Add(string.Join(' ', block
                .Select(cells => cells[column].Trim())
                .Where(part => part.Length > 0)));
        }

        return joined;
    }
}
