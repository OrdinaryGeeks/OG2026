using System.Text.Json;
using System.Text.Json.Nodes;
using Json.Schema;

namespace OrdinaryGeeks.Arcade.Services.Validation;

public sealed record ValidationFailure(string Path, string Message);

public sealed record ValidationResult(bool IsValid, IReadOnlyList<ValidationFailure> Failures)
{
    public static ValidationResult Success { get; } = new(true, []);
    public static ValidationResult Fail(IEnumerable<ValidationFailure> failures) => new(false, failures.ToList());
    public static ValidationResult Fail(string path, string message) => new(false, [new ValidationFailure(path, message)]);
}

public interface IEnvelopeValidator
{
    /// <summary>
    /// Validates raw JSON against the envelope schema AND the matching kind schema.
    /// On success, returns the parsed JsonNode. On failure, returns failures.
    /// </summary>
    (JsonNode? Parsed, ValidationResult Result) ValidateString(string rawJson);

    /// <summary>Returns the list of valid kinds (the envelope's enum), in declaration order.</summary>
    IReadOnlyList<string> KnownKinds { get; }
}

/// <summary>
/// Loads schemas from disk on startup, caches compiled schemas, and validates envelopes.
/// </summary>
public sealed class EnvelopeValidator : IEnvelopeValidator
{
    private readonly JsonSchema _envelopeSchema;
    private readonly Dictionary<string, JsonSchema> _kindSchemas;
    private readonly IReadOnlyList<string> _knownKinds;

    public EnvelopeValidator(string contractsRootPath)
    {
        // Load envelope.schema.json
        var envelopePath = Path.Combine(contractsRootPath, "envelope.schema.json");
        if (!File.Exists(envelopePath))
            throw new FileNotFoundException(
                $"Envelope schema not found at '{envelopePath}'. The Api project mirrors /contracts via a Content include; check the build output.");

        _envelopeSchema = JsonSchema.FromText(File.ReadAllText(envelopePath));

        // Pull the kind enum from the envelope so we have a single source of truth.
        var envelopeNode = JsonNode.Parse(File.ReadAllText(envelopePath))!;
        var enumNode = envelopeNode["properties"]?["kind"]?["enum"]?.AsArray()
            ?? throw new InvalidDataException("envelope.schema.json must declare properties.kind.enum");
        _knownKinds = enumNode.Select(n => n!.GetValue<string>()).ToList().AsReadOnly();

        // Load each kind schema.
        _kindSchemas = new Dictionary<string, JsonSchema>(StringComparer.Ordinal);
        var kindsDir = Path.Combine(contractsRootPath, "kinds");
        foreach (var kind in _knownKinds)
        {
            var p = Path.Combine(kindsDir, $"{kind}.schema.json");
            if (!File.Exists(p))
                throw new FileNotFoundException($"Kind schema missing for '{kind}' at '{p}'.");
            _kindSchemas[kind] = JsonSchema.FromText(File.ReadAllText(p));
        }
    }

    public IReadOnlyList<string> KnownKinds => _knownKinds;

    public (JsonNode? Parsed, ValidationResult Result) ValidateString(string rawJson)
    {
        JsonNode? node;
        try
        {
            node = JsonNode.Parse(rawJson);
        }
        catch (JsonException ex)
        {
            return (null, ValidationResult.Fail("$", $"Invalid JSON: {ex.Message}"));
        }
        if (node is null)
            return (null, ValidationResult.Fail("$", "Empty JSON body."));

        // 1. Validate envelope shape.
        var envelopeResult = _envelopeSchema.Evaluate(node, new EvaluationOptions
        {
            OutputFormat = OutputFormat.List
        });
        if (!envelopeResult.IsValid)
        {
            return (node, ValidationResult.Fail(CollectFailures(envelopeResult, prefix: "envelope")));
        }

        // 2. Look up kind and validate the data field against the kind schema.
        var kind = node["kind"]?.GetValue<string>();
        if (kind is null || !_kindSchemas.TryGetValue(kind, out var kindSchema))
        {
            // Should be caught by envelope's enum check, but guard anyway.
            return (node, ValidationResult.Fail("kind", $"Unknown kind '{kind}'."));
        }

        var dataNode = node["data"];
        if (dataNode is null)
        {
            return (node, ValidationResult.Fail("data", "Missing 'data' field."));
        }

        var dataResult = kindSchema.Evaluate(dataNode, new EvaluationOptions
        {
            OutputFormat = OutputFormat.List
        });
        if (!dataResult.IsValid)
        {
            return (node, ValidationResult.Fail(CollectFailures(dataResult, prefix: $"data ({kind})")));
        }

        return (node, ValidationResult.Success);
    }

    private static IEnumerable<ValidationFailure> CollectFailures(EvaluationResults results, string prefix)
    {
        // Walk the evaluation tree and collect any failure nodes with messages.
        if (!results.IsValid)
        {
            // Top-level failure may not have errors itself; recurse.
            if (results.Errors is not null)
            {
                foreach (var (key, msg) in results.Errors)
                {
                    yield return new ValidationFailure(
                        Path: $"{prefix}{results.InstanceLocation}",
                        Message: $"{key}: {msg}");
                }
            }
            foreach (var detail in results.Details)
            {
                if (detail.IsValid) continue;
                foreach (var sub in CollectFailures(detail, prefix))
                    yield return sub;
            }
        }
    }
}
