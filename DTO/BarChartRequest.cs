using System;
using System.Text.Json.Serialization;

namespace TestVizWebApp.DTO;

public record BarChartRequest
{
    [JsonPropertyName("category_field")] public string CategoryField { get; set; } = null!;
    [JsonPropertyName("category_filter")] public List<string>? CategoryFilter { get; set; }
    [JsonPropertyName("color_condition")] public ColorCondition? ColorCondition { get; set; }
    [JsonPropertyName("measure")] public Measure Measure { get; set; } = null!;
    [JsonPropertyName("reference_line")] public double ReferenceLine { get; set; }
    [JsonPropertyName("sort")] public Sort? Sort { get; set; }
    [JsonPropertyName("top")] public Top? Top { get; set; }
}

public record ColorCondition
{
    [JsonPropertyName("color")] public string? Color { get; set; }
    [JsonPropertyName("comparison")] public string? Comparison { get; set; }
    [JsonPropertyName("value")] public double Value { get; set; }
}

public record Measure
{
    [JsonPropertyName("aggregation")] public string Aggregation { get; set; } = null!;
    [JsonPropertyName("field")] public string Field { get; set; } = null!;
}

public record Sort
{
    [JsonPropertyName("field")] public string? Field { get; set; }
    [JsonPropertyName("sort")] public string? OrderSorting { get; set; }
}

public record Top
{
    [JsonPropertyName("count")] public int Count { get; set; }
    [JsonPropertyName("sort")] public string? OrderSorting { get; set; }
}