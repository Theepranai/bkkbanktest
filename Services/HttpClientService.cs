using System.Net.Http.Json;
using webapi.Models;

namespace webapi.Services;

public class HttpClientService
{
    private readonly HttpClient _httpClient;

    public HttpClientService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IEnumerable<User>> GetUsersAsync(CancellationToken cancellationToken = default)
    {
        var users = await _httpClient.GetFromJsonAsync<IEnumerable<User>>("users", cancellationToken);
        return users ?? Enumerable.Empty<User>();
    }
}
