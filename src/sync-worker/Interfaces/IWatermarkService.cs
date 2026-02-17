namespace SyncWorker.Interfaces;

public interface IWatermarkService
{
	public DateTime GetWatermark(string jobName);
	public void SaveWatermark(string jobName, DateTime date);
}