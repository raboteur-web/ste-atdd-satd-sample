using System.Text.Json;

namespace Guardrails.Core.Ste;

public sealed class SteDictionary
{
    public int MaxWords { get; init; } = 20;

    public IReadOnlyDictionary<string, string> ForbiddenWords { get; init; } = new Dictionary<string, string>();

    public IReadOnlyDictionary<string, string> AmbiguousWords { get; init; } = new Dictionary<string, string>();

    public IReadOnlySet<string> StateAdjectives { get; init; } = new HashSet<string>();

    public IReadOnlySet<string> IrregularParticiples { get; init; } = new HashSet<string>();

    public static SteDictionary Load(string path)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var root = document.RootElement;

        return new SteDictionary
        {
            MaxWords = root.TryGetProperty("maxWords", out var max) ? max.GetInt32() : 20,
            ForbiddenWords = ReadMap(root, "forbiddenWords"),
            AmbiguousWords = ReadMap(root, "ambiguousWords"),
            StateAdjectives = root.TryGetProperty("stateAdjectives", out var adjectives)
                ? ReadSet(adjectives.GetProperty("words"))
                : new HashSet<string>(),
            IrregularParticiples = root.TryGetProperty("irregularParticiples", out var participles)
                ? ReadSet(participles)
                : new HashSet<string>(),
        };
    }

    private static Dictionary<string, string> ReadMap(JsonElement root, string name) =>
        root.TryGetProperty(name, out var map)
            ? map.EnumerateObject()
                .Where(property => !property.Name.StartsWith('$'))
                .ToDictionary(property => property.Name.ToLowerInvariant(), property => property.Value.GetString() ?? string.Empty)
            : [];

    private static HashSet<string> ReadSet(JsonElement array) =>
        array.EnumerateArray().Select(item => item.GetString()!.ToLowerInvariant()).ToHashSet(StringComparer.Ordinal);
}
