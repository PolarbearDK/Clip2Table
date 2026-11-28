using System.Text;

namespace Clip2Table.Core.Parsing;

/// <param name="Separator">The character between cells.</param>
/// <param name="Quoted">
/// Whether RFC 4180 quoting applies (<c>"a, b"</c>, <c>""</c> as an escaped quote). Off for tabs: SSMS and similar
/// tools never quote, so a cell that merely starts with <c>"</c> must not be read as an opening quote.
/// </param>
/// <param name="StrictMinColumns">
/// Fewest columns auto mode accepts. Tabs hardly occur in prose; commas and semicolons do, so those need more evidence.
/// </param>
internal sealed record Delimiter(char Separator, bool Quoted, int StrictMinColumns)
{
    public static readonly Delimiter Tab = new('\t', Quoted: false, StrictMinColumns: 2);
    public static readonly Delimiter Comma = new(',', Quoted: true, StrictMinColumns: 3);

    /// <summary>Excel's list separator in locales that write decimals with a comma (Danish, German, ...).</summary>
    public static readonly Delimiter Semicolon = new(';', Quoted: true, StrictMinColumns: 3);

    /// <summary>Tried in this order; the first that yields a table wins.</summary>
    public static readonly IReadOnlyList<Delimiter> ByPriority = [Tab, Comma, Semicolon];
}

/// <summary>
/// Separator-delimited text, one record per line. Quoted fields spanning lines are not supported.
/// </summary>
internal static class DelimitedParser
{
    public static ParsedTable? Parse(string text, ParseMode mode) =>
        Delimiter.ByPriority
            .Select(delimiter => Parse(text, mode, delimiter))
            .FirstOrDefault(table => table is not null);

    public static ParsedTable? Parse(string text, ParseMode mode, Delimiter delimiter)
    {
        var rows = new List<IReadOnlyList<string>>();
        foreach (var line in TextLines.Split(text))
        {
            var fields = delimiter.Quoted ? SplitQuoted(line, delimiter.Separator) : line.Split(delimiter.Separator);
            if (fields is null)
            {
                return null;
            }

            rows.Add(fields);
        }

        if (rows.Count == 0)
        {
            return null;
        }

        if (mode == ParseMode.Strict && rows[0].Count < delimiter.StrictMinColumns)
        {
            return null;
        }

        if (mode == ParseMode.Lenient
            && (rows.Any(row => row.Count < 2) || rows[0].Any(cell => cell.Trim().Length == 0)))
        {
            return null;
        }

        return RowShaper.Shape(rows, mode);
    }

    /// <summary>Returns <c>null</c> when the line's quoting is malformed.</summary>
    private static string[]? SplitQuoted(string line, char separator)
    {
        var fields = new List<string>();
        var field = new StringBuilder();
        var i = 0;

        while (true)
        {
            // Allow whitespace before an opening quote: `a, "b, c"`.
            var start = i;
            while (i < line.Length && line[i] == ' ')
            {
                i++;
            }

            if (i < line.Length && line[i] == '"')
            {
                i++;
                while (true)
                {
                    if (i >= line.Length)
                    {
                        return null; // unterminated quote
                    }

                    if (line[i] == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"')
                        {
                            field.Append('"');
                            i += 2;
                            continue;
                        }

                        i++;
                        break;
                    }

                    field.Append(line[i++]);
                }

                while (i < line.Length && line[i] == ' ')
                {
                    i++;
                }

                if (i < line.Length && line[i] != separator)
                {
                    return null; // text after closing quote
                }
            }
            else
            {
                i = start;
                while (i < line.Length && line[i] != separator)
                {
                    field.Append(line[i++]);
                }
            }

            fields.Add(field.ToString());
            field.Clear();

            if (i >= line.Length)
            {
                return [.. fields];
            }

            i++; // skip the separator
        }
    }
}
