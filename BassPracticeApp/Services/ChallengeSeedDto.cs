using System.Text.Json.Serialization;

namespace BassPracticeApp.Services;

public class ChallengeSeedDto
{
    [JsonPropertyName("key")]
    public string Key { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("exerciseKeys")]
    public List<string> ExerciseKeys { get; set; } = new();
}
