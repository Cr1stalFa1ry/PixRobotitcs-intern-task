using System.Text.Json.Serialization;

namespace TestVizWebApp.DTO;

public record class DatasetUploadResponse
{
    [JsonPropertyName("datasetId")] public int DatasetId { get; set; }
    [JsonPropertyName("count")] public int Count { get; set; }
    [JsonPropertyName("categoryFields")] public List<string> CategoryFields { get; set; } = new();
    [JsonPropertyName("measureFields")] public List<string> MeasureFields { get; set; } = new();
}
