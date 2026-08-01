using webapi.Application.Users;

namespace webapi.Infrastructure.Messaging.RabbitMQ;

public interface IRabbitMQPublisher
{
    void PublishUserEvent(UserEvent userEvent, string routingKey);
}

public class NullRabbitMQPublisher : IRabbitMQPublisher
{
    public void PublishUserEvent(UserEvent userEvent, string routingKey) { }
}

