using Clip2Table.Core;
using Clip2Table.Core.Parsing;

namespace Clip2Table.Core.Tests;

public class CommaSeparatedTests
{
    private static ParsedTable? Parse(string text, ParseMode mode) => DelimitedParser.Parse(text, mode, Delimiter.Comma);

    private const string TicketExport = """
        Urgent,ID,Requester,Subject,Status,Team,Member,Impact,Customer Target,Next Target
        ,86997868,Dimitar Dimitrov Antonov - Milestone Systems,Add security group 'sec_az_systemhealth-monitors-prod' to administrative unit 'Integration Enablement',Assigned,Infrastructure Services,,None,Best Effort,Best Effort
        ,86994453,IT Support - Milestone Systems,Add security group 'sec_az_systemhealth-monitors-staging' to administrative unit 'Integration Enablement',Assigned,Infrastructure Services,,None,Best Effort,Best Effort
        ,86989683,Dimitar Dimitrov Antonov - Milestone Systems,Add security group 'sec_az_systemhealth-monitors-test' to administrative unit 'Integration Enablement',Assigned,Infrastructure Services,,None,Best Effort,Best Effort
        ,86989638,Dimitar Dimitrov Antonov - Milestone Systems,Add security group 'sec_az_systemhealth-monitors-dev' to administrative unit 'Integration Enablement',Assigned,Infrastructure Services,,None,Best Effort,Best Effort
        """;

    [Theory]
    [InlineData(ParseMode.Strict)]
    [InlineData(ParseMode.Lenient)]
    public void Parses_ticket_export_with_empty_cells(ParseMode mode)
    {
        var table = Parse(TicketExport, mode);

        Assert.NotNull(table);
        Assert.Equal(
            new[] { "Urgent", "ID", "Requester", "Subject", "Status", "Team", "Member", "Impact", "Customer Target", "Next Target" },
            table.Header);
        Assert.Equal(4, table.Rows.Count);
        Assert.Equal("", table.Rows[0][0]);
        Assert.Equal("86997868", table.Rows[0][1]);
        Assert.Equal("", table.Rows[0][6]);
        Assert.Equal("Best Effort", table.Rows[3][9]);
    }

    [Fact]
    public void Unquotes_fields_containing_commas_and_escaped_quotes()
    {
        var table = Parse("Name,City,Note\n\"Smith, John\",Oslo,\"said \"\"hi\"\"\"", ParseMode.Strict);

        Assert.NotNull(table);
        Assert.Equal(new[] { "Smith, John", "Oslo", "said \"hi\"" }, table.Rows[0]);
    }

    [Fact]
    public void Trims_cells()
    {
        var table = Parse("a, b, c\r\n1, 2, 3\r\n", ParseMode.Strict);

        Assert.NotNull(table);
        Assert.Equal(new[] { "a", "b", "c" }, table.Header);
        Assert.Equal(new[] { "1", "2", "3" }, table.Rows[0]);
    }

    [Fact]
    public void Strict_requires_three_columns()
    {
        Assert.Null(Parse("Name,Age\nBob,3", ParseMode.Strict));
    }

    [Fact]
    public void Lenient_accepts_two_columns()
    {
        var table = Parse("Name,Age\nBob,3", ParseMode.Lenient);

        Assert.NotNull(table);
        Assert.Equal(new[] { "Bob", "3" }, table.Rows[0]);
    }

    [Theory]
    [InlineData("a,b,c\n1,2,3,4")]
    [InlineData("a,b,c\n1,2")]
    [InlineData("a,,c\n1,2,3")]
    public void Strict_rejects_ragged_or_empty_header(string text)
    {
        Assert.Null(Parse(text, ParseMode.Strict));
    }

    [Theory]
    [InlineData("a,\"b,c\n1,2,3", ParseMode.Strict)]
    [InlineData("a,\"b,c\n1,2,3", ParseMode.Lenient)]
    [InlineData("a,\"b\"x,c\n1,2,3", ParseMode.Strict)]
    [InlineData("a,\"b\"x,c\n1,2,3", ParseMode.Lenient)]
    public void Rejects_malformed_quoting(string text, ParseMode mode)
    {
        Assert.Null(Parse(text, mode));
    }

    [Theory]
    [InlineData("Hello there.\nHow are you?", ParseMode.Strict)]
    [InlineData("Hello there.\nHow are you?", ParseMode.Lenient)]
    [InlineData("Hi Bob, thanks\nSee you, Alice", ParseMode.Strict)]
    [InlineData("Dear team,\nPlease review, sign, and return.", ParseMode.Strict)]
    [InlineData("Dear team,\nPlease review, sign, and return.", ParseMode.Lenient)]
    [InlineData("a,b,c", ParseMode.Strict)]
    [InlineData("a,b,c", ParseMode.Lenient)]
    public void Rejects_non_tables(string text, ParseMode mode)
    {
        Assert.Null(Parse(text, mode));
    }
}
