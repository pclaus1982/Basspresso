using System.Text.Json.Serialization;

namespace BassPracticeApp.Services;

public class PlanSeedDto
{
    [JsonPropertyName("key")]
    public string Key { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("goal")]
    public string Goal { get; set; } = "";

    [JsonPropertyName("totalSessions")]
    public int TotalSessions { get; set; }

    [JsonPropertyName("includedCategories")]
    public List<string> IncludedCategories { get; set; } = new();
}
