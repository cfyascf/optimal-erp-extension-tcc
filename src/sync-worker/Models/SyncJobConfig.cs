namespace SyncWorker.Models;

// Helper class to map the config JSON
public class SyncJobConfig
{
	public string Name { get; set; }
	public string Endpoint { get; set; }
	public string KafkaTopic { get; set; }
	public int IntervalSeconds { get; set; }
	public string WatermarkField { get; set; } // e.g., "LastChangedAt"
	public string KeyField { get; set; }       // e.g., "OrderId"
}