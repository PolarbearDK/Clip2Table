using Clip2Table.Core.Parsing;
using Clip2Table.Core.Rendering;

namespace Clip2Table.Core.Styling;

/// <summary>What the layout dialog previews: the clipboard's tables (and text around them) if it has any, otherwise a small sample.</summary>
public static class PreviewSample
{
    private const int MaxBlocks = 50;
    private const int MaxRows = 20;
    private const int MaxColumns = 20;
    private const int MaxCellLength = 200;

    /// <summary>Has a NULL cell, a right-aligned number column and enough rows to show striping.</summary>
    public static ParsedTable Sample { get; } = new(
        ["Name", "Qty", "Status"],
        [
            ["Widget", "12", "NULL"],
            ["Gadget", "7", "Shipped"],
            ["Gizmo", "1,250", "Pending"],
            ["Doohickey", "3", "Shipped"],
        ],
        [null, null, null]);

    public static IReadOnlyList<DocumentBlock> SampleDocument { get; } = [new TableBlock(Sample)];

    public static IReadOnlyList<DocumentBlock> For(string? clipboardText)
    {
        if (TableDetector.DetectDocument(clipboardText, ParseMode.Lenient) is not { } blocks)
        {
            return SampleDocument;
        }

        // Keep the preview small: WebView2 rejects documents over about 2 MB, and nobody reads more than this.
        return [.. blocks.Take(MaxBlocks).Select(block => block is TableBlock table ? new TableBlock(Cap(table.Table)) : block)];
    }

    private static ParsedTable Cap(ParsedTable table) => new(
        [.. table.Header.Take(MaxColumns).Select(Trim)],
        [.. table.Rows.Take(MaxRows).Select(r => (IReadOnlyList<string>)[.. r.Take(MaxColumns).Select(Trim)])],
        [.. table.AlignmentOverrides.Take(MaxColumns)]);

    private static string Trim(string cell) => cell.Length <= MaxCellLength ? cell : cell[..MaxCellLength] + "…";

    public static string Document(IReadOnlyList<DocumentBlock> blocks, Layout layout) =>
        "<!DOCTYPE html><html><head><meta charset=\"utf-8\"></head>" +
        $"<body style=\"margin:8px;background:#ffffff\">{HtmlDocumentRenderer.Render(blocks, layout)}</body></html>";
}
