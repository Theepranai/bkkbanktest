using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using webapi.Application.Users;

namespace webapi.Infrastructure.Messaging.Kafka;

public class KafkaProducerService : IKafkaProducerService, IDisposable
{
    private readonly IProducer<string, string>? _producer;
    private readonly string _topic;
    private readonly ILogger<KafkaProducerService> _logger;

    public KafkaProducerService(IConfiguration configuration, ILogger<KafkaProducerService> logger)
    {
        _logger = logger;
        var bootstrapServers = configuration["Kafka:BootstrapServers"] ?? "localhost:9092";
        _topic = configuration["Kafka:Topic"] ?? "user-events";

        try
        {
            var config = new ProducerConfig
            {
                BootstrapServers = bootstrapServers,
                Acks = Acks.Leader
            };

            _producer = new ProducerBuilder<string, string>(config).Build();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to initialize Kafka Producer at startup.");
        }
    }

    public async Task PublishUserEventAsync(UserEvent userEvent, CancellationToken cancellationToken = default)
    {
        if (_producer is null)
        {
            _logger.LogWarning("Kafka producer unavailable. Skipping publish for User ID {UserId}.", userEvent.UserId);
            return;
        }

        try
        {
            var messageKey = userEvent.UserId.ToString();
            var messageValue = JsonSerializer.Serialize(userEvent);

            var result = await _producer.ProduceAsync(_topic, new Message<string, string>
            {
                Key = messageKey,
                Value = messageValue
            }, cancellationToken);

            _logger.LogInformation("KAFKA PRODUCED: Event [{EventType}] for User ID {UserId} to topic '{Topic}' [Partition {Partition} @ Offset {Offset}]",
                userEvent.EventType, userEvent.UserId, _topic, result.Partition.Value, result.Offset.Value);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Kafka publish error for User ID {UserId}", userEvent.UserId);
        }
    }

    public void Dispose()
    {
        _producer?.Flush(TimeSpan.FromSeconds(3));
        _producer?.Dispose();
    }
}
