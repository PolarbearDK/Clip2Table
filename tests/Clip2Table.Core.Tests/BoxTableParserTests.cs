using Clip2Table.Core;
using Clip2Table.Core.Parsing;

namespace Clip2Table.Core.Tests;

public class BoxTableParserTests
{
    private const string Sample = """
        ┌────────────────┬───────────────────────────────────────────────────┬──────────────────────────┐
        │     Event      │             Publisher (routing entry)             │     Learner handler      │
        ├────────────────┼───────────────────────────────────────────────────┼──────────────────────────┤
        │ ContactUpdated │ pbc-contact/src/Contact.Api/subscriptions.json:44 │ ContactEventsHandler: ...│
        ├────────────────┼───────────────────────────────────────────────────┼──────────────────────────┤
        │ ContactDeleted │ pbc-contact/src/Contact.Api/subscriptions.json:2  │ ContactEventsHandler: ...│
        └────────────────┴───────────────────────────────────────────────────┴──────────────────────────┘
        """;

    [Fact]
    public void Parses_user_sample()
    {
        var table = BoxTableParser.Parse(Sample, ParseMode.Strict);

        AssertUserSample(table);
    }

    [Fact]
    public void Joins_wrapped_rows()
    {
        const string text = """
            ┌───┬──────────────────┐
            │ H │ Text             │
            ├───┼──────────────────┤
            │ A │ Long text that   │
            │   │ wraps here       │
            ├───┼──────────────────┤
            │ B │ Short            │
            └───┴──────────────────┘
            """;

        var table = BoxTableParser.Parse(text, ParseMode.Strict);

        Assert.NotNull(table);
        Assert.Equal(new[] { "H", "Text" }, table.Header);
        Assert.Equal(2, table.Rows.Count);
        Assert.Equal(new[] { "A", "Long text that wraps here" }, table.Rows[0]);
        Assert.Equal(new[] { "B", "Short" }, table.Rows[1]);
    }

    [Fact]
    public void Each_line_is_a_row_without_row_separators()
    {
        const string text = """
            ┌────┬────┐
            │ a  │ b  │
            ├────┼────┤
            │ 1  │ 2  │
            │ 3  │ 4  │
            │ 5  │ 6  │
            └────┴────┘
            """;

        var table = BoxTableParser.Parse(text, ParseMode.Strict);

        Assert.NotNull(table);
        Assert.Equal(new[] { "a", "b" }, table.Header);
        Assert.Equal(3, table.Rows.Count);
        Assert.Equal(new[] { "1", "2" }, table.Rows[0]);
        Assert.Equal(new[] { "3", "4" }, table.Rows[1]);
        Assert.Equal(new[] { "5", "6" }, table.Rows[2]);
    }

    [Fact]
    public void Blank_content_line_is_not_a_border()
    {
        const string text = """
            ┌──────┬──────┐
            │ H1   │ H2   │
            ├──────┼──────┤
            │ one  │ two  │
            │      │      │
            │ more │ more │
            ├──────┼──────┤
            │ x    │ y    │
            └──────┴──────┘
            """;

        var table = BoxTableParser.Parse(text, ParseMode.Strict);

        Assert.NotNull(table);
        Assert.Equal(2, table.Rows.Count);
        Assert.Equal(new[] { "one more", "two more" }, table.Rows[0]);
        Assert.Equal(new[] { "x", "y" }, table.Rows[1]);
    }

    [Fact]
    public void Tolerates_indent_trailing_spaces_crlf()
    {
        var text = string.Join("\r\n", Sample.Split('\n').Select(line => "    " + line.TrimEnd('\r') + "  "));

        var table = BoxTableParser.Parse(text, ParseMode.Strict);

        AssertUserSample(table);
    }

    [Fact]
    public void Parses_double_line_variant()
    {
        const string text = """
            ╔═══╦═══╗
            ║ a ║ b ║
            ╠═══╬═══╣
            ║ 1 ║ 2 ║
            ╚═══╩═══╝
            """;

        var table = BoxTableParser.Parse(text, ParseMode.Strict);

        Assert.NotNull(table);
        Assert.Equal(new[] { "a", "b" }, table.Header);
        Assert.Equal(new[] { "1", "2" }, table.Rows[0]);
    }

