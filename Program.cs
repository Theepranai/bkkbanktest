using webapi.Endpoints;
using webapi.Models;
using webapi.Repositories;
using webapi.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();

// Register Custom Services and Repositories
builder.Services.AddSingleton<IUserRepository, InMemoryUserRepository>();
builder.Services.AddHttpClient<HttpClientService>(client =>
{
    client.BaseAddress = new Uri("https://jsonplaceholder.typicode.com/");
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var httpClientService = scope.ServiceProvider.GetRequiredService<HttpClientService>();
    var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
    try
    {
        var externalUsers = await httpClientService.GetUsersAsync();
        foreach (var user in externalUsers)
        {
            userRepository.Add(new UserInput(
                user.Name,
                user.Username,
                user.Email,
                user.Phone,
                user.Website
            ));
        }
    }
    catch
    {
        // Ignored or custom error handling
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseHealthChecks("/health");

// Map Endpoints using extension modules
app.MapUserEndpoints();
app.MapWeatherEndpoints();

app.Run();
