using Clip2Table.Core;
using Clip2Table.Core.Parsing;

namespace Clip2Table.Core.Tests;

public class SemicolonSeparatedTests
{
    [Theory]
    [InlineData(ParseMode.Strict)]
    [InlineData(ParseMode.Lenient)]
    public void Parses_excel_export_with_decimal_commas(ParseMode mode)
    {
        var table = DelimitedParser.Parse("Id;Amount;City\r\n1;18240,50;Malmö\r\n2;-12,3;Århus\r\n", mode);

        Assert.NotNull(table);
        Assert.Equal(new[] { "Id", "Amount", "City" }, table.Header);
        Assert.Equal(new[] { "1", "18240,50", "Malmö" }, table.Rows[0]);
        Assert.Equal(new[] { "2", "-12,3", "Århus" }, table.Rows[1]);
    }

    [Fact]
    public void Unquotes_fields_containing_semicolons()
    {
        var table = DelimitedParser.Parse("Name;City;Note\n\"Smith; John\";Oslo;\"said \"\"hi\"\"\"", ParseMode.Strict);

        Assert.NotNull(table);
        Assert.Equal(new[] { "Smith; John", "Oslo", "said \"hi\"" }, table.Rows[0]);
    }

    [Fact]
    public void Lenient_accepts_two_columns()
    {
        var table = DelimitedParser.Parse("Name;Age\nBob;3", ParseMode.Lenient);

        Assert.NotNull(table);
        Assert.Equal(new[] { "Bob", "3" }, table.Rows[0]);
    }

    [Fact]
    public void Strict_requires_three_columns()
    {
        Assert.Null(DelimitedParser.Parse("Note; see below\nTodo; ship it", ParseMode.Strict));
    }

    [Fact]
    public void Comma_wins_when_both_separators_fit()
    {
        var table = DelimitedParser.Parse("a;b;c,d,e\n1;2;3,4,5", ParseMode.Strict);

        Assert.NotNull(table);
        Assert.Equal(new[] { "a;b;c", "d", "e" }, table.Header);
    }
}
