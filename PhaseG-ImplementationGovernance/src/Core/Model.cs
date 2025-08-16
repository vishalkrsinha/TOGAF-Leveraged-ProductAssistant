namespace ProductAssistant.Core;

public record QueryRequest(string? Query);

public class ProductDocument
{
    public string designation { get; set; } = "";
    public string title { get; set; } = "";
    public List<Dim> dimensions { get; set; } = new();
    public List<Perf> performance { get; set; } = new();
    public List<Prop> properties { get; set; } = new();
    public List<Logi> logistics { get; set; } = new();
}
public record Dim(string name, double? value, string unit, string symbol);
public record Perf(string name, object? value, string unit, string symbol);
public record Prop(string name, object? value);
public record Logi(string name, object? value, string unit);
