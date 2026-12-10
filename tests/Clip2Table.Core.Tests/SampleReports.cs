namespace Clip2Table.Core.Tests;

/// <summary>CLI report output: box tables with a title rule, table captions and a closing remark between them.</summary>
internal static class SampleReports
{
    public const string Report = """
        ── Customer Id 123456 - all periods ────────────────────────────────────────────────────────────────────────────────────
                                                    Manual targets
        ╭─────────┬───────────────────────┬─────────────────┬──────────────┬────────────────┬─────────────┬────────╮
        │ Period  │ Target                │ Benefit % Sales │ Benefit % DB │ Attained Sales │ Attained DB │ Status │
        ├─────────┼───────────────────────┼─────────────────┼──────────────┼────────────────┼─────────────┼────────┤
        │ Q1 2026 │ Marketing Initiatives │            1,23 │         1,23 │       No       │     No      │ Match  │
        │ Q1 2026 │ On Time Payment       │            1,23 │         1,23 │       Yes      │     Yes     │ Match  │
        │ Q2 2026 │ Marketing Initiatives │            1,23 │         1,23 │       Yes      │     Yes     │ Match  │
        │ Q2 2026 │ On Time Payment       │            1,23 │         1,23 │       No       │     No      │ Match  │
        │ Q3 2026 │ Marketing Initiatives │            1,23 │         1,23 │       Yes      │     Yes     │ Match  │
        │ Q3 2026 │ On Time Payment       │            1,23 │         1,23 │       No       │     No      │ Match  │
        │ Q4 2026 │ Marketing Initiatives │            1,23 │         1,23 │       Yes      │     Yes     │ Match  │
        │ Q4 2026 │ On Time Payment       │            1,23 │         1,23 │       Yes      │     Yes     │ Match  │
        ╰─────────┴───────────────────────┴─────────────────┴──────────────┴────────────────┴─────────────┴────────╯
                        Sales targets
        ╭─────────┬────────────┬────────────┬────────╮
        │ Period  │      Sales │   Database │ Status │
        ├─────────┼────────────┼────────────┼────────┤
        │ Q1 2026 │  10.000,00 │  10.000,00 │ Match  │
        │ Q2 2026 │ 100.000,00 │ 200.000,00 │ Fail   │
        │ Q3 2026 │  80.000,00 │  80.000,00 │ Match  │
        │ Q4 2026 │  10.000,00 │  10.000,00 │ Match  │
        ╰─────────┴────────────┴────────────┴────────╯
        Sales and the database agree.
        """;
}
