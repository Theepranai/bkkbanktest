using webapi.Domain.Users;
using webapi.Infrastructure.Caching;
using webapi.Infrastructure.Messaging.Kafka;
using webapi.Infrastructure.Messaging.RabbitMQ;

namespace webapi.Application.Users;

public interface IUserService
{
    Task<IEnumerable<UserDto>> GetAllUsersAsync(CancellationToken ct = default);
    Task<UserDto?> GetUserByIdAsync(long id, CancellationToken ct = default);
    Task<UserDto> CreateUserAsync(UserInput input, CancellationToken ct = default);
    Task<bool> UpdateUserAsync(long id, UserInput input, CancellationToken ct = default);
    Task<bool> DeleteUserAsync(long id, CancellationToken ct = default);
}

public class UserService : IUserService
{
    private const string ALL_USERS_KEY = "users:all";
    private static string GetUserKey(long id) => $"users:{id}";

    private readonly IUserRepository _repository;
    private readonly ICacheService _cache;
    private readonly IKafkaProducerService _kafkaProducer;
    private readonly IRabbitMQPublisher _rabbitPublisher;

    public UserService(
        IUserRepository repository,
        ICacheService cache,
        IKafkaProducerService kafkaProducer,
        IRabbitMQPublisher rabbitPublisher)
    {
        _repository = repository;
        _cache = cache;
        _kafkaProducer = kafkaProducer;
        _rabbitPublisher = rabbitPublisher;
    }

    public async Task<IEnumerable<UserDto>> GetAllUsersAsync(CancellationToken ct = default)
    {
        var cached = await _cache.GetAsync<IEnumerable<UserDto>>(ALL_USERS_KEY, ct);
        if (cached != null) return cached;

        var users = _repository.GetAll().Select(MapToDto).ToList();
        await _cache.SetAsync(ALL_USERS_KEY, users, TimeSpan.FromMinutes(5), ct);
        return users;
    }

    public async Task<UserDto?> GetUserByIdAsync(long id, CancellationToken ct = default)
    {
        var cacheKey = GetUserKey(id);
        var cached = await _cache.GetAsync<UserDto>(cacheKey, ct);
        if (cached != null) return cached;

        var user = _repository.GetById(id);
        if (user == null) return null;

        var dto = MapToDto(user);
        await _cache.SetAsync(cacheKey, dto, TimeSpan.FromMinutes(5), ct);
        return dto;
    }

    public async Task<UserDto> CreateUserAsync(UserInput input, CancellationToken ct = default)
    {
        var newUser = _repository.Add(input);
        var dto = MapToDto(newUser);

        await _cache.RemoveAsync(ALL_USERS_KEY, ct);

        var userEvent = new UserEvent("UserCreated", dto.Id, dto, DateTime.UtcNow);
        await _kafkaProducer.PublishUserEventAsync(userEvent, ct);
        _rabbitPublisher.PublishUserEvent(userEvent, "user.created");

        return dto;
    }

    public async Task<bool> UpdateUserAsync(long id, UserInput input, CancellationToken ct = default)
    {
        var updated = _repository.Update(id, input);
        if (!updated) return false;

        var dto = new UserDto(id, input.Name, input.Username, input.Email, input.Phone, input.Website);
        await _cache.RemoveAsync(ALL_USERS_KEY, ct);
        await _cache.RemoveAsync(GetUserKey(id), ct);

        var userEvent = new UserEvent("UserUpdated", id, dto, DateTime.UtcNow);
        await _kafkaProducer.PublishUserEventAsync(userEvent, ct);
        _rabbitPublisher.PublishUserEvent(userEvent, "user.updated");

        return true;
    }

    public async Task<bool> DeleteUserAsync(long id, CancellationToken ct = default)
    {
        var deleted = _repository.Delete(id);
        if (!deleted) return false;

        await _cache.RemoveAsync(ALL_USERS_KEY, ct);
        await _cache.RemoveAsync(GetUserKey(id), ct);

        var userEvent = new UserEvent("UserDeleted", id, null, DateTime.UtcNow);
        await _kafkaProducer.PublishUserEventAsync(userEvent, ct);
        _rabbitPublisher.PublishUserEvent(userEvent, "user.deleted");

        return true;
    }

    private static UserDto MapToDto(User u) => new(u.Id, u.Name, u.Username, u.Email, u.Phone, u.Website);
}
