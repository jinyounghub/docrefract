using DocRefract.Core.Model;

namespace DocRefract.Core;

public sealed record PdfRegion(int Page, decimal X, decimal Y, decimal Width, decimal Height);

public sealed record ComparisonOptions
{
    public IReadOnlyList<string> IgnorePatterns { get; init; } = [];

    public IReadOnlyList<string> IgnoreLiterals { get; init; } = [];

    public IReadOnlyList<PdfRegion> IgnoreRegions { get; init; } = [];

    public decimal PositionTolerance { get; init; } = 0.5m;

    public IReadOnlySet<ChangeCategory> FailOn { get; init; } =
        new HashSet<ChangeCategory>(Enum.GetValues<ChangeCategory>());
}