    [Fact]
    public void Strips_inline_markers()
    {
        const string text = """
            ┌─────┬───┐
            │ id  │ b │
            ├─────┼───┤
            │ `a` │ 2 │
            └─────┴───┘
            """;

        var table = BoxTableParser.Parse(text, ParseMode.Strict);

        Assert.NotNull(table);
        Assert.Equal("a", table.Rows[0][0]);
    }

    public static TheoryData<string, ParseMode> RejectedInputs()
    {
        var withoutTopBorder = string.Join("\n", Sample.Split('\n').Skip(1));
        var data = new TheoryData<string, ParseMode>();
        foreach (var mode in new[] { ParseMode.Strict, ParseMode.Lenient })
        {
            data.Add("Here you go:\n" + Sample, mode);
            data.Add(Sample + "\nDone.", mode);
            data.Add(withoutTopBorder, mode);
            data.Add("│ a │ b │", mode);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(RejectedInputs))]
    public void Rejects(string text, ParseMode mode)
    {
        Assert.Null(BoxTableParser.Parse(text, mode));
    }

    private const string Small = """
        ┌───┬───┐
        │ a │ b │
        ├───┼───┤
        │ 1 │ 2 │
        └───┴───┘
        """;

    [Fact]
    public void Splits_report_into_text_and_tables()
    {
        var blocks = BoxTableParser.ParseDocument(SampleReports.Report, ParseMode.Strict);

        Assert.NotNull(blocks);
        Assert.Equal(6, blocks.Count);
        Assert.Equal(new TextBlock("Customer Id 123456 - all periods", IsHeading: true), blocks[0]);
        Assert.Equal(new TextBlock("Manual targets", IsHeading: false), blocks[1]);
        var manual = Assert.IsType<TableBlock>(blocks[2]).Table;
        Assert.Equal(new[] { "Period", "Target", "Benefit % Sales", "Benefit % DB", "Attained Sales", "Attained DB", "Status" }, manual.Header);
        Assert.Equal(8, manual.Rows.Count);
        Assert.Equal(new TextBlock("Sales targets", IsHeading: false), blocks[3]);
        var sales = Assert.IsType<TableBlock>(blocks[4]).Table;
        Assert.Equal(new[] { "Period", "Sales", "Database", "Status" }, sales.Header);
        Assert.Equal(new[] { "Q2 2026", "100.000,00", "200.000,00", "Fail" }, sales.Rows[1]);
        Assert.Equal(new TextBlock("Sales and the database agree.", IsHeading: false), blocks[5]);
    }

    [Fact]
    public void Single_table_is_one_table_block()
    {
        var blocks = BoxTableParser.ParseDocument(Sample, ParseMode.Strict);

        Assert.NotNull(blocks);
        AssertUserSample(Assert.IsType<TableBlock>(Assert.Single(blocks)).Table);
    }

    [Fact]
    public void Tables_back_to_back_stay_separate()
    {
        var blocks = BoxTableParser.ParseDocument(Small + "\n" + Small, ParseMode.Strict);

        Assert.NotNull(blocks);
        Assert.Collection(blocks, b => Assert.IsType<TableBlock>(b), b => Assert.IsType<TableBlock>(b));
    }

    [Fact]
    public void Malformed_block_between_tables_becomes_text()
    {
        const string broken = """
            ┌───┬───┐
            │ x │ y │ z │
            └───┴───┘
            """;

        var blocks = BoxTableParser.ParseDocument(Small + "\n" + broken + "\n" + Small, ParseMode.Strict);

        Assert.NotNull(blocks);
        Assert.IsType<TableBlock>(blocks[0]);
        Assert.Equal(new TextBlock("│ x │ y │ z │", IsHeading: false), blocks[1]);
        Assert.IsType<TableBlock>(blocks[^1]);
        Assert.Equal(2, blocks.Count(b => b is TableBlock));
    }

