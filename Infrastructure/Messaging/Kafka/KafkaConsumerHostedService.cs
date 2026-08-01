using System.Text.Json;
using Confluent.Kafka;
using Confluent.Kafka.Admin;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using webapi.Application.Users;

namespace webapi.Infrastructure.Messaging.Kafka;

public class KafkaConsumerHostedService : BackgroundService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<KafkaConsumerHostedService> _logger;

    public KafkaConsumerHostedService(IConfiguration configuration, ILogger<KafkaConsumerHostedService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_configuration.GetValue<bool>("Kafka:Enabled"))
        {
            _logger.LogInformation("Kafka is disabled in configuration. Skipping consumer hosted service.");
            return;
        }

        await Task.Yield(); // Offload from main thread

        var bootstrapServers = _configuration["Kafka:BootstrapServers"] ?? "localhost:9092";
        var topic = _configuration["Kafka:Topic"] ?? "user-events";
        var groupId = _configuration["Kafka:GroupId"] ?? "webapi-user-consumer-group";

        // Ensure topic exists before subscribing
        try
        {
            using var adminClient = new AdminClientBuilder(new AdminClientConfig { BootstrapServers = bootstrapServers }).Build();
            await adminClient.CreateTopicsAsync(new[]
            {
                new Confluent.Kafka.Admin.TopicSpecification { Name = topic, ReplicationFactor = 1, NumPartitions = 1 }
            });
            _logger.LogInformation("KAFKA: Topic '{Topic}' verified/created.", topic);
        }
        catch (CreateTopicsException ex) when (ex.Results.Any(r => r.Error.Code == ErrorCode.TopicAlreadyExists))
        {
            // Topic already exists
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Kafka topic initialization check notice: {Message}", ex.Message);
        }

        var config = new ConsumerConfig
        {
            BootstrapServers = bootstrapServers,
            GroupId = groupId,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = true
        };

        IConsumer<string, string>? consumer = null;
        try
        {
            consumer = new ConsumerBuilder<string, string>(config).Build();
            consumer.Subscribe(topic);
            _logger.LogInformation("KAFKA CONSUMER STARTED: Listening on topic '{Topic}' with Group ID '{GroupId}'", topic, groupId);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var consumeResult = consumer.Consume(stoppingToken);
                    if (consumeResult?.Message != null)
                    {
                        var userEvent = JsonSerializer.Deserialize<UserEvent>(consumeResult.Message.Value);
                        _logger.LogInformation("KAFKA CONSUMED: [{EventType}] User ID: {UserId} at {Timestamp}",
                            userEvent?.EventType, userEvent?.UserId, userEvent?.Timestamp);
                    }
                }
                catch (ConsumeException ex)
                {
                    _logger.LogWarning("Kafka consume attempt warning: {Reason}", ex.Error.Reason);
                    await Task.Delay(3000, stoppingToken);
                }
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Kafka Consumer shutting down.");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Kafka Consumer initialization warning. Consumer will remain idle until Kafka broker is available.");
        }
        finally
        {
            consumer?.Close();
            consumer?.Dispose();
        }
    }
}
