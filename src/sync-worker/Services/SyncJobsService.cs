using Confluent.Kafka;
using SyncWorker.Interfaces;
using SyncWorker.Models;
using System.Text.Json.Nodes;
using System.Globalization; // Needed for specific date parsing

namespace SyncWorker.Services;

public class SyncJobsService : ISyncJobService
{
    private readonly IWatermarkService _watermarkService;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<SyncJobsService> _logger;

    public SyncJobsService(
        IWatermarkService watermarkService, IHttpClientFactory httpClientFactory,
        IConfiguration configuration, ILogger<SyncJobsService> logger)
    {
        _watermarkService = watermarkService;
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task RunJobs(CancellationToken cancellationToken)
    {
        var jobs = _configuration.GetSection("SyncJobs").Get<List<SyncJobConfig>>();

        if (jobs == null || jobs.Count == 0)
        {
            _logger.LogWarning("No SyncJobs configured.");
            return;
        }

        _logger.LogInformation("Sync worker started with {count} jobs.", jobs.Count);

        var tasks = new List<Task>();

        foreach (var job in jobs)
        {
            tasks.Add(ProcessJobLoop(job, cancellationToken));
        }

        await Task.WhenAll(tasks);
    }

    private async Task ProcessJobLoop(SyncJobConfig job, CancellationToken token)
    {
        var kafkaConfig = new ProducerConfig
        {
            BootstrapServers = _configuration["Kafka:BootstrapServers"],
            ClientId = $"Worker-{job.Name}"
        };

        var baseUrl = _configuration["Erp:BaseUrl"];
        using var producer = new ProducerBuilder<string, string>(kafkaConfig).Build();
        using var httpClient = _httpClientFactory.CreateClient();
        httpClient.Timeout = TimeSpan.FromSeconds(30);

        while (!token.IsCancellationRequested)
        {
            try
            {
                // A. Get Last Watermark
                // We use DateTime because the input string has no Offset info
                DateTime lastDate = _watermarkService.GetWatermark(job.Name);

                // Format "o" (ISO 8601) is perfect for the API call
                var dateParam = lastDate.ToString("o");

                // B. Call ERP 
                // FIXED: API expects 'modified_after', not the column name 'LastChangedAt' as the key
                var url = $"{baseUrl}{job.Endpoint}?modified_after={dateParam}&simulate_chaos=true";

                _logger.LogInformation("[{job}] 🔍 Polling changes after {date}", job.Name, dateParam);

                var response = await httpClient.GetAsync(url, token);

                if (response.IsSuccessStatusCode)
                {
                    var jsonString = await response.Content.ReadAsStringAsync(token);
                    var node = JsonNode.Parse(jsonString);

                    if (node is JsonArray jsonArray && jsonArray.Count > 0)
                    {
                        _logger.LogInformation("[{job}] Found {count} records.", job.Name, jsonArray.Count);

                        DateTime maxDateInBatch = lastDate;

                        foreach (var item in jsonArray)
                        {
                            var key = item[job.KeyField]?.ToString() ?? Guid.NewGuid().ToString();

                            var rawDateString = item[job.WatermarkField]?.ToString();

                            // Use DateTime.TryParse (not Offset) because string has no 'Z' or '+00'
                            // RoundtripKind handles the high precision microseconds (.877628)
                            if (DateTime.TryParse(rawDateString,
                                CultureInfo.InvariantCulture,
                                DateTimeStyles.RoundtripKind,
                                out DateTime itemDate))
                            {
                                if (itemDate > maxDateInBatch)
                                {
                                    maxDateInBatch = itemDate;
                                }
                            }

                            // Send to Kafka
                            await producer.ProduceAsync(job.KafkaTopic, new Message<string, string>
                            {
                                Key = key,
                                Value = item.ToJsonString()
                            }, token);
                        }

                        producer.Flush(token);

                        // D. Save State (Only if we found newer data)
                        if (maxDateInBatch > lastDate)
                        {
                            _watermarkService.SaveWatermark(job.Name, maxDateInBatch);
                            _logger.LogInformation("[{job}] Sync complete. New Watermark: {date}", job.Name, maxDateInBatch);
                        }
                    }
                }
                else
                {
                    _logger.LogError("[{job}] ERP Error: {code}", job.Name, response.StatusCode);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[{job}] Error processing job.", job.Name);
            }

            await Task.Delay(TimeSpan.FromSeconds(job.IntervalSeconds), token);
        }
    }
}