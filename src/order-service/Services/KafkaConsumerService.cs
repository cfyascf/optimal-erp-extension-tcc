using Confluent.Kafka;
using System.Text.Json;
using ProductionOrderService.Data;
using ProductionOrderService.Entities;

namespace ProductionOrderService.Services;

public class KafkaConsumerService : BackgroundService
{
    private readonly IConfiguration _configuration;
    private readonly IServiceScopeFactory _scopeFactory; // Needed because of scope missmatching (singleton/scoped)
    private readonly ILogger<KafkaConsumerService> _logger;

    public KafkaConsumerService(IConfiguration configuration, IServiceScopeFactory scopeFactory, ILogger<KafkaConsumerService> logger)
    {
        _configuration = configuration;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var kafkaConfig = new ConsumerConfig
        {
            BootstrapServers = _configuration["Kafka:BootstrapServers"],
            GroupId = "order-service-group", // Important: Allows scaling later
            AutoOffsetReset = AutoOffsetReset.Earliest // Read from beginning if no offset exists
        };

        using var consumer = new ConsumerBuilder<string, string>(kafkaConfig).Build();
        
        // Topic name must match the one used in the Worker
        consumer.Subscribe("sap-production-orders");

        _logger.LogInformation("🎧 Kafka Consumer started. Listening to sap-production-orders...");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Consume the message
                var consumeResult = consumer.Consume(stoppingToken);
                var orderJson = consumeResult.Message.Value;
                
                // Process and Save to DB
                await ProcessOrderAsync(orderJson);
            }
            catch (OperationCanceledException)
            {
                consumer.Close();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "🔥 Error processing Kafka message.");
            }
        }
    }

    private async Task ProcessOrderAsync(string json)
    {
        // We create a "Scope" because DbContext is Scoped, but BackgroundService is Singleton
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        try
        {
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var orderDto = JsonSerializer.Deserialize<ProductionOrder>(json, options);

            if (orderDto != null)
            {
                var existingOrder = await dbContext.ProductionOrders.FindAsync(orderDto.OrderId);

                if (existingOrder == null)
                {
                    // Insert
                    await dbContext.ProductionOrders.AddAsync(orderDto);
                    _logger.LogInformation("✨ Created Order: {id}", orderDto.OrderId);
                }
                else
                {
                    // Update fields
                    existingOrder.Status = orderDto.Status;
                    existingOrder.LastChangedAt = orderDto.LastChangedAt;
                    existingOrder.Material = orderDto.Material;
                    // ... update other fields as needed ...
                    existingOrder.LastSyncedAt = DateTime.UtcNow;
                    
                    dbContext.ProductionOrders.Update(existingOrder);
                    _logger.LogInformation("🔄 Updated Order: {id}", orderDto.OrderId);
                }

                await dbContext.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to parse or save order.");
        }
    }
}