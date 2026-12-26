using System.Globalization;
using System.Text;
using DocRefract.Core;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace DocRefract.Cli;

internal static class ProjectConfiguration
{
    private const int MaxBytes = 64 * 1024;

    public static ComparisonOptions Read(string path)
    {
        using var stream = File.OpenRead(path);
        var bytes = new byte[MaxBytes + 1];
        var length = stream.ReadAtLeast(bytes, bytes.Length, throwOnEndOfStream: false);
        if (length > MaxBytes)
        {
            throw new InvalidDataException("Configuration exceeds 64 KiB.");
        }

        var yaml = new UTF8Encoding(false, true).GetString(bytes, 0, length).TrimStart('\uFEFF');
        try
        {
            return Parse(new Parser(new StringReader(yaml)));
        }
        catch (YamlException exception)
        {
            throw new InvalidDataException($"Invalid configuration at line {exception.Start.Line}.", exception);
        }
    }

    // Consume only the documented shape. No arbitrary object deserialization,
    // aliases, recursive references, implicit key merging or multiple documents.
    private static ComparisonOptions Parse(IParser parser)
    {
        var options = new ComparisonOptions();
        parser.Consume<StreamStart>();
        parser.Consume<DocumentStart>();
        foreach (var key in Keys(parser))
        {
            switch (key)
            {
                case "fail-on":
                    var categories = Strings(parser);
                    var failOn = CliArguments.ParseFailOn(string.Join(',', categories), out var error);
                    options = options with { FailOn = failOn ?? throw new InvalidDataException(error) };
                    break;
                case "ignore":
                    foreach (var kind in Keys(parser))
                    {
                        options = kind switch
                        {
                            "literals" => options with { IgnoreLiterals = Strings(parser) },
                            "patterns" => options with { IgnorePatterns = Strings(parser) },
                            "regions" => options with { IgnoreRegions = Regions(parser) },
                            _ => throw new InvalidDataException("Unknown ignore setting."),
                        };
                    }

                    break;
                case "tolerance":
                    foreach (var field in Keys(parser))
                    {
                        if (field != "position")
                        {
                            throw new InvalidDataException("Unknown tolerance setting.");
                        }

                        var value = Value(parser);
                        if (!value.EndsWith("pt", StringComparison.Ordinal))
                        {
                            throw new InvalidDataException("Position tolerance requires a pt suffix.");
                        }

                        options = options with { PositionTolerance = Number(value[..^2]) };
                    }

                    break;
                default:
                    throw new InvalidDataException("Unknown DocRefract configuration key.");
            }
        }

        parser.Consume<DocumentEnd>();
        parser.Consume<StreamEnd>();
        return options;
    }

    private static IEnumerable<string> Keys(IParser parser)
    {
        Plain(parser.Consume<MappingStart>());
        var keys = new HashSet<string>(StringComparer.Ordinal);
        while (!parser.TryConsume<MappingEnd>(out _))
        {
            var key = Value(parser);
            if (!keys.Add(key))
            {
                throw new InvalidDataException("Duplicate configuration key.");
            }

            yield return key;
        }

        if (keys.Count == 0)
        {
            throw new InvalidDataException("Configuration mappings must not be empty.");
        }
    }

    private static string[] Strings(IParser parser)
    {
        Plain(parser.Consume<SequenceStart>());
        var result = new List<string>();
        while (!parser.TryConsume<SequenceEnd>(out _))
        {
            result.Add(Value(parser));
        }

        return result.Count > 0 ? result.ToArray() : throw new InvalidDataException("Expected a nonempty list.");
    }

    private static PdfRegion[] Regions(IParser parser)
    {
        Plain(parser.Consume<SequenceStart>());
        var result = new List<PdfRegion>();
        while (!parser.TryConsume<SequenceEnd>(out _))
        {
            var fields = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var key in Keys(parser))
            {
                fields.Add(key, Value(parser));
            }

            if (fields.Count != 5 || !fields.TryGetValue("page", out var value) ||
                !int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var page) ||
                !fields.TryGetValue("x", out var x) || !fields.TryGetValue("y", out var y) ||
                !fields.TryGetValue("width", out var width) || !fields.TryGetValue("height", out var height))
            {
                throw new InvalidDataException("Regions require page, x, y, width and height.");
            }

            result.Add(new PdfRegion(page, Number(x), Number(y), Number(width), Number(height)));
        }

        return result.Count > 0 ? result.ToArray() : throw new InvalidDataException("Expected at least one region.");
    }

    private static decimal Number(string value) =>
        decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number)
            ? number : throw new InvalidDataException("Expected a non-negative point value.");

    private static string Value(IParser parser)
    {
        var scalar = parser.Consume<Scalar>();
        Plain(scalar);
        return !string.IsNullOrWhiteSpace(scalar.Value)
            ? scalar.Value : throw new InvalidDataException("Expected a nonempty value.");
    }

    private static void Plain(NodeEvent node)
    {
        if (!node.Anchor.IsEmpty || !node.Tag.IsEmpty)
        {
            throw new InvalidDataException("YAML anchors and tags are not supported.");
        }
    }
}
