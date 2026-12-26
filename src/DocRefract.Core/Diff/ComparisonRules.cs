using System.Text;
using System.Text.RegularExpressions;
using DocRefract.Core.Model;

namespace DocRefract.Core.Diff;

internal sealed class ComparisonRules
{
    private readonly IReadOnlyList<PdfRegion> regions;
    private readonly Regex[] patterns;
    private long remainingWork = 40_000_000;

    public ComparisonRules(ComparisonOptions options, DocumentKind kind)
    {
        if (options.IgnorePatterns.Count + options.IgnoreLiterals.Count > 32 ||
            options.IgnoreRegions.Count > 64 || options.PositionTolerance is < 0 or > 1000)
        {
            throw new ArgumentException("Use at most 32 text rules, 64 regions and a tolerance of 0 to 1000 pt.");
        }

        if (kind != DocumentKind.Pdf && options.IgnoreRegions.Count > 0)
        {
            throw new ArgumentException("Ignore regions require PDF inputs.");
        }

        foreach (var region in options.IgnoreRegions)
        {
            if (region.Page is < 1 or > 5000 || region.X is < 0 or > 1_000_000 ||
                region.Y is < 0 or > 1_000_000 || region.Width is <= 0 or > 1_000_000 ||
                region.Height is <= 0 or > 1_000_000)
            {
                throw new ArgumentException("Invalid PDF region. Use a positive page and positive dimensions.");
            }
        }

        regions = options.IgnoreRegions;
        PositionTolerance = options.PositionTolerance;
        patterns = options.IgnoreLiterals.Select(value => Compile(value, literal: true))
            .Concat(options.IgnorePatterns.Select(value => Compile(value, literal: false))).ToArray();
    }

    public decimal PositionTolerance { get; }

    public bool Suppress(ChangeRecord change)
    {
        // A partially covered block, a page resize or a move across the boundary
        // remains visible. All existing sides must fit the very same rectangle.
        if (regions.Any(region =>
            Inside(change.BeforeAnchor, change.BeforeBox, region) &&
            Inside(change.AfterAnchor, change.AfterBox, region)))
        {
            return true;
        }

        if (patterns.Length == 0 || change.Category != ChangeCategory.Content ||
            change.Operation != ChangeOperation.Replace)
        {
            return false;
        }

        return string.Equals(VisibleText(change.BeforeText!), VisibleText(change.AfterText!), StringComparison.Ordinal);
    }

    private static bool Inside(string? anchor, BoundingBox? box, PdfRegion region)
    {
        if (anchor is null)
        {
            return true;
        }

        return box is not null && anchor.StartsWith(FormattableString.Invariant($"page[{region.Page:D4}]/"), StringComparison.Ordinal) &&
            box.X >= region.X && box.Y >= region.Y &&
            box.X + box.Width <= region.X + region.Width &&
            box.Y + box.Height <= region.Y + region.Height;
    }

    private static Regex Compile(string value, bool literal)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 256)
        {
            throw new ArgumentException("Text rules must be 1 to 256 characters.");
        }

        var regex = new Regex(literal ? Regex.Escape(value) : value,
            RegexOptions.NonBacktracking | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
        if (regex.IsMatch(string.Empty))
        {
            throw new ArgumentException("Ignore rules must not match empty text.");
        }

        return regex;
    }

    private string VisibleText(string text)
    {
        remainingWork -= (long)text.Length * patterns.Length;
        if (remainingWork < 0)
        {
            throw new DocumentProcessingException("Text ignore rules exceeded the comparison work limit.");
        }

        // Match every rule on the original block. Removing text first could
        // accidentally create a new match that consumes a genuine edit.
        var ignored = new bool[text.Length];
        foreach (var pattern in patterns)
        {
            foreach (var match in pattern.EnumerateMatches(text))
            {
                if (match.Length == 0)
                {
                    throw new ArgumentException("Ignore rules must consume text.");
                }

                ignored.AsSpan(match.Index, match.Length).Fill(true);
            }
        }

        var visible = new StringBuilder();
        for (var i = 0; i < text.Length; i++)
        {
            if (!ignored[i])
            {
                visible.Append(text[i]);
            }
        }

        return visible.ToString();
    }
}
