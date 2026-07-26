using System.Net.Http.Json;
using webapi.Domain.Users;

namespace webapi.Infrastructure.Users;

public class JsonPlaceholderUserService
{
    private readonly HttpClient _httpClient;

    public JsonPlaceholderUserService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IEnumerable<User>> GetUsersAsync(CancellationToken cancellationToken = default)
    {
        var users = await _httpClient.GetFromJsonAsync<IEnumerable<User>>("users", cancellationToken);
        return users ?? Enumerable.Empty<User>();
    }
}