    [Fact]
    public void Rows_after_last_border_become_text()
    {
        var blocks = BoxTableParser.ParseDocument(Small + "\n│ x │ y │", ParseMode.Strict);

        Assert.NotNull(blocks);
        Assert.Collection(
            blocks,
            b => Assert.IsType<TableBlock>(b),
            b => Assert.Equal(new TextBlock("│ x │ y │", IsHeading: false), b));
    }

    [Fact]
    public void Pure_rule_lines_are_dropped()
    {
        var blocks = BoxTableParser.ParseDocument("Intro\n──────────\n" + Small, ParseMode.Strict);

        Assert.NotNull(blocks);
        Assert.Collection(
            blocks,
            b => Assert.Equal(new TextBlock("Intro", IsHeading: false), b),
            b => Assert.IsType<TableBlock>(b));
    }

    [Fact]
    public void Failed_table_is_not_reparsed_from_an_inner_border()
    {
        const string matrix = """
            ┌──────┬────┬────┐
            │      │ Q1 │ Q2 │
            ├──────┼────┼────┤
            │ A    │ 1  │ 2  │
            │ B    │ 3  │ 4  │
            └──────┴────┴────┘
            """;

        Assert.Null(BoxTableParser.ParseDocument(matrix, ParseMode.Strict));
    }

    [Fact]
    public void Failed_table_parses_in_linear_time()
    {
        var rows = Enumerable.Range(0, 3000).SelectMany(i => new[] { $"│ {i,5} │ x │", "├───────┼───┤" });
        var text = string.Join("\n", ["┌───────┬───┐", "│ h     │ v │", "├───────┼───┤", .. rows, "│ ragged │", "└───────┴───┘"]);

        var watch = System.Diagnostics.Stopwatch.StartNew();
        BoxTableParser.ParseDocument(text, ParseMode.Strict);

        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(2), $"took {watch.Elapsed}");
    }

    [Fact]
    public void Fancy_grid_tables_back_to_back_stay_separate()
    {
        const string fancy = """
            ╒═══╤═══╕
            │ a │ b │
            ╞═══╪═══╡
            │ 1 │ 2 │
            ╘═══╧═══╛
            """;

        var blocks = BoxTableParser.ParseDocument(fancy + "\n" + fancy, ParseMode.Strict);

        Assert.NotNull(blocks);
        Assert.Collection(blocks, b => Assert.IsType<TableBlock>(b), b => Assert.IsType<TableBlock>(b));
    }

    [Fact]
    public void Symbol_only_text_lines_are_kept()
    {
        var blocks = BoxTableParser.ParseDocument("...\n" + Small + "\n}", ParseMode.Strict);

        Assert.NotNull(blocks);
        Assert.Collection(
            blocks,
            b => Assert.Equal(new TextBlock("...", IsHeading: false), b),
            b => Assert.IsType<TableBlock>(b),
            b => Assert.Equal(new TextBlock("}", IsHeading: false), b));
    }

    [Theory]
    [InlineData("Intro\n──────────\nMore prose", ParseMode.Strict)]
    [InlineData("Intro\n──────────\nMore prose", ParseMode.Lenient)]
    [InlineData("just text", ParseMode.Strict)]
    [InlineData("just text", ParseMode.Lenient)]
    public void No_table_returns_null(string text, ParseMode mode)
    {
        Assert.Null(BoxTableParser.ParseDocument(text, mode));
    }

    private static void AssertUserSample(ParsedTable? table)
    {
        Assert.NotNull(table);
        Assert.Equal(new[] { "Event", "Publisher (routing entry)", "Learner handler" }, table.Header);
        Assert.Equal(2, table.Rows.Count);
        Assert.Equal("pbc-contact/src/Contact.Api/subscriptions.json:44", table.Rows[0][1]);
        Assert.Equal("ContactEventsHandler: ...", table.Rows[1][2]);
    }
}
