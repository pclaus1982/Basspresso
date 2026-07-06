using System.Text.Json.Serialization;

namespace BassPracticeApp.Services;

/// <summary>Shape of one entry in Resources/Raw/Seed/exercises.json. Mirrors Exercise but with
/// string enum values so the seed file stays human-editable.</summary>
public class SeedExerciseDto
{
    [JsonPropertyName("key")]
    public string Key { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("category")]
    public string Category { get; set; } = "";

    [JsonPropertyName("interactionType")]
    public string InteractionType { get; set; } = "";

    [JsonPropertyName("objectiveDifficulty")]
    public int ObjectiveDifficulty { get; set; }

    [JsonPropertyName("suggestedDurationSeconds")]
    public int SuggestedDurationSeconds { get; set; }

    [JsonPropertyName("instructions")]
    public string Instructions { get; set; } = "";

    /// <summary>Interaction-specific payload, kept as raw JSON and passed straight through to
    /// Exercise.PatternDataJson.</summary>
    [JsonPropertyName("pattern")]
    public System.Text.Json.JsonElement Pattern { get; set; }
}
