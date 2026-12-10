namespace Clip2Table.Core;

/// <summary>One piece of converted clipboard text: a line of text or a table, kept in their original order.</summary>
public abstract record DocumentBlock;

/// <summary>A line of text. <paramref name="IsHeading"/> marks a title rule such as <c>── Title ──</c>.</summary>
public sealed record TextBlock(string Text, bool IsHeading) : DocumentBlock;

public sealed record TableBlock(ParsedTable Table) : DocumentBlock;
