using System.Collections.Concurrent;
using webapi.Domain.Users;

namespace webapi.Infrastructure.Users;

public class InMemoryUserRepository : IUserRepository
{
    private readonly ConcurrentDictionary<long, User> _users = new();
    private long _nextId = 0;

    public InMemoryUserRepository()
    {
    }

    public IEnumerable<User> GetAll()
    {
        return _users.Values.OrderBy(u => u.Id);
    }

    public User? GetById(long id)
    {
        _users.TryGetValue(id, out var user);
        return user;
    }

    public User Add(UserInput input)
    {
        var newId = Interlocked.Increment(ref _nextId);
        var newUser = new User(newId, input.Name, input.Username, input.Email, input.Phone, input.Website);
        _users.TryAdd(newId, newUser);
        return newUser;
    }

    public bool Update(long id, UserInput input)
    {
        if (!_users.TryGetValue(id, out var existingUser))
        {
            return false;
        }

        var updatedUser = existingUser with
        {
            Name = input.Name,
            Username = input.Username,
            Email = input.Email,
            Phone = input.Phone,
            Website = input.Website
        };

        _users[id] = updatedUser;
        return true;
    }

    public bool Delete(long id)
    {
        return _users.TryRemove(id, out _);
    }
}
