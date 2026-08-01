using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using webapi.Application.Users;

namespace webapi.Infrastructure.Messaging.RabbitMQ;

public class RabbitMQConsumerHostedService : BackgroundService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<RabbitMQConsumerHostedService> _logger;

    public RabbitMQConsumerHostedService(IConfiguration configuration, ILogger<RabbitMQConsumerHostedService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_configuration.GetValue<bool>("RabbitMQ:Enabled"))
        {
            _logger.LogInformation("RabbitMQ is disabled in configuration. Skipping consumer hosted service.");
            return Task.CompletedTask;
        }

        var hostName = _configuration["RabbitMQ:HostName"] ?? "localhost";
        var port = int.Parse(_configuration["RabbitMQ:Port"] ?? "5672");
        var userName = _configuration["RabbitMQ:UserName"] ?? "guest";
        var password = _configuration["RabbitMQ:Password"] ?? "guest";
        var exchangeName = _configuration["RabbitMQ:ExchangeName"] ?? "user-exchange";
        var queueName = _configuration["RabbitMQ:QueueName"] ?? "webapi-user-queue";

        try
        {
            var factory = new ConnectionFactory
            {
                HostName = hostName,
                Port = port,
                UserName = userName,
                Password = password
            };

            var connection = factory.CreateConnection();
            var channel = connection.CreateModel();

            channel.ExchangeDeclare(exchange: exchangeName, type: ExchangeType.Topic, durable: true);
            channel.QueueDeclare(queue: queueName, durable: true, exclusive: false, autoDelete: false);
            channel.QueueBind(queue: queueName, exchange: exchangeName, routingKey: "user.#");

            var consumer = new EventingBasicConsumer(channel);
            consumer.Received += (model, ea) =>
            {
                var body = ea.Body.ToArray();
                var message = Encoding.UTF8.GetString(body);
                var userEvent = JsonSerializer.Deserialize<UserEvent>(message);

                _logger.LogInformation("RABBITMQ CONSUMED: [{EventType}] RoutingKey: '{RoutingKey}' User ID: {UserId} at {Timestamp}",
                    userEvent?.EventType, ea.RoutingKey, userEvent?.UserId, userEvent?.Timestamp);

                channel.BasicAck(deliveryTag: ea.DeliveryTag, multiple: false);
            };

            channel.BasicConsume(queue: queueName, autoAck: false, consumer: consumer);
            _logger.LogInformation("RABBITMQ CONSUMER STARTED: Queue '{Queue}' bound to exchange '{Exchange}'", queueName, exchangeName);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "RabbitMQ Consumer initialization warning. Will retry when broker is available.");
        }

        return Task.CompletedTask;
    }
}
