using webapi.Application.Users;

namespace webapi.Infrastructure.Messaging.Kafka;

public interface IKafkaProducerService
{
    Task PublishUserEventAsync(UserEvent userEvent, CancellationToken cancellationToken = default);
}
