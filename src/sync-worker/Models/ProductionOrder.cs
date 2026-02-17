using System.Text.Json.Serialization;

namespace SyncWorker.Models;

public class ProductionOrder
{
    [JsonPropertyName("OrderId")]
    public string OrderId { get; set; } = string.Empty;

    [JsonPropertyName("Material")]
    public string Material { get; set; } = string.Empty;

    [JsonPropertyName("BillOfMaterial")]
    public string BillOfMaterial { get; set; } = string.Empty;

    // In Python, this is a float (Unix Timestamp). 
    // We keep it as double here to avoid deserialization errors.
    [JsonPropertyName("ScheduledBasicStartTime")]
    public double ScheduledBasicStartTime { get; set; }

    [JsonPropertyName("Status")]
    public string Status { get; set; } = string.Empty;

    // ISO 8601 strings are automatically parsed to DateTime by System.Text.Json
    [JsonPropertyName("CreatedAt")]
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("LastChangedAt")]
    public DateTime LastChangedAt { get; set; }
}